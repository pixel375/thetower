"""Build a separate, immutable, local prototype runtime package from the audited registry.

No main checkout, legacy P0 handoff, source cache or game settings are modified.
"""
import argparse, fcntl, hashlib, json, os, re, shutil, sys, tempfile
from pathlib import Path, PurePosixPath
from collections import Counter
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"registry"))
from resolve import checked, digest, require, read, ID

EXPECTED={"model":145,"icon":216,"sprite":32,"sound":20,"music":7}
HEX=re.compile(r"[0-9a-f]{64}")
EXT={"model":{".glb"},"icon":{".png",".svg"},"sprite":{".png"},"sound":{".wav"},"music":{".wav"}}
FOLDERS={"model":"models","icon":"icons","sprite":"effects","sound":"sounds","music":"music"}

def json_text(obj):
    return json.dumps(obj,sort_keys=True,indent=2,ensure_ascii=True)+"\n"
def identity(obj):
    return hashlib.sha256(json_text(obj).encode()).hexdigest()
def safe_relative(value):
    p=PurePosixPath(value)
    require(not p.is_absolute() and p.parts and p.as_posix()==value and all(x not in (".","..") and re.fullmatch("[a-z0-9][a-z0-9._-]*",x) for x in p.parts),"Invalid package path "+value)
    return p
def runtime_path(asset_id,suffix):
    require(ID.fullmatch(asset_id) is not None,"Invalid asset ID "+asset_id)
    cat,name,kind,*variants=asset_id.split(".")
    require(kind in EXT and suffix in EXT[kind],"Invalid representation "+asset_id)
    stem=name+("."+".".join(variants) if variants else "")
    if kind=="sprite":rel=f"effects/{cat}/{stem}/atlas.png"
    else:rel=f"{FOLDERS[kind]}/{cat}/{stem}{suffix}"
    return safe_relative(rel).as_posix()
def package_manifest(identity_data):
    return dict(identity_data,generation=identity(identity_data))
def verify_package(folder,manifest):
    require(folder.is_dir() and folder.resolve()==folder,"Unsafe package directory")
    require(read(folder,folder/"manifest.json")==manifest,"Package manifest mismatch")
    body=dict(manifest);key=body.pop("generation")
    require(HEX.fullmatch(key) and key==identity(body),"Package generation mismatch")
    assets=manifest["assets"];bindings=manifest["legacy_gameplay_bindings"]
    require(dict(Counter(k.split(".")[2] for k in assets))==EXPECTED and len(bindings)==34,"Package roster mismatch")
    require(manifest["prototype_only"] is True and manifest["release_ready"] is False and manifest["automatic_activation"] is False,"Invalid package status")
    files={"manifest.json"};total=0
    for asset_id,row in assets.items():
        path=safe_relative(row["file"]).as_posix()
        require(path==runtime_path(asset_id,Path(path).suffix) and path not in files,"Package path collision "+asset_id)
        p=checked(folder,folder/path)
        require(p.stat().st_size==row["bytes"] and digest(folder,p)==row["sha256"],"Package payload mismatch "+asset_id)
        require(row["approval"]=="candidate" and row["automatic_activation"] is False,"Invalid activation flag")
        files.add(path);total+=row["bytes"]
    require(total==manifest["total_payload_bytes"],"Package byte mismatch")
    for binding,row in bindings.items():
        model=row["model"];icon=row["icon"]
        require(model in assets and icon in assets and model.split(".")[2]=="model" and icon.split(".")[2]=="icon","Broken compatibility mapping "+binding)
        require(row["model_file"]==assets[model]["file"] and row["icon_file"]==assets[icon]["file"],"Broken compatibility paths "+binding)
    actual=set()
    for p in folder.rglob("*"):
        require(not p.is_symlink() and (p.is_dir() or p.is_file()),"Unexpected package entry "+str(p))
        if p.is_file():actual.add(p.relative_to(folder).as_posix())
    require(actual==files,"Unexpected or missing package files")
    return total
def atomic_pointer(path,value):
    with tempfile.NamedTemporaryFile(mode="w",dir=path.parent,prefix=".pointer-",delete=False) as f:
        temp=Path(f.name);f.write(json_text(value));f.flush();os.fsync(f.fileno())
    os.replace(temp,path)
