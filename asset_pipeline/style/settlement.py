"""R4 clean painted settlement materials. Geometry provides relief, no normal maps."""
import math
import struct
import tempfile
import zlib
from pathlib import Path
import bpy
import numpy as np

# Warm natural wood, warm-gray masonry, muted blue-green painted accents.
PALETTE={
    "wood":("B77940",.82,0), "wood_light":("DEAF71",.80,0),
    "wood_dark":("794C32",.86,0), "stone":("87918D",.90,0),
    "stone_edge":("B4B3A4",.88,0), "metal":("495B60",.62,.20),
    "teal":("397C80",.78,.02), "rope":("D4BB89",.90,0),
    "earth":("A58B60",.94,0), "roof":("3B797D",.84,0),
    "roof_light":("538D8D",.84,0), "roof_dark":("326568",.86,0),
    "clay":("A6684A",.89,0), "clay_light":("BE8058",.88,0),
}
SIZE=512
TEXTURED=tuple(k for k in PALETTE if k.startswith(("wood","stone")))

def packed_png(name, pixels, colorspace):
    pixels=np.ascontiguousarray(pixels,dtype=np.uint8)
    h,w,_=pixels.shape
    rows=b"".join(b"\x00"+row.tobytes() for row in pixels)
    def chunk(kind,data):
        return struct.pack(">I",len(data))+kind+data+struct.pack(">I",zlib.crc32(kind+data)&0xffffffff)
    png=b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,2,0,0,0))+chunk(b"IDAT",zlib.compress(rows,6))+chunk(b"IEND",b"")
    with tempfile.TemporaryDirectory(prefix="tower-material-") as d:
        path=Path(d)/(name+".png")
        path.write_bytes(png)
        im=bpy.data.images.load(str(path),check_existing=False)
        im.name=name
        im.colorspace_settings.name=colorspace
        im.pack()
        im.filepath="//"+name+".png"
    return im

def paint_field(rng, nx, ny):
    """Periodic cubic-interpolated random paint patches, no repeated wave bands."""
    grid=rng.uniform(-1,1,(ny,nx))
    x=np.arange(SIZE)*nx/SIZE
    y=np.arange(SIZE)*ny/SIZE
    ix=np.floor(x).astype(int); iy=np.floor(y).astype(int)
    fx=x-ix; fy=y-iy
    fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy)
    a=grid[iy[:,None]%ny,ix[None,:]%nx]*(1-fx)+grid[iy[:,None]%ny,(ix[None,:]+1)%nx]*fx
    b=grid[(iy[:,None]+1)%ny,ix[None,:]%nx]*(1-fx)+grid[(iy[:,None]+1)%ny,(ix[None,:]+1)%nx]*fx
    return a*(1-fy[:,None])+b*fy[:,None]

def painted_map(key,color):
    rng=np.random.default_rng(410+list(PALETTE).index(key))
    wood=key.startswith("wood")
    # Broad irregular pigment masses. Wood has only a slight elongated bias;
    # no sine-wave grain, fine grooves, noisy height or tiled stripe pattern.
    broad=paint_field(rng,5 if wood else 4,3 if wood else 4)
    medium=paint_field(rng,9 if wood else 8,6 if wood else 8)
    field=.12*broad+.047*medium
    base=np.array([int(color[i:i+2],16) for i in (0,2,4)])
    tint=np.array([.85,1,1.13] if wood else [1.05,1,.90])
    pixels=np.clip(base[None,None,:]*(1+field[:,:,None]*tint),0,255).astype(np.uint8)
    # Guard against accidental high frequency noise or flat replacement.
    assert 1.0 < float(pixels.std(axis=(0,1)).mean()) < 22
    assert float(np.abs(np.diff(pixels.astype(float),axis=1)).mean())<1.1
    assert float(np.abs(np.diff(pixels.astype(float),axis=0)).mean())<1.1
    return packed_png("SETTLEMENT_R4_"+key+"_paint",pixels,"sRGB")

