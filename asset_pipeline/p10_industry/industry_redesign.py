"""P8.05a extraction and early processing: compact one-tile candidates."""
import argparse
import json
import math
from pathlib import Path
import sys
import bpy
from mathutils import Vector
HERE=Path(__file__).resolve().parent
for folder in ("reference","style","p8_environment","p10_landmark"):
    sys.path.insert(0,str(HERE.parent/folder))
from landmark_redesign import Landmark
from starter_tower import rgb
from p10_materials import apply_palette
from environment_redesign import render_previews

IDS=("lumber","quarry","copper-mine","iron-mine","coal-mine","oil-pump","workshop","stone-processing-plant")
CLIPS=("Idle","Work","Blocked")
CAP=(.98,.98,1.75)
END=61

class Facility(Landmark):
    def build(self):
        k=self.variant
        self.base(material="earth",size=.90)
        if k=="lumber":
            # Open log-handling shelter, exposed drum, stacked timber.
            for x in (-.34,.34):
                for y in (-.30,.30):
                    self.box("Shelter post",(x,y,.43),(.09,.09,.73),"wood_dark")
            self.roof(0,0,.79,.88,.80,.25,"roof")
            for y in (-.30,.30):
                self.beam("Shelter knee brace",(-.34,y,.57),(-.20,y,.76),.048,.048,"wood_dark",bevel=.006)
                self.beam("Shelter knee brace",(.34,y,.57),(.20,y,.76),.048,.048,"wood_dark",bevel=.006)
            for x in (-.20,0,.20):
                self.cylinder("Cut log",(x,-.12,.20),.086,.43,"wood",axis=(0,1,0),sides=12)
                self.cylinder("Cut end",(x,.10,.20),.073,.019,"wood_light",axis=(0,1,0),sides=12)
            pivot=self.empty("work_pivot",(0,.28,.52),self.root)
            self.cylinder("Winch drum",(0,0,0),.13,.32,"wood_dark",pivot,axis=(1,0,0),sides=16)
            for x in (-.18,.18):
                self.cylinder("Winch flange",(x,0,0),.16,.04,"metal",pivot,axis=(1,0,0),sides=16)
            self.box("Crank handle",(.20,0,.075),(.045,.045,.15),"wood_light",pivot)
            axis=0;travel=math.tau
        elif k=="quarry":
            # Exposed stone face and vertically reciprocating breaker.
            self.box("Stone retaining wall",(0,-.30,.32),(.80,.26,.49),"stone",bevel=.037)
            for x in (-.26,.05,.29):self.box("Retaining wall buttress",(x,-.15,.31),(.075,.10,.32),"stone_edge",bevel=.012)
            for x in (-.32,.32):
                self.box("Breaker frame",(x,.04,.51),(.13,.20,.85),"wood_dark",bevel=.018)
            self.box("Frame crown",(0,.04,.94),(.78,.24,.13),"wood",bevel=.020)
            self.box("Sorting tray",(0,.24,.19),(.57,.32,.10),"stone_edge")
            for x,z in [(-.15,.28),(.10,.31),(.23,.26)]:
                self.box("Quarried stone",(x,.25,z),(.15,.15,.14),"stone",bevel=.03)
            pivot=self.empty("work_pivot",(0,.04,.64),self.root)
            self.box("Breaker ram",(0,0,0),(.19,.19,.38),"metal",pivot,bevel=.018)
            axis=2;travel=.16
        elif k in ("copper-mine","iron-mine","coal-mine"):
            # Shaft headframes with three distinct silhouettes and ore identities.
            ore={"copper-mine":"copper_ore","iron-mine":"iron_ore","coal-mine":"coal_ore"}[k]
            for x in (-.33,.33):
                self.box("Shaft support",(x,-.08,.42),(.13,.25,.65),"wood_dark" if k=="coal-mine" else "metal")
            self.box("Shaft mouth",(0,-.08,.20),(.52,.47,.15),"wood_dark",bevel=.024)
            if k=="copper-mine":
                for x in (-.30,.30):
                    self.beam("Inclined headframe",(x,-.16,.24),(x,.08,.99),.10,.12,"wood")
                self.box("Headframe cap",(0,.08,1.00),(.70,.25,.10),"wood_dark")
                self.beam("Copper headframe cross brace",(-.30,-.12,.32),(.30,-.12,.76),.055,.055,"wood_dark",bevel=.008)
                pivot=self.empty("work_pivot",(0,.08,.83),self.root)
            elif k=="iron-mine":
                self.box("Elevator housing",(0,-.12,.67),(.47,.49,.82),"stone",bevel=.03)
                self.box("Elevator roof",(0,-.12,1.10),(.61,.58,.13),"metal")
                for x in (-.15,.15):self.box("Elevator guide rail",(x,.13,.67),(.055,.055,.68),"metal",bevel=.006)
                pivot=self.empty("work_pivot",(0,.20,.82),self.root)
            else:
                self.roof(0,-.13,.64,.83,.62,.22,"wood_dark")
                self.box("Coal chute",(0,.12,.40),(.43,.34,.14),"metal")
                for x in (-.19,.19):self.box("Coal chute cheek",(x,.12,.49),(.045,.32,.17),"wood_dark",bevel=.006)
                pivot=self.empty("work_pivot",(0,.18,.68),self.root)
            self.cylinder("Hoist wheel",(0,0,0),.15,.12,"metal",pivot,axis=(1,0,0),sides=16)
            self.box("Wheel spoke",(0,0,0),(.14,.28,.045),"wood_light",pivot)
            self.box("Ore skip",(0,.30,.22),(.52,.24,.17),"metal")
            for x in (-.15,0,.15):
                self.box("Ore sample",(x,.30,.34),(.12,.13,.12),ore,bevel=.028)
            axis=0;travel=math.tau
        elif k=="oil-pump":
            # Recognizable rocking pumpjack with counterweight and vertical rod.
            self.box("Pump drive base",(-.23,0,.19),(.29,.56,.21),"metal",bevel=.024)
            self.box("Pump support",(0,0,.48),(.19,.34,.70),"metal",bevel=.018)
            for y in (-.12,.12):self.beam("Pump triangular bracing",(-.24,y,.16),(0,y,.69),.070,.070,"metal",bevel=.010)
            self.cylinder("Wellhead",(.30,0,.23),.10,.23,"stone_edge",sides=12)
            self.cylinder("Pump rod",(.30,0,.48),.027,.40,"metal",sides=10)
            pivot=self.empty("work_pivot",(0,0,.86),self.root)
            self.box("Walking beam",(0,0,0),(.78,.15,.13),"teal",pivot,bevel=.018)
            self.box("Horsehead",(.31,0,-.08),(.14,.18,.25),"metal",pivot,bevel=.029)
            self.cylinder("Counterweight",(-.29,0,-.08),.10,.19,"metal",pivot,axis=(0,1,0),sides=12)
            axis=1;travel=.20
        elif k=="workshop":
            # Plank-making workshop: roof, timber feed and exposed saw mechanism.
            self.box("Workshop body",(-.17,-.13,.44),(.53,.60,.63),"wood",bevel=.025)
            self.opening(-.24,.18,.48,.20,.28,"wood_dark")
            for x in (-.39,.03):self.box("Workshop framing",(x,.19,.45),(.055,.07,.55),"wood_dark",bevel=.006)
            self.roof(-.17,-.13,.76,.65,.70,.22,"roof")
            self.box("Feed table",(.18,.12,.35),(.45,.58,.12),"wood_dark")
            for x in (-.04,.12,.28):
                self.box("Plank feed",(x,.25,.43),(.12,.32,.045),"wood_light")
            pivot=self.empty("work_pivot",(.25,-.02,.50),self.root)
            self.cylinder("Saw disc",(0,0,0),.16,.035,"metal",pivot,axis=(1,0,0),sides=20,bevel=0)
            self.box("Disc radial detail",(0,0,0),(.045,.27,.04),"stone_edge",pivot)
            axis=0;travel=math.tau
        else:
            # Stone processing: hopper, crushing rollers and sorted output.
            self.box("Crusher housing",(0,-.15,.46),(.73,.52,.64),"stone",bevel=.025)
            self.box("Hopper",(0,-.15,.86),(.80,.53,.19),"metal",bevel=.025)
            self.box("Hopper opening",(0,-.15,.97),(.65,.39,.045),"wood_dark",bevel=.010)
            for x in (-.28,.28):self.box("Crusher reinforcement rib",(x,.12,.47),(.07,.08,.46),"metal",bevel=.009)
            self.box("Output tray",(0,.24,.23),(.57,.35,.13),"metal")
            for x in (-.16,0,.16):
                self.box("Sorted block",(x,.27,.34),(.12,.15,.13),"stone_edge",bevel=.010)
            pivot=self.empty("work_pivot",(0,.16,.60),self.root)
            self.cylinder("Crusher roller",(0,0,0),.14,.48,"metal",pivot,axis=(1,0,0),sides=16)
            for x in (-.16,0,.16):
                self.box("Roller rib",(x,0,.13),(.06,.08,.05),"teal",pivot)
            axis=0;travel=math.tau
        self.empty("selection_anchor",(0,0,0),self.root)
        self.empty("work_anchor",(0,0,.42),self.root)
        self.pivot=pivot
        path="location" if k=="quarry" else "rotation_euler"
        baseline=getattr(pivot,path)[axis]
        full=travel==math.tau
        states={"Idle":[(1,0),(31,.009 if k=="quarry" else .045),(END,0)],
                "Work":[(1,0),(31,travel*.5 if full else travel),(END,travel if full else 0)],
                "Blocked":[(1,travel*.15),(15,travel*.17),(31,travel*.15),(END,travel*.15)]}
        pivot.animation_data_create()
        for name in CLIPS:
            for frame,value in states[name]:
                getattr(pivot,path)[axis]=baseline+value
                pivot.keyframe_insert(data_path=path,index=axis,frame=frame)
            action=pivot.animation_data.action
            action.name=pivot.name+"_"+name
            pivot.animation_data.action=None
            track=pivot.animation_data.nla_tracks.new()
            track.name=name
            strip=track.strips.new(name,1,action)
            strip.blend_type="REPLACE"
            strip.extrapolation="NOTHING"
            track.mute=True
        getattr(pivot,path)[axis]=baseline
    def choose(self,name):
        for track in self.pivot.animation_data.nla_tracks:track.mute=track.name!=name
        bpy.context.scene.frame_set(1)

