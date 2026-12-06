"""Generate and independently inspect ten draft Blender rig templates in private cache."""
import argparse
import fcntl
import hashlib
import json
import math
import os
from pathlib import Path
import shutil
import struct
import subprocess
import tempfile

HERE=Path(__file__).resolve().parent
CONTRACTS=HERE.parent/"workspace/rig_contracts.json"

def require(ok,message):
    if not ok:raise RuntimeError(message)
def digest(p):
    with p.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def canonical(o):return json.dumps(o,indent=2,sort_keys=True)+"\n"
def verify_glb(path,f):
    raw=path.read_bytes()
    require(20<=len(raw)<=8*1024*1024,"Unexpected GLB size")
    magic,version,total,n,kind=struct.unpack_from("<5I",raw)
    require((magic,version,total,kind)==(0x46546c67,2,len(raw),0x4e4f534a) and 20+n+8<=len(raw),"GLB header")
    d=json.loads(raw[20:20+n]);size,kind=struct.unpack_from("<2I",raw,20+n)
    data=raw[28+n:]
    require(kind==0x004e4942 and len(data)==size,"GLB binary")
    require(len(d["skins"])==1 and not d.get("animations") and len(d["meshes"])==1,"Expected one rest-only proxy skin")
    nodes=d["nodes"];skin=d["skins"][0];indices=skin["joints"];names={nodes[i]["name"]:i for i in indices}
    require(len(names)==len(indices)==len(f["joints"]) and set(names)=={j["name"] for j in f["joints"]},"Skin joint names")
    parent={}
    for i,node in enumerate(nodes):
        for c in node.get("children",[]):
            require(c not in parent,"Multiple parents");parent[c]=i
    members=set(indices)
    for j in f["joints"]:
        p=parent.get(names[j["name"]]);seen=set()
        while p is not None and p not in members:
            require(p not in seen,"Hierarchy cycle");seen.add(p);p=parent.get(p)
        require((nodes[p]["name"] if p is not None else None)==j["parent"],"Joint parent mismatch "+j["name"])
    def read(i,types,width):
        a=d["accessors"][i];v=d["bufferViews"][a["bufferView"]]
        require(a["componentType"] in types and not a.get("sparse") and v["buffer"]==0,"Unsupported accessor")
        fmt={5121:"B",5123:"H",5126:"f"}[a["componentType"]];row=struct.Struct("<"+fmt*width)
        start=v.get("byteOffset",0)+a.get("byteOffset",0);stride=v.get("byteStride",row.size)
        require(a["count"]>0 and stride>=row.size and start>=v.get("byteOffset",0) and start+(a["count"]-1)*stride+row.size<=min(len(data),v.get("byteOffset",0)+v["byteLength"]),"Accessor range")
        return [row.unpack_from(data,start+k*stride) for k in range(a["count"])]
    ib=read(skin["inverseBindMatrices"],(5126,),16)
    require(len(ib)==len(indices) and all(math.isfinite(x) for row in ib for x in row),"Invalid inverse binds")
    used=set();count=0
    for prim in d["meshes"][0]["primitives"]:
        attr=prim["attributes"];joints=read(attr["JOINTS_0"],(5121,5123),4);weights=read(attr["WEIGHTS_0"],(5126,),4)
        require(len(joints)==len(weights)==d["accessors"][attr["POSITION"]]["count"],"Skin accessor count")
        for js,ws in zip(joints,weights):
            require(all(math.isfinite(w) and 0<=w<=1 for w in ws) and abs(sum(ws)-1)<1e-5,"Weight sum")
            active=[j for j,w in zip(js,ws) if w>1e-6]
            require(len(active)==1 and active[0]<len(indices) and abs(max(ws)-1)<1e-5,"Expected single rigid weight")
            used.add(active[0]);count+=1
    require(used==set(range(len(indices))),"Unweighted template joint")
    return {"joints":len(indices),"exported_vertices":count,"all_joints_weighted":True,"rest_only":True}

def inventory(root):
    return {p.name:{"bytes":p.stat().st_size,"sha256":digest(p)} for p in sorted(root.iterdir()) if p.is_file() and p.name!="manifest.json"}

def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    blender=Path(os.environ["BLENDER_BIN"]).resolve()
    version=subprocess.check_output([str(blender),"--version"],text=True,timeout=15).splitlines()[0]
    require(version.startswith("Blender 4.5.1"),"Unexpected Blender version")
    contracts=json.loads(CONTRACTS.read_text());families=contracts["families"]
    require(len(families)==10 and len({f["id"] for f in families})==10,"Expected ten families")
    fp={"schema":1,"blender":version,"contracts_sha256":digest(CONTRACTS),"generator_sha256":digest(HERE/"generate.py"),"validator_sha256":digest(Path(__file__)),"scale":1}
    key=hashlib.sha256(canonical(fp).encode()).hexdigest()
    root=a.cache.resolve()/"rig-template-library";gens=root/"generations";gens.mkdir(parents=True,exist_ok=True);dest=gens/key
    with (root/"build.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        if not dest.exists():
            with tempfile.TemporaryDirectory(prefix=".build-",dir=root) as td:
                work=Path(td);home=work/"home";home.mkdir()
                env={"PATH":"/usr/bin:/bin","HOME":str(home),"XDG_CONFIG_HOME":str(home/"config"),"XDG_CACHE_HOME":str(home/"cache"),"XDG_DATA_HOME":str(home/"data"),"LANG":"C.UTF-8"}
                out=work/"templates"
                subprocess.run([str(blender),"--background","--factory-startup","--disable-autoexec","--python-exit-code","1","--python",str(HERE/"generate.py"),"--","--output",str(out)],env=env,check=True,timeout=180)
                expected={f["id"]+ext for f in families for ext in (".blend",".glb")}
                require(set(inventory(out))==expected,"Unexpected template outputs")
                reports={}
                for f in families:
                    name=f["id"];blend=out/(name+".blend")
                    require(blend.stat().st_size>1024,"Missing Blender source")
                    reports[name]=verify_glb(out/(name+".glb"),f)
                manifest={"schema":1,"generation":key,"revision":a.revision,"fingerprint":fp,"prototype_only":True,"animation_ready":False,"game_approved":False,"reports":reports,"files":inventory(out)}
                (out/"manifest.json").write_text(canonical(manifest));os.rename(out,dest)
        manifest=json.loads((dest/"manifest.json").read_text())
        require(manifest["generation"]==key and manifest["fingerprint"]==fp and manifest["files"]==inventory(dest),"Template generation integrity")
        for f in families:require(verify_glb(dest/(f["id"]+".glb"),f)==manifest["reports"][f["id"]],"Template report drift")
        fd,tmp=tempfile.mkstemp(prefix=".current-",dir=root)
        with os.fdopen(fd,"w") as file:file.write(canonical({"schema":1,"generation":key,"manifest_sha256":digest(dest/"manifest.json")}))
        os.replace(tmp,root/"current.json")
    print("RS_MECHANICAL_LIBRARY_READY",key,"families="+str(len(families)),json.dumps(manifest["reports"],sort_keys=True),flush=True)

if __name__=="__main__":main()
