// Geometry/skin/animation-only GLB for Node fixture; production source bytes unchanged.
import {readFileSync,writeFileSync} from 'node:fs'
import {fromGlb,validateTemplate,worldMatrices,reparent,moveJointWorld} from './template_core.js'
import {preset,fitTemplate,templateBounds} from './template_fit.js'
import {Box3,Vector3} from 'three'
import {OriginalPlayback} from './original_playback.js'
import {ScoutGaitSession} from './scout_gait_session.js'
import {correctPivots} from './pivot_correction.js'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {inventory,profile} from './inventory.js'
import {resolveLegs,bakeGait} from './gait.js'
import {auditPlayback,scoutQuality} from './gait_audit.js'
import {fitScoutGait} from './gait_fit.js'
import {readGlb,encodeGlb,exportMoveCandidate,patchesForPreview} from './gait_export.js'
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
const checks={baseline:scoutQuality(baseline,10),preview:scoutQuality(adjusted,10)}
if(!checks.baseline.pass)throw Error('Baseline replay audit regression')
if(!checks.preview.seam)throw Error('Adjusted replay loop still discontinuous: '+adjusted.maxLoopVertexDeltaMm+' mm')
const fitted=fitScoutGait(gltf.scene,move,rig,1.5,3,10,{samples:129})
if(!fitted.result||!fitted.quality.pass||fitted.factor<=1)throw Error('No increased-travel envelope-compatible trial: '+JSON.stringify(fitted.trials))
if(fitted.result.stats.legs.some(l=>l.achievedMm<=l.baselineMm))throw Error('Fitted leg did not improve travel')
console.log('RS_GAIT_FIT_OK',JSON.stringify({factor:fitted.factor,stats:fitted.result.stats,audit:fitted.audit,trials:fitted.trials.map(t=>({factor:t.factor,quality:t.quality}))}))
console.log('RS_GAIT_FIXTURE_OK',JSON.stringify(two.stats))
console.log('RS_GAIT_DEFORMED_AUDIT',JSON.stringify({baseline,adjusted,checks}))

const exported=exportMoveCandidate(array,patchesForPreview(fitted.result.clip,rig,actual,3))
const src=readGlb(array),out=readGlb(exported)
for(const key of ['nodes','skins','meshes','materials','images','textures','samplers'])if(JSON.stringify(src.json[key])!==JSON.stringify(out.json[key]))throw Error('Export modified '+key)
if(JSON.stringify(src.json.animations.find(a=>a.name==='Idle'))!==JSON.stringify(out.json.animations.find(a=>a.name==='Idle')))throw Error('Idle modified')
if(!Buffer.from(src.bin).equals(Buffer.from(out.bin.subarray(0,src.bin.length))))throw Error('Original binary bytes changed')
const candidateJson=out.json
delete candidateJson.images;delete candidateJson.textures;delete candidateJson.materials;delete candidateJson.samplers
for(const mesh of candidateJson.meshes??[])for(const p of mesh.primitives)delete p.material
const round=await new GLTFLoader().parseAsync(encodeGlb(candidateJson,out.bin),'')
const roundActual=new Map()
round.scene.traverse(o=>{if(o.isBone){const a=round.parser.associations.get(o);if(a&&typeof a.nodes==='number')roundActual.set(a.nodes,o)}})
const roundRig=resolveLegs(info,roundActual,profile(JSON.parse(readFileSync(process.argv[3],'utf8'))))
const candidate=round.animations.find(c=>c.name==='Move')
if(!candidate||Math.abs(candidate.duration-move.duration)>.00001)throw Error('Move duration changed')
const replay=auditPlayback(round.scene,candidate,roundRig,{samples:129})
if(!scoutQuality(replay,10).pass)throw Error('Round-trip quality failure: '+JSON.stringify(replay))
for(const key of ['min','max'])for(let i=0;i<3;i++)if(Math.abs(replay[key][i]-fitted.audit[key][i])>.0001)throw Error('Round-trip bounds differ')
console.log('RS_GAIT_EXPORT_ROUNDTRIP_OK',JSON.stringify({bytes:exported.byteLength,originalBytes:array.byteLength,originalBinaryPreserved:true,idlePreserved:true,quality:scoutQuality(replay,10),audit:replay}))

