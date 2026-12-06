import * as THREE from 'three'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {OrbitControls} from 'three/addons/controls/OrbitControls.js'
import {inventory,profile,match} from './inventory.js'
import scout from './scout.json'
import {PoseSession} from './pose.js'
import {resolveLegs,bakeGait} from './gait.js'
import {auditPlayback,scoutQuality} from './gait_audit.js'
import {fitScoutGait} from './gait_fit.js'
import {exportMoveCandidate,patchesForPreview} from './gait_export.js'
import {TransformControls} from 'three/addons/controls/TransformControls.js'
import {loadLibrary,saveLibrary,deriveProfile,editRoles} from './profile_library.js'
const $=id=>document.getElementById(id),modelInput=$('model'),clip=$('clip'),time=$('time'),play=$('play')
let storage=null;try{storage=window.localStorage}catch{}
const saved=loadLibrary(storage,scout),library=saved.items
const builtinId=scout.id
let draft=null
function message(s){$('status').textContent=s}
function persist(next){saveLibrary(storage,next,builtinId);library.splice(0,library.length,...next)}
function selectedProfile(){return library.find(p=>p.id===$('profiles').value)??library[0]}
function updateLibraryUI(){const p=selectedProfile();$('remove-profile').disabled=p.id===builtinId;$('edit-profile').disabled=p.id===builtinId}
function choose(id){profiles();$('profiles').value=id;updateLibraryUI();hierarchy();gaitButtons()}
function addDraftRow(role='',bone=''){
  const row=document.createElement('div');row.className='role-row'
  const a=document.createElement('input'),b=document.createElement('input'),remove=document.createElement('button')
  a.placeholder='Role';a.setAttribute('aria-label','Role');a.value=role;a.maxLength=128
  b.placeholder='Joint name';b.setAttribute('aria-label','Joint name');b.value=bone;b.maxLength=256
  remove.textContent='×';remove.setAttribute('aria-label','Remove role');remove.onclick=()=>row.remove()
  row.append(a,b,remove);$('role-rows').append(row)
}
function showDraft(p,editing){draft={p,editing};$('profile-editor').hidden=false;$('profile-id').value=p.id;$('profile-id').readOnly=editing;$('profile-name').value=p.display_name;$('profile-clips').value=p.required_clips.join(', ');$('role-rows').replaceChildren();Object.entries(p.role_bones).forEach(([k,v])=>addDraftRow(k,v));$('profile-id').focus()}
function closeDraft(){draft=null;$('profile-editor').hidden=true}
function newProfile(){try{const id='rig-'+Date.now().toString(36);showDraft(deriveProfile(info,id,'Custom rig'),false)}catch(e){message(String(e))}}