def measure(model):
    scene=bpy.context.scene
    lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);tris=0
    meshes=[o for o in scene.objects if o.type=="MESH"]
    for clip in CLIPS:
        model.choose(clip)
        for frame in range(1,END+1):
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
                finally:ev.to_mesh_clear()
    model.choose("Idle")
    assert meshes and tris>0 and abs(lo.z)<.002
    assert max(abs(lo.x),abs(hi.x),abs(lo.y),abs(hi.y))<=.491 and hi.z<=1.751,(lo,hi)
    return {"variant":model.variant,"art_revision":5,"status":"CANDIDATE","footprint_m":.98,
            "bounds_min":list(lo),"bounds_max":list(hi),"triangles":tris,"mesh_objects":len(meshes),
            "clips":list(CLIPS),"review_status":"PROPOSED_NOT_INTEGRATED"}

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--variant",choices=IDS,required=True)
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.render.fps=30;scene.frame_start=1;scene.frame_end=END
    model=Facility(args.variant)
    model.root.name="P10_Industry_"+args.variant
    apply_palette(model.materials)
    for key,color in [("copper_ore","B97B49"),("iron_ore","8D929C"),("coal_ore","3C4144")]:
        m=bpy.data.materials.new(key);m.use_nodes=True;m.diffuse_color=rgb(color)
        bsdf=m.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value=m.diffuse_color
        bsdf.inputs["Roughness"].default_value=.86
        model.materials[key]=m
    model.build()
    report=measure(model)
    assert report["triangles"]<=6500 and report["mesh_objects"]<=60,report
    args.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.with_suffix(".blend")))
    for track in model.pivot.animation_data.nla_tracks:track.mute=False
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",
        export_yup=True,export_apply=True,export_animations=True,export_animation_mode="NLA_TRACKS",
        export_cameras=False,export_lights=False)
    model.choose("Idle")
    args.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(args.output.parent/args.output.stem,CAP)
    print("P8_INDUSTRY_MODEL_OK",json.dumps(report))

if __name__=="__main__":main()
