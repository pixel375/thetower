"""REF-03 HQ and raw warehouse, richer settlement materials, original art."""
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
        self.root.name="REF03_"+kind
        self.tiles=2 if kind=="hq" else 1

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

    def hq(self):
        self.plinth("hq")
        self.wall_body("Carved civic hall walls",(0,-.025,.137),(.345,.295),"wood_light")
        # Stone skirts, fitted timber ribs, central entrance arch.
        self.box("Stone front step",(0,.315,.138),(.29,.22,.064),"stone_edge",bevel=.017)
        self.box("Deep entrance",(0,.274,.313),(.178,.040,.30),"wood_dark",bevel=.025)
        self.arch("Sculpted entry surround",0,.309,.17,.205,.32,"wood")
        for x in (-.24,.24):
            self.window(x,.271,.365)
            self.sweep("Curved hall rib",[(x*1.35,.27,.155,.027,.024),(x*1.35,.27,.35,.028,.025),
                (x*1.22,.27,.49,.027,.024),(x*1.07,.27,.57,.024,.022)],"wood_dark",sides=8)
        for x in (-.31,.31):
            self.rock("Stone buttress",(x,.21,.18),(.075,.07,.064),3+x,"stone")
        self.curved_roof("Swept civic hall roof",0,-.025,.57,.80,.72,.20,"teal")
        # Central lantern tower with curved shoulders and distinctive crown.
        self.wall_body("Central lantern tower",(0,-.10,.65),(.14,.13),"wood")
        # Tower wall body is 0.45 high. Keep overall landmark compact.
        self.window(0,.035,.94)
        self.curved_roof("Lantern crown",0,-.10,1.08,.39,.35,.15,"wood_dark")
        self.cylinder("Flagpole",(-.055,-.10,1.28),.014,.18,"metal",sides=12,bevel=.003)
        flag=self.flag("flag_sway",(-.055,-.10,1.34))
        bell=self.pivot("bell_sway",(0,.325,.51))
        self.rings("Cast civic bell",[
            [(rad*math.cos(math.tau*j/12),rad*math.sin(math.tau*j/12),z) for j in range(12)]
            for z,rad in [(-.072,.048),(-.053,.043),(-.013,.025),(.011,.022)]
        ],"metal",bell)
        self.cylinder("Bell clapper",(0,0,-.072),.013,.034,"rope",bell,sides=10,bevel=0)
        self.empty("entry_anchor",(0,.40,.14),self.root)
        return flag,bell

    def warehouse(self):
        self.plinth("warehouse")
        # Broad, low storehouse with an arched open loading bay and deep canopy.
        self.wall_body("Storehouse back wall",(0,-.21,.14),(.32,.12),"wood_light")
        # side sections deliberately leave actual entrance gap.
        for x in (-.27,.27):
            self.sweep("Curved warehouse support",[(x,.29,.14,.060,.055),(x,.29,.32,.055,.055),
                (x*.93,.29,.49,.054,.055),(x*.75,.29,.59,.049,.051)],"wood_dark",sides=12)
            self.box("Side plank wall",(x,-.035,.33),(.12,.49,.39),"wood",bevel=.023)
            self.rock("Foundation corner",(x,.23,.155),(.065,.060,.046),x*4,"stone")
        self.curved_roof("Broad warehouse canopy",0,-.005,.56,.80,.80,.17,"teal")
        self.arch("Loading bay surround",0,.30,.15,.41,.39,"wood_light")
        for x,y,z in [(-.14,.065,.235),(.14,.035,.235),(.06,-.11,.39)]:
            self.box("Rounded storage crate",(x,y,z),(.205,.19,.19),"wood",bevel=.024)
            for dx in (-.07,.07):
                self.box("Crate band",(x+dx,y+.10,z),(.029,.018,.17),"wood_dark",bevel=.005)
        # Raw material identification: small log stock and stone heap in front.
        self.log("Stored raw timber",-.17,.27,.20,.20,.048,self.root)
        self.rock("Stored stone",(.27,.26,.18),(.078,.078,.065),4,"stone_edge")
        sign=self.pivot("sign_sway",(-.23,.34,.46))
        self.cylinder("Hanging sign cord",(0,0,-.025),.008,.05,"rope",sign,sides=8,bevel=0)
        self.box("Painted hanging storage sign",(0,0,-.075),(.105,.036,.10),"teal",sign,bevel=.013)
        self.box("Sign timber symbol",(0,.020,-.075),(.062,.010,.025),"wood_light",sign,bevel=.004)
        hook=self.pivot("loading_hook",(.16,.22,.54))
        self.cylinder("Loading hoist rope",(0,0,-.10),.009,.20,"rope",hook,sides=8,bevel=0)
        self.sweep("Loading hook",[(0,0,-.19,.012,.012),(0,0,-.23,.013,.014),
            (.022,0,-.246,.012,.012),(.038,0,-.23,.010,.011)],"metal",hook,sides=8)
        self.empty("entry_anchor",(0,.40,.14),self.root)
        return sign,hook

    def build_facility(self):
        controls=getattr(self,self.kind.replace("raw-",""))()
        self.empty("selection_anchor",(0,0,0),self.root)
        # Explicit closed three-second idle loops on two visible controls.
        for index,obj in enumerate(controls):
            axis=2 if self.kind=="hq" and index==0 else 0
            amount=.14 if index==0 else .07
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
    return {"gameplay_id":model.kind,"art_revision":2,"footprint_tiles":[model.tiles]*2,
            "tile_model_units":1.0,"bounds_min":list(lo),"bounds_max":list(hi),"triangles":tri,
            "mesh_objects":len(meshes),"material_count":len(model.materials),"clips":["Idle"],"status":"CANDIDATE",
            "provenance":"original sculpted geometry and clean R4 paint, shaped roofs and integrated foundation"}

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--kind",choices=["hq","raw-warehouse"],required=True)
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
    print("REF03_MODEL_OK",json.dumps(report))

if __name__=="__main__":
    main()
