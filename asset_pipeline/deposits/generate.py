"""P1 static deposit props, deliberately separate from existing REF04/P0 catalogs."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb

KINDS=("coal","oil")
class Deposit(Facility):
    def __init__(self,kind):
        super().__init__(kind);self.root.name="P1_deposit_"+kind
        for key,color,roughness in [("coal","353B3D",.82),("coal_edge","596266",.75),("oil","252F34",.29),("oil_edge","455955",.50),("earth_dark","756348",.91)]:
            m=bpy.data.materials.new(key);m.use_nodes=True;m.diffuse_color=rgb(color)
            p=m.node_tree.nodes.get("Principled BSDF");p.inputs["Base Color"].default_value=m.diffuse_color;p.inputs["Roughness"].default_value=roughness
            self.materials[key]=m
    def coal(self):
        # Irregular bedrock with angular, dark coal seams; not a black recolor of the entire stone deposit.
        for i,(x,y,z,a,b,c) in enumerate([(-.18,-.08,.13,.24,.21,.13),(.17,.10,.11,.21,.18,.11),(-.10,.24,.065,.15,.12,.065)]):
            self.rock("Exposed shale",(x,y,z),(a,b,c),i+2,"stone")
        for i,(x,y,z,a,b,c) in enumerate([(-.19,-.08,.24,.16,.12,.13),(.13,.08,.21,.14,.12,.10),(-.04,.23,.14,.11,.08,.075),(.22,-.19,.09,.10,.09,.085)]):
            rings=[]
            for h,s in [(-.72,.78),(-.25,1),(.58,.83),(1,.48)]:
                rings.append([(x+a*s*math.cos(j*math.tau/7)*(1+.12*math.sin(j*2.7+i)),y+b*s*math.sin(j*math.tau/7),z+c*h) for j in range(7)])
            self.rings("Fractured coal seam",rings,"coal" if i%2==0 else "coal_edge",smooth=False)
    def oil(self):
        # Low irregular seep with a dark glossy center and exposed rim, no industrial equipment.
        def patch(name,rx,ry,z,mat,phase):
            ring=[(rx*(1+.12*math.sin(j*2.1+phase))*math.cos(j*math.tau/24),ry*(1+.12*math.sin(j*2.1+phase))*math.sin(j*math.tau/24),z) for j in range(24)]
            self.mesh(name,[(0,0,z)]+ring,[(0,j+1,(j+1)%24+1) for j in range(24)],mat,smooth=False)
        patch("Dark earth seep margin",.41,.34,.006,"earth_dark",1)
        patch("Oil saturated rim",.34,.27,.012,"oil_edge",1)
        patch("Exposed crude oil",.27,.21,.018,"oil",2)
        for i,(x,y,a,b,c) in enumerate([(-.29,.16,.12,.09,.08),(.27,-.17,.10,.09,.065),(.19,.25,.08,.07,.05)]):
            self.rock("Seep rim stone",(x,y,c),(a,b,c),i+3,"stone")
        self.rock("Oil seep bubble",(.05,.03,.025),(.045,.040,.025),1,"oil")
    def build(self):
        getattr(self,self.kind)()
        self.empty("selection_anchor",(0,0,0),self.root)
def measure(m):
    lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);tri=0
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    deps=bpy.context.evaluated_depsgraph_get()
    for o in meshes:
        e=o.evaluated_get(deps);geo=e.to_mesh()
        try:
            geo.calc_loop_triangles();tri+=len(geo.loop_triangles)
            for v in geo.vertices:
                p=e.matrix_world@v.co
                for i in range(3):lo[i]=min(lo[i],p[i]);hi[i]=max(hi[i],p[i])
        finally:e.to_mesh_clear()
    assert max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=.501 and lo.z>=-.035 and hi.z<=.65,(m.kind,lo,hi)
    return {"kind":m.kind,"category":"deposit-proposal","art_revision":1,"status":"CANDIDATE","triangles":tri,"mesh_objects":len(meshes),"bounds_min":list(lo),"bounds_max":list(hi),"clips":[],"integration_approved":False}
def previews(output):
    scene=bpy.context.scene;scene.render.engine="CYCLES";scene.cycles.device="CPU";scene.cycles.samples=12;scene.cycles.use_denoising=True
    scene.render.threads_mode="FIXED";scene.render.threads=6
    scene.render.image_settings.file_format="PNG";scene.render.image_settings.color_mode="RGBA";scene.render.film_transparent=True
    world=bpy.data.worlds.new("Daylight");scene.world=world;world.use_nodes=True
    bg=world.node_tree.nodes.get("Background");bg.inputs[0].default_value=(.65,.73,.85,1);bg.inputs[1].default_value=.55
    target=Vector((0,0,.23));cam=bpy.data.objects.new("Preview",bpy.data.cameras.new("Lens"));scene.collection.objects.link(cam)
    cam.location=(.8,2.9,5.8);cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler();cam.data.type="ORTHO";cam.data.ortho_scale=1.35;scene.camera=cam
    light=bpy.data.objects.new("Key",bpy.data.lights.new("Key","AREA"));scene.collection.objects.link(light);light.location=(-3,4,6);light.rotation_euler=(target-light.location).to_track_quat("-Z","Y").to_euler();light.data.energy=480;light.data.shape="DISK";light.data.size=4
    output.mkdir(parents=True,exist_ok=True)
    for name,size in [("normal",256),("icon64",64)]:
        scene.render.resolution_x=scene.render.resolution_y=size;scene.render.resolution_percentage=100;scene.render.filepath=str(output/(name+".png"));bpy.ops.render.render(write_still=True)



def main():
    p=argparse.ArgumentParser();p.add_argument("--kind",choices=KINDS,required=True);p.add_argument("--output",type=Path,required=True);a=p.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m=Deposit(a.kind);m.build();measure(m)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(a.output.with_suffix(".blend")))
    compact(m);report=measure(m)
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(a.output),export_format="GLB",export_yup=True,export_apply=True,export_animations=False,export_cameras=False,export_lights=False)
    a.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n");previews(a.output.parent/a.output.stem)
    print("P1_DEPOSIT_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
