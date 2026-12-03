"""P3 air enemy placeholders; visual elevation relative to root only."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb
KINDS=["flying-insect","recon-drone","combat-drone","energy-drone","large-flying-creature","armored-aircraft","assault-gunship","experimental-aircraft"]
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
    def wing(self,name,side,span,root_y,tip_y,chord,mat,parent):
        # Tapered swept wing, with real upper/lower surfaces.
        rings=[]
        for x,y,w,h in [(side*.105,root_y,chord,.035),(side*span*.67,(root_y+tip_y)/2,chord*.62,.022),(side*span,tip_y,.035,.008)]:
            rings.append([(x,y-w,-h),(x,y+w,-h),(x,y+w,h),(x,y-w,h)])
        self.rings(name,rings,mat,parent,smooth=False)
    def hull(self,p,mat,width=.19):
        self.rings("Tapered fuselage",[[(w*math.cos(i*math.tau/12),y,.11+h*math.sin(i*math.tau/12)) for i in range(12)] for y,w,h in [(-.33,.075,.075),(-.17,width,.115),(.14,width,.12),(.33,.09,.07),(.39,.035,.035)]],mat,p)
        self.oval("Cockpit canopy",(0,.15,.21),(.12,.14,.075),"blue",p)
    def thruster(self,p,x,y,z,r=.075,axis=(0,1,0)):
        self.cylinder("Engine casing",(x,y,z),r,.19,"steel",p,axis=axis,sides=12,bevel=.014)
        if axis==(0,1,0):self.cylinder("Engine glow",(x,y-.103,z),r*.70,.025,"energy",p,axis=axis,sides=12)
        else:self.cylinder("Lift emitter",(x,y,z-.105),r*.70,.025,"energy",p,axis=axis,sides=12)
    def insect_air(self,p,large):
        self.oval("Abdomen",(0,-.18,0),(.14,.23,.13),"chitin" if not large else "hide",p)
        self.oval("Thorax",(0,.04,.015),(.13,.16,.14),"shell" if not large else "hide",p)
        self.oval("Head",(0,.23,.045),(.115,.11,.11),"chitin" if not large else "hide",p)
        for side in (-1,1):
            self.oval("Eye",(side*.087,.29,.09),(.038,.035,.043),"amber",p)
            for y in (-.10,.10):
                self.limb("Tucked leg",(side*.09,y,-.04),(side*.19,y+.03,-.10),(side*.15,y+.11,-.15),.036,"shell",p)
            if large:
                self.wing("Broad creature wing",side,.60,.015,-.16,.21,"hide",p)
                self.beam("Leading wing strut",(side*.12,.12,.02),(side*.54,-.12,.04),.045,.045,"cream",p)
            else:
                self.wing("Forewing",side,.40,.11,-.025,.12,"ivory",p)
                self.wing("Hindwing",side,.33,-.09,-.20,.10,"cream",p)
        if large:self.beam("Tapered tail",(0,-.30,.015),(0,-.56,-.02),.08,.07,"hide",p)
    def drone(self,p,k):
        if k=="energy-drone":
            self.oval("Suspended luminous core",(0,0,.08),(.15,.15,.18),"energy",p)
            for z,r in [(-.05,.23),(.17,.29)]:self.torus("Magnetic ring",(0,0,z),r,.03,"ivory",p,axis="Z")
            for side in (-1,1):
                self.oval("Floating side pod",(side*.35,0,.06),(.09,.15,.07),"blue",p)
                self.beam("Energy strut",(side*.15,0,.06),(side*.31,0,.06),.045,.045,"steel",p)
        elif k=="recon-drone":
            self.oval("Recon pod",(0,0,.06),(.16,.21,.115),"steel",p)
            self.oval("Forward sensor",(0,.19,.06),(.075,.045,.065),"blue",p)
            for x,y in [(-.25,-.16),(.25,-.16),(-.25,.16),(.25,.16)]:
                self.beam("Rotor arm",(0,0,.04),(x,y,.04),.055,.05,"dark",p)
                self.torus("Rotor guard",(x,y,.08),.10,.02,"steel",p,axis="Z")
                self.box("Rotor blade",(x,y,.08),(.17,.03,.015),"dark",p,bevel=.004)
        else:
            self.hull(p,"dark",.17)
            for side in (-1,1):
                self.wing("Armored drone wing",side,.43,-.03,-.15,.15,"steel",p)
                self.thruster(p,side*.29,-.10,.10)
                self.beam("Sensor lance",(side*.19,.02,.06),(side*.19,.27,.06),.055,.055,"amber",p)
    def aircraft(self,p,k):
        self.hull(p,"ivory" if k=="experimental-aircraft" else "steel",.21 if k=="assault-gunship" else .18)
        for side in (-1,1):
            if k=="armored-aircraft":
                self.wing("Heavy fixed wing",side,.54,-.015,-.14,.17,"dark",p)
                self.thruster(p,side*.28,-.19,.10)
                self.oval("Wing armor",(side*.29,-.04,.16),(.14,.13,.06),"steel",p)
            elif k=="assault-gunship":
                self.wing("Short reinforced wing",side,.44,.02,-.10,.17,"dark",p)
                self.thruster(p,side*.31,-.13,.12,.105)
                self.box("Side payload housing",(side*.25,.10,.05),(.15,.29,.10),"red",p,bevel=.025)
                self.beam("Long nose assembly",(side*.17,.09,.02),(side*.17,.37,.02),.065,.065,"steel",p)
            else:
                self.wing("Swept delta wing",side,.56,.08,-.29,.22,"ivory",p)
                self.wing("Forward stabilizer",side,.29,.24,.17,.10,"steel",p)
                self.thruster(p,side*.15,-.23,.10)
                self.box("Energy channel",(side*.27,-.08,.055),(.16,.04,.025),"blue",p,bevel=.006)
        self.beam("Tail stabilizer",(0,-.25,.19),(0,-.32,.37),.06,.15,"dark",p)
    def build(self):
        k=self.kind
        p=self.pivot("work_control",(0,0,.30))
        if k in ("flying-insect","large-flying-creature"):self.insect_air(p,k=="large-flying-creature")
        elif k in ("recon-drone","combat-drone","energy-drone"):self.drone(p,k)
        else:self.aircraft(p,k)
        self.empty("selection_anchor",(0,0,0),self.root)
        self.empty("effect_anchor",(0,0,.40),self.root)
        # Simple in-place bank; simulation owns travel and flight altitude.
        for name,values in [("Idle",[0,.04,0,-.04,0]),("Move",[0,.12,0,-.12,0])]:
            for frame,value in zip((1,23,46,69,91),values):
                p.rotation_euler[1]=value;p.keyframe_insert(data_path="rotation_euler",index=1,frame=frame)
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
    assert max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=(.5 if building else .7) and lo.z>=-.002 and hi.z<=(1.15 if building else 1.5),(m.kind,lo,hi)
    if building:assert abs(lo.z)<.002
    return {"gameplay_id":m.kind,"category":"enemy-proposal","integration_approved":False,"movement_proposal":"low-air" if m.kind in KINDS[:4] else "high-air","art_revision":1,"bounds_min":list(lo),"bounds_max":list(hi),"triangles":tri,"mesh_objects":len(meshes),"clips":list(clips(m.kind)),"status":"CANDIDATE","footprint_tiles":[1,1] if building else None}
def previews(output):
    scene=bpy.context.scene;scene.render.engine="CYCLES";scene.cycles.device="CPU";scene.cycles.samples=12;scene.cycles.use_denoising=True
    scene.render.threads_mode="FIXED";scene.render.threads=6
    scene.render.image_settings.file_format="PNG";scene.render.image_settings.color_mode="RGBA";scene.render.film_transparent=True
    world=bpy.data.worlds.new("Daylight");scene.world=world;world.use_nodes=True
    bg=world.node_tree.nodes.get("Background");bg.inputs[0].default_value=(.65,.73,.85,1);bg.inputs[1].default_value=.55
    target=Vector((0,0,.43));cam=bpy.data.objects.new("Preview",bpy.data.cameras.new("Lens"));scene.collection.objects.link(cam)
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
    print("P3_AIR_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
