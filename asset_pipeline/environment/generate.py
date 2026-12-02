"""REF04 environment and mechanical scout reference candidates; no game integration."""
import argparse
import json
import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility, compact, render_previews
from starter_tower import rgb

KINDS=("scout","grass","path","vegetation","rock","wood","stone","copper","iron")
END=61

class Environment(Facility):
    def __init__(self,kind):
        super().__init__(kind)
        self.root.name="REF04_"+kind
        for key,color in {"grass":"829B59","grass_light":"A1B86B","leaf":"4D7954",
            "leaf_light":"75964E","leaf_dark":"365F49","path":"B49B76","path_edge":"A58A65",
            "copper":"B8784D","copper_light":"DDA675","iron":"65737D",
            "iron_light":"A6B1B5","scout_body":"617B81","scout_trim":"D6A15A","lens":"B1D8D5"}.items():
            m=bpy.data.materials.new(key);m.use_nodes=True;m.diffuse_color=rgb(color)
            p=m.node_tree.nodes.get("Principled BSDF")
            p.inputs["Base Color"].default_value=m.diffuse_color
            p.inputs["Roughness"].default_value=.86 if key not in ("scout_body","lens") else .51
            self.materials[key]=m

    def foliage(self,name,loc,radii,phase,mat):
        return self.rock(name,loc,radii,phase,mat)

    def tree(self,x,y,scale,phase):
        # Tapered curved trunk with three asymmetrical, contiguous canopy masses.
        h=.63*scale
        pts=[(x,y,0,.050*scale,.050*scale),
             (x+.018*scale,y,h*.30,.039*scale,.038*scale),
             (x-.013*scale,y,h*.63,.027*scale,.027*scale),
             (x+.015*scale,y,h*.91,.016*scale,.016*scale)]
        self.sweep("Tapered trunk",pts,"wood_dark",sides=10)
        for dx,dy,z,s,mat in [(-.08,.02,.77,.15,"leaf_dark"),(.08,-.025,.88,.16,"leaf"),(0,.018,1.04,.145,"leaf_light")]:
            self.foliage("Sculpted canopy",(x+dx*scale,y+dy*scale,h*z),
                (s*scale,s*.88*scale,s*.94*scale),phase+z,mat)

    def tuft(self,x,y,s):
        # Three curved broad blades, not noisy alpha grass.
        for j in range(3):
            a=j*math.tau/3
            dx,dy=math.cos(a),math.sin(a)
            self.mesh("Grass blade",[(x-dy*.02*s,y+dx*.02*s,0),(x+dy*.02*s,y-dx*.02*s,0),
                (x+dx*.045*s,y+dy*.045*s,.08*s),(x+dx*.075*s,y+dy*.075*s,.045*s)],
                [(0,1,2),(1,3,2)],"grass_light",smooth=False)

    def terrain(self,path=False):
        # Flush seamless unit surface, no separate raised tile or inset platform.
        # Path is a straight representative strip, gameplay route is independent.
        verts=[(-.5,-.5,0),(.5,-.5,0),(.5,.5,0),(-.5,.5,0)]
        self.mesh("Flush grass tile",verts,[(0,1,2,3)],"grass",smooth=False)
        if path:
            # A thin layered path surface above grass, edge band tapered visually.
            self.mesh("Compacted path shoulder",[(-.36,-.5,.003),(.36,-.5,.003),(.36,.5,.003),(-.36,.5,.003)],
                [(0,1,2,3)],"path_edge",smooth=False)
            self.mesh("Compacted path center",[(-.30,-.5,.006),(.30,-.5,.006),(.30,.5,.006),(-.30,.5,.006)],
                [(0,1,2,3)],"path",smooth=False)
        for x,y in ([(-.43,-.28),(.44,.26)] if path else [(-.31,-.27),(.31,.24),(.08,-.35)]):
            self.tuft(x,y,.65)

    def deposit(self,kind):
        if kind=="wood":
            self.tree(-.17,-.12,.94,2)
            self.tree(.17,.08,.72,5)
            self.tree(-.11,.24,.48,8)
            return
        mat=kind if kind in ("copper","iron") else "stone"
        light=kind+"_light" if kind in ("copper","iron") else "stone_edge"
        for i,(x,y,z,rx,ry,rz) in enumerate([(-.16,-.09,.18,.22,.19,.18),(.16,.08,.13,.20,.18,.13),
                 (-.12,.23,.095,.14,.13,.095)]):
            self.rock("Exposed bedrock",(x,y,z),(rx,ry,rz),i+1,"stone")
            if kind!="stone":
                # Rounded embedded ore masses, no identical floating crystals.
                for j in range(2):
                    self.rock("Exposed ore seam",(x+(.035 if j else -.06),y+.08,z+rz*.66),
                        (.075,.052,.045),i*3+j,mat if j else light)
        if kind=="stone":
            self.rock("Pale exposed stone",(.04,-.12,.18),(.14,.12,.14),7,light)

    def scout(self):
        # Rounded mechanical crawler, clearly distinct from a living creature.
        body=self.pivot("body_bob",(0,0,.23))
        rings=[]
        for y,w,h in [(-.24,.105,.075),(-.19,.175,.112),(-.06,.195,.135),(.12,.18,.12),(.22,.12,.082)]:
            rings.append([(w*math.cos(math.tau*j/16),y,h*math.sin(math.tau*j/16)) for j in range(16)])
        self.rings("Curved scout chassis",rings,"scout_body",body)
        self.box("Inset front sensor", (0,.214,.025),(.19,.065,.094),"metal",body,bevel=.023)
        self.box("Wide luminous glass visor",(0,.251,.025),(.145,.018,.047),"lens",body,bevel=.012)
        self.box("Raised armor panel",(0,-.055,.124),(.22,.23,.045),"scout_trim",body,bevel=.018)
        self.sweep("Antenna stalk",[(.075,-.12,.11,.013,.013),(.10,-.14,.20,.011,.011),
            (.11,-.15,.245,.009,.009)],"metal",body,sides=8)
        self.cylinder("Antenna cap",(.11,-.15,.25),.023,.035,"scout_trim",body,sides=12,bevel=.004)
        wheels=[]
        for x in (-.20,.20):
            self.box("Suspension housing",(x,0,.125),(.095,.41,.13),"metal",bevel=.022)
            for y in (-.15,.15):
                p=self.pivot("wheel_"+("L" if x<0 else "R")+("_rear" if y<0 else "_front"),(x,y,.12))
                self.cylinder("Rounded tread",(0,0,0),.12,.105,"metal",p,axis=(1,0,0),sides=20,bevel=.01)
                self.cylinder("Wheel hub",(math.copysign(.057,x),0,0),.068,.018,"scout_trim",p,axis=(1,0,0),sides=16,bevel=.004)
                self.box("Hub spoke",(math.copysign(.07,x),0,0),(.014,.087,.022),"wood_light",p,bevel=.003)
                wheels.append(p)
        self.empty("selection_anchor",(0,0,0),self.root)
        self.empty("hit_anchor",(0,0,.24),self.root)
        # Two looped in-place clips. Actual movement comes from the simulation.
        for obj in [body]+wheels:
            is_body=obj==body
            path="location" if is_body else "rotation_euler"
            axis=2 if is_body else 0
            baseline=getattr(obj,path)[axis]
            obj.animation_data_create()
            for name in ("Idle","Move"):
                values=([0,.008,0,-.008,0] if name=="Idle" else [0,.018,0,-.018,0]) if is_body else ([0,0,0,0,0] if name=="Idle" else [0,-math.pi/2,-math.pi,-3*math.pi/2,-math.tau])
                for frame,value in zip((1,16,31,46,END),values):
                    getattr(obj,path)[axis]=baseline+value
                    obj.keyframe_insert(data_path=path,index=axis,frame=frame)
                action=obj.animation_data.action;action.name=obj.name+"_"+name
                obj.animation_data.action=None
                track=obj.animation_data.nla_tracks.new();track.name=name
                strip=track.strips.new(name,1,action);strip.extrapolation="NOTHING";track.mute=True
            getattr(obj,path)[axis]=baseline

    def choose(self,clip):
        for obj in self.controls:
            for track in obj.animation_data.nla_tracks:
                track.mute=track.name!=clip
        bpy.context.scene.frame_set(1)

    def build(self):
        k=self.kind
        if k=="scout":self.scout()
        elif k in ("grass","path"):self.terrain(k=="path")
        elif k=="vegetation":
            self.tree(-.15,-.08,.95,1);self.tree(.18,.13,.66,4)
        elif k=="rock":
            self.rock("Large immovable boulder",(-.07,-.03,.22),(.30,.25,.22),4)
            self.rock("Small flank boulder",(.23,.17,.105),(.14,.13,.105),7,"stone_edge")
        else:self.deposit(k)