def build(root,revision):
    registry_path=root/"asset-registry"/"current.json"
    snapshot=read(root,registry_path);registry_hash=digest(root,registry_path)
    qc=read(root,root/"asset-qc"/"current.json")
    require(qc["revision"]==revision and qc["registry_sha256"]==registry_hash and qc["counts"]==EXPECTED and qc["bindings"]==34,"Fresh matching consolidated QC required")
    require(snapshot["schema"]==1 and snapshot["release_ready"] is False,"Registry status")
    source=json.loads((HERE.parent/"registry"/"registry.json").read_text())
    source_models={r["id"]:r for r in source["models"]}
    metrics={r["id"]:r for r in qc["models"]}
    assets={};copies={};paths=set();total=0
    for asset_id,row in sorted(snapshot["assets"].items()):
        path=checked(root,root/row["path"]);suffix=path.suffix
        require(digest(root,path)==row["sha256"],"Source payload changed "+asset_id)
        rel=runtime_path(asset_id,suffix)
        require(rel not in paths,"Runtime path collision "+rel);paths.add(rel)
        size=path.stat().st_size;total+=size
        item={"file":rel,"bytes":size,"sha256":row["sha256"],"display_name":row["display_name"],"approval":"candidate","automatic_activation":False,
              "source":{"catalog":row["catalog"],"generation":row["generation"],"verified_revision":row["verified_revision"],"legacy_id":row["legacy_id"]}}
        kind=asset_id.split(".")[2]
        if kind=="model":
            require(asset_id in metrics and metrics[asset_id]["bytes"]==size,"Missing QC model "+asset_id)
            item["model_metrics"]={k:metrics[asset_id][k] for k in ("triangles","vertices","surfaces","materials","nodes","embedded_images","animations")}
        if kind=="sprite":
            item["sprite"]={k:row[k] for k in ("frame_count","frame_size","fps","loop_suggestion")}
        if kind in ("sound","music"):
            item["audio"]={k:row[k] for k in ("sample_rate","channels","frames","format","loop")}
            if kind=="music":
                item["audio"].update({k:row[k] for k in ("bpm","loop_begin","loop_end")})
                item["optional"]=True
        assets[asset_id]=item;copies[asset_id]=path
    require(total==qc["total_bytes"],"QC payload size changed")
    require(dict(Counter(k.split(".")[2] for k in assets))==EXPECTED,"Incomplete package")
    bindings={}
    for bind,model_id in sorted(snapshot["legacy_gameplay_bindings"].items()):
        icon_id=source_models[model_id]["icon_id"]
        bindings[bind]={"model":model_id,"icon":icon_id,"model_file":assets[model_id]["file"],"icon_file":assets[icon_id]["file"],
                        "preview_only":bind.split("/")[-1].startswith("preview-")}
    require(len(bindings)==34 and bindings["settlement/expedition-hq"]["model"]==bindings["settlement/hq"]["model"],"P0 HQ alias")
    manifest=package_manifest({"schema":1,"prototype_only":True,"release_ready":False,"automatic_activation":False,"assets":assets,
        "legacy_gameplay_bindings":bindings,"total_payload_bytes":total,"registry_sha256":registry_hash,
        "notes":"Candidate package only. No gameplay authority; opt-in integration required. Existing P0 handoff remains unchanged."})
    target=root/"runtime-asset-package";gens=target/"generations"
    require(target.resolve()==target and gens.resolve()==gens,"Unsafe runtime package path")
    gens.mkdir(parents=True,exist_ok=True)
    lock=target/"export.lock"
    require(not lock.is_symlink(),"Unsafe export lock")
    with lock.open("a") as f:
        fcntl.flock(f,fcntl.LOCK_EX)
        dest=gens/manifest["generation"]
        if not dest.exists():
            require(shutil.disk_usage(target).free>total+512*1024**2,"Insufficient disk reserve")
            with tempfile.TemporaryDirectory(prefix=".stage-",dir=target) as d:
                stage=Path(d)/"package";stage.mkdir()
                for asset_id,row in assets.items():
                    out=stage/row["file"];out.parent.mkdir(parents=True,exist_ok=True)
                    shutil.copyfile(copies[asset_id],out)
                (stage/"manifest.json").write_text(json_text(manifest))
                verify_package(stage,manifest)
                os.rename(stage,dest)
        verify_package(dest,manifest)
        require(digest(root,registry_path)==registry_hash,"Registry changed during export")
        atomic_pointer(target/"current.json",{"schema":1,"generation":manifest["generation"],"verified_revision":revision,
           "manifest":"generations/"+manifest["generation"]+"/manifest.json","prototype_only":True,"automatic_activation":False})
    print("RUNTIME_PACKAGE_READY count=420 models=145 bindings=34 bytes="+str(total)+" generation="+manifest["generation"],flush=True)
    return dest,manifest
if __name__=="__main__":
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    require(re.fullmatch("[0-9a-f]{40}",a.revision),"Invalid export revision")
    build(a.root.resolve(),a.revision)
