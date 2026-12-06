import {describe,it,expect} from 'vitest'
import {AnimationClip,VectorKeyframeTrack} from 'three'
import {encodeGlb,readGlb} from './gait_export.js'
import {retimeClip,timingPreview} from './clip_timing.js'
function fixture(interpolation='LINEAR'){
 const bin=new Uint8Array(32),v=new DataView(bin.buffer);[0,2,0,0,0,1,2,3].forEach((x,i)=>v.setFloat32(i*4,x,true))
 const sampler={input:0,output:1,interpolation},channels=[{sampler:0,target:{node:0,path:'translation'}}]
 return encodeGlb({asset:{version:'2.0'},buffers:[{byteLength:32}],bufferViews:[{buffer:0,byteOffset:0,byteLength:8},{buffer:0,byteOffset:8,byteLength:24}],accessors:[{bufferView:0,type:'SCALAR',componentType:5126,count:2,min:[0],max:[2]},{bufferView:1,type:'VEC3',componentType:5126,count:2}],nodes:[{}],animations:[{name:'Idle',samplers:[sampler],channels},{name:'Move',samplers:[sampler,{...sampler}],channels:[...channels,{sampler:1,target:{node:0,path:'scale'}}]}]},bin)
}
describe('clip timing correction',()=>{
 it('appends one shared time accessor, preserves other clips and key values',()=>{const src=fixture(),a=readGlb(src),r=retimeClip(src,'Move',2),b=readGlb(r.bytes);expect(r.duration).toBe(1);expect([...b.bin.slice(0,a.bin.length)]).toEqual([...a.bin]);expect(b.json.animations[0]).toEqual(a.json.animations[0]);expect(b.json.animations[1].samplers).toEqual([{input:2,output:1,interpolation:'LINEAR'},{input:2,output:1,interpolation:'LINEAR'}]);expect(b.json.accessors[2].max).toEqual([1]);expect(new DataView(b.bin.buffer,b.bin.byteOffset,b.bin.length).getFloat32(36,true)).toBe(1)})
 it('rejects unsupported cubic, missing clip and bad speed',()=>{expect(()=>retimeClip(fixture('CUBICSPLINE'),'Move',2)).toThrow();expect(()=>retimeClip(fixture(),'Other',2)).toThrow();expect(()=>retimeClip(fixture(),'Move',0)).toThrow()})
 it('clones preview times without mutating source',()=>{const clip=new AnimationClip('Move',2,[new VectorKeyframeTrack('node.position',[0,2],[0,0,0,1,2,3])]),p=timingPreview(clip,.5);expect(p.duration).toBe(4);expect([...p.tracks[0].times]).toEqual([0,4]);expect([...clip.tracks[0].times]).toEqual([0,2]);expect([...p.tracks[0].values]).toEqual([...clip.tracks[0].values])})
})
