"""Blender 4.5.1: provisional mechanical rest rigs, never production models."""
import argparse
import json
import math
from pathlib import Path
import sys
import bpy
from mathutils import Vector

HERE=Path(__file__).resolve().parent

def layout(family):
    # Local offsets expressed in exported glTF axes (+Y up, -Z forward), meters.
    p={}
    def put(n,x,y,z):p[n]=(x,y,z)
    if family in ("quadruped","multiped"):
        put("chassis",0,.25,0)
        ends={"front":-.18,"rear":.18} if family=="quadruped" else {"front":-.24,"middle":0,"rear":.24}
        for end,z in ends.items():
            for side,x in (("L",-.14),("R",.14)):
                prefix=end+"."+side
                put(prefix+".hip",x,0,z)
                bend=.04 if z<0 else -.04 if z>0 else 0
                put(prefix+".knee",0,-.11,bend)
                put(prefix+".ankle",0,-.11,-bend)
    elif family=="biped":
        put("body",0,.5,0);put("head",0,.25,0)
        for side,x in (("L",-.12),("R",.12)):
            put("hip-"+side,x,0,0);put("knee-"+side,0,-.23,.03);put("ankle-"+side,0,-.23,-.03)
            put("shoulder-"+side,x*1.5,.16,0);put("elbow-"+side,x,-.15,0);put("hand-"+side,0,-.15,0)
    elif family=="wheels":
        put("chassis",0,.15,0)
        for end,z in (("front",-.2),("rear",.2)):
            for side,x in (("L",-.17),("R",.17)):put(end+"-"+side+"-wheel",x,-.08,z)
    elif family=="tracked":
        put("chassis",0,.18,0);put("track.L",-.18,-.1,0);put("track.R",.18,-.1,0)
    elif family=="flying":
        put("chassis",0,.3,0);put("propulsion.L",-.2,0,0);put("propulsion.R",.2,0,0)
    elif family=="turret":
        put("base",0,0,0);put("aim_pivot",0,.25,0);put("recoil_slide",0,.08,-.05);put("muzzle_01",0,0,-.25)
    elif family=="industrial":
        put("base",0,0,0);put("work_pivot",0,.2,0);put("tool",0,.06,-.24)
    elif family=="rotary":
        put("base",0,0,0);put("rotor",0,.18,0)
    elif family=="piston":
        put("base",0,0,0);put("piston_rod",0,.2,0)
    else:raise ValueError("Unknown family")
    return p

def to_blender(v):
    return Vector((v[0],-v[2],v[1]))