def apply_palette(materials):
    from starter_tower import rgb
    for key,(color,roughness,metallic) in PALETTE.items():
        if key not in materials:
            m=bpy.data.materials.new(key)
            m.use_nodes=True
            materials[key]=m
        m=materials[key]
        m.diffuse_color=rgb(color)
        nodes=m.node_tree.nodes
        links=m.node_tree.links
        bsdf=nodes.get("Principled BSDF")
        for node in list(nodes):
            if node.type=="TEX_IMAGE" or node.type=="NORMAL_MAP":
                nodes.remove(node)
        bsdf.inputs["Base Color"].default_value=m.diffuse_color
        bsdf.inputs["Roughness"].default_value=roughness
        bsdf.inputs["Metallic"].default_value=metallic
        if key in TEXTURED:
            tex=nodes.new("ShaderNodeTexImage")
            tex.image=painted_map(key,color)
            tex.interpolation="Linear";tex.extension="REPEAT"
            links.new(tex.outputs["Color"],bsdf.inputs["Base Color"])
    for im in list(bpy.data.images):
        if im.users==0 and im.name.startswith(("REF01_","SETTLEMENT_R3_")):
            bpy.data.images.remove(im)


def integrated_foundation(model,kind):
    """One continuous slab with a softly rounded shoulder and material zoning.
    No separate square cap or coplanar inset. Structural heights stay unchanged.
    """
    tower=kind in ("A","B")
    rx,ry,top=(.508,.508,.19) if tower else (.456,.445,.14)
    # Contextual outline: built masonry for HQ/tower, asymmetric compact yards
    # for the extraction and warehouse. Keep all outlines inside their tile.
    exponent=.47 if kind in ("hq","A","B") else (.72 if kind=="quarry" else .59)
    phase={"A":.0,"B":.7,"lumber":1.6,"quarry":2.4,"hq":.3,"warehouse":1.1}.get(kind,0)
    count=32
    rings=[]
    for z,scale in [(0,.88),(top*.15,.98),(top*.49,1),(top*.79,.98),(top,.91)]:
        ring=[]
        for j in range(count):
            a=math.tau*j/count
            x=math.copysign(abs(math.cos(a))**exponent,math.cos(a))
            y=math.copysign(abs(math.sin(a))**exponent,math.sin(a))
            wobble=1+.018*math.sin(3*a+phase)+.009*math.cos(5*a-phase)
            ring.append((rx*x*scale*wobble,ry*y*scale*wobble,z))
        rings.append(ring)
    verts=[v for ring in rings for v in ring]
    faces=[tuple(reversed(range(count)))]
    for i in range(len(rings)-1):
        for j in range(count):
            k=(j+1)%count
            faces.append((i*count+j,i*count+k,(i+1)*count+k,(i+1)*count+j))
    faces.append(tuple(range((len(rings)-1)*count,len(rings)*count)))
    mesh=bpy.data.meshes.new("Integrated "+kind+" foundation")
    mesh.from_pydata(verts,[],faces); mesh.update()
    obj=bpy.data.objects.new("Integrated "+kind+" foundation",mesh)
    bpy.context.collection.objects.link(obj)
    obj.parent=model.root
    mat="stone" if kind!="lumber" and kind!="warehouse" else "earth"
    mesh.materials.append(model.materials[mat])
    cap="stone_edge" if kind=="hq" else ("earth" if kind in ("lumber","warehouse") else "stone")
    mesh.materials.append(model.materials[cap])
    uv=mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        poly.use_smooth=len(poly.vertices)==4
        if poly.index==len(mesh.polygons)-1:
            poly.material_index=1
        for li in poly.loop_indices:
            v=mesh.vertices[mesh.loops[li].vertex_index].co
            # Consistent world-scale planar UV avoids abrupt cap stretching.
            uv.data[li].uv=(v.x/(2*rx)+.5,v.y/(2*ry)+.5)
    return obj
