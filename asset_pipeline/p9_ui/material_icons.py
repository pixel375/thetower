"""Copy only the exact 15 reviewed original resource icons into isolated UI checkout."""
import argparse,sys,os,shutil
from pathlib import Path
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"compatibility"))
from playtest_subset import verify_subset, read, require, digest, checked
from apply import MAIN
import subprocess
GEN="4a4808469bffc298dad9f5f72f0eeb3c8fdf6ab070ee85fcd0e34294ff839cd2"
MATERIALS={"wood","stone","copper","iron","coal","plank","processed-stone","copper-ingot","iron-ingot","copper-wire","iron-plate","gears","oil","refined-fuel","gold"}
def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);p.add_argument("--checkout",type=Path,required=True);a=p.parse_args()
    root=a.cache.resolve();checkout=a.checkout.resolve()
    require(os.environ.get("GITHUB_ACTIONS")=="true" and checkout==Path(os.environ["GITHUB_WORKSPACE"]).resolve()/"ui-main","Isolated CI checkout required")
    require(subprocess.check_output(["git","-C",str(checkout),"rev-parse","HEAD"],text=True).strip()==MAIN,"Main pin")
    folder=root/"playtest-asset-subset"/"generations"/GEN
    manifest=read(folder,folder/"manifest.json");verify_subset(folder,manifest)
    require(manifest["generation"]==GEN and manifest["prototype_only"] is True and set(manifest["material_icons"])==MATERIALS,"Icon roster")
    out=checkout/"game/p9_material_icons"
    require(not out.exists(),"Unexpected icon folder");out.mkdir()
    for id,record in sorted(manifest["material_icons"].items()):
        entry=manifest["assets"][record["icon"]]
        require(entry["file"]==record["file"] and entry["file"].endswith(".svg"),"Icon mapping "+id)
        source=checked(folder,folder/entry["file"])
        dest=out/(id+".svg");shutil.copyfile(source,dest)
        require(digest(out,dest)==entry["sha256"],"Icon copy integrity "+id)
    print("P9_MATERIAL_ICONS_READY count=15",GEN,flush=True)
if __name__=="__main__":main()
