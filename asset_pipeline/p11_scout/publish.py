"""Verify exact supplied GLB and publish static optimization batch locally.
Source stays on the Deck; no raw model in Git or active game directory.
"""
import argparse
import fcntl
import hashlib
import json
import os
from pathlib import Path
import shutil
import struct
import subprocess
import tempfile

HERE=Path(__file__).resolve().parent
SHA="b032cbda4bc183e75f54330e9d729ada52312b66baaa8defe3748d2bc278f9f3"
NAME="Meshy_AI_Crimson_Iron_Prowler_20261206_texture.glb"
SIZE=18879488
TARGETS=(0,3000,6000,12000)
VIEWS={"close":512,"normal":384,"far":384,"icon64":64,"icon32":32}
def require(ok,msg):
    if not ok:raise RuntimeError(msg)
def digest(path):
    with path.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def source_ok(p):
    return p.is_file() and not p.is_symlink() and p.stat().st_size==SIZE and digest(p)==SHA
def inventory(root):
    out={}
    for p in sorted(root.rglob("*")):
        require(not p.is_symlink(),"Unexpected symlink")
        if p.is_file() and p.name!="manifest.json":
            out[str(p.relative_to(root))]={"sha256":digest(p),"bytes":p.stat().st_size}
    return out
def glb_stats(p):
    with p.open("rb") as f:
        magic,version,size,length,kind=struct.unpack("<4sIIII",f.read(20))
        require(magic==b"glTF" and version==2 and size==p.stat().st_size and kind==0x4e4f534a,"GLB header")
        d=json.loads(f.read(length))
    require(not d.get("animations") and not d.get("skins") and not d.get("cameras"),"Static-only contract")
    tris=0
    for mesh in d["meshes"]:
        for prim in mesh["primitives"]:
            require(prim.get("mode",4)==4 and "TEXCOORD_0" in prim["attributes"],"Triangle/UV contract")
            tris+=d["accessors"][prim["indices"]]["count"]//3 if "indices" in prim else d["accessors"][prim["attributes"]["POSITION"]]["count"]//3
    require(len(d["meshes"])==1 and len(d["materials"])==1,"Mesh/material roster")
    m=d["materials"][0];pbr=m["pbrMetallicRoughness"]
    require("baseColorTexture" in pbr and "metallicRoughnessTexture" in pbr and "normalTexture" in m,"PBR texture maps missing")
    require(all("bufferView" in im and "uri" not in im for im in d["images"]),"Texture must be embedded")
    return tris
