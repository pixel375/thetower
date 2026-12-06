// No renderer or network dependencies. Local file header and semantic rig inventory.
function check(ok,message){if(!ok)throw Error(message)}
export function inventory(buffer){
  check(buffer.byteLength>=20&&buffer.byteLength<=32*1024*1024,'GLB must be 20 bytes to 32 MiB.')
  const v=new DataView(buffer)
  check(v.getUint32(0,true)===0x46546c67&&v.getUint32(4,true)===2&&v.getUint32(8,true)===buffer.byteLength,'Invalid GLB header.')
  const n=v.getUint32(12,true)
  check(n>=2&&n<=buffer.byteLength-20&&v.getUint32(16,true)===0x4e4f534a,'Invalid GLB JSON chunk.')
  const d=JSON.parse(new TextDecoder().decode(new Uint8Array(buffer,20,n)))
  check(d&&typeof d==='object'&&!Array.isArray(d),'Invalid GLB document.')
  for(const table of ['buffers','images'])for(const x of d[table]??[])check(x&&typeof x==='object'&&!('uri' in x),'Only self-contained GLB is supported.')
  check(!(d.extensionsRequired??[]).some(x=>['KHR_draco_mesh_compression','EXT_meshopt_compression','KHR_texture_basisu'].includes(x)),'Compressed GLB requires a decoder.')
  const nodes=d.nodes??[],skins=d.skins??[],animations=d.animations??[]
  check(Array.isArray(nodes)&&nodes.length<=4096&&Array.isArray(skins)&&skins.length<=16&&Array.isArray(animations)&&animations.length<=128,'Model exceeds workspace limits.')
  const parents=new Map()
  nodes.forEach((node,i)=>{for(const c of node.children??[]){check(Number.isInteger(c)&&c>=0&&c<nodes.length&&c!==i&&!parents.has(c),'Invalid parent hierarchy.');parents.set(c,i)}})
  for(let i=0;i<nodes.length;i++){let p=i;const seen=new Set();while(p!==undefined){check(!seen.has(p),'Cycle in hierarchy.');seen.add(p);p=parents.get(p)}}
  const members=new Set()
  for(const s of skins)for(const j of s.joints??[]){check(Number.isInteger(j)&&j>=0&&j<nodes.length,'Invalid joint.');members.add(j)}
  check(members.size<=512,'Model exceeds 512 skin joints.')
  const bones=Array.from(members).map(index=>{let parent=parents.get(index);while(parent!==undefined&&!members.has(parent))parent=parents.get(parent);const node=nodes[index];return {index,name:node.name||'@node'+index,parent:parent??null,rest:Object.fromEntries(['matrix','translation','rotation','scale'].filter(k=>k in node).map(k=>[k,node[k]]))}})
  return {kind:skins.length?'Skinned':animations.length?'Animated nodes':'Static / unrigged',bones,clips:animations.map((a,i)=>a.name||'Animation '+(i+1)),meshCount:(d.meshes??[]).length}
}
export function profile(raw){
  check(raw&&raw.schema===1&&typeof raw.id==='string'&&/^[a-z0-9][a-z0-9_-]{0,63}$/.test(raw.id)&&typeof raw.display_name==='string'&&raw.display_name.length<=128,'Invalid profile identity.')
  check(raw.role_bones&&typeof raw.role_bones==='object'&&!Array.isArray(raw.role_bones),'Invalid role map.')
  const entries=Object.entries(raw.role_bones)
  check(entries.length>0&&entries.length<=512&&entries.every(([k,v])=>k.length<=128&&typeof v==='string'&&v.length<=256)&&new Set(entries.map(([,v])=>v)).size===entries.length,'Invalid or duplicate joint mapping.')
  check(raw.required_clips===undefined||(Array.isArray(raw.required_clips)&&raw.required_clips.length<=128&&raw.required_clips.every(x=>typeof x==='string')),'Invalid required clips.')
  return {schema:1,id:raw.id,display_name:raw.display_name,role_bones:Object.fromEntries(entries),required_clips:raw.required_clips??[]}
}
export function match(info,p){
  const counts=new Map();for(const b of info.bones)counts.set(b.name,(counts.get(b.name)??0)+1)
  const entries=Object.entries(p.role_bones),found=entries.filter(([,v])=>counts.get(v)===1)
  return {matched:found.length,total:entries.length,missing:entries.filter(([,v])=>counts.get(v)!==1).map(([k])=>k),missingClips:p.required_clips.filter(c=>!info.clips.includes(c)),roles:new Map(found.map(([k,v])=>[v,k]))}
}
