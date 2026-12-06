"""Data-only custom rig registry adapter for future Mesh2Motion integration.
No arbitrary script loading. Reads GLB inventory and maps semantic joint roles.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path
import re
from inventory import inventory,load_glb,require

def register(source,profile):
    require(profile.get("schema")==1 and isinstance(profile.get("id"),str) and re.fullmatch(r"[a-z0-9][a-z0-9_-]{0,63}",profile["id"]),"Invalid profile ID/schema")
    info=inventory(load_glb(source))
    require(len(info["skins"])==1,"First adapter requires a single skinned skeleton")
    skin=info["skins"][0]
    require(skin["unique_names"],"Duplicate bone names require manual mapping")
    bones={b["name"]:b for b in skin["bones"]}
    roles=profile["role_bones"]
    require(isinstance(roles,dict) and roles and all(isinstance(k,str) and isinstance(v,str) and v in bones for k,v in roles.items()),"Missing or invalid role mapping")
    require(len(set(roles.values()))==len(roles),"Multiple roles assigned to same bone")
    if profile.get("profile")=="quadruped":
        require("body" in roles,"Missing body role")
        for leg in ("FL","FR","RL","RR"):
            hip,knee,foot=(roles.get(f"{joint}_{leg}") for joint in ("hip","knee","foot"))
            require(all(x in bones for x in (hip,knee,foot)),"Incomplete leg roles "+leg)
            require(bones[hip]["parent"]==roles["body"] and bones[knee]["parent"]==hip and bones[foot]["parent"]==knee,"Leg hierarchy mismatch "+leg)
    clips=[c["name"] for c in info["clips"]]
    require(set(profile.get("required_clips",[])).issubset(clips),"Missing required clip")
    return {"schema":1,"id":profile["id"],"display_name":profile["display_name"],"profile":profile["profile"],
            "source_sha256":hashlib.sha256(source.read_bytes()).hexdigest(),"forward":profile["forward"],"up":profile["up"],
            "role_bones":roles,"bone_count":skin["bone_count"],"bones":skin["bones"],"clips":info["clips"],
            "status":"inventory_only","limitations":["Local node rest transforms, not verified bind or global axes.","Not a retarget or rig editing engine.","No sole-contact or joint-limit measurements."]}
def main():
    p=argparse.ArgumentParser()
    p.add_argument("source",type=Path);p.add_argument("--profile",type=Path,required=True);a=p.parse_args()
    profile=json.loads(a.profile.read_text())
    result=register(a.source,profile)
    print(json.dumps(result,indent=2,allow_nan=False))
    print("RS_CUSTOM_RIG_OK",result["id"],"bones="+str(result["bone_count"]),flush=True)
if __name__=="__main__":main()
