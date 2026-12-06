import {describe,it,expect} from 'vitest'
import {inventory,profile,match} from './inventory.js'
function glb(d){const j=new TextEncoder().encode(JSON.stringify(d)),n=(j.length+3)&~3,b=new ArrayBuffer(20+n),v=new DataView(b);v.setUint32(0,0x46546c67,true);v.setUint32(4,2,true);v.setUint32(8,b.byteLength,true);v.setUint32(12,n,true);v.setUint32(16,0x4e4f534a,true);new Uint8Array(b,20).fill(32);new Uint8Array(b,20,j.length).set(j);return b}
const d={nodes:[{name:'body',children:[1]},{name:'leg.L'}],skins:[{joints:[0,1]}],animations:[{name:'Move'}]}
const p=profile({schema:1,id:'test',display_name:'Test',role_bones:{body:'body',foot:'leg.L'},required_clips:['Move']})
describe('custom workspace inventory',()=>{
it('matches original names',()=>{const x=inventory(glb(d));expect(x.bones[1].parent).toBe(0);expect(match(x,p).matched).toBe(2)})
it('rejects remote resources',()=>expect(()=>inventory(glb({...d,images:[{uri:'https://example.org/a.png'}]}))).toThrow())
it('rejects cycles',()=>expect(()=>inventory(glb({nodes:[{children:[1]},{children:[0]}]}))).toThrow())
it('accepts static',()=>expect(inventory(glb({nodes:[{}]})).kind).toBe('Static / unrigged'))
it('rejects duplicate mapping',()=>expect(()=>profile({...p,role_bones:{a:'leg.L',b:'leg.L'}})).toThrow())
})
