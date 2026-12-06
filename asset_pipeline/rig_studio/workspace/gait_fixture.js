// Geometry/skin/animation-only GLB for Node fixture; production source bytes unchanged.
import {readFileSync} from 'node:fs'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {inventory,profile} from './inventory.js'
import {resolveLegs,bakeGait} from './gait.js'
import {auditPlayback} from './gait_audit.js'
const raw=readFileSync(process.argv[2]),array=raw.buffer.slice(raw.byteOffset,raw.byteOffset+raw.byteLength),info=inventory(array)
const len=raw.readUInt32LE(12),json=JSON.parse(raw.subarray(20,20+len).toString())
delete json.images;delete json.textures;delete json.materials;delete json.samplers
for(const mesh of json.meshes??[])for(const p of mesh.primitives)delete p.material
const j=Buffer.from(JSON.stringify(json)),n=(j.length+3)&~3,head=Buffer.alloc(20+n,32),tail=raw.subarray(20+len)
head.writeUInt32LE(0x46546c67,0);head.writeUInt32LE(2,4);head.writeUInt32LE(head.length+tail.length,8);head.writeUInt32LE(n,12);head.writeUInt32LE(0x4e4f534a,16);j.copy(head,20)
const bytes=Buffer.concat([head,tail]);const gltf=await new GLTFLoader().parseAsync(bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+bytes.byteLength),'')
const actual=new Map()
gltf.scene.traverse(o=>{if(o.isBone){const a=gltf.parser.associations.get(o);if(a&&typeof a.nodes==='number')actual.set(a.nodes,o)}})
const rig=resolveLegs(info,actual,profile(JSON.parse(readFileSync(process.argv[3],'utf8')))),move=gltf.animations.find(c=>c.name==='Move')
const original=JSON.stringify(move.toJSON?.()??move.tracks.map(t=>Array.from(t.values)))
const one=bakeGait(gltf.scene,move,rig,1,0),two=bakeGait(gltf.scene,move,rig,1.5,3)
if(one.stats.legs.some(l=>Math.abs(l.baselineMm-l.achievedMm)>.01))throw Error('Baseline not preserved')
if(!two.stats.legs.every(l=>Number.isFinite(l.achievedMm)&&l.achievedMm>=0))throw Error('Invalid measured travel')
if(!two.stats.legs.some(l=>l.achievedMm>l.baselineMm+1))throw Error('No increased ankle travel')
if(JSON.stringify(move.toJSON?.()??move.tracks.map(t=>Array.from(t.values)))!==original)throw Error('Authored animation changed')
if(two.stats.minBend<9.999)throw Error('Bend limit not enforced')
const baseline=auditPlayback(gltf.scene,move,rig,{samples:129})
const adjusted=auditPlayback(gltf.scene,two.clip,rig,{samples:129})
// Report quality rather than suppress experimental previews; export remains disabled.
const envelope=a=>a.min[0]>=-.364&&a.max[0]<=.364&&a.min[1]>=-.003&&a.max[1]<=.724&&a.min[2]>=-.364&&a.max[2]<=.364
const checks={baselineEnvelope:envelope(baseline),previewEnvelope:envelope(adjusted),previewMinBendAtLeast9Deg:adjusted.minBendDeg>=9,previewLoopWithin2mm:adjusted.maxLoopVertexDeltaMm<=2}
console.log('RS_GAIT_FIXTURE_OK',JSON.stringify(two.stats))
console.log('RS_GAIT_DEFORMED_AUDIT',JSON.stringify({baseline,adjusted,checks}))
