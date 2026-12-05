"""Immutable REF-01 local review catalog; publish only after validation."""
import argparse
import fcntl
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess
import sys
import tempfile

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"blender"))

from catalog import atomic_json, digest, size_tree
sys.path.insert(0,str(HERE.parent/"review"))
from cache import restore, store, recipe_for, seed_from_current

MODELS=("p8_scout","p8_guard","p8_mini-guardian","p8_final-guardian","p8_winged-scout","p8_swift-flier","p8_starter-commander")
VIEWS={"close":512,"normal":384,"far":384,"icon64":64,"icon32":32}
LIMIT=512*1024**2

def validate(path):
    raw=path.read_bytes()
    assert 20<len(raw)<=32*1024**2
    magic,version,length,n,kind=struct.unpack_from("<4sIIII",raw)
    assert magic==b"glTF" and version==2 and length==len(raw) and kind==0x4e4f534a and n<=len(raw)-20
    data=json.loads(raw[20:20+n])
    assert data.get("meshes") and data.get("animations") and not data.get("cameras") and not data.get("skins")
    assert all("uri" not in e for key in ("buffers","images") for e in data.get(key,[]))
    return {"meshes":len(data["meshes"]),"animations":[a.get("name","") for a in data["animations"]]}

def check_png(path, pixels):
    with path.open("rb") as f:
        header=f.read(29)
    assert header[:8]==b"\x89PNG\r\n\x1a\n" and header[12:16]==b"IHDR"
    assert struct.unpack(">II",header[16:24])==(pixels,pixels)
    assert header[25]==6, "Expected RGBA PNG"
    assert path.stat().st_size>100

