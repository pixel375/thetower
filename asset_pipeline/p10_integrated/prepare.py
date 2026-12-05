"""P10.04c.1: exact model replacement in an isolated cumulative review.
No active cache pointers or main checkout changes. Temporary trial packages
are built from the previously verified immutable P8 trial, not mutable P0.
"""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"p9_ui"))
import combined
# combined imports the P8 review family first; use that exact module.
from review import catalog, checked, require, regular, read_json, digest, canonical, hash_json, png, VIEWS
from trial import materialize, inventory, rows_for, checked_copy
require(Path(sys.modules["trial"].__file__).resolve()==HERE.parent/"p8_review"/"trial.py","Unexpected trial helper")
PINS=[["p10-starter-catalog","c9b8fda9f21737dbb311eaa82bd3f189526ad626b0007636f17f3f66b930d2ca",["starter_A","starter_B"],"tower"],["p10-tower-family-catalog","e4fa32b42fbf1d435a1cccc1a0b42a9fee917d34f9e809fedd56642512528c27",["heavy-ballista","slowing-tower","anti-air-tower"],"tower"],["p10-environment-catalog","80d74430650be9d9f9c4fd9be5b1c18967ad5e80acac994980a825955985647e",["entrance","rock","border"],"environment"],["p10-landmark-catalog","54257af32030e2e67226278e09748464c9f2e5f669c0a591d5b270016489e4ea",["hq","hq-t2","hq-t3","hq-t4","tower-research","commanders"],"settlement"],["p10-industry-catalog","aa11ee823cbc078dfded3d99a4224e9312f9f055d3a2f49f88d802a488b5aae0",["lumber","quarry","copper-mine","iron-mine","coal-mine","oil-pump","workshop","stone-processing-plant"],"settlement"],["p10-power-catalog","0b7426b45bd746f44294f5ea1734da159191fbcafcbfd416bb457d549790ff07",["raw-warehouse","crafted-warehouse","liquid-storage-tank","smelter","oil-refinery","manufacturing-plant","basic-generator","oil-power-plant","solar-panel-station"],"settlement"],["p10-unit-catalog","208c5ddccc9c9d3137614f2775163365a47a1ccfcabb16083d6e06eaf8c37d1f",["scout","guard","mini-guardian","final-guardian","winged-scout","swift-flier","starter-commander"],"enemy"]]

