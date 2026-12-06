// Append only new animation data to a self-contained GLB. Never re-encode textures or geometry.
const assert=(ok,msg)=>{if(!ok)throw Error(msg)}
export function readGlb(buffer){
  assert(buffer instanceof ArrayBuffer&&buffer.byteLength>=28&&buffer.byteLength<=64*1024*1024,'Invalid GLB size.')
  const v=new DataView(buffer),len=v.getUint32(12,true)
  assert(v.getUint32(0,true)===0x46546c67&&v.getUint32(4,true)===2&&v.getUint32(8,true)===buffer.byteLength,'Invalid GLB header.')
  assert(v.getUint32(16,true)===0x4e4f534a&&len%4===0&&20+len+8<=buffer.byteLength,'Invalid JSON chunk.')
  const json=JSON.parse(new TextDecoder().decode(new Uint8Array(buffer,20,len))),offset=20+len,n=v.getUint32(offset,true)
  assert(v.getUint32(offset+4,true)===0x004e4942&&n%4===0&&offset+8+n===buffer.byteLength,'Expected one embedded BIN chunk.')
  assert(json.buffers?.length===1&&!json.buffers[0].uri&&Number.isInteger(json.buffers[0].byteLength)&&json.buffers[0].byteLength>=0&&json.buffers[0].byteLength<=n&&n-json.buffers[0].byteLength<=3,'Invalid embedded buffer.')
  assert(!(json.images??[]).some(i=>i.uri),'External images unsupported.')
  return {json,bin:new Uint8Array(buffer,offset+8,n)}
}
export function encodeGlb(json,bin){
  const j=new TextEncoder().encode(JSON.stringify(json)),n=(j.length+3)&~3,m=(bin.length+3)&~3
  const out=new ArrayBuffer(28+n+m),v=new DataView(out),bytes=new Uint8Array(out)
  v.setUint32(0,0x46546c67,true);v.setUint32(4,2,true);v.setUint32(8,out.byteLength,true);v.setUint32(12,n,true);v.setUint32(16,0x4e4f534a,true)
  bytes.fill(32,20,20+n);bytes.set(j,20);v.setUint32(20+n,m,true);v.setUint32(24+n,0x004e4942,true);bytes.set(bin,28+n)
  return out
}
export function exportMoveCandidate(source,patches){
  const {json,bin}=readGlb(source)
  const moves=(json.animations??[]).filter(a=>a.name==='Move')
  assert(moves.length===1,'Expected exactly one Move animation.')
  assert(Array.isArray(patches)&&patches.length>0&&patches.length<=13,'Invalid replacement channel count.')
  const move=moves[0],keys=new Set(),parts=[bin];let size=bin.length
  const append=(values,type,count,min,max)=>{
    const bytes=new Uint8Array(values.length*4),v=new DataView(bytes.buffer)
    for(let i=0;i<values.length;i++){assert(Number.isFinite(values[i]),'Nonfinite animation value.');v.setFloat32(i*4,values[i],true)}
    json.bufferViews??=[];json.accessors??=[]
    const view=json.bufferViews.length;json.bufferViews.push({buffer:0,byteOffset:size,byteLength:bytes.length})
    const index=json.accessors.length,accessor={bufferView:view,componentType:5126,count,type}
    if(min!==undefined){accessor.min=[min];accessor.max=[max]}
    json.accessors.push(accessor);parts.push(bytes);size+=bytes.length
    return index
  }
  for(const p of patches){
    assert(Number.isInteger(p.node)&&p.node>=0&&p.node<json.nodes.length,'Invalid animation target.')
    assert(p.path==='rotation'||p.path==='translation','Unsupported replacement property.')
    const key=p.node+':'+p.path
    assert(!keys.has(key),'Duplicate replacement channel.');keys.add(key)
    const times=Array.from(p.times),values=Array.from(p.values),stride=p.path==='rotation'?4:3
    assert(times.length>=2&&times.length<=1000&&values.length===times.length*stride&&times[0]===0,'Invalid keyframe data.')
    for(let i=1;i<times.length;i++)assert(times[i]>times[i-1],'Non-increasing keyframe times.')
    if(stride===4)for(let i=0;i<values.length;i+=4)assert(Math.abs(Math.hypot(...values.slice(i,i+4))-1)<.001,'Invalid quaternion.')
    const input=append(times,'SCALAR',times.length,times[0],times.at(-1)),output=append(values,stride===4?'VEC4':'VEC3',times.length)
    move.channels=move.channels.filter(c=>!(c.target.node===p.node&&c.target.path===p.path))
    const sampler=move.samplers.length
    move.samplers.push({input,output,interpolation:'LINEAR'})
    move.channels.push({sampler,target:{node:p.node,path:p.path}})
  }
  // Drop unused sampler references only. Original binary and original accessor indices stay intact.
  const used=[...new Set(move.channels.map(c=>c.sampler))],index=new Map(used.map((s,i)=>[s,i]))
  move.samplers=used.map(s=>move.samplers[s]);for(const c of move.channels)c.sampler=index.get(c.sampler)
  const merged=new Uint8Array(size);let off=0;for(const part of parts){merged.set(part,off);off+=part.length}
  json.buffers[0].byteLength=size
  return encodeGlb(json,merged)
}
export function patchesForPreview(clip,rig,actual,lower){
  const byObject=new Map([...actual].map(([i,o])=>[o,i])),targets=rig.legs.flatMap(l=>[l.hip,l.knee,l.foot]).map(o=>[o,'quaternion','rotation'])
  if(lower)targets.push([rig.body,'position','translation'])
  return targets.map(([o,property,path])=>{
    const track=clip.tracks.find(t=>t.name===o.uuid+'.'+property)
    assert(track&&byObject.has(o),'Missing baked channel or node mapping.')
    return {node:byObject.get(o),path,times:track.times,values:track.values}
  })
}
