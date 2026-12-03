"""Publish immutable LOD candidates for six benchmark references only.
Existing full detail catalogs never change. No automatic runtime approval.
"""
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
sys.path.insert(0,str(HERE.parent/"review"))
from audit import audit,atomic,require,digest,read_json
from glb import inspect,MAX_GLB

ASSETS=("ref01_starter_A","ref02_lumber","ref03_raw-warehouse","ref04_scout","ref04_vegetation","ref05_tower-industrial")
LEVELS={"lod1":.5,"lod2":.25}
LIMIT=512*1024**2

def gltf(raw):
    return json.loads(raw[20:20+struct.unpack_from("<I",raw,12)[0]])

def verify_model(source,path):
    raw=source.read_bytes();lod=path.read_bytes()
    a,b=gltf(raw),gltf(lod)
    for k in ("nodes","scenes","scene","animations","materials","textures","images","samplers"):
        require(a.get(k)==b.get(k),"LOD changed original "+k)
    # Old animation accessors and texture views remain byte-identical.
    for k in ("accessors","bufferViews"):
        require(a[k]==b[k][:len(a[k])],"LOD rewrote original "+k)
    off=28+struct.unpack_from("<I",raw,12)[0]
    lod_off=28+struct.unpack_from("<I",lod,12)[0]
    require(raw[off:]==lod[lod_off:lod_off+len(raw)-off],"LOD changed original BIN bytes")
    original,reduced=inspect(raw),inspect(lod)
    require(0<reduced["triangles"]<original["triangles"],"LOD failed to reduce")
    require(original["surfaces"]==reduced["surfaces"],"LOD lost material surfaces")
    return original["triangles"],reduced["triangles"]

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--root",type=Path,required=True)
    p.add_argument("--revision",required=True)
    args=p.parse_args()
    cache=args.root.resolve()
    require(re.fullmatch("[0-9a-f]{40}",args.revision),"Revision")
    rows={r["asset_id"]:r for r in audit(cache)["assets"]}
    sources={}
    for asset in ASSETS:
        r=rows[asset]
        sources[asset]=dict(catalog=r["catalog"],generation=r["generation"],sha256=r["glb_sha256"])
    blender=os.environ["BLENDER_BIN"];godot=os.environ["GODOT_STUDIO_BIN"]
    recipe={"schema":1,"sources":sources,"levels":LEVELS,
        "blender":subprocess.check_output([blender,"--version"],text=True,timeout=20).splitlines()[0],
        "godot":subprocess.check_output([godot,"--version"],text=True,timeout=20).strip(),
        "code":{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(HERE.iterdir()) if p.suffix in (".py",".gd")}}
    key=hashlib.sha256(json.dumps(recipe,sort_keys=True).encode()).hexdigest()
    root=cache/"lod-catalog";gens=root/"generations";gens.mkdir(parents=True,exist_ok=True)
    require(root.resolve()==root and gens.resolve()==gens,"Unsafe LOD catalog")
    with (root/"catalog.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        dest=gens/key
        if dest.exists():
            manifest=read_json(root,dest/"manifest.json")
            require(manifest["generation"]==key and manifest["recipe"]==recipe,"LOD cache metadata")
        else:
            require(shutil.disk_usage(root).free>5*1024**3+LIMIT,"LOD disk reserve")
            require(sum(p.stat().st_size for p in gens.rglob("*") if p.is_file())<2*1024**3-LIMIT,"LOD retention guard")
            with tempfile.TemporaryDirectory(prefix=".lod-stage-",dir=root) as tmp:
                work=Path(tmp);batch=work/"generation";batch.mkdir();(batch/"models").mkdir()
                entries=[]
                for asset in ASSETS:
                    src=sources[asset]
                    source=cache/src["catalog"]/"generations"/src["generation"]/"models"/(asset+".glb")
                    require(digest(cache,source)==src["sha256"],"Source changed")
                    last=None
                    for level,ratio in LEVELS.items():
                        path=batch/"models"/(asset+"_"+level+".glb")
                        subprocess.run([blender,"--background","--factory-startup","--python-exit-code","1",
                            "--python",str(HERE/"generate.py"),"--","--input",str(source),"--output",str(path),"--ratio",str(ratio)],
                            check=True,timeout=180)
                        require(path.stat().st_size<=MAX_GLB,"LOD exceeds GLB size cap")
                        before,after=verify_model(source,path)
                        require(after<=before*.85 if level=="lod1" else after<=before*.70,"Insufficient LOD reduction")
                        if last is not None:require(after<last,"LOD2 must reduce LOD1")
                        last=after
                        entries.append({"asset":asset,"level":level,"file":path.name,"bytes":path.stat().st_size,
                            "sha256":digest(batch,path),"source":src,"original_triangles":before,"triangles":after})
                require(sum(p.stat().st_size for p in batch.rglob("*") if p.is_file())<=LIMIT,"LOD batch over budget")
                manifest={"schema":1,"generation":key,"built_revision":args.revision,"recipe":recipe,"models":entries}
                atomic(batch/"manifest.json",json.dumps(manifest,indent=2))
                probe=work/"probe";probe.mkdir()
                (probe/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Tower LOD validation"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n')
                shutil.copyfile(HERE/"probe.gd",probe/"probe.gd")
                env=dict(os.environ,TOWER_LOD_BATCH=str(batch),TOWER_BUILD_CACHE=str(cache),XDG_DATA_HOME=str(work/"data"))
                try:
                    res=subprocess.run([godot,"--headless","--path",str(probe),"--script","res://probe.gd"],env=env,
                        capture_output=True,text=True,timeout=90)
                except subprocess.TimeoutExpired as exc:
                    print(exc.stdout,exc.stderr,flush=True);raise
                print(res.stdout,res.stderr,flush=True)
                require(res.returncode==0 and "LOD_IMPORT_OK count=12" in res.stdout and "SCRIPT ERROR" not in res.stderr,"LOD native import")
                os.rename(batch,dest)
        require(len(manifest["models"])==12,"LOD manifest count")
        for entry in manifest["models"]:
            src=entry["source"]
            require(src==sources[entry["asset"]],"Stale LOD source")
            path=dest/"models"/entry["file"]
            source=cache/src["catalog"]/"generations"/src["generation"]/"models"/(entry["asset"]+".glb")
            require(digest(root,path)==entry["sha256"] and path.stat().st_size==entry["bytes"],"LOD hash mismatch")
            before,after=verify_model(source,path)
            require((before,after)==(entry["original_triangles"],entry["triangles"]),"LOD triangle mismatch")
            print("LOD_REPORT",json.dumps(entry),flush=True)
        atomic(root/"current.json",json.dumps({"schema":1,"generation":key,"models":manifest["models"]},indent=2))
        print("LOD_CATALOG_READY count=12",key)

if __name__=="__main__":main()