if(process.argv[4])writeFileSync(process.argv[4],new Uint8Array(exported),{flag:'wx'})

const template=fromGlb(array,'Scout R2 rest template'),rest=worldMatrices(template)
if(template.joints.length!==13||validateTemplate(template).joints.length!==13)throw Error('Template fixture joint mismatch')
gltf.scene.updateMatrixWorld(true)
for(const j of template.joints){const o=actual.get(Number(j.id.slice(1)));if(!o||rest.get(j.id).elements.some((v,i)=>Math.abs(v-o.matrixWorld.elements[i])>1e-5))throw Error('Template rest-world mismatch '+j.name)}
const leaf=template.joints.find(j=>j.parent!==null&&!template.joints.some(k=>k.parent===j.id)),moved=reparent(template,leaf.id,null)
if(worldMatrices(moved).get(leaf.id).elements.some((v,i)=>Math.abs(v-rest.get(leaf.id).elements[i])>1e-5))throw Error('Template reparent drift')
console.log('RS_TEMPLATE_FIXTURE_OK joints=13 rest_world_match=true reparent_preserved=true')

const referenceBounds=new Box3().setFromObject(gltf.scene,true),starting=preset('quadruped'),fit=fitTemplate(starting,referenceBounds,.85),fittedBounds=templateBounds(fit.template)
if(!referenceBounds.containsBox(fittedBounds)||fit.template.joints.length!==13)throw Error('Reference fit outside actual Scout bounds')
console.log('RS_TEMPLATE_FIT_FIXTURE_OK joints=13 scale='+fit.factor.toFixed(6)+' bounds_contained=true')

const originalPlayback=new OriginalPlayback(gltf.scene,gltf.animations),moveIndex=gltf.animations.findIndex(c=>c.name==='Move'),ankle=rig.legs[0].foot
const restPosition=ankle.getWorldPosition(new Vector3());originalPlayback.select(moveIndex);const p0=ankle.getWorldPosition(new Vector3());originalPlayback.seek(move.duration/2);if(ankle.getWorldPosition(new Vector3()).distanceTo(p0)<.001)throw Error('Main model playback did not animate Scout')
originalPlayback.select(-1);if(ankle.getWorldPosition(new Vector3()).distanceTo(restPosition)>.0001)throw Error('Main model edit mode failed to restore rest')
originalPlayback.dispose();console.log('RS_MODEL_FIRST_PLAYBACK_OK clips=Idle,Move rest_restored=true')

const integrated=new ScoutGaitSession({root:gltf.scene,clips:gltf.animations,info,actual,profile:profile(JSON.parse(readFileSync(process.argv[3],'utf8'))),source:array})
const mainPlayback=new OriginalPlayback(gltf.scene,gltf.animations),mainPreview=integrated.bake({factor:1.5,lower:3,bend:10,fit:true})
if(!mainPreview.quality.pass||mainPreview.factor!==fitted.factor)throw Error('Integrated gait fit mismatch')
const previewIndex=mainPlayback.replacePreview(mainPreview.clip);mainPlayback.select(previewIndex,true);mainPlayback.seek(.5);mainPlayback.select(-1)
if(!Buffer.from(integrated.export()).equals(Buffer.from(exported)))throw Error('Integrated export differs from validated path')
mainPlayback.clearPreview();integrated.discard();if(mainPlayback.clips.length!==2||integrated.preview!==null)throw Error('Integrated discard failed')
mainPlayback.dispose();console.log('RS_INTEGRATED_GAIT_OK clips=2 candidate_export_identical=true discard_restored=true')

