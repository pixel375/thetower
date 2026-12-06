"""Static external-source optimization experiment; Blender 4.5.1.
Not rigged, not a replacement game asset. No procedural model creation.
"""
import argparse
import json
import math
from pathlib import Path
import sys
import bpy
from mathutils import Vector

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"p8_environment"))
from environment_redesign import render_previews

def triangles(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)

def bounds(obj):
    points=[obj.matrix_world@v.co for v in obj.data.vertices]
    assert points and all(math.isfinite(x) for p in points for x in p)
    lo=Vector(tuple(min(p[i] for p in points) for i in range(3)))
    hi=Vector(tuple(max(p[i] for p in points) for i in range(3)))
    return lo,hi

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--source",type=Path,required=True)
    p.add_argument("--output",type=Path,required=True)
    p.add_argument("--target",type=int,choices=[0,3000,6000,12000],required=True)
    a=p.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    assert "FINISHED" in bpy.ops.import_scene.gltf(filepath=str(a.source))
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    assert len(meshes)==1 and not any(o.type in {"CAMERA","LIGHT","ARMATURE"} for o in bpy.context.scene.objects)
    obj=meshes[0]
    obj.name="P11_Scout_Static"
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    assert triangles(obj)==254878 and obj.data.uv_layers and len(obj.data.materials)==1
    # Same normalization for all candidates. No inferred forward rotation.
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    lo,hi=bounds(obj)
    extent=hi-lo
    scale=.72/max(extent.x,extent.y)
    center=Vector(((lo.x+hi.x)*.5,(lo.y+hi.y)*.5,lo.z))
    for v in obj.data.vertices:v.co=(v.co-center)*scale
    obj.data.update()
    bpy.context.view_layer.update()
    lo0,hi0=bounds(obj)
    if a.target:
        mod=obj.modifiers.new("P11 budget trial","DECIMATE")
        mod.decimate_type="COLLAPSE"
        mod.ratio=min(1,a.target/triangles(obj))
        mod.use_collapse_triangulate=True
        bpy.ops.object.modifier_apply(modifier=mod.name)
    lo,hi=bounds(obj)
    count=triangles(obj)
    assert obj.data.uv_layers and len(obj.data.materials)==1 and count>0
    if a.target:
        assert a.target*.85<=count<=a.target*1.02,(count,a.target)
        # Avoid automatic approval; only reject obvious global silhouette loss.
        assert all(abs(lo[i]-lo0[i])<.035 and abs(hi[i]-hi0[i])<.035 for i in range(3)),(lo,hi,lo0,hi0)
    a.output.mkdir(parents=True,exist_ok=True)
    bpy.ops.file.pack_all()
    if a.target:
        bpy.ops.wm.save_as_mainfile(filepath=str(a.output/"scout.blend"))
        assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(a.output/"scout.glb"),
            export_format="GLB",export_yup=True,export_apply=True,export_animations=False,
            export_cameras=False,export_lights=False)
    report={"status":"STATIC_EXPERIMENT_NOT_RIGGED","target":a.target,"triangles":count,
            "bounds_min":list(lo),"bounds_max":list(hi),"reference_bounds_min":list(lo0),
            "reference_bounds_max":list(hi0),"uv_layers":len(obj.data.uv_layers),"materials":len(obj.data.materials)}
    (a.output/"report.json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(a.output/"views",hi0-lo0)
    print("P11_STATIC_CANDIDATE",json.dumps(report),flush=True)
if __name__=="__main__":main()
