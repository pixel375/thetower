import {describe,it,expect} from 'vitest'
import {Bone} from 'three'
import {PoseSession,snapshot,offsetPose} from './pose.js'
describe('reversible pose preview',()=>{
  it('moves in parent-local metres and rotates in joint-local axes',()=>{const b=new Bone();b.position.set(1,2,3);const s=new PoseSession([[4,b]]);s.offset(4,[10,0,0],[0,90,0]);expect(b.position.x).toBeCloseTo(1.01);expect(b.quaternion.y).toBeCloseTo(Math.SQRT1_2);expect(b.scale.toArray()).toEqual([1,1,1])})
  it('undoes and redoes exact changes across joints',()=>{const a=new Bone(),b=new Bone(),s=new PoseSession([[1,a],[2,b]]);s.offset(1,[10,0,0],[0,0,0]);s.offset(2,[20,0,0],[0,0,0]);expect(s.undo()).toBe(true);expect(b.position.x).toBe(0);expect(a.position.x).toBeCloseTo(.01);s.redo();expect(b.position.x).toBeCloseTo(.02)})
  it('uses baseline, not accumulated offsets',()=>{const b=new Bone(),s=new PoseSession([[1,b]]);s.offset(1,[10,0,0],[0,0,0]);s.offset(1,[20,0,0],[0,0,0]);expect(b.position.x).toBeCloseTo(.02);s.resetJoint(1);expect(b.position.x).toBe(0);s.undo();expect(b.position.x).toBeCloseTo(.02)})
  it('resets all changes and history',()=>{const b=new Bone(),s=new PoseSession([[1,b]]);s.offset(1,[10,0,0],[15,0,0]);s.reset();expect(snapshot(b)).toEqual({position:[0,0,0],quaternion:[0,0,0,1],scale:[1,1,1]});expect(s.undo()).toBe(false)})
  it('rejects invalid values without mutating original',()=>{const b=new Bone(),s=snapshot(b);expect(()=>offsetPose(s,[NaN,0,0],[0,0,0])).toThrow();expect(()=>offsetPose(s,[1001,0,0],[0,0,0])).toThrow();expect(()=>offsetPose(s,[0,0,0],[181,0,0])).toThrow();expect(snapshot(b)).toEqual(s)})
})
