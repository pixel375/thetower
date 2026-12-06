import {Matrix4,Vector3,Quaternion} from 'three'
import {inventory} from './inventory.js'
import {readGlb} from './gait_export.js'
const assert=(ok,m)=>{if(!ok)throw Error(m)}
const copy=x=>JSON.parse(JSON.stringify(x))
const vec=(v,n)=>Array.isArray(v)&&v.length===n&&v.every(Number.isFinite)
const local=j=>new Matrix4().compose(new Vector3().fromArray(j.position),new Quaternion().fromArray(j.rotation),new Vector3().fromArray(j.scale))
function decompose(m){
 const p=new Vector3(),q=new Quaternion(),s=new Vector3();m.decompose(p,q,s)
 const rebuilt=new Matrix4().compose(p,q,s)
 assert(m.elements.every((x,i)=>Number.isFinite(x)&&Math.abs(x-rebuilt.elements[i])<1e-5),'Sheared or invalid transform; cannot represent as editable TRS.')
 return {position:p.toArray(),rotation:q.normalize().toArray(),scale:s.toArray()}
}
export function validateTemplate(t){
 assert(t?.schema===1&&t.kind==='tower-skeleton-template'&&typeof t.name==='string'&&t.name.trim().length>0&&t.name.length<=128,'Invalid template identity.')
 assert(Array.isArray(t.joints)&&t.joints.length<=512,'Maximum 512 joints.')
 const ids=new Set(),names=new Set()
 for(const j of t.joints){
  assert(typeof j.id==='string'&&/^[a-zA-Z0-9_-]{1,64}$/.test(j.id)&&!ids.has(j.id),'Invalid or duplicate joint ID.')
  assert(typeof j.name==='string'&&j.name.trim().length>0&&j.name.length<=128&&!names.has(j.name),'Joint names must be unique and nonempty.')
  assert(vec(j.position,3)&&j.position.every(x=>Math.abs(x)<=100)&&vec(j.rotation,4)&&Math.abs(Math.hypot(...j.rotation)-1)<.001&&vec(j.scale,3)&&j.scale.every(x=>x>=.0001&&x<=100),'Invalid joint TRS.')
  assert(j.parent===null||typeof j.parent==='string','Invalid parent.')
  ids.add(j.id);names.add(j.name)
 }
 const by=new Map(t.joints.map(j=>[j.id,j]))
 for(const j of t.joints){let node=j;const seen=new Set();while(node){assert(!seen.has(node.id),'Cyclic joint hierarchy.');seen.add(node.id);if(node.parent===null)break;assert(by.has(node.parent),'Missing parent.');node=by.get(node.parent)}}
 return {schema:1,kind:'tower-skeleton-template',name:t.name,joints:t.joints.map(j=>({id:j.id,name:j.name,parent:j.parent,position:[...j.position],rotation:[...j.rotation],scale:[...j.scale]}))}
}
export function emptyTemplate(name='Untitled rig'){return validateTemplate({schema:1,kind:'tower-skeleton-template',name,joints:[]})}
export function worldMatrices(t){
 const by=new Map(t.joints.map(j=>[j.id,j])),done=new Map()
 function get(id){if(done.has(id))return done.get(id);const j=by.get(id),m=local(j);if(j.parent!==null)m.premultiply(get(j.parent));done.set(id,m);return m}
 for(const j of t.joints)get(j.id);return done
}
export function fromGlb(buffer,name){
 const info=inventory(buffer),{json}=readGlb(buffer)
 assert(json.skins?.length===1&&info.bones.length>0,'Import requires exactly one nonempty skin.')
 const nodes=json.nodes,parents=new Map(),world=new Map()
 nodes.forEach((n,i)=>(n.children??[]).forEach(c=>parents.set(c,i)))
 function get(i){
  if(world.has(i))return world.get(i)
  const n=nodes[i],m=n.matrix?new Matrix4().fromArray(n.matrix):new Matrix4().compose(new Vector3().fromArray(n.translation??[0,0,0]),new Quaternion().fromArray(n.rotation??[0,0,0,1]),new Vector3().fromArray(n.scale??[1,1,1]))
  if(parents.has(i))m.premultiply(get(parents.get(i)))
  world.set(i,m);return m
 }
 const joints=info.bones.map(b=>{
  const m=get(b.index).clone();if(b.parent!==null)m.premultiply(get(b.parent).clone().invert())
  return {id:'j'+b.index,name:b.name,parent:b.parent===null?null:'j'+b.parent,...decompose(m)}
 })
 return validateTemplate({schema:1,kind:'tower-skeleton-template',name,joints})
}
export function addJoint(t,id,name,parent,position=[0,.1,0]){
 const next=copy(t);next.joints.push({id,name,parent,position,rotation:[0,0,0,1],scale:[1,1,1]});return validateTemplate(next)
}
export function updateJoint(t,id,patch){
 assert(t.joints.some(j=>j.id===id),'Unknown joint.')
 const next=copy(t);const j=next.joints.find(j=>j.id===id)
 for(const key of ['name','position','rotation','scale'])if(key in patch)j[key]=patch[key]
 return validateTemplate(next)
}
// Move one pivot in world space, keeping all other pivots fixed.
export function moveJointWorld(t,id,position,keepChildren=true){
 assert(vec(position,3)&&position.every(x=>Math.abs(x)<=100),'Invalid world position.')
 const old=worldMatrices(t),next=copy(t),j=next.joints.find(x=>x.id===id)
 assert(j,'Unknown joint.')
 const p=new Vector3().fromArray(position)
 if(j.parent!==null)p.applyMatrix4(old.get(j.parent).clone().invert())
 j.position=p.toArray()
 if(keepChildren){
  const updated=worldMatrices(next),inverse=updated.get(id).clone().invert()
  for(const child of next.joints.filter(x=>x.parent===id)){
   child.position=new Vector3().setFromMatrixPosition(old.get(child.id)).applyMatrix4(inverse).toArray()
  }
 }
 return validateTemplate(next)
}
export function removeLeaf(t,id){
 assert(t.joints.some(j=>j.id===id),'Unknown joint.')
 assert(!t.joints.some(j=>j.parent===id),'Remove child joints first, or reparent them.')
 return validateTemplate({...t,joints:t.joints.filter(j=>j.id!==id)})
}
export function reparent(t,id,parent){
 const before=worldMatrices(t),next=copy(t),joint=next.joints.find(j=>j.id===id)
 assert(joint,'Unknown joint.');joint.parent=parent
 validateTemplate(next)
 const m=before.get(id).clone();if(parent!==null)m.premultiply(before.get(parent).clone().invert())
 Object.assign(joint,decompose(m))
 return validateTemplate(next)
}
export class TemplateHistory{
 constructor(t){this.current=validateTemplate(t);this.past=[];this.future=[]}
 commit(t){const next=validateTemplate(t);this.past.push(this.current);if(this.past.length>100)this.past.shift();this.current=next;this.future=[]}
 undo(){if(this.past.length){this.future.push(this.current);this.current=this.past.pop()}}
 redo(){if(this.future.length){this.past.push(this.current);this.current=this.future.pop()}}
}
