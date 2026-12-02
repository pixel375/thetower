"""REF-01 original art study. Blender 4.5.1; metres, Z-up, forward +Y."""
import argparse
import json
import math
import sys
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector

def rgb(hexcode):
    def convert(v):
        v = int(v, 16) / 255
        return v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4
    return tuple(convert(hexcode[i:i+2]) for i in (0, 2, 4)) + (1,)

class Tower:
    def __init__(self, variant):
        self.variant = variant
        self.materials = {}
        for key, color, roughness, metal in [
            ("stone", "9BA7A0", .86, 0), ("stone_edge", "C0C8B7", .8, 0),
            ("wood", "C28B4D", .78, 0), ("wood_light", "D7A865", .73, 0),
            ("wood_dark", "82532F", .84, 0), ("metal", "536E76", .54, .25),
            ("teal", "387E83", .65, .08), ("rope", "EAD3A4", .88, 0)]:
            m = bpy.data.materials.new(key)
            m.diffuse_color = rgb(color)
            m.use_nodes = True
            bsdf = m.node_tree.nodes.get("Principled BSDF")
            bsdf.inputs["Base Color"].default_value = m.diffuse_color
            bsdf.inputs["Roughness"].default_value = roughness
            bsdf.inputs["Metallic"].default_value = metal
            self.materials[key] = m
        self.root = self.empty("REF01_Starter_" + variant, (0,0,0), None)

    def empty(self, name, loc, parent):
        o = bpy.data.objects.new(name, None)
        bpy.context.collection.objects.link(o)
        o.parent = parent
        o.location = loc
        return o

    def finish(self, o, name, loc, mat, parent, bevel):
        o.name = name
        o.parent = parent if parent is not None else self.root
        o.location = loc
        o.data.materials.append(self.materials[mat])
        if bevel:
            m = o.modifiers.new("Soft edges", "BEVEL")
            m.width = bevel
            m.segments = 1
            m.limit_method = "ANGLE"
            n = o.modifiers.new("Weighted face normals", "WEIGHTED_NORMAL")
            n.keep_sharp = True
        return o

    def box(self, name, loc, size, mat, parent=None, bevel=.012):
        bpy.ops.mesh.primitive_cube_add(size=1)
        o = bpy.context.object
        o.scale = size
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        return self.finish(o, name, loc, mat, parent, min(bevel, min(size)*.22))

    def cylinder(self, name, loc, radius, depth, mat, parent=None, axis=(0,0,1), sides=12, bevel=.006):
        bpy.ops.mesh.primitive_cylinder_add(vertices=sides, radius=radius, depth=depth)
        o = self.finish(bpy.context.object, name, loc, mat, parent, min(bevel,depth*.2,radius*.2))
        o.rotation_euler = Vector(axis).to_track_quat("Z","Y").to_euler()
        return o

    def beam(self, name, a, b, width, depth, mat, parent=None, bevel=.01):
        a,b = Vector(a),Vector(b)
        o = self.box(name, (a+b)/2, (width,depth,(b-a).length), mat, parent, bevel)
        o.rotation_euler = (b-a).to_track_quat("Z","Y").to_euler()
        return o

    def rope(self, name, a, b, radius, parent):
        a,b = Vector(a),Vector(b)
        return self.cylinder(name,(a+b)/2,radius,(b-a).length,"rope",parent,axis=b-a,sides=6,bevel=0)

    def limb(self, side, parent):
        # One tapered continuous bent wooden limb; not a stack of cylinders.
        pts = [(0,.12,.066),(.19,.145,.050),(.34,.105,.033),(.43,.17,.020)]
        vertices = []
        for i,(x,y,w) in enumerate(pts):
            for z in (.155,.211):
                for dy in (-w/2,w/2):
                    vertices.append((side*x,y+dy,z))
        faces = [(0,2,3,1),(12,13,15,14)]
        for i in range(3):
            a=i*4; q=a+4
            faces += [(a,q,q+1,a+1),(a+2,a+3,q+3,q+2),
                      (a,a+2,q+2,q),(a+1,q+1,q+3,a+3)]
        if side == -1:
            faces = [tuple(reversed(f)) for f in faces]
        mesh = bpy.data.meshes.new("Bent limb mesh")
        mesh.from_pydata(vertices, [], faces)
        mesh.update()
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bm.to_mesh(mesh)
        bm.free()
        o = bpy.data.objects.new("Bow limb",mesh)
        bpy.context.collection.objects.link(o)
        self.finish(o,"Bow limb",(0,0,0),"wood_light",parent,.006)
        return o

    def build(self):
        self.box("Chamfered stone footing",(0,0,.075),(1.04,1.04,.15),"stone",bevel=.035)
        self.box("Stone cap",(0,0,.157),(.92,.92,.065),"stone_edge",bevel=.018)
        if self.variant == "A":
            # Open timber trestle: readable negative space and tapered legs.
            for x in (-1,1):
                for y in (-1,1):
                    self.beam("Splayed timber leg",(x*.34,y*.34,.17),(x*.29,y*.29,.85),
                              .135,.135,"wood",bevel=.018)
            for y in (-.29,.29):
                self.beam("Diagonal brace",(-.29,y,.27),(.29,y,.73),.085,.085,"wood_dark")
            for x in (-.29,.29):
                self.beam("Side brace",(x,.29,.31),(x,-.29,.71),.085,.085,"wood_dark")
            self.box("Deck fascia",(0,0,.83),(.83,.83,.13),"wood_dark",bevel=.02)
        else:
            # Enclosed compact timber plinth with robust corner structure.
            self.box("Timber housing",(0,0,.47),(.63,.63,.57),"wood",bevel=.035)
            for x in (-.32,.32):
                for y in (-.32,.32):
                    self.box("Corner upright",(x,y,.47),(.115,.115,.61),"wood_dark",bevel=.013)
            self.box("Inset access panel",(0,-.327,.45),(.28,.035,.36),"wood_light",bevel=.014)
            self.box("Panel latch",(.085,-.355,.46),(.055,.025,.042),"metal")
            self.box("Reinforcement belt",(0,0,.71),(.78,.78,.085),"teal",bevel=.012)
            self.box("Deck fascia",(0,0,.83),(.86,.86,.13),"wood_dark",bevel=.025)
        for i in range(4):
            self.box("Deck board",(-.312+i*.208,0,.916),(.199,.83,.052),
                     "wood" if i%2==0 else "wood_light",bevel=.007)
        # Low side rails leave a clear view of the active launcher.
        for x in (-.37,.37):
            self.box("Deck edge",(x,0,.955),(.075,.84,.075),"wood_dark",bevel=.012)
        self.cylinder("Traverse base",(0,0,.975),.205,.082,"metal",sides=16)
        aim = self.empty("aim_pivot",(0,0,1.016),self.root)
        self.cylinder("Traverse cap",(0,0,.035),.17,.075,"teal",aim,sides=16)
        recoil = self.empty("recoil_slide",(0,0,0),aim)
        self.box("Launcher stock",(0,-.025,.116),(.16,.56,.14),"wood_dark",recoil,bevel=.018)
        self.box("Stock top",(0,-.025,.185),(.115,.51,.055),"wood_light",recoil)
        self.box("Iron nose collar",(0,.21,.15),(.18,.09,.15),"metal",recoil)
        self.box("Rear guide",(0,-.235,.20),(.19,.09,.09),"teal",recoil)
        for side in (-1,1):
            self.limb(side,recoil)
            self.rope("Tension string",(side*.43,.17,.183),(0,-.17,.183),.008,recoil)
            self.cylinder("Limb fastener",(side*.10,.128,.215),.023,.012,"metal",recoil,sides=8)
        self.empty("muzzle_01",(0,.31,.216),recoil)
        self.empty("selection_anchor",(0,0,0),self.root)
        # Rendered bolt is a short loaded guide; actual projectile belongs to gameplay.
        self.cylinder("Loaded shaft",(0,.035,.226),.016,.42,"wood_light",recoil,axis=(0,1,0),sides=8,bevel=0)
        self.box("Bolt tip",(0,.26,.226),(.048,.055,.035),"metal",recoil,bevel=.005)
        for frame,offset in [(1,0),(4,-.038),(9,.012),(16,0),(25,0)]:
            recoil.location.y = offset
            recoil.keyframe_insert(data_path="location",frame=frame)
        recoil.animation_data.action.name = "Attack"
        return aim