def verify(target,key):
    manifest=json.loads((target/"manifest.json").read_text())
    assert manifest["schema"]==1 and manifest["generation"]==key
    assert [e["file"] for e in manifest["models"]]==[n+".glb" for n in MODELS]
    for entry in manifest["models"]:
        name=Path(entry["file"]).stem
        model=target/"models"/entry["file"]
        assert model.stat().st_size==entry["bytes"] and digest(model)==entry["sha256"]
        stats=validate(model)
        assert set(stats["animations"])==({"Idle","Attack"} if name=="p8_starter-commander" else {"Idle","Move"}),stats
        for suffix in (".blend",".json"):
            p=target/"source"/(name+suffix)
            assert not p.is_symlink() and digest(p)==entry["files"][suffix]
        for view,pixels in VIEWS.items():
            p=target/"previews"/name/(view+".png")
            check_png(p,pixels)
            assert digest(p)==entry["files"][view]
        report=json.loads((target/"source"/(name+".json")).read_text())
        assert report["status"]=="CANDIDATE" and len(report["envelope"])==3 and report["art_revision"]==5
        assert report["variant"]==name.removeprefix("p8_") and report["triangles"]>0
    return manifest

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--root",type=Path,default=Path.home()/"tower-build-cache/p10-unit-catalog")
    p.add_argument("--revision",required=True)
    args=p.parse_args()
    assert re.fullmatch("[0-9a-f]{40}",args.revision)
    blender=os.environ["BLENDER_BIN"]
    godot=os.environ["GODOT_STUDIO_BIN"]
    bv=subprocess.check_output([blender,"--version"],text=True,timeout=20).splitlines()[0]
    gv=subprocess.check_output([godot,"--version"],text=True,timeout=20).strip()
    assert bv=="Blender 4.5.1 LTS" and gv.startswith("4.7.2.stable")
    fingerprint={"schema":1,"blender":bv,"godot":gv,"inputs":{p.name:digest(p) for p in sorted(HERE.iterdir()) if p.suffix in (".py",".gd")}}
    fingerprint["reference_helper_sha256"]=digest(HERE.parent/"reference"/"starter_tower.py")
    fingerprint["palette_sha256"]=digest(HERE.parent/"style"/"p10_materials.py")
    fingerprint["palette_dependency_sha256"]=digest(HERE.parent/"style"/"settlement.py")
    fingerprint["asset_cache_sha256"]=digest(HERE.parent/"review"/"cache.py")
    fingerprint["shared_style_sha256"]=hashlib.sha256((fingerprint["reference_helper_sha256"]+digest(HERE.parent/"p8_environment"/"environment_redesign.py")).encode()).hexdigest()
    recipe=recipe_for(fingerprint,"unit_redesign.py",VIEWS)
    key=hashlib.sha256(json.dumps(fingerprint,sort_keys=True).encode()).hexdigest()
    root=args.root.resolve()
    gens=root/"generations"
    gens.mkdir(parents=True,exist_ok=True)
    with (root/"catalog.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        target=gens/key
        asset_cache=root/"asset-cache"
        if target.exists():
            manifest=verify(target,key)
            print("P8_UNITS_CACHE_HIT",key)
        else:
            if shutil.disk_usage(root).free<5*1024**3+LIMIT or size_tree(gens)>2*1024**3-LIMIT:
                raise RuntimeError("Reference cache space guard; existing generation preserved")
            with tempfile.TemporaryDirectory(prefix=".stage-",dir=root) as temp:
                work=Path(temp)
                batch=work/"generation"
                for sub in ("models","source","previews"):
                    (batch/sub).mkdir(parents=True,exist_ok=True)
                entries=[]
                for name in MODELS:
                    raw=work/(name+".glb")
                    hit=restore(asset_cache,name,recipe,VIEWS,work)
                    if not hit:
                        seeded=seed_from_current(root,name,recipe,"unit_redesign.py",VIEWS,work,verify)
                        if not seeded:
                            subprocess.run([blender,"--background","--factory-startup","--python-exit-code","1",
                                "--python",str(HERE/"unit_redesign.py"),"--","--variant",name.removeprefix("p8_"),"--output",str(raw)],check=True,timeout=600)
                    stats=validate(raw)
                    assert set(stats["animations"])==({"Idle","Attack"} if name=="p8_starter-commander" else {"Idle","Move"}),stats
                    for view,pixels in VIEWS.items():check_png(work/name/(view+".png"),pixels)
                    if not hit:store(asset_cache,name,recipe,VIEWS,work)
                    dest=batch/"models"/raw.name
                    raw.rename(dest)
                    hashes={}
                    for suffix in (".blend",".json"):
                        f=batch/"source"/(name+suffix)
                        raw.with_suffix(suffix).rename(f)
                        hashes[suffix]=digest(f)
                    previews=batch/"previews"/name
                    (work/name).rename(previews)
                    for view,pixels in VIEWS.items():
                        f=previews/(view+".png")
                        check_png(f,pixels); hashes[view]=digest(f)
                    report=json.loads((batch/"source"/(name+".json")).read_text())
                    entries.append({"file":dest.name,"bytes":dest.stat().st_size,"sha256":digest(dest),
                        "source_sha256":hashes[".blend"],"files":hashes,**stats,"report":report})
                if size_tree(batch)>LIMIT:
                    raise RuntimeError("Reference batch over budget")
                manifest={"schema":1,"generation":key,"built_revision":args.revision,"fingerprint":fingerprint,"models":entries}
                atomic_json(batch/"manifest.json",manifest)
                verify(batch,key)
                probe=work/"probe"
                probe.mkdir()
                (probe/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Tower reference validation"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n')
                shutil.copyfile(HERE/"probe.gd",probe/"probe.gd")
                env=dict(os.environ,TOWER_REF_MODELS=str(batch/"models"),XDG_DATA_HOME=str(work/"data"),XDG_CONFIG_HOME=str(work/"config"),XDG_CACHE_HOME=str(work/"cache"))
                # Fail fast if a deferred script error leaves the main loop alive;
                # retain subprocess diagnostics even when the wall-clock limit fires.
                try:
                    result=subprocess.run([godot,"--headless","--path",str(probe),"--quit-after","600","--script","res://probe.gd"],
                        env=env,capture_output=True,text=True,timeout=120)
                except subprocess.TimeoutExpired as exc:
                    for stream in (exc.stdout,exc.stderr):
                        if stream:
                            print(stream.decode("utf-8",errors="replace") if isinstance(stream,bytes) else stream,flush=True)
                    raise
                print(result.stdout,flush=True);print(result.stderr,flush=True)
                assert result.returncode==0 and "P8_UNITS_IMPORT_OK count=7" in result.stdout and "SCRIPT ERROR" not in result.stderr and "SCRIPT ERROR" not in result.stdout
                os.rename(batch,target)
            print("P8_UNITS_BUILT",key)
        atomic_json(root/"current.json",{"schema":1,"generation":key,"verified_revision":args.revision,"models":manifest["models"]})
        for e in manifest["models"]:
            print("P8_UNITS_REPORT",json.dumps(e["report"]), "GLB_SHA256",e["sha256"])
        print("P8_UNITS_CATALOG_READY count=7",key)

if __name__=="__main__":
    main()
