"""Export the exact validated P0 model set for a separate game integration pass.
No gameplay changes, no modification of reference catalogs or main checkout.
"""
import argparse
import fcntl
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import sys
import tempfile

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"review"))
from audit import require,regular,digest,read_json,png,atomic
from glb import inspect,MAX_GLB

# Existing game IDs are deliberately not renamed to proposed V0.2 names.
GROUPS={
 "settlement":{
  "hq":("landmark-catalog","ref03_hq"),
  "tower-research":("civic-catalog","a04_tower-research"),
  "commanders":("civic-catalog","a04_commanders"),
  "lumber":("extraction-catalog","ref02_lumber"),
  "quarry":("extraction-catalog","ref02_quarry"),
  "copper-mine":("playtest-catalog","p0_copper-mine"),
  "iron-mine":("playtest-catalog","p0_iron-mine"),
  "raw-warehouse":("landmark-catalog","ref03_raw-warehouse"),
  "crafted-warehouse":("playtest-catalog","p0_crafted-warehouse"),
  "workshop":("playtest-catalog","p0_workshop")},
 "tower":{"starter-projectile":("reference-catalog","ref01_starter_A"),
  **{k:("combat-catalog","p0_"+k) for k in ("heavy-ballista","slowing-tower","anti-air-tower","starter-commander","preview-dual","preview-burn","preview-poison","preview-slow")}},
 "enemy":{"scout":("environment-catalog","ref04_scout"),
  **{k:("playtest-catalog","p0_"+k) for k in ("guard","mini-guardian","final-guardian","winged-scout","swift-flier")}},
 "environment":{k:("environment-catalog","ref04_"+k) for k in ("grass","path","vegetation","rock","wood","stone","copper","iron")}
}
# Actual existing combat feedback uses instant traces, not traveling projectile simulation.
# Presentation-only candidate styles, all values are editable art suggestions.
SHOT_STYLES={
 "starter-projectile":{"color":"#ffdb75","width":.045,"duration":.12},
 "heavy-ballista":{"color":"#e6b076","width":.075,"duration":.12},
 "anti-air-tower":{"color":"#d0eaf0","width":.05,"duration":.12},
 "slowing-tower":{"color":"#79c9ef","width":.07,"duration":.12},
 "starter-commander":{"color":"#fff1bc","width":.055,"duration":.12},
 "preview-dual":{"color":"#d0eaf0","width":.05,"duration":.12},
 "preview-burn":{"color":"#f29843","width":.07,"duration":.12},
 "preview-poison":{"color":"#8cca65","width":.07,"duration":.12},
 "preview-slow":{"color":"#79c9ef","width":.07,"duration":.12}
}
# Original, simple reusable vector symbols; transparent, no fonts or external assets.
SYMBOLS={
 "burn":'<path fill="#f29843" stroke="#563725" stroke-width="3" d="M34 5C39 22 58 25 53 43 49 60 18 64 11 43 6 29 19 19 25 15 23 29 34 29 34 5Z"/><path fill="#ffe29a" d="M31 29C31 40 43 42 39 49 33 58 21 51 23 43Z"/>',
 "poison":'<path fill="#8cca65" stroke="#354b2a" stroke-width="3" d="M32 5Q47 24 52 37Q58 57 32 58Q6 57 12 37Q17 24 32 5Z"/><circle cx="25" cy="40" r="5" fill="#354b2a"/><circle cx="39" cy="40" r="5" fill="#354b2a"/>',
 "slow":'<g stroke="#79c9ef" stroke-width="6" stroke-linecap="round"><path d="M32 6V58M9 19L55 45M9 45L55 19M22 10L32 20 42 10M22 54L32 44 42 54"/></g>',
 "shield":'<path fill="#79b9df" stroke="#344b68" stroke-width="3" d="M32 5L53 13V33Q51 48 32 59Q13 48 11 33V13Z"/><path d="M32 14V48" stroke="#dbf1ff" stroke-width="4"/>',
 "regen":'<circle cx="32" cy="32" r="25" fill="#477d55" stroke="#243f31" stroke-width="3"/><path d="M32 17V47M17 32H47" stroke="#d6f6cc" stroke-width="8" stroke-linecap="round"/>',
 "coin":'<circle cx="32" cy="32" r="25" fill="#e0ad4c" stroke="#715222" stroke-width="4"/><circle cx="32" cy="32" r="17" fill="none" stroke="#ffe1a0" stroke-width="3"/><path d="M32 20V44" stroke="#715222" stroke-width="5" stroke-linecap="round"/>',
 "impact":'<path fill="#fff1bc" stroke="#e0ad4c" stroke-width="2" d="M32 4L38 22 56 10 46 28 61 32 46 38 54 55 38 45 32 61 26 45 10 55 19 38 3 32 19 26 8 10 26 22Z"/>',
 "muzzle":'<path fill="#ffe29a" stroke="#e0ad4c" stroke-width="2" d="M32 4L40 23 59 32 40 40 32 60 24 40 5 32 24 23Z"/><circle cx="32" cy="32" r="8" fill="#fffdf1"/>'
}

def json_text(v):return json.dumps(v,sort_keys=True,indent=2)+"\n"

