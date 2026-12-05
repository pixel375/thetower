"""P9.07a: combine exact P8 art and P9 UI in a clean pinned CI checkout.
This does not change either standalone trial, the main branch or active caches.
"""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"p8_review"))
# Load the P8 review family before material_icons adds the compatibility
# directory (which has its own unrelated review.py) to sys.path.
import apply as ui
import game_smoke as art
import presentation as world
import review as p8_review
if Path(p8_review.__file__).resolve()!=HERE.parent/"p8_review"/"review.py":
    raise ImportError("Unexpected P8 review module: "+str(p8_review.__file__))
import material_icons as icons
if Path(icons.__file__).resolve()!=HERE/"material_icons.py":
    raise ImportError("Unexpected material icon module: "+str(icons.__file__))

MAIN="123e742ffb2639b1d4ac89dc8f5cdd6d78fd8dcd"

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--cache",type=Path,required=True)
    parser.add_argument("--checkout",type=Path,required=True)
    args=parser.parse_args()
    root=args.cache.resolve()
    checkout=args.checkout.resolve()
    require=art.require
    require(os.environ.get("GITHUB_ACTIONS")=="true" and
            checkout==Path(os.environ["GITHUB_WORKSPACE"]).resolve()/"ui-main",
            "Isolated CI checkout required")
    def git(*args):
        return subprocess.check_output(["git","-C",str(checkout),*args],text=True).strip()
    require(git("rev-parse","HEAD")==MAIN,"Combined main pin mismatch")
    require(not git("status","--porcelain","--untracked-files=no"),"Tracked changes in checkout")

    # Preflight all cumulative patches together before writing any source files.
    staged={}
    for rel,old,new in [*ui.PATCHES,*world.PATCHES,
                        ("scripts/dev.sh",art.LEGACY_BLOCK,art.TRIAL_BLOCK)]:
        path=art.regular(checkout,checkout/rel)
        source=staged.get(rel,path.read_text())
        require(source.count(old)==1,"Combined patch mismatch "+rel+" "+old[:100])
        staged[rel]=source.replace(old,new)
    extras=("GameHudTheme.cs","HudLayoutAudit.cs")
    for name in extras:
        target=checkout/"game"/name
        require(not target.exists() and not target.is_symlink(),"Unexpected UI source "+name)
    for name in ("expansion_assets","p8_environment","p9_material_icons"):
        target=checkout/"game"/name
        require(not target.exists() and not target.is_symlink(),"Unexpected payload "+name)

    # Verify the immutable shared expansion and both variant identities.
    trial=root/"p8-runtime-trial"/"generations"/art.TRIAL
    meta=art.read_json(trial,trial/"trial.json")
    require(art.hash_json(meta)==art.TRIAL and meta["p0_variants"]==art.EXPECTED
            and meta["prototype_only"] is True and meta["integration_approved"] is False,
            "Trial identity mismatch")
    require(art.inventory(trial)==meta["files"],"Trial payload integrity")
    exp=trial/"expansion_assets"
    manifest=art.read_json(exp,exp/"manifest.json")
    require(manifest["proposal_only"] is True and len(manifest["models"])==36,
            "Expansion trial contract")
    require({row["id"] for row in manifest["models"] if not row["clips"]}.issuperset(
            {"liquid-storage-tank"}),"Static storage contract")

    # Preflight exact decorative assets and the original material icon set.
    gen,manifest=world.catalog(root,"p8-environment-catalog",world.ENV_GEN)
    env_models={}
    for id,sha in world.HASHES.items():
        entry=next(x for x in manifest["models"] if x["file"]=="p8_"+id+".glb")
        _,model,stats=world.checked(root,gen,entry)
        require(entry["sha256"]==sha and not stats["animations"],"Environment identity "+id)
        env_models[id]=model
    folder=root/"playtest-asset-subset"/"generations"/icons.GEN
    manifest=icons.read(folder,folder/"manifest.json")
    icons.verify_subset(folder,manifest)
    require(manifest["generation"]==icons.GEN and manifest["prototype_only"] is True
            and set(manifest["material_icons"])==icons.MATERIALS,"Icon roster")
    icon_models={}
    for id,record in sorted(manifest["material_icons"].items()):
        entry=manifest["assets"][record["icon"]]
        require(entry["file"]==record["file"] and entry["file"].endswith(".svg"),"Icon mapping "+id)
        icon_models[id]=(icons.checked(folder,folder/entry["file"]),entry["sha256"])

    # All source inputs verified. Materialize only into the isolated checkout.
    dest=checkout/"game"/"expansion_assets"
    shutil.copytree(exp,dest)
    expected={k.removeprefix("expansion_assets/"):v for k,v in meta["files"].items()
              if k.startswith("expansion_assets/")}
    require(art.inventory(dest)==expected,"Expansion copy integrity")
    out=checkout/"game"/"p8_environment"
    out.mkdir()
    for id,model in env_models.items():
        target=out/(id+".glb")
        shutil.copyfile(model,target)
        require(world.digest(out,target)==world.HASHES[id],"Environment copy integrity")
    out=checkout/"game"/"p9_material_icons"
    out.mkdir()
    for id,(source,sha) in icon_models.items():
        target=out/(id+".svg")
        shutil.copyfile(source,target)
        require(icons.digest(out,target)==sha,"Icon copy integrity")
    for rel,source in staged.items():
        (checkout/rel).write_text(source)
    for name in extras:
        shutil.copyfile(HERE/name,checkout/"game"/name)
    print("P9_COMBINED_PREPARED",MAIN,art.TRIAL,world.ENV_GEN,icons.GEN,flush=True)

if __name__=="__main__":
    main()
