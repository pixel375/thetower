"""REF-01 original art study. Blender 4.5.1; metres, Z-up, forward +Y."""
import argparse
import json
import math
import random
import struct
import tempfile
import zlib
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

def surface_image(key, hexcode):
    """Original low-contrast painted material; packed PNG, no external assets."""
    size = 256
    base = tuple(int(hexcode[i:i+2],16) for i in (0,2,4))
    rng = random.Random("tower-ref01-v2-"+key)
    phases = [rng.uniform(0,math.tau) for _ in range(6)]
    wood = key.startswith("wood")
    rows = bytearray()
    for y in range(size):
        rows.append(0)
        v = y/size
        for x in range(size):
            u = x/size
            if wood:
                warp=.025*math.sin(math.tau*v+phases[0])+.013*math.sin(2*math.tau*v+phases[1])
                grain=(.50*math.sin(math.tau*7*(u+warp)+phases[2])
                      +.30*math.sin(math.tau*19*(u+warp)+phases[3])
                      +.20*math.sin(math.tau*31*(u+warp)+phases[4]))
                shade=1+.047*grain+.018*math.sin(math.tau*(u+v)+phases[5])
            else:
                shade=1+.035*math.sin(math.tau*(3*u+2*v)+phases[0])*math.cos(math.tau*(2*u-3*v)+phases[1])
                shade+=.022*math.sin(math.tau*(11*u+7*v)+phases[2])*math.cos(math.tau*(9*u-13*v)+phases[3])
            for c in base:
                rows.append(max(0,min(255,round(c*shade))))
    def chunk(kind,data):
        return struct.pack(">I",len(data))+kind+data+struct.pack(">I",zlib.crc32(kind+data)&0xffffffff)
    png=b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",size,size,8,2,0,0,0))+chunk(b"IDAT",zlib.compress(rows,9))+chunk(b"IEND",b"")
    with tempfile.TemporaryDirectory(prefix="tower-texture-") as temp:
        path=Path(temp)/(key+".png")
        path.write_bytes(png)
        image=bpy.data.images.load(str(path),check_existing=False)
        image.name="REF01_"+key+"_256"
        image.colorspace_settings.name="sRGB"
        image.pack()
        image.filepath="//"+key+".png"
    return image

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
            if key.startswith("wood") or key.startswith("stone"):
                node=m.node_tree.nodes.new("ShaderNodeTexImage")
                node.image=surface_image(key,color)
                node.interpolation="Linear"
                node.extension="REPEAT"
                m.node_tree.links.new(node.outputs["Color"],bsdf.inputs["Base Color"])
            self.materials[key] = m
        self.root = self.empty("REF01_Starter_" + variant, (0,0,0), None)

    def empty(self, name, loc, parent):
        o = bpy.data.objects.new(name, None)
        bpy.context.collection.objects.link(o)
        o.parent = parent
        o.location = loc
        return o

    def map_surface(self, o, mat):
        # Align grain along the longest local dimension of a timber member.
        if not (mat.startswith("wood") or mat.startswith("stone")):
            return
        mesh=o.data
        uv=mesh.uv_layers.active or mesh.uv_layers.new(name="UVMap")
        dims=[max(v.co[i] for v in mesh.vertices)-min(v.co[i] for v in mesh.vertices) for i in range(3)]
        long_axis=max(range(3),key=lambda i:dims[i])
        for poly in mesh.polygons:
            normal_axis=max(range(3),key=lambda i:abs(poly.normal[i]))
            axes=[i for i in range(3) if i!=normal_axis]
            v_axis=long_axis if long_axis in axes else max(axes,key=lambda i:dims[i])
            u_axis=next(i for i in axes if i!=v_axis)
            for li in poly.loop_indices:
                co=mesh.vertices[mesh.loops[li].vertex_index].co
                uv.data[li].uv=(co[u_axis]*2.7+.5,co[v_axis]*1.7+.5)

    def finish(self, o, name, loc, mat, parent, bevel):
        o.name = name
        o.parent = parent if parent is not None else self.root
        o.location = loc
        o.data.materials.append(self.materials[mat])
        self.map_surface(o,mat)
        if bevel:
            m = o.modifiers.new("Soft edges", "BEVEL")
            m.width = bevel
            m.segments = 3 if bevel >= .018 else 2
            m.limit_method = "ANGLE"
            n = o.modifiers.new("Weighted face normals", "WEIGHTED_NORMAL")
            n.keep_sharp = True
            for poly in o.data.polygons:
                poly.use_smooth = True
        return o

    def box(self, name, loc, size, mat, parent=None, bevel=.012):
        bpy.ops.mesh.primitive_cube_add(size=1)
        o = bpy.context.object
        o.scale = size
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        return self.finish(o, name, loc, mat, parent, min(bevel, min(size)*.22))

    def cylinder(self, name, loc, radius, depth, mat, parent=None, axis=(0,0,1), sides=12, bevel=.006):
        sides=max(sides,20) if bevel else sides
        bpy.ops.mesh.primitive_cylinder_add(vertices=sides, radius=radius, depth=depth)
        o = self.finish(bpy.context.object, name, loc, mat, parent, min(bevel,depth*.2,radius*.2))
        o.rotation_euler = Vector(axis).to_track_quat("Z","Y").to_euler()
        for poly in o.data.polygons:
            if len(poly.vertices)==4:
                poly.use_smooth=True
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
        pts = [(0,.12,.068),(.065,.135,.064),(.13,.148,.060),(.19,.15,.054),
               (.25,.135,.048),(.30,.116,.041),(.35,.114,.034),(.40,.143,.027),(.43,.17,.021)]
        vertices = []
        rings=8
        for x,y,w in pts:
            for j in range(rings):
                a=math.tau*j/rings
                vertices.append((side*x,y+w*.5*math.cos(a),.183+(.022+.065*w)*math.sin(a)))
        faces = [tuple(reversed(range(rings))),tuple(range((len(pts)-1)*rings,len(pts)*rings))]
        for i in range(len(pts)-1):
            a=i*rings; q=a+rings
            for j in range(rings):
                k=(j+1)%rings
                faces.append((a+j,a+k,q+k,q+j))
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
        self.finish(o,"Bow limb",(0,0,0),"wood_light",parent,0)
        for poly in mesh.polygons:
            poly.use_smooth=True
        return o

    def build(self):
        from settlement import integrated_foundation
        integrated_foundation(self,self.variant)
        # Four stone sockets fitted to the footing, not a separate inset slab.
        for x in (-.34,.34):
            for y in (-.34,.34):
                self.box("Fitted stone support", (x,y,.167),(.18,.18,.09),"stone_edge",bevel=.023)
        if self.variant == "A":
            # Open timber trestle: readable negative space and tapered legs.
            for x in (-1,1):
                for y in (-1,1):
                    self.beam("Splayed timber leg",(x*.34,y*.34,.17),(x*.29,y*.29,.85),
                              .135,.135,"wood",bevel=.018)
            for x in (-.34,.34):
                for y in (-.34,.34):
                    self.box("Timber foot shoe",(x,y,.215),(.17,.17,.11),"wood_dark",bevel=.016)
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
            for x in (-.21,.21):
                for y in (-.322,.322):
                    self.box("Housing plank seam",(x,y,.46),(.014,.012,.40),"wood_dark",bevel=.003)
            for y in (-.22,.22):
                for x in (-.322,.322):
                    self.box("Side panel seam",(x,y,.46),(.012,.014,.40),"wood_dark",bevel=.003)
            self.box("Reinforcement belt",(0,0,.71),(.78,.78,.085),"teal",bevel=.012)
            self.box("Deck fascia",(0,0,.83),(.86,.86,.13),"wood_dark",bevel=.025)
        for i in range(4):
            self.box("Deck board",(-.312+i*.208,0,.916),(.199,.83,.052),
                     "wood" if i%2==0 else "wood_light",bevel=.007)
        # Pegs and curved edge details read as construction rather than noise.
        for x in (-.30,.30):
            for y in (-.32,.32):
                self.cylinder("Deck peg",(x,y,.944),.022,.012,"wood_dark",sides=12,bevel=0)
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
        for x in (-.105,.105):
            self.cylinder("Tension axle",(x,-.19,.125),.059,.045,"metal",recoil,axis=(1,0,0),sides=24)
            self.cylinder("Axle cap",(x*1.24,-.19,.125),.035,.025,"wood_light",recoil,axis=(1,0,0),sides=16)
        for side in (-1,1):
            self.limb(side,recoil)
            self.rope("Tension string",(side*.43,.17,.183),(0,-.17,.183),.008,recoil)
            self.cylinder("Limb fastener",(side*.10,.128,.215),.023,.012,"metal",recoil,sides=8)
        self.empty("muzzle_01",(0,.31,.216),recoil)
        self.empty("selection_anchor",(0,0,0),self.root)
        # Rendered bolt is a short loaded guide; actual projectile belongs to gameplay.
        self.cylinder("Loaded shaft",(0,.035,.226),.016,.42,"wood_light",recoil,axis=(0,1,0),sides=8,bevel=0)
        self.box("Bolt tip",(0,.26,.226),(.048,.055,.035),"metal",recoil,bevel=.005)
        for frame,offset,tilt in [(1,0,0),(3,.008,0),(5,-.055,-.055),(8,-.028,-.022),(12,.012,.018),(17,-.004,-.005),(25,0,0)]:
            recoil.location.y = offset
            recoil.rotation_euler.x = tilt
            recoil.keyframe_insert(data_path="location",frame=frame)
            recoil.keyframe_insert(data_path="rotation_euler",frame=frame)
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
            "status":"CANDIDATE","art_revision":3,"embedded_texture_roles":5,"provenance":"original geometry, integrated foundation and clean R4 painted materials; no third-party mesh or texture"}

def render_previews(output):
    scene=bpy.context.scene
    scene.render.engine="CYCLES"
    scene.cycles.device="CPU"
    scene.cycles.samples=32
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
    sys.path.insert(0,str(Path(__file__).resolve().parent))
    sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"style"))
    from settlement import apply_palette
    tower=Tower(args.variant)
    apply_palette(tower.materials)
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
