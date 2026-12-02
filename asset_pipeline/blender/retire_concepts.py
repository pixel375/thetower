"""Remove only obsolete generated exploratory models, never reference snapshots.
Exact known catalog layout and names. No symlink traversal or arbitrary paths.
"""
import fcntl
import json
import os
from pathlib import Path
import re
import shutil

STEMS={f"concept_{family}_{style}_{tech}" for family in ("tower","extraction")
       for style in "ABCD" for tech in ("primitive","industrial")}
HOME=Path.home().resolve()

def regular(path):
    return path.is_file() and not path.is_symlink()

def clean():
    root=HOME/"tower-build-cache"/"catalog"
    files=0; generations=0; size=0
    if root.exists():
        if root.is_symlink() or root.parent.is_symlink() or root.resolve()!=root:
            raise RuntimeError("Refusing symlinked legacy catalog")
        lock_path=root/"catalog.lock"
        if lock_path.is_symlink():
            raise RuntimeError("Refusing symlinked legacy lock")
        with lock_path.open("a") as lock:
            fcntl.flock(lock,fcntl.LOCK_EX)
            directory=root/"generations"
            if directory.is_symlink():
                raise RuntimeError("Refusing symlinked legacy generations")
            approved=[]
            if directory.exists():
                for generation in sorted(directory.iterdir()):
                    if not generation.is_dir() or generation.is_symlink() or not re.fullmatch(r"[0-9a-f]{64}",generation.name):
                        continue
                    manifest=generation/"manifest.json"
                    if not regular(manifest): continue
                    data=json.loads(manifest.read_text())
                    names={entry["file"] for entry in data.get("models",[])}
                    if data.get("schema")!=1 or data.get("generation")!=generation.name or names!={s+".glb" for s in STEMS}:
                        continue
                    # No unexpected files or symlinks within a removable generation.
                    allowed={"manifest.json","models","blender-source"}
                    if {x.name for x in generation.iterdir()}!=allowed: continue
                    models=generation/"models"; sources=generation/"blender-source"
                    if any(x.is_symlink() or not x.is_dir() for x in (models,sources)):continue
                    if {x.name for x in models.iterdir()}!={s+".glb" for s in STEMS}:continue
                    if {x.name for x in sources.iterdir()}!={s+".blend" for s in STEMS}:continue
                    if not all(regular(x) for x in list(models.iterdir())+list(sources.iterdir())):continue
                    approved.append(generation)
            pointer=root/"current.json"
            if regular(pointer):
                data=json.loads(pointer.read_text())
                if any(data.get("generation")==g.name for g in approved):
                    size+=pointer.stat().st_size
                    pointer.unlink();files+=1
            for g in approved:
                payload=[x for x in g.rglob("*") if x.is_file()]
                size+=sum(x.stat().st_size for x in payload)
                files+=len(payload)
                shutil.rmtree(g);generations+=1
    # Older v0.2 generator used these exact file names in the studio data directory.
    data=Path(os.environ.get("XDG_DATA_HOME",str(HOME/".local/share")))
    if not data.is_absolute():raise RuntimeError("XDG_DATA_HOME must be absolute")
    app=data/"godot/app_userdata/The Tower Asset Studio"
    if app.resolve()==app and app.is_relative_to(HOME):
        for folder,ext in ((app/"models",".glb"),(app/"blender-source",".blend")):
            if folder.is_symlink():continue
            for stem in sorted(STEMS):
                p=folder/(stem+ext)
                if regular(p):
                    size+=p.stat().st_size;p.unlink();files+=1
    print(f"LEGACY_CONCEPT_CLEANUP_OK generations={generations} files={files} bytes={size}")

if __name__=="__main__":clean()
