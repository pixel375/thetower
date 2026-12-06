"""Desktop submission bridge. Explicit local paths, no shell, no downloads."""
import argparse
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
from candidate_intake import digest, require, MAX

HERE=Path(__file__).resolve().parent
def local_glb(value):
    p=Path(value).absolute()
    require(p.is_file() and p.resolve()==p and p.suffix.lower()==".glb" and 28<=p.stat().st_size<=MAX,"Choose a regular local GLB (32 MiB maximum).")
    return p

def node24():
    candidates=[shutil.which("node"),Path.home()/"actions-runner/_work/_tool/node/24.11.0/x64/bin/node"]
    for candidate in candidates:
        if not candidate:continue
        p=Path(candidate).resolve()
        if p.is_file():
            r=subprocess.run([str(p),"--version"],capture_output=True,text=True,timeout=10)
            if r.returncode==0 and r.stdout.strip().startswith("v24."):return p
    raise RuntimeError("Node 24 not found in PATH or the installed SteamOS runner tool cache.")

def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",required=True);p.add_argument("--godot",required=True);p.add_argument("--family",required=True);p.add_argument("--model",required=True);p.add_argument("--original");p.add_argument("--bake-fps",type=int,choices=[30,60,120],default=30);a=p.parse_args()
    model=local_glb(a.model);name=re.sub(r"[^a-z0-9_-]+","-",model.stem.lower()).strip("-_")[:64] or "candidate"
    if not name[0].isalnum():name="candidate-"+name[:54]
    original=local_glb(a.original) if a.original else None
    node=node24();godot=Path(a.godot).resolve()
    require(godot.is_file(),"Godot executable unavailable.")
    args=[sys.executable,str(HERE/"candidate_intake.py"),"--cache",a.cache,"--family",a.family,"--model",str(model),"--name",name,"--origin","rig-studio" if original else "codex","--bake-fps",str(a.bake_fps)]
    if original:args.extend(["--source-sha256",digest(original)])
    env={**os.environ,"PATH":str(node.parent)+os.pathsep+"/usr/bin:/bin","GODOT_STUDIO_BIN":str(godot)}
    result=subprocess.run(args,env=env,capture_output=True,text=True,timeout=180)
    if result.returncode!=0:
        raise RuntimeError((result.stderr or result.stdout)[-3500:] or "Validation failed.")
    lines=[l for l in result.stdout.splitlines() if l.startswith("RS_CANDIDATE_INTAKE_OK ")]
    require(len(lines)==1,"Intake receipt missing.")
    print(lines[0],flush=True)
if __name__=="__main__":
    try:main()
    except Exception as e:
        print("Submission rejected: "+str(e),file=sys.stderr,flush=True)
        sys.exit(1)