def main():
    p=argparse.ArgumentParser()
    p.add_argument("--cache",type=Path,required=True)
    p.add_argument("--source",type=Path)
    p.add_argument("--revision",required=True)
    a=p.parse_args()
    cache=a.cache.resolve();archive=cache/"p11-sources"/"scout"/SHA
    src=archive/"source.glb"
    if not source_ok(src):
        # Only inspect the exact supplied filename, never scan Downloads.
        candidate=a.source if a.source else Path.home()/"Downloads"/NAME
        require(source_ok(candidate),"P11_SOURCE_REQUIRED: exact original GLB must be placed at "+str(candidate)+" or passed --source")
        archive.mkdir(parents=True,exist_ok=True)
        require(not src.exists() and not src.is_symlink(),"Refusing to replace existing source archive")
        tmp=archive/"source.glb.tmp"
        require(not tmp.exists(),"Unexpected temporary source")
        shutil.copyfile(candidate,tmp)
        require(source_ok(tmp),"Source copy integrity")
        os.rename(tmp,src)
    require(glb_stats(src)==254878,"Original geometry mismatch")
    blender=os.environ["BLENDER_BIN"];godot=os.environ["GODOT_STUDIO_BIN"]
    bv=subprocess.check_output([blender,"--version"],text=True).splitlines()[0]
    gv=subprocess.check_output([godot,"--version"],text=True).strip()
    require(bv=="Blender 4.5.1 LTS" and gv.startswith("4.7.2.stable"),"Unexpected toolchain")
    fingerprint={"source_sha256":SHA,"targets":TARGETS,"blender":bv,"godot":gv,
        "inputs":{str(f.relative_to(HERE.parent)):digest(f) for f in [HERE/"finish.py",HERE/"probe.gd",HERE/"publish.py",HERE.parent/"p8_environment"/"environment_redesign.py"]}}
    key=hashlib.sha256(json.dumps(fingerprint,sort_keys=True).encode()).hexdigest()
    root=cache/"p11-scout-static";gens=root/"generations";gens.mkdir(parents=True,exist_ok=True)
    with (root/"catalog.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        dest=gens/key
        if dest.exists():
            manifest=json.loads((dest/"manifest.json").read_text())
            require(manifest["generation"]==key and inventory(dest)==manifest["files"],"Existing generation integrity")
            print("P11_STATIC_CACHE_HIT",key)
        else:
            require(shutil.disk_usage(root).free>5*1024**3+512*1024**2,"Disk reserve")
            with tempfile.TemporaryDirectory(prefix=".stage-",dir=root) as temp:
                work=Path(temp);batch=work/"batch";batch.mkdir()
                reports=[]
                for target in TARGETS:
                    out=batch/str(target)
                    subprocess.run([blender,"--background","--factory-startup","--python-exit-code","1",
                        "--python",str(HERE/"finish.py"),"--","--source",str(src),"--output",str(out),"--target",str(target)],check=True,timeout=900)
                    report=json.loads((out/"report.json").read_text())
                    require(report["target"]==target and report["status"]=="STATIC_EXPERIMENT_NOT_RIGGED","Report contract")
                    if target:
                        count=glb_stats(out/"scout.glb")
                        require(target*.85<=count<=target*1.02,"Exported triangle count")
                        report["exported_triangles"]=count
                    for view,pixels in VIEWS.items():
                        with (out/"views"/(view+".png")).open("rb") as f:header=f.read(24)
                        require(header[:8]==b"\x89PNG\r\n\x1a\n" and struct.unpack(">II",header[16:24])==(pixels,pixels),"Preview dimensions")
                    reports.append(report)
                probe=work/"probe";probe.mkdir()
                (probe/"project.godot").write_text('config_version=5\n[application]\nconfig/name="P11 static scout review"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n')
                shutil.copyfile(HERE/"probe.gd",probe/"probe.gd")
                env=dict(os.environ,P11_PROBE_ROOT=str(batch),XDG_DATA_HOME=str(work/"data"),XDG_CONFIG_HOME=str(work/"config"),XDG_CACHE_HOME=str(work/"cache"))
                result=subprocess.run([godot,"--headless","--path",str(probe),"--quit-after","600","--script","res://probe.gd"],env=env,capture_output=True,text=True,timeout=120)
                print(result.stdout,result.stderr,flush=True)
                require(result.returncode==0 and "P11_STATIC_IMPORT_OK count=3" in result.stdout and "ERROR:" not in result.stdout+result.stderr,"Native static validation")
                require(source_ok(src),"Original source changed")
                manifest={"schema":1,"generation":key,"verified_revision":a.revision,"prototype_only":True,"visual_approval":False,
                    "animation_ready":False,"provenance":{"provider":"Meshy","model":"6 (owner reported)","license":"pending verification","source_sha256":SHA},
                    "fingerprint":fingerprint,"reports":reports,"files":inventory(batch)}
                (batch/"manifest.json").write_text(json.dumps(manifest,indent=2)+"\n")
                os.rename(batch,dest)
        fd,tmp=tempfile.mkstemp(prefix=".pointer-",dir=root)
        with os.fdopen(fd,"w") as f:json.dump({"schema":1,"generation":key},f)
        os.replace(tmp,root/"current.json")
    print("P11_STATIC_READY count=3",key,flush=True)
if __name__=="__main__":main()
