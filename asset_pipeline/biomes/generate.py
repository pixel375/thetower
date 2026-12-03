"""P4 modular terrain and biome sample tiles, no world generation rules."""
import argparse,json,math,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"extraction"))
from generate import Facility,compact
from starter_tower import rgb

KINDS=["hill","river-straight","river-bend","path-intersection","natural-obstacle","grassland","temperate-forest","mountainous-region","desert","frozen-region","volcanic-region"]
class Terrain(Facility):
    def __init__(self,kind):
        super().__init__(kind);self.root.name="P4_"+kind
        for key,color,roughness in [("meadow","79965A",.91),("grass_light","A0AE6D",.93),("forest","476B48",.91),("pine","365843",.88),("trunk","78563C",.93),("sand","CFB27B",.94),("snow","DFE7E3",.84),("ice","9ECBD5",.45),("water","559EB7",.35),("water_light","7AB8C5",.38),("basalt","42494A",.90),("lava","D98A48",.73),("earth_dark","756348",.91),("path","BFA47B",.91)]:
            m=bpy.data.materials.new(key);m.use_nodes=True;m.diffuse_color=rgb(color)
            p=m.node_tree.nodes.get("Principled BSDF");p.inputs["Base Color"].default_value=m.diffuse_color;p.inputs["Roughness"].default_value=roughness
            self.materials[key]=m
    def tile(self,mat):
        self.box("One tile base",(0,0,.014),(1,1,.028),mat,bevel=0)
    def patch(self,name,x,y,rx,ry,z,mat,phase=0):
        ring=[(x+rx*(1+.07*math.sin(j*2.1+phase))*math.cos(j*math.tau/24),y+ry*(1+.07*math.sin(j*2.1+phase))*math.sin(j*math.tau/24),z) for j in range(24)]
        self.mesh(name,[(x,y,z)]+ring,[(0,j+1,(j+1)%24+1) for j in range(24)],mat,smooth=False)
    def tree(self,x,y,h):
        self.cylinder("Trunk",(x,y,.03+h*.23),h*.065,h*.46,"trunk",sides=10,bevel=.004)
        for z,r in ((.33,.23),(.48,.20),(.63,.15)):
            self.rings("Layered evergreen crown",[[(x+h*rr*math.cos(i*math.tau/10),y+h*rr*math.sin(i*math.tau/10),.03+h*zz) for i in range(10)] for zz,rr in [(z,r*.85),(z+.06,r),(z+.34,.015)]],"pine" if z==.33 else "forest")
    def mound(self,name,x,y,r,h,mat):
        self.rings(name,[[(x+r*scale*(1+.08*math.sin(i*2.2))*math.cos(i*math.tau/16),y+r*scale*(1+.06*math.cos(i*2.1))*math.sin(i*math.tau/16),.028+z*h) for i in range(16)] for z,scale in [(0,1),(.24,.88),(.58,.62),(.87,.28),(1,.035)]],mat)
    def hill(self):
        self.tile("meadow")
        self.mound("Rounded hill",0,0,.43,.49,"grass_light")
        self.rock("Hill stone",(.29,-.23,.09),(.10,.09,.075),4,"stone")
    def river(self,bend):
        # Square tile with channel width .36 at edge, compatible straight/bend endpoints.
        # Channel cut from a tessellated top, with real depressed water surface.
        n=20;verts=[];faces=[];mats=[]
        def channel(x,y):
            if not bend:return abs(x)
            # Quarter-circle from north edge center to east edge center.
            return abs(math.hypot(x-.5,y-.5)-.5)
        for j in range(n+1):
            y=-.5+j/n
            for i in range(n+1):
                x=-.5+i/n
                d=channel(x,y)
                z=.012 if d<=.18 else .035 if d<.23 else .072
                verts.append((x,y,z))
        for j in range(n):
            for i in range(n):
                idx=j*(n+1)+i
                faces.append((idx,idx+1,idx+n+2,idx+n+1))
                d=channel(-.5+(i+.5)/n,-.5+(j+.5)/n)
                mats.append("water" if d<=.18 else "sand" if d<.235 else "meadow")
        # One mesh per material, same shared vertices.
        for mat in ("water","sand","meadow"):
            self.mesh("River "+mat,verts,[f for f,m in zip(faces,mats) if m==mat],mat,smooth=False)
        self.box("River underside",(0,0,.005),(1,1,.01),"earth_dark",bevel=0)
    def river_straight(self):self.river(False)
    def river_bend(self):self.river(True)
    def path_intersection(self):
        self.tile("meadow")
        self.box("North south path",(0,0,.032),(.38,1,.012),"path",bevel=0)
        # Nonoverlapping arms avoid coplanar overlapping center faces.
        for side in (-1,1):
            self.box("East west path arm",(side*.345,0,.032),(.31,.38,.012),"path",bevel=0)
    def natural_obstacle(self):
        self.tile("meadow")
        for i,(x,y,z,a,b,c) in enumerate([(-.17,-.09,.22,.24,.20,.19),(.18,.08,.17,.22,.20,.14),(-.05,.24,.08,.14,.12,.06)]):
            self.rock("Obstacle boulder",(x,y,z),(a,b,c),i+4,"stone")
        self.tree(.28,-.25,.53)
    def grassland(self):
        self.tile("meadow")
        self.patch("Meadow tonal patch",-.16,.12,.20,.15,.030,"grass_light",1)
        self.patch("Meadow tonal patch",.22,-.18,.14,.16,.030,"grass_light",2)
        for i,(x,y) in enumerate(((-.34,-.26),(.33,.28),(.29,-.32))):
            for a in range(3):
                t=a*math.tau/3
                self.beam("Grass blade",(x,y,.03),(x+.025*math.cos(t),y+.025*math.sin(t),.085),.013,.009,"forest",bevel=.002)
    def temperate_forest(self):
        self.tile("forest")
        self.patch("Forest clearing",0,0,.32,.25,.030,"meadow",2)
        for x,y,h in ((-.25,-.23,.68),(.22,-.20,.57),(-.19,.24,.48),(.24,.20,.64)):self.tree(x,y,h)
    def mountainous_region(self):
        self.tile("stone")
        self.mound("High rocky ridge",-.16,-.10,.29,.71,"stone")
        self.mound("Secondary rocky ridge",.20,.13,.25,.48,"stone_edge")
        self.rock("Mountain scree",(.16,-.31,.08),(.16,.11,.07),5,"stone")
    def desert(self):
        self.tile("sand")
        self.mound("Low sand dune",-.09,-.09,.36,.16,"sand")
        self.patch("Darker sand",.24,.23,.18,.17,.030,"path",3)
        self.cylinder("Desert cactus",(.28,-.23,.16),.045,.25,"forest",sides=10,bevel=.008)
        self.beam("Cactus arm",(.28,-.23,.18),(.38,-.23,.24),.045,.045,"forest",bevel=.008)
    def frozen_region(self):
        self.tile("snow")
        self.patch("Ice patch",.12,-.10,.31,.23,.031,"ice",1)
        for x,y,h in ((-.26,-.20,.47),(.25,.24,.54)):
            self.mound("Ice formation",x,y,.11,h,"ice")
        self.rock("Snowy rock",(-.19,.25,.12),(.16,.13,.10),6,"snow")
    def volcanic_region(self):
        self.tile("basalt")
        self.mound("Volcanic cone",-.12,-.12,.30,.48,"basalt")
        self.patch("Lava pool",.21,.19,.20,.17,.031,"lava",2)
        self.rock("Dark lava rock",(.27,-.25,.12),(.13,.10,.10),7,"basalt")
    def build(self):
        getattr(self,self.kind.replace("-","_"))()
        self.empty("selection_anchor",(0,0,0),self.root)
