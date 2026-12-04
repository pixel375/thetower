"""P8.07b.2: immutable, opt-in trial packages, never mutate active cache or game."""
import argparse
import fcntl
import hashlib
import json
import os
from pathlib import Path
import shutil
import tempfile
from review import audit, canonical, hash_json, regular, require, read_json, digest, inspect, catalog, MAIN

STATIC={"raw-warehouse","crafted-warehouse","liquid-storage-tank"}

def checked_copy(base,source,target,sha):
    require(digest(base,source)==sha,"Source hash "+str(source))
    target.parent.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(source,target)
    require(digest(target.parent,target)==sha,"Copy hash "+str(target))

def rows_for(data,choice):
    result={}
    for row in data["rows"]:
        if row["selection_required"] and row["candidate"]!="p8_starter_"+choice:continue
        if row["legacy"] is None:continue
        k=(row["runtime_group"],row["runtime_id"])
        require(k not in result,"Duplicate trial binding")
        result[k]=row
    require(len(result)==35,"Expected 35 legacy replacements")
    return result

def replacement(root,r,old):
    new=set(r["stats"]["animations"])
    legacy=set(old["clips"])
    if new!=legacy:
        require(r["runtime_group"]=="settlement" and r["runtime_id"] in STATIC and not new and legacy=={"Idle"},"Unexpected clip difference "+r["candidate"])
    gen,m=catalog(root,r["catalog"],r["generation"])
    entry=next(e for e in m["models"] if e["file"]==r["candidate"]+".glb")
    require(entry["sha256"]==r["sha256"],"Candidate drift")
    model=regular(root,gen/"models"/entry["file"])
    icon=regular(root,root/r["views"]["icon64"])
    return model,icon,entry,m

def materialize(root,base,out,manifest,mapped,expansion):
    rows=[];replaced=set()
    for legacy in manifest["models"]:
        row=dict(legacy);k=(row["group"],row["id"])
        model=regular(base,base/row["model"]);icon=regular(base,base/row["icon"])
        require(digest(base,model)==row["sha256"] and digest(base,icon)==row["icon_sha256"],"Legacy staged integrity "+str(k))
        if k in mapped:
            r=mapped[k]
            model,icon,e,m=replacement(root,r,row)
            meta=e["report"]
            row.update(sha256=e["sha256"],icon_sha256=e["files"]["icon64"],clips=e["animations"])
            if expansion:
                row.update(source_generation=r["generation"])
            else:
                row.update(catalog=r["catalog"],asset=r["candidate"],generation=r["generation"],
                    built_revision=m["built_revision"],bytes=e["bytes"],triangles=r["stats"]["triangles"],
                    bounds_min=meta.get("bounds_min"),bounds_max=meta.get("bounds_max"))
            replaced.add(k)
            checked_copy(root,model,out/row["model"],row["sha256"])
            checked_copy(root,icon,out/row["icon"],row["icon_sha256"])
        else:
            checked_copy(base,model,out/row["model"],row["sha256"])
            checked_copy(base,icon,out/row["icon"],row["icon_sha256"])
        require(set(inspect((out/row["model"]).read_bytes())["animations"])==set(row["clips"]),"Trial clip integrity "+str(k))
        rows.append(row)
    updated=dict(manifest,models=rows)
    if expansion:
        require(len(rows)==36 and len(replaced)==13,"Expansion replacement count")
        (out/"manifest.json").write_text(canonical(updated))
        (out/".tower-expansion-generated").write_text("proposal-only\n")
    else:
        require(len(rows)==33 and len(replaced)==22,"P0 replacement count")
        for e in manifest["effects"]:
            checked_copy(base,base/e["file"],out/e["file"],e["sha256"])
        identity={"schema":1,"models":rows,"shot_styles":manifest["shot_styles"],
                  "effects":{e["id"]:(out/e["file"]).read_text() for e in manifest["effects"]}}
        key=hash_json(identity)
        updated.update(generation=key,notes="Opt-in P8 trial; prototype only; no release art approval.")
        (out/"manifest.json").write_text(canonical(updated))
    return updated,replaced

