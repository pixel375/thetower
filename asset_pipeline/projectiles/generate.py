"""P5 stylized game projectile props, presentation only."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb

KINDS=["arrow","cannonball","bullet","sniper-round","rocket","missile","mortar-shell","electrical-arc","laser-beam","railgun-projectile","poison-projectile","freezing-projectile","road-spikes","mechanical-trap"]
class Projectile(Facility):
    def __init__(self,kind):
        super().__init__(kind);self.root.name="P5_"+kind
        for key,color,roughness in [("steel","75858B",.58),("dark","343E43",.75),("gold","D8AA51",.39),("ivory","D9D2B9",.70),("red","C87658",.65),("blue","81D6E4",.42),("energy","D4F4FF",.38),("poison","87BD64",.48),("ice","B3DBEF",.42)]:
            m=bpy.data.materials.new(key);m.use_nodes=True;m.diffuse_color=rgb(color)
            p=m.node_tree.nodes.get("Principled BSDF");p.inputs["Base Color"].default_value=m.diffuse_color;p.inputs["Roughness"].default_value=roughness
            self.materials[key]=m
    def profile(self,name,sections,mat,sides=12):
        # Flight direction is Blender +Y (Godot -Z), center pivot at the origin.
        return self.rings(name,[[(r*math.cos(i*math.tau/sides),y,r*math.sin(i*math.tau/sides)+.13) for i in range(sides)] for y,r in sections],mat,smooth=False)
    def orb(self,name,r,mat,x=0,y=0,z=.15):
        return self.rings(name,[[(x+r*math.cos(t)*math.cos(i*math.tau/12),y+r*math.cos(t)*math.sin(i*math.tau/12),z+r*math.sin(t)) for i in range(12)] for t in (-1.48,-1.05,-.52,0,.52,1.05,1.48)],mat)
    def arrow(self):
        self.cylinder("Wood shaft",(0,0,.13),.024,.65,"wood_light",axis=(0,1,0),sides=10)
        self.profile("Stylized arrow tip",[(.24,.047),(.31,.071),(.44,.004)],"steel",4)
        for x in (-.05,.05):
            self.box("Fletching",(x,-.29,.13),(.07,.18,.027),"ivory",bevel=.006)
    def cannonball(self):
        self.orb("Round cannonball",.135,"dark")
        self.torus("Broad cast rim",(0,0,.15),.126,.01,"steel",axis="Z")
    def bullet(self):
        self.profile("Short rounded slug",[(-.16,.075),(-.12,.084),(.06,.084),(.15,.048),(.19,.008)],"gold")
    def sniper_round(self):
        self.profile("Long narrow slug",[(-.30,.053),(-.24,.058),(.14,.058),(.29,.024),(.37,.005)],"steel")
        self.profile("Colored band",[(-.24,.060),(-.18,.060)],"gold")
    def rocket(self):
        self.profile("Rounded rocket body",[(-.31,.075),(-.25,.10),(.18,.10),(.29,.055),(.36,.006)],"red")
        self.profile("Bright nose band",[(.08,.102),(.15,.102)],"ivory")
        for x in (-.11,.11):
            self.box("Stylized tail fin",(x,-.24,.13),(.095,.17,.045),"steel",bevel=.012)
    def missile(self):
        self.profile("Tapered missile body",[(-.34,.06),(-.26,.075),(.23,.075),(.37,.004)],"ivory")
        for x in (-.10,.10):
            self.box("Swept fin",(x,-.22,.13),(.12,.20,.025),"dark",bevel=.009)
        self.profile("Blue guidance band",[(.12,.077),(.20,.077)],"blue")
    def mortar_shell(self):
        self.profile("Rounded shell silhouette",[(-.25,.045),(-.18,.085),(-.08,.12),(.13,.115),(.26,.045),(.30,.004)],"steel")
        self.profile("Amber marking",[(-.04,.122),(.035,.122)],"gold")
    def electrical_arc(self):
        pts=[(-.03,-.43,.14),(.08,-.24,.19),(-.07,-.09,.11),(.09,.08,.20),(-.06,.24,.10),(.02,.43,.15)]
        for a,b in zip(pts,pts[1:]):self.beam("Zigzag arc",a,b,.045,.038,"blue",bevel=.005)
        for a,b in [(pts[2],(-.19,.025,.17)),(pts[4],(.14,.32,.19))]:self.beam("Arc branch",a,b,.022,.025,"energy",bevel=.003)
    def laser_beam(self):
        self.cylinder("Beam core",(0,0,.13),.035,.88,"energy",axis=(0,1,0),sides=12)
        self.cylinder("Beam surround",(0,0,.13),.052,.80,"red",axis=(0,1,0),sides=12)
        # Protruding bright endpoints; runtime controls beam length.
        self.orb("Beam end",.052,"energy",y=.425,z=.13)
    def railgun_projectile(self):
        self.profile("Long energy bolt",[(-.37,.025),(-.24,.055),(.21,.055),(.38,.003)],"energy",6)
        for x in (-.075,.075):self.beam("Energy streak",(x,-.39,.13),(x*.4,.20,.13),.026,.025,"blue",bevel=.004)
    def poison_projectile(self):
        self.orb("Toxic glob",.13,"poison")
        self.orb("Secondary droplet",.047,"poison",x=.10,y=-.16,z=.09)
        self.orb("Highlight bubble",.038,"ivory",x=-.045,y=.04,z=.24)
    def freezing_projectile(self):
        self.profile("Ice shard",[(-.30,.02),(-.08,.13),(.10,.11),(.36,.004)],"ice",6)
        for x in (-.10,.10):self.beam("Ice splinter",(x,-.18,.13),(x*.6,.17,.17),.045,.045,"blue")
    def road_spikes(self):
        self.box("Low road strip",(0,0,.026),(.72,.22,.052),"dark",bevel=.012)
        for x in (-.27,-.09,.09,.27):
            self.rings("Game spike",[[(x+r*math.cos(i*math.tau/6),r*math.sin(i*math.tau/6),z) for i in range(6)] for z,r in [(.05,.052),(.20,.003)]],"steel",smooth=False)
    def mechanical_trap(self):
        self.cylinder("Trap platform",(0,0,.04),.26,.08,"dark",sides=12)
        self.torus("Raised rim",(0,0,.093),.21,.033,"steel",axis="Z")
        self.cylinder("Pressure plate",(0,0,.09),.13,.045,"gold",sides=12)
        for x in (-.17,.17):self.box("Trap housing",(x,0,.13),(.11,.21,.16),"steel",bevel=.016)
    def build(self):
        getattr(self,self.kind.replace("-","_"))()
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
    return {"kind":m.kind,"category":"projectile-proposal","visual_only":True,"forward_axis":"-Z in Godot","art_revision":1,"status":"CANDIDATE","triangles":tri,"mesh_objects":len(meshes),"bounds_min":list(lo),"bounds_max":list(hi),"clips":[],"integration_approved":False}
def previews(output):
    scene=bpy.context.scene;scene.render.engine="CYCLES";scene.cycles.device="CPU";scene.cycles.samples=12;scene.cycles.use_denoising=True
    scene.render.threads_mode="FIXED";scene.render.threads=6
    scene.render.image_settings.file_format="PNG";scene.render.image_settings.color_mode="RGBA";scene.render.film_transparent=True
    world=bpy.data.worlds.new("Daylight");scene.world=world;world.use_nodes=True
    bg=world.node_tree.nodes.get("Background");bg.inputs[0].default_value=(.65,.73,.85,1);bg.inputs[1].default_value=.55
    target=Vector((0,0,.13));cam=bpy.data.objects.new("Preview",bpy.data.cameras.new("Lens"));scene.collection.objects.link(cam)
    cam.location=(.8,2.9,5.8);cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler();cam.data.type="ORTHO";cam.data.ortho_scale=1.35;scene.camera=cam
    light=bpy.data.objects.new("Key",bpy.data.lights.new("Key","AREA"));scene.collection.objects.link(light);light.location=(-3,4,6);light.rotation_euler=(target-light.location).to_track_quat("-Z","Y").to_euler();light.data.energy=480;light.data.shape="DISK";light.data.size=4
    output.mkdir(parents=True,exist_ok=True)
    for name,size in [("normal",256),("icon64",64)]:
        scene.render.resolution_x=scene.render.resolution_y=size;scene.render.resolution_percentage=100;scene.render.filepath=str(output/(name+".png"));bpy.ops.render.render(write_still=True)



def main():
    p=argparse.ArgumentParser();p.add_argument("--kind",choices=KINDS,required=True);p.add_argument("--output",type=Path,required=True);a=p.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m=Projectile(a.kind);m.build();measure(m)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(a.output.with_suffix(".blend")))
    compact(m);report=measure(m)
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(a.output),export_format="GLB",export_yup=True,export_apply=True,export_animations=False,export_cameras=False,export_lights=False)
    a.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n");previews(a.output.parent/a.output.stem)
    print("P5_PROJECTILE_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