def measure(m):
    lo=Vector((1e6,)*3);hi=Vector((-1e6,)*3);tri=0
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    deps=bpy.context.evaluated_depsgraph_get()
    for o in meshes:
        e=o.evaluated_get(deps);geo=e.to_mesh()
        try:
            geo.calc_loop_triangles();tri+=len(geo.loop_triangles)
            for v in geo.vertices:
                p=e.matrix_world@v.co
                for i in range(3):lo[i]=min(lo[i],p[i]);hi[i]=max(hi[i],p[i])
        finally:e.to_mesh_clear()
    assert max(abs(lo.x),abs(lo.y),abs(hi.x),abs(hi.y))<=.501 and lo.z>=-.035 and hi.z<=.90,(m.kind,lo,hi)
    return {"kind":m.kind,"category":"environment-proposal","tile_size":[1,1],"art_revision":1,"status":"CANDIDATE","triangles":tri,"mesh_objects":len(meshes),"bounds_min":list(lo),"bounds_max":list(hi),"clips":[],"integration_approved":False}
def previews(output):
    scene=bpy.context.scene;scene.render.engine="CYCLES";scene.cycles.device="CPU";scene.cycles.samples=12;scene.cycles.use_denoising=True
    scene.render.threads_mode="FIXED";scene.render.threads=6
    scene.render.image_settings.file_format="PNG";scene.render.image_settings.color_mode="RGBA";scene.render.film_transparent=True
    world=bpy.data.worlds.new("Daylight");scene.world=world;world.use_nodes=True
    bg=world.node_tree.nodes.get("Background");bg.inputs[0].default_value=(.65,.73,.85,1);bg.inputs[1].default_value=.55
    target=Vector((0,0,.30));cam=bpy.data.objects.new("Preview",bpy.data.cameras.new("Lens"));scene.collection.objects.link(cam)
    cam.location=(.8,2.9,5.8);cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler();cam.data.type="ORTHO";cam.data.ortho_scale=1.85;scene.camera=cam
    light=bpy.data.objects.new("Key",bpy.data.lights.new("Key","AREA"));scene.collection.objects.link(light);light.location=(-3,4,6);light.rotation_euler=(target-light.location).to_track_quat("-Z","Y").to_euler();light.data.energy=480;light.data.shape="DISK";light.data.size=4
    output.mkdir(parents=True,exist_ok=True)
    for name,size in [("normal",256),("icon64",64)]:
        scene.render.resolution_x=scene.render.resolution_y=size;scene.render.resolution_percentage=100;scene.render.filepath=str(output/(name+".png"));bpy.ops.render.render(write_still=True)



def main():
    p=argparse.ArgumentParser();p.add_argument("--kind",choices=KINDS,required=True);p.add_argument("--output",type=Path,required=True);a=p.parse_args(sys.argv[sys.argv.index("--")+1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m=Terrain(a.kind);m.build();measure(m)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(a.output.with_suffix(".blend")))
    compact(m);report=measure(m)
    assert "FINISHED" in bpy.ops.export_scene.gltf(filepath=str(a.output),export_format="GLB",export_yup=True,export_apply=True,export_animations=False,export_cameras=False,export_lights=False)
    a.output.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n");previews(a.output.parent/a.output.stem)
    print("P4_ENVIRONMENT_MODEL_OK",json.dumps(report),flush=True)
if __name__=="__main__":main()
