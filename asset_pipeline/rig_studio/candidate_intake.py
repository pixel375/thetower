"""Explicit local candidate intake; validated preview, never game approval."""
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
import tempfile

HERE=Path(__file__).resolve().parent
MAX=32*1024*1024
def require(ok,msg):
    if not ok:raise RuntimeError(msg)
def digest(p):
    with p.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def canonical(d):return json.dumps(d,sort_keys=True,indent=2,allow_nan=False)+"\n"
def load(p):
    require(p.is_file() and p.resolve()==p and p.stat().st_size<2*1024*1024,"Unsafe JSON "+str(p))
    return json.loads(p.read_text())
def inspect(p):
    b=p.read_bytes()
    require(28<=len(b)<=MAX,"GLB size")
    magic,version,total,n,kind=struct.unpack_from("<5I",b)
    require((magic,version,total,kind)==(0x46546c67,2,len(b),0x4e4f534a) and 20+n+8<=len(b),"Invalid GLB header")
    d=json.loads(b[20:20+n]);size,kind=struct.unpack_from("<2I",b,20+n)
    require(kind==0x004e4942 and 28+n+size==len(b),"Invalid binary chunk")
    require(len(d.get("buffers",[]))==1 and 0<d["buffers"][0]["byteLength"]<=size,"Embedded buffer required")
    require(not any("uri" in x for table in ("buffers","images") for x in d.get(table,[])),"External URI rejected")
    require(not d.get("cameras") and "KHR_lights_punctual" not in d.get("extensions",{}),"Camera/light rejected")
    require(not set(d.get("extensionsRequired",[]))&{"KHR_draco_mesh_compression","EXT_meshopt_compression","KHR_texture_basisu"},"Compressed GLB unsupported")
    require(0<len(d.get("nodes",[]))<=2000 and len(d.get("skins",[]))==1,"One skin and at most 2000 nodes required")
    clips=[x.get("name") for x in d.get("animations",[])]
    require(0<len(clips)<=32 and all(isinstance(c,str) and re.fullmatch(r"[A-Za-z][A-Za-z0-9_ -]{0,63}",c) and c!="RESET" for c in clips) and len(set(clips))==len(clips),"Explicit unique clip names required")
    vertices=triangles=0
    for mesh in d.get("meshes",[]):
        for prim in mesh["primitives"]:
            require(prim.get("mode",4)==4,"Triangles required")
            pos=d["accessors"][prim["attributes"]["POSITION"]]["count"]
            require(type(pos) is int and pos>0,"Invalid position count")
            vertices+=pos
            count=d["accessors"][prim["indices"]]["count"] if "indices" in prim else pos
            require(type(count) is int and count>0 and count%3==0,"Invalid triangle count")
            triangles+=count//3
    require(0<vertices<=250000 and 0<triangles<=500000,"Geometry limits")
    return {"clips":sorted(clips),"vertices":vertices,"triangles":triangles}
def run(args,env,timeout):
    p=subprocess.run(args,env=env,capture_output=True,text=True,timeout=timeout)
    require(p.returncode==0 and "SCRIPT ERROR" not in p.stderr and "ERROR:" not in p.stderr,"Validation failed: "+p.stdout[-2000:]+p.stderr[-4000:])
    return p.stdout
