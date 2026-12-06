"""Intake only the owner-authorized local P11 Scout rig. No game changes."""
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
STATIC_GEN="7949bb6deec423f486ce09c830c775b229f2a876584463505cf6a52626302166"
MAX=32*1024**2
V1_GEN="f0634b9975523cc7fbfc0926ef9c5c28ea4bc54397d07339fc83eefa9277b5dc"
def require(ok,msg):
    if not ok:raise RuntimeError(msg)
def digest(p):
    with p.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def canonical(data):return json.dumps(data,sort_keys=True,indent=2)+"\n"
def glb(p):
    require(p.is_file() and p.resolve()==p and 20<=p.stat().st_size<=MAX,"Unsafe GLB "+str(p))
    b=p.read_bytes()
    magic,version,total,n,kind=struct.unpack_from("<4sIIII",b)
    require(magic==b"glTF" and version==2 and total==len(b) and kind==0x4e4f534a,"Invalid GLB header")
    data=json.loads(b[20:20+n])
    size,kind=struct.unpack_from("<II",b,20+n)
    require(kind==0x004e4942 and 28+n+size==len(b),"Invalid binary chunk")
    binary=b[28+n:]
    require(not data.get("cameras") and not any("uri" in x for table in ("buffers","images") for x in data.get(table,[])),"External URI or camera")
    require(not data.get("extensions",{}).get("KHR_lights_punctual"),"Imported lights")
    tris=0
    for mesh in data["meshes"]:
        for prim in mesh["primitives"]:
            require(prim.get("mode",4)==4 and "TEXCOORD_0" in prim["attributes"],"Triangle/UV contract")
            tris+=data["accessors"][prim["indices"]]["count"]//3 if "indices" in prim else data["accessors"][prim["attributes"]["POSITION"]]["count"]//3
    require(len(data["materials"])==1,"Expected one source material")
    m=data["materials"][0];pbr=m["pbrMetallicRoughness"]
    def image_hash(record):
        texture=data["textures"][record["index"]]
        image=data["images"][texture["source"]]
        view=data["bufferViews"][image["bufferView"]]
        off=view.get("byteOffset",0);end=off+view["byteLength"]
        require(view.get("buffer",0)==0 and 0<=off<end<=len(binary),"Image bounds")
        return hashlib.sha256(binary[off:end]).hexdigest()
    maps={"color":image_hash(pbr["baseColorTexture"]),"metallic_roughness":image_hash(pbr["metallicRoughnessTexture"]),"normal":image_hash(m["normalTexture"])}
    return data,tris,maps

