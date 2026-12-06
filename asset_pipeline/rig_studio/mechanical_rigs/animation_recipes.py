"""Draft in-place animation recipes for our generated proxy rigs, not universal retargeting."""
import math
import bpy
from mathutils import Vector, Quaternion

FPS=30
def duration_frames(family,clip):
    if clip=="Idle":return 60
    if clip=="Attack":return 12
    if clip=="Move" and family=="quadruped":return 32
    return 30

def pose(family,clip,t,scale):
    """Return name -> (Blender rest-space translation, rotation axis, radians).
    All rotations are about explicit rest axes; no animated scale or horizontal root motion.
    """
    out={}
    phase=2*math.pi*t
    s=math.sin(phase)
    def move(n,x=0,y=0,z=0):out[n]=((x*scale,y*scale,z*scale),(1,0,0),0)
    def rotate(n,axis,angle):out[n]=((0,0,0),axis,angle)
    if clip=="Idle":
        # Stationary turret/industrial/rotary/piston idle is intentionally static.
        if family in ("quadruped","multiped","wheels","tracked","flying"):
            move("chassis",z=(.008 if family=="flying" else .002)*s)
        elif family=="biped":move("body",z=.003*s)
    elif clip=="Move":
        if family in ("quadruped","multiped"):
            ends=("front","rear") if family=="quadruped" else ("front","middle","rear")
            for i,end in enumerate(ends):
                for j,side in enumerate(("L","R")):
                    v=math.sin(phase+math.pi*((i+j)%2))
                    prefix=end+"."+side
                    rotate(prefix+".hip",(1,0,0),.22*v)
                    rotate(prefix+".knee",(1,0,0),.28*max(0,v))
                    rotate(prefix+".ankle",(1,0,0),-.12*v)
        elif family=="biped":
            for j,side in enumerate(("L","R")):
                v=math.sin(phase+math.pi*j)
                rotate("hip-"+side,(1,0,0),.32*v)
                rotate("knee-"+side,(1,0,0),.38*max(0,v))
                rotate("shoulder-"+side,(1,0,0),-.22*v)
        elif family=="wheels":
            for end in ("front","rear"):
                for side in ("L","R"):rotate(end+"-"+side+"-wheel",(1,0,0),-phase)
        elif family=="tracked":
            # Track belt travel/UV scrolling is runtime-owned, not a bone rotation.
            move("chassis",z=.004*s)
        elif family=="flying":
            move("chassis",z=.015*s)
            for side in ("L","R"):rotate("propulsion."+side,(0,0,1),phase)
    elif clip=="Attack" and family=="turret":
        # Positive Blender Y is forward. Recoil backward, then recover; aim/base untouched.
        recoil=t/.2 if t<.2 else max(0,(1-t)/.8)
        move("recoil_slide",y=-.04*recoil)
    elif clip=="Work":
        if family=="industrial":
            rotate("work_pivot",(1,0,0),.35*s);rotate("tool",(1,0,0),-.18*s)
        elif family=="rotary":rotate("rotor",(0,0,1),phase)
        elif family=="piston":move("piston_rod",z=.08*(1-math.cos(phase))/2)
    return out

def author(rig,family,scale):
    scene=bpy.context.scene
    scene.render.fps=FPS;scene.render.fps_base=1
    scene.frame_start=1;scene.frame_end=61
    rig.animation_data_create()
    for clip in family["required_clips"]:
        span=duration_frames(family["id"],clip)
        action=bpy.data.actions.new(clip)
        # Blender 4.5 creates/assigns an action slot on first key insertion.
        rig.animation_data.action=action
        if rig.animation_data.action_slot is None:
            rig.animation_data.action_slot=action.slots.new(id_type='OBJECT',name=rig.name)
        for frame in range(1,span+2):
            values=pose(family["id"],clip,(frame-1)/span,scale)
            for bone in rig.pose.bones:
                delta,axis,angle=values.get(bone.name,((0,0,0),(1,0,0),0))
                inv=bone.bone.matrix_local.to_3x3().inverted()
                bone.rotation_mode='QUATERNION'
                bone.location=inv@Vector(delta)
                bone.rotation_quaternion=Quaternion((inv@Vector(axis)).normalized(),angle)
                bone.scale=(1,1,1)
                bone.keyframe_insert(data_path="location",frame=frame,group=bone.name)
                bone.keyframe_insert(data_path="rotation_quaternion",frame=frame,group=bone.name)
        slot=rig.animation_data.action_slot
        if slot is None:raise RuntimeError("Missing action slot "+clip)
        action.use_fake_user=True
        rig.animation_data.action=None
        track=rig.animation_data.nla_tracks.new()
        track.name=clip
        strip=track.strips.new(clip,1,action)
        strip.action_slot=slot
        track.mute=True
    for track in rig.animation_data.nla_tracks:track.mute=False
    scene.frame_set(1)
    rig["tower_motion_warning"]="Draft proxy actions; baked spin is exclusive with runtime spin. No IK/contact or production retarget guarantee."