def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);p.add_argument("--family",required=True);p.add_argument("--model",type=Path,required=True);p.add_argument("--name",required=True);p.add_argument("--origin",choices=["codex","rig-studio"],required=True);p.add_argument("--source-sha256");p.add_argument("--bake-fps",type=int,choices=[30,60,120],default=30);a=p.parse_args()
    require(re.fullmatch(r"[a-z0-9][a-z0-9_-]{0,63}",a.name),"Use a short lowercase asset ID")
    require(a.origin!="rig-studio" or a.source_sha256 is not None,"Correction requires original source SHA256")
    require(a.source_sha256 is None or re.fullmatch(r"[a-f0-9]{64}",a.source_sha256),"Invalid source SHA256")
    contract=HERE/"workspace"/"rig_contracts.json";data=load(contract);family=next((f for f in data["families"] if f["id"]==a.family),None)
    require(family is not None,"Unknown family")
    src=a.model.absolute();require(src.is_file() and src.resolve()==src and 28<=src.stat().st_size<=MAX,"Unsafe local GLB")
    root=a.cache.resolve()/"rig-candidate-inbox";root.mkdir(parents=True,exist_ok=True);require(root.resolve()==root,"Unsafe inbox")
    gens=root/"generations";gens.mkdir(exist_ok=True);require(gens.resolve()==gens,"Unsafe generations")
    require(shutil.disk_usage(root).free>5*1024**3+MAX,"Keep 5 GiB free")
    with (root/"intake.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        with tempfile.TemporaryDirectory(prefix=".intake-",dir=root) as tmp:
            work=Path(tmp);batch=work/"batch";batch.mkdir();model=batch/"model.glb";shutil.copyfile(src,model)
            sha=digest(model);require(digest(src)==sha,"Source changed during copy")
            require(a.source_sha256!=sha,"Correction is identical to source")
            stats=inspect(model)
            home=work/"home";home.mkdir()
            node=shutil.which("node");require(node and subprocess.check_output([node,"--version"],text=True).startswith("v24."),"Node 24 required")
            godot=Path(os.environ["GODOT_STUDIO_BIN"]).resolve()
            env={"PATH":"/usr/bin:/bin","HOME":str(home),"XDG_DATA_HOME":str(home/"data"),"XDG_CONFIG_HOME":str(home/"config"),"XDG_CACHE_HOME":str(home/"cache"),"LANG":"C.UTF-8"}
            version=run([str(godot),"--version"],env,15).strip();require(version.startswith("4.7.2.stable"),"Godot version")
            structural=json.loads(run([node,str(HERE/"workspace/check_rig_contract.mjs"),a.family,str(model)],env,30));require(structural["pass"] is True,"Rig contract")
            project=work/"probe";project.mkdir();(project/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Candidate preview QA"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n')
            probe=HERE/"candidate_probe.gd";shutil.copyfile(probe,project/"probe.gd")
            output=run([str(godot),"--headless","--path",str(project),"--quit-after","600","--script","res://probe.gd"],{**env,"RS_INTAKE_GLB":str(model),"RS_INTAKE_FPS":str(a.bake_fps),"RS_INTAKE_CLIPS":json.dumps(stats["clips"])},120)
            lines=[s.removeprefix("RS_INTAKE_NATIVE_OK ") for s in output.splitlines() if s.startswith("RS_INTAKE_NATIVE_OK ")]
            require(len(lines)==1,"Native report missing");native=json.loads(lines[0]);require(set(native["clips"])==set(stats["clips"]) and native["bake_fps"]==a.bake_fps,"Native report mismatch")
            require(digest(src)==sha,"Original changed during validation")
            receipt={"schema":1,"prototype_only":True,"runtime_approved":False,"visual_approval":False,"id":a.name,"origin":a.origin,"source_sha256":a.source_sha256,"family":a.family,"sha256":sha,"bytes":model.stat().st_size,"bake_fps":a.bake_fps,"stats":stats,"structural":structural,"native":native,"godot":version,"contract_sha256":digest(contract),"probe_sha256":digest(probe),"scope":"Structural contract and native sampled finite poses only; no contact, loop quality, deformation, source lineage or visual approval."}
            key=hashlib.sha256(canonical(receipt).encode()).hexdigest();receipt["generation"]=key
            (batch/"manifest.json").write_text(canonical(receipt));dest=gens/key
            index=root/"index.json";rows=load(index)["entries"] if index.exists() else []
            require(isinstance(rows,list) and len(rows)<=32 and all(isinstance(r,dict) and re.fullmatch(r"[a-f0-9]{64}",r.get("generation","")) for r in rows),"Invalid inbox index")
            # Keep prior candidate revisions; exact repeat is idempotent.
            if dest.exists():
                require(dest.resolve()==dest and load(dest/"manifest.json")==receipt and digest(dest/"model.glb")==sha,"Immutable generation drift")
            else:os.rename(batch,dest)
            entry={"generation":key,"manifest_sha256":digest(dest/"manifest.json")}
            if entry not in rows:
                require(not any(r["generation"]==key for r in rows) and len(rows)<32,"Inbox full or conflicting entry; no automatic deletion")
                rows.append(entry)
            fd,temp=tempfile.mkstemp(prefix=".index-",dir=root)
            with os.fdopen(fd,"w") as f:f.write(canonical({"schema":1,"entries":rows}))
            os.replace(temp,index)
    print("RS_CANDIDATE_INTAKE_OK",key,sha,flush=True)
if __name__=="__main__":main()
