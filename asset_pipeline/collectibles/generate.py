"""P5 collectibles: static neutral-rarity visual prototypes, no reward mechanics."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb

KINDS=["commander-chest","mod-chest","commander-mod","buried-commander-chest","buried-mod-chest","coin","gem","key","xp"]
class Collectible(Facility):
    def __init__(self,kind):
        super().__init__(kind);self.root.name="P5_"+kind
        for key,color,roughness in [("steel","75858B",.58),("dark","343E43",.75),("gold","D8AA51",.39),("gold_light","F3CE80",.43),("gem","5EB9CC",.36),("gem_light","A9E5ED",.42),("ivory","D9D2B9",.70),("rarity_accent","8B96A0",.65),("earth_dark","756348",.91)]:
            m=bpy.data.materials.new(key);m.use_nodes=True;m.diffuse_color=rgb(color)
            p=m.node_tree.nodes.get("Principled BSDF");p.inputs["Base Color"].default_value=m.diffuse_color;p.inputs["Roughness"].default_value=roughness
            self.materials[key]=m
    def chest(self,mod=False,buried=False):
        w,d,h=(.44,.44,.40) if mod else (.68,.40,.30)
        z=.025 if not buried else -.075
        # Closed chest, visible lid seam, structural bands and lock. Neutral accent slot
        # reserved for game-side rarity tint; no rarity definitions invented.
        self.box("Chest shell",(0,0,z+h*.45),(w,d,h*.90),"wood_dark" if not mod else "dark",bevel=.035)
        self.box("Lid",(0,0,z+h*.98),(w+.025,d+.025,h*.23),"rarity_accent",bevel=.029)
        for x in (-w*.36,w*.36):
            self.box("Front reinforcing band",(x,d*.5+.008,z+h*.48),(.056,.025,h*.86),"steel",bevel=.005)
            self.box("Lid reinforcing band",(x,0,z+h*1.105),(.056,d+.028,.023),"steel",bevel=.004)
        self.box("Lock plate",(0,d*.5+.029,z+h*.73),(.13,.035,.12),"gold",bevel=.014)
        self.box("Lock slot",(0,d*.5+.050,z+h*.73),(.024,.008,.048),"dark",bevel=.003)
        if mod:
            self.box("Module emblem",(0,0,z+h*1.12),(.12,.12,.018),"gold_light",bevel=.009)
        if buried:
            # Earth surrounds lower half without concealing the collectible identity.
            for i,(x,y,a,b,c) in enumerate([(-w*.44,-.17,.14,.12,.095),(w*.43,.18,.13,.12,.085),(0,-.25,.18,.09,.065)]):
                self.rock("Buried earth bank",(x,y,c),(a,b,c),i+2,"earth_dark")
    def commander_chest(self):self.chest()
    def mod_chest(self):self.chest(True)
    def buried_commander_chest(self):self.chest(False,True)
    def buried_mod_chest(self):self.chest(True,True)
    def commander_mod(self):
        self.rings("Hexagonal module housing",[[(r*math.cos(i*math.tau/6),r*math.sin(i*math.tau/6),z) for i in range(6)] for z,r in [(0,.20),(.05,.25),(.17,.25),(.22,.20)]],"dark",smooth=False)
        self.cylinder("Rarity insert",(0,0,.23),.15,.055,"rarity_accent",sides=6,bevel=.012)
        for i in range(6):
            a=i*math.tau/6
            self.box("Contact pad",(.205*math.cos(a),.205*math.sin(a),.18),(.045,.045,.025),"gold",bevel=.005)
        self.box("Central module symbol",(0,0,.268),(.105,.105,.025),"ivory",bevel=.008)
    def coin(self):
        self.cylinder("Coin blank",(0,0,.055),.25,.11,"gold",sides=32,bevel=.014)
        self.torus("Coin rim",(0,0,.117),.20,.014,"gold_light",axis="Z")
        self.box("Coin mark",(0,0,.125),(.055,.24,.025),"gold_light",bevel=.012)
    def gem(self):
        self.rings("Faceted gem",[[(r*math.cos(i*math.tau/8),r*math.sin(i*math.tau/8),z) for i in range(8)] for z,r in [(0,.075),(.15,.25),(.28,.23),(.37,.13)]],"gem",smooth=False)
        self.cylinder("Gem table",(0,0,.373),.13,.012,"gem_light",sides=8,bevel=0)
    def key(self):
        self.torus("Key bow",(0,-.19,.062),.14,.045,"gold",axis="Z")
        self.box("Key stem",(0,.065,.06),(.09,.40,.12),"gold",bevel=.017)
        self.box("Key tooth",(.10,.21,.06),(.15,.08,.12),"gold_light",bevel=.01)
        self.box("Key tooth",(.075,.09,.06),(.10,.065,.12),"gold_light",bevel=.01)
    def xp(self):
        self.rings("Progress token",[[(r*(1 if i%2==0 else .52)*math.cos(i*math.tau/10+math.pi/2),r*(1 if i%2==0 else .52)*math.sin(i*math.tau/10+math.pi/2),z) for i in range(10)] for z,r in [(0,.23),(.035,.28),(.13,.28),(.17,.23)]],"gold_light",smooth=False)
        self.cylinder("Progress inset",(0,0,.18),.105,.035,"gem",sides=12)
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
    assert max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=.501 and lo.z>=(-.08 if m.kind.startswith("buried-") else -.002) and hi.z<=.65,(m.kind,lo,hi)
    return {"kind":m.kind,"category":"collectible-proposal","rarity_tint_slot":"rarity_accent" if "chest" in m.kind or m.kind=="commander-mod" else None,"art_revision":1,"status":"CANDIDATE","triangles":tri,"mesh_objects":len(meshes),"bounds_min":list(lo),"bounds_max":list(hi),"clips":[],"integration_approved":False}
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
    m=Collectible(a.kind);m.build();measure(m)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(a.output.with_suffix(".blend")))
    compact(m);report=measure(m)
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(a.output),export_format="GLB",export_yup=True,export_apply=True,export_animations=False,export_cameras=False,export_lights=False)
    a.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n");previews(a.output.parent/a.output.stem)
    print("P5_COLLECTIBLE_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
