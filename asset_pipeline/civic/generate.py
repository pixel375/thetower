"""A04 prototype civic structures — tower research and commander lodge."""
import argparse
import json
import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility, compact, render_previews

END=91

class Building(Facility):
    def __init__(self,kind):
        super().__init__(kind)
        self.root.name="A04_"+kind
        self.tiles=2

    def wall_body(self,name,center,radii,mat):
        x,y,z=center
        rings=[]
        for h,s in [(0,.94),(.035,1),(.40,.98),(.45,.91)]:
            ring=[]
            for j in range(24):
                a=math.tau*j/24
                xx=math.copysign(abs(math.cos(a))**.37,math.cos(a))
                yy=math.copysign(abs(math.sin(a))**.37,math.sin(a))
                ring.append((x+radii[0]*s*xx,y+radii[1]*s*yy,z+h))
            rings.append(ring)
        return self.rings(name,rings,mat)

    def curved_roof(self,name,cx,cy,z,width,depth,rise,mat):
        # Broad curved gable; true single mesh with thick swept eaves, not paired cubes.
        profile=[]
        for i in range(17):
            t=-1+2*i/16
            profile.append((cx+t*width*.5,z+rise*(1-abs(t)**1.35)))
        profile += [(x,zz-.042) for x,zz in reversed(profile)]
        rings=[]
        for y,scale in [(cy-depth/2,.97),(cy-depth/2+.022,1),(cy+depth/2-.022,1),(cy+depth/2,.97)]:
            rings.append([(cx+(x-cx)*scale,y,zz) for x,zz in profile])
        under="roof_dark" if mat=="teal" else "clay"
        self.rings(name,rings,under,smooth=False)
        # Broad, overlapping hand-laid roof shakes. Each course follows the
        # curved gable and has a slight rounded leading edge. Model real broad
        # material divisions rather than painting many thin parallel lines.
        for side in (-1,1):
            for row in range(3):
                t0=row/3; t1=min(1,(row+1)/3+.035)
                offset=.010+.006*(2-row)
                for col in range(3):
                    y0=cy-depth*.48+depth*.96*col/3
                    y1=cy-depth*.48+depth*.96*(col+1)/3-.009
                    cross=[]
                    for yy in (y0,y0+.008,y1-.008,y1):
                        pts=[]
                        for k in range(5):
                            t=t0+(t1-t0)*k/4
                            xx=cx+side*width*.5*t
                            zz=z+rise*(1-t**1.35)+offset
                            pts.append((xx,yy,zz))
                        pts += [(xx,yy,zz-.012) for xx,yy,zz in reversed(pts)]
                        cross.append(pts)
                    if mat=="teal":
                        tile_mat=["roof","roof_light","roof","roof_dark"][(row*7+col*3+(1 if side==1 else 0))%4]
                    else:
                        tile_mat="clay_light" if (row+col)%3==0 else "clay"
                    self.rings(name+" broad shake",cross,tile_mat,smooth=False)
        self.sweep(name+" front fascia",[(x,cy+depth/2,zz-.014,.023,.018) for x,zz in profile[:17]],"wood_dark",sides=8)
        self.sweep(name+" rear fascia",[(x,cy-depth/2,zz-.014,.019,.016) for x,zz in profile[:17]],"wood_dark",sides=8)
        self.beam("Ridge cap",(cx,cy-depth*.49,z+rise+.012),(cx,cy+depth*.49,z+rise+.012),.045,.035,"wood_light",bevel=.012)

    def arch(self,name,cx,y,z,w,h,mat):
        pts=[(cx-w*.5,y,z,.027,.028),(cx-w*.5,y,z+h*.55,.027,.028),
             (cx-w*.37,y,z+h*.84,.027,.028),(cx,y,z+h,.027,.028),
             (cx+w*.37,y,z+h*.84,.027,.028),(cx+w*.5,y,z+h*.55,.027,.028),(cx+w*.5,y,z,.027,.028)]
        self.sweep(name,pts,mat,sides=10)

    def window(self,x,y,z):
        self.box("Recessed glazed opening",(x,y,z),(.105,.023,.106),"metal",bevel=.015)
        self.box("Glazing teal reflection",(x,y+.013,z+.005),(.080,.012,.076),"teal",bevel=.010)
        self.box("Window mullion",(x,y+.023,z),(.012,.011,.080),"wood_light",bevel=.002)
        self.box("Window sill",(x,y+.025,z-.058),(.125,.049,.021),"wood_dark",bevel=.006)

    def flag(self,kind,loc):
        p=self.pivot(kind,loc)
        # Short draped pennant, thickened flowing sheet, not a rigid rectangle.
        rings=[]
        for i in range(9):
            t=i/8
            x=.19*t
            y=.022*math.sin(t*math.pi*1.35)
            h=.083*(1-.60*t)
            rings.append([(x,y-.004,-h*.5),(x,y+.004,-h*.5),(x,y+.004,h*.5),(x,y-.004,h*.5)])
        self.rings("Wavy painted pennant",rings,"teal",p)
        return p

    def tower_research(self):
        self.plinth("hq")
        # Wide workshop with open testing bay and arched canopy.
        self.wall_body("Research workshop masonry rear",(-.09,-.21,.14),(.31,.12),"stone")
        self.wall_body("Timber tool room",(-.27,-.07,.14),(.13,.24),"wood_light")
        self.curved_roof("Research workshop roof",-.25,-.10,.58,.34,.67,.17,"teal")
        for x in (.03,.33):
            self.sweep("Curved open testing frame",[(x,-.24,.14,.042,.041),(x,-.24,.40,.043,.042),(x,-.24,.62,.045,.045)],"wood_dark",sides=10)
            self.beam("Testing frame roof brace",(x,-.24,.62),(x,.20,.62),.075,.07,"wood",bevel=.012)
        self.curved_roof("Open testing shelter",.19,-.02,.64,.43,.50,.13,"teal")
        self.box("Experiment workbench",(.17,.17,.26),(.36,.25,.12),"wood_dark",bevel=.024)
        for x in (.045,.295):
            self.box("Workbench stone foot",(x,.17,.16),(.072,.14,.10),"stone_edge",bevel=.010)
        # Recognizable large testing apparatus and swinging indicator, with visible movement.
        rotor=self.pivot("test_wheel",(.19,.22,.44))
        self.torus("Research calibration rim",(0,0,0),.105,.021,"metal",rotor)
        for a in range(4):
            angle=math.tau*a/4
            self.beam("Calibration spoke",(0,0,0),(.086*math.cos(angle),0,.086*math.sin(angle)),.022,.024,"wood_light",rotor,bevel=.005)
        self.cylinder("Calibration axle",(0,0,0),.036,.05,"metal",rotor,axis=(0,1,0),sides=16)
        indicator=self.pivot("indicator_sway",(-.27,.23,.57))
        self.box("Hanging research marker",(0,0,-.065),(.12,.045,.12),"teal",indicator,bevel=.013)
        self.beam("Marker crosspiece",(-.043,.027,-.065),(.043,.027,-.065),.022,.013,"wood_light",indicator,bevel=.004)
        self.box("Rolled plans",(-.27,.24,.24),(.15,.13,.19),"wood",bevel=.025)
        self.empty("entry_anchor",(.18,.40,.14),self.root)
        return rotor,indicator

    def commanders(self):
        self.plinth("hq")
        # A civic lodge, not an HQ clone: two low wings and a broad open
        # meeting entrance with warm terracotta roofs and paired banners.
        for x in (-.25,.25):
            self.wall_body("Rounded lodge wing",(x,-.06,.14),(.14,.255),"wood_light")
            self.box("Masonry wing sill",(x,.14,.18),(.24,.13,.10),"stone_edge",bevel=.02)
            self.window(x,.195,.40)
            self.curved_roof("Warm lodge wing roof",x,-.06,.58,.32,.62,.15,"wood_dark")
        self.wall_body("Rear meeting chamber",(0,-.25,.14),(.17,.10),"wood")
        self.curved_roof("Central lodge entrance crown",0,-.035,.64,.36,.48,.13,"teal")
        self.arch("Open ceremonial entrance",0,.19,.15,.24,.42,"wood_dark")
        self.box("Civic steps",(0,.32,.14),(.30,.16,.06),"stone",bevel=.016)
        for x in (-.17,.17):
            self.cylinder("Banner pole",(x,.25,.54),.014,.72,"wood_dark",sides=12)
        flags=[]
        for x,name in [(-.17,"left_standard"),(.17,"right_standard")]:
            pivot=self.pivot(name,(x,.25,.88))
            rings=[]
            for h in range(8):
                t=h/7
                z=-t*.26
                w=.063*(1-.24*t)
                y=.014*math.sin(t*math.pi*1.4)
                rings.append([(-w,y-.004,z),(w,y-.004,z),(w,y+.004,z),(-w,y+.004,z)])
            self.rings("Draped lodge standard",rings,"teal" if x<0 else "clay_light",pivot)
            self.beam("Standard crossbar",(-.085,0,0),(.085,0,0),.018,.02,"wood_light",pivot,bevel=.004)
            flags.append(pivot)
        self.empty("entry_anchor",(0,.40,.14),self.root)
        return tuple(flags)

    def build_facility(self):
        controls=getattr(self,self.kind.replace("-","_"))()
        self.empty("selection_anchor",(0,0,0),self.root)
        # Explicit closed three-second idle loops on two visible controls.
        for index,obj in enumerate(controls):
            axis=1 if self.kind=="tower-research" and index==0 else 0
            amount=.32 if self.kind=="tower-research" and index==0 else (.14 if index==0 else .09)
            for frame,value in [(1,0),(23,amount),(46,0),(69,-amount),(END,0)]:
                obj.rotation_euler[axis]=value
                obj.keyframe_insert(data_path="rotation_euler",index=axis,frame=frame)
            act=obj.animation_data.action
            act.name=obj.name+"_Idle"
            obj.animation_data.action=None
            track=obj.animation_data.nla_tracks.new()
            track.name="Idle"
            strip=track.strips.new("Idle",1,act)
            strip.extrapolation="NOTHING"
        self.root.scale=(self.tiles,)*3
        bpy.context.scene.frame_set(1)

