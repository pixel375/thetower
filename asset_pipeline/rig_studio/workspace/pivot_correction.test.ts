import {describe,it,expect} from 'vitest'
import {Matrix4} from 'three'
import {encodeGlb,readGlb} from './gait_export.js'
import {fromGlb,moveJointWorld,addJoint,updateJoint} from './template_core.js'
import {correctPivots} from './pivot_correction.js'
function source(){
 const floats=[...new Matrix4().elements,...new Matrix4().makeTranslation(0,-1,0).elements,0,1,0,1,0,0,2,0]
 const bin=new Uint8Array(floats.length*4),v=new DataView(bin.buffer);floats.forEach((x,i)=>v.setFloat32(i*4,x,true))
 const d={asset:{version:'2.0'},buffers:[{byteLength:bin.length}],nodes:[{name:'root',children:[1]},{name:'tip',translation:[0,1,0]}],skins:[{joints:[0,1],inverseBindMatrices:0}],bufferViews:[{buffer:0,byteOffset:0,byteLength:128},{buffer:0,byteOffset:128,byteLength:8},{buffer:0,byteOffset:136,byteLength:24}],accessors:[{bufferView:0,componentType:5126,type:'MAT4',count:2},{bufferView:1,componentType:5126,type:'SCALAR',count:2,min:[0],max:[1]},{bufferView:2,componentType:5126,type:'VEC3',count:2}],animations:[{name:'Move',samplers:[{input:1,output:2}],channels:[{sampler:0,target:{node:1,path:'translation'}}]}]}
 return encodeGlb(d,bin)
}
function values(glb,i){const a=glb.json.accessors[i],v=glb.json.bufferViews[a.bufferView],d=new DataView(glb.bin.buffer,glb.bin.byteOffset,glb.bin.length);return Array.from({length:v.byteLength/4},(_,k)=>d.getFloat32(v.byteOffset+k*4,true))}
describe('existing-rig pivot correction',()=>{
 it('changes pivot and bind matrices without changing original binary prefix',()=>{const src=source(),t=moveJointWorld(fromGlb(src,'Rig'),'j1',[.25,1,0]),o=readGlb(correctPivots(src,t).bytes),a=readGlb(src);expect(o.json.nodes[1].translation).toEqual([.25,1,0]);expect(Array.from(o.bin.slice(0,a.bin.length))).toEqual(Array.from(a.bin));const v=values(o,o.json.skins[0].inverseBindMatrices);expect(v.slice(28,31)).toEqual([-.25,-1,0]);expect(values(o,o.json.animations[0].samplers[0].output)).toEqual([.25,1,0,.25,2,0])})
 it('rejects a moving joint that owns mesh index zero',()=>{const s=readGlb(source());s.json.nodes[1].mesh=0;const src=encodeGlb(s.json,s.bin),t=moveJointWorld(fromGlb(src,'Rig'),'j1',[.25,1,0]);expect(()=>correctPivots(src,t)).toThrow('Joint also owns')})
 it('rejects topology and rotation edits rather than silently rebinding',()=>{const src=source(),t=fromGlb(src,'Rig');expect(()=>correctPivots(src,addJoint(t,'extra','extra','j1'))).toThrow();expect(()=>correctPivots(src,updateJoint(t,'j1',{rotation:[0,0,1,0]}))).toThrow();expect(()=>correctPivots(src,t)).toThrow()})
})
