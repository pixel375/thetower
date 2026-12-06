"""Technical rig demonstrator, not P11 production artwork. Reuse existing Blender rig/actions."""
import bpy
import math
from pathlib import Path
import sys

out=Path(sys.argv[sys.argv.index("--")+1]).resolve()
if tuple(bpy.app.version)!=(4,5,1):raise RuntimeError("Expected Blender 4.5.1")
rig=bpy.data.objects.get("MechanicalRig")
proxy=bpy.data.objects.get("QA_Proxy_DELETE_BEFORE_ART")
if rig is None or proxy is None or set(rig.data.bones.keys())!={"base","aim_pivot","recoil_slide","muzzle_01"}:raise RuntimeError("Unexpected template")
if {t.name for t in rig.animation_data.nla_tracks}!={"Idle","Attack"}:raise RuntimeError("Missing template actions")
bpy.data.objects.remove(proxy,do_unlink=True)
rig["tower_template_only"]=False
rig["tower_technical_pilot"]=True
rig["tower_production_approved"]=False
# Closed, custom stepped revolved surfaces, all assigned to exactly one mechanical joint.
# Blender +Y forward, +Z up. Engineering demonstration only.
verts=[];faces=[];materials=[];weights=[]
def lathe(bone,material,profile,center=(0,0,0),axis="z",segments=16):
    start=len(verts)
    for level,radius in profile:
        for j in range(segments):
            t=2*math.pi*j/segments
            x=radius*math.cos(t);w=radius*math.sin(t)
            xyz=(x,w,level) if axis=="z" else (x,level,-w)
            verts.append(tuple(c+v for c,v in zip(center,xyz)));weights.append(bone)
    faces.append(tuple(start+j for j in reversed(range(segments))));materials.append(material)
    for i in range(len(profile)-1):
        for j in range(segments):
            k=(j+1)%segments;lo=start+i*segments;hi=lo+segments
            faces.append((lo+j,lo+k,hi+k,hi+j));materials.append(material)
    faces.append(tuple(start+(len(profile)-1)*segments+j for j in range(segments)));materials.append(material)
# Broad grounded footing, tapered column and bearing. No base movement.
lathe("base",0,[(0,.19),(.018,.21),(.055,.21),(.078,.185),(.105,.13),(.19,.105),(.215,.13),(.235,.13)])
lathe("base",1,[(.075,.182),(.09,.175),(.102,.144)])
lathe("base",2,[(.212,.132),(.232,.132),(.24,.12)])
# Stationary in baked recoil; actual gameplay yaw belongs to aim pivot.
lathe("aim_pivot",1,[(.245,.112),(.268,.145),(.32,.15),(.383,.125),(.42,.085),(.429,.065)])
lathe("aim_pivot",0,[(.28,.108),(.33,.119),(.365,.112)],(0,0,0))
lathe("aim_pivot",2,[(-.06,.064),(.025,.064),(.065,.057)],(0,0,.33),"y")
# Sliding barrel and collar. Muzzle ring is a visible witness attached to the child joint.
lathe("recoil_slide",0,[(.015,.047),(.06,.051),(.085,.04),(.23,.029),(.285,.029)],(0,0,.33),"y")
lathe("recoil_slide",1,[(.09,.041),(.115,.041),(.13,.032)],(0,0,.33),"y")
lathe("muzzle_01",2,[(.276,.04),(.287,.046),(.309,.046),(.32,.037)],(0,0,.33),"y")
mesh=bpy.data.meshes.new("Pilot_Turret_Mesh");mesh.from_pydata(verts,[],faces);mesh.update()
obj=bpy.data.objects.new("Pilot_Turret",mesh);bpy.context.scene.collection.objects.link(obj);obj.parent=rig
for name,rgba,metal,rough in [("Dark steel",(.09,.14,.18,1),.65,.36),("Teal enamel",(.055,.32,.34,1),.28,.48),("Warm brass",(.55,.30,.09,1),.65,.38)]:
    m=bpy.data.materials.new(name);m.diffuse_color=rgba;m.use_nodes=True
    shader=m.node_tree.nodes.get("Principled BSDF");shader.inputs["Base Color"].default_value=rgba;shader.inputs["Metallic"].default_value=metal;shader.inputs["Roughness"].default_value=rough
    mesh.materials.append(m)
for poly,mat in zip(mesh.polygons,materials):poly.material_index=mat
for name in rig.data.bones.keys():
    group=obj.vertex_groups.new(name=name);indices=[i for i,w in enumerate(weights) if w==name]
    if not indices:raise RuntimeError("Unweighted joint")
    group.add(indices,1.0,"REPLACE")
mod=obj.modifiers.new("Mechanical rigid skin","ARMATURE");mod.object=rig
for v in mesh.vertices:
    if len(v.groups)!=1 or abs(v.groups[0].weight-1)>1e-6:raise RuntimeError("Invalid rigid bind")
for x in bpy.context.selected_objects:x.select_set(False)
rig.select_set(True);obj.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.context.scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(out/"turret.blend"))
if "FINISHED" not in bpy.ops.export_scene.gltf(filepath=str(out/"turret.glb"),export_format="GLB",use_selection=True,export_animations=True,export_yup=True,export_animation_mode="NLA_TRACKS",export_force_sampling=True,export_optimize_animation_size=False):raise RuntimeError("Export failed")
print("RS_PILOT_ART_OK vertices="+str(len(verts))+" materials=3",flush=True)