def measure(model):
    scene=bpy.context.scene
    lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);tri=0
    meshes=[o for o in scene.objects if o.type=="MESH"]
    for frame in range(1,END+1):
        scene.frame_set(frame)
        deps=bpy.context.evaluated_depsgraph_get()
        for obj in meshes:
            e=obj.evaluated_get(deps);m=e.to_mesh()
            try:
                if frame==1:
                    m.calc_loop_triangles();tri+=len(m.loop_triangles)
                for v in m.vertices:
                    p=e.matrix_world@v.co
                    for k in range(3):
                        lo[k]=min(lo[k],p[k]);hi[k]=max(hi[k],p[k])
            finally: e.to_mesh_clear()
    scene.frame_set(1)
    assert abs(lo.z)<.002 and max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=model.tiles*.5,(lo,hi)
    assert .6 <= hi.z <= (2.90 if model.tiles==2 else 1.15),(lo,hi)
    return {"gameplay_id":model.kind,"art_revision":1,"footprint_tiles":[model.tiles]*2,
            "tile_model_units":1.0,"bounds_min":list(lo),"bounds_max":list(hi),"triangles":tri,
            "mesh_objects":len(meshes),"material_count":len(model.materials),"clips":["Idle"],"status":"CANDIDATE",
            "provenance":"original sculpted geometry and clean R4 paint, shaped roofs and integrated foundation"}

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--kind",choices=["tower-research","commanders"],required=True)
    p.add_argument("--output",type=Path,required=True)
    args=p.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene;scene.render.fps=30;scene.frame_start=1;scene.frame_end=END
    model=Building(args.kind);model.build_facility()
    report=measure(model)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.with_suffix(".blend")))
    source_count=report["mesh_objects"]
    compact(model);report=measure(model);report["source_mesh_objects"]=source_count
    result=bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",
        export_yup=True,export_apply=True,export_animations=True,export_animation_mode="NLA_TRACKS",
        export_cameras=False,export_lights=False)
    assert "FINISHED" in result
    args.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    # Framing: original matched camera fixture with larger HQ-specific framing.
    # Temporarily scale only for isolated thumbnail render; actual exported scale unchanged.
    if model.tiles==2:
        model.root.scale=(1,1,1)
    render_previews(args.output.parent/args.output.stem)
    print("A04_CIVIC_MODEL_OK",json.dumps(report))

if __name__=="__main__":
    main()
