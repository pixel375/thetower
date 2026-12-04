"""P8.02: three original, isolated tower-family candidate meshes."""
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

IDS=("heavy-ballista","slowing-tower","anti-air-tower")
class FamilyTower(Tower):
    def footing(self,material="stone"):
        # Four grounded shoes; no wide raised ornamental plinth.
        for x in (-.34,.34):
            for y in (-.34,.34):
                self.box("Ground-set shoe",(x,y,.055),(.25,.25,.11),material,bevel=.019)
    def build(self):
        self.footing()
        kind=self.variant
        if kind=="heavy-ballista":
            # Stout timber frame and broad crossbow, lower than the starter lookout.
            for x in (-1,1):
                for y in (-1,1):
                    self.beam("Heavy timber leg",(x*.34,y*.34,.09),(x*.27,y*.27,.65),.18,.18,"wood_dark",bevel=.018)
            for y in (-.30,.30):
                self.beam("Frame brace",(-.30,y,.17),(.27,y,.56),.12,.12,"wood")
            self.box("Reinforced platform",(0,0,.64),(.82,.82,.14),"wood",bevel=.022)
            self.cylinder("Stationary bearing",(0,0,.747),.26,.085,"metal",sides=20)
            aim=self.empty("aim_pivot",(0,0,.79),self.root)
            self.cylinder("Traverse cap",(0,0,.035),.22,.07,"metal",aim,sides=16)
            recoil=self.empty("recoil_slide",(0,0,0),aim)
            self.box("Ballista main carriage",(0,-.035,.18),(.24,.62,.18),"wood_dark",recoil,bevel=.022)
            self.box("Heavy launch rail",(0,-.02,.27),(.15,.60,.10),"wood_light",recoil)
            # Short broad limbs with angled tips; all inside the yaw envelope.
            for side in (-1,1):
                self.beam("Heavy bow inner limb",(0,.12,.28),(side*.24,.10,.28),.095,.095,"wood_light",recoil)
                self.beam("Heavy bow outer limb",(side*.24,.10,.28),(side*.405,.18,.28),.075,.075,"wood",recoil)
                self.rope("Tension cable",(side*.405,.18,.28),(0,-.19,.28),.012,recoil)
                self.cylinder("Winch wheel",(side*.155,-.18,.18),.10,.055,"metal",recoil,axis=(1,0,0),sides=16)
            self.box("Upper loading guide",(0,-.15,.36),(.16,.23,.11),"metal",recoil)
            self.cylinder("Loaded heavy bolt",(0,.04,.335),.025,.46,"wood_light",recoil,axis=(0,1,0),sides=8,bevel=0)
            self.box("Bolt point",(0,.29,.335),(.07,.07,.06),"metal",recoil)
            self.empty("muzzle_01",(0,.345,.335),recoil)
        elif kind=="slowing-tower":
            # Mechanical cooling column, contrasting blue focusing head.
            self.box("Low machine housing",(0,0,.22),(.69,.69,.34),"metal",bevel=.037)
            self.cylinder("Fixed cooling column",(0,0,.53),.24,.42,"metal",sides=16)
            for z in (.40,.52,.64):
                self.cylinder("Cooling fin",(0,0,z),.31,.055,"teal",sides=16)
            for x in (-.33,.33):
                self.box("Side coolant housing",(x,0,.29),(.16,.40,.27),"teal",bevel=.02)
            self.cylinder("Stationary collar",(0,0,.79),.29,.12,"metal",sides=20)
            aim=self.empty("aim_pivot",(0,0,.85),self.root)
            self.cylinder("Moving collar",(0,0,.045),.22,.09,"teal",aim,sides=16)
            recoil=self.empty("recoil_slide",(0,0,0),aim)
            self.box("Emitter casing",(0,-.04,.20),(.35,.43,.29),"teal",recoil,bevel=.04)
            self.cylinder("Focusing barrel",(0,.19,.22),.135,.27,"metal",recoil,axis=(0,1,0),sides=16)
            self.cylinder("Blue emitter lens",(0,.334,.22),.103,.035,"teal",recoil,axis=(0,1,0),sides=16)
            self.box("Coolant cap",(0,-.08,.38),(.24,.24,.10),"stone_edge",recoil)
            self.empty("muzzle_01",(0,.365,.22),recoil)
        else:
            # Distinct elevated twin-tube anti-air silhouette on a fixed pedestal.
            self.box("Armored machinery base",(0,0,.24),(.73,.73,.38),"metal",bevel=.033)
            for x in (-.34,.34):
                self.box("Side support bracket",(x,0,.33),(.17,.56,.28),"stone_edge",bevel=.02)
            self.cylinder("Fixed traverse pedestal",(0,0,.56),.25,.38,"metal",sides=16)
            self.cylinder("Stationary traverse collar",(0,0,.80),.31,.12,"metal",sides=20)
            aim=self.empty("aim_pivot",(0,0,.86),self.root)
            self.cylinder("Moving turret base",(0,0,.05),.25,.10,"teal",aim,sides=16)
            recoil=self.empty("recoil_slide",(0,0,0),aim)
            self.box("Turret housing",(0,-.06,.19),(.43,.39,.27),"teal",recoil,bevel=.035)
            for x in (-.13,.13):
                a=Vector((x,-.08,.23));b=Vector((x,.30,.46))
                self.cylinder("Elevated twin tube",(a+b)/2,.064,(b-a).length,"metal",recoil,axis=b-a,sides=12)
                self.cylinder("Tube muzzle collar",b,.087,.075,"metal",recoil,axis=b-a,sides=12)
                self.box("Breech housing",(x,-.12,.23),(.13,.16,.17),"wood_dark",recoil)
            self.empty("muzzle_01",(.13,.33,.48),recoil)
        self.empty("selection_anchor",(0,0,0),self.root)
        for frame,offset,tilt in [(1,0,0),(3,.008,0),(5,-.055,-.035),(8,-.028,-.015),(12,.012,.012),(17,-.004,-.004),(25,0,0)]:
            recoil.location.y=offset
            recoil.rotation_euler.x=tilt
            recoil.keyframe_insert(data_path="location",frame=frame)
            recoil.keyframe_insert(data_path="rotation_euler",frame=frame)
        recoil.animation_data.action.name="Attack"
        return aim

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--variant",choices=IDS,required=True)
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.render.fps=30
    scene.frame_start=1
    scene.frame_end=25
    tower=FamilyTower(args.variant)
    tower.root.name="P8_"+args.variant
    apply_palette(tower.materials)
    aim=tower.build()
    report=measure(tower,aim)
    report.update(art_revision=4,gameplay_preview_id=args.variant,variant_name=args.variant,
        provenance="Original P8 candidate geometry using original reference helpers; no third-party art",
        review_status="PROPOSED_NOT_INTEGRATED")
    args.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.with_suffix(".blend")))
    result=bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",export_yup=True,export_apply=True,
        export_animations=True,export_cameras=False,export_lights=False)
    assert "FINISHED" in result
    args.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(args.output.parent/args.output.stem)
    print("P8_FAMILY_MODEL_OK",json.dumps(report))

if __name__=="__main__":
    main()
