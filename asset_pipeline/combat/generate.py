"""P0 combat prototypes: shared platforms, pivots and weapon modules.
The gameplay IDs are current catalog IDs, not V0.2 tower assignments.
"""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb
KINDS=("heavy-ballista","slowing-tower","anti-air-tower","starter-commander","preview-dual","preview-burn","preview-poison","preview-slow")

class Combat(Facility):
    def __init__(self,kind):
        super().__init__(kind)
        self.root.name="P0_"+kind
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
    def build(self):
        k=self.kind
        height=.55 if k=="heavy-ballista" else (.62 if k=="anti-air-tower" else .43)
        aim=self.base("wood_dark" if k=="heavy-ballista" else "teal",height)
        slide=self.pivot("recoil_slide",(0,0,0),aim)
        muzzle=(0,.40,.13)
        if k=="heavy-ballista":
            # Broad horizontal curved bow and chunky wooden carriage.
            self.box("Heavy timber stock",(0,-.015,.10),(.17,.62,.16),"wood_dark",slide,bevel=.025)
            self.box("Steel bolt track",(0,.02,.19),(.066,.56,.025),"metal",slide)
            for side in (-1,1):
                self.sweep("Swept ballista limb",[(0,.10,.15,.04,.04),(side*.19,.12,.16,.055,.04),(side*.35,.04,.17,.043,.03),(side*.43,-.08,.18,.018,.018)],"wood_light",slide,sides=8)
                self.beam("Tension string",(side*.43,-.08,.18),(0,-.22,.18),.014,.014,"rope",slide,bevel=0)
            self.cylinder("Steel windlass",(0,-.22,.07),.085,.23,"metal",slide,axis=(1,0,0),sides=12)
            muzzle=(0,.32,.21)
        elif k in ("slowing-tower","preview-slow"):
            self.cylinder("Emitter collar",(0,0,.12),.24,.21,"steel",slide,sides=12)
            self.cylinder("Blue crystal column",(0,0,.32),.14,.38,"blue",slide,sides=6)
            for i in range(3):
                a=i*math.tau/3
                self.beam("Emitter tine",(.17*math.cos(a),.17*math.sin(a),.10),(.25*math.cos(a),.25*math.sin(a),.43),.07,.07,"dark",slide)
            self.torus("Field ring",(0,0,.34),.21,.025,"blue",slide,axis="Z")
            muzzle=(0,0,.51)
        elif k=="anti-air-tower":
            self.box("Elevated twin cannon cradle",(0,-.06,.16),(.37,.35,.30),"teal",slide,bevel=.035)
            for x in (-.12,.12):
                self.beam("Inclined anti-air barrel",(x,-.03,.18),(x,.32,.45),.085,.085,"steel",slide,bevel=.012)
                self.cylinder("Raised muzzle collar",(x,.30,.43),.057,.07,"dark",slide,axis=(0,.8,.6),sides=12)
            muzzle=(0,.32,.45)
        elif k=="starter-commander":
            # Fixed commander is a recognizable armored command automaton.
            self.box("Commander armored torso",(0,0,.24),(.36,.30,.38),"ivory",slide,bevel=.038)
            self.box("Teal chest plate",(0,.16,.25),(.25,.055,.23),"teal",slide,bevel=.025)
            self.box("Command helmet",(0,0,.51),(.28,.24,.20),"dark",slide,bevel=.035)
            self.box("Visor",(0,.13,.53),(.22,.045,.07),"blue",slide,bevel=.014)
            for x in (-.24,.24):
                self.box("Shoulder armor",(x,0,.33),(.15,.25,.17),"brass",slide,bevel=.025)
                self.beam("Armature",(x,0,.28),(x,.15,.10),.11,.11,"steel",slide)
            self.barrel(slide,.23,.12,.04,.23)
            muzzle=(.23,.34,.12)
        elif k=="preview-dual":
            self.box("Dual purpose armored cradle",(0,-.05,.13),(.36,.37,.25),"teal",slide,bevel=.035)
            for x in (-.12,.12):self.barrel(slide,x,.14,.052,.30)
        elif k=="preview-burn":
            self.box("Heat shield housing",(0,-.05,.14),(.32,.36,.26),"red",slide,bevel=.035)
            for x in (-.19,.19):self.cylinder("Fuel cylinder",(x,-.09,.16),.085,.28,"fire",slide)
            self.barrel(slide,0,.14,.075,.28)
        elif k=="preview-poison":
            self.cylinder("Chemical reservoir",(0,-.07,.24),.19,.40,"poison",slide,sides=12)
            self.cylinder("Reservoir cap",(0,-.07,.46),.16,.07,"dark",slide)
            self.box("Pump casing",(0,.13,.12),(.25,.19,.19),"teal",slide)
            self.barrel(slide,0,.15,.05,.25)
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
    return {"gameplay_id":model.kind,"art_revision":1,"half_width":.55,"bounds_min":list(lo),"bounds_max":list(hi),"yaw_radius":radius,"triangles":tri,"mesh_objects":len(meshes),"clips":["Idle","Attack"],"status":"CANDIDATE","preview_only":model.kind.startswith("preview-")}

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
    print("P0_COMBAT_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