def candidates(root):
    rows=[]
    seen=set()
    for name,key,ids,group in PINS:
        gen,manifest=catalog(root,name,key)
        require([e["file"] for e in manifest["models"]]==["p8_"+id+".glb" for id in ids],"P10 roster "+name)
        for id,entry in zip(ids,manifest["models"]):
            stem,model,stats=checked(root,gen,entry)
            require(id not in seen,"Duplicate P10 ID "+id)
            seen.add(id)
            report=gen/"source"/(stem+".json")
            source=gen/"source"/(stem+".blend")
            require(read_json(root,report)==entry["report"] and digest(root,report)==entry["files"][".json"],"P10 report integrity "+id)
            require(digest(root,source)==entry["source_sha256"]==entry["files"][".blend"],"P10 source integrity "+id)
            views={}
            for view,size in VIEWS.items():
                image=gen/"previews"/stem/(view+".png")
                png(root,image,size)
                require(digest(root,image)==entry["files"][view],"P10 image integrity "+id)
                views[view]=str(image.relative_to(root))
            rows.append({"candidate":stem,"catalog":name,"generation":key,
                "runtime_group":"tower" if id=="starter-commander" else group,
                "runtime_id":"starter-projectile" if id in ("starter_A","starter_B") else id,
                "sha256":entry["sha256"],"stats":stats,"views":views,
                "selection_required":id in ("starter_A","starter_B"),
                "legacy":None if id in ("entrance","border") else True})
    require(len(rows)==38 and len(seen)==38,"P10 candidate roster")
    return {"rows":rows}

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--cache",type=Path,required=True)
    p.add_argument("--checkout",type=Path,required=True)
    p.add_argument("--stage",type=Path,required=True)
    p.add_argument("--revision",required=True)
    a=p.parse_args()
    import re
    require(re.fullmatch("[0-9a-f]{40}",a.revision),"Bad revision")
    root=a.cache.resolve();checkout=a.checkout.resolve();stage=a.stage.resolve()
    workspace=Path(os.environ["GITHUB_WORKSPACE"]).resolve()
    temp=Path(os.environ["RUNNER_TEMP"]).resolve()
    require(os.environ.get("GITHUB_ACTIONS")=="true" and checkout==workspace/"ui-main" and
            stage.is_relative_to(temp) and stage!=temp and not stage.exists(),"Isolated CI stage required")
    require(shutil.disk_usage(temp).free>5*1024**3+256*1024**2,"Disk reserve")
    prior=root/"p8-runtime-trial"/"generations"/combined.art.TRIAL
    meta=read_json(prior,prior/"trial.json")
    require(hash_json(meta)==combined.art.TRIAL and meta["p0_variants"]==combined.art.EXPECTED and
            meta["prototype_only"] is True and meta["integration_approved"] is False and
            inventory(prior)==meta["files"],"Prior trial integrity")
    data=candidates(root)
    stage.mkdir()
    keys={}
    replaced_roster={}
    for choice in ("A","B"):
        base=prior/("p0-"+choice)/"generations"/combined.art.EXPECTED[choice]
        manifest=read_json(base,base/"manifest.json")
        require(manifest["generation"]==combined.art.EXPECTED[choice] and manifest["prototype_only"] is True and manifest["release_art_approval"] is False,"P8 P0 baseline")
        hold=stage/("p0-"+choice);hold.mkdir()
        payload=hold/"payload";payload.mkdir()
        mapped=rows_for(data,choice)
        updated,replaced=materialize(root,base,payload,manifest,mapped,False)
        require(len(replaced)==22,"P10 P0 replacements")
        updated["notes"]="Opt-in P10 review; prototype only; no release art approval."
        (payload/"manifest.json").write_text(canonical(updated))
        key=updated["generation"]
        keys[choice]=key
        dest=hold/"generations";dest.mkdir()
        os.rename(payload,dest/key)
        (hold/"current.json").write_text(canonical({"schema":1,"generation":key,"verified_revision":a.revision,
            "manifest":f"generations/{key}/manifest.json","prototype_only":True}))
        replaced_roster[choice]=replaced
    expansion=prior/"expansion_assets"
    manifest=read_json(expansion,expansion/"manifest.json")
    require(manifest["proposal_only"] is True,"Prior expansion flags")
    out=stage/"expansion_assets";out.mkdir()
    updated,replaced=materialize(root,expansion,out,manifest,rows_for(data,"A"),True)
    require(len(replaced)==13 and all(not (replaced&replaced_roster[c]) and replaced|replaced_roster[c]==set(rows_for(data,c)) for c in ("A","B")),"P10 exact replacement coverage")
    require(keys["A"]!=keys["B"] and all(keys[c]!=combined.art.EXPECTED[c] for c in keys),"P10 package identity")
    env=stage/"environment";env.mkdir()
    for row in data["rows"]:
        id=row["runtime_id"]
        if id not in ("entrance","border"):continue
        gen,m=catalog(root,row["catalog"],row["generation"])
        entry=next(e for e in m["models"] if e["file"]==row["candidate"]+".glb")
        _,model,stats=checked(root,gen,entry)
        require(not stats["animations"],"Decorative model contract "+id)
        checked_copy(root,model,env/(id+".glb"),row["sha256"])
    require({p.name for p in env.iterdir()}=={"entrance.glb","border.glb"},"P10 environment coverage")
    # Keep the cumulative UI and terrain preparation unchanged. Replace its
    # verified P8 payload only after all P10 source checks and copies succeed.
    subprocess.run([sys.executable,str(HERE.parent/"p10_hud"/"prepare.py"),
        "--cache",str(root),"--checkout",str(checkout)],check=True)
    dst=checkout/"game"/"expansion_assets"
    require(inventory(dst)==inventory(expansion),"Staged P8 expansion identity")
    shutil.rmtree(dst)
    shutil.copytree(out,dst)
    require(inventory(dst)==inventory(out),"P10 expansion copy")
    for name in ("entrance","border"):
        dst=checkout/"game"/"p8_environment"/(name+".glb")
        require(digest(checkout,dst)==combined.world.HASHES[name],"Prior decorative payload")
        checked_copy(stage,env/(name+".glb"),dst,digest(stage,env/(name+".glb")))
    summary={"schema":1,"prototype_only":True,"integration_approved":False,
        "main_revision":combined.MAIN,"asset_revision":a.revision,"baseline_trial":combined.art.TRIAL,
        "catalogs":{p[0]:p[1] for p in PINS},"p0_variants":keys,
        "p0_replacements_per_variant":22,"expansion_replacements":13,"environment_replacements":2,
        "files":inventory(stage)}
    require(sum((stage/k).stat().st_size for k in summary["files"])<256*1024**2,"Temporary trial budget")
    (stage/"trial.json").write_text(canonical(summary))
    print("P10_INTEGRATED_PREPARED models=38 replacements_per_variant=37",hash_json(summary),flush=True)
    for choice,key in keys.items():print("P10_INTEGRATED_P0",choice,key,flush=True)

if __name__=="__main__":main()
