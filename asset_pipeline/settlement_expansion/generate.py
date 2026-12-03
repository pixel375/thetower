"""P1 settlement expansion placeholders; provisional footprint and role-specific machines."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb
KINDS=["mission-board","coal-mine","oil-pump","lumber-mill","stone-processing-plant","smelter","manufacturing-plant","oil-refinery","liquid-storage-tank"]
PASSIVE=("mission-board","liquid-storage-tank")
def clips(kind):return ("Idle",) if kind in PASSIVE else ("Idle","Work","Blocked")
class Prototype(Facility):
    def __init__(self,k):
        super().__init__(k);self.root.name="P1_"+k
        for name,color in [("steel","75858B"),("dark","343E43"),("copper","C37C48"),("amber","D5A04E"),("blue","70BDD1"),("red","A75E54"),("cream","DBCCAB")]:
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
    def mission_board(self):
        self.plinth("warehouse")
        for x in (-.27,.27):
            self.box("Board post",(x,-.08,.42),(.09,.12,.58),"wood_dark")
        self.box("Notice board",(0,-.06,.53),(.56,.09,.39),"wood_light",bevel=.025)
        for x,z,w,h in [(-.13,.58,.18,.18),(.12,.57,.19,.21),(0,.41,.16,.08)]:
            self.box("Parchment notice",(x,.001,z),(w,.015,h),"cream",bevel=.008)
        self.roof(0,-.08,.81,.69,.38)
        p=self.pivot("work_control",(0,.16,.73))
        self.box("Mission emblem",(0,0,-.065),(.19,.05,.12),"amber",p,bevel=.015)
        return p,0
    def coal_mine(self):
        self.plinth("quarry")
        self.box("Dark mine adit",(0,-.12,.33),(.42,.22,.39),"dark",bevel=.045)
        self.box("Stone portal lintel",(0,-.05,.56),(.58,.22,.13),"stone",bevel=.025)
        for x in (-.25,.25):
            self.beam("Mine support",(x,.03,.14),(x*.85,-.09,.52),.13,.15,"wood_dark")
        self.roof(0,-.12,.70,.68,.49,"wood_dark")
        for x in (-.10,.10):self.box("Mine rail",(x,.14,.16),(.027,.52,.04),"steel")
        self.box("Coal cart",(0,.27,.27),(.30,.29,.20),"dark",bevel=.024)
        for x,y in [(-.08,.22),(.08,.28),(.01,.34)]:
            self.rock("Coal lump",(x,y,.39),(.07,.06,.065),x*12,"dark")
        return self.motor(.31,-.07,.46,.09),1
    def oil_pump(self):
        self.plinth("warehouse")
        for x in (-.19,.19):
            self.beam("Pump trestle",(x,-.16,.16),(x,0,.63),.09,.11,"metal")
            self.beam("Rear brace",(x,.16,.16),(x,0,.63),.075,.09,"steel")
        p=self.pivot("work_control",(0,0,.68))
        self.box("Walking beam",(0,0,0),(.13,.63,.085),"steel",p,bevel=.02)
        self.box("Horsehead",(0,.28,-.075),(.22,.13,.23),"amber",p,bevel=.028)
        self.cylinder("Wellhead",(0,.27,.23),.105,.18,"dark",sides=12)
        self.pipe((0,.27,.30),(0,.27,.45),.027)
        self.box("Pump drive enclosure",(0,-.29,.23),(.29,.24,.19),"teal",bevel=.025)
        return p,0
    def lumber_mill(self):
        self.plinth("warehouse")
        for x in (-.31,.31):
            for y in (-.29,.12):
                self.box("Mill post",(x,y,.40),(.08,.08,.52),"wood_dark")
        self.roof(0,-.11,.76,.76,.57)
        self.box("Roller bench",(0,.08,.31),(.52,.57,.17),"wood",bevel=.025)
        for y in (-.12,.03,.18,.32):
            self.cylinder("Feed roller",(0,y,.41),.035,.48,"steel",axis=(1,0,0),sides=12)
        p=self.pivot("work_control",(0,.18,.49))
        self.cylinder("Mill saw",(0,0,0),.15,.026,"steel",p,axis=(0,1,0),sides=24,bevel=.002)
        for i in range(8):
            a=i*math.tau/8
            self.box("Saw teeth",(.15*math.cos(a),0,.15*math.sin(a)),(.04,.032,.04),"metal",p,bevel=.003)
        for z in (.18,.23,.28):
            self.box("Output planks",(.31,.28,z),(.20,.28,.045),"wood_light",bevel=.007)
        return p,1
    def stone_processing_plant(self):
        self.plinth("quarry")
        self.box("Crusher body",(0,-.12,.40),(.58,.47,.47),"metal",bevel=.035)
        self.rings("Flared feed hopper",[[(-w,-.12-d,z),(w,-.12-d,z),(w,-.12+d,z),(-w,-.12+d,z)] for z,w,d in [(.59,.20,.14),(.78,.35,.23)]],"stone_edge",smooth=False)
        self.chute((0,.12,.44),(0,.32,.21),.31)
        self.box("Output tray",(0,.28,.17),(.47,.29,.09),"steel")
        for x in (-.13,0,.13):self.rock("Crushed rock",(x,.30,.24),(.06,.05,.04),x*10,"stone")
        return self.motor(.30,.00,.43,.12),1
    def smelter(self):
        self.plinth("warehouse")
        self.cylinder("Furnace body",(0,-.08,.43),.30,.56,"stone",sides=12,bevel=.025)
        self.cylinder("Furnace shoulder",(0,-.08,.73),.25,.12,"metal",sides=12)
        self.cylinder("Chimney",(0,-.15,.91),.10,.30,"dark",sides=12)
        self.box("Hot furnace mouth",(0,.205,.36),(.28,.05,.21),"red",bevel=.028)
        self.box("Glowing core",(0,.238,.36),(.19,.02,.11),"amber",bevel=.012)
        self.box("Casting table",(0,.31,.20),(.35,.23,.10),"metal")
        for x in (-.10,.06):self.box("Casting ingot",(x,.31,.275),(.13,.11,.055),"copper",bevel=.012)
        return self.motor(.32,-.09,.38,.095),1
    def manufacturing_plant(self):
        self.plinth("warehouse")
        self.box("Machine hall",(0,-.16,.42),(.76,.48,.56),"steel",bevel=.035)
        self.box("Sawtooth roof A",(-.19,-.16,.76),(.36,.52,.14),"teal",bevel=.022)
        self.box("Sawtooth roof B",(.19,-.16,.83),(.36,.52,.14),"teal",bevel=.022)
        self.box("Assembly conveyor",(0,.19,.27),(.64,.31,.15),"dark",bevel=.02)
        for x in (-.22,-.07,.08,.23):
            self.cylinder("Assembly roller",(x,.19,.36),.045,.28,"steel",axis=(0,1,0),sides=12)
        p=self.pivot("work_control",(0,.08,.62))
        self.beam("Assembly arm",(0,0,0),(0,.24,-.15),.09,.10,"amber",p)
        self.box("Tool head",(0,.24,-.15),(.14,.12,.12),"dark",p)
        return p,0
    def oil_refinery(self):
        self.plinth("warehouse")
        self.tank(-.22,-.14,.14,.14,.72,"steel")
        self.tank(.21,-.12,.14,.15,.47,"teal")
        self.pipe((-.22,-.14,.86),(-.22,.04,.96))
        self.pipe((-.22,.04,.96),(.21,.04,.96))
        self.pipe((.21,.04,.96),(.21,-.12,.61))
        self.box("Refinery pump house",(0,.24,.28),(.46,.27,.25),"metal",bevel=.026)
        self.pipe((-.22,.04,.30),(-.22,.25,.30),.04,"copper")
        return self.motor(.19,.39,.36,.075),1
    def liquid_storage_tank(self):
        self.plinth("warehouse")
        self.tank(0,-.04,.14,.32,.57,"steel")
        self.cylinder("Rounded tank cap",(0,-.04,.74),.27,.09,"teal",sides=16,bevel=.02)
        self.pipe((.26,.10,.30),(.34,.26,.30),.04)
        p=self.pivot("work_control",(.28,.26,.39))
        self.wheel("Valve indicator",p,.075)
        return p,1
    def build(self):
        p,axis=getattr(self,self.kind.replace("-","_"))()
        self.empty("selection_anchor",(0,0,0),self.root)
        self.empty("entry_anchor",(0,.42,.14),self.root)
        for name in clips(self.kind):
            values={"Idle":[0,.07,0,-.07,0],"Work":[0,1.57,3.14,4.71,math.tau] if axis==1 else [0,.14,0,-.14,0],"Blocked":[.06,.10,.06,.10,.06]}[name]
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
    building=True
    assert max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=(.5 if building else .7) and lo.z>=-.002 and hi.z<=(1.15 if building else 1.5),(m.kind,lo,hi)
    if building:assert abs(lo.z)<.002
    return {"gameplay_id":m.kind,"category":"settlement-proposal","provisional_footprint":True,"integration_approved":False,"art_revision":1,"bounds_min":list(lo),"bounds_max":list(hi),"triangles":tri,"mesh_objects":len(meshes),"clips":list(clips(m.kind)),"status":"CANDIDATE","footprint_tiles":[1,1] if building else None}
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
    print("P1_SETTLEMENT_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
