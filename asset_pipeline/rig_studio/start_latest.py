"""Stable launcher installed beside current.json; no remote fetch or process killing."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import sys
ROOT=Path(__file__).resolve().parent
def digest(p):
    with p.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def current():
    pointer=json.loads((ROOT/"current.json").read_text())
    key=pointer.get("generation")
    if pointer.get("schema")!=1 or not isinstance(key,str) or not re.fullmatch(r"[0-9a-f]{64}",key):
        raise RuntimeError("Invalid Rig Studio current pointer")
    folder=ROOT/"generations"/key
    manifest=folder/"manifest.json"
    if folder.resolve()!=folder or manifest.resolve()!=manifest or digest(manifest)!=pointer.get("manifest_sha256"):
        raise RuntimeError("Rig Studio manifest integrity check failed")
    data=json.loads(manifest.read_text())
    launcher=folder/"launch.py"
    if data.get("schema")!=1 or data.get("generation")!=key or data.get("prototype_only") is not True or launcher.resolve()!=launcher or digest(launcher)!=data.get("launcher_sha256"):
        raise RuntimeError("Invalid current launcher")
    if "tower/template.html" not in data.get("files",{}):
        raise RuntimeError("Current generation predates skeleton templates; check latest workflow")
    return launcher,key,data["revision"]
def main():
    p=argparse.ArgumentParser();p.add_argument("--port",type=int,default=8765);p.add_argument("--check",action="store_true");a=p.parse_args()
    launcher,key,revision=current()
    print("Rig Studio generation:",key,"revision:",revision,flush=True)
    if a.check:return
    os.execv(sys.executable,[sys.executable,str(launcher),"--port",str(a.port)])
if __name__=="__main__":main()
