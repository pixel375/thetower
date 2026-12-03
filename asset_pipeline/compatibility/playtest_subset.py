"""Opt-in playtest subset of the verified runtime package, not a game loader."""
import argparse, collections, fcntl, json, os, re, shutil, sys, tempfile
from pathlib import Path
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"runtime_package"))
from package import verify_package, atomic_pointer, require, read, digest, checked, identity, json_text, safe_relative

def select(manifest,compat):
    assets=manifest["assets"]
    require(compat["prototype_only"] is True and compat["automatic_activation"] is False,"Invalid compatibility status")
    require(compat["p0_bindings"]==manifest["legacy_gameplay_bindings"],"P0 mappings changed")
    require(not compat["unmapped_materials"],"Unmapped live materials")
    live=set(compat["live_expansion"])
    require(live=={k for k,v in compat["expansion"].items() if v["active_in_reviewed_main"]},"Expansion activation mismatch")
    bindings=dict(compat["p0_bindings"])
    for key in sorted(live):
        require(key not in bindings,"Duplicate expansion binding")
        row=compat["expansion"][key]
        bindings[key]={k:row[k] for k in ("model","icon","model_file","icon_file")}
        bindings[key]["preview_only"]=False
    chosen=set()
    for key,row in bindings.items():
        for kind in ("model","icon"):
            asset=row[kind]
            require(asset in assets and asset.split(".")[2]==kind and row[kind+"_file"]==assets[asset]["file"],"Invalid binding "+key)
            chosen.add(asset)
    for key,row in compat["material_icons"].items():
        asset=row["icon"]
        require(asset in assets and asset.split(".")[2]=="icon" and row["file"]==assets[asset]["file"],"Invalid material icon "+key)
        chosen.add(asset)
    return {k:assets[k] for k in sorted(chosen)},bindings

def verify_subset(folder,manifest):
    require(folder.is_dir() and folder.resolve()==folder,"Unsafe subset directory")
    require(read(folder,folder/"manifest.json")==manifest,"Subset manifest mismatch")
    body=dict(manifest);generation=body.pop("generation")
    require(generation==identity(body),"Subset identity mismatch")
    expected={"manifest.json"};total=0
    for key,row in manifest["assets"].items():
        rel=safe_relative(row["file"]).as_posix()
        require(rel not in expected,"Duplicate subset path")
        p=checked(folder,folder/rel)
        require(p.stat().st_size==row["bytes"] and digest(folder,p)==row["sha256"],"Subset payload "+key)
        expected.add(rel);total+=row["bytes"]
    actual=set()
    for p in folder.rglob("*"):
        require(not p.is_symlink() and (p.is_dir() or p.is_file()),"Unexpected subset entry")
        if p.is_file():actual.add(p.relative_to(folder).as_posix())
    require(actual==expected and total==manifest["total_payload_bytes"],"Subset inventory mismatch")

def run(root,main_sha,revision):
    ptr=read(root,root/"runtime-asset-package"/"current.json")
    gen=ptr["generation"];require(re.fullmatch("[0-9a-f]{64}",gen),"Package generation")
    folder=root/"runtime-asset-package"/"generations"/gen
    manifest=read(root,folder/"manifest.json");verify_package(folder,manifest)
    compat=read(root,root/"asset-compatibility"/"current.json")
    require(compat["reviewed_main"]==main_sha and compat["package_generation"]==gen and compat["package_manifest_sha256"]==digest(folder,folder/"manifest.json"),"Fresh matching compatibility required")
    assets,bindings=select(manifest,compat)
    counts=dict(collections.Counter(k.split(".")[2] for k in assets))
    total=sum(row["bytes"] for row in assets.values())
    require(counts=={"model":41,"icon":53} and len(bindings)==42 and len(compat["material_icons"])==12,"Reviewed playtest roster drift")
    require(total<manifest["total_payload_bytes"],"Subset did not reduce payload")
    body={"schema":1,"prototype_only":True,"release_ready":False,"automatic_activation":False,
          "reviewed_main":main_sha,"source_generation":gen,"assets":assets,"bindings":bindings,
          "material_icons":compat["material_icons"],"counts":counts,"total_payload_bytes":total,
          "full_payload_bytes":manifest["total_payload_bytes"],"legacy_effects_required":True,
          "notes":"Optional model/icon subset only. Not a replacement for P0 or expansion staging. Retain legacy symbols and shot styles. No music, sound, atlases, future concepts or automatic activation."}
    result=dict(body,generation=identity(body))
    target=root/"playtest-asset-subset";gens=target/"generations"
    require(target.resolve()==target and gens.resolve()==gens,"Unsafe subset root")
    gens.mkdir(parents=True,exist_ok=True)
    lock=target/"export.lock";require(not lock.is_symlink(),"Unsafe lock")
    with lock.open("a") as handle:
        fcntl.flock(handle,fcntl.LOCK_EX)
        dest=gens/result["generation"]
        if not dest.exists():
            require(shutil.disk_usage(target).free>total+512*1024**2,"Disk reserve")
            with tempfile.TemporaryDirectory(prefix=".subset-",dir=target) as d:
                stage=Path(d)/"package";stage.mkdir()
                for row in assets.values():
                    dst=stage/row["file"];dst.parent.mkdir(parents=True,exist_ok=True)
                    shutil.copyfile(checked(folder,folder/row["file"]),dst)
                (stage/"manifest.json").write_text(json_text(result))
                verify_subset(stage,result);os.rename(stage,dest)
        verify_subset(dest,result)
        atomic_pointer(target/"current.json",{"schema":1,"generation":result["generation"],"verified_revision":revision,
            "manifest":"generations/"+result["generation"]+"/manifest.json","prototype_only":True,"automatic_activation":False})
    print(f"PLAYTEST_SUBSET_OK count={len(assets)} models={counts['model']} icons={counts['icon']} bindings={len(bindings)} bytes={total} full_bytes={manifest['total_payload_bytes']} generation={result['generation']}",flush=True)
if __name__=="__main__":
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--main-sha",required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    require(all(re.fullmatch("[0-9a-f]{40}",v) for v in (a.main_sha,a.revision)),"Invalid revision")
    run(a.root.resolve(),a.main_sha,a.revision)
