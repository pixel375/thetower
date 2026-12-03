"""P2 V0.2 tower placeholders. Proposed names, no gameplay assignments."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb
KINDS=["cannon-tower","mortar-tower","battle-ship","gun-tower","flamethrower-tower","rocket-tower","machine-gun","poison-tower","sniper-tower","laser-tower","tesla-tower","railgun-tower","freezing-tower","booster-tower","road-defense-tower","coin-farm"]

class Combat(Facility):
    def __init__(self,kind):
        super().__init__(kind)
        self.root.name="P2_"+kind
        for key,color in [("steel","667E84"),("brass","B48B50"),("dark","394649"),("blue","75C7DE"),("fire","E88842"),("poison","8EC960"),("ivory","D9D2B9"),("red","AB5850")]:
            m=bpy.data.materials.new(key);m.use_nodes=True;m.diffuse_color=rgb(color)
            bs=m.node_tree.nodes.get("Principled BSDF")
            bs.inputs["Base Color"].default_value=m.diffuse_color
            bs.inputs["Roughness"].default_value=.62
            self.materials[key]=m
    def base(self,material="stone",height=.48):
        self.cylinder("Grounded rounded foot",(0,0,.08),.45,.16,"stone",sides=16,bevel=0)
        self.cylinder("Base shoulder",(0,0,.18),.39,.10,"stone_edge",sides=16)
        self.cylinder("Support body",(0,0,(height+.21)/2),.24,height-.21,material,sides=12)
        self.cylinder("Traverse bearing",(0,0,height),.29,.10,"dark",sides=16)
        return self.pivot("aim_pivot",(0,0,height+.07))
    def barrel(self,parent,x=0,z=.11,radius=.045,length=.30):
        self.cylinder("Barrel",(x,.20,z),radius,length,"steel",parent,axis=(0,1,0),sides=12)
        self.cylinder("Muzzle collar",(x,.20+length/2,z),radius*1.4,.05,"dark",parent,axis=(0,1,0),sides=12)
    def platform(self,k):
        if k=="battle-ship":
            # Rounded hull, deck and bridge rather than a land foundation.
            self.rings("Ship hull",[[ (w*math.cos(i*math.tau/16),d*math.sin(i*math.tau/16),z) for i in range(16)] for z,w,d in [(0,.15,.35),(.06,.22,.46),(.18,.27,.49),(.23,.25,.46)]],"dark")
            self.box("Ship deck",(0,0,.25),(.40,.65,.06),"wood_light",bevel=.035)
            self.box("Bridge",(0,-.22,.38),(.26,.22,.22),"ivory",bevel=.035)
            self.box("Bridge windows",(0,-.10,.42),(.21,.025,.08),"blue",bevel=.012)
            self.cylinder("Deck bearing",(0,.05,.31),.17,.10,"steel",sides=16)
            return self.pivot("aim_pivot",(0,.05,.37))
        # Four different platform silhouettes; not tier/upgrade assignments.
        if k in ("cannon-tower","mortar-tower","freezing-tower"):
            self.cylinder("Masonry foot",(0,0,.075),.43,.15,"stone",sides=12,bevel=0)
            self.cylinder("Tapered bastion",(0,0,.26),.33,.25,"stone_edge",sides=8)
            self.cylinder("Wooden deck",(0,0,.41),.35,.10,"wood_dark",sides=12)
            return self.pivot("aim_pivot",(0,0,.49))
        if k in ("laser-tower","tesla-tower","railgun-tower","coin-farm"):
            self.cylinder("Advanced octagonal foot",(0,0,.07),.43,.14,"dark",sides=8,bevel=0)
            self.rings("Tapered metal housing",[[(r*math.cos(i*math.tau/8),r*math.sin(i*math.tau/8),z) for i in range(8)] for z,r in [(.14,.35),(.29,.28),(.43,.23),(.50,.29)]],"steel",smooth=False)
            self.torus("Energy trim",(0,0,.44),.25,.022,"blue",axis="Z")
            return self.pivot("aim_pivot",(0,0,.53))
        if k in ("booster-tower","road-defense-tower"):
            self.box("Low rectangular foundation",(0,0,.065),(.78,.78,.13),"stone",bevel=0)
            self.box("Service housing",(0,0,.25),(.62,.58,.24),"teal",bevel=.045)
            return self.pivot("aim_pivot",(0,0,.40))
        return self.base("teal",.48 if k!="sniper-tower" else .64)
    def tube(self,p,a,b,r,mat="steel"):
        a,b=Vector(a),Vector(b)
        self.cylinder("Weapon tube",(a+b)/2,r,(b-a).length,mat,p,axis=b-a,sides=16,bevel=.008)
        direction=(b-a).normalized()
        self.cylinder("End collar",b-direction*.02,r*1.25,.045,"dark",p,axis=direction,sides=16,bevel=.005)
    def build(self):
        k=self.kind;aim=self.platform(k);slide=self.pivot("recoil_slide",(0,0,0),aim);muzzle=(0,.34,.16)
        if k in ("cannon-tower","battle-ship"):
            self.box("Heavy gun carriage",(0,-.04,.12),(.30,.29,.20),"wood_dark" if k=="cannon-tower" else "steel",slide,bevel=.035)
            for x in (-.15,.15):self.cylinder("Carriage trunnion",(x,0,.15),.09,.07,"brass",slide,axis=(1,0,0))
            self.tube(slide,(0,-.16,.18),(0,.34,.24),.085 if k=="cannon-tower" else .055)
            muzzle=(0,.36,.24)
        elif k=="mortar-tower":
            self.box("Mortar bed",(0,0,.07),(.37,.35,.13),"wood_dark",slide,bevel=.025)
            self.tube(slide,(0,-.12,.09),(0,.12,.46),.12)
            for x in (-.17,.17):self.beam("Mortar brace",(x,-.13,.05),(x*.45,.03,.29),.07,.08,"metal",slide)
            muzzle=(0,.13,.49)
        elif k=="gun-tower":
            self.box("Enclosed gun turret",(0,-.08,.13),(.39,.33,.24),"teal",slide,bevel=.044)
            self.tube(slide,(0,.02,.15),(0,.34,.15),.05)
        elif k=="flamethrower-tower":
            self.box("Heat shielding",(0,-.07,.13),(.30,.36,.25),"red",slide,bevel=.03)
            for x in (-.19,.19):
                self.cylinder("Fuel bottle",(x,-.06,.19),.085,.34,"fire",slide,sides=16,bevel=.02)
                self.torus("Fuel bottle band",(x,-.06,.20),.085,.012,"dark",slide,axis="Z")
            self.tube(slide,(0,.02,.14),(0,.32,.14),.075,"metal")
        elif k=="rocket-tower":
            self.box("Launcher cradle",(0,-.06,.12),(.40,.32,.19),"dark",slide,bevel=.025)
            for x in (-.12,.12):
                for z in (.16,.30):self.tube(slide,(x,-.15,z),(x,.28,z+.11),.052)
            muzzle=(.12,.30,.41)
        elif k=="machine-gun":
            self.box("Rotary receiver",(0,-.10,.15),(.33,.34,.27),"steel",slide,bevel=.03)
            for i in range(6):
                a=i*math.tau/6;x=.072*math.cos(a);z=.16+.072*math.sin(a)
                self.tube(slide,(x,.01,z),(x,.35,z),.021)
            self.cylinder("Rotary barrel shroud",(0,.20,.16),.10,.08,"dark",slide,axis=(0,1,0),sides=16)
            muzzle=(0,.37,.16)
        elif k=="poison-tower":
            self.cylinder("Chemical vessel",(0,-.10,.23),.18,.39,"poison",slide,sides=16,bevel=.022)
            self.cylinder("Chemical vessel lid",(0,-.10,.44),.15,.06,"dark",slide)
            self.box("Pump casing",(0,.10,.12),(.26,.22,.20),"teal",slide,bevel=.025)
            self.tube(slide,(0,.06,.17),(0,.34,.17),.055)
        elif k=="sniper-tower":
            self.box("Long rifle receiver",(0,-.15,.12),(.21,.38,.18),"dark",slide,bevel=.025)
            self.tube(slide,(0,-.04,.14),(0,.43,.14),.028)
            self.cylinder("Optic",(0,-.11,.25),.042,.22,"steel",slide,axis=(0,1,0),sides=12)
            muzzle=(0,.45,.14)
        elif k=="laser-tower":
            self.rings("Tapered laser head",[[ (w*math.cos(i*math.tau/12),y,h*math.sin(i*math.tau/12)+.16) for i in range(12)] for y,w,h in [(-.22,.17,.14),(-.05,.20,.15),(.24,.12,.10)]],"ivory",slide)
            self.cylinder("Emitter lens",(0,.27,.16),.095,.045,"blue",slide,axis=(0,1,0),sides=16)
            muzzle=(0,.30,.16)
        elif k=="tesla-tower":
            self.cylinder("Coil stem",(0,0,.23),.08,.42,"steel",slide,sides=12)
            for z in (.12,.20,.28,.36):self.torus("Coil winding",(0,0,z),.145,.025,"brass",slide,axis="Z")
            self.rings("Discharge globe",[[(r*math.cos(i*math.tau/12),r*math.sin(i*math.tau/12),z) for i in range(12)] for z,r in [(.34,.035),(.38,.10),(.47,.13),(.56,.10),(.60,.035)]],"blue",slide)
            muzzle=(0,0,.60)
        elif k=="railgun-tower":
            self.box("Electromagnetic receiver",(0,-.12,.17),(.33,.33,.26),"steel",slide,bevel=.03)
            for x in (-.085,.085):
                self.box("Long electromagnetic rail",(x,.13,.20),(.075,.56,.10),"dark",slide,bevel=.012)
                self.box("Rail energy channel",(x,.13,.258),(.035,.47,.025),"blue",slide,bevel=.004)
            muzzle=(0,.43,.20)
        elif k=="freezing-tower":
            self.cylinder("Cold chamber",(0,0,.17),.20,.32,"ivory",slide,sides=12)
            self.rings("Faceted ice core",[[(r*math.cos(i*math.tau/6),r*math.sin(i*math.tau/6),z) for i in range(6)] for z,r in [(.22,.10),(.33,.18),(.48,.10),(.59,.012)]],"blue",slide,smooth=False)
            for i in range(3):
                a=i*math.tau/3;self.beam("Cooling fin",(.15*math.cos(a),.15*math.sin(a),.12),(.28*math.cos(a),.28*math.sin(a),.33),.07,.085,"steel",slide)
            muzzle=(0,0,.59)
        elif k=="booster-tower":
            self.cylinder("Amplifier mast",(0,0,.21),.085,.39,"steel",slide)
            self.torus("Broad amplifier ring",(0,0,.40),.28,.035,"brass",slide,axis="Z")
            self.cylinder("Amplifier core",(0,0,.40),.11,.14,"blue",slide,sides=12)
            muzzle=(0,0,.48)
        elif k=="road-defense-tower":
            self.box("Trap magazine",(0,-.08,.12),(.48,.33,.24),"dark",slide,bevel=.025)
            self.box("Deployment ramp",(0,.20,.03),(.36,.35,.07),"steel",slide,bevel=.016)
            for x in (-.11,0,.11):
                self.cylinder("Stored spike",(x,.17,.11),.032,.12,"steel",slide,sides=6)
                self.rings("Spike tip",[[(x+r*math.cos(i*math.tau/6),.17+r*math.sin(i*math.tau/6),z) for i in range(6)] for z,r in [(.17,.032),(.25,.002)]],"ivory",slide)
            muzzle=(0,.38,.04)
        elif k=="coin-farm":
            self.box("Coin vault",(0,-.07,.15),(.46,.38,.27),"ivory",slide,bevel=.035)
            self.cylinder("Vault door",(0,.14,.16),.15,.055,"brass",slide,axis=(0,1,0),sides=16)
            for x in (-.20,.20):
                for i in range(4):self.cylinder("Coin stack",(x,.18,.035+i*.028),.065,.025,"brass",slide,sides=16,bevel=.004)
            muzzle=(0,.18,.28)
        self.empty("muzzle_01",muzzle,slide)
        self.empty("selection_anchor",(0,0,0),self.root)
        # Separate actual idle and recoil NLA clips. No simulation events.
        for name,frames in [("Idle",[(1,0,0),(23,0,.018),(46,0,0),(69,0,-.018),(91,0,0)]),("Attack",[(1,0,0),(4,-.055,0),(10,-.018,0),(25,0,0)])]:
            for frame,shift,tilt in frames:
                slide.location=(0,shift,0);slide.rotation_euler=(tilt,0,0)
                slide.keyframe_insert(data_path="location",frame=frame)
                slide.keyframe_insert(data_path="rotation_euler",frame=frame)
            act=slide.animation_data.action;act.name=self.kind+"_"+name
            slide.animation_data.action=None
            track=slide.animation_data.nla_tracks.new();track.name=name
            strip=track.strips.new(name,1,act);strip.extrapolation="NOTHING";track.mute=True
        slide.animation_data.nla_tracks[0].mute=False
        bpy.context.scene.frame_set(1)
        return aim,slide

def measure(model,aim):
    scene=bpy.context.scene
    lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);radius=0.;tri=0
    meshes=[o for o in scene.objects if o.type=="MESH"]
    for track in model.controls[-1].animation_data.nla_tracks:
        for t in model.controls[-1].animation_data.nla_tracks:t.mute=t!=track
        for frame in range(1,92 if track.name=="Idle" else 26,3):
            scene.frame_set(frame)
            deps=bpy.context.evaluated_depsgraph_get()
            for obj in meshes:
                e=obj.evaluated_get(deps);m=e.to_mesh()
                try:
                    for v in m.vertices:
                        p=e.matrix_world@v.co
                        for k in range(3):lo[k]=min(lo[k],p[k]);hi[k]=max(hi[k],p[k])
                        if obj in aim.children_recursive:radius=max(radius,math.hypot(p.x,p.y))
                finally:e.to_mesh_clear()
    scene.frame_set(1)
    deps=bpy.context.evaluated_depsgraph_get()
    for obj in meshes:
        e=obj.evaluated_get(deps);m=e.to_mesh();m.calc_loop_triangles();tri+=len(m.loop_triangles);e.to_mesh_clear()
    assert abs(lo.z)<.002 and max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y),radius)<=.55 and hi.z<=1.45,(lo,hi,radius)
    return {"gameplay_id":model.kind,"art_revision":1,"half_width":.55,"bounds_min":list(lo),"bounds_max":list(hi),"yaw_radius":radius,"triangles":tri,"mesh_objects":len(meshes),"clips":["Idle","Attack"],"status":"CANDIDATE","proposal_only":True,"integration_approved":False,"water_placement_proposal":model.kind=="battle-ship"}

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
    p=argparse.ArgumentParser();p.add_argument("--kind",choices=KINDS,required=True);p.add_argument("--output",type=Path,required=True)
    a=p.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene;scene.render.fps=30;scene.frame_start=1;scene.frame_end=91
    m=Combat(a.kind);aim,slide=m.build();measure(m,aim)
    for t in slide.animation_data.nla_tracks:t.mute=t.name!="Idle"
    scene.frame_set(1)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(a.output.with_suffix(".blend")))
    compact(m);report=measure(m,aim)
    for t in slide.animation_data.nla_tracks:t.mute=False
    result=bpy.ops.export_scene.gltf(filepath=str(a.output),export_format="GLB",export_yup=True,export_apply=True,export_animations=True,export_animation_mode="NLA_TRACKS",export_cameras=False,export_lights=False)
    assert "FINISHED" in result
    for t in slide.animation_data.nla_tracks:t.mute=t.name!="Idle"
    scene.frame_set(1)
    a.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    previews(a.output.parent/a.output.stem)
    print("P2_TOWER_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
