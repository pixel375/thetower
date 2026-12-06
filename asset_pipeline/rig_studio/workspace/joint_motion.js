// Scoped local-channel amplitude edit about the first key. Source GLB never modified.
import {Quaternion} from 'three'
import {readGlb,encodeGlb} from './gait_export.js'
const check=(ok,m)=>{if(!ok)throw Error(m)}
function clipOf(d,name){
 const matches=(d.animations??[]).filter(a=>a.name===name)
 check(typeof name==='string'&&name.length>0&&matches.length===1,'Choose a uniquely named original clip.')
 return matches[0]
}
function read(d,bin,index,type,width){
 const a=d.accessors?.[index],v=d.bufferViews?.[a?.bufferView]
 check(a?.type===type&&a.componentType===5126&&!a.sparse&&v?.buffer===0&&!v.extensions&&Number.isInteger(a.count)&&a.count>0&&a.count<=100000,'Unsupported animation accessor.')
 const base=v.byteOffset??0,offset=a.byteOffset??0,start=base+offset,stride=v.byteStride??width*4,used=(a.count-1)*stride+width*4
 check(Number.isInteger(base)&&base>=0&&Number.isInteger(offset)&&offset>=0&&start%4===0&&Number.isInteger(stride)&&stride>=width*4&&stride%4===0&&offset+used<=v.byteLength&&start+used<=d.buffers[0].byteLength,'Animation accessor out of bounds.')
 const view=new DataView(bin.buffer,bin.byteOffset,bin.byteLength),values=new Float32Array(a.count*width)
 for(let i=0;i<a.count;i++)for(let k=0;k<width;k++){const x=view.getFloat32(start+i*stride+k*4,true);check(Number.isFinite(x),'Nonfinite animation key.');values[i*width+k]=x}
 return {count:a.count,values}
}
export function motionOptions(source,name){
 const {json:d}=readGlb(source),clip=clipOf(d,name),members=new Set((d.skins??[]).flatMap(s=>s.joints)),parents=new Map()
 d.nodes.forEach((n,i)=>(n.children??[]).forEach(c=>parents.set(c,i)))
 const eligible=i=>{
  if(!members.has(i)||d.nodes[i].matrix||['base','aim_pivot'].includes(d.nodes[i].name))return false
  let p=parents.get(i),seen=new Set([i])
  while(p!==undefined&&!seen.has(p)){if(members.has(p))return true;seen.add(p);p=parents.get(p)}
  return false
 }
 const channels=clip.channels.filter(c=>eligible(c.target.node)&&['rotation','translation'].includes(c.target.path)&&['LINEAR','STEP'].includes(clip.samplers[c.sampler]?.interpolation??'LINEAR'))
 return channels.filter(c=>clip.channels.filter(x=>x.target.node===c.target.node&&x.target.path===c.target.path).length===1).map(c=>({node:c.target.node,path:c.target.path,name:d.nodes[c.target.node].name??'Joint '+c.target.node}))
}
export function adjustJointMotion(source,name,node,path,factor){
 check(Number.isFinite(factor)&&factor>=0&&factor<=2,'Motion multiplier must be 0–2×.')
 check(motionOptions(source,name).some(o=>o.node===node&&o.path===path),'Choose a supported non-root joint rotation or translation.')
 const {json:d,bin}=readGlb(source),clip=clipOf(d,name),channel=clip.channels.find(c=>c.target.node===node&&c.target.path===path),sampler=clip.samplers[channel.sampler]
 const rotation=path==='rotation',width=rotation?4:3,type=rotation?'VEC4':'VEC3'
 const times=read(d,bin,sampler.input,'SCALAR',1),keys=read(d,bin,sampler.output,type,width)
 check(keys.count===times.count&&times.count>=2,'Expected matching animated keys.')
 for(let i=0;i<times.count;i++)check(times.values[i]>=0&&(i===0||times.values[i]>times.values[i-1]),'Invalid animation times.')
 const values=new Float32Array(keys.values.length)
 if(rotation){
  const first=new Quaternion().fromArray(keys.values,0)
  check(Math.abs(first.length()-1)<.001,'Invalid first quaternion.');first.normalize()
  const q=new Quaternion(),result=new Quaternion(),previous=new Quaternion()
  for(let i=0;i<keys.count;i++){
   q.fromArray(keys.values,i*4);check(Math.abs(q.length()-1)<.001,'Invalid rotation key.');q.normalize()
   const angle=first.angleTo(q)
   // No ambiguous >180 degree branch or amplified near-half-turn. Continuous spins are not supported.
   check(angle<Math.PI*2/3&&angle*factor<Math.PI*0.95,'Large rotation or continuous spin: use Blender for this clip.')
   result.copy(first).slerp(q,factor).normalize()
   if(i&&previous.dot(result)<0)result.set(-result.x,-result.y,-result.z,-result.w)
   result.toArray(values,i*4);previous.copy(result)
  }
 }else{
  for(let i=0;i<keys.count;i++)for(let k=0;k<3;k++){const x=keys.values[k]+(keys.values[i*3+k]-keys.values[k])*factor;check(Number.isFinite(x)&&Math.abs(x)<100,'Translation exceeds correction bounds.');values[i*3+k]=x}
 }
 const payload=new Uint8Array(values.length*4),v=new DataView(payload.buffer)
 values.forEach((x,i)=>v.setFloat32(i*4,x,true))
 check(bin.length+payload.length<=31*1024*1024,'Candidate exceeds size limit.')
 const vi=d.bufferViews.length;d.bufferViews.push({buffer:0,byteOffset:bin.length,byteLength:payload.length})
 const ai=d.accessors.length;d.accessors.push({bufferView:vi,componentType:5126,count:keys.count,type})
 // Duplicate the sampler; it may be shared with an unrelated channel.
 channel.sampler=clip.samplers.length;clip.samplers.push({...sampler,output:ai})
 const used=[...new Set(clip.channels.map(c=>c.sampler))],mapping=new Map(used.map((s,i)=>[s,i]))
 clip.samplers=used.map(s=>clip.samplers[s]);for(const c of clip.channels)c.sampler=mapping.get(c.sampler)
 const merged=new Uint8Array(bin.length+payload.length);merged.set(bin);merged.set(payload,bin.length);d.buffers[0].byteLength=merged.length
 const bytes=encodeGlb(d,merged);check(bytes.byteLength<=32*1024*1024,'Candidate exceeds workspace limit.')
 return {bytes,times:times.values,original:keys.values,values,path,node}
}
export function motionPreview(clip,bone,patch){
 check(clip&&bone,'Missing loaded joint or clip.')
 const property=patch.path==='rotation'?'quaternion':'position'
 const names=new Set([bone.name+'.'+property,bone.uuid+'.'+property])
 const matching=clip.tracks.map((t,i)=>({t,i})).filter(x=>names.has(x.t.name))
 check(matching.length===1,'Cannot uniquely map animation track to loaded joint.')
 const {t,i}=matching[0]
 check(t.times.length===patch.times.length&&t.values.length===patch.original.length&&t.times.every((x,k)=>Math.abs(x-patch.times[k])<1e-6)&&t.values.every((x,k)=>Math.abs(x-patch.original[k])<1e-4),'Loaded track differs from source channel.')
 const result=clip.clone();result.name=clip.name+' · joint motion preview'
 result.tracks[i].values.set(patch.values)
 return result
}
