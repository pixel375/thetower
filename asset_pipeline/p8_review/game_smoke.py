"""Verify pinned P8 trial, stage expansion in isolated CI checkout only.
Reuse the pinned main dev.sh native export smoke test with an exact, local
staging hook replacement. Never touch real player checkout or saves.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
from review import require, regular, read_json, digest, hash_json
from trial import inventory

TRIAL="74011f2e8f4b0a8085761c75d3dece1e6ae91a9b3fcf8ee0b2673efc749a31ff"
MAIN="978da70fb59f316972b236b6d68cb0e94b262174"
EXPECTED={"A":"b8ce603a0a06abd01da95d2397cb969dcba9b1196a95db23bb4697d8a6408bec",
          "B":"2a07e688c84814cbedc8723090b659531cffa63b8eb0314928a2fc08722dd228"}
LEGACY_BLOCK='''if [[ "${TOWER_P0_MODE:-auto}" == off ]]; then
  TOWER_EXPANSION_MODE=off python3 "$root/scripts/stage-expansion-assets.py"
else
  TOWER_EXPANSION_MODE="${TOWER_EXPANSION_MODE:-${TOWER_P0_MODE:-auto}}" python3 "$root/scripts/stage-expansion-assets.py"
fi'''
TRIAL_BLOCK='''# Isolated P8 trial only: expansion payload independently verified before smoke.
test "${TOWER_P8_ISOLATED_TRIAL:-}" = 1
test "${TOWER_EXPANSION_MODE:-}" = required
test -f "$root/game/expansion_assets/.tower-expansion-generated"
echo P8_TRIAL_EXPANSION_PRESTAGED'''

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--cache",type=Path,required=True)
    p.add_argument("--checkout",type=Path,required=True)
    a=p.parse_args()
    root=a.cache.resolve();checkout=a.checkout.resolve()
    workspace=Path(os.environ["GITHUB_WORKSPACE"]).resolve()
    require(checkout==workspace/"trial-main" and os.environ.get("GITHUB_ACTIONS")=="true","Isolated CI checkout required")
    require(subprocess.check_output(["git","-C",str(checkout),"rev-parse","HEAD"],text=True).strip()==MAIN,"Main revision mismatch")
    require(not subprocess.check_output(["git","-C",str(checkout),"status","--porcelain","--untracked-files=no"],text=True).strip(),"Tracked changes in trial checkout")
    src=root/"p8-runtime-trial"/"generations"/TRIAL
    meta=read_json(src,src/"trial.json")
    require(hash_json(meta)==TRIAL and meta["p0_variants"]==EXPECTED and meta["prototype_only"] is True and meta["integration_approved"] is False,"Trial identity mismatch")
    require(inventory(src)==meta["files"],"Trial payload integrity")
    exp=checkout/"game"/"expansion_assets"
    require(not exp.exists() and not exp.is_symlink(),"Unexpected existing expansion directory")
    shutil.copytree(src/"expansion_assets",exp)
    expected={k.removeprefix("expansion_assets/"):v for k,v in meta["files"].items() if k.startswith("expansion_assets/")}
    require(inventory(exp)==expected,"Expansion copy integrity")
    m=read_json(exp,exp/"manifest.json")
    require(m["proposal_only"] is True and len(m["models"])==36,"Expansion trial contract")
    require(any(r["id"]=="liquid-storage-tank" and r["clips"]==[] for r in m["models"]),"Static storage contract")
    dev=regular(checkout,checkout/"scripts/dev.sh")
    content=dev.read_text()
    require(content.count(LEGACY_BLOCK)==1,"Main staging script changed")
    dev.write_text(content.replace(LEGACY_BLOCK,TRIAL_BLOCK))
    print("P8_GAME_TRIAL_PREPARED",TRIAL,MAIN,flush=True)
if __name__=="__main__":main()