def load_entry(root,catalog,name):
    folder=root/catalog
    pointer=read_json(root,folder/"current.json")
    key=pointer.get("generation","")
    require(pointer.get("schema")==1 and re.fullmatch("[0-9a-f]{64}",key),"Invalid pointer "+catalog)
    require(re.fullmatch("[0-9a-f]{40}",pointer.get("verified_revision","")),"Invalid revision")
    gen=folder/"generations"/key
    manifest=read_json(root,gen/"manifest.json")
    require(manifest.get("schema")==1 and manifest.get("generation")==key and manifest.get("models")==pointer.get("models"),"Pointer mismatch "+catalog)
    entries=[e for e in manifest["models"] if e["file"]==name+".glb"]
    require(len(entries)==1,"Missing or duplicate "+name)
    e=entries[0];model=gen/"models"/e["file"];icon=gen/"previews"/name/"icon64.png"
    require(20<=regular(root,model).stat().st_size==e["bytes"]<=MAX_GLB and digest(root,model)==e["sha256"],"Model integrity "+name)
    png(root,icon,64);require(digest(root,icon)==e["files"]["icon64"],"Icon integrity "+name)
    structural=inspect(model.read_bytes())
    require(set(structural["animations"])==set(e["animations"]),"Clip integrity "+name)
    report=read_json(root,gen/"source"/(name+".json"))
    require(report==e["report"] and digest(root,gen/"source"/(name+".json"))==e["files"][".json"],"Report integrity "+name)
    return model,icon,{"catalog":catalog,"asset":name,"generation":key,"built_revision":manifest["built_revision"],
      "sha256":e["sha256"],"icon_sha256":e["files"]["icon64"],"bytes":e["bytes"],"clips":e["animations"],
      "triangles":structural["triangles"],"bounds_min":report.get("bounds_min"),"bounds_max":report.get("bounds_max")}

def export(root,revision):
    rows=[];files=[]
    for group,items in GROUPS.items():
        for id,(catalog,name) in items.items():
            model,icon,info=load_entry(root,catalog,name)
            info.update({"group":group,"id":id,"preview_only":id.startswith("preview-"),
                "model":"models/"+group+"/"+id+".glb","icon":"icons/"+group+"/"+id+".png"})
            rows.append(info);files.extend([(model,info["model"],info["sha256"]),(icon,info["icon"],info["icon_sha256"])])
    require(len(rows)==33,"Incomplete roster")
    require(set(SHOT_STYLES)==set(GROUPS["tower"]),"Shot style roster")
    target=root/"p0-handoff";gens=target/"generations"
    require(target.resolve()==target and gens.resolve()==gens,"Unsafe handoff path")
    gens.mkdir(parents=True,exist_ok=True)
    # Exact source generation and exported presentation content determine identity.
    effects={k:'<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 64 64">'+v+'</svg>\n' for k,v in SYMBOLS.items()}
    identity={"schema":1,"models":rows,"shot_styles":SHOT_STYLES,"effects":effects}
    key=hashlib.sha256(json_text(identity).encode()).hexdigest()
    manifest={"schema":1,"generation":key,"prototype_only":True,"release_art_approval":False,
        "models":rows,"shot_styles":SHOT_STYLES,"effects":[{"id":k,"file":"effects/"+k+".svg","sha256":hashlib.sha256(v.encode()).hexdigest()} for k,v in effects.items()],
        "aliases":{"expedition-hq":{"group":"settlement","id":"hq"}},
        "notes":"Presentation only. Current gameplay determines all positions, movement, targeting, hits and status duration. No automatic integration."}
    with (target/"export.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        dest=gens/key
        if not dest.exists():
            require(shutil.disk_usage(target).free>5*1024**3+sum(row["bytes"] for row in rows),"Disk reserve")
            with tempfile.TemporaryDirectory(prefix=".handoff-",dir=target) as temp:
                stage=Path(temp)/"package";stage.mkdir()
                for src,rel,sha in files:
                    dst=stage/rel;dst.parent.mkdir(parents=True,exist_ok=True)
                    shutil.copyfile(src,dst);require(digest(stage,dst)==sha,"Copy integrity "+rel)
                (stage/"effects").mkdir()
                for k,v in effects.items():(stage/"effects"/(k+".svg")).write_text(v)
                (stage/"manifest.json").write_text(json_text(manifest))
                os.rename(stage,dest)
        require(read_json(target,dest/"manifest.json")==manifest,"Handoff manifest mismatch")
        for _,rel,sha in files:require(digest(target,dest/rel)==sha,"Handoff integrity "+rel)
        for e in manifest["effects"]:require(digest(target,dest/e["file"])==e["sha256"],"Effect integrity "+e["id"])
        atomic(target/"current.json",json_text({"schema":1,"generation":key,"verified_revision":revision,"manifest":"generations/"+key+"/manifest.json","prototype_only":True}))
    print("P0_HANDOFF_READY count=33 icons=33 effects=8",key,flush=True)
    print("P0_HANDOFF_COUNTS",json.dumps({k:len(v) for k,v in GROUPS.items()}),flush=True)
    return dest

if __name__=="__main__":
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    require(re.fullmatch("[0-9a-f]{40}",a.revision),"Invalid revision")
    export(a.root.resolve(),a.revision)
