import {describe,it,expect} from 'vitest'
import {AnimationClip,VectorKeyframeTrack} from 'three'
import {encodeGlb,readGlb} from './gait_export.js'
import {adjustJointMotion,motionOptions,motionPreview} from './joint_motion.js'
function fixture(rotation=false,angle=.4){
 const width=rotation?4:3,values=rotation?[0,0,0,1,Math.sin(angle/2),0,0,Math.cos(angle/2)]:[1,2,3,3,2,1],bin=new Uint8Array(8+values.length*4),v=new DataView(bin.buffer)
 ;[0,1,...values].forEach((x,i)=>v.setFloat32(i*4,x,true))
 const path=rotation?'rotation':'translation',sampler={input:0,output:1,interpolation:'LINEAR'},channels=[{sampler:0,target:{node:1,path}},{sampler:0,target:{node:2,path}}]
 return encodeGlb({asset:{version:'2.0'},buffers:[{byteLength:bin.length}],bufferViews:[{buffer:0,byteOffset:0,byteLength:8},{buffer:0,byteOffset:8,byteLength:values.length*4}],accessors:[{bufferView:0,type:'SCALAR',componentType:5126,count:2},{bufferView:1,type:rotation?'VEC4':'VEC3',componentType:5126,count:2}],nodes:[{name:'base',children:[1,2]},{name:'joint'},{name:'other'}],skins:[{joints:[0,1,2]}],animations:[{name:'Idle',samplers:[sampler],channels},{name:'Move',samplers:[sampler],channels}]},bin)
}
describe('joint motion correction',()=>{
 it('scales translation about first key and isolates shared samplers',()=>{const source=fixture(),a=readGlb(source),r=adjustJointMotion(source,'Move',1,'translation',.5),b=readGlb(r.bytes);expect([...r.values]).toEqual([1,2,3,2,2,2]);expect([...b.bin.slice(0,a.bin.length)]).toEqual([...a.bin]);expect(b.json.animations[0]).toEqual(a.json.animations[0]);const m=b.json.animations[1];expect(m.samplers[m.channels[1].sampler].output).toBe(1);expect(m.samplers[m.channels[0].sampler].output).toBe(2);expect(b.json.skins).toEqual(a.json.skins)})
 it('scales small quaternion arcs and rejects large angles',()=>{const r=adjustJointMotion(fixture(true),'Move',1,'rotation',2);expect(r.values[4]).toBeCloseTo(Math.sin(.4));expect(r.values[7]).toBeCloseTo(Math.cos(.4));expect(()=>adjustJointMotion(fixture(true,2.8),'Move',1,'rotation',.5)).toThrow()})
 it('rejects roots, missing channels and invalid multipliers',()=>{const source=fixture();expect(motionOptions(source,'Move').map(x=>x.node)).toEqual([1,2]);expect(()=>adjustJointMotion(source,'Move',0,'translation',1)).toThrow();expect(()=>adjustJointMotion(source,'Move',1,'rotation',1)).toThrow();expect(()=>adjustJointMotion(source,'Move',1,'translation',3)).toThrow()})
 it('clones only the matching preview track',()=>{const r=adjustJointMotion(fixture(),'Move',1,'translation',0),clip=new AnimationClip('Move',1,[new VectorKeyframeTrack('joint.position',r.times,r.original),new VectorKeyframeTrack('other.position',r.times,r.original)]),p=motionPreview(clip,{name:'joint',uuid:'a'},r);expect([...p.tracks[0].values]).toEqual([1,2,3,1,2,3]);expect([...p.tracks[1].values]).toEqual([...r.original]);expect([...clip.tracks[0].values]).toEqual([...r.original])})
})
