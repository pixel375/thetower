#!/usr/bin/env python3
"""Stage validated local P0 art for Godot import; never upload or modify source."""
import hashlib, json, os, re, shutil, tempfile
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
DEST=ROOT/"game/p0_assets"
MARKER=".tower-p0-generated"
GROUPS={
 "settlement":"hq tower-research commanders lumber quarry copper-mine iron-mine raw-warehouse crafted-warehouse workshop",
 "tower":"starter-projectile heavy-ballista slowing-tower anti-air-tower starter-commander preview-dual preview-burn preview-poison preview-slow",
 "enemy":"scout guard mini-guardian final-guardian winged-scout swift-flier",
 "environment":"grass path vegetation rock wood stone copper iron"}
EXPECTED={(g,i) for g,ids in GROUPS.items() for i in ids.split()}
EFFECTS=set("burn poison slow shield regen coin impact muzzle".split())
def require(ok,msg):
    if not ok: raise ValueError(msg)
def sha(path):
    with path.open("rb") as f: return hashlib.file_digest(f,"sha256").hexdigest()
def safe(base,rel):
    p=base/rel
    require(p.resolve()==p and p.is_file() and p.is_relative_to(base),"Unsafe or missing file "+str(rel))
    return p
def clear():
    if DEST.exists() or DEST.is_symlink():
        require(not DEST.is_symlink() and (DEST/MARKER).is_file(),"Refusing to replace unmanaged game/p0_assets")
        shutil.rmtree(DEST)
def main():
    mode=os.environ.get("TOWER_P0_MODE","auto")
    require(mode in ("auto","off","required"),"Invalid TOWER_P0_MODE")
    if mode=="off":
        clear();print("P0_STAGE_FALLBACK explicitly disabled");return
    root=Path(os.environ.get("TOWER_HANDOFF_ROOT",str(Path(os.environ.get("TOWER_BUILD_CACHE",str(Path.home()/"tower-build-cache")))/"p0-handoff"))).resolve()
    try:
        pointer=json.loads(safe(root,"current.json").read_text())
        generation=pointer["generation"]
        require(pointer["schema"]==1 and re.fullmatch("[0-9a-f]{64}",generation) and pointer["manifest"]==f"generations/{generation}/manifest.json" and pointer["prototype_only"] is True,"Invalid pointer")
        src=root/"generations"/generation
        manifest=json.loads(safe(src,"manifest.json").read_text())
        require(manifest["schema"]==1 and manifest["generation"]==generation and manifest["prototype_only"] is True and manifest["release_art_approval"] is False,"Invalid manifest")
        rows=manifest["models"]
        require(len(rows)==33 and {(x["group"],x["id"]) for x in rows}==EXPECTED,"Unexpected model roster")
        require(len(manifest["effects"])==8 and {x["id"] for x in manifest["effects"]}==EFFECTS,"Unexpected effect roster")
        files={}
        for row in rows:
            g,i=row["group"],row["id"]
            require(row["model"]==f"models/{g}/{i}.glb" and row["icon"]==f"icons/{g}/{i}.png","Unexpected asset path")
            require(row["preview_only"]==i.startswith("preview-"),"Preview identity")
            require(safe(src,row["model"]).stat().st_size==row["bytes"],"Model size mismatch")
            files[row["model"]]=row["sha256"];files[row["icon"]]=row["icon_sha256"]
        for row in manifest["effects"]:
            require(row["file"]==f"effects/{row['id']}.svg","Effect path")
            files[row["file"]]=row["sha256"]
        for rel,digest in files.items():
            require(re.fullmatch("[0-9a-f]{64}",digest) and sha(safe(src,rel))==digest,"Hash mismatch "+rel)
        # Verify generation identity using the exporter canonical JSON contract.
        identity={"schema":1,"models":rows,"shot_styles":manifest["shot_styles"],
                  "effects":{x["id"]:safe(src,x["file"]).read_text() for x in manifest["effects"]}}
        require(hashlib.sha256((json.dumps(identity,sort_keys=True,indent=2)+"\n").encode()).hexdigest()==generation,"Generation digest mismatch")
        require(manifest["aliases"]=={"expedition-hq":{"group":"settlement","id":"hq"}},"HQ alias mismatch")
        if DEST.is_dir() and not DEST.is_symlink() and (DEST/MARKER).is_file():
            try:
                if (DEST/"manifest.json").read_bytes()==(src/"manifest.json").read_bytes() and all(sha(safe(DEST,k))==v for k,v in files.items()):
                    print("P0_STAGE_READY cached",generation);return
            except (OSError,ValueError): pass
        with tempfile.TemporaryDirectory(prefix=".p0-stage-",dir=ROOT) as tmp:
            out=Path(tmp)/"package";out.mkdir()
            for rel,digest in files.items():
                dest=out/rel;dest.parent.mkdir(parents=True,exist_ok=True)
                shutil.copyfile(safe(src,rel),dest);require(sha(dest)==digest,"Copy mismatch "+rel)
            shutil.copyfile(src/"manifest.json",out/"manifest.json")
            (out/MARKER).write_text(generation+"\n")
            clear()
            os.rename(out,DEST)
        print("P0_STAGE_READY",generation,"models=33 icons=33 effects=8")
    except (OSError,ValueError,KeyError,TypeError) as exc:
        clear()
        print("P0_STAGE_FALLBACK",exc)
        if mode=="required": raise
if __name__=="__main__": main()
