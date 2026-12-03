"""P4 headquarters eras and power plant prototypes; not gameplay contracts."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb
KINDS=["hq-t2","hq-t3","hq-t4","basic-generator","oil-power-plant","solar-panel-station","wind-turbine","hydroelectric-power-plant","fusion-reactor"]
PASSIVE=tuple(KINDS[:3])
def clips(kind):return ("Idle",) if kind in PASSIVE else ("Idle","Work","Blocked")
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
    def hq_t2(self):
        self.plinth("hq")
        # Industrial brick civic hall, stepped masonry gable and tall clock/vent tower.
        self.box("Industrial central hall",(0,-.06,.37),(.72,.60,.47),"clay",bevel=.035)
        self.box("Stone cornice",(0,-.06,.62),(.77,.65,.075),"stone_edge",bevel=.018)
        self.roof(0,-.06,.71,.79,.64,"wood_dark")
        self.box("Square clock tower",(-.21,-.19,.85),(.25,.25,.47),"clay",bevel=.022)
        self.box("Tower cornice",(-.21,-.19,1.09),(.30,.30,.075),"stone_edge")
        self.roof(-.21,-.19,1.16,.30,.30,"teal")
        self.box("Main entrance",(0,.25,.32),(.22,.045,.33),"dark",bevel=.02)
        for x in (-.24,.24):
            self.box("Tall factory glazing",(x,.25,.43),(.14,.035,.25),"blue",bevel=.012)
            self.box("Glazing transom",(x,.275,.43),(.15,.015,.025),"metal",bevel=.003)
        self.cylinder("Clock dial",(-.21,-.055,.94),.075,.025,"cream",axis=(0,1,0),sides=24)
        p=self.pivot("work_control",(-.21,-.035,.94))
        self.beam("Clock hand",(0,0,0),(0,0,.055),.012,.012,"dark",p,bevel=.002)
        self.root.scale=(2,)*3
        return p,1
    def hq_t3(self):
        self.plinth("hq")
        # Modern mechanized headquarters with broad wings and central glazed tower.
        self.box("Concrete podium",(0,-.015,.25),(.80,.76,.23),"stone",bevel=.035)
        for x in (-.25,.25):
            self.box("Command wing",(x,-.05,.50),(.30,.54,.34),"steel",bevel=.035)
            self.box("Wing roof",(x,-.05,.69),(.33,.58,.08),"dark",bevel=.018)
            self.box("Ribbon glazing",(x,.23,.52),(.24,.025,.15),"panel",bevel=.010)
        self.box("Central administration tower",(0,-.10,.79),(.34,.40,.79),"ivory",bevel=.04)
        self.box("Central glass facade",(0,.109,.84),(.24,.03,.57),"panel",bevel=.015)
        for z in (.64,.82,1.00):self.box("Facade floor band",(0,.131,z),(.25,.018,.025),"steel",bevel=.004)
        self.box("Entrance canopy",(0,.27,.40),(.35,.26,.065),"teal",bevel=.018)
        self.cylinder("Antenna mast",(0,-.11,1.28),.025,.20,"steel",sides=12)
        p=self.pivot("work_control",(0,-.11,1.31))
        self.box("Rotating radar panel",(0,0,.045),(.25,.045,.095),"steel",p,bevel=.014)
        self.root.scale=(2,)*3
        return p,2
    def hq_t4(self):
        self.plinth("hq")
        # Futuristic circular command complex, tapered core and integrated fins.
        self.cylinder("Circular command podium",(0,0,.24),.43,.22,"dark",sides=24,bevel=.02)
        self.rings("Tapered central command structure",[[(r*math.cos(i*math.tau/16),r*math.sin(i*math.tau/16),z) for i in range(16)] for z,r in [(.34,.34),(.48,.39),(.75,.27),(.97,.18),(1.10,.24)]],"ivory")
        for i in range(4):
            a=i*math.pi/2;dx,dy=math.cos(a),math.sin(a)
            self.beam("Swept buttress",(dx*.35,dy*.35,.34),(dx*.16,dy*.16,.94),.12,.12,"steel")
        self.torus("Command level energy band",(0,0,.48),.36,.022,"energy",axis="Z")
        self.box("Front entry",(0,.34,.32),(.21,.12,.24),"dark",bevel=.025)
        p=self.pivot("work_control",(0,0,1.10))
        self.cylinder("Rotating crown",(0,0,.06),.22,.12,"panel",p,sides=16,bevel=.012)
        self.box("Crown signal arm",(0,0,.15),(.32,.055,.06),"energy",p,bevel=.012)
        self.root.scale=(2,)*3
        return p,2
    def basic_generator(self):
        self.plinth("warehouse")
        self.box("Fuel fired generator",(0,-.10,.36),(.60,.48,.42),"steel",bevel=.035)
        self.box("Firebox",(0,.15,.31),(.24,.04,.18),"dark",bevel=.024)
        self.box("Firebox glow",(0,.179,.31),(.15,.02,.10),"amber",bevel=.012)
        self.cylinder("Exhaust stack",(-.20,-.18,.70),.075,.38,"dark",sides=12)
        self.box("Coal hopper",(.24,.22,.25),(.24,.27,.18),"shell" if "shell" in self.materials else "dark",bevel=.025)
        for x,y in ((.19,.19),(.28,.27),(.22,.32)):self.rock("Fuel lump",(x,y,.37),(.06,.05,.05),x*9,"dark")
        return self.motor(-.23,.17,.38,.11),1
    def oil_power_plant(self):
        self.plinth("warehouse")
        self.tank(-.24,-.12,.14,.13,.54,"steel")
        self.box("Turbine hall",(.12,-.06,.37),(.48,.55,.43),"teal",bevel=.035)
        self.cylinder("Exhaust stack",(.24,-.24,.73),.085,.39,"dark",sides=12)
        self.pipe((-.24,-.12,.68),(-.24,.12,.68),.032,"copper")
        self.pipe((-.24,.12,.68),(.12,.12,.68),.032,"copper")
        self.pipe((.12,.12,.68),(.12,.12,.58),.032,"copper")
        return self.motor(.11,.245,.38,.115),1
    def solar_panel_station(self):
        self.plinth("warehouse")
        self.box("Inverter cabinet",(0,-.23,.27),(.24,.20,.24),"steel",bevel=.022)
        self.cylinder("Tracking pedestal",(0,.04,.32),.09,.34,"dark",sides=12)
        p=self.pivot("work_control",(0,.04,.56))
        self.box("Panel frame",(0,0,0),(.74,.55,.055),"steel",p,bevel=.018)
        for x in (-.27,-.09,.09,.27):
            for y in (-.17,0,.17):self.box("Photovoltaic cell",(x,y,.035),(.16,.15,.018),"panel",p,bevel=.004)
        return p,0
    def wind_turbine(self):
        self.plinth("warehouse")
        self.rings("Tapered turbine mast",[[(r*math.cos(i*math.tau/16),r*math.sin(i*math.tau/16),z) for i in range(16)] for z,r in [(.14,.13),(.28,.10),(.68,.065),(.91,.05)]],"ivory")
        self.box("Nacelle",(0,-.045,.92),(.18,.22,.13),"steel",bevel=.026)
        p=self.pivot("work_control",(0,.09,.92))
        self.cylinder("Rotor hub",(0,0,0),.073,.075,"ivory",p,axis=(0,1,0),sides=16)
        for i in range(3):
            a=i*math.tau/3;dx,dz=math.cos(a),math.sin(a)
            self.beam("Rotor blade",(dx*.06,0,dz*.06),(dx*.32,0,dz*.32),.072,.035,"ivory",p,bevel=.009)
        return p,1
    def hydroelectric_power_plant(self):
        self.plinth("warehouse")
        self.box("Concrete dam body",(0,-.12,.34),(.78,.43,.42),"stone",bevel=.025)
        self.box("Water inlet strip",(0,.23,.14),(.64,.32,.035),"panel",bevel=.008)
        for x in (-.26,.26):self.box("Sluice sidewall",(x,.21,.23),(.11,.38,.20),"stone_edge",bevel=.014)
        self.box("Turbine enclosure",(0,-.13,.64),(.42,.35,.22),"teal",bevel=.025)
        p=self.pivot("work_control",(0,.115,.31))
        self.wheel("Hydro runner",p,.15)
        return p,1
    def fusion_reactor(self):
        self.plinth("warehouse")
        self.cylinder("Reactor pedestal",(0,0,.28),.32,.29,"dark",sides=16,bevel=.02)
        self.cylinder("Reactor chamber",(0,0,.57),.22,.37,"ivory",sides=16,bevel=.025)
        for a in range(6):
            t=a*math.tau/6;dx,dy=math.cos(t),math.sin(t)
            self.beam("Containment support",(dx*.29,dy*.29,.38),(dx*.20,dy*.20,.78),.06,.06,"steel")
        p=self.pivot("work_control",(0,0,.70))
        self.torus("Energy containment ring",(0,0,0),.27,.032,"energy",p,axis="Z")
        self.box("Ring signal module",(0,.26,0),(.12,.07,.075),"brass",p,bevel=.012)
        self.cylinder("Central reactor core",(0,0,.80),.13,.19,"energy",sides=12,bevel=.014)
        return p,2
    def build(self):
        p,axis=getattr(self,self.kind.replace("-","_"))()
        self.empty("selection_anchor",(0,0,0),self.root)
        self.empty("entry_anchor",(0,.42,.14),self.root)
        for name in clips(self.kind):
            values={"Idle":[0,.07,0,-.07,0],"Work":[0,1.57,3.14,4.71,math.tau] if axis in (1,2) else [0,.14,0,-.14,0],"Blocked":[.06,.10,.06,.10,.06]}[name]
            for frame,value in zip((1,23,46,69,91),values):
                p.rotation_euler[axis]=value;p.keyframe_insert(data_path="rotation_euler",index=axis,frame=frame)
            act=p.animation_data.action;act.name=self.kind+"_"+name;p.animation_data.action=None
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
    hq=m.kind.startswith("hq-")
    assert max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=(1.0 if hq else .5) and lo.z>=-.002 and hi.z<=(2.90 if hq else 1.35),(m.kind,lo,hi)
    assert abs(lo.z)<.002
    return {"gameplay_id":m.kind,"category":"settlement-proposal","provisional_footprint":True,"integration_approved":False,"art_revision":1,"bounds_min":list(lo),"bounds_max":list(hi),"triangles":tri,"mesh_objects":len(meshes),"clips":list(clips(m.kind)),"status":"CANDIDATE","footprint_tiles":[2,2] if hq else [1,1]}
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
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(a.output),export_format="GLB",export_yup=True,export_apply=True,export_animations=True,export_animation_mode="NLA_TRACKS",export_cameras=False,export_lights=False)
    m.choose_clip("Idle");a.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n");previews(a.output.parent/a.output.stem,m.kind.startswith("hq-"))
    print("P4_CIVILIZATION_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
