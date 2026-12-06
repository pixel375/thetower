// Actual Scout exaggerated gait trial. No geometry, UV, texture or rest-rig edits.
import {readFileSync,writeFileSync} from 'node:fs'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {inventory,profile} from './inventory.js'
import {resolveLegs,bakeGait} from './gait.js'
import {auditPlayback} from './gait_audit.js'
import {readGlb,encodeGlb,exportMoveCandidate,patchesForPreview} from './gait_export.js'
import {validateContracts,checkGlbContract} from './rig_contracts.js'
const [input,output,reportPath]=process.argv.slice(2)
const raw=readFileSync(input),source=raw.buffer.slice(raw.byteOffset,raw.byteOffset+raw.byteLength),info=inventory(source)
const original=readGlb(source),copy=structuredClone(original.json)
delete copy.images;delete copy.textures;delete copy.materials;delete copy.samplers
for(const mesh of copy.meshes)for(const p of mesh.primitives)delete p.material
const gltf=await new GLTFLoader().parseAsync(encodeGlb(copy,original.bin),'')
const actual=new Map()
gltf.scene.traverse(o=>{if(o.isBone){const a=gltf.parser.associations.get(o);if(a&&typeof a.nodes==='number')actual.set(a.nodes,o)}})
const rig=resolveLegs(info,actual,profile(JSON.parse(readFileSync(new URL('./scout.json',import.meta.url),'utf8')))),move=gltf.animations.find(c=>c.name==='Move')
const trials=[]
let chosen=null
// Deliberately wider *preview* motion envelope than the rejected tiny Scout.
// The old production-sized .364m envelope is not silently relaxed.
for(const [factor,lower,lift] of [[3,20,3.5],[2.8,20,3],[2.5,18,3],[2.5,20,2.5],[2.2,18,2.5],[2,15,2.5]]){
 const baked=bakeGait(gltf.scene,move,rig,factor,lower,10,lift)
 const audit=auditPlayback(gltf.scene,baked.clip,rig,{samples:129})
 const travel=Math.min(...baked.stats.legs.map(l=>l.achievedMm))
 const ok=travel>=50&&audit.minBendDeg>=9.75&&audit.maxLoopVertexDeltaMm<=.2&&audit.min[1]>=-.003&&audit.max[1]<=.724&&[0,2].every(i=>audit.min[i]>=-.42&&audit.max[i]<=.42)
 const row={factor,lower,lift,travel,audit,stats:baked.stats,pass:ok};trials.push(row);console.log('P11_VISUAL_GAIT_TRIAL',JSON.stringify(row))
 if(ok){chosen={baked,row};break}
}
if(!chosen)throw Error('No larger gait satisfies the bounded geometry and travel trial; new leg design may be necessary.')
const exported=readGlb(exportMoveCandidate(source,patchesForPreview(chosen.baked.clip,rig,actual,chosen.row.lower)))
exported.json.animations=exported.json.animations.filter(a=>a.name==='Move')
const bytes=encodeGlb(exported.json,exported.bin)
const check=(ok,msg)=>{if(!ok)throw Error(msg)}
for(const table of ['nodes','skins','meshes','materials','images','textures'])check(JSON.stringify(original.json[table])===JSON.stringify(exported.json[table]),'Changed '+table)
check(Buffer.from(original.bin).equals(Buffer.from(exported.bin.subarray(0,original.bin.length))),'Original binary changed')
const contract=validateContracts(JSON.parse(readFileSync(new URL('./rig_contracts.json',import.meta.url),'utf8'))).families.find(f=>f.id==='quadruped')
check(checkGlbContract(bytes,contract).pass,'Move-only contract')
writeFileSync(output,new Uint8Array(bytes),{flag:'wx'})
writeFileSync(reportPath,JSON.stringify({chosen:chosen.row,trials,clips:['Move'],sourceGeometryPreserved:true},null,2),{flag:'wx'})
console.log('P11_VISUAL_GAIT_EXPORTED travel_mm='+chosen.row.travel)
