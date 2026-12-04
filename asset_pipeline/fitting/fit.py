"""Measure existing imported models and propose footprint-first fit profiles.
No model rewrites or game-side activation. Static bounds/aim yaw only.
"""
import argparse, json, math, os, re, subprocess, sys, tempfile
from pathlib import Path
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"runtime_package"))
from package import read, checked, require, atomic_pointer
sys.path.insert(0,str(HERE.parent/"compatibility"))
from playtest_subset import verify_subset

def fit(size,old_width,old_height,width,height,yaw=None):
    x,y,z=size
    require(all(math.isfinite(v) and v>0 for v in (x,y,z,old_width,old_height,width,height)),"Invalid fit dimensions")
    old=min(old_width/max(x,z),old_height/y)
    sweep=max(x,z) if yaw is None else max(x,z,2*max(yaw))
    new=min(width/sweep,height/y)
    require(math.isfinite(new) and new>0,"Invalid fit scale")
    return {"old_scale":old,"proposed_scale":new,"scale_change":new/old,
      "old_dimensions":[v*old for v in size],"proposed_dimensions":[v*new for v in size],
      "old_footprint_fill":[x*old/old_width,z*old/old_width],
      "proposed_footprint_fill":[x*new/width,z*new/width],
      "proposed_max_yaw_width":sweep*new,"footprint_limit":width,"height_limit":height,
      "needs_geometry_review":min(x,z)*new/width<.65 or new<old*.99}

