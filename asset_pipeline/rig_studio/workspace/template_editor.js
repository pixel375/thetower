import * as THREE from 'three'
import {OrbitControls} from 'three/addons/controls/OrbitControls.js'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {inventory} from './inventory.js'
import {OriginalPlayback} from './original_playback.js'
import {ScoutGaitSession} from './scout_gait_session.js'
import {correctPivots} from './pivot_correction.js'
import {retimeClip,timingPreview} from './clip_timing.js'
import {motionOptions,adjustJointMotion,motionPreview} from './joint_motion.js'
import {profile} from './inventory.js'
import scout from './scout.json'
import {loadTemplates,saveTemplate,removeTemplate} from './template_library.js'
import {fitTemplate,transformTemplate,preset} from './template_fit.js'
import {emptyTemplate,validateTemplate,fromGlb,worldMatrices,addJoint,updateJoint,removeLeaf,reparent,moveJointWorld,TemplateHistory} from './template_core.js'
const $=id=>document.getElementById(id),KEY='tower-skeleton-draft.v1'
let history=new TemplateHistory(emptyTemplate()),selected=null,serial=0
const scene=new THREE.Scene();scene.background=new THREE.Color(0x17212a)
scene.add(new THREE.GridHelper(2,20,0x58737b,0x31434d))
const camera=new THREE.PerspectiveCamera(40,1,.001,500),view=$('view')
let renderer=null,orbit=null
const drawing=new THREE.Group();scene.add(drawing)
let reference=null,referenceBounds=null,referenceName='',loadingReference=false,playback=null,originalHelper=null,mode='edit',lastClip=0,gait=null,sourceBytes=null,sourceRig=null,correctedBytes=null,timing=null,motionBones=new Map(),motionSource=null,motionIndex=-2
scene.add(new THREE.HemisphereLight(0xf8f6ef,0x45515a,2.4));const light=new THREE.DirectionalLight(0xffffff,3);light.position.set(3,6,4);scene.add(light)
let points=new Map(),segments=new Map(),drag=null
const message=s=>{$('status').textContent=s}
try{renderer=new THREE.WebGLRenderer({antialias:true});renderer.setPixelRatio(Math.min(devicePixelRatio,2));view.append(renderer.domElement);orbit=new OrbitControls(camera,renderer.domElement);orbit.enableDamping=true;camera.position.set(1,1,1.5);orbit.update();new ResizeObserver(()=>{const w=Math.max(1,view.clientWidth),h=Math.max(1,view.clientHeight);renderer.setSize(w,h,false);camera.aspect=w/h;camera.updateProjectionMatrix()}).observe(view)}catch(e){renderer=null;orbit=null;message('WebGL unavailable; template editing still works.')}
const t=()=>history.current
const current=()=>t().joints.find(j=>j.id===selected)
function redraw(){
 for(const o of [...drawing.children]){drawing.remove(o);o.geometry?.dispose();o.material?.dispose()}
 points=new Map();segments=new Map()
 const matrices=worldMatrices(t()),positions=new Map([...matrices].map(([id,m])=>[id,new THREE.Vector3().setFromMatrixPosition(m)]))
 const bounds=new THREE.Box3();for(const p of positions.values())bounds.expandByPoint(p)
 const radius=Math.max(.004,bounds.isEmpty()?.004:bounds.getSize(new THREE.Vector3()).length()*.018)
 for(const j of t().joints){
  const p=positions.get(j.id),sphere=new THREE.Mesh(new THREE.SphereGeometry(radius,12,8),new THREE.MeshBasicMaterial({color:j.id===selected?0xffc866:0x72d9c1,depthTest:!$('xray').checked,depthWrite:false}));sphere.position.copy(p);sphere.renderOrder=1001;drawing.add(sphere);points.set(sphere,j.id)
  if(j.parent!==null){const g=new THREE.BufferGeometry().setFromPoints([positions.get(j.parent),p]);const line=new THREE.Line(g,new THREE.LineBasicMaterial({color:0x8ba6b8,depthTest:!$('xray').checked,depthWrite:false}));line.renderOrder=1000;drawing.add(line);segments.set(j.id,line)}
 }
}
function updateDragGeometry(template){
 const matrices=worldMatrices(template),positions=new Map([...matrices].map(([id,m])=>[id,new THREE.Vector3().setFromMatrixPosition(m)]))
 for(const [point,id] of points)point.position.copy(positions.get(id))
 for(const j of template.joints){const line=segments.get(j.id);if(line){const a=line.geometry.attributes.position,p=positions.get(j.parent),q=positions.get(j.id);a.setXYZ(0,p.x,p.y,p.z);a.setXYZ(1,q.x,q.y,q.z);a.needsUpdate=true;line.geometry.computeBoundingSphere()}}
}
function fit(){if(!orbit)return;const b=new THREE.Box3().setFromObject(drawing);if(referenceBounds&&$('show-reference').checked)b.union(referenceBounds);if(b.isEmpty())return;const center=b.getCenter(new THREE.Vector3()),size=Math.max(.1,b.getSize(new THREE.Vector3()).length());orbit.target.copy(center);camera.position.copy(center).add(new THREE.Vector3(1,.8,1.2).normalize().multiplyScalar(size*1.8));camera.near=Math.max(.0001,size/500);camera.far=Math.max(50,size*100);camera.updateProjectionMatrix();orbit.update()}
function render(){
 const preview=mode==='preview';drawing.visible=!preview&&$('xray').checked;if(originalHelper)originalHelper.visible=preview&&$('xray').checked
 $('editing-controls').hidden=preview;$('preview-info').hidden=!preview;$('template-tools').hidden=preview;$('mode-edit').disabled=!preview;$('mode-preview').disabled=preview||!reference;$('timeline').hidden=!preview;$('gait-panel-main').hidden=!preview||!gait;updateGaitButtons();updateTimingButtons();$('apply-rig').disabled=!sourceRig||loadingReference||!history.past.length;$('save-corrected').hidden=!correctedBytes;$('apply-rig').hidden=!sourceRig;$('undo').disabled=preview||!history.past.length;$('redo').disabled=preview||!history.future.length
 if(!current())selected=t().joints[0]?.id??null
 $('fit-rig').disabled=!referenceBounds||t().joints.length<2||loadingReference;$('transform-rig').disabled=!t().joints.length;$('remove-reference').disabled=!reference||loadingReference;$('rig-name').value=t().name;$('count').textContent='('+t().joints.length+')'
 const panel=$('bones');panel.replaceChildren();const groups=new Map()
 for(const j of t().joints){const a=groups.get(j.parent)??[];a.push(j);groups.set(j.parent,a)}
 function add(parent,depth){for(const j of groups.get(parent)??[]){const b=document.createElement('button');b.textContent=j.name;b.style.paddingLeft=(6+depth*10)+'px';b.setAttribute('aria-pressed',String(j.id===selected));b.onclick=()=>{selected=j.id;render()};panel.append(b);add(j.id,depth+1)}}add(null,0)
 const j=current();$('selected-name').textContent=j?.name??'Select a point';$('edit').hidden=!j;$('add-child').disabled=!j;$('remove').disabled=!j||t().joints.some(x=>x.parent===selected);$('undo').disabled=preview||!history.past.length;$('redo').disabled=preview||!history.future.length
 if(j){$('joint-name').value=j.name;$('parent').replaceChildren(new Option('No parent',''),...t().joints.filter(x=>x.id!==j.id).map(x=>new Option(x.name,x.id)));$('parent').value=j.parent??''
 const e=new THREE.Euler().setFromQuaternion(new THREE.Quaternion().fromArray(j.rotation),'XYZ');['px','py','pz'].forEach((id,i)=>$(id).value=(j.position[i]*1000).toFixed(4));['rx','ry','rz'].forEach((id,i)=>$(id).value=(e.toArray()[i]*180/Math.PI).toFixed(5))}
 redraw()
}
function change(fn){try{history.commit(fn());render();message('Rig changed. Save rig to keep it.')}catch(e){message(String(e))}}
function replace(tpl){setMode('edit');history=new TemplateHistory(tpl);selected=null;render();fit();message('Template loaded. Original model unchanged.')}
function insert(parent){let id;do{id='joint-'+(++serial)}while(t().joints.some(j=>j.id===id||j.name===id));try{history.commit(addJoint(t(),id,id,parent,parent===null?[0,0,0]:[0,.1,0]));selected=id;render();if(t().joints.length===1)fit();message('Joint added.')}catch(e){message(String(e))}}
$('new').onclick=()=>{if(confirm('Start an empty template? Export or save your current draft first.'))replace(emptyTemplate())}
$('rename').onclick=()=>change(()=>({...t(),name:$('rig-name').value.trim()}))
$('add-root').onclick=()=>insert(null);$('add-child').onclick=()=>{if(current())insert(selected)}
$('remove').onclick=()=>{if(current()&&confirm('Remove selected leaf joint?'))change(()=>removeLeaf(t(),selected))}
$('reparent').onclick=()=>change(()=>reparent(t(),selected,$('parent').value||null))
$('apply').onclick=()=>change(()=>{const read=ids=>ids.map(id=>{const s=$(id).value.trim();if(!s||!Number.isFinite(Number(s)))throw Error('Enter finite XYZ values.');return Number(s)});const p=read(['px','py','pz']).map(x=>x*.001),r=read(['rx','ry','rz']).map(x=>x*Math.PI/180);return updateJoint(t(),selected,{name:$('joint-name').value.trim(),position:p,rotation:new THREE.Quaternion().setFromEuler(new THREE.Euler(...r,'XYZ')).toArray()})})
$('undo').onclick=()=>{history.undo();render()};$('redo').onclick=()=>{history.redo();render()};$('fit').onclick=fit
$('save').onclick=()=>{try{localStorage.setItem(KEY,JSON.stringify(t()));message('Draft saved locally. Export JSON for backup.')}catch(e){message('Save failed: '+e)}}
$('restore').onclick=()=>{try{const raw=localStorage.getItem(KEY);if(!raw)throw Error('No saved draft.');if(raw.length>512*1024)throw Error('Draft too large.');if(confirm('Replace current template with saved draft?'))replace(validateTemplate(JSON.parse(raw)))}catch(e){message(String(e))}}
$('export').onclick=()=>{const url=URL.createObjectURL(new Blob([JSON.stringify(t(),null,2)+'\n'],{type:'application/json'})),a=document.createElement('a');a.href=url;a.download='tower-skeleton-template.json';a.click();setTimeout(()=>URL.revokeObjectURL(url),30000)}
$('rig-json').onchange=async()=>{const input=$('rig-json');try{const f=input.files?.[0];if(!f)return;if(f.size>512*1024)throw Error('File exceeds import limit.');const tpl=validateTemplate(JSON.parse(await f.text()));if(!t().joints.length||confirm('Replace current template?'))replace(tpl)}catch(e){message(String(e))}finally{input.value=''}}
if(renderer){
 const canvas=renderer.domElement,ray=new THREE.Raycaster()
 function pointerRay(e){
  const b=canvas.getBoundingClientRect()
  camera.updateMatrixWorld(true);scene.updateMatrixWorld(true)
  ray.setFromCamera(new THREE.Vector2((e.clientX-b.left)/b.width*2-1,-(e.clientY-b.top)/b.height*2+1),camera)
  return ray
 }
 function finish(commit){
  if(!drag)return
  const d=drag;drag=null;orbit.enabled=true;canvas.style.cursor=''
  if(canvas.hasPointerCapture(d.pointer))canvas.releasePointerCapture(d.pointer)
  if(commit&&d.next){history.commit(d.next);message('Point moved. Other points stayed in place.')}
  render()
 }
 // Capture before OrbitControls: a point drag moves the point, empty space orbits.
 canvas.addEventListener('pointerdown',e=>{
  if(mode!=='edit'||!$('xray').checked||e.button!==0||drag||loadingReference)return
  const hit=pointerRay(e).intersectObjects([...points.keys()])[0];if(!hit)return
  const id=points.get(hit.object),origin=hit.object.position.clone(),plane=new THREE.Plane().setFromNormalAndCoplanarPoint(camera.getWorldDirection(new THREE.Vector3()),origin),p=ray.ray.intersectPlane(plane,new THREE.Vector3())
  if(!p)return
  e.preventDefault();e.stopImmediatePropagation();selected=id;render()
  drag={pointer:e.pointerId,id,initial:t(),origin,plane,offset:origin.clone().sub(p),next:null}
  orbit.enabled=false;canvas.setPointerCapture(e.pointerId);canvas.style.cursor='grabbing'
 },true)
 canvas.addEventListener('pointermove',e=>{
  if(!drag){if(mode==='edit'&&$('xray').checked&&!e.buttons)canvas.style.cursor=pointerRay(e).intersectObjects([...points.keys()]).length?'grab':'';return}
  if(e.pointerId!==drag.pointer)return
  e.preventDefault();e.stopImmediatePropagation()
  const p=pointerRay(e).ray.intersectPlane(drag.plane,new THREE.Vector3());if(!p)return
  p.add(drag.offset)
  try{drag.next=p.distanceTo(drag.origin)>1e-6?moveJointWorld(drag.initial,drag.id,p.toArray()):null;updateDragGeometry(drag.next??drag.initial)}
  catch(err){message(String(err))}
 },true)
 canvas.addEventListener('pointerup',e=>{if(drag?.pointer===e.pointerId){e.preventDefault();e.stopImmediatePropagation();finish(true)}},true)
 canvas.addEventListener('pointercancel',e=>{if(drag?.pointer===e.pointerId)finish(false)},true)
 canvas.addEventListener('lostpointercapture',()=>finish(false))
 window.addEventListener('keydown',e=>{if(e.key==='Escape'&&drag){e.preventDefault();finish(false)}})
}
for(const [id,direction] of [['view-front',[0,0,-1]],['view-side',[1,0,0]],['view-top',[0,1,0]],['view-3d',[1,.8,1.2]]])$(id).onclick=()=>{
 if(!orbit||drag)return
 const d=Math.max(.05,camera.position.distanceTo(orbit.target))
 camera.up.set(0,1,0)
 camera.position.copy(orbit.target).add(new THREE.Vector3(...direction).normalize().multiplyScalar(d))
 // OrbitControls uses Y-up; slight tilt prevents a singularity on the top view.
 if(id==='view-top')camera.position.z+=d*.0001
 camera.lookAt(orbit.target);orbit.update()
}
function disposeReference(o){
 const mats=new Set(),geos=new Set(),textures=new Set()
 o.traverse(n=>{if(n.isMesh){geos.add(n.geometry);for(const m of Array.isArray(n.material)?n.material:[n.material])if(m)mats.add(m)}})
 for(const m of mats){for(const v of Object.values(m))if(v?.isTexture)textures.add(v);m.dispose()}for(const g of geos)g.dispose();for(const x of textures)x.dispose()
}
function removeReference(){timing=null;motionBones.clear();motionSource=null;motionIndex=-2;$('motion-status').textContent='No joint motion correction.';$('timing-status').textContent='No timing correction.';sourceBytes=null;sourceRig=null;correctedBytes=null;gait=null;$('gait-report-main').textContent='No adjusted animation yet.';playback?.dispose();playback=null;if(originalHelper){scene.remove(originalHelper);originalHelper.dispose();originalHelper=null}if(reference){scene.remove(reference);disposeReference(reference)}reference=null;referenceBounds=null;referenceName='';mode='edit';$('ref-status').textContent='No model loaded.';$('clip-preview').replaceChildren(new Option('Rest pose','-1'));updateTimeline();render()}
$('remove-reference').onclick=removeReference
$('show-reference').onchange=()=>{if(reference)reference.visible=$('show-reference').checked}
$('xray').onchange=()=>{drawing.visible=mode==='edit'&&$('xray').checked;redraw();if(originalHelper){originalHelper.visible=mode==='preview'&&$('xray').checked}}
async function openModel(f,correction=false){
 const input=$('ref-glb');if(!f||loadingReference||drag)return
 loadingReference=true;input.disabled=true;render();let candidate=null
 try{
  if(!renderer)throw Error('WebGL unavailable.')
  if(f.size>32*1024*1024)throw Error('Reference GLB exceeds 32 MiB.')
  const data=await f.arrayBuffer(),info=inventory(data)
  if(!info.meshCount)throw Error('GLB contains no mesh.')
  let imported=null,templateWarning=''
  if(info.bones.length){try{imported=fromGlb(data,f.name.slice(0,128))}catch(e){templateWarning=' · template unavailable: '+e}}
  if(!correction&&info.bones.length&&t().joints.length&&!confirm('Open model and replace the editable skeleton draft? Save your current rig first if needed.'))return
  const gltf=await new GLTFLoader().parseAsync(data,'');candidate=gltf.scene
  let meshes=0,vertices=0;candidate.traverse(o=>{if(o.isMesh){meshes++;vertices+=o.geometry.attributes.position?.count??0}if(o.isCamera||o.isLight)throw Error('Reference must not contain cameras or lights.')})
  if(!meshes||vertices>250000)throw Error('Reference limit: 250,000 vertices.')
  candidate.updateMatrixWorld(true);const b=new THREE.Box3().setFromObject(candidate,true)
  if(b.isEmpty()||![...b.min.toArray(),...b.max.toArray()].every(Number.isFinite)||b.getSize(new THREE.Vector3()).length()>100)throw Error('Invalid reference bounds.')
  removeReference();sourceBytes=data;sourceRig=imported;if(correction)correctedBytes=data;reference=candidate;candidate=null;referenceBounds=b;referenceName=f.name;scene.add(reference);reference.visible=$('show-reference').checked
  playback=new OriginalPlayback(reference,gltf.animations);playback.speed=Number($('speed-preview').value)
  const actual=new Map();reference.traverse(o=>{const a=gltf.parser.associations.get(o);if(o.isBone&&a&&typeof a.nodes==='number')actual.set(a.nodes,o)})
  motionBones=actual;try{gait=new ScoutGaitSession({root:reference,clips:gltf.animations,info,actual,profile:profile(scout),source:data})}catch{gait=null}
  if(info.bones.length){history=new TemplateHistory(imported??emptyTemplate());selected=null;originalHelper=new THREE.SkeletonHelper(reference);originalHelper.material.depthTest=false;originalHelper.material.depthWrite=false;originalHelper.renderOrder=999;scene.add(originalHelper)}
  $('clip-preview').replaceChildren(new Option('Rest pose','-1'),...gltf.animations.map((c,i)=>new Option(c.name+' · '+c.duration.toFixed(2)+' s',String(i))))
  const idle=gltf.animations.findIndex(c=>c.name==='Idle');lastClip=gltf.animations.length?(idle<0?0:idle):-1
  $('ref-status').textContent=referenceName+' · '+info.kind+' · '+info.bones.length+' joints · '+gltf.animations.length+' clips · '+vertices+' vertices'+templateWarning
  setMode(info.bones.length||gltf.animations.length?'preview':'edit');fit();message(info.bones.length||gltf.animations.length?'Original model loaded. Preview animations or edit a separate skeleton draft.':'Unrigged model loaded. Choose a starting rig or add joints.');return true
 }catch(e){if(candidate)disposeReference(candidate);message(String(e))}
 finally{loadingReference=false;input.disabled=false;input.value='';render()}
}
$('ref-glb').onchange=()=>openModel($('ref-glb').files?.[0]);
$('apply-rig').onclick=async()=>{
 if(!sourceBytes||!sourceRig||loadingReference||drag)return
 try{
  const result=correctPivots(sourceBytes,t())
  const name=referenceName.replace(/(?:-pivot-candidate)?\.glb$/i,'')+'-pivot-candidate.glb'
  const loaded=await openModel(new File([result.bytes],name,{type:'model/gltf-binary'}),true)
  if(loaded&&correctedBytes)message('Corrected candidate loaded. Preview animation and export GLB. Original file unchanged.')
 }catch(e){message(String(e))}
}
$('save-corrected').onclick=()=>{
 if(!correctedBytes)return
 const url=URL.createObjectURL(new Blob([correctedBytes],{type:'model/gltf-binary'})),a=document.createElement('a');a.href=url;a.download=referenceName;a.click();setTimeout(()=>URL.revokeObjectURL(url),30000)
}
view.addEventListener('dragover',e=>{e.preventDefault();if(e.dataTransfer)e.dataTransfer.dropEffect='copy'});
view.addEventListener('drop',e=>{e.preventDefault();const f=e.dataTransfer?.files?.[0];if(f&&/\.glb$/i.test(f.name))openModel(f);else message('Drop a GLB model file.')});
$('preset-load').onclick=()=>{if(!t().joints.length||confirm('Replace current template with starting preset?'))replace(preset($('preset').value))}
$('fit-rig').onclick=()=>{try{if(!referenceBounds)return;const f=fitTemplate(t(),referenceBounds,Number($('coverage').value)/100);history.commit(f.template);render();fit();message('Rig fitted. Drag points onto the model joints.')}catch(e){message(String(e))}}
$('transform-rig').onclick=()=>change(()=>{const fields=['rig-factor','rig-x','rig-y','rig-z'].map(id=>{const s=$(id).value.trim();if(!s||!Number.isFinite(Number(s)))throw Error('Enter finite transform values.');return Number(s)});return transformTemplate(t(),fields[0],fields.slice(1).map(v=>v*.001))})
function updateGaitButtons(){
 const ready=mode==='preview'&&!!gait&&!loadingReference&&!timing
 $('gait-bake-main').disabled=!ready;$('gait-fit-main').disabled=!ready
 $('gait-discard-main').disabled=!ready||!gait?.preview
 $('gait-export-main').disabled=!ready||!gait?.preview?.quality.pass
}
function rebuildTimeline(){
 $('clip-preview').replaceChildren(new Option('Rest pose','-1'),...playback.clips.map((c,i)=>new Option(c.name+' · '+c.duration.toFixed(2)+' s',String(i))))
 $('clip-preview').value=String(lastClip)
}
function bakeMain(fit){
 if(mode!=='preview'||!gait||loadingReference||timing)return
 const old=lastClip
 try{
  playback.select(-1)
  const p=gait.bake({factor:Number($('gait-factor-main').value),lower:Number($('gait-lower-main').value),bend:Number($('gait-bend-main').value),fit})
  lastClip=playback.replacePreview(p.clip);rebuildTimeline();playback.select(lastClip,true)
  $('gait-report-main').textContent='Applied multiplier: '+p.factor.toFixed(2)+'× (requested '+p.requested.toFixed(2)+'×)\n'+p.stats.legs.map(l=>l.id+': '+l.baselineMm.toFixed(1)+' → '+l.achievedMm.toFixed(1)+' mm').join('\n')+'\nReach-limited samples: '+p.stats.clamps+'\nMin knee: '+p.audit.minBendDeg.toFixed(1)+'°\nMesh min Y: '+(p.audit.min[1]*1000).toFixed(2)+' mm\nLoop seam: '+p.audit.maxLoopVertexDeltaMm.toFixed(4)+' mm\n'+(p.quality.pass?'Sampled quality checks passed. Candidate export available.':'Preview only — export blocked. Boundary overrun '+p.quality.overrunMm.toFixed(2)+' mm; try Fit Scout bounds.')
  message('Adjusted Move is now in the timeline. Original Move is unchanged.')
 }catch(e){lastClip=old;playback.select(lastClip,false);message(String(e))}
 updateTimeline();updateGaitButtons()
}
$('gait-bake-main').onclick=()=>bakeMain(false)
$('gait-fit-main').onclick=()=>bakeMain(true)
$('gait-discard-main').onclick=()=>{
 if(!gait||!playback||timing)return
 playback.select(-1);playback.clearPreview();gait.discard()
 lastClip=playback.clips.findIndex(c=>c.name==='Move');rebuildTimeline();playback.select(lastClip,true)
 $('gait-report-main').textContent='No adjusted animation yet.';updateTimeline();updateGaitButtons();message('Original Move restored.')
}
$('gait-export-main').onclick=()=>{
 if(!gait?.preview||mode!=='preview'||timing)return
 try{
  playback.select(-1)
  const bytes=gait.export(),url=URL.createObjectURL(new Blob([bytes],{type:'model/gltf-binary'})),a=document.createElement('a')
  a.href=url;a.download=referenceName.replace(/\.glb$/i,'')+'-gait-candidate.glb';a.click();setTimeout(()=>URL.revokeObjectURL(url),30000)
  message('Candidate prepared. Original model and Idle unchanged. Visual and native review still required.')
 }catch(e){message(String(e))}
 finally{playback.select(lastClip,false);updateTimeline();updateGaitButtons()}
}
for(const [id,out,suffix] of [['gait-factor-main','gait-factor-value-main','×'],['gait-lower-main','gait-lower-value-main',' mm'],['gait-bend-main','gait-bend-value-main','°']])$(id).oninput=()=>{$(out).textContent=$(id).value+suffix}
function updateTimingButtons(){
 const ready=mode==='preview'&&!!sourceBytes&&!!playback&&!loadingReference
 $('timing-panel').hidden=!ready||!playback?.originalCount
 $('timing-apply').disabled=!ready||lastClip<0||lastClip>=playback.originalCount||!!gait?.preview||!!timing
 $('timing-restore').disabled=!ready||timing?.kind!=='timing'
 $('timing-export').disabled=!ready||timing?.kind!=='timing'
 updateMotionButtons(ready)
}
$('timing-factor').oninput=()=>{$('timing-value').textContent=$('timing-factor').value+'×'}
$('timing-apply').onclick=()=>{
 if(!playback||!sourceBytes||lastClip<0||lastClip>=playback.originalCount||gait?.preview||timing||loadingReference||mode!=='preview')return
 try{
  const index=lastClip,clip=playback.clips[index],factor=Number($('timing-factor').value)
  const result=retimeClip(sourceBytes,clip.name,factor),preview=timingPreview(clip,factor)
  if(Math.abs(result.duration-preview.duration)>.001)throw Error('Source and preview duration mismatch.')
  timing={index,bytes:result.bytes,kind:'timing'}
  lastClip=playback.replacePreview(preview);rebuildTimeline();playback.select(lastClip,true)
  $('timing-status').textContent=clip.name+': '+clip.duration.toFixed(2)+' → '+preview.duration.toFixed(2)+' s. Switch timeline to original to compare.'
  message('Timing preview ready. Original clip and model unchanged.')
 }catch(e){message(String(e))}
 updateTimeline();updateGaitButtons()
}
$('timing-restore').onclick=()=>{
 if(timing?.kind!=='timing'||!playback||loadingReference)return
 const index=timing.index;timing=null;playback.clearPreview();lastClip=index;rebuildTimeline();playback.select(index,true)
 $('timing-status').textContent='No timing correction.';message('Original animation restored.');updateTimeline();updateGaitButtons()
}
$('timing-export').onclick=()=>{
 if(timing?.kind!=='timing'||!playback||loadingReference||mode!=='preview')return
 const url=URL.createObjectURL(new Blob([timing.bytes],{type:'model/gltf-binary'})),a=document.createElement('a')
 a.href=url;a.download=referenceName.replace(/\.glb$/i,'')+'-timing-candidate.glb';a.click();setTimeout(()=>URL.revokeObjectURL(url),30000)
 message('Timing candidate exported. Original file unchanged; review before intake.')
}
function updateMotionButtons(ready){
 const original=!!playback&&lastClip>=0&&lastClip<playback.originalCount
 $('motion-panel').hidden=!ready||!motionBones.size
 if(motionSource!==sourceBytes||motionIndex!==lastClip){
  motionSource=sourceBytes;motionIndex=lastClip
  let options=[]
  if(sourceBytes&&original)try{options=motionOptions(sourceBytes,playback.clips[lastClip].name).filter(x=>motionBones.has(x.node))}catch{}
  $('motion-joint').replaceChildren(new Option('Choose animated joint',''),...options.map(x=>new Option(x.name+' · '+x.path,x.node+':'+x.path)))
 }
 $('motion-joint').disabled=!ready||!original||!!timing||!!gait?.preview
 $('motion-apply').disabled=$('motion-joint').disabled||!$('motion-joint').value
 $('motion-restore').disabled=!ready||timing?.kind!=='motion'
 $('motion-export').disabled=!ready||timing?.kind!=='motion'
}
$('motion-joint').onchange=()=>updateTimingButtons()
$('motion-factor').oninput=()=>{$('motion-value').textContent=$('motion-factor').value+'×'}
$('motion-apply').onclick=()=>{
 if($('motion-apply').disabled||!playback||!sourceBytes||loadingReference||timing||gait?.preview||mode!=='preview')return
 try{
  const [id,path]=$('motion-joint').value.split(':'),node=Number(id),index=lastClip,clip=playback.clips[index],factor=Number($('motion-factor').value),bone=motionBones.get(node)
  const result=adjustJointMotion(sourceBytes,clip.name,node,path,factor),preview=motionPreview(clip,bone,result)
  timing={index,bytes:result.bytes,kind:'motion'}
  lastClip=playback.replacePreview(preview);rebuildTimeline();playback.select(lastClip,true)
  $('motion-status').textContent=bone.name+' · '+path+' · '+factor.toFixed(2)+'×. Select the original clip to compare.'
  message('Joint motion preview ready. Check movement and contacts before exporting.')
 }catch(e){message(String(e))}
 updateTimeline();updateGaitButtons()
}
$('motion-restore').onclick=()=>{
 if(timing?.kind!=='motion'||!playback||loadingReference)return
 const index=timing.index;timing=null;playback.clearPreview();lastClip=index;rebuildTimeline();playback.select(index,true)
 $('motion-status').textContent='No joint motion correction.';message('Original animation restored.');updateTimeline();updateGaitButtons()
}
$('motion-export').onclick=()=>{
 if(timing?.kind!=='motion'||!playback||loadingReference||mode!=='preview')return
 const url=URL.createObjectURL(new Blob([timing.bytes],{type:'model/gltf-binary'})),a=document.createElement('a')
 a.href=url;a.download=referenceName.replace(/\.glb$/i,'')+'-motion-candidate.glb';a.click();setTimeout(()=>URL.revokeObjectURL(url),30000)
 message('Joint motion candidate exported. Native and visual review required.')
}
function updateTimeline(){
 updateTimingButtons()
 const active=!!playback?.action
 $('play-preview').disabled=!active;$('play-preview').textContent=playback?.playing?'Pause':'Play'
 $('time-preview').disabled=!active;$('time-preview').max=String(playback?.duration??0);$('time-preview').value=String(playback?.time??0)
 $('preview-clock').textContent=(playback?.time??0).toFixed(2)+' s'
}
function setMode(next){
 mode=next
 if(mode==='preview'&&playback){$('clip-preview').value=String(lastClip);playback.select(lastClip,true)}
 else{playback?.select(-1)}
 updateTimeline();render()
}
$('mode-preview').onclick=()=>setMode('preview')
$('mode-edit').onclick=()=>{setMode('edit');message('Drag a point to place it. Drag empty space to orbit. For existing rigs, Apply correction updates the pivots.')}
$('clip-preview').onchange=()=>{lastClip=Number($('clip-preview').value);playback?.select(lastClip,true);updateTimeline()}
$('play-preview').onclick=()=>{if(playback?.action){playback.playing=!playback.playing;updateTimeline()}}
$('time-preview').oninput=()=>{playback?.seek($('time-preview').value);updateTimeline()}
$('speed-preview').onchange=()=>{if(playback)playback.speed=Number($('speed-preview').value)}
function refreshSaved(name=''){
 try{const list=loadTemplates(localStorage);$('saved-rigs').replaceChildren(new Option('Choose saved rig',''),...list.map(x=>new Option(x.name,x.name)));$('saved-rigs').value=name;$('saved-status').textContent=list.length+' saved reusable rigs.'}catch(e){$('saved-status').textContent='Saved rigs unavailable: '+e}
}
$('save-rig').onclick=()=>{try{const name=$('rig-name').value.trim(),tpl=validateTemplate({...t(),name}),exists=loadTemplates(localStorage).some(x=>x.name===name);if(exists&&!confirm('Replace saved rig '+name+'?'))return;saveTemplate(localStorage,tpl,exists);history.commit(tpl);render();refreshSaved(name);message('Reusable rig saved in this browser.')}catch(e){message(String(e))}}
$('load-rig').onclick=()=>{try{const name=$('saved-rigs').value,rig=loadTemplates(localStorage).find(x=>x.name===name);if(!rig)throw Error('Choose a saved rig.');if(!t().joints.length||confirm('Replace editable skeleton with '+name+'?'))replace(rig)}catch(e){message(String(e))}}
$('delete-rig').onclick=()=>{try{const name=$('saved-rigs').value;if(name&&confirm('Remove saved rig '+name+'?')){removeTemplate(localStorage,name);refreshSaved()}}catch(e){message(String(e))}}
refreshSaved();render()
let last=performance.now()
function tick(now=performance.now()){requestAnimationFrame(tick);const dt=(now-last)/1000;last=now;if(mode==='preview'&&playback?.playing){playback.tick(dt);updateTimeline()}orbit?.update();renderer?.render(scene,camera)}tick()
