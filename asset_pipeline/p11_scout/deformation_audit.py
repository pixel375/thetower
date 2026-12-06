"""Read-only production Scout comparison: exact R2 and previously published gait candidate."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import fcntl
from gltf_rest_witness import rest_points,selftest

HERE=Path(__file__).resolve().parent
R2="537a9eb3fb3f58c9180480bc79749798b4bcc38610b0f4471de953efb45a5851"
GAIT="b25e75ef6819ea361a55312067320e7f988deaf1ec8da2d7f6f9e1be9b9bf4bb"
def require(ok,msg):
    if not ok:raise RuntimeError(msg)
def digest(p):
    with p.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def canonical(d):return json.dumps(d,sort_keys=True,indent=2,allow_nan=False)+"\n"
def key(d):return hashlib.sha256(canonical(d).encode()).hexdigest()
def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    selftest()
    cache=a.cache.resolve();catalog=cache/"p11-studio-catalog/generations"/R2
    m=json.loads((catalog/"manifest.json").read_text());meta=dict(m);meta.pop("generation")
    require(m["generation"]==R2 and key(meta)==R2,"R2 manifest integrity")
    source=catalog/"models/scout-r2.glb";row=next(x for x in m["models"] if x["id"]=="scout-r2")
    require(source.resolve()==source and source.stat().st_size==row["bytes"] and digest(source)==row["sha256"],"R2 bytes")
    candidate_root=cache/"rig-studio-candidates/generations"/GAIT
    c=json.loads((candidate_root/"manifest.json").read_text())
    require(key(c)==GAIT and c["source_sha256"]==row["sha256"] and c["prototype_only"] is True,"Gait receipt")
    gait=candidate_root/"scout-gait-candidate.glb"
    require(gait.resolve()==gait and gait.stat().st_size==c["candidate_bytes"] and digest(gait)==c["candidate_sha256"],"Gait bytes")
    godot=Path(os.environ["GODOT_STUDIO_BIN"]).resolve()
    version=subprocess.check_output([str(godot),"--version"],text=True,timeout=15).strip()
    require(version.startswith("4.7.2.stable"),"Godot version")
    root=cache/"p11-scout-deformation";root.mkdir(parents=True,exist_ok=True);gens=root/"generations";gens.mkdir(exist_ok=True)
    require(root.resolve()==root and gens.resolve()==gens,"Unsafe audit cache")
    with (root/"audit.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        with tempfile.TemporaryDirectory(prefix=".audit-",dir=root) as td:
            work=Path(td);home=work/"home";home.mkdir();project=work/"probe";project.mkdir()
            (project/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Scout production deformation audit"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n')
            probe=HERE/"deformation_audit.gd";shutil.copyfile(probe,project/"probe.gd")
            env={"PATH":"/usr/bin:/bin","HOME":str(home),"XDG_DATA_HOME":str(home/"data"),"XDG_CONFIG_HOME":str(home/"config"),"XDG_CACHE_HOME":str(home/"cache"),"LANG":"C.UTF-8"}
            reports={}
            for label,path in [("scout-r2",source),("scout-gait",gait)]:
                before=digest(path)
                witness=work/(label+"-rest.json");witness.write_text(json.dumps(rest_points(path),allow_nan=False,separators=(",",":")))
                r=subprocess.run([str(godot),"--headless","--path",str(project),"--quit-after","600","--script","res://probe.gd"],env={**env,"P11_DEFORMATION_GLB":str(path),"P11_REST_WITNESS":str(witness)},capture_output=True,text=True,timeout=180)
                print(label,r.stdout,r.stderr,flush=True)
                lines=[l.removeprefix("P11_DEFORMATION_OK ") for l in r.stdout.splitlines() if l.startswith("P11_DEFORMATION_OK ")]
                require(r.returncode==0 and len(lines)==1 and "ERROR:" not in r.stderr,"Native deformation audit failed "+label)
                report=json.loads(lines[0]);require(report["triangles"]==6000 and set(report["clips"])=={"Idle","Move"} and all(v["samples"]==129 for v in report["clips"].values()),"Report contract")
                require(digest(path)==before,"Original bytes changed")
                reports[label]={"sha256":before,"report":report}
            data={"schema":1,"revision":a.revision,"prototype_only":True,"runtime_approved":False,"visual_approval":False,"godot":version,"probe_sha256":digest(probe),"raw_witness_sha256":digest(HERE/"gltf_rest_witness.py"),"reports":reports,"scope":"CPU linear blend skin reconstruction cross-checked against raw GLB world-space rest skin point cloud, 129 samples per clip, rest ankle-dominant lowest 5mm vertex proxy, ground threshold 3mm, provisional bounds; not actual collision contact, visual or runtime-speed acceptance."}
            gen=key(data);data["generation"]=gen
            dest=gens/gen;batch=work/"publication";batch.mkdir();(batch/"manifest.json").write_text(canonical(data))
            if dest.exists():require((dest/"manifest.json").read_text()==canonical(data),"Audit cache drift")
            else:os.rename(batch,dest)
            fd,temp=tempfile.mkstemp(prefix=".current-",dir=root)
            with os.fdopen(fd,"w") as f:f.write(canonical({"schema":1,"generation":gen,"manifest_sha256":digest(dest/"manifest.json")}))
            os.replace(temp,root/"current.json")
    print("P11_SCOUT_DEFORMATION_READY",gen,"candidates=2",flush=True)
if __name__=="__main__":main()
