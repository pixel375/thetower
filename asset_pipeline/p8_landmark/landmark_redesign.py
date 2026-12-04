"""P8.04 original civic candidates; four HQ eras and two management landmarks."""
import argparse
import json
import math
from pathlib import Path
import sys
import bpy
from mathutils import Vector
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"reference"))
sys.path.insert(0,str(HERE.parent/"style"))
sys.path.insert(0,str(HERE.parent/"p8_environment"))
from starter_tower import Tower, rgb
from settlement import apply_palette
from environment_redesign import render_previews
IDS=("hq","hq-t2","hq-t3","hq-t4","tower-research","commanders")
CAP=(1.98,1.98,2.80)

class Landmark(Tower):
    def base(self,material="stone",size=1.78):
        # Thin ground-set masonry, not a thick white display platform.
        self.box("Ground-set building footing",(0,0,.065),(size,size,.13),material,bevel=.024)
    def roof(self,x,y,z,w,d,rise,mat="roof"):
        # Closed pitched roof mesh with actual triangular end gables.
        v=[(-w/2,-d/2,0),(w/2,-d/2,0),(w/2,d/2,0),(-w/2,d/2,0),
           (0,-d/2,rise),(0,d/2,rise)]
        f=[(3,2,1,0),(0,1,4),(3,5,2),(0,4,5,3),(1,2,5,4)]
        mesh=bpy.data.meshes.new("Pitched roof mesh")
        mesh.from_pydata(v,[],f);mesh.update()
        obj=bpy.data.objects.new("Pitched roof",mesh)
        bpy.context.collection.objects.link(obj)
        return self.finish(obj,"Pitched roof",(x,y,z),mat,self.root,.014)
    def opening(self,x,y,z,w,h,material="wood_dark"):
        self.box("Inset facade opening",(x,y,z),(w,.045,h),material,bevel=.012)
    def band(self,z,size,material="metal"):
        self.box("Structural band",(0,0,z),(size,size,.095),material,bevel=.014)
    def build(self):
        kind=self.variant
        self.base()
        if kind=="hq":
            # Early settlement hall; dominant roof and chunky exposed frame.
            self.box("Stone lower hall",(0,0,.49),(1.54,1.40,.72),"stone",bevel=.035)
            self.box("Timber upper hall",(0,0,1.12),(1.51,1.36,.59),"wood",bevel=.033)
            for x in (-.69,.69):
                for y in (-.63,.63):
                    self.box("Timber corner post",(x,y,1.02),(.14,.14,.94),"wood_dark",bevel=.013)
            self.opening(0,.713,.51,.36,.68)
            for x in (-.46,.46):self.opening(x,.698,1.17,.23,.24,"teal")
            self.roof(0,0,1.43,1.83,1.68,.54)
            self.box("Raised lookout",(0,-.17,1.78),(.52,.54,.64),"wood",bevel=.022)
            self.roof(0,-.17,2.10,.73,.76,.31,"wood_dark")
            idle=self.empty("idle_pivot",(0,-.17,2.39),self.root)
            self.box("Hall standard",(0,0,.13),(.035,.035,.26),"metal",idle,bevel=.004)
            self.box("Hall pennant",(.105,0,.17),(.18,.038,.115),"teal",idle,bevel=.005)
        elif kind=="hq-t2":
            # Industrial civic station: masonry workshops, roof monitor, chimney.
            self.box("Industrial hall",(0,0,.78),(1.60,1.53,1.30),"stone",bevel=.028)
            self.band(.26,1.66,"stone_edge")
            for x in (-.53,0,.53):self.opening(x,.776,1.03,.28,.40,"metal")
            self.opening(0,.784,.43,.38,.55,"wood_dark")
            self.roof(0,0,1.44,1.86,1.78,.44,"metal")
            self.box("Roof monitor",(0,-.20,1.85),(.76,.71,.44),"teal",bevel=.022)
            self.box("Monitor cap",(0,-.20,2.09),(.88,.82,.13),"metal",bevel=.018)
            self.cylinder("Industrial chimney",(.62,-.53,1.97),.125,.91,"stone",sides=16)
            self.cylinder("Chimney rim",(.62,-.53,2.43),.17,.09,"metal",sides=16)
            idle=self.empty("idle_pivot",(0,-.20,2.18),self.root)
            self.cylinder("Ventilator rotor",(0,0,.055),.19,.07,"metal",idle,sides=12)
            self.box("Ventilator vane",(0,0,.09),(.31,.065,.04),"teal",idle)
        elif kind=="hq-t3":
            # Mechanized headquarters, broad stepped command block.
            self.box("Lower command block",(0,0,.52),(1.68,1.58,.78),"metal",bevel=.040)
            self.box("Upper command block",(0,-.13,1.30),(1.34,1.25,.86),"stone_edge",bevel=.04)
            self.band(.91,1.72,"teal")
            self.box("Front command windows",(0,.52,1.37),(1.06,.065,.26),"teal",bevel=.012)
            for x in (-.62,.62):
                self.box("Front armored pier",(x,.75,.56),(.18,.18,.66),"stone_edge",bevel=.02)
            self.opening(0,.805,.46,.42,.55,"metal")
            self.box("Control tower",(0,-.25,1.91),(.68,.68,.48),"metal",bevel=.035)
            self.box("Control tower cap",(0,-.25,2.17),(.80,.80,.12),"teal",bevel=.023)
            idle=self.empty("idle_pivot",(0,-.25,2.25),self.root)
            self.box("Radar mount",(0,0,.12),(.12,.12,.24),"metal",idle)
            self.box("Radar panel",(0,0,.28),(.59,.10,.22),"stone_edge",idle,bevel=.014)
        elif kind=="hq-t4":
            # Advanced HQ: angular ringed core, broad lower armor, compact spire.
            self.box("Armored lower core",(0,0,.48),(1.72,1.66,.70),"metal",bevel=.048)
            self.band(.83,1.78,"teal")
            self.cylinder("Central core",(0,0,1.22),.57,.79,"stone_edge",sides=8)
            for x in (-.65,.65):
                self.beam("External support",(x,0,.76),(x*.64,0,1.65),.16,.25,"metal",bevel=.018)
                self.box("Side energy strip",(x,.28,1.04),(.14,.11,.45),"teal",bevel=.012)
            self.cylinder("Upper ring",(0,0,1.66),.69,.14,"metal",sides=16)
            self.cylinder("Upper crown",(0,0,1.92),.42,.40,"teal",sides=12)
            self.cylinder("Spire base",(0,0,2.18),.25,.18,"metal",sides=12)
            idle=self.empty("idle_pivot",(0,0,2.28),self.root)
            self.cylinder("Core cap",(0,0,.10),.17,.20,"stone_edge",idle,sides=12)
            self.box("Core indicator",(0,0,.26),(.30,.13,.13),"teal",idle,bevel=.012)
        elif kind=="tower-research":
            # Workshop-laboratory with distinct testing annex and roof apparatus.
            self.box("Research main workshop",(-.21,0,.60),(1.10,1.46,.94),"wood",bevel=.035)
            self.box("Stone workshop sill",(-.21,0,.24),(1.14,1.51,.24),"stone",bevel=.022)
            self.roof(-.21,0,1.09,1.29,1.70,.48,"roof")
            self.box("Testing annex",(.59,.06,.46),(.50,1.19,.65),"stone",bevel=.023)
            self.box("Annex roof",(.59,.06,.83),(.65,1.32,.15),"metal",bevel=.018)
            self.opening(-.21,.75,.47,.32,.55)
            self.box("Research emblem",(-.21,.78,.91),(.38,.05,.18),"teal",bevel=.008)
            self.cylinder("Instrument base",(.59,-.28,.98),.19,.16,"metal",sides=12)
            idle=self.empty("idle_pivot",(.59,-.28,1.07),self.root)
            self.cylinder("Instrument mast",(0,0,.31),.055,.62,"metal",idle,sides=12)
            self.box("Observation panel",(0,0,.62),(.38,.08,.20),"teal",idle,bevel=.014)
        else:
            # Commander hall, entry arcade and tall signal tower rather than a research lab.
            self.box("Commander hall",(0,0,.60),(1.55,1.41,.94),"stone",bevel=.035)
            self.roof(0,0,1.09,1.80,1.67,.47,"wood_dark")
            for x in (-.48,.48):
                self.box("Entry column",(x,.78,.56),(.19,.21,.85),"wood_dark",bevel=.018)
            self.box("Entry canopy",(0,.77,1.02),(1.22,.31,.15),"wood",bevel=.022)
            self.opening(0,.719,.47,.43,.65)
            self.box("Signal tower",(-.45,-.32,1.51),(.57,.57,.78),"wood",bevel=.025)
            self.roof(-.45,-.32,1.92,.76,.76,.29,"roof")
            idle=self.empty("idle_pivot",(-.45,-.32,2.22),self.root)
            self.box("Signal mast",(0,0,.16),(.045,.045,.32),"metal",idle,bevel=.005)
            self.box("Signal banner",(.16,0,.20),(.28,.055,.19),"teal",idle,bevel=.008)
        self.empty("selection_anchor",(0,0,0),self.root)
        # Quiet real Idle motion; no animation events, no gameplay semantics.
        for frame,angle in [(1,-.09),(31,.09),(61,-.09)]:
            idle.rotation_euler.z=angle
            idle.keyframe_insert(data_path="rotation_euler",frame=frame)
        idle.animation_data.action.name="Idle"
        return idle

