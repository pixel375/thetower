import {describe,it,expect} from 'vitest'
import {loadLibrary,saveLibrary,deriveProfile,editRoles} from './profile_library.js'
const builtin={schema:1,id:'scout',display_name:'Scout',role_bones:{hip:'hip'},required_clips:[]}
const test={schema:1,id:'custom',display_name:'Custom',role_bones:{a:'bone'},required_clips:[]}
function storage(){const m=new Map();return {getItem:k=>m.get(k)??null,setItem:(k,v)=>m.set(k,v)}}
describe('local profile library',()=>{
  it('persists custom profiles without replacing the builtin',()=>{const s=storage();saveLibrary(s,[builtin,test],builtin.id);expect(loadLibrary(s,builtin).items).toEqual([builtin,test])})
  it('recovers malformed storage',()=>{const s={getItem:()=>'{'};const result=loadLibrary(s,builtin);expect(result.items).toEqual([builtin]);expect(result.warning).not.toBe('')})
  it('derives unique joints without claiming clip compatibility',()=>{const p=deriveProfile({bones:[{name:'hip'},{name:'foot'}]},'new','New');expect(p.role_bones).toEqual({joint_1:'hip',joint_2:'foot'});expect(p.required_clips).toEqual([])})
  it('rejects duplicate and unnamed joints',()=>{expect(()=>deriveProfile({bones:[{name:'hip'},{name:'hip'}]},'new','New')).toThrow();expect(()=>deriveProfile({bones:[{name:'@node1'}]},'new','New')).toThrow()})
  it('edits roles with duplicate checks',()=>{expect(editRoles(test,[['left','a'],['right','b']],['Move']).role_bones).toEqual({left:'a',right:'b'});expect(()=>editRoles(test,[['left','a'],['left','b']],[])).toThrow();expect(()=>editRoles(test,[['a','bone'],['b','bone']],[])).toThrow()})
  it('does not silently persist without storage',()=>expect(()=>saveLibrary(null,[builtin,test],builtin.id)).toThrow())
})
