"""End-to-end technical pilot. Retain isolated preview bundle, not the user's inbox."""
import argparse
import fcntl
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

HERE=Path(__file__).resolve().parent
RIG=HERE.parent
sys.path.insert(0,str(RIG))
from codex_handoff import generation,file_at,require,digest
sys.path.insert(0,str(RIG/"mechanical_rigs"))
from build_library import verify_glb
from native_library import godot_version,validate as native_validate

def canonical(x):return json.dumps(x,sort_keys=True,indent=2,allow_nan=False)+"\n"
def run(args,env,timeout,marker):
    r=subprocess.run([str(x) for x in args],env=env,capture_output=True,text=True,timeout=timeout)
    print(r.stdout,flush=True);print(r.stderr,flush=True)
    require(r.returncode==0 and marker in r.stdout and not any(x in r.stderr for x in ("SCRIPT ERROR","Parse Error","ERROR:")),"Pilot step failed "+marker)
    return r.stdout
def inventory(root):
    return {p.relative_to(root).as_posix():{"sha256":digest(p),"bytes":p.stat().st_size} for p in sorted(root.rglob("*")) if p.is_file() and p.name!="pilot-manifest.json"}
def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    cache=a.cache.resolve();folder,m=generation(cache,"rig-animation-library")
    contract=RIG/"workspace/rig_contracts.json";family=next(f for f in json.loads(contract.read_text())["families"] if f["id"]=="turret")
    require(m["fingerprint"]["contracts_sha256"]==digest(contract) and m.get("game_approved") is False,"Library contract")
    source=file_at(folder,"turret.blend",m["files"]["turret.blend"])
    require(set(m["native_reports"]["turret"]["clips"])=={"Idle","Attack"},"Template native witness")
    blender=Path(os.environ["BLENDER_BIN"]).resolve();godot,version=godot_version();node=shutil.which("node")
    require(node is not None and subprocess.check_output([node,"--version"],text=True).startswith("v24."),"Node 24 required")
    root=cache/"rig-production-pilot";root.mkdir(parents=True,exist_ok=True);gens=root/"generations";gens.mkdir(exist_ok=True)
    require(root.resolve()==root and gens.resolve()==gens and shutil.disk_usage(root).free>5*1024**3,"Safe local cache and disk reserve")
    with (root/"build.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        with tempfile.TemporaryDirectory(prefix=".pilot-",dir=root) as temp:
            work=Path(temp);batch=work/"batch";batch.mkdir();home=work/"home";home.mkdir()
            env={"HOME":str(home),"PATH":str(Path(node).parent)+":/usr/bin:/bin","XDG_DATA_HOME":str(home/"data"),"XDG_CONFIG_HOME":str(home/"config"),"XDG_CACHE_HOME":str(home/"cache"),"LANG":"C.UTF-8","GODOT_STUDIO_BIN":str(godot)}
            run([blender,"--background","--factory-startup","--disable-autoexec",source["path"],"--python-exit-code","1","--python",HERE/"turret_art.py","--",batch],env,180,"RS_PILOT_ART_OK")
            require(digest(Path(source["path"]))==source["sha256"],"Template modified")
            original=batch/"turret.glb";corrected=batch/"turret-timing.glb"
            structural=verify_glb(original,family,True)
            native=native_validate(godot,batch,[family],work)["turret"]
            require(native["clips"]["Attack"]["max_vertex_motion_mm"]>30,"Recoil did not move the actual mesh")
            run([node,HERE/"retime.mjs",original,corrected],env,30,"RS_PILOT_RETIME_OK")
            project=work/"compare";project.mkdir();(project/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Turret pilot compare"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n');shutil.copyfile(HERE/"compare.gd",project/"probe.gd")
            out=run([godot,"--headless","--path",project,"--quit-after","600","--script","res://probe.gd"],{**env,"RS_PILOT_ORIGINAL":str(original),"RS_PILOT_CORRECTED":str(corrected)},60,"RS_PILOT_COMPARE_OK")
            comparison=json.loads(next(l.removeprefix("RS_PILOT_COMPARE_METRICS ") for l in out.splitlines() if l.startswith("RS_PILOT_COMPARE_METRICS ")))
            review=batch/"review-cache";review.mkdir()
            submit=RIG/"candidate_submit.py"
            for model,fps in [(original,30),(corrected,60)]:
                args=[sys.executable,submit,"--cache",review,"--godot",godot,"--family","turret","--model",model,"--bake-fps",str(fps)]
                if model==corrected:args.extend(["--original",original])
                run(args,env,200,"RS_CANDIDATE_INTAKE_OK")
            view=RIG.parent/"viewer"
            run([godot,"--headless","--path",view,"--editor","--import"],env,90,"Godot Engine")
            run([godot,"--headless","--path",view,"--","--studio-candidate-smoke"],{**env,"TOWER_BUILD_CACHE":str(review),"P11_EXPECT_COUNT":"2"},90,"STUDIO_P11_OK count=2 legacy_hidden=true")
            (review/"rig-candidate-inbox/intake.lock").unlink()
            receipt={"schema":1,"prototype_only":True,"runtime_approved":False,"visual_approval":False,"revision":a.revision,"template_generation":m["generation"],"template_sha256":source["sha256"],"godot":version,"structural":structural,"native":native,"comparison":comparison,"files":inventory(batch),"scope":"Locally scripted mechanical technical demonstrator; not P11 art, no external provider or local Codex execution; isolated inbox."}
            key=hashlib.sha256(canonical(receipt).encode()).hexdigest();receipt["generation"]=key
            (batch/"pilot-manifest.json").write_text(canonical(receipt));dest=gens/key
            if dest.exists():require((dest/"pilot-manifest.json").read_text()==canonical(receipt) and inventory(dest)==receipt["files"],"Pilot cache drift")
            else:os.rename(batch,dest)
            fd,tempfile_path=tempfile.mkstemp(prefix=".current-",dir=root)
            with os.fdopen(fd,"w") as f:f.write(canonical({"schema":1,"generation":key,"manifest_sha256":digest(dest/"pilot-manifest.json")}))
            os.replace(tempfile_path,root/"current.json")
    print("RS_PRODUCTION_PILOT_READY",key,"candidates=2",flush=True)
if __name__=="__main__":main()
