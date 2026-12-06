"""Read-only production Scout comparison: exact R2 and previously published gait candidate."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import fcntl
from gltf_rest_witness import rest_points,selftest

HERE=Path(__file__).resolve().parent
R2="537a9eb3fb3f58c9180480bc79749798b4bcc38610b0f4471de953efb45a5851"
GAIT="b25e75ef6819ea361a55312067320e7f988deaf1ec8da2d7f6f9e1be9b9bf4bb"
# Reviewed, read-only gameplay snapshot, not dynamically inferred balance.
GAMEPLAY={"revision":"cdd2ed9f23043656493311807151d07bc3b286e9","ticks_per_second":10,"world_units_per_distance_unit":0.001,"scout_movement_per_tick":{"starter":450,"level_two":350},"nominal_visual_width_and_height":0.72,"game_speed_multiplier":1,"forward_assumption":"-Z; semantic facing not visually verified","source_paths":["core/BattlefieldRoute.cs:164-166","core/ExpeditionCatalog.cs:94","core/ExpeditionRun.cs:12,399-405","game/ExpeditionView.cs:1147,1169-1174,1196-1202","game/P0Art.cs:176,273-274,526-527"]}
def speed_diagnostic(report):
    # Estimate uniform fit using the reconstructed rest AABB, not animated
    # envelope. Imported runtime uses unskinned mesh AABB; same dimensions
    # for the observed 180-degree yaw, but no actual game integration.
    lo,hi=report["rest_bounds_m"]
    size=[b-a for a,b in zip(lo,hi)]
    require(all(v>0 for v in size),"Rest fit dimensions")
    nominal=GAMEPLAY["nominal_visual_width_and_height"]
    scale=min(nominal/max(size[0],size[2]),nominal/size[1])
    feet=report["clips"]["Move"]["feet"]
    cases={}
    for name,step in GAMEPLAY["scout_movement_per_tick"].items():
        speed=step*GAMEPLAY["ticks_per_second"]*GAMEPLAY["world_units_per_distance_unit"]
        rows={}
        for leg,foot in feet.items():
            signed=foot["mean_signed_z_speed_mps"]
            absolute=foot["mean_abs_z_speed_mps"]
            require(signed is not None and absolute is not None and foot["ground_intervals"]>0,"Ground proxy has no intervals")
            fitted=signed*scale
            # Assuming heading -Z on a straight route, +Z local stance
            # motion cancels forward world movement. Negative worsens slip.
            residual=abs(speed-fitted)
            rows[leg]={"fitted_mean_signed_stance_z_mps":fitted,"fitted_mean_abs_stance_z_mps":absolute*scale,"mean_net_z_residual_mps":residual,"mean_residual_fraction":residual/speed,"ground_proxy_seconds":foot["ground_proxy_seconds"],"direction_independent_min_residual_mps":max(0,speed-absolute*scale),"minimum_mean_residual_fraction":max(0,speed-absolute*scale)/speed}
        cases[name]={"world_speed_mps":speed,"feet":rows}
    return {"snapshot":GAMEPLAY,"estimated_uniform_fit":scale,"cases":cases,"scope":"Diagnostic straight-route mean net stance motion; not instantaneous slip, collision, visual facing, game-render interpolation or slowdown validation. Do not compensate by blindly retiming."}

def require(ok,msg):
    if not ok:raise RuntimeError(msg)
def digest(p):
    with p.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def canonical(d):return json.dumps(d,sort_keys=True,indent=2,allow_nan=False)+"\n"
def key(d):return hashlib.sha256(canonical(d).encode()).hexdigest()
def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    selftest()
    cache=a.cache.resolve();catalog=cache/"p11-studio-catalog/generations"/R2
    m=json.loads((catalog/"manifest.json").read_text());meta=dict(m);meta.pop("generation")
    require(m["generation"]==R2 and key(meta)==R2,"R2 manifest integrity")
    source=catalog/"models/scout-r2.glb";row=next(x for x in m["models"] if x["id"]=="scout-r2")
    require(source.resolve()==source and source.stat().st_size==row["bytes"] and digest(source)==row["sha256"],"R2 bytes")
    candidate_root=cache/"rig-studio-candidates/generations"/GAIT
    c=json.loads((candidate_root/"manifest.json").read_text())
    require(key(c)==GAIT and c["source_sha256"]==row["sha256"] and c["prototype_only"] is True,"Gait receipt")
    gait=candidate_root/"scout-gait-candidate.glb"
    require(gait.resolve()==gait and gait.stat().st_size==c["candidate_bytes"] and digest(gait)==c["candidate_sha256"],"Gait bytes")
    godot=Path(os.environ["GODOT_STUDIO_BIN"]).resolve()
    version=subprocess.check_output([str(godot),"--version"],text=True,timeout=15).strip()
    require(version.startswith("4.7.2.stable"),"Godot version")
    root=cache/"p11-scout-deformation";root.mkdir(parents=True,exist_ok=True);gens=root/"generations";gens.mkdir(exist_ok=True)
    require(root.resolve()==root and gens.resolve()==gens,"Unsafe audit cache")
    with (root/"audit.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        with tempfile.TemporaryDirectory(prefix=".audit-",dir=root) as td:
            work=Path(td);home=work/"home";home.mkdir();project=work/"probe";project.mkdir()
            (project/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Scout production deformation audit"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n')
            probe=HERE/"deformation_audit.gd";shutil.copyfile(probe,project/"probe.gd")
            env={"PATH":"/usr/bin:/bin","HOME":str(home),"XDG_DATA_HOME":str(home/"data"),"XDG_CONFIG_HOME":str(home/"config"),"XDG_CACHE_HOME":str(home/"cache"),"LANG":"C.UTF-8"}
            reports={}
            for label,path in [("scout-r2",source),("scout-gait",gait)]:
                before=digest(path)
                witness=work/(label+"-rest.json");witness.write_text(json.dumps(rest_points(path),allow_nan=False,separators=(",",":")))
                r=subprocess.run([str(godot),"--headless","--path",str(project),"--quit-after","600","--script","res://probe.gd"],env={**env,"P11_DEFORMATION_GLB":str(path),"P11_REST_WITNESS":str(witness)},capture_output=True,text=True,timeout=180)
                print(label,r.stdout,r.stderr,flush=True)
                lines=[l.removeprefix("P11_DEFORMATION_OK ") for l in r.stdout.splitlines() if l.startswith("P11_DEFORMATION_OK ")]
                require(r.returncode==0 and len(lines)==1 and "ERROR:" not in r.stderr,"Native deformation audit failed "+label)
                report=json.loads(lines[0]);require(report["triangles"]==6000 and set(report["clips"])=={"Idle","Move"} and all(v["samples"]==129 for v in report["clips"].values()),"Report contract")
                require(digest(path)==before,"Original bytes changed")
                diagnostic=speed_diagnostic(report)
                print("P11_SCOUT_SPEED_DIAGNOSTIC",label,json.dumps(diagnostic,sort_keys=True),flush=True)
                reports[label]={"sha256":before,"report":report,"speed_diagnostic":diagnostic}
            data={"schema":1,"revision":a.revision,"prototype_only":True,"runtime_approved":False,"visual_approval":False,"godot":version,"probe_sha256":digest(probe),"raw_witness_sha256":digest(HERE/"gltf_rest_witness.py"),"reports":reports,"scope":"CPU linear blend skin reconstruction cross-checked against raw GLB world-space rest skin point cloud, 129 samples per clip, rest ankle-dominant lowest 5mm vertex proxy, ground threshold 3mm, provisional bounds; not actual collision contact, visual or runtime-speed acceptance."}
            gen=key(data);data["generation"]=gen
            dest=gens/gen;batch=work/"publication";batch.mkdir();(batch/"manifest.json").write_text(canonical(data))
            if dest.exists():require((dest/"manifest.json").read_text()==canonical(data),"Audit cache drift")
            else:os.rename(batch,dest)
            fd,temp=tempfile.mkstemp(prefix=".current-",dir=root)
            with os.fdopen(fd,"w") as f:f.write(canonical({"schema":1,"generation":gen,"manifest_sha256":digest(dest/"manifest.json")}))
            os.replace(temp,root/"current.json")
    print("P11_SCOUT_DEFORMATION_READY",gen,"candidates=2",flush=True)
if __name__=="__main__":main()