const dragged=moveJointWorld(template,leaf.id,new Vector3().setFromMatrixPosition(rest.get(leaf.id)).add(new Vector3(.01,.02,0)).toArray()),draggedWorld=worldMatrices(dragged)
for(const j of template.joints){if(j.id!==leaf.id&&draggedWorld.get(j.id).elements.some((v,i)=>Math.abs(v-rest.get(j.id).elements[i])>1e-6))throw Error('Drag moved unrelated point')}
if(new Vector3().setFromMatrixPosition(draggedWorld.get(leaf.id)).distanceTo(new Vector3().setFromMatrixPosition(rest.get(leaf.id)).add(new Vector3(.01,.02,0)))>1e-6)throw Error('Scout point drag wrong world position')
console.log('RS_DIRECT_POINT_FIXTURE_OK one_point_moved=true others_preserved=true')

const corrected=correctPivots(array,dragged),correctedGLB=readGlb(corrected.bytes),sourceGLB=readGlb(array)
if(!Buffer.from(sourceGLB.bin).equals(Buffer.from(correctedGLB.bin.subarray(0,sourceGLB.bin.length))))throw Error('Pivot correction changed source binary')
for(const k of ['meshes','materials','images','textures'])if(JSON.stringify(sourceGLB.json[k])!==JSON.stringify(correctedGLB.json[k]))throw Error('Pivot correction changed '+k)
const correctedJson=correctedGLB.json
delete correctedJson.images;delete correctedJson.textures;delete correctedJson.materials;delete correctedJson.samplers
for(const mesh of correctedJson.meshes??[])for(const p of mesh.primitives)delete p.material
const correctedScene=await new GLTFLoader().parseAsync(encodeGlb(correctedJson,correctedGLB.bin),'')
const oldMeshes=[],newMeshes=[]
gltf.scene.updateMatrixWorld(true);correctedScene.scene.updateMatrixWorld(true)
gltf.scene.traverse(o=>{if(o.isSkinnedMesh)oldMeshes.push(o)})
correctedScene.scene.traverse(o=>{if(o.isSkinnedMesh)newMeshes.push(o)})
if(oldMeshes.length!==newMeshes.length||!oldMeshes.length)throw Error('Corrected skin missing')
let maxRest=0
for(let i=0;i<oldMeshes.length;i++){const a=oldMeshes[i],b=newMeshes[i];if(a.geometry.attributes.position.count!==b.geometry.attributes.position.count)throw Error('Corrected geometry count');for(let k=0;k<a.geometry.attributes.position.count;k++){const p=a.getVertexPosition(k,new Vector3()).applyMatrix4(a.matrixWorld),q=b.getVertexPosition(k,new Vector3()).applyMatrix4(b.matrixWorld);maxRest=Math.max(maxRest,p.distanceTo(q))}}
if(maxRest>.0001)throw Error('Corrected rest mesh drift '+maxRest)
const correctedTemplate=fromGlb(corrected.bytes,'Corrected'),correctedWorld=worldMatrices(correctedTemplate)
for(const j of dragged.joints)if(new Vector3().setFromMatrixPosition(correctedWorld.get(j.id)).distanceTo(new Vector3().setFromMatrixPosition(draggedWorld.get(j.id)))>1e-5)throw Error('Corrected pivot mismatch')
if(correctedScene.animations.map(c=>c.name).join(',')!==gltf.animations.map(c=>c.name).join(','))throw Error('Corrected clips missing')
console.log('RS_PIVOT_CORRECTION_OK changed='+corrected.changed+' translated='+corrected.translated+' rest_mesh_drift_mm='+(maxRest*1000).toFixed(6)+' clips_preserved=true')

// Native probe receives the complete textured correction, not the geometry-only Node copy.
if(process.argv[5])writeFileSync(process.argv[5],new Uint8Array(corrected.bytes),{flag:'wx'})

