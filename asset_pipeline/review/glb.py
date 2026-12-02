"""Strict, bounded structural inspection for trusted local reference GLBs.
This is an integrity gate, not a sandbox for untrusted external files.
"""
import json
import math
import struct

MAX_GLB=32*1024**2
MAX_NODES=2000
MAX_ACCESSORS=4096
MAX_VERTICES=2_000_000

def need(ok,message):
    if not ok:raise ValueError(message)

def integer(v,minimum=0):
    return type(v) is int and v>=minimum

def table(data,key,limit):
    items=data.get(key,[])
    need(type(items) is list and len(items)<=limit and all(type(x) is dict for x in items),"Invalid "+key)
    return items

def index(value,items,label):
    need(integer(value) and value<len(items),"Bad "+label+" index")
    return items[value]

def inspect(raw):
    need(20<=len(raw)<=MAX_GLB,"GLB size")
    magic,version,total=struct.unpack_from("<4sII",raw)
    need(magic==b"glTF" and version==2 and total==len(raw),"GLB header")
    chunks=[]; offset=12
    while offset<len(raw):
        need(offset+8<=len(raw),"Truncated GLB chunk header")
        size,kind=struct.unpack_from("<II",raw,offset);offset+=8
        need(size%4==0 and offset+size<=len(raw),"Invalid GLB chunk length")
        chunks.append((kind,raw[offset:offset+size]));offset+=size
    need([x[0] for x in chunks]==[0x4e4f534a,0x004e4942],"Expected JSON and BIN chunks")
    data=json.loads(chunks[0][1]);binary=chunks[1][1]
    need(type(data) is dict and data.get("asset",{}).get("version")=="2.0","GLB asset version")
    buffers=table(data,"buffers",1)
    need(len(buffers)==1 and "uri" not in buffers[0],"Embedded buffer required")
    declared=buffers[0].get("byteLength")
    need(integer(declared,1) and declared<=len(binary)<=declared+3,"BIN size mismatch")
    views=table(data,"bufferViews",MAX_ACCESSORS)
    for v in views:
        offset=v.get("byteOffset",0); size=v.get("byteLength")
        need(v.get("buffer")==0 and integer(offset) and integer(size,1) and offset+size<=declared,"Buffer view bounds")
        if "byteStride" in v:
            need(integer(v["byteStride"],4) and v["byteStride"]<=252 and v["byteStride"]%4==0,"Invalid stride")
    accessors=table(data,"accessors",MAX_ACCESSORS)
    widths={5120:1,5121:1,5122:2,5123:2,5125:4,5126:4}
    shapes={"SCALAR":1,"VEC2":2,"VEC3":3,"VEC4":4,"MAT4":16}
    for a in accessors:
        need("sparse" not in a,"Sparse accessors not supported by reference pipeline")
        view=index(a.get("bufferView"),views,"accessor view")
        count=a.get("count");off=a.get("byteOffset",0)
        component=a.get("componentType");shape=a.get("type")
        need(component in widths and shape in shapes and integer(count,1) and count<=MAX_VERTICES and integer(off),"Accessor format")
        element=widths[component]*shapes[shape]
        stride=view.get("byteStride",element)
        need(stride>=element and off+(count-1)*stride+element<=view["byteLength"],"Accessor bounds")
        for key in ("min","max"):
            if key in a:
                need(type(a[key]) is list and len(a[key])==shapes[shape] and all(type(x) in (int,float) and math.isfinite(x) for x in a[key]),"Accessor nonfinite bounds")
    images=table(data,"images",128)
    for im in images:
        need("uri" not in im and im.get("mimeType") in ("image/png","image/jpeg"),"Embedded PNG/JPEG required")
        index(im.get("bufferView"),views,"image view")
    meshes=table(data,"meshes",MAX_NODES); materials=table(data,"materials",256)
    need(bool(meshes),"No meshes")
    vertex_count=0;triangle_count=0;surfaces=0
    for mesh in meshes:
        primitives=table(mesh,"primitives",256)
        need(bool(primitives),"Empty mesh")
        for p in primitives:
            need(p.get("mode",4)==4,"Non-triangle primitive")
            attrs=p.get("attributes")
            need(type(attrs) is dict and "POSITION" in attrs,"Missing positions")
            pos=index(attrs["POSITION"],accessors,"position")
            need(pos["type"]=="VEC3" and pos["componentType"]==5126,"Position format")
            for a in attrs.values():
                need(index(a,accessors,"attribute")["count"]==pos["count"],"Attribute count mismatch")
            count=pos["count"]
            vertex_count+=count
            if "indices" in p:
                ind=index(p["indices"],accessors,"indices")
                need(ind["type"]=="SCALAR" and ind["componentType"] in (5121,5123,5125),"Index format")
                count=ind["count"]
            need(count%3==0,"Incomplete triangle")
            triangle_count+=count//3;surfaces+=1
            if "material" in p:index(p["material"],materials,"material")
    need(vertex_count<=MAX_VERTICES,"Vertex budget exceeded")
    nodes=table(data,"nodes",MAX_NODES)
    parents={}
    for i,n in enumerate(nodes):
        if "mesh" in n:index(n["mesh"],meshes,"node mesh")
        children=n.get("children",[])
        need(type(children) is list,"Node children")
        for child in children:
            index(child,nodes,"child")
            need(child not in parents,"Multiple node parents")
            parents[child]=i
    for i in range(len(nodes)):
        seen=set()
        while i in parents:
            need(i not in seen,"Node cycle")
            seen.add(i);i=parents[i]
    scenes=table(data,"scenes",32)
    selected=index(data.get("scene",0),scenes,"scene")
    roots=selected.get("nodes",[])
    need(type(roots) is list and bool(roots),"Missing scene roots")
    for n in roots:index(n,nodes,"root");need(n not in parents,"Scene root has parent")
    need(not data.get("cameras") and not data.get("extensions",{}).get("KHR_lights_punctual"),"Unexpected scene lighting/camera")
    anims=table(data,"animations",64); names=[]
    for anim in anims:
        name=anim.get("name")
        need(type(name) is str and name and name not in names,"Duplicate/missing animation")
        names.append(name)
        samplers=table(anim,"samplers",MAX_ACCESSORS)
        for s in samplers:
            inp=index(s.get("input"),accessors,"animation input")
            index(s.get("output"),accessors,"animation output")
            need(inp["type"]=="SCALAR" and inp["componentType"]==5126,"Animation time format")
        for c in table(anim,"channels",MAX_ACCESSORS):
            index(c.get("sampler"),samplers,"animation sampler")
            target=c.get("target",{})
            index(target.get("node"),nodes,"animation target")
            need(target.get("path") in ("translation","rotation","scale","weights"),"Animation target path")
    return {"vertices":vertex_count,"triangles":triangle_count,"surfaces":surfaces,"nodes":len(nodes),"materials":len(materials),"embedded_images":len(images),"animations":names}
