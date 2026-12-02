"""Settlement palette R3: authored tileable color and tangent normal maps."""
import math
import struct
import tempfile
import zlib
from pathlib import Path
import bpy
import numpy as np

# Stronger warm/cool separation, rich wood and slate, bright painted accents.
PALETTE={
    "wood":("C98536",.76,0), "wood_light":("F0BC65",.70,0),
    "wood_dark":("77401E",.82,0), "stone":("738A98",.87,0),
    "stone_edge":("B6C2C6",.79,0), "metal":("344C59",.47,.40),
    "teal":("168F97",.57,.10), "rope":("E8C78C",.90,0),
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

def maps(key,color):
    u,v=np.meshgrid(np.arange(SIZE,dtype=np.float64)/SIZE,np.arange(SIZE,dtype=np.float64)/SIZE)
    rng=np.random.default_rng(101+list(PALETTE).index(key))
    tau=math.tau
    p=rng.uniform(0,tau,10)
    if key.startswith("wood"):
        # Flowing broad grain, smaller growth lines and knots, all periodic.
        warp=.041*np.sin(tau*v+p[0])+.018*np.sin(tau*2*v+p[1])
        for x,y in ((.26,.32),(.78,.71)):
            du=np.sin(tau*(u-x))/tau
            dv=np.sin(tau*(v-y))/tau
            warp+=.065*np.exp(-((du/.075)**2+(dv/.16)**2))*np.tanh(du/.025)
        wave=tau*(6*(u+warp))
        grain=np.sin(wave+p[2])
        fine=np.sin(tau*23*(u+warp*.85)+p[3])
        grooves=np.maximum(0,np.cos(wave+p[4]))**12
        color_field=.13*grain+.05*fine-.13*grooves+.05*np.sin(tau*(u+2*v)+p[5])
        height=.70*grain+.22*fine-.7*grooves
    else:
        # Broad mineral patches, fine grain, strata and irregular hairline seams.
        large=np.sin(tau*(3*u+v)+p[0])*np.cos(tau*(u-3*v)+p[1])
        small=np.sin(tau*(13*u+7*v)+p[2])*np.cos(tau*(9*u-11*v)+p[3])
        fleck=np.sin(tau*(37*u+19*v)+p[4])*np.cos(tau*(17*u-29*v)+p[5])
        vein=np.maximum(0,np.cos(tau*(3*v+1.2*np.sin(tau*u+p[6])*.10)))**18
        color_field=.19*large+.09*small+.035*fleck-.085*vein
        height=.65*large+.28*small+.08*fleck-.5*vein
    base=np.array([int(color[i:i+2],16) for i in (0,2,4)])
    tint=np.array([1.06,1,.90] if key.startswith("wood") else [.87,1,1.09])
    rgb=np.clip(base[None,None,:]*(1+color_field[:,:,None]*tint),0,255).astype(np.uint8)
    dx=(np.roll(height,-1,axis=1)-np.roll(height,1,axis=1))*1.15
    dy=(np.roll(height,-1,axis=0)-np.roll(height,1,axis=0))*1.15
    normal=np.stack((-dx,dy,np.ones_like(dx)),axis=-1)
    normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
    normal=np.rint((normal*.5+.5)*255).astype(np.uint8)
    assert float(rgb.std(axis=(0,1)).mean())>6
    assert float(normal[:,:,:2].std())>3
    return packed_png("SETTLEMENT_R3_"+key+"_color",rgb,"sRGB"),packed_png("SETTLEMENT_R3_"+key+"_normal",normal,"Non-Color")

def apply_palette(materials):
    from starter_tower import rgb
    for key,(color,roughness,metallic) in PALETTE.items():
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
            col,norm=maps(key,color)
            for im,socket in ((col,"Base Color"),(norm,"Normal")):
                tex=nodes.new("ShaderNodeTexImage");tex.image=im
                tex.interpolation="Linear";tex.extension="REPEAT"
                if socket=="Normal":
                    nm=nodes.new("ShaderNodeNormalMap")
                    nm.inputs["Strength"].default_value=.65
                    links.new(tex.outputs["Color"],nm.inputs["Color"])
                    links.new(nm.outputs["Normal"],bsdf.inputs[socket])
                else:
                    links.new(tex.outputs["Color"],bsdf.inputs[socket])
    # Remove unused low-contrast images left from the original shared constructor.
    for im in list(bpy.data.images):
        if im.users==0 and im.name.startswith("REF01_"):
            bpy.data.images.remove(im)