def build(family,out,scale,animated=False):
    offsets=layout(family["id"])
    joints=family["joints"]
    names={j["name"] for j in joints}
    if set(offsets)!=names or len(names)!=len(joints):raise ValueError("Layout/contract mismatch")
    world={}
    pending=list(joints)
    while pending:
        ready=[j for j in pending if j["parent"] is None or j["parent"] in world]
        if not ready:raise ValueError("Invalid hierarchy")
        for j in ready:
            n=j["name"];parent=j["parent"]
            world[n]=to_blender(offsets[n])*scale+(world[parent] if parent else Vector((0,0,0)))
            pending.remove(j)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.unit_settings.system='METRIC'
    scene.unit_settings.scale_length=1
    arm=bpy.data.armatures.new("MechanicalRig")
    rig=bpy.data.objects.new("MechanicalRig",arm)
    scene.collection.objects.link(rig);bpy.context.view_layer.objects.active=rig;rig.select_set(True)
    rig.show_in_front=True
    rig["tower_family"]=family["id"];rig["tower_template_only"]=True
    rig["tower_axes"]="Blender +Z up, +Y forward; GLB +Y up, -Z forward"
    bpy.ops.object.mode_set(mode='EDIT')
    for j in joints:
        b=arm.edit_bones.new(j["name"]);b.head=world[j["name"]]
        # Fixed nonzero tail and consistent rest basis, not anatomical hinge axes.
        b.tail=b.head+Vector((0,0,.05*scale));b.roll=0
    for j in joints:
        if j["parent"] is not None:
            b=arm.edit_bones[j["name"]];b.parent=arm.edit_bones[j["parent"]];b.use_connect=False
    bpy.ops.object.mode_set(mode='OBJECT')
    # One intentionally non-artistic cube per joint; exact rigid weights.
    # Includes a tiny marker for the muzzle so exporter retains every joint.
    verts=[];faces=[]
    for j in joints:
        c=world[j["name"]];r=.012*scale;k=len(verts)
        verts.extend([tuple(c+Vector((x*r,y*r,z*r))) for x,y,z in ((-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1))])
        faces.extend([tuple(k+i for i in f) for f in ((3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7))])
    mesh=bpy.data.meshes.new("QA_ProxyMesh");mesh.from_pydata(verts,[],faces);mesh.update()
    proxy=bpy.data.objects.new("QA_Proxy_DELETE_BEFORE_ART",mesh);scene.collection.objects.link(proxy)
    proxy.parent=rig
    for i,j in enumerate(joints):
        group=proxy.vertex_groups.new(name=j["name"]);group.add(list(range(i*8,i*8+8)),1.0,'REPLACE')
    mod=proxy.modifiers.new("Rigid fixture skin",'ARMATURE');mod.object=rig
    for obj in bpy.context.selected_objects:obj.select_set(False)
    rig.select_set(True);proxy.select_set(True);bpy.context.view_layer.objects.active=rig
    if len(arm.bones)!=len(joints) or len(mesh.vertices)!=8*len(joints):raise RuntimeError("Template geometry mismatch")
    for j in joints:
        b=arm.bones[j["name"]]
        if (b.parent.name if b.parent else None)!=j["parent"] or (b.head_local-world[j["name"]]).length>1e-5:raise RuntimeError("Bone mismatch "+j["name"])
    for v in mesh.vertices:
        if len(v.groups)!=1 or abs(v.groups[0].weight-1)>1e-6 or proxy.vertex_groups[v.groups[0].group].name!=joints[v.index//8]["name"]:raise RuntimeError("Rigid proxy weight mismatch")
    if animated:
        import importlib.util
        spec=importlib.util.spec_from_file_location("tower_animation_recipes",HERE/"animation_recipes.py")
        recipes=importlib.util.module_from_spec(spec);spec.loader.exec_module(recipes)
        recipes.author(rig,family,scale)
    stem=out/family["id"]
    bpy.ops.wm.save_as_mainfile(filepath=str(stem)+".blend")
    opts=dict(filepath=str(stem)+".glb",export_format='GLB',use_selection=True,export_animations=animated,export_yup=True)
    if animated:opts.update(export_animation_mode='NLA_TRACKS',export_force_sampling=True,export_optimize_animation_size=False)
    if 'FINISHED' not in bpy.ops.export_scene.gltf(**opts):raise RuntimeError("GLB export failed")
    print("RS_TEMPLATE_GENERATED",family["id"],"bones="+str(len(joints)),flush=True)

def main():
    p=argparse.ArgumentParser();p.add_argument("--family",default="all");p.add_argument("--output",type=Path,required=True);p.add_argument("--scale",type=float,default=1);p.add_argument("--animated",action="store_true")
    args=p.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    if tuple(bpy.app.version)!=(4,5,1):raise RuntimeError("Expected Blender 4.5.1")
    if not math.isfinite(args.scale) or not .05<=args.scale<=20:raise ValueError("Scale must be 0.05–20")
    contracts=json.loads((HERE.parent/"workspace/rig_contracts.json").read_text())
    selected=[f for f in contracts["families"] if args.family in ("all",f["id"])]
    if not selected:raise ValueError("Unknown family")
    out=args.output.resolve()
    out.mkdir(parents=True,exist_ok=False)
    for f in selected:build(f,out,args.scale,args.animated)

if __name__=="__main__":main()
