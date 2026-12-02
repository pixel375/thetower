"""REF-02 R2: sculpted early mechanical extraction units and authored state loops."""
import argparse
import json
import math
from pathlib import Path
import sys
import bpy
import bmesh
from mathutils import Vector

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"reference"))
from starter_tower import Tower, render_previews
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"style"))
from settlement import apply_palette

CLIPS=("Idle","Work","Blocked")
END=91

class Facility(Tower):
    def __init__(self,kind):
        super().__init__(kind)
        apply_palette(self.materials)
        self.root.name="REF02_R4_"+kind
        self.kind=kind
        self.controls=[]

    def mesh(self,name,verts,faces,mat,parent=None,smooth=True):
        data=bpy.data.meshes.new(name)
        data.from_pydata(verts,[],faces)
        data.update()
        bm=bmesh.new()
        bm.from_mesh(data)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(data); bm.free()
        o=bpy.data.objects.new(name,data)
        bpy.context.collection.objects.link(o)
        self.finish(o,name,(0,0,0),mat,parent,0)
        for face in data.polygons:
            face.use_smooth=smooth
        return o

    def rings(self,name,rings,mat,parent=None,smooth=True):
        n=len(rings[0])
        verts=[v for ring in rings for v in ring]
        faces=[tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))]
        for i in range(len(rings)-1):
            for j in range(n):
                k=(j+1)%n
                faces.append((i*n+j,i*n+k,(i+1)*n+k,(i+1)*n+j))
        o=self.mesh(name,verts,faces,mat,parent,smooth)
        if mat.startswith(("wood","stone")):
            uv=o.data.uv_layers.active
            for poly in o.data.polygons:
                indices=[o.data.loops[li].vertex_index for li in poly.loop_indices]
                if len(indices)!=4 or len({k//n for k in indices})!=2:
                    continue
                seam=any(k%n==0 for k in indices) and any(k%n==n-1 for k in indices)
                for li,k in zip(poly.loop_indices,indices):
                    u=(n if seam and k%n==0 else k%n)/n
                    uv.data[li].uv=(u,k//n/max(1,len(rings)-1))
        return o

    def sweep(self,name,points,mat,parent=None,axis="Y",sides=10):
        # Continuous variable-width elliptical cross-section along a shaped spine.
        # points: x,y,z,half-width,half-depth. Avoid snapped-together beam segments.
        rings=[]
        for i,(x,y,z,w,d) in enumerate(points):
            before=Vector(points[max(0,i-1)][:3])
            after=Vector(points[min(len(points)-1,i+1)][:3])
            tangent=(after-before).normalized()
            side=Vector((0,1,0) if axis=="Y" else (1,0,0))
            normal=side.cross(tangent).normalized()
            center=Vector((x,y,z))
            rings.append([tuple(center+normal*(w*math.cos(math.tau*j/sides))+side*(d*math.sin(math.tau*j/sides))) for j in range(sides)])
        return self.rings(name,rings,mat,parent)

    def plinth(self,kind):
        from settlement import integrated_foundation
        integrated_foundation(self,kind)
        # Grounded, irregular small stone details establish the material edge.
        if kind=="lumber":
            for x,y in [(-.35,.15),(.31,-.25),(-.19,-.34)]:
                self.rock("Embedded yard stone",(x,y,.126),(.048,.037,.024),x*11,"stone")
        elif kind=="quarry":
            for x,y in [(-.36,.26),(.32,.26),(.26,-.33)]:
                self.rock("Embedded quarry chips",(x,y,.135),(.046,.04,.027),x*9,"stone_edge")
        elif kind=="warehouse":
            for x,y in [(-.29,.32),(.30,-.29)]:
                self.rock("Embedded yard stone",(x,y,.127),(.044,.038,.022),y*9,"stone")
 
    def rock(self,name,loc,radii,phase,mat="stone"):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,radius=1)
        o=bpy.context.object
        for v in o.data.vertices:
            co=v.co
            shape=1+.13*math.sin(co.x*5+co.z*3+phase)*math.cos(co.y*4-phase)+.035*math.sin(co.z*9)
            co.x*=radii[0]*shape; co.y*=radii[1]*shape; co.z*=radii[2]*shape
        self.finish(o,name,loc,mat,self.root,0)
        for face in o.data.polygons: face.use_smooth=True
        return o

    def log(self,name,x,y,z,length,radius,parent):
        rings=[]
        for k,t in enumerate((0,.06,.35,.70,.94,1)):
            ring=[]
            for j in range(16):
                a=math.tau*j/16
                rr=radius*(1-.10*t)*(1+.055*math.sin(5*a+1.1*t))
                ring.append((x+rr*math.cos(a)+.013*math.sin(t*math.pi),
                             y+(t-.5)*length,z+rr*math.sin(a)))
            rings.append(ring)
        self.rings(name,rings,"wood_dark",parent)
        for side in (-1,1):
            yy=y+side*(length/2+.003)
            self.cylinder("Cut timber face",(x,yy,z),radius*.82,.009,"wood_light",parent,axis=(0,1,0),sides=16,bevel=0)
            self.cylinder("Heartwood ring",(x,yy+side*.005,z),radius*.44,.004,"wood",parent,axis=(0,1,0),sides=12,bevel=0)

    def torus(self,name,loc,major,minor,mat,parent=None,axis="Y"):
        bpy.ops.mesh.primitive_torus_add(major_segments=24,minor_segments=8,major_radius=major,minor_radius=minor)
        o=bpy.context.object
        self.finish(o,name,loc,mat,parent,0)
        if axis=="Y": o.rotation_euler.x=math.pi/2
        elif axis=="X": o.rotation_euler.y=math.pi/2
        for face in o.data.polygons: face.use_smooth=True
        return o

    def pivot(self,name,loc,parent=None):
        o=self.empty(name,loc,parent or self.root)
        self.controls.append(o)
        return o

    def lumber(self):
        self.plinth("lumber")
        # A single graceful timber portal carries the winch and the log-loading bay.
        # Continuous sweep gives a carved, tapered silhouette in place of posts + roof.
        for y in (-.24,.025):
            pts=[(-.34,y,.14,.064,.066),(-.35,y,.29,.070,.066),(-.32,y,.48,.063,.065),
                 (-.25,y,.66,.062,.06),(-.14,y,.78,.065,.06),(0,y,.815,.065,.06),
                 (.14,y,.78,.065,.06),(.25,y,.66,.062,.06),(.32,y,.48,.063,.065),
                 (.35,y,.29,.070,.066),(.34,y,.14,.064,.066)]
            self.sweep("Continuous laminated timber portal",pts,"wood",sides=12)
        # Shaped cap and diagonal braces tie both arches together.
        for x,z in [(-.245,.66),(0,.815),(.245,.66)]:
            self.beam("Portal tie",(x,-.29,z),(x,.078,z),.075,.075,"wood_dark",bevel=.014)
        for x in (-.33,.33):
            self.sweep("Curved outrigger",[(x,.29,.15,.046,.043),(x,.20,.26,.049,.043),(x,.085,.43,.055,.045),(x,.025,.57,.054,.045)],"wood_dark",axis="X")
            self.box("Fitted iron foot",(x,.025,.145),(.145,.15,.07),"metal",bevel=.014)
        # Crown saddle with sculpted silhouette, color accent visible from above.
        self.sweep("Curved teal crown",[(-.22,-.11,.746,.023,.15),(-.12,-.11,.845,.025,.15),
             (0,-.11,.875,.027,.15),(.12,-.11,.845,.025,.15),(.22,-.11,.746,.023,.15)],"teal",sides=10)
        self.cylinder("Winch axle",(-.245,.035,.46),.045,.24,"metal",axis=(0,1,0),sides=20)
        drum=self.pivot("work_pivot",(-.245,.075,.46))
        self.cylinder("Wound rope barrel",(0,0,0),.086,.14,"rope",drum,axis=(0,1,0),sides=24)
        for y in (-.082,.082):
            self.torus("Rounded drum rim",(0,y,0),.099,.016,"metal",drum)
        self.torus("Hand wheel",(0,.112,0),.116,.018,"wood_dark",drum)
        for a in (0,math.tau/3,2*math.tau/3):
            self.beam("Wheel spoke",(0,.112,0),(.103*math.cos(a),.112,.103*math.sin(a)),.024,.024,"wood_light",drum,bevel=.005)
        self.cylinder("Offset crank grip",(.100,.145,0),.025,.070,"wood_light",drum,axis=(0,1,0),sides=12,bevel=.004)
        self.cylinder("Crown pulley",(0,-.04,.715),.072,.055,"metal",axis=(1,0,0),sides=24)
        # Hanging hook with visible line, articulated sway and a log sled on fitted rails.
        hook=self.pivot("hook_sway",(0,.005,.715))
        self.cylinder("Suspended rope",(0,0,-.145),.012,.29,"rope",hook,sides=10,bevel=0)
        self.sweep("Forged open hook",[(0,0,-.274,.022,.025),(0,0,-.325,.023,.024),
            (.022,0,-.347,.024,.023),(.055,0,-.335,.019,.021),(.065,0,-.302,.013,.016)],"metal",hook,sides=10)
        for x in (-.025,.27):
            self.sweep("Shaped sled runner",[(x,-.34,.155,.029,.028),(x,-.24,.145,.032,.03),
                (x,.18,.145,.032,.03),(x,.32,.164,.029,.028)],"wood_dark",axis="X")
        sled=self.pivot("log_sled",(.125,.045,.197))
        for y in (-.16,.16):
            self.sweep("U-shaped log cradle",[(-.156,y,.025,.026,.036),(-.12,y,-.035,.025,.036),
                (0,y,-.050,.024,.036),(.12,y,-.035,.025,.036),(.156,y,.025,.026,.036)],"wood",sled)
        self.log("Tapered harvested log",-.068,0,.035,.47,.073,sled)
        self.log("Second harvested log",.070,-.018,.032,.44,.068,sled)
        self.log("Top timber",.004,-.027,.143,.38,.063,sled)
        self.empty("work_anchor",(.125,.10,.36),self.root)
        return drum,hook,sled

    def quarry(self):
        self.plinth("quarry")
        # Rounded carved rock face forms the rear mass; crusher structure rises from it.
        self.rock("Main carved outcrop",(-.23,-.19,.30),(.20,.21,.23),2)
        self.rock("Rear outcrop shoulder",(.13,-.24,.27),(.23,.15,.18),4,"stone_edge")
        self.rock("Low flank rock",(-.32,.05,.20),(.108,.14,.12),8)
        self.rock("Right foundation rock",(.29,-.05,.19),(.13,.13,.11),1)
        # Two swept buttresses converge into a shaped stamp-mill crown.
        for x in (-.245,.245):
            self.sweep("Curved stamp-mill buttress",[(x,-.15,.14,.070,.065),(x,-.15,.30,.067,.063),
                (x*.87,-.12,.48,.063,.06),(x*.78,-.04,.67,.057,.055),
                (x*.72,.015,.84,.052,.054)],"wood_dark",sides=12)
        self.sweep("Shaped crown arch",[(-.24,.015,.72,.061,.068),(-.17,.015,.83,.061,.068),
             (0,.015,.89,.063,.074),(.17,.015,.83,.061,.068),(.24,.015,.72,.061,.068)],"wood",sides=12)
        self.sweep("Teal crown strap",[(-.18,.025,.833,.026,.077),(0,.025,.921,.028,.081),
            (.18,.025,.833,.026,.077)],"teal",sides=10)
        # Vertical ram: paired guides and a shaped forged cap around the sliding shaft.
        for x in (-.12,.12):
            self.cylinder("Polished guide rail",(x,.06,.57),.023,.47,"metal",sides=16,bevel=.004)
        self.box("Guide collar",(0,.06,.705),(.30,.125,.085),"teal",bevel=.018)
        ram=self.pivot("work_pivot",(0,.06,.49))
        self.cylinder("Stamp ram shaft",(0,0,.12),.037,.33,"metal",ram,sides=20)
        self.rings("Forged tapered crusher head",[
             [(r*math.cos(math.tau*j/12),r*math.sin(math.tau*j/12),z) for j in range(12)]
             for z,r in [(-.083,.082),(-.067,.105),(-.015,.122),(.038,.098),(.071,.057)]
        ],"metal",ram)
        self.cylinder("Hammer iron shoe",(0,0,-.087),.080,.015,"stone_edge",ram,sides=16,bevel=.004)
        pulley=self.pivot("pulley_drive",(0,-.085,.765))
        self.torus("Counterweight drive wheel",(0,0,0),.092,.017,"wood_light",pulley,axis="X")
        for a in (0,math.tau/3,2*math.tau/3):
            self.beam("Drive spoke",(0,0,0),(0,.085*math.cos(a),.085*math.sin(a)),.021,.021,"metal",pulley,bevel=.004)
        weight=self.pivot("counterweight",(.31,-.12,.48))
        self.cylinder("Weight cord",(0,0,.09),.009,.19,"rope",weight,sides=8,bevel=0)
        self.rings("Rounded counterweight",[
            [(r*math.cos(math.tau*j/12),r*math.sin(math.tau*j/12),z) for j in range(12)]
            for z,r in [(-.10,.050),(-.075,.067),(.015,.067),(.04,.046)]
        ],"stone_edge",weight)
        # Connected anvil and scoop-like sloping chute, formed as one custom mesh.
        self.rock("Stone at stamp point",(0,.06,.209),(.104,.105,.081),7,"stone")
        self.rings("Curved stone chute",[
          [(-w,y,z),(-w,y,z+.070),(-w*.77,y,z+.026),(w*.77,y,z+.026),(w,y,z+.070),(w,y,z),(0,y,z-.027)]
          for y,z,w in [(.10,.19,.12),(.20,.175,.135),(.30,.135,.15),(.40,.108,.155)]
        ],"wood",smooth=False)
        for x,y,z,rr,phase in [(-.16,.33,.17,.067,1),(.14,.32,.17,.065,3),(.01,.37,.157,.048,5),(-.11,.26,.19,.052,9)]:
            self.rock("Sorted broken stone",(x,y,z),(rr,rr*.85,rr*.8),phase)
        self.empty("work_anchor",(0,.06,.29),self.root)
        return ram,pulley,weight

    def animate(self,controls):
        # Independent authored action for each controlled transform in each state.
        # Named NLA tracks merge per-state channels across objects in glTF.
        if self.kind=="lumber":
            # rotation Y for drum, rotation X for hook, local Y translation for sled.
            specs=[
                ("rotation_euler",1,{"Idle":[(1,0),(31,.06),(61,-.035),(END,0)],
                  "Work":[(1,0),(12,.18),(32,1.65),(49,3.2),(67,4.8),(82,math.tau-.12),(END,math.tau)],
                  "Blocked":[(1,.18),(14,.30),(24,.18),(END,.18)]}),
                ("rotation_euler",0,{"Idle":[(1,0),(23,.07),(46,0),(69,-.07),(END,0)],
                  "Work":[(1,0),(20,-.10),(42,.16),(64,-.08),(END,0)],
                  "Blocked":[(1,.11),(15,.15),(32,.11),(END,.11)]}),
                ("location",1,{"Idle":[(1,0),(46,.004),(END,0)],
                  "Work":[(1,0),(12,-.012),(39,.060),(56,.060),(76,-.010),(END,0)],
                  "Blocked":[(1,.039),(14,.049),(25,.039),(END,.039)]})
            ]
        else:
            specs=[
                ("location",2,{"Idle":[(1,0),(31,.009),(61,.002),(END,0)],
                  "Work":[(1,0),(22,.055),(34,.055),(40,-.105),(43,-.098),(48,-.105),(64,-.005),(END,0)],
                  "Blocked":[(1,-.065),(12,-.073),(20,-.065),(END,-.065)]}),
                ("rotation_euler",0,{"Idle":[(1,0),(24,.045),(69,-.045),(END,0)],
                  "Work":[(1,0),(22,.55),(34,.55),(40,-.75),(48,-.70),(65,.06),(END,0)],
                  "Blocked":[(1,-.44),(12,-.49),(21,-.44),(END,-.44)]}),
                ("location",2,{"Idle":[(1,0),(45,.014),(END,0)],
                  "Work":[(1,0),(22,-.045),(34,-.045),(40,.095),(48,.092),(65,.006),(END,0)],
                  "Blocked":[(1,.060),(12,.064),(21,.060),(END,.060)]})
            ]
        for obj,(path,axis,states) in zip(controls,specs):
            baseline=getattr(obj,path)[axis]
            obj.animation_data_create()
            for name in CLIPS:
                for frame,value in states[name]:
                    getattr(obj,path)[axis]=baseline+value
                    obj.keyframe_insert(data_path=path,index=axis,frame=frame)
                action=obj.animation_data.action
                action.name=obj.name+"_"+name
                obj.animation_data.action=None
                track=obj.animation_data.nla_tracks.new()
                track.name=name
                strip=track.strips.new(name,1,action)
                strip.blend_type="REPLACE"
                strip.extrapolation="NOTHING"
                track.mute=True
            getattr(obj,path)[axis]=baseline

    def choose_clip(self,name):
        for obj in self.controls:
            for track in obj.animation_data.nla_tracks:
                track.mute=track.name!=name
        bpy.context.scene.frame_set(1)

    def build_facility(self):
        controls=getattr(self,self.kind)()
        self.empty("selection_anchor",(0,0,0),self.root)
        self.animate(controls)

def measure(facility):
    scene=bpy.context.scene
    meshes=[o for o in scene.objects if o.type=="MESH"]
    lo=Vector((1e6,)*3); hi=Vector((-1e6,)*3)
    tris=0
    for name in CLIPS:
        facility.choose_clip(name)
        for frame in range(1,END+1):
            scene.frame_set(frame)
            deps=bpy.context.evaluated_depsgraph_get()
            for obj in meshes:
                e=obj.evaluated_get(deps); mesh=e.to_mesh()
                try:
                    if name=="Idle" and frame==1:
                        mesh.calc_loop_triangles()
                        tris+=len(mesh.loop_triangles)
                    for v in mesh.vertices:
                        p=e.matrix_world@v.co
                        for k in range(3):
                            lo[k]=min(lo[k],p[k]); hi[k]=max(hi[k],p[k])
                finally:
                    e.to_mesh_clear()
    facility.choose_clip("Idle")
    assert abs(lo.z)<.002 and max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=.5,(lo,hi)
    assert .55 <= hi.z <= 1.15,(lo,hi)
    return {"gameplay_id":facility.kind,"art_revision":4,"footprint_tiles":[1,1],"tile_model_units":1.0,
            "bounds_min":list(lo),"bounds_max":list(hi),"triangles":tris,"mesh_objects":len(meshes),
            "material_count":len(facility.materials),"clips":list(CLIPS),"status":"CANDIDATE",
            "provenance":"original sculpted sweep/ring geometry and clean painted R4 color maps and integrated contextual foundation",
            "work_state_preview":"three independent authored loops; work and idle coupled mechanism motion; loaded blocked pose"}

def compact(facility):
    for parent in [facility.root]+facility.controls:
        groups={}
        for obj in list(parent.children):
            if obj.type=="MESH":
                groups.setdefault(obj.data.materials[0].name,[]).append(obj)
        for mat,objects in groups.items():
            bpy.ops.object.select_all(action="DESELECT")
            for o in objects: o.select_set(True)
            bpy.context.view_layer.objects.active=objects[0]
            bpy.ops.object.convert(target="MESH")
            if len(objects)>1: bpy.ops.object.join()
            bpy.context.object.name=parent.name+"_"+mat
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
    scene.frame_end=END
    facility=Facility(args.kind)
    facility.build_facility()
    report=measure(facility)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.with_suffix(".blend")))
    source_meshes=report["mesh_objects"]
    compact(facility)
    report=measure(facility)
    report["source_mesh_objects"]=source_meshes
    for obj in facility.controls:
        for track in obj.animation_data.nla_tracks: track.mute=False
    result=bpy.ops.export_scene.gltf(filepath=str(args.output),export_format="GLB",
        export_yup=True,export_apply=True,export_animations=True,export_animation_mode="NLA_TRACKS",
        export_cameras=False,export_lights=False)
    assert "FINISHED" in result
    facility.choose_clip("Idle")
    args.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
    render_previews(args.output.parent/args.output.stem)
    print("REF02_MODEL_OK",json.dumps(report))

if __name__=="__main__":
    main()