// Reuse the actual Scout as the reference witness for the new structural contract.
const {validateContracts,checkGlbContract}=await import('./rig_contracts.js')
const contracts=validateContracts(JSON.parse(readFileSync(new URL('./rig_contracts.json',import.meta.url),'utf8')))
const scoutContract=contracts.families.find(f=>f.id==='quadruped')
const contractResults=[array,corrected.bytes].map(b=>checkGlbContract(b,scoutContract))
if(contractResults.some(r=>!r.pass||r.extra_joints.length))throw Error('Scout rig contract mismatch '+JSON.stringify(contractResults))
console.log('RS_RIG_CONTRACT_OK families='+contracts.families.length+' scout_original_and_pivot=true')

// Exact Scout retiming round-trip: preserve all non-timing data and sample the same normalized pose.
const {retimeClip,timingPreview}=await import('./clip_timing.js')
const timed=retimeClip(array,'Move',2),timedSource=readGlb(timed.bytes),originalSource=readGlb(array)
for(const k of ['nodes','skins','meshes','materials','images','textures'])if(JSON.stringify(timedSource.json[k])!==JSON.stringify(originalSource.json[k]))throw Error('Timing changed '+k)
if(!Buffer.from(originalSource.bin).equals(Buffer.from(timedSource.bin.subarray(0,originalSource.bin.length))))throw Error('Timing changed original binary')
if(JSON.stringify(timedSource.json.animations.find(c=>c.name==='Idle'))!==JSON.stringify(originalSource.json.animations.find(c=>c.name==='Idle')))throw Error('Timing changed Idle')
const timingJson=timedSource.json
delete timingJson.images;delete timingJson.textures;delete timingJson.materials;delete timingJson.samplers
for(const mesh of timingJson.meshes??[])for(const p of mesh.primitives)delete p.material
const timingScene=await new GLTFLoader().parseAsync(encodeGlb(timingJson,timedSource.bin),'')
const timingMove=timingScene.animations.find(c=>c.name==='Move'),preview=timingPreview(move,2)
if(!timingMove||Math.abs(timingMove.duration-preview.duration)>1e-5||Math.abs(preview.duration-move.duration/2)>1e-5)throw Error('Timing duration mismatch')
const originalTimingPlayback=new OriginalPlayback(gltf.scene,gltf.animations),candidateTimingPlayback=new OriginalPlayback(timingScene.scene,timingScene.animations)
originalTimingPlayback.select(gltf.animations.findIndex(c=>c.name==='Move'));candidateTimingPlayback.select(timingScene.animations.findIndex(c=>c.name==='Move'))
const boneMap=root=>{const m=new Map();root.traverse(o=>{if(o.isBone)m.set(o.name,o)});return m},originalBones=boneMap(gltf.scene),candidateBones=boneMap(timingScene.scene)
let timingDrift=0
for(let i=0;i<16;i++){
 originalTimingPlayback.seek(move.duration*i/16);candidateTimingPlayback.seek(timingMove.duration*i/16)
 gltf.scene.updateMatrixWorld(true);timingScene.scene.updateMatrixWorld(true)
 for(const [n,b] of originalBones){const c=candidateBones.get(n);if(!c)throw Error('Timing bone missing');for(let k=0;k<16;k++)timingDrift=Math.max(timingDrift,Math.abs(b.matrixWorld.elements[k]-c.matrixWorld.elements[k]))}
}
originalTimingPlayback.dispose();candidateTimingPlayback.dispose()
if(timingDrift>1e-4)throw Error('Normalized timing pose mismatch '+timingDrift)
console.log('RS_TIMING_CORRECTION_OK duration='+timingMove.duration+' normalized_pose_drift='+timingDrift+' original_binary_preserved=true')

