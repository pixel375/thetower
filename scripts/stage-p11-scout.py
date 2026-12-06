#!/usr/bin/env python3
"""Local-only, explicitly scoped P11 Scout playtest overlay. Never replace P0."""
import hashlib
import json
import os
from pathlib import Path
import shutil
import tempfile

ROOT=Path(__file__).resolve().parents[1]
DEST=ROOT/"game/p11_playtest"
MARKER=".tower-p11-scout-playtest"
VISUAL="b0dd1d3d7c74470c0bfa34c580288d60a5058c04ec2e3dbdc367e1d2ba99103f"
MODEL_SHA="ba82034876d35b548ebca28559bbc30a7f2a98ed9cccbd02b323e385615c2230"
def require(ok,msg):
    if not ok:raise ValueError(msg)
def sha(p):
    with p.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def key(d):
    return hashlib.sha256((json.dumps(d,sort_keys=True,indent=2,allow_nan=False)+"\n").encode()).hexdigest()
def safe(p,limit):
    require(p.resolve()==p and p.is_file() and 0<p.stat().st_size<=limit,"Missing or unsafe verified file "+p.name)
    return p
def clear():
    if DEST.exists() or DEST.is_symlink():
        require(not DEST.is_symlink() and (DEST/MARKER).is_file(),"Refusing to replace unmanaged p11_playtest")
        shutil.rmtree(DEST)
def main():
    mode=os.environ.get("TOWER_P11_SCOUT","off")
    require(mode in ("off","auto","required"),"Invalid TOWER_P11_SCOUT")
    if mode=="off" or os.environ.get("TOWER_P0_MODE")=="off":
        clear();print("P11_SCOUT_STAGE_OFF");return
    cache=Path(os.environ.get("TOWER_BUILD_CACHE",str(Path.home()/"tower-build-cache"))).resolve()
    try:
        root=cache/"p11-scout-visual-gait/generations"/VISUAL
        m=json.loads(safe(root/"manifest.json",2*1024*1024).read_text())
        require(m.pop("generation")==VISUAL and key(m)==VISUAL and m["prototype_only"] is True and m["runtime_approved"] is False and m["visual_approval"] is False,"Candidate receipt integrity")
        model=safe(root/"scout.glb",32*1024*1024)
        digest=m["model_sha256"]
        require(digest==MODEL_SHA and sha(model)==digest and model.stat().st_size==m["model_bytes"],"Candidate bytes")
        require(sha(safe(root/"trial.json",2*1024*1024))==m["trial_sha256"],"Trial receipt")
        report=m["native"]
        require(report["triangles"]==6000 and report["vertices"]==7546 and report["rest_reference_error_mm"]<0.02,"Candidate mesh audit mismatch")
        require(set(report["clips"])=={"Move"},"Move-only clip contract")
        v=report["clips"]["Move"];lo,hi=v["min_xyz_m"],v["max_xyz_m"]
        require(v["samples"]==129 and v["frames_below_ground_3mm"]==0 and v["vertex_loop_seam_mm"]<=.2 and lo[1]>=-.003 and hi[1]<=.724 and all(lo[i]>=-.42 and hi[i]<=.42 for i in (0,2)),"Preview animation bounds")
        require(len(v["feet"])==4 and all(f["fore_aft_range_mm"]>=50 and f["max_y_mm"]-f["min_y_mm"]>=28 and f["near_ground_frames"]>20 for f in v["feet"].values()),"Stride/lift/contact proxy")
        if DEST.is_dir() and not DEST.is_symlink() and (DEST/MARKER).is_file() and (DEST/MARKER).read_text()==digest+"\n":
            try:
                if sha(safe(DEST/"scout.glb",32*1024*1024))==digest:
                    print("P11_SCOUT_STAGE_READY cached",digest);return
            except (OSError,ValueError):pass
        with tempfile.TemporaryDirectory(prefix=".p11-stage-",dir=ROOT) as td:
            out=Path(td)/"package";out.mkdir()
            shutil.copyfile(model,out/"scout.glb")
            require(sha(out/"scout.glb")==digest,"Copy mismatch")
            (out/MARKER).write_text(digest+"\n")
            clear();os.rename(out,DEST)
        print("P11_SCOUT_STAGE_READY",digest,"local_preview_only=true")
    except (OSError,ValueError,KeyError,TypeError) as exc:
        clear();print("P11_SCOUT_STAGE_FALLBACK",exc)
        if mode=="required":raise
if __name__=="__main__":main()
