"""Exploratory Blender 4.x generator, executed inside Blender; no gameplay data."""
import argparse
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

PALETTES = {
    "A": ("b88650", "90958c", "708c60", "e5d6b7", "397c85", "e5a345"),
    "B": ("b76d49", "3d4852", "4e766b", "d6b55b", "b9c9d3", "d6b55b"),
    "C": ("b07c58", "61727a", "75865a", "bc8456", "51a7a0", "d8bd75"),
    "D": ("c47654", "35445c", "82917a", "e6d8b6", "63bcca", "e8ac52"),
}

def srgb(value):
    v = int(value, 16) / 255
    return v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4

def material(name, hexcode, metal=0):
    mat = bpy.data.materials.new(name)
    color = tuple(srgb(hexcode[i:i+2]) for i in (0, 2, 4)) + (1,)
    mat.diffuse_color = color
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = color
    shader.inputs["Metallic"].default_value = metal
    shader.inputs["Roughness"].default_value = .72
    return mat

class Builder:
    def __init__(self, style):
        self.style = style
        self.bevel = {"A": .045, "B": .018, "C": .065, "D": .055}[style]
        self.segments = 1 if style == "B" else 2
        self.mats = [material(name, color, .45 if i == 4 else 0)
                     for i, (name, color) in enumerate(zip(
                         ("timber", "stone", "terrain", "canvas", "metal", "accent"), PALETTES[style]))]
        self.root = self.empty("Concept", (0,0,0), None)

    def empty(self, name, loc, parent):
        obj = bpy.data.objects.new(name, None)
        bpy.context.collection.objects.link(obj)
        obj.parent = parent
        obj.location = loc
        return obj

    def finish(self, obj, name, parent, loc, mat, bevel=0):
        obj.name = name
        obj.parent = parent
        obj.location = loc
        obj.data.materials.append(self.mats[mat])
        if bevel:
            modifier = obj.modifiers.new("Rounded edges", "BEVEL")
            modifier.width = bevel
            modifier.segments = self.segments
            modifier.limit_method = "ANGLE"
            if hasattr(obj.data, "use_auto_smooth"):
                obj.data.use_auto_smooth = True
            normal = obj.modifiers.new("Face normals", "WEIGHTED_NORMAL")
            normal.keep_sharp = True
        return obj

    def box(self, name, loc, size, mat, parent=None, bevel=None):
        bpy.ops.mesh.primitive_cube_add(size=1)
        obj = bpy.context.object
        obj.scale = size
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        return self.finish(obj,name,parent or self.root,loc,mat,
                           min(self.bevel, min(size)*.22) if bevel is None else bevel)

    def cylinder(self, name, loc, radius, depth, mat, parent=None, rotation=(0,0,0), vertices=20):
        bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth)
        obj = self.finish(bpy.context.object,name,parent or self.root,loc,mat,min(self.bevel*.55,radius*.2,depth*.2))
        obj.rotation_euler = rotation
        return obj

    def rod(self, name, a, b, radius, mat, parent=None):
        a,b = Vector(a),Vector(b)
        obj = self.cylinder(name,(a+b)/2,radius,(b-a).length,mat,parent,vertices=12)
        obj.rotation_euler = (b-a).to_track_quat("Z","Y").to_euler()
        return obj

    def rock(self, name, loc, size):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=1)
        obj = bpy.context.object
        obj.scale = size
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        return self.finish(obj,name,self.root,loc,1)

    def tower(self, tech):
        self.box("Stone footing",(0,0,.12),(2.25,2.25,.24),1)
        if tech == "primitive":
            for x in (-.72,.72):
                for y in (-.72,.72):
                    self.box("Footing",(x,y,.27),(.43,.43,.25),1)
                    self.box("Timber upright",(x,y,1.14),(.23,.23,1.8),0)
            for y in (-.72,.72):
                self.rod("Diagonal timber",(-.72,y,.44),(.72,y,1.92),.075,0)
                self.rod("Diagonal timber",(.72,y,.44),(-.72,y,1.92),.075,0)
            for i in range(7):
                self.box("Deck plank",(-.84+i*.28,0,2.08),(.265,1.95,.17),0)
            for x in (-.22,.22):
                self.rod("Ladder rail",(x,-1.06,.25),(x,-.81,2.12),.045,0)
            for i in range(7):
                z=.32+i*.26
                y=-1.06+(z-.25)/1.87*.25
                self.rod("Ladder rung",(-.22,y,z),(.22,y,z),.035,0)
            for x in (-.85,.85):
                for y in (-.85,.85):
                    self.box("Rail post",(x,y,2.35),(.13,.13,.52),0)
                self.rod("Side rail",(x,-.85,2.55),(x,.85,2.55),.05,0)
            weapon=self.empty("AimPivot",(0,0,2.21),self.root)
            self.box("Crossbow stock",(0,0,.19),(.22,1.22,.25),0,weapon)
            for side in (-1,1):
                points=[(0,.27,.26),(side*.37,.35,.25),(side*.70,.28,.26),(side*.91,.46,.28)]
                for a,b in zip(points,points[1:]):
                    self.rod("Recurve limb",a,b,.058,4,weapon)
                self.rod("Bow string",points[-1],(0,-.38,.28),.009,3,weapon)
            self.rod("Bolt",(0,-.21,.33),(0,.90,.33),.023,4,weapon)
            self.box("Bolt head",(0,.91,.33),(.10,.16,.06),4,weapon)
        else:
            self.cylinder("Mount base",(0,0,.42),.83,.42,4)
            self.cylinder("Armored pedestal",(0,0,1.12),.61,1.28,4)
            for x in (-.69,.69):
                for y in (-.69,.69):
                    self.rod("Reinforcement",(x,y,.28),(x*.53,y*.53,1.68),.10,1)
            self.cylinder("Traverse ring",(0,0,1.83),.77,.20,5)
            weapon=self.empty("AimPivot",(0,0,1.94),self.root)
            self.box("Armored turret",(0,0,.36),(1.06,1.10,.70),4,weapon)
            self.box("Turret accent",(0,0,.72),(.78,.72,.10),5,weapon)
            for x in (-.22,.22):
                self.cylinder("Barrel",(x,.83,.40),.105,1.10,1,weapon,(math.pi/2,0,0))
                self.cylinder("Muzzle collar",(x,1.36,.40),.16,.18,5,weapon,(math.pi/2,0,0))
            for side in (-1,1):
                for i in range(4):
                    self.box("Vent",(side*.54,-.36+i*.17,.39),(.05,.075,.28),1,weapon)
        self.empty("muzzle_01",(0,1.38,.40) if tech!="primitive" else (0,.92,.33),weapon)
        self.animate(weapon,"Attack",[(1,0),(9,-.15),(16,.06),(24,0),(48,0)],0)
    
    def extraction(self, tech):
        self.box("Stone yard",(0,0,.12),(2.9,2.5,.24),1)
        mat=0 if tech=="primitive" else 4
        for x in (-1.08,1.08):
            self.box("Support",(x,0,.95),(.24,.35,1.55),mat)
            self.rod("Brace",(x,-.97,.25),(x,0,1.65),.085,mat)
        self.box("Crossbeam",(0,0,1.74),(2.45,.35,.29),mat)
        # A working saw assembly, not a solid block pretending to be machinery.
        wheel=self.empty("SawPivot",(0,-.34,1.07),self.root)
        self.cylinder("Saw disc",(0,0,0),.57,.095,4,wheel,(math.pi/2,0,0),32)
        for i in range(16):
            a=i*math.tau/16
            tooth=self.box("Saw tooth",(.59*math.cos(a),0,.59*math.sin(a)),(.15,.13,.12),4,wheel)
            tooth.rotation_euler.y=-a
        self.cylinder("Hub",(0,-.09,0),.15,.13,5,wheel,(math.pi/2,0,0))
        for x,y,z in [(-.68,-.83,.40),(0,-.83,.40),(.68,-.83,.40)]:
            self.cylinder("Timber log",(x,y,z),.20,.82,0,rotation=(math.pi/2,0,0),vertices=12)
            self.cylinder("End grain",(x,y-.42,z),.14,.025,3,rotation=(math.pi/2,0,0),vertices=12)
        self.box("Work table",(0,.49,.55),(1.8,.84,.18),mat)
        if tech!="primitive":
            self.box("Motor",(.79,.12,.51),(.55,.63,.55),4)
            self.cylinder("Drive shaft",(.49,.12,.51),.12,.54,1,rotation=(0,math.pi/2,0))
        else:
            self.rod("Drive crank",(.85,.2,1.02),(1.25,.2,1.02),.075,4)
        self.animate(wheel,"Work",[(1,0),(49,math.tau)],1)

    @staticmethod
    def animate(obj,name,keys,axis):
        for frame,value in keys:
            obj.rotation_euler[axis]=value
            obj.keyframe_insert(data_path="rotation_euler",index=axis,frame=frame)
        obj.animation_data.action.name=name

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--family",choices=["tower","extraction"],required=True)
    parser.add_argument("--style",choices=sorted(PALETTES),required=True)
    parser.add_argument("--tech",choices=["primitive","industrial"],required=True)
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps=30
    bpy.context.scene.frame_start=1
    bpy.context.scene.frame_end=49
    builder=Builder(args.style)
    getattr(builder,args.family)(args.tech)
    bpy.context.scene.frame_set(1)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    # Blender Z-up -> glTF Y-up; glTF animation export uses actual keyed object actions.
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.with_suffix(".blend")))
    result=bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",
        export_yup=True,export_apply=True,export_animations=True)
    if "FINISHED" not in result or not args.output.is_file():
        raise RuntimeError("GLB export did not finish")
    print("ASSET_BLENDER_EXPORT_OK",args.output)

if __name__=="__main__":
    main()
