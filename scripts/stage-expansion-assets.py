#!/usr/bin/env python3
"""Stage separately validated P1/P2 proposals; never map them to live gameplay."""
import hashlib,json,os,re,shutil,tempfile
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
DEST=ROOT/"game/expansion_assets"
MARKER=".tower-expansion-generated"
CATALOGS=(
 ("settlement-expansion-catalog","settlement","p1_","mission-board coal-mine oil-pump lumber-mill stone-processing-plant smelter manufacturing-plant oil-refinery liquid-storage-tank"),
 ("deposit-catalog","environment","p1_deposit_","coal oil"),
 ("civilization-catalog","settlement","p4_","hq-t2 hq-t3 hq-t4 basic-generator oil-power-plant solar-panel-station wind-turbine hydroelectric-power-plant fusion-reactor"),
 ("tower-expansion-catalog","tower","p2_","cannon-tower mortar-tower battle-ship gun-tower flamethrower-tower rocket-tower machine-gun poison-tower sniper-tower laser-tower tesla-tower railgun-tower freezing-tower booster-tower road-defense-tower coin-farm"),
)
def need(ok,msg):
    if not ok: raise ValueError(msg)
def safe(root,rel):
    p=root/rel
    need(p.resolve()==p and p.is_file() and p.is_relative_to(root),"Unsafe/missing "+str(p))
    return p
def digest(p):
    with p.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def clear():
    if DEST.exists() or DEST.is_symlink():
        need(not DEST.is_symlink() and (DEST/MARKER).is_file(),"Refusing to replace unmanaged expansion assets")
        shutil.rmtree(DEST)
def main():
    mode=os.environ.get("TOWER_EXPANSION_MODE","auto")
    need(mode in ("auto","off","required"),"Invalid expansion mode")
    if mode=="off":
        clear();print("EXPANSION_STAGE_OFF");return
    cache=Path(os.environ.get("TOWER_BUILD_CACHE",str(Path.home()/"tower-build-cache"))).resolve()
    try:
        rows=[];files={};generations={}
        for catalog,group,prefix,ids in CATALOGS:
            root=cache/catalog
            pointer=json.loads(safe(root,"current.json").read_text())
            gen=pointer["generation"]
            need(pointer["schema"]==1 and re.fullmatch("[0-9a-f]{64}",gen) and re.fullmatch("[0-9a-f]{40}",pointer["verified_revision"]),"Invalid catalog pointer "+catalog)
            source=root/"generations"/gen
            manifest=json.loads(safe(source,"manifest.json").read_text())
            need(manifest["schema"]==1 and manifest["generation"]==gen and manifest["models"]==pointer["models"],"Catalog manifest mismatch")
            need(hashlib.sha256(json.dumps(manifest["fingerprint"],sort_keys=True).encode()).hexdigest()==gen,"Catalog generation mismatch")
            expected={prefix+i+".glb" for i in ids.split()}
            need(len(manifest["models"])==len(expected) and {e["file"] for e in manifest["models"]}==expected,"Catalog roster mismatch "+catalog)
            generations[catalog]=gen
            for entry in manifest["models"]:
                name=entry["file"][:-4];id=name.removeprefix(prefix)
                model=safe(source,"models/"+entry["file"])
                icon=safe(source,"previews/"+name+"/icon64.png")
                report=safe(source,"source/"+name+".json")
                need(model.stat().st_size==entry["bytes"] and digest(model)==entry["sha256"],"Model integrity "+name)
                need(digest(icon)==entry["files"]["icon64"] and digest(report)==entry["files"][".json"],"Icon/report integrity "+name)
                meta=json.loads(report.read_text())
                need(meta==entry["report"] and meta["status"]=="CANDIDATE" and meta["integration_approved"] is False,"Not a proposal "+name)
                need(meta.get("gameplay_id",meta.get("kind"))==id,"ID mismatch "+name)
                clips=entry["animations"]
                expected_clips=[] if group=="environment" else ["Idle","Attack"] if group=="tower" else ["Idle"] if id in ("mission-board","liquid-storage-tank","hq-t2","hq-t3","hq-t4") else ["Idle","Work","Blocked"]
                need(set(clips)==set(expected_clips),"Clip mismatch "+name)
                modelrel=f"models/{group}/{id}.glb";iconrel=f"icons/{group}/{id}.png"
                files[modelrel]=(model,entry["sha256"]);files[iconrel]=(icon,entry["files"]["icon64"])
                rows.append(dict(group=group,id=id,model=modelrel,icon=iconrel,clips=clips,proposal_only=True,sha256=entry["sha256"],icon_sha256=entry["files"]["icon64"],source_generation=gen))
        need(len(rows)==36 and len(files)==72,"Incomplete expansion")
        manifest=dict(schema=1,proposal_only=True,generations=generations,models=rows)
        content=json.dumps(manifest,sort_keys=True,indent=2)+"\n"
        if DEST.is_dir() and not DEST.is_symlink() and (DEST/MARKER).is_file():
            try:
                if (DEST/"manifest.json").read_text()==content and all(digest(safe(DEST,k))==v[1] for k,v in files.items()):
                    print("EXPANSION_STAGE_READY cached models=36 icons=36");return
            except (OSError,ValueError):pass
        with tempfile.TemporaryDirectory(prefix=".expansion-stage-",dir=ROOT) as tmp:
            out=Path(tmp)/"package";out.mkdir()
            for rel,(src,sha) in files.items():
                dst=out/rel;dst.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(src,dst)
                need(digest(dst)==sha,"Copy mismatch "+rel)
            (out/"manifest.json").write_text(content);(out/MARKER).write_text("proposal-only\n")
            clear();os.rename(out,DEST)
        print("EXPANSION_STAGE_READY models=36 icons=36",json.dumps(generations,sort_keys=True))
    except (OSError,ValueError,KeyError,TypeError) as exc:
        clear();print("EXPANSION_STAGE_FALLBACK",exc)
        if mode=="required":raise
if __name__=="__main__":main()