def run(root,main_dir,main_sha,revision,godot):
    view=(main_dir/"game/SettlementView.cs").read_text()
    exp=(main_dir/"game/ExpeditionView.cs").read_text()
    loader=(main_dir/"game/P0Art.cs").read_text()
    # Fail on loader/call-site drift rather than assuming old dimensions.
    for token in ('Vector3.Zero,.94f,1.4f','1.96f,2.2f'):
        require(token in view,"Settlement fit contract changed "+token)
    for token in ('Vector3.Zero,1.1f,1.5f','2.3f,2.1f','size:size*2.4f,size'):
        require(token in exp,"Expedition fit contract changed "+token)
    require("Math.Min(width/Math.Max(size.X,size.Z),height/size.Y)" in loader,"Fit formula changed")
    # Historical P7.01 baseline, independent of newer live roster pointers.
    key="08b869b5e371aee8ea917f3a52127f80753f77d50de58faa633130bf60388f95"
    folder=root/"playtest-asset-subset"/"generations"/key
    manifest=read(root,folder/"manifest.json");verify_subset(folder,manifest)
    require(manifest["generation"]==key and manifest["reviewed_main"]=="71baa3f447f3f37014e3d9302bebc09e7de4db73","Subset identity")
    # Current main has no new active structures/material IDs at this pinned revision.
    materials={x["id"] for x in json.loads((main_dir/"content/settlement-start.json").read_text())["materials"]}
    require(materials==set(manifest["material_icons"]),"Material roster drift")
    from re import search,findall
    match=search(r'expansion:\s*building\.TypeId\s+is\s+("[a-z-]+"(?:\s+or\s+"[a-z-]+")*)',view)
    require(match is not None,"Expansion roster missing")
    require(set(findall(r'"([a-z-]+)"',match.group(1)))=={"coal-mine","stone-processing-plant","oil-pump","liquid-storage-tank","smelter","oil-refinery","manufacturing-plant"},"Expansion roster drift")
    by_model={}
    for binding,row in sorted(manifest["bindings"].items()):by_model.setdefault(row["model"],[]).append(binding)
    assets=manifest["assets"]
    inputs=[{"id":k,"sha256":assets[k]["sha256"],"path":str(checked(folder,folder/assets[k]["file"])),"group":v[0].split("/")[0]} for k,v in by_model.items()]
    require(len(inputs)==42,"Fit roster drift")
    with tempfile.TemporaryDirectory(prefix="tower-fit-") as d:
        work=Path(d);(work/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Tower model fit probe"\n')
        (work/"probe.gd").write_bytes((HERE/"probe.gd").read_bytes())
        (work/"input.json").write_text(json.dumps(inputs))
        env=dict(os.environ,TOWER_FIT_INPUT=str(work/"input.json"),TOWER_FIT_OUTPUT=str(work/"output.json"),XDG_DATA_HOME=str(work/"data"),XDG_CONFIG_HOME=str(work/"config"),XDG_CACHE_HOME=str(work/"cache"))
        result=subprocess.run([godot,"--headless","--path",str(work),"--script","res://probe.gd"],env=env,capture_output=True,text=True,timeout=150)
        print(result.stdout);print(result.stderr)
        require(result.returncode==0 and "FIT_NATIVE_OK count=42" in result.stdout and "SCRIPT ERROR" not in result.stderr,"Native fit probe failed")
        measured=json.loads((work/"output.json").read_text())
    require(len(measured)==42 and {r["id"] for r in measured}==set(by_model),"Fit result coverage")
    rows=[]
    for item in measured:
        id=item["id"];keys=by_model[id];group=keys[0].split("/")[0]
        require(item["sha256"]==assets[id]["sha256"],"Fit source hash")
        size=item["size"]
        require(len(size)==3 and all(math.isfinite(v) and v>0 for v in size),"Invalid measured bounds")
        profiles={}
        for binding in keys:
            name=binding.split("/")[1]
            if group=="settlement":
                if name=="expedition-hq":limits=(2.3,2.1,2.3,2.8)
                elif name in ("hq","tower-research","commanders"):limits=(1.96,2.2,1.98,2.8)
                else:limits=(.94,1.4,.98,1.75)
                profiles[binding]=fit(size,*limits)
            elif group=="tower":
                profiles[binding]=fit(size,1.1,1.5,1.10,1.90,item["yaw_half_extent"])
        rows.append(dict(item,bindings=keys,profiles=profiles,manual_fit_review=(group in ("enemy","environment"))))
    profiles=[(k,v) for row in rows for k,v in row["profiles"].items()]
    require(len(profiles)==27,"Unexpected building/tower profile count")
    for k,v in profiles:
        require(v["proposed_max_yaw_width"]<=v["footprint_limit"]+1e-6 and v["proposed_dimensions"][1]<=v["height_limit"]+1e-6,"Fit exceeds proposed envelope "+k)
        print("FIT_PROFILE",k,"old_fill=",",".join(f"{x:.2f}" for x in v["old_footprint_fill"]),"new_fill=",",".join(f"{x:.2f}" for x in v["proposed_footprint_fill"]),"scale_ratio=",round(v["scale_change"],3),"geometry_review=",v["needs_geometry_review"])
    out=root/"asset-fit";require(out.resolve()==out,"Unsafe fit directory");out.mkdir(exist_ok=True)
    atomic_pointer(out/"current.json",{"schema":1,"revision":revision,"reviewed_main":main_sha,"subset_generation":key,"candidate_only":True,
      "automatic_activation":False,"animated_envelopes_verified":False,"rows":rows,
      "notes":["Provisional presentation-only limits. Preserve uniform scale and gameplay footprints; no game-side change.","Tower yaw envelope uses rest-pose mesh AABB corners, not full animated or recoil envelope.","Enemy, vegetation, deposit, path and obstacle sizing require separate category-specific pass.","Tier stars, muzzle/tracers, selection indicators and health bars require placement regression when profiles are adopted."]})
    print("ASSET_FIT_OK models=42 profiles=27",flush=True)
if __name__=="__main__":
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--main-dir",type=Path,required=True);p.add_argument("--main-sha",required=True);p.add_argument("--revision",required=True);p.add_argument("--godot",required=True);a=p.parse_args()
    require(all(re.fullmatch("[0-9a-f]{40}",v) for v in (a.main_sha,a.revision)),"Invalid revision")
    run(a.root.resolve(),a.main_dir.resolve(),a.main_sha,a.revision,a.godot)
