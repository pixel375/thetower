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
GAIT="b25e75ef6819ea361a55312067320e7f988deaf1ec8da2d7f6f9e1be9b9bf4bb"
AUDIT="05cb2545c39677a61e95fa21d28339c56eb7c72c699fda0cba0a7e92dc3be43a"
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
        root=cache/"rig-studio-candidates/generations"/GAIT
        m=json.loads(safe(root/"manifest.json",2*1024*1024).read_text())
        require(key(m)==GAIT and m["prototype_only"] is True and m["runtime_approved"] is False and m["visual_approval"] is False,"Candidate receipt integrity")
        model=safe(root/"scout-gait-candidate.glb",32*1024*1024)
        digest=m["candidate_sha256"]
        require(sha(model)==digest and model.stat().st_size==m["candidate_bytes"],"Candidate bytes")
        audit=json.loads(safe(cache/"p11-scout-deformation/generations"/AUDIT/"manifest.json",2*1024*1024).read_text())
        require(audit.pop("generation")==AUDIT and key(audit)==AUDIT and audit["runtime_approved"] is False and audit["visual_approval"] is False,"Independent audit receipt integrity")
        row=audit["reports"]["scout-gait"];report=row["report"]
        require(row["sha256"]==digest and report["triangles"]==6000 and report["vertices"]==7546 and report["rest_reference_error_mm"]<0.02,"Candidate mesh audit mismatch")
        require(set(report["clips"])=={"Idle","Move"} and all(v["samples"]==129 and v["within_provisional_envelope"] and v["frames_below_ground_3mm"]==0 and v["vertex_loop_seam_mm"]<0.001 for v in report["clips"].values()),"Candidate animation audit mismatch")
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
