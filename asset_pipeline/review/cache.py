"""Bounded per-asset recipe cache for trusted local build products.
Copy payloads (never hardlink to published generations); full hash verification
on hits. Cache keys include exact generator dependencies and toolchain versions.
Caller holds catalog lock and independently validates outputs before publication.
"""
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import tempfile

LIMIT=512*1024**2
RESERVE=5*1024**3

def digest(path):
    with path.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()

def key_for(asset,recipe):
    raw=json.dumps({"schema":1,"asset":asset,"recipe":recipe},sort_keys=True,separators=(",",":")).encode()
    return hashlib.sha256(raw).hexdigest()

def safe_name(name):
    if not re.fullmatch(r"[A-Za-z0-9_-]+",name):raise ValueError("Unsafe asset name")
    return name

def checked(root):
    if root.is_symlink() or root.resolve()!=root:raise ValueError("Unsafe cache root")
    root.mkdir(parents=True,exist_ok=True)
    return root

def files_for(asset,views):
    safe_name(asset)
    return [asset+".glb",asset+".blend",asset+".json"]+[asset+"/"+safe_name(v)+".png" for v in views]

def read_payload(directory,names):
    if directory.is_symlink() or directory.resolve()!=directory:raise ValueError("Unsafe payload")
    result={}
    for name in names:
        path=directory/name
        if not path.is_file() or path.resolve()!=path:raise ValueError("Missing/unsafe cached file "+name)
        result[name]={"bytes":path.stat().st_size,"sha256":digest(path)}
    return result

def restore(root,asset,recipe,views,destination):
    root=checked(root);key=key_for(asset,recipe);entry=root/key
    if not entry.exists():return False
    names=files_for(asset,views)
    try:
        meta=entry/"cache.json"
        if meta.resolve()!=meta or not meta.is_file() or meta.stat().st_size>1024**2:raise ValueError("Bad cache metadata")
        expected=json.loads(meta.read_text())
        if expected!={"schema":1,"key":key,"asset":asset,"files":read_payload(entry,names)}:raise ValueError("Cache mismatch")
    except (OSError,ValueError,KeyError) as exc:
        print("ASSET_CACHE_REJECT",asset,str(exc),flush=True)
        return False
    for name in names:
        dest=destination/name
        dest.parent.mkdir(parents=True,exist_ok=True)
        shutil.copyfile(entry/name,dest)
    print("ASSET_CACHE_HIT",asset,key,flush=True)
    return True

def store(root,asset,recipe,views,source):
    root=checked(root);key=key_for(asset,recipe);entry=root/key
    names=files_for(asset,views)
    metadata=read_payload(source,names)
    total=sum(m["bytes"] for m in metadata.values())
    if entry.exists():
        # Preserve existing records (including corrupt ones) for diagnosis.
        # A rejected cache hit never prevents fresh generation.
        return False
    used=sum(p.stat().st_size for p in root.rglob("*") if p.is_file() and not p.is_symlink())
    if total>LIMIT or used+total>LIMIT or shutil.disk_usage(root).free<RESERVE+total:
        print("ASSET_CACHE_SKIP budget",asset,flush=True);return False
    with tempfile.TemporaryDirectory(prefix=".recipe-",dir=root) as tmp:
        stage=Path(tmp)/"payload";stage.mkdir()
        for name in names:
            dest=stage/name;dest.parent.mkdir(parents=True,exist_ok=True)
            shutil.copyfile(source/name,dest)
        if read_payload(stage,names)!=metadata:raise ValueError("Cache copy mismatch")
        (stage/"cache.json").write_text(json.dumps({"schema":1,"key":key,"asset":asset,"files":metadata},sort_keys=True))
        os.rename(stage,entry)
    print("ASSET_CACHE_STORE",asset,key,flush=True)
    return True


def recipe_for(fingerprint,generator,views):
    """Canonical recipe for all reference families; preserve existing REF05 keys."""
    recipe={"schema":1,"blender":fingerprint["blender"],
        "generator":fingerprint["inputs"][generator],
        "palette":fingerprint["palette_sha256"],"views":views}
    for key,field in (("shared_style","shared_style_sha256"),("facility","facility_sha256")):
        if field in fingerprint:recipe[key]=fingerprint[field]
    return recipe

def seed_from_current(root,asset,recipe,generator,views,work,verify):
    """Reuse exact current art bytes only when all generation dependencies match.
    Existing family verifier checks complete published batch before copying.
    """
    pointer=root/"current.json"
    if not pointer.is_file() or pointer.resolve()!=pointer:return False
    try:
        current=json.loads(pointer.read_text())
        key=current["generation"]
        if not re.fullmatch("[0-9a-f]{64}",key):return False
        gen=root/"generations"/key
        if gen.resolve()!=gen:return False
        manifest_path=gen/"manifest.json"
        if manifest_path.resolve()!=manifest_path:return False
        old=json.loads(manifest_path.read_text())
        if recipe_for(old["fingerprint"],generator,views)!=recipe:return False
        # Do not bless files from a manifest that disagrees with its pointer.
        manifest=verify(gen,key)
        if manifest["models"]!=current["models"]:return False
        entry=next(e for e in manifest["models"] if e["file"]==asset+".glb")
        pairs=[(gen/"models"/(asset+".glb"),asset+".glb",entry["sha256"])]
        for ext in (".blend",".json"):
            pairs.append((gen/"source"/(asset+ext),asset+ext,entry["files"][ext]))
        for view in views:
            pairs.append((gen/"previews"/asset/(view+".png"),asset+"/"+view+".png",entry["files"][view]))
        for source,name,sha in pairs:
            if source.resolve()!=source or not source.is_file() or digest(source)!=sha:return False
    except (OSError,ValueError,KeyError,AssertionError,StopIteration) as exc:
        print("ASSET_SEED_REJECT",asset,str(exc),flush=True);return False
    for source,name,sha in pairs:
        dest=work/name;dest.parent.mkdir(parents=True,exist_ok=True)
        shutil.copyfile(source,dest)
        if digest(dest)!=sha:raise ValueError("Seed copy mismatch")
    print("ASSET_SEED_HIT",asset,key,flush=True)
    return True
