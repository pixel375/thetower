// Structural contract only. No geometry, weight, contact or visual certification.
import {inventory} from './inventory.js'
const check=(ok,m)=>{if(!ok)throw Error(m)}
const unique=a=>new Set(a).size===a.length
const name=x=>typeof x==='string'&&x.length>0&&x.length<=128&&x.trim()===x
export function validateContracts(raw){
 check(raw?.schema===1&&raw.coordinate_system?.up==='+Y'&&raw.coordinate_system?.forward==='-Z'&&raw.coordinate_system?.units==='meters','Invalid contract coordinate convention.')
 check(raw.clip_semantics&&typeof raw.clip_semantics==='object'&&!Array.isArray(raw.clip_semantics),'Missing clip semantics.')
 const semantics=raw.clip_semantics
 check(Object.entries(semantics).every(([k,v])=>name(k)&&['loop','one_shot'].includes(v)),'Invalid clip semantics.')
 check(Array.isArray(raw.families)&&raw.families.length>0&&raw.families.length<=64&&unique(raw.families.map(f=>f.id)),'Invalid or duplicate rig families.')
 for(const f of raw.families){
  check(typeof f.id==='string'&&/^[a-z][a-z0-9_-]{0,63}$/.test(f.id)&&name(f.name)&&['draft','scout_reference'].includes(f.status),'Invalid family identity.')
  check(Array.isArray(f.joints)&&f.joints.length>0&&f.joints.length<=512&&f.joints.every(j=>name(j.name)&&(j.parent===null||name(j.parent)))&&unique(f.joints.map(j=>j.name)),'Invalid or duplicate required joints: '+f.id)
  const by=new Map(f.joints.map(j=>[j.name,j]))
  check(f.joints.filter(j=>j.parent===null).length===1,'Expected one required root: '+f.id)
  for(const j of f.joints){let p=j;const seen=new Set();while(p.parent!==null){check(!seen.has(p.name)&&by.has(p.parent),'Invalid joint ancestry: '+f.id);seen.add(p.name);p=by.get(p.parent)}}
  check(Array.isArray(f.required_clips)&&f.required_clips.length>0&&Array.isArray(f.optional_clips),'Missing clip policy: '+f.id)
  const clips=[...f.required_clips,...f.optional_clips]
  check(unique(clips)&&clips.every(c=>name(c)&&Object.hasOwn(semantics,c)),'Invalid clip policy: '+f.id)
  check(Array.isArray(f.procedural_controls)&&f.procedural_controls.every(name)&&typeof f.notes==='string'&&f.notes.length>0,'Missing usage policy: '+f.id)
 }
 return raw
}
export function checkRigContract(info,family,{checkClips=true}={}){
 const errors=[],byName=new Map(),byIndex=new Map(info.bones.map(b=>[b.index,b]))
 for(const b of info.bones){const a=byName.get(b.name)??[];a.push(b);byName.set(b.name,a)}
 for(const [n,a] of byName)if(a.length!==1)errors.push('Duplicate joint: '+n)
 if(info.kind!=='Skinned'||!info.meshCount)errors.push('Expected a skinned mesh inventory.')
 for(const j of family.joints){
  const matches=byName.get(j.name)??[]
  if(matches.length!==1){errors.push('Expected exactly one joint: '+j.name);continue}
  const b=matches[0],parent=b.parent===null?null:byIndex.get(b.parent)?.name
  if(parent!==j.parent)errors.push('Wrong parent: '+j.name+' (expected '+String(j.parent)+', found '+String(parent)+')')
 }
 if(checkClips){
  if(!unique(info.clips))errors.push('Duplicate animation clip name.')
  for(const c of family.required_clips)if(!info.clips.includes(c))errors.push('Missing clip: '+c)
 }
 const required=new Set(family.joints.map(j=>j.name)),known=new Set([...family.required_clips,...family.optional_clips])
 return {family:family.id,status:family.status,pass:errors.length===0,errors,extra_joints:info.bones.filter(b=>!required.has(b.name)).map(b=>b.name),extra_clips:checkClips?info.clips.filter(c=>!known.has(c)):[],scope:checkClips?'joint names, hierarchy, and clip names only':'joint names and hierarchy only'}
}
export function checkGlbContract(buffer,contract){
 return checkRigContract(inventory(buffer),contract)
}