let info=null,model=null,helper=null,mixer=null,action=null,clips=[],playing=false,selected=null
const actual=new Map(),scene=new THREE.Scene();scene.background=new THREE.Color(0x17212a)
const camera=new THREE.PerspectiveCamera(40,1,.001,500),view=$('view')
let renderer=null,orbit=null,transform=null,pose=null,dragBefore=null,gaitClip=null,sourceGlb=null,sourceName='',exportSpec=null
function gaitButtons(){
  $('gait-apply').disabled=!!pose||!model||!info||!clips.some(c=>c.name==='Move')
  $('gait-reset').disabled=!!pose||!gaitClip
  $('gait-fit').disabled=$('gait-apply').disabled||selectedProfile().id!==builtinId
  $('gait-export').disabled=!!pose||!sourceGlb||!exportSpec||!gaitClip||selectedProfile().id!==builtinId
}
function clearGait(){
  if(!gaitClip||pose)return
  mixer?.stopAllAction();mixer?.uncacheClip(gaitClip);gaitClip=null;exportSpec=null
  clip.querySelector('option[value="gait"]')?.remove()
  $('gait-results').textContent='No gait preview baked.'
  clip.value=String(clips.findIndex(c=>c.name==='Move'));changeClip();gaitButtons()
}
function applyGait(fit=false){
  if(pose||!model||!mixer||!info)return
  try{
    const source=clips.find(c=>c.name==='Move'),p=selectedProfile()
    const rig=resolveLegs(info,actual,p),factor=Number($('gait-factor').value),lower=Number($('gait-lower').value),bend=Number($('gait-bend').value)
    mixer.stopAllAction();playing=false;action=null;play.textContent='Play'
    const fitted=fit?fitScoutGait(model,source,rig,factor,lower,bend,{samples:65}):null
    if(fit&&!fitted.result)throw Error('No tested factor meets Scout envelope and loop checks. Try another chassis height.')
    const result=fit?fitted.result:bakeGait(model,source,rig,factor,lower,bend)
    let auditText=fit?'\nFitted multiplier: '+fitted.factor.toFixed(3)+'× ('+fitted.trials.length+' trials)':''
    try{const a=fitted?.audit??auditPlayback(model,result.clip,rig,{samples:65,maxVertices:20000});auditText+='\nSampled mesh min Y: '+(a.min[1]*1000).toFixed(2)+' mm\nReplay min knee: '+a.minBendDeg.toFixed(1)+'°\nLoop seam: '+a.maxLoopVertexDeltaMm.toFixed(2)+' mm';if(p.id===builtinId){const quality=scoutQuality(a,bend);auditText+='\nScout envelope: '+(quality.bounds?'pass':'exceeded '+quality.overrunMm.toFixed(2)+' mm');if(!quality.pass)auditText+='\nWarning: preview quality checks need review.'}else if(a.min[1]<-.003||a.minBendDeg<bend-.25||a.maxLoopVertexDeltaMm>2)auditText+='\nWarning: preview quality checks need review.'}catch(e){auditText='\nMesh audit unavailable: '+String(e)}
    if(gaitClip)mixer.uncacheClip(gaitClip)
    gaitClip=result.clip;exportSpec=p.id===builtinId?{rig,lower,bend}:null
    if(!clip.querySelector('option[value="gait"]'))clip.add(new Option('Move (gait preview)','gait'))
    clip.value='gait';changeClip()
    $('gait-results').textContent=result.stats.legs.map(l=>l.id+': '+l.baselineMm.toFixed(1)+' → '+l.achievedMm.toFixed(1)+' mm (target '+l.requestedMm.toFixed(1)+')').join('\n')+'\nReach-limited samples: '+result.stats.clamps+' / '+(result.stats.samples*4)+'\nMinimum knee bend: '+(result.stats.minBend===null?'baseline':result.stats.minBend.toFixed(1)+'°')+'\nAnkle origin min Y: '+result.stats.minAnkleMm.toFixed(1)+' mm (not sole contact)'+'\nMax target miss: '+result.stats.maxTargetErrorMm.toFixed(2)+' mm'+auditText
    message('Temporary IK gait baked. Play or scrub the preview; no source changes.')
  }catch(e){if(gaitClip)clearGait();else{clip.value=String(clips.findIndex(c=>c.name==='Move'));changeClip()}message('Gait preview unavailable: '+String(e))}
  gaitButtons()
}

async function downloadGait(){
  if(!sourceGlb||!gaitClip||!exportSpec||pose||selectedProfile().id!==builtinId)return
  const spec=exportSpec,preview=gaitClip
  try{
    mixer.stopAllAction();playing=false;action=null
    const a=auditPlayback(model,preview,spec.rig,{samples:129,maxVertices:20000})
    if(!scoutQuality(a,spec.bend).pass)throw Error('Export blocked by 129-sample quality audit. Fit Scout bounds first.')
    const buffer=exportMoveCandidate(sourceGlb,patchesForPreview(preview,spec.rig,actual,spec.lower))
    const url=URL.createObjectURL(new Blob([buffer],{type:'model/gltf-binary'})),link=document.createElement('a')
    link.href=url;link.download=sourceName.replace(/\.glb$/i,'')+'-gait-candidate.glb';link.click();setTimeout(()=>URL.revokeObjectURL(url),30000)
    message('Candidate GLB prepared; original unchanged. Requires independent Godot and visual validation.')
  }catch(e){message(String(e))}
  finally{clip.value='gait';changeClip();gaitButtons()}
}
function poseButtons(){
  const enabled=!!pose&&actual.has(selected)
  for(const id of ['pose-apply','pose-reset-joint','pose-translate','pose-rotate'])$(id).disabled=!enabled
  $('pose-enter').disabled=!!pose||!actual.size
  $('pose-exit').disabled=!pose
  $('pose-reset-all').disabled=!pose
  $('pose-undo').disabled=!pose?.undoStack.length
  $('pose-redo').disabled=!pose?.redoStack.length
  $('pose-panel').hidden=!pose
  if(transform){if(enabled&&$('skeleton').checked)transform.attach(actual.get(selected));else transform.detach()}
  gaitButtons()
}
function zeroOffsets(){for(const id of ['tx','ty','tz','rx','ry','rz'])$(id).value='0'}
function enterPose(){
  if(pose||!actual.size)return
  // Rest preview only: stop animation before capturing baseline. Bind matrices untouched.
  clip.value='-1';changeClip()
  pose=new PoseSession(actual);clip.disabled=true;play.disabled=true;time.disabled=true
  zeroOffsets();poseButtons();message('Pose preview mode · source and authored clips unchanged.')
}
function exitPose(silent=false){
  if(!pose)return
  pose.reset();pose=null;dragBefore=null;clip.disabled=false
  transform?.detach();zeroOffsets();poseButtons();joint()
  if(!silent)message('Pose preview discarded. Select a clip to resume animation.')
}
function chooseJoint(index){selected=index;zeroOffsets();hierarchy();joint();poseButtons()}
function applyPose(){
  try{
    if(!pose||!actual.has(selected))return
    const values=['tx','ty','tz','rx','ry','rz'].map(id=>{const s=$(id).value.trim();if(!s)throw Error('Enter all six offsets.');return Number(s)})
    pose.offset(selected,values.slice(0,3),values.slice(3));joint();poseButtons()
    message('Temporary joint pose applied.')
  }catch(e){message(String(e))}
}

