"""Build reduced geometry only; preserve original glTF scene, materials and animation bytes.
Blender import/decimate/export is used as a geometry processor. Original node and
animation tables are never replaced. Candidate geometry must map by node name.
"""
import argparse
import json
import math
from pathlib import Path
import struct
import sys
import tempfile
import bpy

def unpack(path):
    raw=path.read_bytes()
    magic,version,total,n,kind=struct.unpack_from("<4sIIII",raw)
    assert magic==b"glTF" and version==2 and total==len(raw) and kind==0x4e4f534a
    data=json.loads(raw[20:20+n])
    length,tag=struct.unpack_from("<II",raw,20+n)
    assert tag==0x004e4942 and 28+n+length==len(raw)
    return data,raw[28+n:]

def write(path,data,binary):
    data["buffers"][0]["byteLength"]=len(binary)
    raw=json.dumps(data,separators=(",",":"),ensure_ascii=False).encode()
    raw+=b" "*(-len(raw)%4);binary+=b"\0"*(-len(binary)%4)
    body=struct.pack("<II",len(raw),0x4e4f534a)+raw+struct.pack("<II",len(binary),0x004e4942)+binary
    path.write_bytes(struct.pack("<4sII",b"glTF",2,len(body)+12)+body)

def mesh_nodes(data):
    nodes={}
    for node in data["nodes"]:
        if "mesh" in node:
            name=node["name"]
            assert name not in nodes,("duplicate mesh node",name)
            nodes[name]=node
    return nodes

def approx(a,b,tol=1e-4):
    return len(a)==len(b) and all(abs(x-y)<=tol for x,y in zip(a,b))

def same_transform(a,b):
    for k,default in (("translation",[0,0,0]),("rotation",[0,0,0,1]),("scale",[1,1,1])):
        x,y=a.get(k,default),b.get(k,default)
        if k=="rotation" and sum(i*j for i,j in zip(x,y))<0:y=[-v for v in y]
        assert approx(x,y),("changed transform",a["name"],k,x,y)
    assert "matrix" not in a and "matrix" not in b

def count(data,primitive):
    return data["accessors"][primitive.get("indices",primitive["attributes"]["POSITION"])]["count"]//3

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--input",type=Path,required=True)
    p.add_argument("--output",type=Path,required=True)
    p.add_argument("--ratio",type=float,choices=[.5,.25],required=True)
    a=p.parse_args(sys.argv[sys.argv.index("--")+1:])
    original,blob=unpack(a.input)
    assert not original.get("skins") and not any("targets" in p for m in original["meshes"] for p in m["primitives"])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(a.input))
    # Keep material slots, UV seams and smooth normals; small pieces remain intact.
    for obj in list(bpy.context.scene.objects):
        if obj.type!="MESH":continue
        obj.data.calc_loop_triangles()
        before=len(obj.data.loop_triangles)
        if before<48:continue
        bpy.context.view_layer.objects.active=obj
        obj.select_set(True)
        mod=obj.modifiers.new("Prototype LOD","DECIMATE")
        mod.decimate_type="COLLAPSE"
        mod.ratio=a.ratio
        mod.use_collapse_triangulate=True
        bpy.ops.object.modifier_apply(modifier=mod.name)
        obj.select_set(False)
    with tempfile.TemporaryDirectory() as tmp:
        exported=Path(tmp)/"geometry.glb"
        result=bpy.ops.export_scene.gltf(filepath=str(exported),export_format="GLB",
            export_yup=True,export_apply=True,export_animations=False,
            export_cameras=False,export_lights=False)
        assert "FINISHED" in result
        reduced,newblob=unpack(exported)
    src_nodes=mesh_nodes(original);new_nodes=mesh_nodes(reduced)
    assert set(src_nodes)==set(new_nodes),(set(src_nodes)-set(new_nodes),set(new_nodes)-set(src_nodes))
    # Match material slots by original glTF names; retain original on ambiguity.
    # Append only geometry accessors/bufferViews, not duplicate textures or materials.
    binary=bytearray(blob)
    view_map={};accessor_map={}
    def accessor(index):
        if index in accessor_map:return accessor_map[index]
        acc=dict(reduced["accessors"][index])
        assert "sparse" not in acc
        vi=acc["bufferView"]
        if vi not in view_map:
            v=dict(reduced["bufferViews"][vi])
            off=v.get("byteOffset",0);size=v["byteLength"]
            assert v["buffer"]==0 and off+size<=len(newblob)
            binary.extend(b"\0"*(-len(binary)%4))
            v["byteOffset"]=len(binary)
            binary.extend(newblob[off:off+size])
            view_map[vi]=len(original["bufferViews"]);original["bufferViews"].append(v)
        acc["bufferView"]=view_map[vi]
        idx=len(original["accessors"]);original["accessors"].append(acc);accessor_map[index]=idx
        return idx
    before=after=0;processed=set()
    for name,node in src_nodes.items():
        other=new_nodes[name]
        mi=node["mesh"]
        assert mi not in processed,"Shared original mesh not supported"
        processed.add(mi)
        old=original["meshes"][mi]
        new=reduced["meshes"][other["mesh"]]
        old_prims=old["primitives"]
        def material(p,data):
            return data["materials"][p["material"]]["name"] if "material" in p else None
        new_by_mat={material(p,reduced):p for p in new["primitives"]}
        try:
            same_transform(node,other)
            assert len(new_by_mat)==len(new["primitives"])
            assert set(new_by_mat)=={material(p,original) for p in old_prims}
        except AssertionError:
            print("LOD_MESH_RETAIN",name,flush=True)
            unchanged=sum(count(original,p) for p in old_prims)
            before+=unchanged;after+=unchanged
            continue
        output=[]
        for p in old_prims:
            n=new_by_mat[material(p,original)]
            if not set(p["attributes"]).issubset(n["attributes"]):
                unchanged=count(original,p)
                before+=unchanged;after+=unchanged;output.append(p);continue
            original_count=count(original,p);new_count=count(reduced,n)
            before+=original_count
            # Preserve original geometry on tiny or non-reduced surfaces, or where
            # decimation changes local extrema excessively.
            oldpos=original["accessors"][p["attributes"]["POSITION"]]
            newpos=reduced["accessors"][n["attributes"]["POSITION"]]
            span=max(max(x-y for x,y in zip(oldpos["max"],oldpos["min"])),.01)
            tolerance=max(.006,span*.10)
            if new_count>=original_count or new_count<4 or not all(approx(oldpos[k],newpos[k],tolerance) for k in ("min","max")):
                output.append(p);after+=original_count;continue
            q=dict(p)
            q["attributes"]={k:accessor(n["attributes"][k]) for k in p["attributes"]}
            if "indices" in n:q["indices"]=accessor(n["indices"])
            else:q.pop("indices",None)
            output.append(q);after+=new_count
        old["primitives"]=output
    assert processed==set(range(len(original["meshes"])))
    assert 0<after<before,("No geometry reduction",before,after)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    write(a.output,original,bytes(binary))
    print("LOD_GEOMETRY_OK",json.dumps({"file":a.output.name,"ratio":a.ratio,"before":before,"after":after,"reduction":1-after/before}))

if __name__=="__main__":main()