def measure(model):
    scene=bpy.context.scene; meshes=[o for o in scene.objects if o.type=="MESH"]
    lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);tri=0
    states=("Idle","Move") if model.kind=="scout" else ("Static",)
    for state in states:
        if model.kind=="scout":model.choose(state)
        for frame in range(1,END+1,2) if model.kind=="scout" else [1]:
            scene.frame_set(frame);deps=bpy.context.evaluated_depsgraph_get()
            for o in meshes:
                e=o.evaluated_get(deps);m=e.to_mesh()
                try:
                    if state==states[0] and frame==1:m.calc_loop_triangles();tri+=len(m.loop_triangles)
                    for v in m.vertices:
                        p=e.matrix_world@v.co
                        for k in range(3):lo[k]=min(lo[k],p[k]);hi[k]=max(hi[k],p[k])
                finally:e.to_mesh_clear()
    if model.kind=="scout":model.choose("Idle")
    assert max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=.501,(model.kind,lo,hi)
    assert lo.z>=-.035 and hi.z<=1.0,(model.kind,lo,hi)
    return {"kind":model.kind,"status":"CANDIDATE","art_revision":1,"triangles":tri,
        "mesh_objects":len(meshes),"bounds_min":list(lo),"bounds_max":list(hi),
        "clips":list(states) if model.kind=="scout" else [],
        "provenance":"original geometry and shared clean R4 material library",
        "mapping":"concept-only scout" if model.kind=="scout" else "visual terrain/deposit reference, not placement authority"}

def main():
    p=argparse.ArgumentParser();p.add_argument("--kind",choices=KINDS,required=True);p.add_argument("--output",type=Path,required=True)
    a=p.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene;scene.render.fps=30;scene.frame_start=1;scene.frame_end=END
    m=Environment(a.kind);m.build();report=measure(m)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(a.output.with_suffix(".blend")))
    source=report["mesh_objects"];compact(m);report=measure(m);report["source_mesh_objects"]=source
    for obj in m.controls:
        for track in obj.animation_data.nla_tracks:track.mute=False
    result=bpy.ops.export_scene.gltf(filepath=str(a.output),export_format="GLB",export_yup=True,export_apply=True,
        export_animations=True,export_animation_mode="NLA_TRACKS",export_cameras=False,export_lights=False)
    assert "FINISHED" in result
    if a.kind=="scout":m.choose("Idle")
    a.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(a.output.parent/a.output.stem)
    print("REF04_MODEL_OK",json.dumps(report))

if __name__=="__main__":main()