const marker=new THREE.Mesh(new THREE.SphereGeometry(.012,12,8),new THREE.MeshBasicMaterial({color:0xffc866,depthTest:false,depthWrite:false}));marker.visible=false;marker.renderOrder=1000;scene.add(marker)
scene.add(new THREE.HemisphereLight(0xf8f6ef,0x45515a,2.4));const sun=new THREE.DirectionalLight(0xffffff,3);sun.position.set(3,6,4);scene.add(sun);scene.add(new THREE.GridHelper(10,40,0x58737b,0x31434d))
try{renderer=new THREE.WebGLRenderer({antialias:true});renderer.setPixelRatio(Math.min(devicePixelRatio,2));view.append(renderer.domElement);orbit=new OrbitControls(camera,renderer.domElement);orbit.enableDamping=true;camera.position.set(2,2,3);orbit.update();transform=new TransformControls(camera,renderer.domElement);transform.setSize(.75);transform.setSpace('local');scene.add(transform.getHelper());transform.addEventListener('dragging-changed',e=>{orbit.enabled=!e.value;if(e.value&&pose&&actual.has(selected)){const b=actual.get(selected);dragBefore={id:selected,position:b.position.clone(),quaternion:b.quaternion.clone(),scale:b.scale.clone()}}else if(!e.value&&dragBefore){const old=dragBefore;dragBefore=null;const b=actual.get(old.id);if(pose&&b){const after={position:b.position.toArray(),quaternion:b.quaternion.toArray(),scale:b.scale.toArray()};b.position.copy(old.position);b.quaternion.copy(old.quaternion);b.scale.copy(old.scale);pose.apply(old.id,after);zeroOffsets();joint();poseButtons()}}});new ResizeObserver(()=>{const w=Math.max(1,view.clientWidth),h=Math.max(1,view.clientHeight);renderer.setSize(w,h,false);camera.aspect=w/h;camera.updateProjectionMatrix()}).observe(view)}catch(e){renderer=null;orbit=null;$('status').textContent='WebGL unavailable; metadata inspection still works.'}
function profiles(){const s=$('profiles');s.replaceChildren(...library.map(p=>new Option(p.display_name,p.id)));updateLibraryUI()}
function hierarchy(){const panel=$('bones');panel.replaceChildren();if(!info)return;const result=match(info,library.find(p=>p.id===$('profiles').value)??library[0]);$('match').textContent=result.matched+'/'+result.total+' unique role names matched. '+(result.missing.length?'Missing: '+result.missing.join(', '):'Name match only.')+(result.missingClips.length?' Missing clips: '+result.missingClips.join(', '):'')
const byParent=new Map();for(const b of info.bones){const a=byParent.get(b.parent)??[];a.push(b);byParent.set(b.parent,a)}
function add(parent,depth){for(const b of byParent.get(parent)??[]){const button=document.createElement('button');button.textContent=b.name+(result.roles.has(b.name)?' · '+result.roles.get(b.name):'');button.style.paddingLeft=(6+depth*11)+'px';button.setAttribute('aria-pressed',String(selected===b.index));button.onclick=()=>chooseJoint(b.index);panel.append(button);add(b.index,depth+1)}}add(null,0);if(!info.bones.length)panel.textContent='No skin joints.'}
function joint(){const b=info?.bones.find(x=>x.index===selected);if(!b){$('joint').textContent='Select a bone in the hierarchy.';marker.visible=false;return}const node=actual.get(b.index);$('joint').textContent=b.name+'\nNode '+b.index+'\nRest: '+JSON.stringify(b.rest,null,2)+(node?'\nLocal XYZ: '+node.position.toArray().map(x=>x.toFixed(4)).join(', ')+'\nQuaternion: '+node.quaternion.toArray().map(x=>x.toFixed(3)).join(', '):'');marker.visible=!!node&&$('skeleton').checked}
function fit(){if(!model||!orbit)return;model.updateMatrixWorld(true);const b=new THREE.Box3().setFromObject(model);if(b.isEmpty())return;const c=b.getCenter(new THREE.Vector3()),s=Math.max(.02,b.getSize(new THREE.Vector3()).length());orbit.target.copy(c);camera.position.copy(c).add(new THREE.Vector3(1,.8,1.2).normalize().multiplyScalar(s*1.8));camera.near=Math.max(.0001,s/500);camera.far=Math.max(50,s*100);camera.updateProjectionMatrix();orbit.update();marker.scale.setScalar(s*.9)}
function cleanup(){exitPose(true);gaitClip=null;sourceGlb=null;sourceName='';exportSpec=null;$('gait-results').textContent='No gait preview baked.';mixer?.stopAllAction();if(model)mixer?.uncacheRoot(model);mixer=null;action=null;playing=false;if(helper){scene.remove(helper);helper.dispose();helper=null}if(model){scene.remove(model);const mats=new Set(),geos=new Set(),tex=new Set();model.traverse(o=>{if(o.isMesh){geos.add(o.geometry);for(const m of Array.isArray(o.material)?o.material:[o.material])mats.add(m)}});for(const m of mats){for(const v of Object.values(m))if(v?.isTexture)tex.add(v);m.dispose()}for(const t of tex)t.dispose();for(const g of geos)g.dispose()}model=null;actual.clear();clips=[];selected=null;info=null;marker.visible=false;clip.replaceChildren(new Option('Rest pose','-1'));play.disabled=true;time.disabled=true;play.textContent='Play';time.value='0';$('clock').textContent='0.00 s';$('bones').replaceChildren();joint();poseButtons()}
function changeClip(){if(pose)return;mixer?.stopAllAction();action=null;playing=false;play.textContent='Play';const c=clip.value==='gait'?gaitClip:clips[Number(clip.value)];play.disabled=!c||!mixer;time.disabled=!c||!mixer;time.value='0';$('clock').textContent='0.00 s';if(c&&mixer){action=mixer.clipAction(c);action.reset().setLoop(THREE.LoopRepeat,Infinity).play();mixer.update(0);time.max=String(c.duration)}}
async function load(file){modelInput.disabled=true;cleanup();$('status').textContent='Inspecting '+file.name+'…';try{if(file.size>32*1024*1024)throw Error('Maximum GLB size is 32 MiB.');const data=await file.arrayBuffer();info=inventory(data);sourceGlb=data;sourceName=file.name;$('summary').textContent=info.kind+' · '+info.bones.length+' joints · '+info.meshCount+' meshes · '+info.clips.length+' clips';hierarchy();if(!renderer){$('status').textContent='Metadata loaded. WebGL unavailable.';return}const gltf=await new GLTFLoader().parseAsync(data,'');model=gltf.scene;scene.add(model);model.traverse(o=>{if(o.isBone){const a=gltf.parser.associations.get(o);if(a&&typeof a.nodes==='number')actual.set(a.nodes,o)}if(o.isMesh)o.visible=$('mesh').checked});if(info.bones.length){helper=new THREE.SkeletonHelper(model);helper.material.depthTest=false;helper.material.depthWrite=false;helper.renderOrder=999;helper.visible=$('skeleton').checked;scene.add(helper)}clips=gltf.animations;mixer=new THREE.AnimationMixer(model);clips.forEach((c,i)=>clip.add(new Option(c.name+' · '+c.duration.toFixed(2)+' s',String(i))));if(clips.length){const i=clips.findIndex(c=>c.name==='Idle');clip.value=String(i<0?0:i);changeClip()}fit();poseButtons();$('status').textContent='Loaded locally · '+actual.size+' mapped joint objects.'}catch(e){cleanup();$('summary').textContent='No model loaded.';$('match').textContent='Load a model to compare.';$('status').textContent=String(e)}finally{modelInput.disabled=false;modelInput.value=''}}
modelInput.onchange=()=>{const f=modelInput.files?.[0];if(f)void load(f)}
$('profile-file').onchange=async e=>{const input=e.target;try{const f=input.files?.[0];if(!f)return;if(f.size>128*1024)throw Error('Profile exceeds 128 KiB.');const p=profile(JSON.parse(await f.text()));if(library.some(x=>x.id===p.id))throw Error('Profile ID already exists.');persist([...library,p]);choose(p.id);message('Profile imported and saved locally.')}catch(e){$('status').textContent=String(e)}finally{input.value=''}}
$('profiles').onchange=()=>{updateLibraryUI();hierarchy();gaitButtons()};clip.onchange=changeClip;play.onclick=()=>{if(action){playing=!playing;play.textContent=playing?'Pause':'Play'}};time.oninput=()=>{if(action&&mixer){playing=false;play.textContent='Play';action.time=Math.min(Number(time.value),Math.max(0,action.getClip().duration-.00001));mixer.update(0);$('clock').textContent=action.time.toFixed(2)+' s';joint()}}
$('fit').onclick=fit;$('skeleton').onchange=()=>{if(helper)helper.visible=$('skeleton').checked;joint();poseButtons()};$('mesh').onchange=()=>model?.traverse(o=>{if(o.isMesh)o.visible=$('mesh').checked})
$('derive-profile').onclick=newProfile
$('edit-profile').onclick=()=>{const p=selectedProfile();if(p.id!==builtinId)showDraft(p,true)}
$('add-role').onclick=()=>{if($('role-rows').children.length<512)addDraftRow()}
$('cancel-profile').onclick=closeDraft
$('save-profile').onclick=()=>{try{
  if(!draft)return
  const id=$('profile-id').value.trim(),name=$('profile-name').value.trim()
  if(!name)throw Error('Display name required.')
  if(id===builtinId||(!draft.editing&&library.some(p=>p.id===id)))throw Error('Profile ID already exists.')
  const entries=Array.from($('role-rows').children).map(row=>Array.from(row.querySelectorAll('input')).map(input=>input.value.trim()))
  const p=editRoles({...draft.p,id,display_name:name},entries,$('profile-clips').value.split(',').map(x=>x.trim()).filter(Boolean))
  const next=draft.editing?library.map(old=>old.id===draft.p.id?p:old):[...library,p]
  persist(next);closeDraft();choose(p.id);message('Custom profile saved locally.')
}catch(e){message(String(e))}}
$('remove-profile').onclick=()=>{const p=selectedProfile();if(p.id===builtinId||!window.confirm('Remove '+p.display_name+' from this browser library?'))return;try{persist(library.filter(x=>x.id!==p.id));choose(builtinId);message('Custom profile removed. Source model unchanged.')}catch(e){message(String(e))}}
$('export-profile').onclick=()=>{const p=selectedProfile(),url=URL.createObjectURL(new Blob([JSON.stringify(p,null,2)+'\n'],{type:'application/json'}));const a=document.createElement('a');a.href=url;a.download=p.id+'.json';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000)}
$('pose-enter').onclick=enterPose;$('pose-exit').onclick=()=>exitPose();$('pose-apply').onclick=applyPose
$('pose-translate').onclick=()=>transform?.setMode('translate');$('pose-rotate').onclick=()=>transform?.setMode('rotate')
$('pose-reset-joint').onclick=()=>{if(pose&&actual.has(selected)){pose.resetJoint(selected);zeroOffsets();joint();poseButtons()}}
$('pose-reset-all').onclick=()=>{pose?.reset();zeroOffsets();joint();poseButtons()}
$('pose-undo').onclick=()=>{pose?.undo();zeroOffsets();joint();poseButtons()}
$('pose-redo').onclick=()=>{pose?.redo();zeroOffsets();joint();poseButtons()}
$('gait-factor').oninput=()=>{$('factor-value').textContent=Number($('gait-factor').value).toFixed(2)+'×'}
$('gait-lower').oninput=()=>{$('lower-value').textContent=$('gait-lower').value+' mm'}
$('gait-bend').oninput=()=>{$('bend-value').textContent=$('gait-bend').value+'°'}
$('gait-apply').onclick=()=>applyGait(false);$('gait-fit').onclick=()=>applyGait(true);$('gait-reset').onclick=clearGait;$('gait-export').onclick=downloadGait
profiles();poseButtons();if(saved.warning)message(saved.warning)
let last=performance.now(),lastJoint=0
function tick(now){requestAnimationFrame(tick);const dt=Math.min(.05,(now-last)/1000);last=now;if(playing&&action&&mixer){mixer.update(dt*Number($('speed').value));time.value=String(action.time);$('clock').textContent=action.time.toFixed(2)+' s'}if(selected!==null&&marker.visible)actual.get(selected)?.getWorldPosition(marker.position);if(now-lastJoint>150&&selected!==null){joint();lastJoint=now}orbit?.update();renderer?.render(scene,camera)}
requestAnimationFrame(tick)