def build(root,baseline,stage,data,revision):
    p0=baseline/"p0_assets";exp=baseline/"expansion_assets"
    require((p0/".tower-p0-generated").is_file() and (exp/".tower-expansion-generated").is_file(),"Expected isolated legacy staged packages")
    p0m=read_json(p0,p0/"manifest.json");expm=read_json(exp,exp/"manifest.json")
    require(p0m["prototype_only"] is True and p0m["release_art_approval"] is False and expm["proposal_only"] is True,"Legacy contract flags")
    genkeys={}
    for choice in ("A","B"):
        mapped=rows_for(data,choice)
        hold=stage/("p0-"+choice)
        hold.mkdir()
        out=hold/"payload";out.mkdir()
        updated,replaced=materialize(root,p0,out,p0m,mapped,False)
        key=updated["generation"];genkeys[choice]=key
        dest=hold/"generations";dest.mkdir()
        os.rename(out,dest/key)
        (hold/"current.json").write_text(canonical({"schema":1,"generation":key,"verified_revision":revision,
            "manifest":f"generations/{key}/manifest.json","prototype_only":True}))
    exp_out=stage/"expansion_assets";exp_out.mkdir()
    updated,exp_replaced=materialize(root,exp,exp_out,expm,rows_for(data,"A"),True)
    require(len(exp_replaced)==13,"Expansion mapping")
    # Two new props remain intentionally unmapped until runtime placement review.
    return {"schema":1,"main_revision":MAIN,"candidate_review":hash_json(data),"prototype_only":True,
        "integration_approved":False,"p0_variants":genkeys,"expansion_replacements":13,"p0_replacements_per_variant":22,
        "static_storage":sorted(STATIC),"deferred_environment":["entrance","border"]}

def inventory(root):
    return {str(p.relative_to(root)):digest(root,p) for p in sorted(root.rglob("*")) if p.is_file() and p.name!="trial.json"}

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--cache",type=Path,required=True)
    p.add_argument("--baseline",type=Path,required=True)
    p.add_argument("--revision",required=True)
    a=p.parse_args()
    import re
    require(re.fullmatch("[0-9a-f]{40}",a.revision),"Revision")
    root=a.cache.resolve();base=a.baseline.resolve()
    data=audit(root)
    require(sum(r["contract"]=="clip_contract_review" for r in data["rows"])==3,"Expected only storage clip differences")
    out=root/"p8-runtime-trial";out.mkdir(exist_ok=True)
    with (out/"trial.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        gens=out/"generations";gens.mkdir(exist_ok=True)
        require(shutil.disk_usage(out).free>5*1024**3+128*1024**2,"Disk reserve")
        with tempfile.TemporaryDirectory(prefix=".trial-",dir=out) as tmp:
            stage=Path(tmp)/"payload";stage.mkdir()
            summary=build(root,base,stage,data,a.revision)
            # Revision is recorded in staged pointer; identity pins every file.
            files=inventory(stage)
            require(sum((stage/k).stat().st_size for k in files)<128*1024**2,"Trial payload budget")
            summary["files"]=files
            key=hash_json(summary)
            (stage/"trial.json").write_text(canonical(summary))
            dest=gens/key
            if dest.exists():
                require(read_json(dest,dest/"trial.json")==summary and inventory(dest)==files,"Trial cache mismatch")
                print("P8_TRIAL_CACHE_HIT",key)
            else:os.rename(stage,dest)
        fd,temp=tempfile.mkstemp(prefix=".pointer-",dir=out)
        with os.fdopen(fd,"w") as f:f.write(canonical({"schema":1,"generation":key,"trial":f"generations/{key}/trial.json"}))
        os.replace(temp,out/"current.json")
    print("P8_TRIAL_READY variants=2 p0=33 expansion=36 replacements=35 static=3",key,flush=True)
if __name__=="__main__":main()
