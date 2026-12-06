"""Acquire the exact public upstream revision as data, never execute its code.
Keep detached source in a dedicated immutable-by-policy cache, outside the game checkout.
"""
import argparse
import fcntl
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

HERE=Path(__file__).resolve().parent
PIN=json.loads((HERE/"mesh2motion_pin.json").read_text())
def require(ok,msg):
    if not ok:raise RuntimeError(msg)
def git(cwd,*args,timeout=150):
    # No inherited credential helpers/config, hooks, submodules or interactive prompts.
    env={k:v for k,v in os.environ.items() if not k.startswith("GIT_")}
    env.update(GIT_CONFIG_NOSYSTEM="1",GIT_CONFIG_GLOBAL="/dev/null",GIT_TERMINAL_PROMPT="0",GIT_LFS_SKIP_SMUDGE="1")
    return subprocess.check_output(["git","-c","core.hooksPath=/dev/null","-c","credential.helper=","-c","protocol.file.allow=never","-C",str(cwd),*args],env=env,text=True,timeout=timeout).strip()
def verify(src):
    require(src.is_dir() and not src.is_symlink() and src.resolve()==src,"Unsafe snapshot path")
    require(git(src,"rev-parse","HEAD")==PIN["commit"],"Upstream commit mismatch")
    require(git(src,"rev-parse","HEAD^{tree}")==PIN["tree"],"Upstream tree mismatch")
    require(not git(src,"status","--porcelain","--untracked-files=all"),"Upstream snapshot contains edits")
    for f in PIN["license_files"]:
        require((src/f).is_file(),"Missing upstream license "+f)
    require((src/".nvmrc").read_text().strip()==PIN["node"],"Node version changed")
    require((src/"package-lock.json").is_file(),"Missing locked dependencies")
    require(not (src/".gitmodules").exists(),"Unexpected submodules")
    require(not (src/"node_modules").exists() and not (src/"dist").exists(),"Snapshot must remain source-only")
def main():
    p=argparse.ArgumentParser()
    p.add_argument("--cache",type=Path,required=True);a=p.parse_args()
    root=a.cache.resolve()/"rig-studio-upstream"
    gens=root/"generations";gens.mkdir(parents=True,exist_ok=True)
    require(root.resolve()==root,"Unsafe cache path")
    with (root/"source.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        target=gens/PIN["commit"]
        if target.exists():
            verify(target)
            print("RS_M2M_SOURCE_CACHE_HIT",PIN["commit"])
        else:
            require(shutil.disk_usage(root).free>6*1024**3,"Keep 6 GiB disk reserve")
            with tempfile.TemporaryDirectory(prefix=".source-",dir=root) as td:
                work=Path(td)/"source";work.mkdir()
                git(work,"init","--quiet")
                git(work,"fetch","--depth=1","--no-tags","--no-recurse-submodules",PIN["upstream"],PIN["commit"])
                require(git(work,"rev-parse","FETCH_HEAD")==PIN["commit"],"Fetched commit mismatch")
                git(work,"checkout","--detach",PIN["commit"])
                verify(work)
                os.rename(work,target)
        verify(target)
    print("RS_M2M_SOURCE_READY",PIN["commit"],"source-only",flush=True)
if __name__=="__main__":main()
