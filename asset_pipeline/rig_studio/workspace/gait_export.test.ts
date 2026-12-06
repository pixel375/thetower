import {describe,it,expect} from 'vitest'
import {readGlb,encodeGlb,exportMoveCandidate} from './gait_export.js'
function fixture(){
 const json={asset:{version:'2.0'},buffers:[{byteLength:8}],bufferViews:[{buffer:0,byteOffset:0,byteLength:8}],accessors:[],nodes:[{}],images:[{bufferView:0,mimeType:'image/png'}],animations:[{name:'Idle',samplers:[],channels:[]},{name:'Move',samplers:[{input:0,output:0}],channels:[{sampler:0,target:{node:0,path:'rotation'}}]}]}
 return encodeGlb(json,new Uint8Array([1,2,3,4,5,6,7,8]))
}
const patch={node:0,path:'rotation',times:[0,1],values:[0,0,0,1,0,0,0,1]}
describe('candidate GLB patch',()=>{
 it('preserves original binary and Idle while replacing Move channel',()=>{const a=fixture(),original=readGlb(a),result=readGlb(exportMoveCandidate(a,[patch]));expect([...result.bin.slice(0,8)]).toEqual([...original.bin]);expect(result.json.images).toEqual(original.json.images);expect(result.json.animations[0]).toEqual(original.json.animations[0]);expect(result.json.animations[1].channels).toEqual([{sampler:0,target:{node:0,path:'rotation'}}]);expect(result.json.animations[1].samplers[0].interpolation).toBe('LINEAR');expect(result.json.buffers[0].byteLength).toBe(48)})
 it('rejects duplicate and invalid patches',()=>{expect(()=>exportMoveCandidate(fixture(),[patch,patch])).toThrow();expect(()=>exportMoveCandidate(fixture(),[{...patch,node:8}])).toThrow();expect(()=>exportMoveCandidate(fixture(),[{...patch,times:[0,0]}])).toThrow();expect(()=>exportMoveCandidate(fixture(),[{...patch,values:[0,0,0,0,0,0,0,1]}])).toThrow()})
 it('rejects invalid GLB',()=>expect(()=>readGlb(new ArrayBuffer(28))).toThrow())
})
