import * as THREE from 'three'
import {OrbitControls} from 'three/addons/controls/OrbitControls.js'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {inventory} from './inventory.js'
import {fitTemplate,transformTemplate,preset} from './template_fit.js'
import {emptyTemplate,validateTemplate,fromGlb,worldMatrices,addJoint,updateJoint,removeLeaf,reparent,TemplateHistory} from './template_core.js'
const $=id=>document.getElementById(id),KEY='tower-skeleton-draft.v1'
let history=new TemplateHistory(emptyTemplate()),selected=null,serial=0
const scene=new THREE.Scene();scene.background=new THREE.Color(0x17212a)
scene.add(new THREE.GridHelper(2,20,0x58737b,0x31434d))
const camera=new THREE.PerspectiveCamera(40,1,.001,500),view=$('view')
let renderer=null,orbit=null
const drawing=new THREE.Group();scene.add(drawing)
let reference=null,referenceBounds=null,referenceName='',loadingReference=false
scene.add(new THREE.HemisphereLight(0xf8f6ef,0x45515a,2.4));const light=new THREE.DirectionalLight(0xffffff,3);light.position.set(3,6,4);scene.add(light)
let points=new Map()
const message=s=>{$('status').textContent=s}
try{renderer=new THREE.WebGLRenderer({antialias:true});renderer.setPixelRatio(Math.min(devicePixelRatio,2));view.append(renderer.domElement);orbit=new OrbitControls(camera,renderer.domElement);orbit.enableDamping=true;camera.position.set(1,1,1.5);orbit.update();new ResizeObserver(()=>{const w=Math.max(1,view.clientWidth),h=Math.max(1,view.clientHeight);renderer.setSize(w,h,false);camera.aspect=w/h;camera.updateProjectionMatrix()}).observe(view)}catch(e){renderer=null;orbit=null;message('WebGL unavailable; template editing still works.')}
const t=()=>history.current
const current=()=>t().joints.find(j=>j.id===selected)
function redraw(){
 for(const o of [...drawing.children]){drawing.remove(o);o.geometry?.dispose();o.material?.dispose()}
 points=new Map()
 const matrices=worldMatrices(t()),positions=new Map([...matrices].map(([id,m])=>[id,new THREE.Vector3().setFromMatrixPosition(m)]))
 const bounds=new THREE.Box3();for(const p of positions.values())bounds.expandByPoint(p)
 const radius=Math.max(.004,bounds.isEmpty()?.004:bounds.getSize(new THREE.Vector3()).length()*.018)
 for(const j of t().joints){
  const p=positions.get(j.id),sphere=new THREE.Mesh(new THREE.SphereGeometry(radius,12,8),new THREE.MeshBasicMaterial({color:j.id===selected?0xffc866:0x72d9c1,depthTest:!$('xray').checked,depthWrite:false}));sphere.position.copy(p);sphere.renderOrder=1001;drawing.add(sphere);points.set(sphere,j.id)
  if(j.parent!==null){const g=new THREE.BufferGeometry().setFromPoints([positions.get(j.parent),p]);const line=new THREE.Line(g,new THREE.LineBasicMaterial({color:0x8ba6b8,depthTest:!$('xray').checked,depthWrite:false}));line.renderOrder=1000;drawing.add(line)}
 }
}
function fit(){if(!orbit)return;const b=new THREE.Box3().setFromObject(drawing);if(referenceBounds&&$('show-reference').checked)b.union(referenceBounds);if(b.isEmpty())return;const center=b.getCenter(new THREE.Vector3()),size=Math.max(.1,b.getSize(new THREE.Vector3()).length());orbit.target.copy(center);camera.position.copy(center).add(new THREE.Vector3(1,.8,1.2).normalize().multiplyScalar(size*1.8));camera.near=Math.max(.0001,size/500);camera.far=Math.max(50,size*100);camera.updateProjectionMatrix();orbit.update()}
function render(){
 if(!current())selected=t().joints[0]?.id??null
 $('fit-rig').disabled=!referenceBounds||t().joints.length<2||loadingReference;$('transform-rig').disabled=!t().joints.length;$('remove-reference').disabled=!reference||loadingReference;$('rig-name').value=t().name;$('count').textContent='('+t().joints.length+')'
 const panel=$('bones');panel.replaceChildren();const groups=new Map()
 for(const j of t().joints){const a=groups.get(j.parent)??[];a.push(j);groups.set(j.parent,a)}
 function add(parent,depth){for(const j of groups.get(parent)??[]){const b=document.createElement('button');b.textContent=j.name;b.style.paddingLeft=(6+depth*10)+'px';b.setAttribute('aria-pressed',String(j.id===selected));b.onclick=()=>{selected=j.id;render()};panel.append(b);add(j.id,depth+1)}}add(null,0)
 const j=current();$('edit').hidden=!j;$('add-child').disabled=!j;$('remove').disabled=!j||t().joints.some(x=>x.parent===selected);$('undo').disabled=!history.past.length;$('redo').disabled=!history.future.length
 if(j){$('joint-name').value=j.name;$('parent').replaceChildren(new Option('No parent',''),...t().joints.filter(x=>x.id!==j.id).map(x=>new Option(x.name,x.id)));$('parent').value=j.parent??''
 const e=new THREE.Euler().setFromQuaternion(new THREE.Quaternion().fromArray(j.rotation),'XYZ');['px','py','pz'].forEach((id,i)=>$(id).value=(j.position[i]*1000).toFixed(4));['rx','ry','rz'].forEach((id,i)=>$(id).value=(e.toArray()[i]*180/Math.PI).toFixed(5))}
 redraw()
}
function change(fn){try{history.commit(fn());render();message('Template changed. Export JSON or save draft.')}catch(e){message(String(e))}}
function replace(tpl){history=new TemplateHistory(tpl);selected=null;render();fit();message('Template loaded. Original model unchanged.')}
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
for(const id of ['rig-glb','rig-json'])$(id).onchange=async()=>{const input=$(id);try{const f=input.files?.[0];if(!f)return;if(f.size>(id==='rig-glb'?32*1024*1024:512*1024))throw Error('File exceeds import limit.');const tpl=id==='rig-glb'?fromGlb(await f.arrayBuffer(),f.name.slice(0,128)):validateTemplate(JSON.parse(await f.text()));if(!t().joints.length||confirm('Replace current template?'))replace(tpl)}catch(e){message(String(e))}finally{input.value=''}}
if(renderer){let down=null;renderer.domElement.addEventListener('pointerdown',e=>{down=[e.clientX,e.clientY]});renderer.domElement.addEventListener('pointerup',e=>{if(!down||Math.hypot(e.clientX-down[0],e.clientY-down[1])>5)return;const b=renderer.domElement.getBoundingClientRect(),ray=new THREE.Raycaster();ray.setFromCamera(new THREE.Vector2((e.clientX-b.left)/b.width*2-1,-(e.clientY-b.top)/b.height*2+1),camera);const hit=ray.intersectObjects([...points.keys()])[0];if(hit){selected=points.get(hit.object);render()}})}
function disposeReference(o){
 const mats=new Set(),geos=new Set(),textures=new Set()
 o.traverse(n=>{if(n.isMesh){geos.add(n.geometry);for(const m of Array.isArray(n.material)?n.material:[n.material])if(m)mats.add(m)}})
 for(const m of mats){for(const v of Object.values(m))if(v?.isTexture)textures.add(v);m.dispose()}for(const g of geos)g.dispose();for(const x of textures)x.dispose()
}
function removeReference(){if(reference){scene.remove(reference);disposeReference(reference)}reference=null;referenceBounds=null;referenceName='';$('ref-status').textContent='No reference mesh.';render()}
$('remove-reference').onclick=removeReference
$('show-reference').onchange=()=>{if(reference)reference.visible=$('show-reference').checked}
$('xray').onchange=redraw
$('ref-glb').onchange=async()=>{
 const input=$('ref-glb'),f=input.files?.[0];if(!f||loadingReference)return
 loadingReference=true;input.disabled=true;render();let candidate=null
 try{
  if(!renderer)throw Error('WebGL unavailable.')
  if(f.size>32*1024*1024)throw Error('Reference GLB exceeds 32 MiB.')
  const data=await f.arrayBuffer(),info=inventory(data)
  if(info.bones.length||info.clips.length||!info.meshCount)throw Error('Reference must be a static unrigged GLB. Import skeleton separately.')
  const gltf=await new GLTFLoader().parseAsync(data,'');candidate=gltf.scene
  let meshes=0,vertices=0;candidate.traverse(o=>{if(o.isMesh){meshes++;vertices+=o.geometry.attributes.position?.count??0}if(o.isCamera||o.isLight)throw Error('Reference must not contain cameras or lights.')})
  if(!meshes||vertices>250000)throw Error('Reference limit: 250,000 vertices.')
  candidate.updateMatrixWorld(true);const b=new THREE.Box3().setFromObject(candidate,true)
  if(b.isEmpty()||![...b.min.toArray(),...b.max.toArray()].every(Number.isFinite)||b.getSize(new THREE.Vector3()).length()>100)throw Error('Invalid reference bounds.')
  removeReference();reference=candidate;candidate=null;referenceBounds=b;referenceName=f.name;scene.add(reference);reference.visible=$('show-reference').checked
  $('ref-status').textContent=referenceName+' · '+vertices+' vertices · '+b.getSize(new THREE.Vector3()).toArray().map(x=>(x*1000).toFixed(0)).join(' × ')+' mm'
  render();fit();message('Reference loaded locally; source mesh unchanged.')
 }catch(e){if(candidate)disposeReference(candidate);message(String(e))}
 finally{loadingReference=false;input.disabled=false;input.value='';render()}
}
$('preset-load').onclick=()=>{if(!t().joints.length||confirm('Replace current template with starting preset?'))replace(preset($('preset').value))}
$('fit-rig').onclick=()=>{try{if(!referenceBounds)return;const f=fitTemplate(t(),referenceBounds,Number($('coverage').value)/100);history.commit(f.template);render();fit();message('Fitted uniformly at '+f.factor.toFixed(3)+'×; manually position joints before binding.')}catch(e){message(String(e))}}
$('transform-rig').onclick=()=>change(()=>{const fields=['rig-factor','rig-x','rig-y','rig-z'].map(id=>{const s=$(id).value.trim();if(!s||!Number.isFinite(Number(s)))throw Error('Enter finite transform values.');return Number(s)});return transformTemplate(t(),fields[0],fields.slice(1).map(v=>v*.001))})
render()
function tick(){requestAnimationFrame(tick);orbit?.update();renderer?.render(scene,camera)}tick()
