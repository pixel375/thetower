"""P3 boss placeholders, shared ground enemy geometry with distinct boss silhouettes."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb
KINDS=["giant-crawler","armored-beast-alpha","heavy-mechanical-walker","experimental-guardian","colossal-insect","mechanical-behemoth","war-machine","energy-anomaly"]
def clips(kind):return ("Idle","Move")
class Prototype(Facility):
    def __init__(self,k):
        super().__init__(k);self.root.name="P3_"+k
        for name,color in [("steel","75858B"),("dark","343E43"),("copper","C37C48"),("amber","D5A04E"),("brass","B48B50"),("blue","70BDD1"),("red","A75E54"),("cream","DBCCAB"),("ivory","D9D2B9"),("hide","8C694B"),("chitin","617A48"),("shell","4A5350"),("flesh","9C6980"),("energy","8DBCE8")]:
            m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=rgb(color)
            p=m.node_tree.nodes.get("Principled BSDF");p.inputs["Base Color"].default_value=m.diffuse_color;p.inputs["Roughness"].default_value=.66
            self.materials[name]=m
    def oval(self,name,loc,radii,mat,parent=None):
        # Smooth curved silhouette, ring-built rather than block primitives.
        x,y,z=loc;a,b,c=radii
        rings=[]
        for lat in (-1.48,-1.05,-.52,0,.52,1.05,1.48):
            rings.append([(x+a*math.cos(lat)*math.cos(i*math.tau/12),y+b*math.cos(lat)*math.sin(i*math.tau/12),z+c*math.sin(lat)) for i in range(12)])
        return self.rings(name,rings,mat,parent)
    def limb(self,name,a,b,c,width,mat,parent):
        self.beam(name+" upper",a,b,width,width,mat,parent,bevel=.012)
        self.beam(name+" lower",b,c,width*.72,width*.72,mat,parent,bevel=.009)
    def insect(self,k):
        giant=k=="giant-insect";base=.28 if giant else .19
        p=self.pivot("work_control",(0,0,base))
        self.oval("Abdomen",(0,-.18,.02),(.20 if giant else .14,.25,.15),"chitin",p)
        self.oval("Thorax",(0,.06,0),(.14,.16,.12),"shell",p)
        self.oval("Head",(0,.24,.015),(.12,.11,.10),"chitin",p)
        for side in (-1,1):
            self.oval("Compound eye",(side*.085,.30,.06),(.038,.038,.043),"amber",p)
            self.beam("Mandible",(side*.065,.29,-.035),(side*.11,.38,-.045),.045,.045,"shell",p)
            for i,y in enumerate((-.20,-.03,.14)):
                reach=.31 if giant else .25
                self.limb("Jointed insect leg",(side*.09,y,-.02),(side*reach,y+.035,-.035),(side*(reach-.025),y+.09,-base+.055),.052,"shell",p)
            if giant:
                self.oval("Raised shell plate",(side*.10,-.17,.11),(.11,.23,.08),"shell",p)
        return p
    def beast(self,k):
        armored=k=="armored-beast"
        p=self.pivot("work_control",(0,0,.31))
        self.oval("Beast body",(0,-.04,.10),(.19,.30,.19),"hide",p)
        self.oval("Beast neck",(0,.21,.15),(.13,.16,.14),"hide",p)
        self.oval("Beast head",(0,.32,.16),(.14,.14,.11),"hide",p)
        self.oval("Muzzle",(0,.42,.105),(.10,.08,.07),"cream",p)
        for side in (-1,1):
            self.oval("Eye",(side*.10,.38,.19),(.026,.026,.025),"dark",p)
            self.beam("Ear",(side*.09,.27,.22),(side*.15,.25,.32),.07,.045,"hide",p)
            for y in (-.19,.18):
                self.limb("Beast leg",(side*.13,y,.02),(side*.18,y-.05,-.12),(side*.18,y+.03,-.25),.09,"hide",p)
                self.oval("Paw",(side*.18,y+.04,-.24),(.055,.08,.035),"shell",p)
            if armored:
                for y in (-.20,0,.18):self.oval("Protective flank plate",(side*.16,y,.16),(.085,.105,.14),"steel",p)
                self.beam("Horn",(side*.11,.32,.19),(side*.18,.40,.31),.065,.055,"cream",p)
        self.beam("Tail",(0,-.30,.12),(0,-.46,.23),.065,.065,"hide",p)
        return p
    def biped(self,k):
        robot=k in ("combat-robot","advanced-combat-robot");advanced=k=="advanced-combat-robot";runner=k=="runner"
        p=self.pivot("work_control",(0,0,.45))
        mat="steel" if robot else "hide"
        self.oval("Torso",(0,0,.10),(.16 if runner else .21,.12,.22),mat,p)
        self.oval("Head",(0,.025,.40),(.12,.105,.13),"dark" if robot else "cream",p)
        if robot:self.box("Sensor visor",(0,.12,.42),(.17,.035,.06),"blue",p,bevel=.012)
        else:
            for x in (-.045,.045):self.oval("Eye",(x,.12,.42),(.018,.014,.018),"dark",p)
        for side in (-1,1):
            self.limb("Leg",(side*.10,0,-.08),(side*.12,-.04,-.24),(side*.14,.065,-.37),.085 if runner else .11,mat,p)
            self.box("Foot",(side*.14,.095,-.375),(.12,.19,.09),"dark",p,bevel=.02)
            self.limb("Arm",(side*.17,0,.22),(side*.23,.05,.07),(side*.24,.17,.01),.075 if runner else .10,mat,p)
            if robot:self.oval("Shoulder armor",(side*.23,0,.22),(.11,.13,.12),"ivory" if advanced else "shell",p)
        if k=="raider":
            self.box("Raiders chest guard",(0,.10,.13),(.29,.06,.23),"wood_dark",p,bevel=.025)
            self.oval("Side shield",(-.26,.16,.10),(.12,.05,.20),"brass",p)
        if robot:
            self.box("Chest module",(0,.115,.14),(.22,.055,.19),"blue" if advanced else "amber",p,bevel=.024)
            if advanced:
                for x in (-.13,.13):self.beam("Back fin",(x,-.10,.20),(x,-.22,.44),.09,.07,"ivory",p)
        return p
    def walker(self):
        p=self.pivot("work_control",(0,0,.38))
        self.oval("Walker chassis",(0,0,.12),(.23,.25,.16),"steel",p)
        self.box("Walker optic",(0,.23,.15),(.20,.06,.10),"blue",p,bevel=.02)
        for side in (-1,1):
            for y in (-.19,.19):
                self.limb("Mechanical strut",(side*.18,y,0),(side*.33,y,-.14),(side*.30,y+.045,-.30),.095,"dark",p)
                self.box("Walker foot",(side*.30,y+.045,-.31),(.14,.16,.07),"steel",p,bevel=.012)
        return p
    def vehicle(self):
        for side in (-1,1):
            self.box("Track casing",(side*.25,0,.13),(.18,.65,.25),"dark",bevel=.03)
            for y in (-.23,0,.23):self.cylinder("Track wheel",(side*.345,y,.13),.09,.04,"steel",axis=(1,0,0),sides=12)
        self.box("Armored hull",(0,0,.28),(.52,.65,.20),"steel",bevel=.045)
        p=self.pivot("work_control",(0,0,.40))
        self.box("Turret",(0,-.05,.09),(.33,.33,.18),"shell",p,bevel=.035)
        self.beam("Turret barrel",(0,.06,.12),(0,.40,.12),.07,.07,"steel",p)
        return p
    def experimental(self,k):
        p=self.pivot("work_control",(0,0,.39))
        if k=="energy-entity":
            self.oval("Suspended energy core",(0,0,.10),(.16,.16,.23),"energy",p)
            for z,r in ((-.09,.22),(.13,.30),(.32,.19)):self.torus("Containment ring",(0,0,z),r,.032,"steel",p,axis="Z")
            for a in range(3):
                t=a*math.tau/3
                self.oval("Orbiting energy shard",(.31*math.cos(t),.31*math.sin(t),.08),(.055,.055,.12),"blue",p)
        else:
            self.oval("Organic core",(0,0,.10),(.22,.24,.24),"flesh",p)
            self.oval("Central eye",(0,.22,.15),(.10,.055,.10),"energy",p)
            for a in range(5):
                t=a*math.tau/5;dx,dy=math.cos(t),math.sin(t)
                self.limb("Organic tendril",(dx*.15,dy*.15,0),(dx*.31,dy*.31,-.12),(dx*.38,dy*.38,-.31),.085,"flesh",p)
                self.oval("Tendril tip",(dx*.38,dy*.38,-.30),(.065,.065,.04),"shell",p)
            for y in (-.12,.03,.16):self.oval("Back growth",(0,y,.32),(.10,.08,.12),"chitin",p)
        return p
    def build(self):
        k=self.kind
        if k=="giant-crawler":
            p=self.insect("crawler")
            self.oval("Expanded segmented abdomen",(0,-.23,.11),(.21,.26,.18),"chitin",p)
            for y in (-.35,-.20,-.06):
                self.oval("Dorsal crawler ridge",(0,y,.23),(.12,.08,.09),"shell",p)
            for side in (-1,1):
                self.beam("Heavy mandible",(side*.08,.27,.03),(side*.19,.43,.05),.07,.06,"cream",p)
        elif k=="armored-beast-alpha":
            p=self.beast("armored-beast")
            self.oval("Alpha shoulder mantle",(0,.08,.28),(.23,.25,.12),"steel",p)
            for side in (-1,1):
                self.beam("Swept alpha horn",(side*.11,.28,.23),(side*.27,.26,.43),.085,.075,"ivory",p)
        elif k=="heavy-mechanical-walker":
            p=self.walker()
            self.box("Reinforced top armor",(0,-.04,.28),(.47,.42,.17),"shell",p,bevel=.04)
            for side in (-1,1):
                self.cylinder("Shoulder actuator",(side*.24,-.08,.18),.10,.28,"steel",p,axis=(0,1,0),sides=12)
                self.box("Leg armor",(side*.31,.02,-.06),(.16,.31,.20),"steel",p,bevel=.028)
        elif k=="experimental-guardian":
            p=self.experimental("experimental-organism")
            for i in range(5):
                a=i*math.tau/5;dx,dy=math.cos(a),math.sin(a)
                self.oval("Organic armor petal",(dx*.21,dy*.21,.19),(.105,.105,.20),"shell",p)
            self.torus("Guardian containment crown",(0,0,.39),.25,.035,"energy",p,axis="Z")
        elif k=="colossal-insect":
            p=self.insect("giant-insect")
            self.oval("Great armored abdomen",(0,-.22,.13),(.28,.32,.22),"shell",p)
            for side in (-1,1):
                self.oval("Pincer shield",(side*.25,.24,.04),(.12,.20,.09),"chitin",p)
                self.beam("Forward pincer",(side*.24,.32,.05),(side*.16,.49,.08),.09,.07,"cream",p)
                self.beam("Shell horn",(side*.14,-.16,.26),(side*.26,-.22,.43),.075,.065,"shell",p)
        elif k=="mechanical-behemoth":
            p=self.biped("advanced-combat-robot")
            self.oval("Broad armored chest",(0,-.01,.19),(.29,.17,.23),"steel",p)
            for side in (-1,1):
                self.oval("Oversized shoulder shield",(side*.28,0,.27),(.16,.16,.16),"ivory",p)
                self.cylinder("Back power cylinder",(side*.15,-.15,.29),.10,.35,"dark",p,sides=12)
            self.oval("Command core",(0,.16,.19),(.13,.065,.13),"energy",p)
        elif k=="war-machine":
            p=self.vehicle()
            self.box("Command fortress armor",(0,-.10,.21),(.43,.40,.24),"steel",p,bevel=.045)
            for side in (-1,1):
                self.box("Side armor module",(side*.28,-.06,.10),(.17,.41,.20),"shell",p,bevel=.03)
                self.cylinder("Heavy weapon housing",(side*.18,.14,.22),.075,.32,"steel",p,axis=(0,1,0),sides=12)
            self.oval("Central command sensor",(0,.12,.34),(.13,.08,.065),"blue",p)
        else:
            p=self.experimental("energy-entity")
            self.oval("Anomaly outer core",(0,0,.12),(.21,.21,.28),"energy",p)
            self.torus("Outer anomaly halo",(0,0,.20),.41,.032,"ivory",p,axis="Z")
            for i in range(6):
                a=i*math.tau/6
                self.oval("Detached anomaly fragment",(.42*math.cos(a),.42*math.sin(a),.18+.06*math.sin(a*2)),(.055,.055,.13),"blue",p)
        # Uniform visual scale, not a collision or gameplay rule.
        scale=1.35 if k in KINDS[:4] else 1.75
        self.root.scale=(scale,)*3
        self.empty("selection_anchor",(0,0,0),self.root)
        self.empty("effect_anchor",(0,0,.70),self.root)
        axis=2 if k in ("war-machine","energy-anomaly") else 0
        for name,values in [("Idle",[0,.035,0,-.035,0]),("Move",[0,.075,0,-.075,0])]:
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
    building=False
    assert max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=1.20 and lo.z>=-.004 and hi.z<=2.0,(m.kind,lo,hi)
    if building:assert abs(lo.z)<.002
    return {"gameplay_id":m.kind,"category":"enemy-proposal","integration_approved":False,"boss_proposal":"mini" if m.kind in KINDS[:4] else "final","visual_scale":1.35 if m.kind in KINDS[:4] else 1.75,"art_revision":1,"bounds_min":list(lo),"bounds_max":list(hi),"triangles":tri,"mesh_objects":len(meshes),"clips":list(clips(m.kind)),"status":"CANDIDATE","footprint_tiles":[1,1] if building else None}
def previews(output):
    scene=bpy.context.scene;scene.render.engine="CYCLES";scene.cycles.device="CPU";scene.cycles.samples=12;scene.cycles.use_denoising=True
    scene.render.threads_mode="FIXED";scene.render.threads=6
    scene.render.image_settings.file_format="PNG";scene.render.image_settings.color_mode="RGBA";scene.render.film_transparent=True
    world=bpy.data.worlds.new("Daylight");scene.world=world;world.use_nodes=True
    bg=world.node_tree.nodes.get("Background");bg.inputs[0].default_value=(.65,.73,.85,1);bg.inputs[1].default_value=.55
    target=Vector((0,0,.72));cam=bpy.data.objects.new("Preview",bpy.data.cameras.new("Lens"));scene.collection.objects.link(cam)
    cam.location=(.8,2.9,5.8);cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler();cam.data.type="ORTHO";cam.data.ortho_scale=2.8;scene.camera=cam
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
    print("P3_BOSS_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
