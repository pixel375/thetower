"""P8.01 original starter tower redesign candidates, isolated from REF01."""
import argparse
import json
from pathlib import Path
import sys
import bpy
from mathutils import Vector
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"reference"))
sys.path.insert(0,str(HERE.parent/"style"))
from starter_tower import Tower, measure, render_previews
from settlement import apply_palette

class RedesignedTower(Tower):
    def build(self):
        # Low individual stone footings, no broad raised display plinth.
        # All structural pieces stay under the stationary root.
        for x in (-.34,.34):
            for y in (-.34,.34):
                self.box("Ground-set masonry footing",(x,y,.055),(.25,.25,.11),"stone",bevel=.025)
                self.box("Post shoe",(x,y,.125),(.18,.18,.07),"stone_edge",bevel=.015)
        if self.variant=="A":
            # Open timber lookout: four inclined legs and visible tension braces.
            for x in (-1,1):
                for y in (-1,1):
                    self.beam("Tapered timber support",(x*.34,y*.34,.12),(x*.25,y*.25,.89),
                              .17,.17,"wood",bevel=.023)
            for y in (-.29,.29):
                self.beam("Diagonal brace",(-.30,y,.27),(.26,y,.76),.095,.095,"wood_dark")
            for x in (-.29,.29):
                self.beam("Cross brace",(x,-.30,.27),(x,.26,.76),.095,.095,"wood_dark")
            self.box("Heavy deck rim",(0,0,.88),(.82,.82,.13),"wood_dark",bevel=.025)
        else:
            # Compact defensive watchtower: stepped stone core, timber upper belt.
            self.box("Lower masonry core",(0,0,.25),(.64,.64,.50),"stone",bevel=.045)
            for z in (.15,.32):
                self.box("Masonry course",(0,0,z),(.69,.69,.045),"stone_edge",bevel=.009)
            self.box("Timber upper chamber",(0,0,.63),(.65,.65,.35),"wood",bevel=.035)
            self.box("Reinforced collar",(0,0,.79),(.75,.75,.08),"wood_dark",bevel=.017)
            self.box("Inset access door",(0,-.335,.57),(.25,.035,.27),"wood_dark",bevel=.012)
            for x in (-.31,.31):
                for y in (-.31,.31):
                    self.box("Corner brace",(x,y,.65),(.12,.12,.33),"wood_dark",bevel=.014)
            self.box("Heavy deck rim",(0,0,.88),(.84,.84,.13),"wood_dark",bevel=.025)
        for i in range(4):
            self.box("Deck plank",(-.30+i*.20,0,.963),(.19,.81,.045),
                     "wood_light" if i%2 else "wood",bevel=.008)
        # Low, heavy traverse ring; the weapon above it is the only yawing part.
        self.cylinder("Stationary traverse ring",(0,0,1.014),.237,.074,"metal",sides=20)
        aim=self.empty("aim_pivot",(0,0,1.051),self.root)
        self.cylinder("Moving traverse cap",(0,0,.028),.19,.065,"teal",aim,sides=20)
        recoil=self.empty("recoil_slide",(0,0,0),aim)
        self.box("Heavy launcher stock",(0,-.018,.119),(.21,.58,.15),"wood_dark",recoil,bevel=.025)
        self.box("Launcher guide",(0,-.02,.192),(.15,.52,.06),"wood_light",recoil,bevel=.012)
        self.box("Front metal jaw",(0,.23,.151),(.24,.085,.16),"metal",recoil,bevel=.014)
        self.box("Rear counterweight",(0,-.235,.17),(.23,.12,.14),"teal",recoil,bevel=.019)
        for side in (-1,1):
            self.limb(side,recoil)
            self.rope("Tension string",(side*.43,.17,.183),(0,-.17,.183),.010,recoil)
            self.cylinder("Tension wheel",(side*.132,-.17,.132),.075,.055,"metal",recoil,axis=(1,0,0),sides=20)
            self.cylinder("Wheel hub",(side*.17,-.17,.132),.034,.022,"wood_light",recoil,axis=(1,0,0),sides=12)
        self.cylinder("Loaded bolt",(0,.035,.235),.019,.43,"wood_light",recoil,axis=(0,1,0),sides=8,bevel=0)
        self.box("Bolt head",(0,.27,.235),(.06,.07,.043),"metal",recoil,bevel=.005)
        self.empty("muzzle_01",(0,.32,.235),recoil)
        self.empty("selection_anchor",(0,0,0),self.root)
        for frame,offset,tilt in [(1,0,0),(3,.008,0),(5,-.055,-.055),(8,-.028,-.022),(12,.012,.018),(17,-.004,-.005),(25,0,0)]:
            recoil.location.y=offset
            recoil.rotation_euler.x=tilt
            recoil.keyframe_insert(data_path="location",frame=frame)
            recoil.keyframe_insert(data_path="rotation_euler",frame=frame)
        recoil.animation_data.action.name="Attack"
        return aim

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--variant",choices=["A","B"],required=True)
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.render.fps=30
    scene.frame_start=1
    scene.frame_end=25
    tower=RedesignedTower(args.variant)
    tower.root.name="P8_Starter_"+args.variant
    apply_palette(tower.materials)
    aim=tower.build()
    report=measure(tower,aim)
    report.update(art_revision=4,variant_name="Open timber lookout" if args.variant=="A" else "Masonry watchtower",
                  provenance="Original P8 geometry using existing original material and launcher helpers; no third-party art",
                  review_status="PROPOSED_NOT_INTEGRATED")
    args.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.with_suffix(".blend")))
    result=bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",export_yup=True,
        export_apply=True,export_animations=True,export_cameras=False,export_lights=False)
    assert "FINISHED" in result
    args.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(args.output.parent/args.output.stem)
    print("P8_TOWER_MODEL_OK",json.dumps(report))

if __name__=="__main__":
    main()
