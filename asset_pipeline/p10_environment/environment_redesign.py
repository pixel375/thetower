"""P8.03 decorative environment candidates; no simulation geometry."""
import argparse
import json
import math
from pathlib import Path
import sys
import bpy
from mathutils import Vector
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"reference"))
sys.path.insert(0,str(HERE.parent/"style"))
from starter_tower import Tower, rgb
from p10_materials import apply_palette
LIMITS={"entrance":(2.30,1.10,2.50),"rock":(1.80,1.80,2.20),"border":(3.00,1.10,.55)}

class Environment(Tower):
    def build(self):
        kind=self.variant
        if kind=="entrance":
            # Clear 1.50-wide by 1.75-high aperture. +Y is forward.
            for side in (-1,1):
                x=side*.95
                self.box("Ground-set stone footing",(x,0,.10),(.36,.75,.20),"stone",bevel=.035)
                self.box("Timber upright",(x,0,1.08),(.30,.39,1.80),"wood_dark",bevel=.028)
                self.box("Iron post band",(x,0,.48),(.33,.42,.10),"metal",bevel=.012)
                self.box("Stone post shoe",(x,0,.24),(.34,.48,.16),"stone_edge",bevel=.018)
                self.box("Timber cap",(x,0,2.02),(.35,.48,.16),"wood",bevel=.022)
                self.box("Teal face insert",(x,-.22,1.34),(.18,.035,.37),"teal",bevel=.012)
            self.box("Gate lintel",(0,0,2.15),(2.24,.49,.23),"wood",bevel=.028)
            for side in (-1,1):
                # Explicit roof orientation: thickness is vertical, broad
                # cross-section runs along the route, not up the roof.
                crown=self.box("Pitched crown beam",(side*.50,0,2.30),
                               (1.04,.59,.14),"wood_dark",bevel=.016)
                crown.rotation_euler.y=side*math.atan(.13)
            self.box("Central carved badge",(0,-.29,2.14),(.35,.08,.24),"teal",bevel=.018)
            self.box("Lintel metal trim",(0,-.265,2.06),(1.25,.045,.055),"metal",bevel=.006)
            self.empty("route_anchor",(0,0,0),self.root)
        elif kind=="rock":
            self.rock("Main fractured outcrop",(-.10,.10,0),(.65,.66,1.92),0.4)
            self.rock("Left buttress",(-.53,-.19,0),(.31,.42,1.14),1.8)
            self.rock("Right scree",(.50,-.28,0),(.35,.38,.74),2.6)
            self.rock("Front fragment",(.06,-.52,0),(.25,.28,.34),3.1)
        else:
            # Outside the playable rectangle only, never a ground/path overlay.
            self.box("Grounded earth bank",(0,0,.105),(2.94,.99,.21),"earth",bevel=.04)
            for i in range(5):
                x=-1.14+i*.57
                self.rock("Bank stone",(x,-.24,.13),(.25,.23,.28+(.05 if i%2 else 0)),i*.71)
            self.box("Low turf crest",(0,.20,.24),(2.82,.49,.14),"turf",bevel=.025)
            for x in (-.88,.12,.94):
                self.rock("Small exposed crest stone",(x,.11,.28),(.12,.15,.11),x+1.4)
    def rock(self,name,loc,extent,phase):
        rx,ry,h=extent
        n=8
        verts=[]
        for z,scale,shift in [(0,.83,0),(.25,1,0),(.64,.84,.09),(1,.48,-.10)]:
            for j in range(n):
                a=math.tau*j/n
                wobble=1+.06*math.sin(3*a+phase)
                verts.append((rx*math.cos(a)*scale*wobble+shift*rx,
                              ry*math.sin(a)*scale*wobble,z*h))
        faces=[tuple(reversed(range(n)))]
        for ring in range(3):
            for j in range(n):
                k=(j+1)%n
                a=ring*n+j;b=ring*n+k;c=(ring+1)*n+k;d=(ring+1)*n+j
                faces.extend([(a,b,c),(a,c,d)])
        faces.append(tuple(range(3*n,4*n)))
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(verts,[],faces);mesh.update()
        obj=bpy.data.objects.new(name,mesh)
        bpy.context.collection.objects.link(obj)
        self.finish(obj,name,loc,"stone",self.root,0)
        mesh.materials.append(self.materials["stone_edge"])
        for poly in mesh.polygons:
            poly.use_smooth=False
            # A few broad lighter facets rather than a cloudy texture.
            if poly.index>1 and poly.index%9 in (3,4):poly.material_index=1
        return obj

def measure_static(model):
    scene=bpy.context.scene
    deps=bpy.context.evaluated_depsgraph_get()
    lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);tris=0;count=0
    for obj in scene.objects:
        if obj.type!="MESH":continue
        count+=1
        ev=obj.evaluated_get(deps);mesh=ev.to_mesh()
        try:
            mesh.calc_loop_triangles();tris+=len(mesh.loop_triangles)
            for v in mesh.vertices:
                p=ev.matrix_world @ v.co
                for i in range(3):
                    lo[i]=min(lo[i],p[i]);hi[i]=max(hi[i],p[i])
                if model.variant=="entrance":
                    assert not (abs(p.x)<.749 and p.z<1.749),("portal aperture",p)
        finally:ev.to_mesh_clear()
    cap=LIMITS[model.variant]
    assert count and tris>0 and abs(lo.z)<.002
    assert max(abs(lo.x),abs(hi.x))<=cap[0]/2+.001 and max(abs(lo.y),abs(hi.y))<=cap[1]/2+.001 and hi.z<=cap[2]+.001,(lo,hi,cap)
    return {"variant":model.variant,"art_revision":5,"status":"CANDIDATE","static":True,
            "bounds_min":list(lo),"bounds_max":list(hi),"envelope":list(cap),"triangles":tris,
            "mesh_objects":count,"review_status":"PROPOSED_NOT_INTEGRATED"}

def render_previews(output,extent):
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
    target=Vector((0,0,extent[2]*.48))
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
        cam.data.ortho_scale=scale*max(extent)/1.35
        scene.render.filepath=str(output/(name+".png"))
        bpy.ops.render.render(write_still=True)
        assert (output/(name+".png")).stat().st_size>100


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--variant",choices=tuple(LIMITS),required=True)
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    model=Environment(args.variant)
    model.root.name="P8_Environment_"+args.variant
    apply_palette(model.materials)
    turf=bpy.data.materials.new("Turf")
    turf.use_nodes=True;turf.diffuse_color=rgb("6D8753")
    bsdf=turf.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value=turf.diffuse_color
    bsdf.inputs["Roughness"].default_value=.95
    model.materials["turf"]=turf
    model.build()
    bpy.context.view_layer.update()
    report=measure_static(model)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.with_suffix(".blend")))
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",
        export_yup=True,export_apply=True,export_animations=False,export_cameras=False,export_lights=False)
    args.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(args.output.parent/args.output.stem,LIMITS[args.variant])
    print("P8_ENV_MODEL_OK",json.dumps(report))

if __name__=="__main__":main()