def measure(model,idle):
    scene=bpy.context.scene
    lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);tris=0;count=0
    meshes=[o for o in scene.objects if o.type=="MESH"]
    for frame in range(1,62):
        scene.frame_set(frame)
        deps=bpy.context.evaluated_depsgraph_get()
        for obj in meshes:
            ev=obj.evaluated_get(deps);mesh=ev.to_mesh()
            try:
                if frame==1:
                    mesh.calc_loop_triangles();tris+=len(mesh.loop_triangles);count+=1
                for v in mesh.vertices:
                    p=ev.matrix_world @ v.co
                    for i in range(3):
                        lo[i]=min(lo[i],p[i]);hi[i]=max(hi[i],p[i])
            finally:ev.to_mesh_clear()
    scene.frame_set(1)
    assert count and tris>0 and abs(lo.z)<.002
    assert max(abs(lo.x),abs(hi.x),abs(lo.y),abs(hi.y))<=.991 and hi.z<=2.801,(lo,hi)
    return {"variant":model.variant,"art_revision":4,"status":"CANDIDATE","footprint_m":1.98,
            "bounds_min":list(lo),"bounds_max":list(hi),"triangles":tris,"mesh_objects":count,
            "clip":"Idle","review_status":"PROPOSED_NOT_INTEGRATED"}

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--variant",choices=IDS,required=True)
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.render.fps=30;scene.frame_start=1;scene.frame_end=61
    model=Landmark(args.variant)
    model.root.name="P8_Landmark_"+args.variant
    apply_palette(model.materials)
    idle=model.build()
    report=measure(model,idle)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.with_suffix(".blend")))
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",
        export_yup=True,export_apply=True,export_animations=True,export_cameras=False,export_lights=False)
    args.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(args.output.parent/args.output.stem,CAP)
    print("P8_LANDMARK_MODEL_OK",json.dumps(report))

if __name__=="__main__":main()