def measure(tower, aim):
    scene=bpy.context.scene
    meshes=[o for o in scene.objects if o.type=="MESH"]
    minp=Vector((1e6,)*3); maxp=Vector((-1e6,)*3)
    radius=0.0
    triangles=0
    rotating_objects=set(aim.children_recursive)
    for frame in range(1,26):
        scene.frame_set(frame)
        deps=bpy.context.evaluated_depsgraph_get()
        for obj in meshes:
            e=obj.evaluated_get(deps)
            mesh=e.to_mesh()
            try:
                if frame==1:
                    mesh.calc_loop_triangles()
                    triangles+=len(mesh.loop_triangles)
                rotating = obj in rotating_objects
                for v in mesh.vertices:
                    p=e.matrix_world @ v.co
                    for k in range(3):
                        minp[k]=min(minp[k],p[k]); maxp[k]=max(maxp[k],p[k])
                    if rotating:
                        radius=max(radius,math.hypot(p.x,p.y))
            finally:
                e.to_mesh_clear()
    scene.frame_set(1)
    assert abs(minp.z)<.002, minp
    assert max(abs(minp.x),abs(minp.y),abs(maxp.x),abs(maxp.y),radius)<=.55, (minp,maxp,radius)
    assert 1.15 <= maxp.z <= 1.45, maxp
    return {"variant":tower.variant,"gameplay_preview_id":"starter-projectile","footprint_m":1.10,
            "bounds_min":list(minp),"bounds_max":list(maxp),"animated_yaw_radius_m":radius,
            "triangles":triangles,"mesh_objects":len(meshes),"material_count":len(tower.materials),
            "sockets":["aim_pivot","muzzle_01","selection_anchor"],"clip":"Attack",
            "validation":"all integer keyframe interval samples, all-yaw radial envelope",
            "status":"CANDIDATE","provenance":"original procedural geometry; no third-party mesh or texture"}

