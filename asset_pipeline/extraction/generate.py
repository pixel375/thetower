"""REF-02 one-tile extraction reference studies, original art only."""
import argparse
import json
import math
from pathlib import Path
import sys
import bpy
from mathutils import Vector

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"reference"))
from starter_tower import Tower, render_previews

class Facility(Tower):
    def __init__(self, kind):
        super().__init__(kind)
        self.root.name="REF02_"+kind
        self.kind=kind

    def base(self):
        self.box("Rounded stone pad",(0,0,.055),(.94,.94,.11),"stone",bevel=.03)
        self.box("Stone cap",(0,0,.115),(.89,.89,.045),"stone_edge",bevel=.012)

    def roof(self, center, width, depth):
        x,y,z=center
        # Two broad sloping panels with softened eaves and a ridge.
        for side in (-1,1):
            o=self.box("Sloping timber canopy",(x+side*width*.24,y,z),(.55*width,depth,.055),"wood_light",bevel=.016)
            o.rotation_euler.y=side*.36
        self.box("Roof ridge",(x,y,z+.094),(.075,depth,.055),"wood_dark",bevel=.012)

    def log(self, x,y,z,length,radius):
        self.cylinder("Harvested timber",(x,y,z),radius,length,"wood_dark",axis=(0,1,0),sides=20,bevel=.008)
        for side in (-1,1):
            self.cylinder("Cut end grain",(x,y+side*(length/2+.002),z),radius*.84,.009,"wood_light",axis=(0,1,0),sides=20,bevel=0)
            self.cylinder("Heartwood",(x,y+side*(length/2+.007),z),radius*.40,.004,"wood",axis=(0,1,0),sides=12,bevel=0)

    def stone(self,name,loc,size,phase):
        # Rounded irregular rock with varied rings, no copied texture or primitive faceting.
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8,radius=1)
        o=bpy.context.object
        for v in o.data.vertices:
            v.co *= 1+.09*math.sin(v.co.x*7+phase)*math.cos(v.co.y*5+v.co.z*3)
            v.co.x*=size[0]
            v.co.y*=size[1]
            v.co.z*=size[2]
        self.finish(o,name,loc,"stone",self.root,0)
        for p in o.data.polygons:
            p.use_smooth=True

    def lumber(self):
        self.base()
        # Half-open forestry shed with visible log handling, not a sawmill.
        for x in (-.32,.08):
            for y in (-.30,.28):
                self.box("Canopy post",(x,y,.43),(.087,.087,.62),"wood",bevel=.014)
        for y in (-.30,.28):
            self.beam("Gable tie",(-.36,y,.70),(.12,y,.70),.085,.075,"wood_dark")
        self.box("Backboard",(-.13,-.315,.42),(.43,.065,.48),"wood",bevel=.02)
        self.roof((-.12,-.015,.775),.51,.70)
        for y in (-.24,.24):
            self.beam("Log cradle",(.15,y,.17),(.40,y,.23),.062,.065,"wood_dark")
        self.log(.23,.06,.205,.49,.07)
        self.log(.37,.06,.205,.49,.065)
        self.log(.30,.04,.326,.43,.066)
        # Compact winch with rope drum and rotating handle.
        self.box("Winch stand",(-.13,.19,.25),(.24,.21,.26),"wood_dark",bevel=.021)
        self.box("Winch bearing",(-.13,.19,.395),(.25,.17,.09),"teal",bevel=.016)
        pivot=self.empty("work_pivot",(-.13,.22,.445),self.root)
        self.cylinder("Rope drum",(0,0,0),.083,.14,"rope",pivot,axis=(0,1,0),sides=24)
        for y in (-.082,.082):
            self.cylinder("Winch flange",(0,y,0),.105,.027,"metal",pivot,axis=(0,1,0),sides=24)
        self.beam("Crank arm",(0,.106,0),(.11,.106,0),.042,.036,"metal",pivot)
        self.cylinder("Crank grip",(.11,.15,0),.035,.075,"wood_light",pivot,axis=(0,1,0),sides=16)
        # Visible stationary line guide; no actual logistics or resource depletion.
        self.empty("work_anchor",(-.13,.22,.445),self.root)
        return pivot

    def quarry(self):
        self.base()
        # Low masonry sorting pad, reinforced timber derrick, visible rock load.
        for x in (-.32,.32):
            self.box("Quarry wall",(x,-.20,.225),(.15,.46,.20),"stone",bevel=.024)
            self.box("Wall coping",(x,-.20,.335),(.17,.47,.055),"stone_edge",bevel=.014)
        for x,y,z,s in [(-.25,.19,.22,(.12,.11,.10)),(-.10,.31,.225,(.13,.10,.11)),
                         (-.28,.33,.26,(.09,.09,.08)),(.06,.29,.205,(.09,.09,.09))]:
            self.stone("Sorted rough stone",(x,y,z),s,x*17+y*3)
        for x in (-.25,.25):
            self.beam("Derrick leg",(x,-.31,.14),(x,-.15,.67),.09,.09,"wood",bevel=.017)
            self.beam("Derrick rear brace",(x,.10,.15),(x,-.15,.60),.075,.075,"wood_dark")
        self.box("Crosshead",(0,-.15,.675),(.60,.13,.12),"wood_dark",bevel=.018)
        self.cylinder("Hinge pin",(0,-.15,.69),.046,.37,"metal",axis=(1,0,0),sides=20)
        pivot=self.empty("work_pivot",(0,-.15,.69),self.root)
        self.beam("Rock breaker lever",(0,-.13,0),(0,.40,0),.108,.105,"wood",pivot,bevel=.018)
        self.box("Stone hammer head",(0,.37,-.085),(.18,.16,.16),"stone_edge",pivot,bevel=.028)
        self.box("Hammer iron shoe",(0,.37,-.165),(.15,.13,.035),"metal",pivot,bevel=.007)
        self.box("Lever counterweight",(0,-.12,.065),(.15,.14,.14),"stone",pivot,bevel=.027)
        self.box("Sorting tray",(.22,.20,.165),(.32,.32,.07),"wood_dark",bevel=.016)
        for x in (.07,.37):
            self.box("Tray side",(x,.20,.22),(.038,.32,.12),"wood_light",bevel=.008)
        self.stone("Stone at work point",(0,.23,.22),(.11,.105,.095),2)
        self.empty("work_anchor",(0,.23,.32),self.root)
        return pivot

    def build_facility(self):
        pivot=getattr(self,self.kind)()
        self.empty("selection_anchor",(0,0,0),self.root)
        # One closed work cycle, use quarter steps for rotating drum to preserve
        # rotation during glTF quaternion sampling. Idle/blocked are preview poses.
        if self.kind=="lumber":
            axis=1
            keys=[(1,0),(16,math.pi/2),(31,math.pi),(46,3*math.pi/2),(61,math.tau)]
        else:
            axis=0
            keys=[(1,0),(15,.22),(30,-.38),(40,-.35),(61,0)]
        for frame,val in keys:
            pivot.rotation_euler[axis]=val
            pivot.keyframe_insert(data_path="rotation_euler",index=axis,frame=frame)
        action=pivot.animation_data.action
        action.name="Work"
        # Blender 4.5 channelbag supports layered actions; the default eased
        # interpolation is intentional for the lever and hand-driven crank.
        return pivot

