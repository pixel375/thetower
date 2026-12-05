"""P10 coherent materials: restrained original timber grain, solid painted stone and metals."""
import bpy
import numpy as np
from settlement import PALETTE, packed_png, paint_field
from starter_tower import rgb

COLORS=dict(PALETTE)
COLORS.update(wood=("97653D",.82,0),wood_light=("C49A62",.82,0),wood_dark=("654B35",.88,0),
    stone=("85877E",.93,0),stone_edge=("A5A498",.90,0),metal=("46565A",.67,.18),
    teal=("367477",.78,.02),rope=("C5AC77",.94,0),earth=("8C7757",.96,0))

def apply_palette(materials):
    for index,(key,(color,roughness,metallic)) in enumerate(COLORS.items()):
        if key not in materials:
            materials[key]=bpy.data.materials.new(key)
            materials[key].use_nodes=True
        m=materials[key]
        m.diffuse_color=rgb(color)
        nodes=m.node_tree.nodes
        bsdf=nodes.get("Principled BSDF")
        for node in list(nodes):
            if node.type in ("TEX_IMAGE","NORMAL_MAP"):
                nodes.remove(node)
        bsdf.inputs["Base Color"].default_value=m.diffuse_color
        bsdf.inputs["Roughness"].default_value=roughness
        bsdf.inputs["Metallic"].default_value=metallic
        # Restrained directional wood variation only; masonry and metal
        # rely on geometry, material zoning and actual light, not cloud noise.
        if key.startswith("wood"):
            rng=np.random.default_rng(781+index)
            field=.034*paint_field(rng,12,2)+.014*paint_field(rng,23,4)
            base=np.array([int(color[i:i+2],16) for i in (0,2,4)])
            pixels=np.clip(base[None,None,:]*(1+field[:,:,None]),0,255).astype(np.uint8)
            tex=nodes.new("ShaderNodeTexImage")
            tex.image=packed_png("P10_"+key,pixels,"sRGB")
            tex.interpolation="Linear";tex.extension="REPEAT"
            m.node_tree.links.new(tex.outputs["Color"],bsdf.inputs["Base Color"])
    for im in list(bpy.data.images):
        if im.users==0 and im.name.startswith(("REF01_","SETTLEMENT_R3_","SETTLEMENT_R4_")):
            bpy.data.images.remove(im)
