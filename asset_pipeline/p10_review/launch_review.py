#!/usr/bin/env python3
"""Launch one exact consolidated P10 review build; never access the normal game's saves."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re

def require(ok,message):
    if not ok:raise SystemExit(message)
def canonical(obj):
    return json.dumps(obj,sort_keys=True,indent=2)+"\n"
def digest(path):
    with path.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def safe(root,path):
    require(path.is_file() and path.resolve()==path and path.is_relative_to(root),"Unsafe or missing file "+str(path))
    return path
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("variant",choices=["A","B"])
    p.add_argument("--verify-only",action="store_true")
    args=p.parse_args()
    root=Path(__file__).resolve().parent
    pointer=json.loads(safe(root,root/"current.json").read_text())
    key=pointer["generation"]
    require(pointer["schema"]==1 and re.fullmatch("[0-9a-f]{64}",key),"Bad review pointer")
    generation=root/"generations"/key
    meta=json.loads(safe(root,generation/"manifest.json").read_text())
    require(hashlib.sha256(canonical(meta).encode()).hexdigest()==key and meta["prototype_only"] is True and meta["visual_approval"] is False and meta["review_kind"]=="combined-p10","Review generation identity")
    build=generation/args.variant
    files=meta["variants"][args.variant]["files"]
    require(build.is_dir() and build.resolve()==build,"Unsafe build directory")
    require(not any(f.is_symlink() for f in build.rglob("*")),"Unexpected build symlink")
    actual={str(f.relative_to(build)) for f in build.rglob("*") if f.is_file()}
    require(actual==set(files),"Unexpected executable payload")
    for rel,record in files.items():
        path=safe(build,build/rel)
        require(path.stat().st_size==record["bytes"] and digest(path)==record["sha256"],"Build file mismatch "+rel)
        require(bool(path.stat().st_mode & 0o111)==record["executable"],"Build mode mismatch "+rel)
    binary=safe(build,build/"TheTower.x86_64")
    require(os.access(binary,os.X_OK),"Executable permission missing")
    print("P10_PLAYABLE_VERIFIED",args.variant,key,flush=True)
    if args.verify_only:return
    # Separate persistent saves/settings per review variant, never original user://.
    state=root/"review-state"/args.variant
    env=dict(os.environ)
    for variable,name in (("XDG_DATA_HOME","data"),("XDG_CONFIG_HOME","config"),("XDG_CACHE_HOME","cache")):
        path=state/name
        path.mkdir(parents=True,exist_ok=True)
        require(path.resolve()==path and path.is_relative_to(root),"Unsafe review state directory")
        env[variable]=str(path)
    # Do not inherit smoke or editor settings from a CI/user terminal.
    for variable in ("TOWER_P0_MODE","TOWER_EXPANSION_MODE","TOWER_P8_ISOLATED_TRIAL","TOWER_HANDOFF_ROOT"):
        env.pop(variable,None)
    print("Starting isolated visual review variant "+args.variant,flush=True)
    os.chdir(build)
    os.execve(str(binary),[str(binary)],env)
if __name__=="__main__":main()
