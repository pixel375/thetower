import {describe,it,expect} from 'vitest'
import {Bone,Group,Vector3,Quaternion,AnimationClip,QuaternionKeyframeTrack,VectorKeyframeTrack,AnimationMixer,LoopOnce} from 'three'
import {solveLeg,bakeGait} from './gait.js'
function leg(){const root=new Group(),hip=new Bone(),knee=new Bone(),foot=new Bone();root.add(hip);hip.add(knee);knee.add(foot);knee.position.set(.25,-.4,0);foot.position.set(-.25,-.4,0);root.updateMatrixWorld(true);return {root,hip,knee,foot}}
describe('gait IK preview',()=>{
it('reaches target while retaining segment length and foot orientation',()=>{const {hip,knee,foot}=leg(),q=foot.getWorldQuaternion(new Quaternion()),a=knee.position.length(),b=foot.position.length(),target=new Vector3(.05,-.72,.12);const s=solveLeg(hip,knee,foot,target);expect(s.clamped).toBe(false);expect(foot.getWorldPosition(new Vector3()).distanceTo(target)).toBeLessThan(1e-5);expect(knee.position.length()).toBeCloseTo(a);expect(foot.position.length()).toBeCloseTo(b);expect(Math.abs(foot.getWorldQuaternion(new Quaternion()).dot(q))).toBeCloseTo(1)})
it('clamps unreachable target',()=>{const {hip,knee,foot}=leg();const s=solveLeg(hip,knee,foot,new Vector3(.1,-2,.1));expect(s.clamped).toBe(true);expect(foot.getWorldPosition(new Vector3()).length()).toBeLessThan(knee.position.length()+foot.position.length()+1e-6)})
it('enforces configurable minimum bend on unreachable target',()=>{const {hip,knee,foot}=leg();const result=solveLeg(hip,knee,foot,new Vector3(0,-2,.1),20);expect(result.clamped).toBe(true);expect(result.bend).toBeCloseTo(20,5);expect(result.targetError).toBeGreaterThan(0)})
it('rejects invalid bend setting',()=>{const {hip,knee,foot}=leg();expect(()=>solveLeg(hip,knee,foot,new Vector3(0,-2,.1),0)).toThrow()})
it('rejects nonuniform scale',()=>{const {root,hip,knee,foot}=leg();root.scale.set(1,2,1);expect(()=>solveLeg(hip,knee,foot,new Vector3(.1,-.5,0))).toThrow()})
it('preserves constant authored translations and loop endpoints during IK sampling',()=>{
const {root,hip,knee,foot}=leg();hip.name='hip';knee.name='knee';const q1=new Quaternion().setFromAxisAngle(new Vector3(1,0,0),.08),q2=new Quaternion().setFromAxisAngle(new Vector3(1,0,0),-.08)
const c=new AnimationClip('Move',1,[new QuaternionKeyframeTrack('hip.quaternion',[0,.5,1],[...q1.toArray(),...q2.toArray(),...q1.toArray()]),new VectorKeyframeTrack('knee.position',[0,1],[.25,-.39,0,.25,-.39,0])])
const result=bakeGait(root,c,{body:root,legs:[{id:'test',hip,knee,foot}]},1.4,0)
const m=new AnimationMixer(root),a=m.clipAction(result.clip);a.setLoop(LoopOnce,1);a.play();m.update(0);const start=foot.getWorldPosition(new Vector3());a.time=1;m.update(0);const end=foot.getWorldPosition(new Vector3());expect(start.distanceTo(end)).toBeLessThan(.0001);expect(knee.position.y).toBeCloseTo(-.39);m.stopAllAction()
})
it('bakes travel and restores source transforms',()=>{const {root,hip,knee,foot}=leg();hip.name='hip';const q1=new Quaternion().setFromAxisAngle(new Vector3(1,0,0),.08),q2=new Quaternion().setFromAxisAngle(new Vector3(1,0,0),-.08);const c=new AnimationClip('Move',1,[new QuaternionKeyframeTrack('hip.quaternion',[0,.5,1],[...q1.toArray(),...q2.toArray(),...q1.toArray()])]);const s=bakeGait(root,c,{body:root,legs:[{id:'test',hip,knee,foot}]},1.4,0);expect(s.stats.legs[0].achievedMm).toBeGreaterThan(s.stats.legs[0].baselineMm);expect(hip.quaternion.toArray()).toEqual([0,0,0,1]);expect(c.tracks.length).toBe(1)})
})
