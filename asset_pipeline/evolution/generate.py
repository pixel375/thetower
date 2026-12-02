"""REF05: additive mechanical/industrial variants; no gameplay tier assignments."""
import argparse
import json
import math
import sys
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector
HERE=Path(__file__).resolve()
sys.path.insert(0,str(HERE.parents[1]/"extraction"))
from generate import Facility, compact, render_previews
from starter_tower import Tower, rgb
from settlement import apply_palette, packed_png

KINDS=("tower-mechanical","tower-industrial","lumber-mechanical","lumber-industrial")
END=91

def extra_materials(model):
    for key,color,metal in [("brass","B48B50",.32),("steel","657C80",.38),("paint","397C80",.12),("rubber","3A4140",0)]:
        m=bpy.data.materials.new(key);m.use_nodes=True;m.diffuse_color=rgb(color)
        p=m.node_tree.nodes.get("Principled BSDF")
        p.inputs["Base Color"].default_value=m.diffuse_color
        p.inputs["Metallic"].default_value=metal;p.inputs["Roughness"].default_value=.68
        model.materials[key]=m

def gear(model,name,loc,radius,parent,axis=(0,1,0)):
    # A single shaped toothed wheel with a continuous rim; no separate blocks.
    n=48; verts=[]
    for z in (-.012,.012):
        for i in range(n):
            a=math.tau*i/n; r=radius*(1 if i%4 in (1,2) else .85)
            verts.append((r*math.cos(a),r*math.sin(a),z))
    faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]
    for i in range(n):faces.append((i,(i+1)%n,(i+1)%n+n,i+n))
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
    model.finish(obj,name,loc,"brass",parent,.004)
    obj.rotation_euler=Vector(axis).to_track_quat("Z","Y").to_euler()
    return obj

def track(obj,name,action):
    obj.animation_data.action=None
    t=obj.animation_data.nla_tracks.new();t.name=name
    strip=t.strips.new(name,1,action);strip.extrapolation="NOTHING";t.mute=True

def tower_build(industrial):
    m=Tower("A");apply_palette(m.materials);extra_materials(m)
    m.root.name="REF05_tower_"+("industrial" if industrial else "mechanical")
    aim=m.build(); recoil=next(o for o in aim.children if o.name=="recoil_slide")
    # Keep every original timber structural member, bow and deck.
    for x in (-.29,.29):
        for y in (-.29,.29):
            m.box("Fitted steel joint collar",(x,y,.70),(.154,.154,.065),"steel",bevel=.012)
    gear(m,"Launcher winding gear",(.135,-.17,.125),.075,recoil,axis=(1,0,0))
    gear(m,"Launcher reduction gear",(-.135,-.17,.125),.075,recoil,axis=(1,0,0))
    if industrial:
        for x in (-.29,.29):
            m.beam("Bolted side reinforcement",(x,-.25,.29),(x,.25,.69),.045,.038,"steel",bevel=.008)
        m.box("Compact protected drive",(0,-.18,.120),(.22,.19,.13),"paint",recoil,bevel=.023)
        m.cylinder("Drive end cap",(0,-.281,.120),.068,.034,"steel",recoil,axis=(0,1,0),sides=20)
        for x in (-.12,.12):
            m.cylinder("Drive housing fastener",(x,-.18,.19),.017,.014,"brass",recoil,sides=12,bevel=0)
    # Reuse the actual Attack clip; add a restrained closed idle tilt to the same assembly.
    attack=recoil.animation_data.action
    track(recoil,"Attack",attack)
    for frame,angle in [(1,0),(23,.018),(46,0),(69,-.018),(END,0)]:
        recoil.location=(0,0,0);recoil.rotation_euler.x=angle
        recoil.keyframe_insert(data_path="location",frame=frame)
        recoil.keyframe_insert(data_path="rotation_euler",frame=frame)
    idle=recoil.animation_data.action;idle.name="recoil_Idle";track(recoil,"Idle",idle)
    m.controls=[aim,recoil]
    return m,["Idle","Attack"],aim

def lumber_build(industrial):
    m=Facility("lumber");extra_materials(m)
    m.root.name="REF05_lumber_"+("industrial" if industrial else "mechanical")
    m.build_facility()
    drum=m.controls[0]
    # Keep original arched timber portal, suspended hook and sled.
    gear(m,"Winch toothed drive",(0,-.104,0),.108,drum)
    m.cylinder("Steel axle collar",(0,-.128,0),.047,.033,"steel",drum,axis=(0,1,0),sides=20)
    for x in (-.33,.33):
        m.box("Reinforced arch shoe",(x,-.24,.18),(.13,.13,.09),"steel",bevel=.018)
    if industrial:
        # Motor and power-transfer enclosure fitted to the rear arch, not a new facility.
        m.box("Rounded motor shell",(-.22,-.305,.43),(.22,.20,.18),"paint",bevel=.033)
        m.cylinder("Motor end cap",(-.22,-.408,.43),.077,.037,"steel",axis=(0,1,0),sides=20)
        for z in (.395,.43,.465):
            m.box("Cooling fin",(-.22,-.306,z),(.238,.15,.016),"steel",bevel=.004)
        m.beam("Motor coupling",(-.22,-.205,.43),(-.245,-.095,.46),.055,.055,"steel")
        for x in (-.025,.27):
            m.beam("Steel sled wear rail",(x,-.31,.170),(x,.28,.170),.025,.024,"steel",bevel=.005)
    return m,["Idle","Work","Blocked"],None

