"""Independently validate full GLB using existing pinned Godot toolchain.
Separate private candidate generation, no game/Studio install.
"""
import hashlib
import json
import math
import os
from pathlib import Path
import shutil
import subprocess
from prepare_upstream import require
HERE=Path(__file__).resolve().parent
def digest(path):
    with path.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def canonical(x):return json.dumps(x,sort_keys=True,indent=2)+"\n"
def validate(cache,source,candidate,work,revision,pivot=None):
    godot=Path(os.environ["GODOT_STUDIO_BIN"]).resolve()
    version=subprocess.check_output([str(godot),"--version"],text=True,timeout=15).strip()
    require(version.startswith("4.7.2.stable"),"Unexpected native Godot version "+version)
    require(source.is_file() and candidate.is_file() and digest(source)!=digest(candidate),"Missing/distinct GLB candidate")
    # Exact input asset catalog identity and bytes.
    catalog=source.parent.parent
    original=json.loads((catalog/"manifest.json").read_text())
    match=[m for m in original["models"] if m["file"]=="models/scout-r2.glb"]
    require(original["generation"]==catalog.name and len(match)==1 and match[0]["sha256"]==digest(source),"Source catalog integrity")
    project=work/"native-probe";project.mkdir()
    (project/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Rig Studio native candidate audit"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n')
    probe=HERE/"native_probe.gd";shutil.copyfile(probe,project/"probe.gd")
    # Native process does not inherit CI credentials. Separate XDG directories.
    home=project/"home";home.mkdir()
    env={"PATH":"/usr/bin:/bin","HOME":str(home),"XDG_DATA_HOME":str(home/"data"),"XDG_CONFIG_HOME":str(home/"config"),"XDG_CACHE_HOME":str(home/"cache"),"LANG":"C.UTF-8"}
    reports={}
    inputs=[("baseline",source),("candidate",candidate)]
    if pivot is not None:
        require(pivot.is_file() and digest(pivot)!=digest(source) and digest(pivot)!=digest(candidate),"Missing/distinct pivot candidate")
        inputs.append(("pivot",pivot))
    for key,path in inputs:
        result=subprocess.run([str(godot),"--headless","--path",str(project),"--quit-after","600","--script","res://probe.gd"],env={**env,"P11_SCOUT_GLB":str(path)},capture_output=True,text=True,timeout=120)
        print(result.stdout,flush=True);print(result.stderr,flush=True)
        require(result.returncode==0 and "P11_ANIMATED_IMPORT_OK clips=2" in result.stdout and "SCRIPT ERROR" not in result.stderr,"Native import/clip validation failed "+key)
        lines=[line.removeprefix("RS_NATIVE_TRAVEL ") for line in result.stdout.splitlines() if line.startswith("RS_NATIVE_TRAVEL ")]
        require(len(lines)==1,"Native travel report missing")
        reports[key]=json.loads(lines[0])
    pivot_receipt=None
    if pivot is not None:
        p=reports.pop("pivot")
        require(p["samples"]==129 and set(p["travel_mm"])=={"FL","FR","RL","RR"},"Native pivot sample contract")
        require(all(math.isfinite(v) and 0<v<1000 for v in p["travel_mm"].values()),"Native pivot travel invalid")
        require(math.isfinite(p["min_bend_deg"]) and 0<=p["min_bend_deg"]<=180,"Native pivot bend invalid")
        require(math.isfinite(p["ankle_seam_mm"]) and 0<=p["ankle_seam_mm"]<=.1,"Native pivot loop seam failure")
        pivot_receipt={"sha256":digest(pivot),"bytes":pivot.stat().st_size,"report":p,"scope":"Textured import, two animated clips, finite poses, 13-bone hierarchy, sampled ankle loop seam; not visual or contact approval"}
        print("RS_NATIVE_PIVOT_OK",json.dumps(pivot_receipt,sort_keys=True),flush=True)
    baseline=reports["baseline"];adjusted=reports["candidate"]
    for leg in ("FL","FR","RL","RR"):
        require(24<baseline["travel_mm"][leg]<34,"Unexpected baseline leg travel "+leg)
        require(adjusted["travel_mm"][leg]>baseline["travel_mm"][leg]*1.10,"Native candidate travel improvement <10% "+leg)
        require(adjusted["travel_mm"][leg]<baseline["travel_mm"][leg]*1.25,"Unexpected native candidate travel "+leg)
    require(adjusted["min_bend_deg"]>=9.75 and adjusted["ankle_seam_mm"]<=.1,"Native gait quality failure")
    data={"schema":1,"revision":revision,"prototype_only":True,"visual_approval":False,"runtime_approved":False,"source_catalog":catalog.name,"source_sha256":digest(source),"candidate_sha256":digest(candidate),"candidate_bytes":candidate.stat().st_size,"godot":version,"probe_sha256":digest(probe),"native_reports":reports,"recipe":{"requested_multiplier":1.5,"fitted_multiplier":1.15,"lower_mm":3,"minimum_bend_deg":10},"limitations":["Native textured import and bone transforms only; no native deformed-vertex audit.","Visual, actual foot contact and runtime speed remain unverified.","Not installed in game or Asset Studio."]}
    key=hashlib.sha256(canonical(data).encode()).hexdigest()
    root=cache/"rig-studio-candidates";gens=root/"generations";gens.mkdir(parents=True,exist_ok=True)
    dest=gens/key
    if dest.exists():
        require((dest/"manifest.json").read_text()==canonical(data) and digest(dest/"scout-gait-candidate.glb")==data["candidate_sha256"],"Candidate cache drift")
    else:
        batch=work/"candidate-publication";batch.mkdir()
        shutil.copyfile(candidate,batch/"scout-gait-candidate.glb")
        require(digest(batch/"scout-gait-candidate.glb")==data["candidate_sha256"],"Candidate copy drift")
        (batch/"manifest.json").write_text(canonical(data))
        os.rename(batch,dest)
    print("RS_NATIVE_CANDIDATE_READY",key,json.dumps(reports,sort_keys=True),flush=True)
    return {"generation":key,"manifest_sha256":digest(dest/"manifest.json"),"candidate_sha256":data["candidate_sha256"],"pivot_validation":pivot_receipt}
