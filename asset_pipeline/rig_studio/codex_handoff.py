"""Read-only Codex starting point resolver; never modifies or installs assets."""
import argparse
import hashlib
import json
from pathlib import Path
import re

HERE=Path(__file__).resolve().parent
def require(ok,msg):
    if not ok:raise RuntimeError(msg)
def digest(p):
    with p.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def load(p):
    require(p.is_file() and p.resolve()==p and p.stat().st_size<2*1024*1024,"Invalid manifest "+str(p))
    return json.loads(p.read_text())
def generation(cache,root):
    base=cache/root;pointer=load(base/"current.json");gen=pointer.get("generation")
    require(pointer.get("schema")==1 and isinstance(gen,str) and re.fullmatch(r"[a-f0-9]{64}",gen),"Invalid generation pointer")
    folder=base/"generations"/gen;path=folder/"manifest.json";m=load(path)
    require(digest(path)==pointer.get("manifest_sha256") and m.get("generation")==gen and m.get("prototype_only") is True,"Generation manifest mismatch")
    return folder,m
def file_at(folder,name,record):
    p=folder/name
    require(p.is_file() and p.resolve()==p and p.stat().st_size==record["bytes"] and digest(p)==record["sha256"],"Template integrity "+name)
    return {"path":str(p),"sha256":record["sha256"],"bytes":record["bytes"]}
def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);p.add_argument("--family",required=True);a=p.parse_args()
    contract=HERE/"workspace"/"rig_contracts.json";families=json.loads(contract.read_text())["families"]
    selected=[f for f in families if a.family in ("all",f["id"])]
    require(selected,"Unknown rig family")
    folder,m=generation(a.cache.resolve(),"rig-animation-library")
    require(m["fingerprint"]["contracts_sha256"]==digest(contract) and m.get("game_approved") is False and m.get("draft_clips_present") is True,"Draft library contract mismatch")
    result=[]
    for f in selected:
        name=f["id"];native=m["native_reports"][name]
        require(set(native["clips"])==set(f["required_clips"]),"Native clip report mismatch "+name)
        result.append({"family":name,"required_clips":f["required_clips"],"source":file_at(folder,name+".blend",m["files"][name+".blend"]),"proxy":file_at(folder,name+".glb",m["files"][name+".glb"]),"native_proxy_report":native})
    print(json.dumps({"library_generation":m["generation"],"prototype_only":True,"contract":str(contract),"families":result,"instructions":["Prefer actual Scout R2 for quadrupeds; these are draft proxy rigs, not production assets.","Remove QA proxy mesh, fit bones and weights to the actual art, validate contact and runtime motion.","Use Rig Studio only for corrections; never auto-install candidate.","For retimed assets validate matching bake density in Godot; tested 2x Scout uses 60 FPS." ]},indent=2))
    print("RS_CODEX_HANDOFF_OK families="+str(len(result)))
if __name__=="__main__":main()
