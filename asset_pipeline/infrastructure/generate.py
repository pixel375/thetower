"""P4 infrastructure and settlement entity prototypes; no transport simulation."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb
KINDS=["paved-road","bridge","conveyor-belt","worker-housing","mech-workshop","drone-command","worker","mech-vehicle","settlement-drone"]
STATIC=("paved-road","bridge")
UNITS=tuple(KINDS[-3:])
def clips(kind):return () if kind in STATIC else ("Idle","Move") if kind in UNITS else ("Idle",) if kind=="worker-housing" else ("Idle","Work","Blocked")
class Prototype(Facility):
    def __init__(self,k):
        super().__init__(k);self.root.name="P4_"+k
        for name,color in [("steel","75858B"),("dark","343E43"),("copper","C37C48"),("amber","D5A04E"),("blue","70BDD1"),("red","A75E54"),("cream","DBCCAB"),("ivory","D9D2B9"),("brass","B48B50"),("panel","3A648A"),("energy","81D6E4")]:
            m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=rgb(color)
            p=m.node_tree.nodes.get("Principled BSDF");p.inputs["Base Color"].default_value=m.diffuse_color;p.inputs["Roughness"].default_value=.66
            self.materials[name]=m
    def wheel(self,name,pivot,r=.10):
        self.torus(name+" rim",(0,0,0),r,.018,"steel",pivot)
        for a in (0,math.pi/2,math.pi,3*math.pi/2):
            self.beam(name+" spoke",(0,0,0),(r*math.cos(a),0,r*math.sin(a)),.022,.023,"wood_light",pivot,bevel=.004)
        self.cylinder(name+" hub",(0,0,0),.035,.05,"dark",pivot,axis=(0,1,0),sides=12)
    def roof(self,x,y,z,width,depth,mat="teal"):
        for side in (-1,1):
            roof=self.box("Sloped roof panel",(x+side*width*.24,y,z),(width*.55,depth,.07),mat,bevel=.018)
            roof.rotation_euler.y=side*.40
    def motor(self,x,y,z,r=.10):
        p=self.pivot("work_control",(x,y,z))
        self.wheel("Drive wheel",p,r)
        return p
    def pipe(self,a,b,r=.035,mat="steel"):
        a,b=Vector(a),Vector(b)
        self.cylinder("Pipe",(a+b)/2,r,(b-a).length,mat,axis=b-a,sides=12,bevel=.004)
    def tank(self,x,y,z,r,h,mat):
        self.cylinder("Rounded vessel",(x,y,z+h/2),r,h,mat,sides=16,bevel=.025)
        for dz in (.04,h-.04):
            self.torus("Vessel band",(x,y,z+dz),r,.018,"dark",axis="Z")
    def chute(self,a,b,width=.18):
        self.beam("Sloped transfer chute",a,b,width,.08,"steel",bevel=.01)
    def oval(self,name,loc,radii,mat,parent=None):
        x,y,z=loc;a,b,c=radii
        return self.rings(name,[[(x+a*math.cos(t)*math.cos(i*math.tau/12),y+b*math.cos(t)*math.sin(i*math.tau/12),z+c*math.sin(t)) for i in range(12)] for t in (-1.48,-1.05,-.52,0,.52,1.05,1.48)],mat,parent)
    def paved_road(self):
        self.box("Road bed",(0,0,.025),(.72,1.0,.05),"stone",bevel=0)
        self.box("Paved surface",(0,0,.06),(.62,1.0,.025),"dark",bevel=0)
        for x in (-.33,.33):
            self.box("Road edge",(x,0,.073),(.06,1.0,.036),"stone_edge",bevel=0)
        for y in (-.25,.25):
            self.box("Centre marking",(0,y,.074),(.026,.24,.004),"cream",bevel=0)
        return None,0
    def bridge(self):
        self.box("Bridge deck",(0,0,.21),(.72,1.0,.10),"wood_dark",bevel=.008)
        for i in range(10):
            self.box("Deck plank",(0,-.45+i*.1,.276),(.68,.095,.032),"wood_light",bevel=.004)
        for x in (-.32,.32):
            for y in (-.42,0,.42):
                self.box("Railing post",(x,y,.37),(.055,.055,.23),"wood_dark",bevel=.005)
            self.box("Continuous rail",(x,0,.48),(.055,.98,.055),"wood",bevel=.005)
            for y in (-.35,.35):
                self.box("Stone abutment",(x*.8,y,.08),(.18,.23,.16),"stone",bevel=.012)
        return None,0
    def conveyor_belt(self):
        self.box("Conveyor frame",(0,0,.16),(.48,.96,.18),"steel",bevel=.018)
        for x in (-.24,.24):
            self.box("Side guide",(x,0,.29),(.06,.98,.15),"teal",bevel=.012)
        for x in (-.17,.17):
            for y in (-.32,.32):self.box("Conveyor foot",(x,y,.045),(.12,.12,.09),"dark",bevel=.006)
        for i in range(8):
            self.cylinder("Belt roller",(0,-.42+i*.12,.28),.04,.43,"dark",axis=(1,0,0),sides=12,bevel=.002)
        p=self.pivot("work_control",(0,0,.325))
        # Marker represents moving cargo on the belt, not item transport logic.
        self.box("Sample cargo",(0,0,.065),(.20,.18,.13),"wood_light",p,bevel=.012)
        return p,2
    def worker_housing(self):
        self.plinth("warehouse")
        self.box("Housing walls",(0,-.08,.38),(.68,.54,.48),"wood_light",bevel=.025)
        self.roof(0,-.08,.70,.78,.67)
        self.box("Front door",(0,.204,.32),(.16,.03,.28),"wood_dark",bevel=.015)
        for x in (-.22,.22):
            self.box("House window",(x,.204,.45),(.13,.035,.13),"panel",bevel=.012)
            self.box("Window sill",(x,.224,.38),(.17,.045,.025),"wood_dark",bevel=.004)
        self.box("Chimney",(.24,-.20,.78),(.13,.14,.26),"clay",bevel=.012)
        p=self.pivot("work_control",(0,.30,.55))
        self.box("Hanging house sign",(0,0,-.07),(.14,.04,.13),"amber",p,bevel=.012)
        return p,0
    def mech_workshop(self):
        self.plinth("warehouse")
        self.box("Service bay back",(0,-.28,.43),(.70,.18,.58),"steel",bevel=.025)
        for x in (-.32,.32):
            self.box("Service bay pier",(x,-.01,.42),(.13,.43,.57),"metal",bevel=.018)
        self.box("Wide service roof",(0,-.08,.78),(.80,.66,.12),"teal",bevel=.025)
        self.box("Service platform",(0,.14,.19),(.49,.45,.09),"dark",bevel=.012)
        p=self.pivot("work_control",(.22,.03,.65))
        self.beam("Service hoist arm",(0,0,0),(-.30,.12,-.08),.075,.075,"amber",p)
        self.cylinder("Hoist head",(-.30,.12,-.13),.055,.11,"steel",p,sides=12)
        return p,0
    def drone_command(self):
        self.plinth("warehouse")
        self.box("Control building",(0,-.16,.39),(.66,.46,.49),"steel",bevel=.03)
        self.box("Control glazing",(0,.078,.47),(.49,.035,.17),"panel",bevel=.015)
        self.cylinder("Landing pad",(0,.22,.20),.20,.09,"dark",sides=16)
        self.torus("Pad marking",(0,.22,.255),.14,.012,"cream",axis="Z")
        p=self.pivot("work_control",(0,-.16,.72))
        self.cylinder("Antenna base",(0,0,.065),.065,.13,"steel",p,sides=12)
        self.box("Directional antenna",(0,0,.16),(.30,.06,.11),"ivory",p,bevel=.02)
        return p,2
    def worker(self):
        # Small noncombat settlement worker; no job/assignment rules.
        p=self.pivot("work_control",(0,0,.36))
        self.oval("Work coat",(0,0,.10),(.14,.105,.19),"teal",p)
        self.oval("Head",(0,.02,.34),(.105,.095,.11),"cream",p)
        self.oval("Safety cap",(0,.02,.42),(.12,.11,.055),"amber",p)
        for side in (-1,1):
            self.beam("Trouser leg",(side*.07,0,-.03),(side*.09,.03,-.28),.085,.08,"dark",p)
            self.box("Boot",(side*.09,.07,-.295),(.11,.17,.09),"dark",p,bevel=.014)
            self.beam("Coat sleeve",(side*.12,0,.21),(side*.18,.12,.02),.075,.075,"teal",p)
            self.oval("Hand",(side*.18,.13,.015),(.045,.04,.045),"cream",p)
        self.box("Tool pouch",(.15,-.06,.025),(.085,.11,.13),"wood_dark",p,bevel=.013)
        return p,0
    def mech_vehicle(self):
        for x in (-.25,.25):
            self.box("Utility track",(x,0,.13),(.18,.62,.25),"dark",bevel=.025)
            for y in (-.21,0,.21):self.cylinder("Track wheel",(x*1.35,y,.13),.085,.035,"steel",axis=(1,0,0),sides=12)
        self.box("Utility chassis",(0,0,.28),(.53,.61,.23),"amber",bevel=.035)
        self.box("Cab",(0,-.12,.46),(.31,.30,.22),"steel",bevel=.025)
        self.box("Cab window",(0,.038,.49),(.24,.03,.12),"panel",bevel=.009)
        p=self.pivot("work_control",(0,.10,.39))
        for x in (-.13,.13):
            self.beam("Lifting arm",(x,0,0),(x,.25,-.10),.07,.07,"steel",p)
            self.beam("Fork tine",(x,.25,-.10),(x,.37,-.10),.045,.045,"dark",p)
        return p,0
    def settlement_drone(self):
        p=self.pivot("work_control",(0,0,.32))
        self.oval("Utility drone body",(0,0,.025),(.15,.19,.115),"ivory",p)
        self.oval("Navigation sensor",(0,.17,.045),(.065,.05,.065),"blue",p)
        for x,y in ((-.24,-.16),(.24,-.16),(-.24,.16),(.24,.16)):
            self.beam("Rotor arm",(0,0,.04),(x,y,.04),.05,.05,"steel",p)
            self.torus("Rotor guard",(x,y,.07),.095,.018,"teal",p,axis="Z")
            self.box("Rotor",(x,y,.07),(.16,.025,.014),"dark",p,bevel=.003)
        self.box("Cargo cradle",(0,0,-.12),(.23,.26,.13),"amber",p,bevel=.018)
        return p,1
    def build(self):
        p,axis=getattr(self,self.kind.replace("-","_"))()
        self.empty("selection_anchor",(0,0,0),self.root)
        self.empty("entry_anchor" if self.kind not in UNITS else "effect_anchor",(0,0,.45) if self.kind in UNITS else (0,.42,.14),self.root)
        if self.kind in STATIC:return
        for name in clips(self.kind):
            if self.kind=="conveyor-belt" and name=="Work":
                for frame,v in zip((1,23,46,69,91),(0,.21,0,-.21,0)):
                    p.location.y=v;p.keyframe_insert(data_path="location",index=1,frame=frame)
            else:
                values={"Idle":[0,.05,0,-.05,0],"Work":[0,1.57,3.14,4.71,math.tau] if axis in (1,2) else [0,.14,0,-.14,0],"Blocked":[.06,.10,.06,.10,.06],"Move":[0,.07,0,-.07,0]}[name]
                for frame,value in zip((1,23,46,69,91),values):
                    p.rotation_euler[axis]=value;p.keyframe_insert(data_path="rotation_euler",index=axis,frame=frame)
            act=p.animation_data.action;act.name=self.kind+"_"+name;p.animation_data.action=None
            track=p.animation_data.nla_tracks.new();track.name=name;strip=track.strips.new(name,1,act);strip.extrapolation="NOTHING";track.mute=True
        self.choose_clip("Idle")
def measure(m):
    scene=bpy.context.scene;lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);tri=0
    meshes=[o for o in scene.objects if o.type=="MESH"]
    for clip in (clips(m.kind) or (None,)):
        if clip:m.choose_clip(clip)
        for frame in range(1,92,10):
            scene.frame_set(frame);deps=bpy.context.evaluated_depsgraph_get()
            for obj in meshes:
                e=obj.evaluated_get(deps);geo=e.to_mesh()
                try:
                    if frame==1 and clip in ("Idle",None):geo.calc_loop_triangles();tri+=len(geo.loop_triangles)
                    for v in geo.vertices:
                        p=e.matrix_world@v.co
                        for i in range(3):lo[i]=min(lo[i],p[i]);hi[i]=max(hi[i],p[i])
                finally:e.to_mesh_clear()
    if clips(m.kind):m.choose_clip("Idle")
    unit=m.kind in UNITS
    assert max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=(.55 if unit else .501) and lo.z>=-.002 and hi.z<=1.35,(m.kind,lo,hi)
    if not unit:assert abs(lo.z)<.002
    return {"gameplay_id":m.kind,"category":"settlement-entity-proposal" if unit else "infrastructure-proposal" if m.kind in KINDS[:3] else "settlement-proposal","provisional_footprint":True,"integration_approved":False,"art_revision":1,"bounds_min":list(lo),"bounds_max":list(hi),"triangles":tri,"mesh_objects":len(meshes),"clips":list(clips(m.kind)),"status":"CANDIDATE","footprint_tiles":None if unit else [1,1]}
def previews(output,hq):
    scene=bpy.context.scene;scene.render.engine="CYCLES";scene.cycles.device="CPU";scene.cycles.samples=12;scene.cycles.use_denoising=True
    scene.render.threads_mode="FIXED";scene.render.threads=6
    scene.render.image_settings.file_format="PNG";scene.render.image_settings.color_mode="RGBA";scene.render.film_transparent=True
    world=bpy.data.worlds.new("Daylight");scene.world=world;world.use_nodes=True
    bg=world.node_tree.nodes.get("Background");bg.inputs[0].default_value=(.65,.73,.85,1);bg.inputs[1].default_value=.55
    target=Vector((0,0,1.25 if hq else .64));cam=bpy.data.objects.new("Preview",bpy.data.cameras.new("Lens"));scene.collection.objects.link(cam)
    cam.location=(.8,2.9,5.8);cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler();cam.data.type="ORTHO";cam.data.ortho_scale=3.5 if hq else 1.85;scene.camera=cam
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
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(a.output),export_format="GLB",export_yup=True,export_apply=True,export_animations=bool(clips(m.kind)),export_animation_mode="NLA_TRACKS",export_cameras=False,export_lights=False)
    if clips(m.kind):m.choose_clip("Idle")
    a.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n");previews(a.output.parent/a.output.stem,False)
    print("P4_INFRASTRUCTURE_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
