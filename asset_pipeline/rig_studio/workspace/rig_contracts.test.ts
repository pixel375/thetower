import {describe,it,expect} from 'vitest'
import raw from './rig_contracts.json'
import {validateContracts,checkRigContract} from './rig_contracts.js'
import {preset} from './template_fit.js'
const contracts=validateContracts(raw)
const copy=x=>JSON.parse(JSON.stringify(x))
function fixture(f){return {kind:'Skinned',meshCount:1,bones:f.joints.map((j,i)=>({name:j.name,index:i,parent:j.parent===null?null:f.joints.findIndex(p=>p.name===j.parent)})),clips:[...f.required_clips]}}
describe('Codex rig contracts',()=>{
 it('defines ten explicit families with only Scout reference status',()=>{expect(contracts.families.length).toBe(10);expect(contracts.families.filter(f=>f.status==='scout_reference').map(f=>f.id)).toEqual(['quadruped']);for(const f of contracts.families)expect(checkRigContract(fixture(f),f).pass).toBe(true)})
 it('rejects broken ancestry and duplicate family IDs',()=>{let r=copy(raw);r.families[0].joints[1].parent='absent';expect(()=>validateContracts(r)).toThrow();r=copy(raw);r.families.push(r.families[0]);expect(()=>validateContracts(r)).toThrow();r=copy(raw);r.families[0].joints[1].parent=r.families[0].joints[2].name;expect(()=>validateContracts(r)).toThrow()})
 it('rejects missing, duplicate and wrong-parent joints and clips',()=>{const f=contracts.families[0],i=fixture(f);i.bones[2].parent=0;i.bones.push({...i.bones[1],index:900});i.bones.pop();i.bones.splice(3,1);i.bones.push({...i.bones[1],index:900});i.clips=['Idle','Idle'];const r=checkRigContract(i,f);expect(r.pass).toBe(false);for(const msg of ['Wrong parent','Duplicate joint','Expected exactly one joint','Missing clip','Duplicate animation'])expect(r.errors.some(x=>x.includes(msg))).toBe(true)})
 it('allows and reports extra unique joints and clips',()=>{const f=contracts.families[0],i=fixture(f);i.bones.push({name:'sensor',index:100,parent:0});i.clips.push('Inspect');const r=checkRigContract(i,f);expect(r.pass).toBe(true);expect(r.extra_joints).toEqual(['sensor']);expect(r.extra_clips).toEqual(['Inspect'])})
 it('matches the four existing starting skeleton presets',()=>{for(const id of ['quadruped','biped','wheels','turret']){const f=contracts.families.find(f=>f.id===id),t=preset(id),i={kind:'Skinned',meshCount:1,clips:[],bones:t.joints.map((j,index)=>({name:j.name,index,parent:j.parent===null?null:t.joints.findIndex(p=>p.id===j.parent)}))};expect(checkRigContract(i,f,{checkClips:false}).errors).toEqual([])}})
})
