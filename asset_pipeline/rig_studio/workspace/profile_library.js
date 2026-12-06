import {profile} from './inventory.js'
const KEY='tower-rig-studio.profiles.v1'
const MAX=32
const MAX_BYTES=512*1024
export function loadLibrary(storage,builtin){
  const first=profile(builtin)
  try{
    const raw=storage?.getItem(KEY)
    if(!raw)return {items:[first],warning:''}
    if(raw.length>MAX_BYTES)throw Error('Saved library too large.')
    const list=JSON.parse(raw)
    if(!Array.isArray(list)||list.length>MAX)throw Error('Invalid saved library.')
    const seen=new Set([first.id]),items=[first]
    for(const item of list){const p=profile(item);if(seen.has(p.id))throw Error('Duplicate saved profile.');seen.add(p.id);items.push(p)}
    return {items,warning:''}
  }catch(e){return {items:[first],warning:'Saved profiles could not be loaded: '+String(e)}}
}
export function saveLibrary(storage,items,builtinId){
  const custom=items.filter(x=>x.id!==builtinId).map(profile)
  if(custom.length>MAX)throw Error('Maximum 32 custom profiles.')
  if(new Set(custom.map(x=>x.id)).size!==custom.length)throw Error('Duplicate profile IDs.')
  const raw=JSON.stringify(custom)
  if(raw.length>MAX_BYTES)throw Error('Library exceeds storage limit.')
  if(!storage)throw Error('Browser storage unavailable. Export your profile instead.')
  storage.setItem(KEY,raw)
}
export function deriveProfile(info,id,name){
  if(!info?.bones?.length)throw Error('Load a skinned model first.')
  const names=info.bones.map(b=>b.name)
  if(names.some(n=>typeof n!=='string'||!n||n.startsWith('@node'))||new Set(names).size!==names.length)throw Error('All joints need distinct explicit names.')
  // Neutral stable role keys; user can edit these in the profile form.
  return profile({schema:1,id,display_name:name,role_bones:Object.fromEntries(names.map((n,i)=>['joint_'+(i+1),n])),required_clips:[]})
}
export function editRoles(p,entries,requiredClips){
  if(entries.some(([k,v])=>!k.trim()||!v.trim()))throw Error('Role and joint names cannot be empty.')
  if(new Set(entries.map(([k])=>k)).size!==entries.length)throw Error('Role names must be unique.')
  return profile({...p,role_bones:Object.fromEntries(entries),required_clips:requiredClips})
}
