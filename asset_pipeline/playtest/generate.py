"""P0 settlement and enemy prototypes; reusable mechanisms and chassis."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb
BUILDINGS=("copper-mine","iron-mine","crafted-warehouse","workshop")
ENEMIES=("guard","mini-guardian","final-guardian","winged-scout","swift-flier")
KINDS=BUILDINGS+ENEMIES
def clips(kind):
    return ("Idle","Work","Blocked") if kind in ("copper-mine","iron-mine","workshop") else ("Idle",) if kind=="crafted-warehouse" else ("Idle","Move")
class Prototype(Facility):
    def __init__(self,k):
        super().__init__(k);self.root.name="P0_"+k
        for name,color in [("steel","75858B"),("dark","343E43"),("copper","C37C48"),("amber","D5A04E"),("blue","70BDD1"),("red","A75E54"),("cream","DBCCAB")]:
            m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=rgb(color)
            p=m.node_tree.nodes.get("Principled BSDF");p.inputs["Base Color"].default_value=m.diffuse_color;p.inputs["Roughness"].default_value=.66
            self.materials[name]=m
    def wheel(self,name,pivot,r=.10):
        self.torus(name+" rim",(0,0,0),r,.018,"steel",pivot)
        for a in (0,math.pi/2,math.pi,3*math.pi/2):
            self.beam(name+" spoke",(0,0,0),(r*math.cos(a),0,r*math.sin(a)),.022,.023,"wood_light",pivot,bevel=.004)
        self.cylinder(name+" hub",(0,0,0),.035,.05,"dark",pivot,axis=(0,1,0),sides=12)
    def mine(self,iron):
        self.plinth("quarry")
        self.box("Rock lined shaft",(0,-.05,.18),(.50,.52,.09),"stone_edge",bevel=.025)
        self.box("Dark shaft opening",(0,-.05,.235),(.28,.32,.04),"dark")
        if iron:
            # Stout enclosed headframe, inclined ore skip and steel gear.
            for x in (-.30,.30):
                self.beam("Inclined headframe",(x,.19,.16),(x*.60,-.16,.79),.10,.11,"metal")
                self.beam("Rear headframe",(x,-.30,.16),(x*.60,-.16,.79),.09,.09,"wood_dark")
            self.box("Headframe crown",(0,-.16,.80),(.48,.26,.13),"metal",bevel=.024)
            pivot=self.pivot("work_control",(0,-.01,.71));self.wheel("Iron hoist",pivot,.12)
            self.box("Ore skip",(.28,.24,.26),(.25,.25,.21),"steel",bevel=.025)
            self.rock("Iron ore",(.28,.24,.38),(.08,.07,.06),1,"stone")
        else:
            # Open timber headframe, copper drum and prominent bucket.
            for x in (-.30,.30):
                self.beam("Timber trestle",(x,.14,.16),(x*.6,-.10,.76),.11,.10,"wood_dark")
                self.beam("Brace",(x,-.30,.16),(x*.6,-.10,.76),.08,.09,"wood")
            self.box("Copper canopy",(0,-.10,.80),(.55,.36,.12),"copper",bevel=.025)
            pivot=self.pivot("work_control",(0,.10,.58));self.wheel("Copper winch",pivot,.14)
            self.cylinder("Copper ore bucket",(0,.19,.32),.12,.19,"copper",sides=12)
            self.rock("Copper ore",(.28,.26,.19),(.10,.07,.065),2,"copper")
        return pivot
    def workshop(self):
        self.plinth("warehouse")
        for x in (-.32,.32):
            self.beam("Workshop post",(x,-.26,.14),(x,-.26,.64),.09,.09,"wood_dark")
            self.beam("Front post",(x,.25,.14),(x,.25,.64),.08,.08,"wood")
        self.box("Workshop back wall",(0,-.27,.40),(.63,.10,.51),"wood_light",bevel=.025)
        for side in (-1,1):
            roof=self.box("Broad roof wing",(side*.19,-.02,.725),(.44,.74,.075),"teal",bevel=.018)
            roof.rotation_euler.y=side*.505
        self.box("Saw bench",(0,.10,.33),(.55,.41,.17),"wood_dark",bevel=.024)
        pivot=self.pivot("work_control",(0,.13,.43))
        self.cylinder("Circular saw",(0,0,0),.145,.025,"steel",pivot,axis=(0,1,0),sides=24,bevel=.002)
        for i in range(8):
            a=i*math.tau/8
            self.box("Saw tooth",(.148*math.cos(a),0,.148*math.sin(a)),(.042,.035,.045),"metal",pivot,bevel=.004)
        for i in range(3):self.box("Cut timber",(-.27,.21,.20+.06*i),(.16,.34,.05),"wood_light",bevel=.007)
        return pivot
    def storage(self):
        self.plinth("warehouse")
        self.box("Finished materials hall",(0,-.12,.40),(.72,.51,.51),"wood_light",bevel=.035)
        for side in (-1,1):
            roof=self.box("Sloping warehouse roof",(side*.20,-.05,.73),(.46,.78,.09),"teal",bevel=.025)
            roof.rotation_euler.y=side*.54
        self.box("Open loading door",(0,.15,.39),(.33,.04,.37),"wood_dark",bevel=.025)
        for x in (-.25,.25):
            self.box("Processed pallet",(x,.27,.19),(.24,.24,.09),"wood_dark",bevel=.012)
            for i in range(3):self.box("Stacked processed plank",(x,.27,.25+.044*i),(.22,.20,.04),"wood_light",bevel=.007)
        pivot=self.pivot("work_control",(0,.20,.64))
        self.box("Loading sign",(0,0,-.05),(.18,.045,.12),"teal",pivot,bevel=.012)
        return pivot
    def enemy(self):
        k=self.kind
        if k in ("winged-scout","swift-flier"):
            # Different air chassis: wide wings versus swept high-air craft.
            self.box("Aircraft fuselage",(0,0,.26),(.28,.48,.29),"steel" if k=="swift-flier" else "dark",bevel=.045)
            self.box("Sensor canopy",(0,.16,.34),(.20,.16,.10),"blue",bevel=.025)
            pivot=self.pivot("work_control",(0,0,.30))
            for sign in (-1,1):
                tip=.43 if k=="winged-scout" else .33
                self.rings("Shaped wing",[[ (sign*x,y,z) for y,z in [(-.12,-.025),(.16,-.025),(.16,.025),(-.12,.025)]] for x in (.12,tip)],"amber" if k=="winged-scout" else "red",pivot,smooth=False)
                self.cylinder("Engine nacelle",(sign*.19,-.13,.22),.07,.25,"metal",axis=(0,1,0),sides=12)
            return pivot
        # Guard and guardians share chassis and articulation, different silhouette/mass.
        size={"guard":.82,"mini-guardian":1.0,"final-guardian":1.15}[k]
        self.root.scale=(size,)*3
        for x in (-.30,.30):
            self.box("Track housing",(x,0,.15),(.25,.72,.28),"dark",bevel=.035)
            for y in (-.23,0,.23):
                self.cylinder("Road wheel",(x*1.28,y,.15),.12,.065,"steel",axis=(1,0,0),sides=12)
        self.box("Rounded armored chassis",(0,0,.38),(.63,.70,.32),"metal",bevel=.045)
        pivot=self.pivot("work_control",(0,0,.61))
        self.box("Armored sensor turret",(0,-.02,.04),(.46,.43,.23),"amber" if k=="guard" else "red",pivot,bevel=.045)
        self.box("Front sensor",(0,.22,.07),(.27,.06,.10),"blue",pivot,bevel=.02)
        if k!="guard":
            for x in (-.29,.29):self.box("Guardian shoulder armor",(x,-.04,.12),(.21,.40,.30),"steel",pivot,bevel=.045)
        if k=="final-guardian":
            self.cylinder("Heavy energy core",(0,-.10,.28),.17,.18,"blue",pivot,sides=12)
            self.torus("Core containment ring",(0,-.10,.37),.18,.025,"dark",pivot,axis="Z")
        return pivot
    def build(self):
        k=self.kind
        p=self.mine(k=="iron-mine") if k.endswith("-mine") else self.workshop() if k=="workshop" else self.storage() if k=="crafted-warehouse" else self.enemy()
        self.empty("selection_anchor",(0,0,0),self.root)
        if k in BUILDINGS:self.empty("entry_anchor",(0,.42,.14),self.root)
        else:self.empty("effect_anchor",(0,0,.85 if k not in ("winged-scout","swift-flier") else .45),self.root)
        axis=1 if k in ("copper-mine","iron-mine","workshop") else 0
        for name in clips(k):
            values={"Idle":[0,.07,0,-.07,0],"Work":[0,1.57,3.14,4.71,math.tau],"Blocked":[.18,.22,.18,.22,.18],"Move":[0,.20,0,-.20,0]}[name]
            for frame,value in zip((1,23,46,69,91),values):
                p.rotation_euler[axis]=value;p.keyframe_insert(data_path="rotation_euler",index=axis,frame=frame)
            act=p.animation_data.action;act.name=k+"_"+name;p.animation_data.action=None
            track=p.animation_data.nla_tracks.new();track.name=name;strip=track.strips.new(name,1,act);strip.extrapolation="NOTHING";track.mute=True
        self.choose_clip("Idle")
def measure(m):
    scene=bpy.context.scene;lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);tri=0
    meshes=[o for o in scene.objects if o.type=="MESH"]
    for clip in clips(m.kind):
        m.choose_clip(clip)
        for frame in range(1,92,10):
            scene.frame_set(frame);deps=bpy.context.evaluated_depsgraph_get()
            for obj in meshes:
                e=obj.evaluated_get(deps);geo=e.to_mesh()
                try:
                    if frame==1 and clip=="Idle":geo.calc_loop_triangles();tri+=len(geo.loop_triangles)
                    for v in geo.vertices:
                        p=e.matrix_world@v.co
                        for i in range(3):lo[i]=min(lo[i],p[i]);hi[i]=max(hi[i],p[i])
                finally:e.to_mesh_clear()
    m.choose_clip("Idle")
    building=m.kind in BUILDINGS
    assert max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=(.5 if building else .7) and lo.z>=-.002 and hi.z<=(1.15 if building else 1.5),(m.kind,lo,hi)
    if building:assert abs(lo.z)<.002
    return {"gameplay_id":m.kind,"category":"settlement" if building else "enemy","art_revision":1,"bounds_min":list(lo),"bounds_max":list(hi),"triangles":tri,"mesh_objects":len(meshes),"clips":list(clips(m.kind)),"status":"CANDIDATE","footprint_tiles":[1,1] if building else None}
def previews(output):
    scene=bpy.context.scene;scene.render.engine="CYCLES";scene.cycles.device="CPU";scene.cycles.samples=12;scene.cycles.use_denoising=True
    scene.render.threads_mode="FIXED";scene.render.threads=6
    scene.render.image_settings.file_format="PNG";scene.render.image_settings.color_mode="RGBA";scene.render.film_transparent=True
    world=bpy.data.worlds.new("Daylight");scene.world=world;world.use_nodes=True
    bg=world.node_tree.nodes.get("Background");bg.inputs[0].default_value=(.65,.73,.85,1);bg.inputs[1].default_value=.55
    target=Vector((0,0,.64));cam=bpy.data.objects.new("Preview",bpy.data.cameras.new("Lens"));scene.collection.objects.link(cam)
    cam.location=(.8,2.9,5.8);cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler();cam.data.type="ORTHO";cam.data.ortho_scale=1.85;scene.camera=cam
    light=bpy.data.objects.new("Key",bpy.data.lights.new("Key","AREA"));scene.collection.objects.link(light);light.location=(-3,4,6);light.rotation_euler=(target-light.location).to_track_quat("-Z","Y").to_euler();light.data.energy=480;light.data.shape="DISK";light.data.size=4
    output.mkdir(parents=True,exist_ok=True)
    for name,size in [("normal",256),("icon64",64)]:
        scene.render.resolution_x=scene.render.resolution_y=size;scene.render.resolution_percentage=100;scene.render.filepath=str(output/(name+".png"));bpy.ops.render.render(write_still=True)


def main():
    p=argparse.ArgumentParser();p.add_argument("--kind",choices=KINDS,required=True);p.add_argument("--output",type=Path,required=True);a=p.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene;scene.render.fps=30;scene.frame_start=1;scene.frame_end=91
    m=Prototype(a.kind);m.build();measure(m)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(a.output.with_suffix(".blend")))
    compact(m);report=measure(m)
    for o in m.controls:
        for t in o.animation_data.nla_tracks:t.mute=False
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(a.output),export_format="GLB",export_yup=True,export_apply=True,export_animations=True,export_animation_mode="NLA_TRACKS",export_cameras=False,export_lights=False)
    m.choose_clip("Idle");a.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n");previews(a.output.parent/a.output.stem)
    print("P0_WORLD_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
