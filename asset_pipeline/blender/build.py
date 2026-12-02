"""Standard-library launcher: generate isolated candidate assets into Studio local catalog."""
import argparse
import json
import os
import shutil
import struct
import subprocess
import tempfile
from pathlib import Path

def validate(path):
    raw=path.read_bytes()
    if len(raw)<20 or len(raw)>32*1024*1024:
        raise ValueError("GLB size outside viewer bounds")
    magic,version,length,chunk,kind=struct.unpack_from("<4sIIII",raw)
    if magic!=b"glTF" or version!=2 or length!=len(raw) or kind!=0x4e4f534a or chunk>len(raw)-20:
        raise ValueError("Invalid GLB header")
    data=json.loads(raw[20:20+chunk])
    if not data.get("meshes") or not data.get("animations"):
        raise ValueError("Missing mesh or animation")
    for key in ("buffers","images"):
        if any("uri" in entry for entry in data.get(key,[])):
            raise ValueError("Unexpected external resource")
    return {"meshes":len(data["meshes"]),"animations":[a.get("name","") for a in data["animations"]]}

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--blender",default=os.environ.get("BLENDER_BIN") or shutil.which("blender"))
    p.add_argument("--output",type=Path,default=Path(os.environ.get("XDG_DATA_HOME",Path.home()/".local/share"))/"godot/app_userdata/The Tower Asset Studio/models")
    p.add_argument("--family",choices=["tower","extraction","all"],default="all")
    p.add_argument("--style",choices=["A","B","C","D","all"],default="all")
    p.add_argument("--tech",choices=["primitive","industrial","all"],default="all")
    args=p.parse_args()
    if not args.blender:
        p.error("Blender not found; set BLENDER_BIN to your Blender executable.")
    version=subprocess.check_output([args.blender,"--version"],text=True,timeout=15).splitlines()[0]
    if not version.startswith("Blender 4."):
        p.error("This exploratory generator expects Blender 4.x.")
    root=args.output.resolve()
    root.mkdir(parents=True,exist_ok=True)
    source_root=root.parent/"blender-source"
    source_root.mkdir(parents=True,exist_ok=True)
    script=Path(__file__).with_name("generate.py").resolve()
    families=["tower","extraction"] if args.family=="all" else [args.family]
    styles=list("ABCD") if args.style=="all" else [args.style]
    techs=["primitive","industrial"] if args.tech=="all" else [args.tech]
    with tempfile.TemporaryDirectory(prefix="tower-asset-") as tmp:
        staging=Path(tmp)
        results=[]
        for family in families:
            for style in styles:
                for tech in techs:
                    path=staging/f"concept_{family}_{style}_{tech}.glb"
                    subprocess.run([args.blender,"--background","--factory-startup","--python-exit-code","1","--python",str(script),"--","--family",family,"--style",style,"--tech",tech,"--output",str(path)],check=True,timeout=180)
                    results.append((path,validate(path)))
        # A failed generation/validation never replaces the last good catalog.
        # Each replacement is atomic; this is not an atomic multi-file transaction.
        for path,stats in results:
            for src,dst in [(path,root/path.name),(path.with_suffix(".blend"),source_root/path.with_suffix(".blend").name)]:
                fd,temp=tempfile.mkstemp(prefix=".asset-",dir=dst.parent)
                os.close(fd)
                try:
                    shutil.copyfile(src,temp)
                    os.replace(temp,dst)
                finally:
                    if os.path.exists(temp): os.unlink(temp)
            print(path.name,stats)
    print("Generated",len(results),"candidate GLBs in",root,"using",version)

if __name__=="__main__":
    main()
