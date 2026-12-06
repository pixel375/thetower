"""Read-only GLB skeleton/animation compatibility inventory. Standard library only.
Names and parent relationships are a first filter, not proof of retargetability.
"""
import argparse
import json
import struct
from pathlib import Path

MAX_SIZE=64*1024**2
def require(value,msg):
    if not value:raise ValueError(msg)

def load_glb(path):
    require(path.is_file() and 20<=path.stat().st_size<=MAX_SIZE,"GLB missing or over 64 MiB")
    with path.open("rb") as f:
        magic,version,total,n,kind=struct.unpack("<4sIIII",f.read(20))
        require(magic==b"glTF" and version==2 and total==path.stat().st_size and kind==0x4e4f534a and 2<=n<=total-20,"Invalid GLB header")
        data=json.loads(f.read(n))
    require(isinstance(data,dict),"Invalid GLB document")
    require(not any("uri" in item for table in ("buffers","images") for item in data.get(table,[])),"External/data URIs not supported")
    return data

def inventory(data):
    nodes=data.get("nodes",[]);parents={}
    require(len(nodes)<=4096,"Too many nodes")
    for i,node in enumerate(nodes):
        for c in node.get("children",[]):
            require(isinstance(c,int) and 0<=c<len(nodes) and c not in parents and c!=i,"Invalid or multiply-parented node")
            parents[c]=i
    for i in range(len(nodes)):
        seen=set()
        while i in parents:
            require(i not in seen,"Cycle in node hierarchy")
            seen.add(i);i=parents[i]
    def name(i):return nodes[i].get("name") or "@node"+str(i)
    skins=[]
    for skin in data.get("skins",[]):
        joints=skin.get("joints",[])
        require(len(joints)==len(set(joints)) and all(isinstance(j,int) and 0<=j<len(nodes) for j in joints),"Invalid skin joints")
        members=set(joints);bones=[]
        for j in joints:
            p=parents.get(j)
            # Preserve intermediate transforms: nearest bone ancestor is only a topology indicator.
            intermediate=[]
            while p is not None and p not in members:
                intermediate.append(name(p));p=parents.get(p)
            bones.append({"name":name(j),"node":j,"parent":name(p) if p is not None else None,"intermediate_nodes":intermediate,
                          "local_rest":{k:nodes[j][k] for k in ("matrix","translation","rotation","scale") if k in nodes[j]}})
        skins.append({"name":skin.get("name",""),"bone_count":len(bones),"bones":bones,"unique_names":len({x["name"] for x in bones})==len(bones)})
    clips=[]
    for i,a in enumerate(data.get("animations",[])):
        channels=[]
        for c in a.get("channels",[]):
            t=c.get("target",{});j=t.get("node")
            require(isinstance(j,int) and 0<=j<len(nodes),"Unsupported animation target")
            channels.append({"node":name(j),"path":t.get("path")})
        clips.append({"name":a.get("name") or "Animation "+str(i+1),"channel_count":len(channels),"target_nodes":sorted({c["node"] for c in channels})})
    return {"kind":"skinned" if skins else "animated_nodes" if clips else "unrigged_or_static","node_count":len(nodes),"mesh_count":len(data.get("meshes",[])),"skins":skins,"clips":clips}

def compare(a,b):
    if len(a["skins"])!=1 or len(b["skins"])!=1:
        return {"status":"manual_mapping_required","reason":"requires exactly one skin on each model for this first filter"}
    x,y=a["skins"][0],b["skins"][0]
    if not x["unique_names"] or not y["unique_names"]:
        return {"status":"manual_mapping_required","reason":"duplicate bone names"}
    left={i["name"]:i for i in x["bones"]};right={i["name"]:i for i in y["bones"]}
    common=sorted(left.keys() & right.keys())
    missing=sorted(left.keys()-right.keys());extra=sorted(right.keys()-left.keys())
    parent_diffs=[n for n in common if (left[n]["parent"],left[n]["intermediate_nodes"])!=(right[n]["parent"],right[n]["intermediate_nodes"])]
    rest_diffs=[n for n in common if left[n]["local_rest"]!=right[n]["local_rest"]]
    status="matching_named_hierarchy_candidate" if not missing and not extra and not parent_diffs else "retarget_mapping_required"
    return {"status":status,"common_bones":common,"missing_in_target":missing,"extra_in_target":extra,
            "hierarchy_differences":parent_diffs,"local_rest_differences":rest_diffs,
            "limitation":"No inverse-bind, rest-world-axis, skin-weight or motion compatibility proof; retarget/visual tests required."}

def self_test():
    a={"nodes":[{"name":"root","children":[1]},{"name":"leg"}],"skins":[{"joints":[0,1]}],
       "animations":[{"name":"Move","channels":[{"target":{"node":1,"path":"rotation"}}]}]}
    b=json.loads(json.dumps(a))
    x,y=inventory(a),inventory(b)
    assert x["skins"][0]["bone_count"]==2 and x["clips"][0]["target_nodes"]==["leg"]
    assert compare(x,y)["status"]=="matching_named_hierarchy_candidate"
    b["nodes"][1]["name"]="other"
    assert compare(x,inventory(b))["status"]=="retarget_mapping_required"
    assert inventory({"nodes":[{}]})["kind"]=="unrigged_or_static"
    try:inventory({"nodes":[{"children":[1]},{"children":[0]}]})
    except ValueError:pass
    else:raise AssertionError("cycle accepted")
    print("RS_INVENTORY_SELF_TEST_OK")

def main():
    p=argparse.ArgumentParser()
    p.add_argument("source",type=Path,nargs="?");p.add_argument("--compare",type=Path);p.add_argument("--self-test",action="store_true")
    a=p.parse_args()
    if a.self_test:self_test()
    if a.source:
        src=inventory(load_glb(a.source))
        report={"source":src}
        if a.compare:
            other=inventory(load_glb(a.compare))
            report.update(target=other,compatibility=compare(src,other))
        print(json.dumps(report,indent=2))
        print("RS_INVENTORY_OK")
    elif not a.self_test:p.error("provide GLB or --self-test")

if __name__=="__main__":main()