def render_previews(output):
    scene=bpy.context.scene
    scene.render.engine="CYCLES"
    scene.cycles.device="CPU"
    scene.cycles.samples=12
    scene.cycles.use_denoising=True
    scene.render.threads_mode="FIXED"
    scene.render.threads=6
    scene.render.image_settings.file_format="PNG"
    scene.render.image_settings.color_mode="RGBA"
    scene.render.film_transparent=True
    scene.view_settings.view_transform="AgX"
    world=bpy.data.worlds.new("Soft daylight")
    scene.world=world
    world.use_nodes=True
    world.node_tree.nodes.get("Background").inputs[0].default_value=(.65,.73,.85,1)
    world.node_tree.nodes.get("Background").inputs[1].default_value=.55
    target=Vector((0,0,.64))
    # Same 60-degree elevation and 15-degree yaw for all variants.
    az=math.radians(15); el=math.radians(60)
    direction=Vector((math.sin(az)*math.cos(el), math.cos(az)*math.cos(el), math.sin(el)))
    cam=bpy.data.objects.new("Preview camera",bpy.data.cameras.new("Preview lens"))
    scene.collection.objects.link(cam)
    cam.location=target+direction*6
    cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler()
    cam.data.type="ORTHO"
    scene.camera=cam
    for name,loc,power,size in [("Key",(-3,4,6),480,4),("Fill",(3,-3,4),180,4)]:
        light=bpy.data.objects.new(name,bpy.data.lights.new(name,"AREA"))
        scene.collection.objects.link(light)
        light.location=loc
        light.rotation_euler=(target-light.location).to_track_quat("-Z","Y").to_euler()
        light.data.energy=power
        light.data.shape="DISK"; light.data.size=size
    output.mkdir(parents=True,exist_ok=True)
    for name,pixels,scale in [("close",512,1.85),("normal",384,3.2),("far",384,6.0),
                              ("icon64",64,1.85),("icon32",32,1.85)]:
        scene.render.resolution_x=scene.render.resolution_y=pixels
        scene.render.resolution_percentage=100
        cam.data.ortho_scale=scale
        scene.render.filepath=str(output/(name+".png"))
        bpy.ops.render.render(write_still=True)
        assert (output/(name+".png")).stat().st_size>100

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--variant",choices=["A","B"],required=True)
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.render.fps=30
    scene.frame_start=1
    scene.frame_end=25
    tower=Tower(args.variant)
    aim=tower.build()
    report=measure(tower,aim)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.with_suffix(".blend")))
    result=bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",
        export_yup=True,export_apply=True,export_animations=True,
        export_cameras=False,export_lights=False)
    assert "FINISHED" in result
    report["variant_name"]="Open timber trestle" if args.variant=="A" else "Enclosed timber plinth"
    args.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(args.output.parent/args.output.stem)
    print("REF01_MODEL_OK",json.dumps(report))

if __name__=="__main__":
    main()
