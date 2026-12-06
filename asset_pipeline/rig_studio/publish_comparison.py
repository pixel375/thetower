"""Add exactly the verified RS-03f Scout candidate to the preview-only catalog.
Preserve R2/R1, smoke-test the staged catalog before atomically changing its pointer.
"""
import argparse
import fcntl
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import sys

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"p11_intake"))
from intake import inspect,digest,canonical,require
R2="537a9eb3fb3f58c9180480bc79749798b4bcc38610b0f4471de953efb45a5851"
NATIVE="b25e75ef6819ea361a55312067320e7f988deaf1ec8da2d7f6f9e1be9b9bf4bb"
def key_for(data):return hashlib.sha256(canonical(data).encode()).hexdigest()
def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    cache=a.cache.resolve();root=cache/"p11-studio-catalog";gens=root/"generations"
    prior=gens/R2;source=json.loads((prior/"manifest.json").read_text())
    meta=dict(source);meta.pop("generation")
    require(source["generation"]==R2 and key_for(meta)==R2 and source["prototype_only"] is True,"Original catalog integrity")
    require([m["id"] for m in source["models"]]==["scout-r2","scout-r1"],"Unexpected original roster")
    for m in source["models"]:
        require(m["file"]=="models/"+m["id"]+".glb","Original path mismatch")
        file=prior/m["file"]
        require(file.resolve()==file and file.stat().st_size==m["bytes"] and digest(file)==m["sha256"],"Original model integrity")
    candidate_root=cache/"rig-studio-candidates"/"generations"/NATIVE
    receipt=json.loads((candidate_root/"manifest.json").read_text())
    require(key_for(receipt)==NATIVE and receipt["source_catalog"]==R2 and receipt["source_sha256"]==source["models"][0]["sha256"],"Native source/receipt integrity")
    require(receipt["prototype_only"] is True and receipt["visual_approval"] is False and receipt["runtime_approved"] is False,"Candidate approval state")
    candidate=candidate_root/"scout-gait-candidate.glb"
    require(candidate.resolve()==candidate and candidate.stat().st_size==receipt["candidate_bytes"] and digest(candidate)==receipt["candidate_sha256"],"Candidate bytes integrity")
    stats=inspect(candidate,source["models"][0]["textures"])
    require(stats["skinned"] and receipt["godot"].startswith("4.7.2.stable"),"Candidate skin/native contract")
    row={"id":"scout-gait","title":"P11 / Enemies / Scout - Rig Studio gait candidate","file":"models/scout-gait.glb","sha256":digest(candidate),"bytes":candidate.stat().st_size,**stats,"source":"Rig Studio RS-03f","native_candidate_generation":NATIVE,"profile":"quadruped","license":"pending","visual_approval":False,"native_preview_validated":True,"runtime_approved":False}
    # Keep R2 first/default; candidate and R1 adjacent comparison entries.
    result={"schema":1,"prototype_only":True,"visual_approval":False,"revision":a.revision,"prior_catalog":R2,"native_candidate_generation":NATIVE,"models":[source["models"][0],row,source["models"][1]]}
    gen=key_for(result);result["generation"]=gen
    require(shutil.disk_usage(root).free>5*1024**3+128*1024**2,"Disk reserve")
    with (root/"catalog.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        current=json.loads((root/"current.json").read_text())
        require(current["schema"]==1 and current["generation"] in (R2,gen),"Catalog changed; refusing to discard newer entries.")
        require(digest(gens/current["generation"]/"manifest.json")==current["manifest_sha256"],"Current pointer integrity")
        with tempfile.TemporaryDirectory(prefix=".rig-comparison-",dir=root) as tmp:
            work=Path(tmp);staged=work/"cache"/"p11-studio-catalog";batch=staged/"generations"/gen;(batch/"models").mkdir(parents=True)
            for m in result["models"]:
                original_file=candidate if m["id"]=="scout-gait" else prior/m["file"]
                shutil.copyfile(original_file,batch/m["file"])
                require(digest(batch/m["file"])==m["sha256"],"Staged copy drift")
            (batch/"manifest.json").write_text(canonical(result))
            pointer={"schema":1,"generation":gen,"manifest_sha256":digest(batch/"manifest.json")}
            (staged/"current.json").write_text(canonical(pointer))
            godot=os.environ["GODOT_STUDIO_BIN"]
            require(subprocess.check_output([godot,"--version"],text=True,timeout=15).strip().startswith("4.7.2.stable"),"Unexpected Godot version")
            env=dict(os.environ,TOWER_BUILD_CACHE=str(work/"cache"),P11_EXPECT_COUNT="3",XDG_DATA_HOME=str(work/"data"),XDG_CONFIG_HOME=str(work/"config"),XDG_CACHE_HOME=str(work/"xdg-cache"))
            for n in ("XDG_DATA_HOME","XDG_CONFIG_HOME","XDG_CACHE_HOME"):Path(env[n]).mkdir()
            view=HERE.parent/"viewer"
            result_run=subprocess.run([godot,"--headless","--path",str(view),"--","--studio-p11-smoke"],env=env,capture_output=True,text=True,timeout=90)
            output=result_run.stdout+result_run.stderr;print(output,flush=True)
            require(result_run.returncode==0 and "STUDIO_P11_OK count=3 legacy_hidden=true" in output and not any(e in output for e in ("SCRIPT ERROR","Parse Error","Failed to load script","ERROR:")),"Staged preview smoke failed")
            dest=gens/gen
            if dest.exists():
                require((dest/"manifest.json").read_text()==canonical(result) and all(digest(dest/m["file"])==m["sha256"] for m in result["models"]),"Existing comparison drift")
            else:os.rename(batch,dest)
            fd,temp=tempfile.mkstemp(prefix=".pointer-",dir=root)
            with os.fdopen(fd,"w") as f:f.write(canonical(pointer))
            os.replace(temp,root/"current.json")
    print("RS_STUDIO_COMPARISON_READY count=3",gen,flush=True)
if __name__=="__main__":main()