// Actual Scout joint channel edit: compare preview against reimported exact candidate.
const {motionOptions,adjustJointMotion,motionPreview}=await import('./joint_motion.js')
const motionChoice=motionOptions(array,'Move').find(x=>x.path==='rotation'&&x.name==='front.L.hip')
if(!motionChoice)throw Error('Scout motion channel missing')
const motionPatch=adjustJointMotion(array,'Move',motionChoice.node,motionChoice.path,.5),motionSourceGlb=readGlb(motionPatch.bytes)
const sourceBone=actual.get(motionChoice.node)
const motionClip=motionPreview(move,sourceBone,motionPatch)
for(const k of ['nodes','skins','meshes','materials','images','textures'])if(JSON.stringify(motionSourceGlb.json[k])!==JSON.stringify(originalSource.json[k]))throw Error('Joint motion changed '+k)
if(!Buffer.from(originalSource.bin).equals(Buffer.from(motionSourceGlb.bin.subarray(0,originalSource.bin.length))))throw Error('Joint motion changed source binary')
if(JSON.stringify(motionSourceGlb.json.animations.find(c=>c.name==='Idle'))!==JSON.stringify(originalSource.json.animations.find(c=>c.name==='Idle')))throw Error('Joint motion changed Idle')
const beforeMove=originalSource.json.animations.find(c=>c.name==='Move'),afterMove=motionSourceGlb.json.animations.find(c=>c.name==='Move')
for(const c of beforeMove.channels){
 if(c.target.node===motionChoice.node&&c.target.path===motionChoice.path)continue
 const after=afterMove.channels.find(x=>x.target.node===c.target.node&&x.target.path===c.target.path)
 if(!after||JSON.stringify(afterMove.samplers[after.sampler])!==JSON.stringify(beforeMove.samplers[c.sampler]))throw Error('Joint motion changed unrelated channel')
}
const motionJson=motionSourceGlb.json
delete motionJson.images;delete motionJson.textures;delete motionJson.materials;delete motionJson.samplers
for(const mesh of motionJson.meshes??[])for(const p of mesh.primitives)delete p.material
const motionScene=await new GLTFLoader().parseAsync(encodeGlb(motionJson,motionSourceGlb.bin),'')
const reimported=motionScene.animations.find(c=>c.name==='Move')
const previewPlayer=new OriginalPlayback(gltf.scene,[motionClip]),reimportPlayer=new OriginalPlayback(motionScene.scene,[reimported])
previewPlayer.select(0);reimportPlayer.select(0)
const previewBones=boneMap(gltf.scene),reimportBones=boneMap(motionScene.scene)
let motionDrift=0
for(let i=0;i<16;i++){
 previewPlayer.seek(motionClip.duration*i/16);reimportPlayer.seek(reimported.duration*i/16)
 gltf.scene.updateMatrixWorld(true);motionScene.scene.updateMatrixWorld(true)
 for(const [n,b] of previewBones){const c=reimportBones.get(n);if(!c)throw Error('Joint motion bone missing');for(let k=0;k<16;k++)motionDrift=Math.max(motionDrift,Math.abs(b.matrixWorld.elements[k]-c.matrixWorld.elements[k]))}
}
previewPlayer.dispose();reimportPlayer.dispose()
if(motionDrift>1e-4||!motionPatch.values.some((x,i)=>Math.abs(x-motionPatch.original[i])>1e-5))throw Error('Joint motion preview mismatch or unchanged '+motionDrift)
console.log('RS_JOINT_MOTION_OK joint='+motionChoice.name+' preview_export_drift='+motionDrift+' unrelated_channels_preserved=true')

// Independent Godot audit uses full textured outputs, never the stripped Node fixtures.
if(process.argv[6])writeFileSync(process.argv[6],new Uint8Array(timed.bytes),{flag:'wx'})
if(process.argv[7])writeFileSync(process.argv[7],new Uint8Array(motionPatch.bytes),{flag:'wx'})