def choose(model,state):
    for obj in model.controls:
        if obj.animation_data:
            for t in obj.animation_data.nla_tracks:t.mute=t.name!=state
    bpy.context.scene.frame_set(1)

def measure(model,kind,states,aim):
    scene=bpy.context.scene
    meshes=[o for o in scene.objects if o.type=="MESH"]
    lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);tri=0;radius=0
    rotating=set(aim.children_recursive) if aim else set()
    for state in states:
        choose(model,state)
        end=25 if state=="Attack" else END
        for frame in range(1,end+1):
            scene.frame_set(frame);deps=bpy.context.evaluated_depsgraph_get()
            for o in meshes:
                e=o.evaluated_get(deps);mesh=e.to_mesh()
                try:
                    if state==states[0] and frame==1:
                        mesh.calc_loop_triangles();tri+=len(mesh.loop_triangles)
                    for v in mesh.vertices:
                        p=e.matrix_world@v.co
                        for k in range(3):lo[k]=min(lo[k],p[k]);hi[k]=max(hi[k],p[k])
                        if o in rotating:radius=max(radius,math.hypot(p.x,p.y))
                finally:e.to_mesh_clear()
    choose(model,"Idle")
    half=.55 if aim else .5
    assert abs(lo.z)<.002 and max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y),radius)<=half,(kind,lo,hi,radius)
    assert hi.z<=(1.45 if aim else 1.15),(kind,hi)
    return {"kind":kind,"status":"CANDIDATE","art_revision":1,"triangles":tri,"mesh_objects":len(meshes),
        "bounds_min":list(lo),"bounds_max":list(hi),"yaw_radius":radius,"clips":states,"half_width":half,
        "mapping":"art-only additive technology study; no tier/unlock assignment"}

# Approximate linear-RGB color-vision simulations (full dichromacy endpoints).
MATRICES={
 "gray":((.2126,.7152,.0722),)*3,
 "protan":((.152286,1.052583,-.204868),(.114503,.786281,.099216),(-.003882,-.048116,1.051998)),
 "deutan":((.367322,.860646,-.227968),(.280085,.672501,.047413),(-.011820,.042940,.968881)),
 "tritan":((1.255528,-.076749,-.178779),(-.078411,.930809,.147602),(.004733,.691367,.303900))}
def icon_variants(folder):
    for size in (32,64):
        image=bpy.data.images.load(str(folder/f"icon{size}.png"),check_existing=False)
        pixels=np.array(image.pixels[:],dtype=np.float32).reshape(size,size,4)
        assert np.count_nonzero(pixels[:,:,3]>.5)>size*size*.06, "Icon too small or empty"
        for name,matrix in MATRICES.items():
            transformed=pixels.copy()
            transformed[:,:,:3]=np.clip(pixels[:,:,:3]@np.array(matrix).T,0,1)
            result=bpy.data.images.new(f"{name}_{size}",width=size,height=size,alpha=True)
            result.pixels.foreach_set(transformed.ravel())
            result.filepath_raw=str(folder/f"icon{size}_{name}.png")
            result.file_format="PNG";result.save()
            bpy.data.images.remove(result)
        bpy.data.images.remove(image)

def main():
    p=argparse.ArgumentParser();p.add_argument("--kind",choices=KINDS,required=True);p.add_argument("--output",type=Path,required=True)
    a=p.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene;scene.render.fps=30;scene.frame_start=1;scene.frame_end=END
    model,states,aim=(tower_build if a.kind.startswith("tower") else lumber_build)(a.kind.endswith("industrial"))
    report=measure(model,a.kind,states,aim)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(a.output.with_suffix(".blend")))
    source=report["mesh_objects"];compact(model);report=measure(model,a.kind,states,aim);report["source_mesh_objects"]=source
    for obj in model.controls:
        if obj.animation_data:
            for t in obj.animation_data.nla_tracks:t.mute=False
    result=bpy.ops.export_scene.gltf(filepath=str(a.output),export_format="GLB",export_yup=True,
        export_apply=True,export_animations=True,export_animation_mode="NLA_TRACKS",export_cameras=False,export_lights=False)
    assert "FINISHED" in result
    choose(model,"Idle")
    a.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    folder=a.output.parent/a.output.stem
    render_previews(folder);icon_variants(folder)
    print("REF05_MODEL_OK",json.dumps(report))

if __name__=="__main__":main()
