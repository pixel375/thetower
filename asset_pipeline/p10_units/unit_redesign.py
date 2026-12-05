"""P8.06 original machine enemy and fixed starter commander candidates."""
import argparse
import json
import math
from pathlib import Path
import sys
import bpy
from mathutils import Vector
HERE=Path(__file__).resolve().parent
for folder in ("reference","style","p8_environment"):
    sys.path.insert(0,str(HERE.parent/folder))
from starter_tower import Tower, rgb
from p10_materials import apply_palette
from environment_redesign import render_previews

SIZES={"scout":.72,"guard":1.0,"mini-guardian":1.28,"final-guardian":1.55,
       "winged-scout":.74,"swift-flier":.68,"starter-commander":1.10}
FLYING={"winged-scout","swift-flier"}
def envelope(k):
    s=SIZES[k]
    if k=="starter-commander":return (1.10,1.10,1.45)
    return (s*2.4,s*2.4,s) if k in FLYING else (s,s,s)

class Unit(Tower):
    def build(self):
        k=self.variant
        self.controls=[]
        if k=="starter-commander":
            self.commander()
        elif k in FLYING:
            self.flyer(k)
        else:
            self.ground(k)
        self.empty("selection_anchor",(0,0,0),self.root)
        if k in FLYING:
            # Normalize the articulated assembly, not just the resting hull.
            # Wide wings dip farther than the short swept wings during Move.
            # Keep the root/selection anchor fixed at zero and preserve motion.
            ground_offset=.10 if k=="winged-scout" else .13
            for child in self.root.children:
                if child.name!="selection_anchor":child.location.z-=ground_offset
            # Animation baselines are captured below after this normalization.
        if k!="starter-commander":
            self.root.scale=(SIZES[k],)*3
            self.empty("effect_anchor",(0,0,.65),self.root)
        self.clips=("Idle","Attack") if k=="starter-commander" else ("Idle","Move")
        for obj,path,axis,states in self.controls:
            baseline=getattr(obj,path)[axis]
            obj.animation_data_create()
            for name in self.clips:
                for frame,value in states[name]:
                    getattr(obj,path)[axis]=baseline+value
                    obj.keyframe_insert(data_path=path,index=axis,frame=frame)
                action=obj.animation_data.action
                action.name=obj.name+"_"+name
                obj.animation_data.action=None
                track=obj.animation_data.nla_tracks.new()
                track.name=name
                strip=track.strips.new(name,1,action)
                strip.blend_type="REPLACE";strip.extrapolation="NOTHING";track.mute=True
            getattr(obj,path)[axis]=baseline
    def motion(self,obj,path,axis,amp,spin=False):
        self.controls.append((obj,path,axis,{"Idle":[(1,0),(31,.018*amp),(61,0)],
            "Move":[(1,0),(16,math.pi/2 if spin else amp),(31,math.pi if spin else 0),
                    (46,math.pi*1.5 if spin else -amp),(61,math.tau if spin else 0)]}))
    def ground(self,k):
        # Scout is a low four-wheel vehicle; guard a tracked armored unit;
        # guardians use independently moving articulated feet and distinct cores.
        scout=k=="scout";guard=k=="guard";final=k=="final-guardian"
        body=self.empty("motion_pivot",(0,0,.23),self.root)
        self.box("Main curved armor",(0,0,.17),(.57 if scout else .62,.58,.28),"enemy_armor",body,bevel=.045)
        self.box("Front sensor visor",(0,.307,.20),(.32,.045,.12),"enemy_lens",body,bevel=.013)
        self.box("Rear drive pack",(0,-.27,.14),(.30,.13,.18),"metal",body,bevel=.019)
        self.box("Upper armor ridge",(0,-.02,.32),(.31,.32,.065),"enemy_trim",body,bevel=.014)
        self.motion(body,"location",2,.025)
        if scout or guard:
            for side in (-1,1):
                if guard:
                    self.box("Track body",(side*.34,0,.15),(.18,.70,.30),"metal",bevel=.04)
                for y in (-.23,.23):
                    wheel=self.empty("wheel_pivot",(side*.35,y,.12),self.root)
                    self.cylinder("Road wheel",(0,0,0),.12,.14,"metal",wheel,axis=(1,0,0),sides=12)
                    self.box("Wheel hub",(side*.078,0,0),(.018,.10,.04),"enemy_trim",wheel,bevel=.004)
                    self.motion(wheel,"rotation_euler",0,1,spin=True)
            if guard:
                self.box("Heavy upper armor",(0,0,.37),(.49,.48,.19),"enemy_trim",body,bevel=.028)
        else:
            self.box("Guardian armored shoulders",(0,0,.37),(.76,.44,.22),"metal",body,bevel=.028)
            self.cylinder("Guardian energy core",(0,.05,.53),.22,.24,"enemy_trim",body,sides=12)
            self.box("Core visor",(0,.23,.51),(.28,.05,.12),"enemy_lens",body)
            for x in (-.34,.34):
                for y in (-.27,.27):
                    leg=self.empty("leg_pivot",(x,y,.28),self.root)
                    self.box("Jointed support",(0,0,-.08),(.14,.15,.22),"metal",leg,bevel=.016)
                    self.box("Armored foot",(0,0,-.23),(.22,.20,.10),"enemy_armor",leg,bevel=.015)
                    self.motion(leg,"rotation_euler",2,.12 if x*y>0 else -.12)
            if final:
                for x in (-.28,.28):
                    self.box("Crown fin",(x,-.12,.60),(.13,.22,.22),"enemy_trim",body,bevel=.017)
                self.box("Command crest",(0,-.10,.65),(.19,.22,.17),"metal",body,bevel=.017)
            else:
                self.box("Guardian rear shield",(0,-.22,.43),(.39,.14,.25),"enemy_armor",body,bevel=.025)
    def flyer(self,k):
        swift=k=="swift-flier"
        body=self.empty("motion_pivot",(0,0,.16),self.root)
        self.box("Flight chassis",(0,0,.12),(.39,.62,.24),"enemy_armor",body,bevel=.04)
        self.box("Nose visor",(0,.30,.13),(.23,.06,.12),"enemy_lens",body)
        self.box("Dorsal flight armor",(0,-.04,.25),(.21,.36,.085),"enemy_trim",body,bevel=.016)
        self.box("Rear engine",(0,-.31,.13),(.27,.15,.17),"metal",body)
        self.motion(body,"location",2,.022)
        for side in (-1,1):
            wing=self.empty("wing_pivot",(side*.18,0,.28),self.root)
            span=.65 if swift else .84
            tip=side*span
            # Swept wing is a continuous tapered solid, not stacked primitives.
            verts=[(0,.17,-.045),(tip,-.15,-.025),(tip,-.26,-.025),(0,-.18,-.045),
                   (0,.17,.045),(tip,-.15,.025),(tip,-.26,.025),(0,-.18,.045)]
            faces=[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
            if side<0:faces=[tuple(reversed(f)) for f in faces]
            mesh=bpy.data.meshes.new("Swept wing")
            mesh.from_pydata(verts,[],faces);mesh.update()
            obj=bpy.data.objects.new("Swept wing",mesh);bpy.context.collection.objects.link(obj)
            self.finish(obj,"Swept wing",(0,0,0),"enemy_trim",wing,.009)
            if not swift:self.box("Wing engine",(side*.40,-.08,0),(.18,.24,.13),"metal",wing,bevel=.020)
            self.motion(wing,"rotation_euler",1,side*(.10 if swift else .18))
        if swift:self.box("Tail fin",(0,-.31,.27),(.075,.21,.23),"enemy_trim",body,bevel=.012)
    def commander(self):
        # Fixed armored automaton on a low pedestal; only its upper aim
        # assembly rotates and recoils. No change to commander mechanics.
        for x in (-.26,.26):
            self.box("Ground-set command shoe",(x,0,.055),(.29,.48,.11),"stone",bevel=.019)
            self.box("Armored boot",(x,0,.21),(.26,.43,.21),"metal",bevel=.026)
            self.box("Fixed leg",(x,0,.45),(.19,.23,.34),"metal",bevel=.025)
            self.box("Shin armor",(x,.12,.46),(.16,.065,.25),"teal",bevel=.014)
            self.cylinder("Knee joint",(x,.01,.54),.087,.205,"stone_edge",axis=(1,0,0),sides=12,bevel=.004)
        self.box("Fixed armored waist",(0,0,.66),(.55,.34,.20),"metal",bevel=.03)
        self.cylinder("Fixed traverse bearing",(0,0,.78),.24,.10,"metal",sides=16)
        aim=self.empty("aim_pivot",(0,0,.83),self.root)
        self.aim=aim
        recoil=self.empty("recoil_slide",(0,0,0),aim)
        self.box("Command armor torso",(0,0,.19),(.47,.34,.35),"teal",recoil,bevel=.055)
        self.box("Chest crest plate",(0,.177,.22),(.27,.062,.19),"enemy_trim",recoil,bevel=.022)
        self.box("Chest inset",(0,.214,.23),(.11,.025,.08),"enemy_lens",recoil,bevel=.006)
        self.box("Command helmet",(0,0,.47),(.30,.27,.20),"metal",recoil,bevel=.045)
        self.box("Helmet visor",(0,.14,.48),(.23,.035,.07),"enemy_lens",recoil,bevel=.014)
        self.box("Helmet crown",(0,-.02,.58),(.12,.16,.035),"enemy_trim",recoil,bevel=.008)
        for x in (-.29,.29):
            self.box("Shoulder armor",(x,0,.25),(.17,.26,.20),"enemy_trim",recoil,bevel=.035)
            self.box("Shoulder inset",(x,.138,.25),(.105,.028,.10),"metal",recoil,bevel=.006)
        self.box("Command arm",(.26,.15,.12),(.13,.26,.15),"metal",recoil)
        self.cylinder("Command launcher",(.26,.25,.12),.058,.24,"metal",recoil,axis=(0,1,0),sides=12)
        self.empty("muzzle_01",(.26,.38,.12),recoil)
        self.controls.append((recoil,"location",1,{"Idle":[(1,0),(31,.008),(61,0)],
            "Attack":[(1,0),(5,-.055),(11,-.018),(25,0)]}))
    def choose(self,name):
        for obj,*_ in self.controls:
            for track in obj.animation_data.nla_tracks:track.mute=track.name!=name
        bpy.context.scene.frame_set(1)

def measure(model):
    scene=bpy.context.scene
    cap=envelope(model.variant)
    lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);tris=0;radius=0
    meshes=[o for o in scene.objects if o.type=="MESH"]
    aiming=set(model.aim.children_recursive) if model.variant=="starter-commander" else set()
    for clip in model.clips:
        model.choose(clip)
        for frame in range(1,(25 if clip=="Attack" else 61)+1):
            scene.frame_set(frame)
            deps=bpy.context.evaluated_depsgraph_get()
            for obj in meshes:
                ev=obj.evaluated_get(deps);mesh=ev.to_mesh()
                try:
                    if clip=="Idle" and frame==1:
                        mesh.calc_loop_triangles();tris+=len(mesh.loop_triangles)
                    for v in mesh.vertices:
                        p=ev.matrix_world @ v.co
                        for i in range(3):
                            lo[i]=min(lo[i],p[i]);hi[i]=max(hi[i],p[i])
                        if obj in aiming:radius=max(radius,math.hypot(p.x,p.y))
                finally:ev.to_mesh_clear()
    model.choose("Idle")
    assert meshes and tris>0
    assert lo.z>=-.025 and abs(lo.z)<.035 and hi.z<=cap[2]+.002,(lo,hi,cap)
    assert max(abs(lo.x),abs(hi.x))<=cap[0]/2+.002 and max(abs(lo.y),abs(hi.y))<=cap[1]/2+.002,(lo,hi,cap)
    assert radius<=.55
    return {"variant":model.variant,"art_revision":5,"status":"CANDIDATE","envelope":list(cap),
            "bounds_min":list(lo),"bounds_max":list(hi),"triangles":tris,"mesh_objects":len(meshes),
            "clips":list(model.clips),"animated_yaw_radius_m":radius,"review_status":"PROPOSED_NOT_INTEGRATED"}

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--variant",choices=tuple(SIZES),required=True)
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.render.fps=30;scene.frame_start=1;scene.frame_end=61
    model=Unit(args.variant)
    model.root.name="P8_Unit_"+args.variant
    apply_palette(model.materials)
    for key,color in [("enemy_armor","516264"),("enemy_trim","B97B42" if args.variant!="starter-commander" else "C8AA65"),("enemy_lens","76BFC0")]:
        m=bpy.data.materials.new(key);m.use_nodes=True;m.diffuse_color=rgb(color)
        bsdf=m.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value=m.diffuse_color
        bsdf.inputs["Roughness"].default_value=.62
        model.materials[key]=m
    model.build()
    report=measure(model)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.with_suffix(".blend")))
    for obj,*_ in model.controls:
        for track in obj.animation_data.nla_tracks:track.mute=False
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",
        export_yup=True,export_apply=True,export_animations=True,export_animation_mode="NLA_TRACKS",
        export_cameras=False,export_lights=False)
    model.choose("Idle")
    args.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(args.output.parent/args.output.stem,envelope(args.variant))
    print("P8_UNITS_MODEL_OK",json.dumps(report))

if __name__=="__main__":main()
