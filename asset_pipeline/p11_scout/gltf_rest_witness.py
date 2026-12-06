"""Independent glTF 2.0 rest skin point cloud for exact local Scout fixtures.
No engine, Blender, external dependencies, or inferred mesh-node transform.
Column-major glTF matrices; world joint * inverse bind, weighted per vertex.
"""
import json
import math
import struct

def require(ok,msg):
    if not ok:raise RuntimeError(msg)
I=(1.,0.,0.,0.,0.,1.,0.,0.,0.,0.,1.,0.,0.,0.,0.,1.)
def mul(a,b):
    return tuple(sum(a[k*4+r]*b[c*4+k] for k in range(4)) for c in range(4) for r in range(4))
def point(m,v):
    return tuple(sum(m[c*4+r]*v[c] for c in range(3))+m[12+r] for r in range(3))
def local(n):
    if "matrix" in n:
        m=tuple(n["matrix"])
        require(len(m)==16 and all(math.isfinite(x) for x in m),"Invalid node matrix")
        require(all(abs(m[i])<1e-6 for i in (3,7,11)) and abs(m[15]-1)<1e-6,"Non-affine node matrix")
        return m
    x,y,z,w=n.get("rotation",(0,0,0,1));sx,sy,sz=n.get("scale",(1,1,1));tx,ty,tz=n.get("translation",(0,0,0))
    require(abs(x*x+y*y+z*z+w*w-1)<0.001,"Invalid node quaternion")
    m=((1-2*y*y-2*z*z)*sx,(2*x*y+2*w*z)*sx,(2*x*z-2*w*y)*sx,0.,
       (2*x*y-2*w*z)*sy,(1-2*x*x-2*z*z)*sy,(2*y*z+2*w*x)*sy,0.,
       (2*x*z+2*w*y)*sz,(2*y*z-2*w*x)*sz,(1-2*x*x-2*y*y)*sz,0.,tx,ty,tz,1.)
    require(all(math.isfinite(q) for q in m),"Nonfinite node TRS")
    return m
def skin_point(v,joints,weights,matrices):
    require(all(math.isfinite(w) and w>=0 for w in weights) and abs(sum(weights)-1)<0.001,"Invalid source weights")
    out=[0.,0.,0.]
    for j,w in zip(joints,weights):
        if w==0:continue
        require(0<=j<len(matrices),"Source joint index")
        p=point(matrices[j],v)
        for k in range(3):out[k]+=p[k]*w
    require(all(math.isfinite(x) for x in out),"Nonfinite source skin vertex")
    return out
def rest_points(path):
    b=path.read_bytes();require(28<=len(b)<=32*1024*1024,"GLB size")
    magic,version,total,n,kind=struct.unpack_from("<5I",b)
    require((magic,version,total,kind)==(0x46546c67,2,len(b),0x4e4f534a) and 20+n+8<=len(b),"GLB header")
    d=json.loads(b[20:20+n]);size,kind=struct.unpack_from("<2I",b,20+n);binary=b[28+n:]
    require(kind==0x004e4942 and len(binary)==size and len(d["buffers"])==1 and "uri" not in d["buffers"][0],"Embedded GLB only")
    def read(i,kind,allowed):
        a=d["accessors"][i];v=d["bufferViews"][a["bufferView"]]
        require(a["type"]==kind and a["componentType"] in allowed and not a.get("sparse") and v["buffer"]==0 and not v.get("extensions"),"Unsupported source accessor")
        fmt={5121:"B",5123:"H",5125:"I",5126:"f"}[a["componentType"]];width={"SCALAR":1,"VEC3":3,"VEC4":4,"MAT4":16}[kind]
        row=struct.Struct("<"+fmt*width);base=v.get("byteOffset",0);offset=a.get("byteOffset",0);stride=v.get("byteStride",row.size);count=a["count"]
        require(0<count<=200000 and base>=0 and offset>=0 and stride>=row.size and offset+(count-1)*stride+row.size<=v["byteLength"] and base+v["byteLength"]<=len(binary),"Source accessor bounds")
        rows=[row.unpack_from(binary,base+offset+k*stride) for k in range(count)]
        if a.get("normalized"):
            require(a["componentType"] in (5121,5123),"Unsupported normalization")
            divisor=255 if fmt=="B" else 65535
            rows=[tuple(x/divisor for x in q) for q in rows]
        return rows
    nodes=d["nodes"];parents={}
    for i,node in enumerate(nodes):
        for c in node.get("children",[]):
            require(c not in parents and 0<=c<len(nodes),"Invalid node hierarchy")
            parents[c]=i
    memo={}
    def world(i,active=frozenset()):
        require(i not in active and 0<=i<len(nodes),"Node cycle/index")
        if i not in memo:memo[i]=mul(world(parents[i],active|{i}) if i in parents else I,local(nodes[i]))
        return memo[i]
    require(len(d["skins"])==1,"Single skin required")
    skin=d["skins"][0];joints=skin["joints"];ib=read(skin["inverseBindMatrices"],"MAT4",(5126,))
    require(len(joints)==len(ib)==13,"Source skin joint count")
    matrices=[mul(world(j),inv) for j,inv in zip(joints,ib)]
    require(all(math.isfinite(x) for m in matrices for x in m),"Invalid source inverse bind")
    meshes=[node for node in nodes if node.get("skin")==0 and "mesh" in node]
    require(len(meshes)==1,"Single skinned mesh required")
    points=[]
    for prim in d["meshes"][meshes[0]["mesh"]]["primitives"]:
        require(prim.get("mode",4)==4 and not prim.get("targets"),"Unsupported source geometry")
        attrs=prim["attributes"];v=read(attrs["POSITION"],"VEC3",(5126,))
        js=read(attrs["JOINTS_0"],"VEC4",(5121,5123));ws=read(attrs["WEIGHTS_0"],"VEC4",(5121,5123,5126))
        if "JOINTS_1" in attrs:
            j2=read(attrs["JOINTS_1"],"VEC4",(5121,5123));w2=read(attrs["WEIGHTS_1"],"VEC4",(5121,5123,5126))
            require(len(j2)==len(w2)==len(v),"Secondary influence count")
            js=[a+b for a,b in zip(js,j2)];ws=[a+b for a,b in zip(ws,w2)]
        require(len(v)==len(js)==len(ws),"Skin accessor count")
        for p,j,w in zip(v,js,ws):points.append(skin_point(p,j,w,matrices))
    require(0<len(points)<=50000,"Source vertex count")
    return points
def selftest():
    # Parent translation and child 90-degree Z rotation, with a nonidentity IBM.
    # A source mesh node translation is deliberately NOT applied: glTF skin
    # uses world joint and inverse bind matrices only.
    q=math.sqrt(.5)
    m=mul(local({"translation":[1,2,3]}),local({"rotation":[0,0,q,q]}))
    ib=local({"translation":[-1,0,0]})
    p=skin_point((2,0,0),(0,1),(0.75,0.25),(mul(m,ib),I))
    require(math.dist(p,(1.25,2.25,2.25))<1e-10,"GLB reference math selftest")
    print("P11_GLTF_REST_MATH_OK",flush=True)
