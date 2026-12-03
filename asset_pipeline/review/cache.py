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