def inspect(p,reference_maps):
    data,tris,maps=glb(p)
    require(tris==6000,"Expected Codex 6000 triangles")
    names=[x.get("name") for x in data.get("animations",[])]
    require(sorted(names)==["Idle","Move"],"Expected Idle and Move clips")
    require(maps==reference_maps,"Embedded PBR image bytes differ from static baseline")
    for anim in data["animations"]:
        require(anim.get("channels") and anim.get("samplers"),"Empty animation")
    return {"triangles":tris,"clips":sorted(names),"textures":maps,"skinned":bool(data.get("skins"))}

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--cache",type=Path,required=True);p.add_argument("--source",type=Path)
    p.add_argument("--revision",required=True)
    a=p.parse_args()
    cache=a.cache.resolve()
    ref=cache/"p11-scout-static"/"generations"/STATIC_GEN
    manifest=json.loads((ref/"manifest.json").read_text())
    static=ref/"6000"/"scout.glb"
    require(manifest["generation"]==STATIC_GEN and digest(static)==manifest["files"]["6000/scout.glb"]["sha256"],"Static baseline integrity")
    _,tris,reference_maps=glb(static)
    require(tris==6000,"Static baseline triangles")
    source_root=Path.home()/"Applications"/"Tower-P11"/"scout-rig"
    require(source_root.is_dir() and source_root.resolve()==source_root,"P11_SOURCE_REQUIRED: "+str(source_root))
    # Never discover or select by recency; exact revision2 export only.
    source=source_root/"revision2"/"scout.glb"
    if a.source:
        require(a.source.absolute()==source,"Only exact revision2/scout.glb authorized")
    require(source.is_file() and source.resolve()==source,"P11_SOURCE_REQUIRED: "+str(source))
    stats=inspect(source,reference_maps)
    sha=digest(source)
    root=cache/"p11-studio-catalog";gens=root/"generations";gens.mkdir(parents=True,exist_ok=True)
    require(root.resolve()==root,"Unsafe catalog")
    require(shutil.disk_usage(root).free>5*1024**3+2*MAX,"Disk reserve")
    with (root/"catalog.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        with tempfile.TemporaryDirectory(prefix=".intake-",dir=root) as temp:
            work=Path(temp);batch=work/"batch";(batch/"models").mkdir(parents=True)
            prior=gens/V1_GEN
            old=json.loads((prior/"manifest.json").read_text())
            oldmeta=dict(old);oldmeta.pop("generation")
            require(old["generation"]==V1_GEN and hashlib.sha256(canonical(oldmeta).encode()).hexdigest()==V1_GEN and len(old["models"])==1,"Revision 1 manifest integrity")
            previous=old["models"][0]
            require(previous["id"]=="scout" and previous["file"]=="models/scout.glb" and previous["source_relative"]=="candidate/scout.glb","Revision 1 roster")
            oldglb=prior/"models"/"scout.glb"
            oldstats=inspect(oldglb,reference_maps)
            require(digest(oldglb)==previous["sha256"] and oldglb.stat().st_size==previous["bytes"],"Revision 1 model integrity")
            require(sha!=previous["sha256"],"Revision 2 is identical to revision 1")
            target=batch/"models"/"scout-r2.glb";shutil.copyfile(source,target)
            oldtarget=batch/"models"/"scout-r1.glb";shutil.copyfile(oldglb,oldtarget)
            require(digest(target)==sha and digest(oldtarget)==previous["sha256"],"Source copy drift")
            probe=work/"probe";probe.mkdir()
            (probe/"project.godot").write_text('config_version=5\n[application]\nconfig/name="P11 animated intake"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n')
            shutil.copyfile(HERE/"probe.gd",probe/"probe.gd")
            env=dict(os.environ,P11_SCOUT_GLB=str(target),XDG_DATA_HOME=str(work/"data"),XDG_CONFIG_HOME=str(work/"config"),XDG_CACHE_HOME=str(work/"cache"))
            godot=os.environ["GODOT_STUDIO_BIN"]
            version=subprocess.check_output([godot,"--version"],text=True).strip()
            require(version.startswith("4.7.2.stable"),"Unexpected Godot")
            for label,model_path in (("R2",target),("R1",oldtarget)):
                env["P11_SCOUT_GLB"]=str(model_path)
                result=subprocess.run([godot,"--headless","--path",str(probe),"--quit-after","600","--script","res://probe.gd"],env=env,capture_output=True,text=True,timeout=120)
                print(result.stdout,result.stderr,flush=True)
                require(result.returncode==0 and "P11_ANIMATED_IMPORT_OK clips=2" in result.stdout and "ERROR:" not in result.stdout+result.stderr,"Animated candidate native validation "+label)
                print("P11_REVISION_NATIVE_OK",label,flush=True)
            row={"id":"scout-r2","title":"P11 / Enemies / Scout - revision 2","file":"models/scout-r2.glb","sha256":sha,"bytes":target.stat().st_size,**stats,
                 "source":"local Codex output","source_relative":str(source.relative_to(source_root)),"profile":"quadruped","license":"pending","visual_approval":False,"native_preview_validated":True,"runtime_approved":False}
            previous=dict(previous,id="scout-r1",title="P11 / Enemies / Scout - revision 1 (comparison)",file="models/scout-r1.glb")
            meta={"schema":1,"prototype_only":True,"visual_approval":False,"revision":a.revision,"baseline_static_generation":STATIC_GEN,
                  "prior_catalog":V1_GEN,"godot":version,"probe_sha256":digest(HERE/"probe.gd"),"models":[row,previous]}
            key=hashlib.sha256(canonical(meta).encode()).hexdigest()
            meta["generation"]=key
            (batch/"manifest.json").write_text(canonical(meta))
            dest=gens/key
            if dest.exists():
                require((dest/"manifest.json").read_text()==canonical(meta) and all(digest(dest/item["file"])==item["sha256"] for item in meta["models"]),"Generation drift")
            else:os.rename(batch,dest)
            require(digest(source)==sha,"Original changed")
            fd,tmp=tempfile.mkstemp(prefix=".pointer-",dir=root)
            with os.fdopen(fd,"w") as f:f.write(canonical({"schema":1,"generation":key,"manifest_sha256":digest(dest/"manifest.json")}))
            os.replace(tmp,root/"current.json")
    print("P11_SCOUT_INTAKE_READY count=2",key,"source="+str(source.relative_to(source_root)),flush=True)
if __name__=="__main__":main()
