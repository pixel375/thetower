// Non-destructive translation-only rest-pivot correction for existing single-skin GLBs.
// Preserve the original weighted mesh, original BIN prefix, and rotation/scale animation channels.
import {Matrix4,Vector3,Quaternion} from 'three'
import {readGlb,encodeGlb} from './gait_export.js'
import {fromGlb,validateTemplate,worldMatrices} from './template_core.js'
const check=(ok,m)=>{if(!ok)throw Error(m)}
const close=(a,b,eps=1e-6)=>a.length===b.length&&a.every((v,i)=>Math.abs(v-b[i])<=eps)
const pos=m=>new Vector3().setFromMatrixPosition(m)
function matrix(n){
 return n.matrix?new Matrix4().fromArray(n.matrix):new Matrix4().compose(new Vector3().fromArray(n.translation??[0,0,0]),new Quaternion().fromArray(n.rotation??[0,0,0,1]),new Vector3().fromArray(n.scale??[1,1,1]))
}
function invert(m){check(Math.abs(m.determinant())>1e-12,'Singular transform.');return m.clone().invert()}
export function correctPivots(source,draft){
 const {json:d,bin}=readGlb(source),original=fromGlb(source,'Original'),edited=validateTemplate(draft)
 check(d.skins.length===1&&edited.joints.length===original.joints.length,'Keep existing joint count for pivot correction.')
 const ids=new Map(edited.joints.map(j=>[j.id,j]))
 for(const j of original.joints){
  const e=ids.get(j.id)
  check(e&&e.name===j.name&&e.parent===j.parent,'Keep original joint names and hierarchy for pivot correction.')
  check((close(j.rotation,e.rotation)||close(j.rotation,e.rotation.map(x=>-x)))&&close(j.scale,e.scale),'Pivot correction supports positions only. Reset joint rotations/scales.')
 }
 const oldWorld=worldMatrices(original),desired=worldMatrices(edited),nodes=d.nodes,skin=d.skins[0],parents=new Map()
 nodes.forEach((n,i)=>(n.children??[]).forEach(c=>parents.set(c,i)))
 const joints=new Set(skin.joints),old=new Map(),next=new Map(),offsets=new Map()
 function getOld(i){if(old.has(i))return old.get(i);const m=matrix(nodes[i]);if(parents.has(i))m.premultiply(getOld(parents.get(i)));old.set(i,m);return m}
 for(let i=0;i<nodes.length;i++)getOld(i)
 function getNext(i){
  if(next.has(i))return next.get(i)
  const n=nodes[i],parent=parents.has(i)?getNext(parents.get(i)):new Matrix4(),m=matrix(n)
  if(joints.has(i)){
   const target=desired.get('j'+i),before=oldWorld.get('j'+i)
   check(target&&close(before.elements,old.get(i).elements,1e-5),'Original joint world mismatch.')
   const local=invert(parent).multiply(target)
   const a=m.elements,b=local.elements
   check(a.slice(0,12).every((v,k)=>Math.abs(v-b[k])<1e-5)&&Math.abs(a[15]-b[15])<1e-5,'Unsupported pivot transform.')
   const delta=pos(local).sub(pos(m))
   if(delta.length()>1e-7){
    check(!n.matrix,'Matrix-authored joint correction is not supported; use TRS GLB.')
    check(n.mesh===undefined&&n.skin===undefined&&n.camera===undefined,'Joint also owns a mesh, skin or camera.')
    n.translation=pos(local).toArray();offsets.set(i,delta.toArray())
   }
   m.copy(local)
  }
  m.premultiply(parent);next.set(i,m);return m
 }
 for(let i=0;i<nodes.length;i++)getNext(i)
 check(offsets.size>0,'Move a joint point first.')
 for(let i=0;i<nodes.length;i++)if(!joints.has(i)&& (nodes[i].mesh!==undefined||nodes[i].camera!==undefined))check(close(old.get(i).elements,next.get(i).elements,1e-5),'Correction would move a mesh or camera node.')
 // Read only finite, non-sparse Float32 accessors with validated view bounds.
 function read(index,type,width){
  const a=d.accessors?.[index],v=d.bufferViews?.[a?.bufferView]
  check(a?.componentType===5126&&a.type===type&&!a.sparse&&v?.buffer===0&&!v.extensions&&Number.isInteger(a.count)&&a.count>0&&a.count<=100000,'Unsupported bind or animation accessor.')
  const start=(v.byteOffset??0)+(a.byteOffset??0),stride=v.byteStride??width*4,end=start+(a.count-1)*stride+width*4
  check(Number.isInteger(start)&&start>=0&&start%4===0&&Number.isInteger(stride)&&stride>=width*4&&stride%4===0&&end<=(v.byteOffset??0)+v.byteLength&&end<=d.buffers[0].byteLength,'Accessor out of bounds.')
  const view=new DataView(bin.buffer,bin.byteOffset,bin.byteLength),values=[]
  for(let i=0;i<a.count;i++)for(let k=0;k<width;k++){const f=view.getFloat32(start+i*stride+k*4,true);check(Number.isFinite(f),'Nonfinite accessor.');values.push(f)}
  return {count:a.count,values}
 }
 const parts=[bin];let size=bin.length
 function append(values,type,count){
  const bytes=new Uint8Array(values.length*4),v=new DataView(bytes.buffer)
  values.forEach((f,i)=>{check(Number.isFinite(f)&&Math.abs(f)<1e20,'Invalid output value.');v.setFloat32(i*4,f,true)})
  check(size+bytes.length<=60*1024*1024,'Candidate exceeds size limit.')
  const index=d.bufferViews.length;d.bufferViews.push({buffer:0,byteOffset:size,byteLength:bytes.length})
  const accessor=d.accessors.length;d.accessors.push({bufferView:index,componentType:5126,count,type});parts.push(bytes);size+=bytes.length;return accessor
 }
 const ib=skin.inverseBindMatrices===undefined?{count:skin.joints.length,values:skin.joints.flatMap(()=>new Matrix4().elements)}:read(skin.inverseBindMatrices,'MAT4',16)
 check(ib.count===skin.joints.length,'Bind matrix count mismatch.')
 const corrected=[]
 for(let k=0;k<skin.joints.length;k++){
  const i=skin.joints[k],prior=new Matrix4().fromArray(ib.values,k*16)
  const m=invert(next.get(i)).multiply(old.get(i)).multiply(prior)
  check(close(next.get(i).clone().multiply(m).elements,old.get(i).clone().multiply(prior).elements,1e-5),'Rest bind invariant failed.')
  corrected.push(...m.elements)
 }
 skin.inverseBindMatrices=append(corrected,'MAT4',ib.count)
 // Translation keys are absolute glTF TRS. Offset values, not cubic tangents.
 // Duplicate each modified sampler, leaving shared/rotation/scale samplers untouched.
 let translated=0
 for(const animation of d.animations??[]){
  for(const c of animation.channels){
   if(c.target.path!=='translation'||!offsets.has(c.target.node))continue
   const s=animation.samplers[c.sampler],a=read(s.output,'VEC3',3),times=d.accessors[s.input],kind=s.interpolation??'LINEAR'
   check(['LINEAR','STEP','CUBICSPLINE'].includes(kind)&&a.count===times.count*(kind==='CUBICSPLINE'?3:1),'Unsupported translation animation.')
   const delta=offsets.get(c.target.node)
   for(let i=0;i<a.count;i++)if(kind!=='CUBICSPLINE'||i%3===1)for(let k=0;k<3;k++)a.values[i*3+k]+=delta[k]
   c.sampler=animation.samplers.length;animation.samplers.push({...s,output:append(a.values,'VEC3',a.count)});translated++
  }
  const used=[...new Set(animation.channels.map(c=>c.sampler))],map=new Map(used.map((x,i)=>[x,i]))
  animation.samplers=used.map(x=>animation.samplers[x]);for(const c of animation.channels)c.sampler=map.get(c.sampler)
 }
 const merged=new Uint8Array(size);let off=0;for(const part of parts){merged.set(part,off);off+=part.length}d.buffers[0].byteLength=size
 return {bytes:encodeGlb(d,merged),changed:offsets.size,translated}
}