def measure(facility):
    scene=bpy.context.scene
    meshes=[o for o in scene.objects if o.type=="MESH"]
    lo=Vector((1e6,)*3); hi=Vector((-1e6,)*3)
    tris=0
    for frame in range(1,62):
        scene.frame_set(frame)
        deps=bpy.context.evaluated_depsgraph_get()
        for obj in meshes:
            e=obj.evaluated_get(deps)
            mesh=e.to_mesh()
            try:
                if frame==1:
                    mesh.calc_loop_triangles()
                    tris+=len(mesh.loop_triangles)
                for v in mesh.vertices:
                    p=e.matrix_world@v.co
                    for k in range(3):
                        lo[k]=min(lo[k],p[k]); hi[k]=max(hi[k],p[k])
            finally:
                e.to_mesh_clear()
    scene.frame_set(1)
    assert abs(lo.z)<.002 and max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=.5, (lo,hi)
    assert .55 <= hi.z <= 1.15,(lo,hi)
    return {"gameplay_id":facility.kind,"footprint_tiles":[1,1],"tile_model_units":1.0,
            "bounds_min":list(lo),"bounds_max":list(hi),"triangles":tris,"mesh_objects":len(meshes),
            "material_count":len(facility.materials),"clip":"Work","status":"CANDIDATE",
            "provenance":"original geometry and packed REF01 style textures",
            "work_state_preview":"Work loop; Idle rest; Blocked stationary mid-cycle"}

def compact(facility,pivot):
    # Preserve editable individual parts in source .blend; consolidate exported
    # static/moving pieces by parent and material, leaving named sockets intact.
    for parent in (facility.root,pivot):
        groups={}
        for obj in list(parent.children):
            if obj.type=="MESH":
                groups.setdefault(obj.data.materials[0].name,[]).append(obj)
        for mat,objects in groups.items():
            bpy.ops.object.select_all(action="DESELECT")
            for o in objects:
                o.select_set(True)
            bpy.context.view_layer.objects.active=objects[0]
            bpy.ops.object.convert(target="MESH")
            if len(objects)>1:
                bpy.ops.object.join()
            bpy.context.object.name=("Static_" if parent==facility.root else "Work_")+mat
    bpy.ops.object.select_all(action="DESELECT")

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--kind",choices=["lumber","quarry"],required=True)
    p.add_argument("--output",type=Path,required=True)
    args=p.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.render.fps=30
    scene.frame_start=1
    scene.frame_end=61
    facility=Facility(args.kind)
    pivot=facility.build_facility()
    report=measure(facility)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.with_suffix(".blend")))
    source_meshes=report["mesh_objects"]
    compact(facility,pivot)
    report=measure(facility)
    report["source_mesh_objects"]=source_meshes
    result=bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",
        export_yup=True,export_apply=True,export_animations=True,export_cameras=False,export_lights=False)
    assert "FINISHED" in result
    args.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(args.output.parent/args.output.stem)
    print("REF02_MODEL_OK",json.dumps(report))

if __name__=="__main__":
    main()
