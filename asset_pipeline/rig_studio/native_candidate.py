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
def quat_delta(a,b):
    return min(math.dist(a,b),math.dist(a,[-v for v in b]))

def angular_delta(a,b):
    # Unit quaternion chord -> physical angle, robust near zero and sign-invariant.
    na=math.sqrt(sum(x*x for x in a));nb=math.sqrt(sum(x*x for x in b))
    require(abs(na-1)<.001 and abs(nb-1)<.001,"Nonunit native quaternion")
    return 4*math.asin(min(1,quat_delta([x/na for x in a],[x/nb for x in b])/2))

def compare_correction(base,other,kind,enforce=True):
    require(set(base)==set(other)=={"Idle","Move"},"Native correction clip witness")
    max_pos=max_rotation=max_scale=max_arc_error=base_arc=changed_arc=0.
    target="front_l_hip"
    for clip in ("Idle","Move"):
        left=base[clip];right=other[clip]
        factor=2 if kind=="timing" and clip=="Move" else 1
        require(abs(left["duration"]/factor-right["duration"])<.001,"Native correction duration mismatch "+kind+"/"+clip)
        require(len(left["samples"])==len(right["samples"])==(61 if clip=="Idle" else 33),"Native correction sample count")
        for before,after in zip(left["samples"],right["samples"]):
            require(set(before)==set(after) and len(before)==13 and target in before,"Native correction skeleton witness")
            for bone,a in before.items():
                b=after[bone]
                require(len(a)==len(b)==10 and all(math.isfinite(v) for v in a+b),"Invalid native correction pose")
                max_pos=max(max_pos,math.dist(a[:3],b[:3]))
                max_scale=max(max_scale,math.dist(a[7:],b[7:]))
                if kind=="motion" and clip=="Move" and bone==target:
                    start=left["samples"][0][bone][3:7];end=right["samples"][0][bone][3:7]
                    require(angular_delta(start,end)<.0001,"Native motion first key changed")
                    x=angular_delta(start,a[3:7]);y=angular_delta(end,b[3:7])
                    base_arc=max(base_arc,x);changed_arc=max(changed_arc,y)
                    max_arc_error=max(max_arc_error,abs(y-x*.5))
                else:
                    max_rotation=max(max_rotation,angular_delta(a[3:7],b[3:7]))
    pose_pass=max_pos<.0001 and max_scale<.0001 and max_rotation<.001
    motion_pass=kind!="motion" or (base_arc>.005 and .47<changed_arc/base_arc<.53 and max_arc_error<.002)
    print("RS_NATIVE_CORRECTION_METRICS",kind,json.dumps({"enforced":enforce,"pose_pass":pose_pass,"motion_pass":motion_pass,"position_mm":max_pos*1000,"rotation_rad":max_rotation,"scale":max_scale,"hip_arc_error_rad":max_arc_error}),flush=True)
    if enforce:
        require(pose_pass,"Native unrelated local pose changed "+kind)
        require(motion_pass,"Native hip amplitude mismatch")
    return {"passes_pose_gate":pose_pass and motion_pass,"samples_per_clip":{"Idle":61,"Move":33},"duration_seconds":{c:other[c]["duration"] for c in other},"max_unrelated_position_delta_mm":max_pos*1000,"max_unrelated_rotation_delta_rad":max_rotation,"max_scale_delta":max_scale,"hip_original_arc_deg":math.degrees(base_arc) if kind=="motion" else None,"hip_candidate_arc_deg":math.degrees(changed_arc) if kind=="motion" else None,"hip_half_arc_error_rad":max_arc_error if kind=="motion" else None}

def validate(cache,source,candidate,work,revision,pivot=None,timing=None,motion=None):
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
    corrections={k:p for k,p in (("timing",timing),("motion",motion)) if p is not None}
    hashes={digest(p) for _,p in inputs}
    for key,path in corrections.items():
        require(path.is_file() and digest(path) not in hashes,"Missing/distinct correction "+key)
        hashes.add(digest(path));inputs.append((key,path))
    if timing is not None:
        inputs.append(("timing_default",timing))
    witnesses={}
    for key,path in inputs:
        extra={}
        witness=project/(key+"-poses.json")
        if corrections and (key=="baseline" or key in corrections or key=="timing_default"):extra["RS_POSE_WITNESS"]=str(witness)
        if key in ("timing","timing_default"):extra["RS_TIMING_CANDIDATE"]="1"
        if key=="timing":extra["RS_TIMING_MATCHED_BAKE"]="1"
        result=subprocess.run([str(godot),"--headless","--path",str(project),"--quit-after","600","--script","res://probe.gd"],env={**env,**extra,"P11_SCOUT_GLB":str(path)},capture_output=True,text=True,timeout=120)
        print(result.stdout,flush=True);print(result.stderr,flush=True)
        require(result.returncode==0 and "P11_ANIMATED_IMPORT_OK clips=2" in result.stdout and "SCRIPT ERROR" not in result.stderr,"Native import/clip validation failed "+key)
        lines=[line.removeprefix("RS_NATIVE_TRAVEL ") for line in result.stdout.splitlines() if line.startswith("RS_NATIVE_TRAVEL ")]
        require(len(lines)==1,"Native travel report missing")
        reports[key]=json.loads(lines[0])
        if "RS_POSE_WITNESS" in extra:
            require(witness.is_file() and witness.stat().st_size<2*1024*1024,"Missing native pose witness "+key)
            witnesses[key]=json.loads(witness.read_text())
    correction_receipts={}
    for key,path in corrections.items():
        travel=reports.pop(key)
        require(travel["samples"]==129 and set(travel["travel_mm"])=={"FL","FR","RL","RR"},"Native correction travel sample contract")
        require(all(math.isfinite(v) and 0<v<1000 for v in travel["travel_mm"].values()),"Native correction travel invalid "+key)
        require(math.isfinite(travel["min_bend_deg"]) and 0<=travel["min_bend_deg"]<=180 and math.isfinite(travel["ankle_seam_mm"]) and 0<=travel["ankle_seam_mm"]<=.1,"Native correction bend or seam "+key)
        default_receipt=None
        if key=="timing":
            default_travel=reports.pop("timing_default")
            default_comparison=compare_correction(witnesses["baseline"],witnesses["timing_default"],"timing",enforce=False)
            default_receipt={"import_bake_fps":30,"report":default_travel,"comparison":default_comparison}
            print("RS_NATIVE_TIMING_DEFAULT_DIAGNOSTIC",json.dumps(default_receipt,sort_keys=True),flush=True)
        comparison=compare_correction(witnesses["baseline"],witnesses[key],key)
        receipt={"sha256":digest(path),"bytes":path.stat().st_size,"report":travel,"comparison":comparison,"scope":"Full textured Scout import, local bone poses and ankle seam; no visual or foot contact approval"}
        receipt["import_bake_fps"]=60 if key=="timing" else 30
        if default_receipt is not None:receipt["default_30fps"]=default_receipt
        correction_receipts[key]=receipt
        print("RS_NATIVE_"+key.upper()+"_OK",json.dumps(receipt,sort_keys=True),flush=True)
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
    return {"generation":key,"manifest_sha256":digest(dest/"manifest.json"),"candidate_sha256":data["candidate_sha256"],"pivot_validation":pivot_receipt,"correction_validation":correction_receipts}
