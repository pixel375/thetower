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

def radial_body(m,name,profile,mat,parent=None,sides=12):
    return m.rings(name,[[(radius*math.cos(math.tau*k/sides),radius*math.sin(math.tau*k/sides),z)
                         for k in range(sides)] for z,radius in profile],mat,parent)

def recolor(obj,mat):
    if obj.type=="MESH":
        obj.data.materials.clear()
        obj.data.materials.append(mat)

def tower_build(industrial):
    # Replace the support architecture and launcher envelope, rather than decorate
    # the same timber trestle. Retain only the actual bow/recoil mechanism and sockets.
    m=Facility("A");extra_materials(m)
    m.root.name="REF05_R2_tower_"+("industrial" if industrial else "mechanical")
    aim=Tower.build(m);recoil=next(o for o in aim.children if o.name=="recoil_slide")
    for obj in list(m.root.children):
        if obj.type=="MESH" and not obj.name.startswith("Integrated"):
            bpy.data.objects.remove(obj,do_unlink=True)
    if industrial:
        # A tall enclosed tapered turret, broad armored shoulder and visible
        # heavy traversal collar. Cool painted steel is the dominant body material.
        radial_body(m,"Heavy masonry pedestal",[(.17,.42),(.23,.46),(.36,.40),(.42,.32)],"stone",sides=12)
        radial_body(m,"Tapered armored turret body",[(.34,.32),(.40,.34),(.78,.30),(.94,.40),(.99,.40)],"paint",sides=8)
        radial_body(m,"Broad steel shoulder ring",[(.91,.41),(.95,.46),(1.00,.46),(1.035,.38)],"steel",sides=12)
        radial_body(m,"Rotating bearing",[(1.025,.26),(1.065,.29),(1.10,.25)],"rubber",sides=20)
        for x in (-.25,.25):
            m.sweep("Raised structural armor rib",[(x,.22,.39,.043,.052),(x,.24,.55,.048,.052),(x,.25,.76,.048,.052),(x,.28,.92,.047,.055)],"steel",sides=8)
        m.box("Large forward access hatch",(0,.318,.57),(.22,.065,.29),"rubber",bevel=.025)
        m.box("Ochre access panel",(0,.356,.57),(.15,.025,.22),"brass",bevel=.018)
        aim.location.z=1.10
        # Big armored upper housing behind the curved bow, not a tiny added motor.
        m.rings("Rounded armored launcher housing",[
            [(w*math.cos(math.tau*k/12),y,h*math.sin(math.tau*k/12)+.125) for k in range(12)]
            for y,w,h in [(-.31,.115,.075),(-.25,.22,.12),(-.08,.23,.12),(.07,.16,.09)]
        ],"paint",recoil)
        for x in (-.205,.205):
            m.cylinder("Large exposed traverse actuator",(x,-.16,.115),.072,.11,"steel",recoil,axis=(1,0,0),sides=16)
        for obj in recoil.children:
            if obj.type=="MESH" and obj.name.startswith(("Bow limb","Launcher stock","Stock top")):
                recolor(obj,m.materials["steel"])
    else:
        # Low, wide stone-and-metal bastion, open front frame and prominent
        # side winding wheels. Warm ochre is a dominant material, not a trim dot.
        radial_body(m,"Octagonal masonry bastion",[(.17,.44),(.23,.47),(.39,.42),(.46,.37)],"stone",sides=8)
        radial_body(m,"Warm masonry upper band",[(.39,.43),(.43,.45),(.48,.40)],"stone_edge",sides=8)
        for x in (-.30,.30):
            m.sweep("Massive curved steel support",[(x,.18,.43,.075,.075),(x,.18,.49,.078,.078),(x*.88,.18,.58,.072,.074),(x*.72,.18,.67,.07,.07)],"steel",sides=10)
            m.beam("Rear timber support",(x,-.24,.43),(x*.8,-.20,.66),.12,.12,"wood_dark",bevel=.017)
        m.box("Broad ochre deck",(0,0,.67),(.88,.82,.11),"brass",bevel=.025)
        m.cylinder("Mechanical traverse bearing",(0,0,.745),.24,.075,"steel",sides=20)
        aim.location.z=.78
        for x in (-.30,.30):
            gear(m,"Large visible bastion winding wheel",(x,.31,.52),.145,m.root,axis=(0,1,0))
        for obj in recoil.children:
            if obj.type=="MESH" and obj.name.startswith("Bow limb"):
                recolor(obj,m.materials["brass"])
        m.box("Broad ochre launcher saddle",(0,-.08,.116),(.32,.34,.15),"brass",recoil,bevel=.025)
    # Existing recoil action stays; distinct idle movement and original muzzle socket.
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
    m.root.name="REF05_R2_lumber_"+("industrial" if industrial else "mechanical")
    m.build_facility()
    drum,hook,sled=m.controls
    # Reuse the animated loading assembly; replace the entire frame architecture.
    for obj in list(m.root.children):
        if obj.type=="MESH" and obj.name.startswith(("Continuous laminated","Portal tie","Curved outrigger","Fitted iron foot","Curved teal crown")):
            bpy.data.objects.remove(obj,do_unlink=True)
    if industrial:
        # Heavy portal crane: tall square-ish tapered steel legs, broad enclosed
        # teal overhead beam and a large side machine cabin. Logs remain visible.
        for x in (-.33,.33):
            for y in (-.24,.18):
                m.sweep("Tapered steel gantry leg",[(x,y,.14,.068,.063),(x,y,.32,.064,.06),(x*.94,y,.67,.05,.055),(x*.88,y,.91,.055,.055)],"steel",sides=8)
                m.box("Heavy crane foot",(x,y,.15),(.15,.14,.09),"paint",bevel=.016)
        m.box("Massive painted overhead gantry",(0,-.035,.93),(.78,.57,.17),"paint",bevel=.04)
        m.box("Visible steel lifting beam",(0,.24,.84),(.73,.105,.11),"steel",bevel=.022)
        m.box("Operator cabin",(-.28,-.25,.57),(.28,.29,.32),"paint",bevel=.035)
        m.box("Cabin dark glazing",(-.28,-.092,.63),(.21,.025,.16),"rubber",bevel=.02)
        m.box("Cabin bright window",(-.28,-.077,.64),(.16,.012,.11),"steel",bevel=.015)
        m.box("Large motor housing",(.25,-.25,.60),(.29,.29,.26),"paint",bevel=.035)
        m.cylinder("Motor face",(.25,-.095,.60),.10,.035,"steel",axis=(0,1,0),sides=16)
        m.box("High-visibility gantry fascia",(0,.26,.94),(.65,.055,.066),"brass",bevel=.012)
        for obj in sled.children:
            if obj.type=="MESH" and obj.name.startswith("U-shaped"):
                recolor(obj,m.materials["steel"])
    else:
        # Open A-frame with large timber-and-steel inclined legs and an
        # unmistakable exposed ochre lifting wheel. Keep negative space around logs.
        for y in (-.22,.16):
            for x in (-.34,.34):
                m.sweep("Heavy inclined timber truss",[(x,y,.14,.074,.073),(x*.87,y,.34,.071,.07),(x*.48,y,.68,.062,.062),(0,y,1.00,.062,.061)],"wood_dark",sides=10)
            m.beam("Broad ochre cross brace",(-.25,y,.49),(.25,y,.49),.084,.085,"brass",bevel=.012)
        m.box("Tall timber ridge",(0,-.03,1.01),(.16,.53,.13),"wood_light",bevel=.022)
        m.beam("Steel upper hoist beam",(0,-.28,.85),(0,.22,.85),.115,.095,"steel",bevel=.014)
        m.torus("Large exposed lifting wheel",(0,.22,.73),.18,.027,"brass",m.root)
        for a in range(4):
            angle=math.tau*a/4
            m.beam("Prominent lifting wheel spoke",(0,.22,.73),(.15*math.cos(angle),.22,.73+.15*math.sin(angle)),.038,.038,"steel",bevel=.007)
    # Large moving wheel on the existing drum, front-facing and readable.
    gear(m,"Oversized moving winch drive",(0,.20,0),.16 if industrial else .17,drum)
    m.cylinder("Broad drive hub",(0,.22,0),.065,.035,"steel",drum,axis=(0,1,0),sides=16)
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
    return {"kind":kind,"status":"CANDIDATE","art_revision":2,"triangles":tri,"mesh_objects":len(meshes),
        "bounds_min":list(lo),"bounds_max":list(hi),"yaw_radius":radius,"clips":states,"half_width":half,
        "mapping":"art-only architectural progression study; no tier/unlock assignment"}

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
