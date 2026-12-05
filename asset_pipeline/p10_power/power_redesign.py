"""P8.05b storage, processing and power: original compact candidates."""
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

IDS=("raw-warehouse","crafted-warehouse","liquid-storage-tank","smelter","oil-refinery","manufacturing-plant","basic-generator","oil-power-plant","solar-panel-station")
STATIC=("raw-warehouse","crafted-warehouse","liquid-storage-tank")
CLIPS=("Idle","Work","Blocked")
CAP=(.98,.98,1.75)
END=61

class Facility(Landmark):
    def build(self):
        k=self.variant
        self.base(material="earth",size=.90)
        self.empty("selection_anchor",(0,0,0),self.root)
        self.empty("work_anchor",(0,0,.42),self.root)
        self.pivot=None
        if k=="raw-warehouse":
            # Open-sided bulk goods shed with identifiable logs and sacks.
            for x in (-.34,.34):
                for y in (-.30,.30):
                    self.box("Timber post",(x,y,.43),(.10,.10,.73),"wood_dark")
            self.roof(0,0,.79,.89,.83,.24,"roof")
            self.box("Rear retaining wall",(0,-.32,.37),(.67,.12,.48),"wood")
            for y in (-.30,.30):self.beam("Shed knee brace",(-.34,y,.56),(-.21,y,.76),.045,.045,"wood_dark",bevel=.006)
            for x in (-.20,0,.20):
                self.cylinder("Stored timber",(x,.03,.23),.09,.45,"wood",axis=(0,1,0),sides=12)
            self.box("Bulk material bin",(.18,-.16,.37),(.29,.29,.24),"stone",bevel=.027)
            return
        if k=="crafted-warehouse":
            # Closed finished-goods store with loading canopy and crate stacks.
            self.box("Storehouse",(0,-.06,.47),(.76,.69,.68),"stone",bevel=.027)
            self.roof(0,-.06,.81,.88,.83,.26,"metal")
            self.opening(0,.294,.39,.32,.43,"wood_dark")
            self.box("Loading canopy",(0,.34,.71),(.69,.25,.09),"teal")
            for x in (-.30,.30):self.beam("Canopy support",(x,.30,.48),(x,.43,.68),.045,.045,"metal",bevel=.006)
            for x,z in [(-.23,.24),(.24,.24),(.24,.40)]:
                self.box("Finished goods crate",(x,.33,z),(.22,.22,.18),"wood",bevel=.015)
            return
        if k=="liquid-storage-tank":
            self.cylinder("Tank shell",(0,0,.62),.35,.88,"metal",sides=24)
            for z in (.25,.55,.91):
                self.cylinder("Tank reinforcement",(0,0,z),.37,.045,"teal",sides=24)
            self.cylinder("Tank top",(0,0,1.10),.31,.11,"stone_edge",sides=24)
            self.cylinder("Inspection hatch",(0,0,1.18),.12,.08,"metal",sides=16)
            self.box("Outlet housing",(0,.37,.29),(.22,.16,.24),"metal")
            self.box("Level gauge",(.18,.30,.65),(.055,.055,.42),"teal")
            self.box("Gauge surround",(.18,.293,.65),(.095,.050,.49),"stone_edge",bevel=.008)
            self.box("Gauge fill indicator",(.18,.329,.65),(.038,.018,.31),"teal",bevel=.004)
            return
        axis=0;travel=math.tau
        if k=="smelter":
            self.box("Furnace base",(0,-.07,.28),(.73,.69,.30),"stone",bevel=.035)
            self.cylinder("Furnace vessel",(0,-.12,.64),.31,.67,"metal",sides=16)
            self.cylinder("Furnace rim",(0,-.12,.96),.34,.08,"stone_edge",sides=16)
            self.cylinder("Exhaust stack",(-.22,-.22,1.15),.085,.43,"metal",sides=12)
            self.box("Pouring channel",(0,.26,.36),(.23,.37,.10),"stone")
            self.box("Crucible mouth",(0,.204,.63),(.26,.085,.23),"wood_dark")
            for x in (-.20,.20):self.box("Furnace support rib",(x,.11,.54),(.07,.10,.45),"metal",bevel=.008)
            pivot=self.empty("work_pivot",(0,.20,.65),self.root)
            self.cylinder("Furnace handwheel",(0,0,0),.12,.055,"metal",pivot,axis=(0,1,0),sides=16)
            self.box("Handwheel spoke",(0,0,0),(.19,.04,.045),"teal",pivot)
            axis=1
        elif k=="oil-refinery":
            self.box("Refinery skid",(0,0,.22),(.80,.76,.17),"metal",bevel=.021)
            for x,h in [(-.23,1.21),(.20,.81)]:
                self.cylinder("Distillation column",(x,-.11,.28+h/2),.15,h,"metal",sides=16)
                self.cylinder("Column collar",(x,-.11,.40+h*.55),.17,.06,"teal",sides=16)
            self.box("Cross pipe",(0,-.11,.95),(.49,.10,.10),"metal")
            self.cylinder("Return pipe",(0,-.11,.52),.044,.43,"stone_edge",axis=(1,0,0),sides=12,bevel=.004)
            self.box("Pump instrument panel",(0,.38,.46),(.21,.035,.12),"stone_edge",bevel=.006)
            self.box("Pump housing",(0,.24,.40),(.45,.29,.30),"teal")
            pivot=self.empty("work_pivot",(0,.37,.42),self.root)
            self.cylinder("Pump wheel",(0,0,0),.11,.055,"metal",pivot,axis=(0,1,0),sides=16)
            self.box("Wheel spoke",(0,0,0),(.18,.035,.04),"stone_edge",pivot)
            axis=1
        elif k=="manufacturing-plant":
            self.box("Machine hall",(-.08,-.15,.48),(.68,.58,.70),"metal",bevel=.03)
            for x in (-.30,-.12,.06):self.box("Machine hall vent",(x,.151,.62),(.075,.026,.20),"stone_edge",bevel=.006)
            self.roof(-.08,-.15,.85,.80,.64,.23,"roof")
            self.box("Feed conveyor",(0,.19,.37),(.66,.47,.12),"metal")
            for x in (-.25,.25):
                self.box("Conveyor side",(x,.19,.45),(.07,.46,.11),"teal")
            self.box("Machine frame",(0,-.02,.70),(.39,.27,.53),"stone_edge")
            pivot=self.empty("work_pivot",(0,.24,.47),self.root)
            self.cylinder("Drive roller",(0,0,0),.095,.43,"metal",pivot,axis=(1,0,0),sides=16)
            self.box("Drive rib",(0,0,.085),(.39,.05,.035),"teal",pivot)
        elif k=="basic-generator":
            self.box("Coal fired engine",(-.10,-.08,.44),(.62,.65,.59),"stone",bevel=.035)
            self.box("Firebox front",(-.10,.254,.48),(.24,.06,.25),"metal",bevel=.018)
            self.box("Firebox latch",(-.06,.291,.48),(.075,.025,.045),"stone_edge",bevel=.004)
            self.cylinder("Boiler",(0,-.10,.76),.23,.48,"metal",axis=(1,0,0),sides=16)
            self.cylinder("Short chimney",(-.24,-.23,1.02),.09,.46,"metal",sides=12)
            self.box("Coal feed",(0,.25,.29),(.44,.31,.20),"wood_dark")
            pivot=self.empty("work_pivot",(.22,.13,.55),self.root)
            self.cylinder("Flywheel",(0,0,0),.19,.065,"metal",pivot,axis=(1,0,0),sides=20)
            self.box("Flywheel spoke",(0,0,0),(.045,.32,.06),"teal",pivot)
        elif k=="oil-power-plant":
            self.box("Engine housing",(0,-.11,.46),(.77,.58,.58),"metal",bevel=.028)
            self.box("Engine cover",(0,-.11,.80),(.70,.53,.13),"teal",bevel=.016)
            for x in (-.24,-.08,.08,.24):self.box("Engine vent",(x,.188,.57),(.055,.028,.23),"stone_edge",bevel=.006)
            self.cylinder("Fuel reservoir",(-.27,.23,.48),.15,.55,"metal",sides=16)
            self.cylinder("Exhaust stack",(.27,-.23,.98),.08,.46,"metal",sides=12)
            self.box("Alternator",(0,.23,.45),(.36,.34,.31),"stone_edge",bevel=.025)
            pivot=self.empty("work_pivot",(.13,.37,.46),self.root)
            self.cylinder("Alternator rotor",(0,0,0),.11,.06,"metal",pivot,axis=(0,1,0),sides=16)
            self.box("Rotor spoke",(0,0,0),(.19,.03,.045),"teal",pivot)
            axis=1
        else:
            # Tracking solar array. A small angular cycle rather than a rotating panel.
            self.box("Inverter enclosure",(0,-.28,.28),(.37,.24,.29),"metal")
            self.cylinder("Tracking mast",(0,0,.45),.10,.65,"metal",sides=12)
            pivot=self.empty("work_pivot",(0,0,.81),self.root)
            self.box("Panel frame",(0,0,0),(.82,.72,.075),"metal",pivot)
            self.box("Panel central frame rib",(0,0,.045),(.77,.025,.032),"stone_edge",pivot,bevel=.002)
            for x in (-.25,0,.25):
                for y in (-.16,.16):
                    self.box("Photovoltaic cell",(x,y,.045),(.235,.30,.018),"solar_cell",pivot,bevel=.002)
            axis=0;travel=.18
        self.pivot=pivot
        path="rotation_euler"
        baseline=getattr(pivot,path)[axis]
        full=travel==math.tau
        states={"Idle":[(1,0),(31,.045),(END,0)],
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
    for clip in (("Static",) if model.pivot is None else CLIPS):
        if model.pivot is not None:model.choose(clip)
        for frame in (range(1,2) if model.pivot is None else range(1,END+1)):
            scene.frame_set(frame)
            deps=bpy.context.evaluated_depsgraph_get()
            for obj in meshes:
                ev=obj.evaluated_get(deps);mesh=ev.to_mesh()
                try:
                    if clip in ("Idle","Static") and frame==1:
                        mesh.calc_loop_triangles();tris+=len(mesh.loop_triangles)
                    for v in mesh.vertices:
                        p=ev.matrix_world @ v.co
                        for i in range(3):
                            lo[i]=min(lo[i],p[i]);hi[i]=max(hi[i],p[i])
                finally:ev.to_mesh_clear()
    if model.pivot is not None:model.choose("Idle")
    assert meshes and tris>0 and abs(lo.z)<.002
    assert max(abs(lo.x),abs(hi.x),abs(lo.y),abs(hi.y))<=.491 and hi.z<=1.751,(lo,hi)
    return {"variant":model.variant,"art_revision":5,"status":"CANDIDATE","footprint_m":.98,
            "bounds_min":list(lo),"bounds_max":list(hi),"triangles":tris,"mesh_objects":len(meshes),
            "clips":[] if model.pivot is None else list(CLIPS),"review_status":"PROPOSED_NOT_INTEGRATED"}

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
    for key,color in [("solar_cell","34566F")]:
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
    if model.pivot is not None:
        for track in model.pivot.animation_data.nla_tracks:track.mute=False
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",
        export_yup=True,export_apply=True,export_animations=model.pivot is not None,export_animation_mode="NLA_TRACKS",
        export_cameras=False,export_lights=False)
    if model.pivot is not None:model.choose("Idle")
    args.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(args.output.parent/args.output.stem,CAP)
    print("P8_POWER_MODEL_OK",json.dumps(report))

if __name__=="__main__":main()
