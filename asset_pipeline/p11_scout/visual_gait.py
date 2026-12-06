"""Private actual Scout motion revision, independent of live game or Studio pointers."""
import argparse, fcntl, hashlib, json, os, shutil, subprocess, sys, tempfile
from pathlib import Path
HERE=Path(__file__).resolve().parent
RIG=HERE.parent/"rig_studio"
sys.path.insert(0,str(RIG))
from build_local import audit_lock, patch
from prepare_upstream import PIN, verify
from gltf_rest_witness import rest_points
from deformation_audit import R2, key, canonical, digest, require
def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    cache=a.cache.resolve();source=cache/"rig-studio-upstream/generations"/PIN["commit"];verify(source);lock=audit_lock(source)
    catalog=cache/"p11-studio-catalog/generations"/R2
    m=json.loads((catalog/"manifest.json").read_text());meta=dict(m);meta.pop("generation")
    require(key(meta)==R2,"R2 manifest integrity")
    scout=catalog/"models/scout-r2.glb";row=next(x for x in m["models"] if x["id"]=="scout-r2")
    require(scout.resolve()==scout and digest(scout)==row["sha256"] and scout.stat().st_size==row["bytes"],"Exact source")
    node=shutil.which("node");npm=shutil.which("npm");godot=Path(os.environ["GODOT_STUDIO_BIN"]).resolve()
    require(node and npm and subprocess.check_output([node,"--version"],text=True).strip()=="v"+PIN["node"],"Pinned Node required")
    version=subprocess.check_output([str(godot),"--version"],text=True,timeout=15).strip();require(version.startswith("4.7.2.stable"),"Godot version")
    root=cache/"p11-scout-visual-gait";root.mkdir(parents=True,exist_ok=True);gens=root/"generations";gens.mkdir(exist_ok=True)
    require(root.resolve()==root and gens.resolve()==gens and shutil.disk_usage(root).free>8*1024**3,"Safe cache and disk reserve")
    with (root/"build.lock").open("a") as l:
        fcntl.flock(l,fcntl.LOCK_EX)
        with tempfile.TemporaryDirectory(prefix=".visual-",dir=root) as td:
            work=Path(td);home=work/"home";home.mkdir();src=work/"src";batch=work/"batch";batch.mkdir()
            user=home/"user.npmrc";global_config=home/"global.npmrc";user.touch();global_config.touch()
            env={"HOME":str(home),"PATH":str(Path(node).parent)+":"+str(Path(npm).parent)+":/usr/bin:/bin","LANG":"C.UTF-8","CI":"true","XDG_DATA_HOME":str(home/"data"),"XDG_CONFIG_HOME":str(home/"config"),"XDG_CACHE_HOME":str(home/"cache"),"NPM_CONFIG_USERCONFIG":str(user),"NPM_CONFIG_GLOBALCONFIG":str(global_config),"NPM_CONFIG_CACHE":str(home/"npm-cache"),"NPM_CONFIG_IGNORE_SCRIPTS":"true","NPM_CONFIG_AUDIT":"false","NPM_CONFIG_FUND":"false"}
            shutil.copytree(source,src,ignore=shutil.ignore_patterns(".git"));patch(src)
            subprocess.run([npm,"ci","--ignore-scripts","--no-audit","--no-fund","--registry=https://registry.npmjs.org/"],cwd=src,env=env,check=True,timeout=360)
            require(digest(src/"package-lock.json")==lock["sha256"],"Lock changed")
            shutil.copyfile(HERE/"visual_gait.mjs",src/"src/tower/visual_gait.mjs")
            model=batch/"scout.glb";trial=batch/"trial.json"
            subprocess.run([node,"src/tower/visual_gait.mjs",str(scout),str(model),str(trial)],cwd=src,env=env,check=True,timeout=120)
            witness=work/"rest.json";witness.write_text(json.dumps(rest_points(model),allow_nan=False,separators=(",",":")))
            project=work/"probe";project.mkdir();(project/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Scout visual gait audit"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n')
            shutil.copyfile(HERE/"deformation_audit.gd",project/"probe.gd")
            r=subprocess.run([str(godot),"--headless","--path",str(project),"--quit-after","600","--script","res://probe.gd"],env={**env,"P11_DEFORMATION_GLB":str(model),"P11_REST_WITNESS":str(witness),"P11_MOVE_ONLY":"1"},capture_output=True,text=True,timeout=120)
            print(r.stdout,r.stderr,flush=True)
            lines=[x.removeprefix("P11_DEFORMATION_OK ") for x in r.stdout.splitlines() if x.startswith("P11_DEFORMATION_OK ")]
            require(r.returncode==0 and len(lines)==1 and "ERROR:" not in r.stderr,"Native visual candidate failed")
            report=json.loads(lines[0]);move=report["clips"]["Move"]
            lo,hi=move["min_xyz_m"],move["max_xyz_m"]
            require(set(report["clips"])=={"Move"} and report["triangles"]==6000 and report["vertices"]==7546 and report["rest_reference_error_mm"]<.02,"Native geometry or clip mismatch")
            require(move["samples"]==129 and move["frames_below_ground_3mm"]==0 and move["vertex_loop_seam_mm"]<=.2 and lo[1]>=-.003 and hi[1]<=.724 and all(lo[i]>=-.42 and hi[i]<=.42 for i in (0,2)),"Expanded preview envelope or seam failed")
            require(all(f["fore_aft_range_mm"]>=50 and f["max_y_mm"]-f["min_y_mm"]>=28 and f["near_ground_frames"]>20 for f in move["feet"].values()),"Visible stride/lift or ground phase insufficient")
            require(digest(scout)==row["sha256"],"Source changed")
            data={"schema":1,"revision":a.revision,"prototype_only":True,"visual_approval":False,"runtime_approved":False,"source_sha256":row["sha256"],"model_sha256":digest(model),"model_bytes":model.stat().st_size,"trial_sha256":digest(trial),"native":report,"godot":version,"scope":"Experimental wider .42m source-coordinate envelope and larger step/lift, no artistic approval or automatic runtime promotion."}
            gen=key(data);data["generation"]=gen;(batch/"manifest.json").write_text(canonical(data))
            dest=gens/gen
            if dest.exists():require((dest/"manifest.json").read_text()==canonical(data) and digest(dest/"scout.glb")==data["model_sha256"] and digest(dest/"trial.json")==data["trial_sha256"],"Cache drift")
            else:os.rename(batch,dest)
            fd,tmp=tempfile.mkstemp(prefix=".current-",dir=root)
            with os.fdopen(fd,"w") as f:f.write(canonical({"schema":1,"generation":gen,"manifest_sha256":digest(dest/"manifest.json")}))
            os.replace(tmp,root/"current.json")
    print("P11_SCOUT_VISUAL_GAIT_READY",gen,data["model_sha256"],flush=True)
if __name__=="__main__":main()
