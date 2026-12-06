// Append-only retiming of one named clip. Geometry, weights and all key values remain unchanged.
import {readGlb,encodeGlb} from './gait_export.js'
const check=(ok,m)=>{if(!ok)throw Error(m)}
function speed(value){check(Number.isFinite(value)&&value>=.25&&value<=4,'Speed must be 0.25–4×.');return value}
export function retimeClip(source,name,factor){
 speed(factor)
 const {json:d,bin}=readGlb(source),matches=(d.animations??[]).filter(a=>a.name===name)
 check(typeof name==='string'&&name.length>0&&matches.length===1,'Choose a uniquely named original clip.')
 const a=matches[0],parts=[bin],mapped=new Map();let size=bin.length,duration=0
 check(Array.isArray(a.samplers)&&a.samplers.length>0&&a.samplers.length<=2048,'Unsupported animation sampler count.')
 // Cubic tangents depend on time scale; do not silently alter their meaning.
 for(const s of a.samplers)check(['LINEAR','STEP'].includes(s.interpolation??'LINEAR'),'Timing correction currently supports linear or step keyframes, not cubic spline.')
 for(const s of a.samplers){
  if(mapped.has(s.input)){s.input=mapped.get(s.input);continue}
  const input=s.input,acc=d.accessors?.[input],view=d.bufferViews?.[acc?.bufferView]
  check(acc?.type==='SCALAR'&&acc.componentType===5126&&!acc.sparse&&view?.buffer===0&&!view.extensions&&Number.isInteger(acc.count)&&acc.count>0&&acc.count<=100000,'Unsupported animation time accessor.')
  const base=view.byteOffset??0,offset=acc.byteOffset??0,start=base+offset,stride=view.byteStride??4
  check(Number.isInteger(base)&&base>=0&&Number.isInteger(offset)&&offset>=0&&start%4===0&&Number.isInteger(stride)&&stride>=4&&stride%4===0&&offset+(acc.count-1)*stride+4<=view.byteLength&&start+(acc.count-1)*stride+4<=d.buffers[0].byteLength,'Animation time accessor out of bounds.')
  const bytes=new Uint8Array(acc.count*4),out=new DataView(bytes.buffer),src=new DataView(bin.buffer,bin.byteOffset,bin.byteLength)
  let prev=-1,first=0
  for(let i=0;i<acc.count;i++){
   const t=src.getFloat32(start+i*stride,true),v=Math.fround(t/factor)
   check(Number.isFinite(t)&&t>=0&&Number.isFinite(v)&&v>prev,'Invalid or collapsed animation times.')
   if(i===0)first=v;prev=v;out.setFloat32(i*4,v,true)
  }
  duration=Math.max(duration,prev)
  check(size+bytes.length<=31*1024*1024,'Candidate exceeds size limit.')
  const vi=d.bufferViews.length;d.bufferViews.push({buffer:0,byteOffset:size,byteLength:bytes.length})
  const ai=d.accessors.length;d.accessors.push({bufferView:vi,componentType:5126,count:acc.count,type:'SCALAR',min:[first],max:[prev]})
  mapped.set(input,ai);s.input=ai;parts.push(bytes);size+=bytes.length
 }
 check(duration>0,'Clip has no positive duration.')
 const merged=new Uint8Array(size);let offset=0;for(const p of parts){merged.set(p,offset);offset+=p.length}
 d.buffers[0].byteLength=size
 const bytes=encodeGlb(d,merged);check(bytes.byteLength<=32*1024*1024,'Candidate exceeds workspace limit.')
 return {bytes,duration}
}
export function timingPreview(clip,factor){
 speed(factor);check(clip&&clip.duration>0&&clip.tracks.length,'Choose an original animation.')
 const result=clip.clone();result.name=clip.name+' · timing preview'
 for(const track of result.tracks)track.scale(1/factor)
 result.duration=clip.duration/factor
 return result
}
