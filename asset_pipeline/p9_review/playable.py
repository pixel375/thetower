"""Publish both smoke-tested combined P8/P9 native exports to an isolated review folder."""
import argparse
import fcntl
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import sys

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"p9_ui"))
from combined import MAIN, art, world, icons, p8_review
from review import require, regular, digest, canonical, hash_json
TRIAL=art.TRIAL
EXPECTED=art.EXPECTED
ENV_GEN=world.ENV_GEN
MAX_BYTES=2*1024**3

def inventory(root):
    require(root.is_dir() and root.resolve()==root,"Unsafe build directory")
    rows={}
    for path in sorted(root.rglob("*")):
        require(not path.is_symlink(),"Unexpected symlink "+str(path))
        if path.is_file():
            p=regular(root,path)
            rows[str(p.relative_to(root))]={"bytes":p.stat().st_size,"sha256":digest(root,p),"executable":bool(p.stat().st_mode & 0o111)}
        else:require(path.is_dir(),"Unexpected build file "+str(path))
    require("TheTower.x86_64" in rows and rows["TheTower.x86_64"]["executable"] and "TheTower.pck" in rows,"Incomplete native export")
    require(sum(v["bytes"] for v in rows.values())<MAX_BYTES,"Build size limit")
    return rows

def capture(source,dest):
    require(source.resolve()==source and dest.resolve()==dest and not dest.exists(),"Unsafe capture paths")
    before=inventory(source)
    require(shutil.disk_usage(dest.parent).free>5*1024**3+sum(r["bytes"] for r in before.values()),"Disk reserve")
    shutil.copytree(source,dest)
    require(inventory(dest)==before,"Native export copy mismatch")
    print("P9_PLAYABLE_CAPTURED",dest.name,len(before),sum(r["bytes"] for r in before.values()),flush=True)

def publish(cache,stage,revision):
    root=cache/"p9-playable";root.mkdir(exist_ok=True)
    require(root.resolve()==root,"Unsafe review root")
    variants={}
    for choice in ("A","B"):
        build=stage/choice
        files=inventory(build)
        # Smoke the exact copied export, not only the checkout executable.
        with tempfile.TemporaryDirectory(prefix="p9-copy-smoke-") as temp:
            env=dict(os.environ,TOWER_P0_MODE="required",TOWER_EXPANSION_MODE="required",TOWER_P8_ISOLATED_TRIAL="1")
            for variable,name in (("XDG_DATA_HOME","data"),("XDG_CONFIG_HOME","config"),("XDG_CACHE_HOME","cache")):
                path=Path(temp)/name;path.mkdir();env[variable]=str(path)
            def run(args,markers):
                result=subprocess.run([str(build/"TheTower.x86_64"),*args],
                    cwd=build,env=env,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,timeout=60)
                print(result.stdout,flush=True)
                require(result.returncode==0,"Copied executable exit "+choice+" "+str(result.returncode))
                for marker in markers:
                    require(marker in result.stdout,"Copied build verification "+choice+" "+marker)
                require("P8_ENV_TRIAL_FAILED" not in result.stdout,"Environment fallback "+choice)
            run(["--headless","--quit-after","120","--","--smoke-test"],(
                "TOWER_BOOTSTRAP_SMOKE_OK","P0_GAME_PACKAGE_OK generation="+EXPECTED[choice]+" models=33 icons=33 effects=8",
                "EXPANSION_GAME_PACKAGE_OK models=36 icons=36","P8_GENERATOR_STATE_OK","P8_ENV_TRIAL_OK gate=1 borders=8",
                "P9_HUD_THEME_OK","P9_SETTLEMENT_DOCK_OK","P9_INVENTORY_TILES_OK count=15 groups=4",
                "P9_CONSTRUCTION_INSPECTOR_OK categories=4","P9_EXPEDITION_DOCK_OK","P9_EXPEDITION_RESULTS_GROUP_OK"))
            for resolution in ("1280x800","1280x720","1680x1050"):
                run(["--headless","--quit-after","300","--","--p9-layout-qa="+resolution],
                    ("P9_LAYOUT_QA_OK "+resolution,"P9_LAYOUT_STRESS_OK "+resolution))
        require(inventory(build)==files,"Native smoke changed immutable payload")
        variants[choice]={"p0_generation":EXPECTED[choice],"files":files}
        print("P9_PLAYABLE_COPY_SMOKE_OK",choice,flush=True)
    meta={"schema":1,"prototype_only":True,"visual_approval":False,"main_revision":MAIN,
          "asset_revision":revision,"trial_generation":TRIAL,"environment_generation":ENV_GEN,
          "material_icon_generation":icons.GEN,"review_kind":"combined-p8-p9",
          "layout_resolutions":["1280x800","1280x720","1680x1050"],"variants":variants}
    key=hash_json(meta)
    size=sum(f["bytes"] for v in variants.values() for f in v["files"].values())
    with (root/"publish.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        generations=root/"generations";generations.mkdir(exist_ok=True)
        dest=generations/key
        if not dest.exists():
            require(shutil.disk_usage(root).free>5*1024**3+size,"Disk reserve")
            with tempfile.TemporaryDirectory(prefix=".publish-",dir=root) as tmp:
                payload=Path(tmp)/"payload";payload.mkdir()
                for choice in ("A","B"):
                    shutil.copytree(stage/choice,payload/choice)
                    require(inventory(payload/choice)==variants[choice]["files"],"Published copy mismatch")
                (payload/"manifest.json").write_text(canonical(meta))
                os.rename(payload,dest)
        require(regular(root,dest/"manifest.json").read_text()==canonical(meta),"Manifest collision")
        for choice in ("A","B"):
            require(inventory(dest/choice)==variants[choice]["files"],"Published payload mismatch")
        # Publish only after both variants pass. Launcher is stable; no normal launcher edits.
        for filename,content in (("launch.py",(HERE/"launch_review.py").read_text()),("current.json",canonical({"schema":1,"generation":key}))):
            fd,tmp=tempfile.mkstemp(prefix=".publish-",dir=root)
            with os.fdopen(fd,"w") as f:f.write(content)
            os.replace(tmp,root/filename)
    print("P9_PLAYABLE_READY variants=2",key,"bytes="+str(size),flush=True)

def main():
    p=argparse.ArgumentParser();sub=p.add_subparsers(dest="command",required=True)
    c=sub.add_parser("capture");c.add_argument("--source",type=Path,required=True);c.add_argument("--dest",type=Path,required=True)
    q=sub.add_parser("publish");q.add_argument("--cache",type=Path,required=True);q.add_argument("--stage",type=Path,required=True);q.add_argument("--revision",required=True)
    a=p.parse_args()
    require(os.environ.get("GITHUB_ACTIONS")=="true","CI publication only")
    if a.command=="capture":capture(a.source.absolute(),a.dest.absolute())
    else:
        require(re.fullmatch("[0-9a-f]{40}",a.revision),"Bad revision")
        publish(a.cache.resolve(),a.stage.resolve(),a.revision)
if __name__=="__main__":main()
