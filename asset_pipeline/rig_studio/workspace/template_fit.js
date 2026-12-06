import {Box3,Vector3} from 'three'
import {validateTemplate,worldMatrices,emptyTemplate,addJoint} from './template_core.js'
const assert=(ok,m)=>{if(!ok)throw Error(m)}
export function templateBounds(t){
 const b=new Box3();for(const m of worldMatrices(t).values())b.expandByPoint(new Vector3().setFromMatrixPosition(m))
 return b
}
// Uniform scale about world origin followed by world translation. Scale joint
// translations rather than bone scales: preserve orientations and relative scales.
export function transformTemplate(t,factor,offset){
 assert(Number.isFinite(factor)&&factor>=.001&&factor<=1000&&Array.isArray(offset)&&offset.length===3&&offset.every(Number.isFinite),'Invalid whole-rig transform.')
 const result={...t,joints:t.joints.map(j=>({...j,position:j.position.map((v,i)=>v*factor+(j.parent===null?offset[i]:0))}))}
 return validateTemplate(result)
}
export function fitTemplate(t,target,coverage=.85){
 assert(Number.isFinite(coverage)&&coverage>=.1&&coverage<=1,'Coverage must be 10–100%.')
 const src=templateBounds(t)
 assert(!src.isEmpty()&&!target.isEmpty(),'Need nonempty skeleton and reference bounds.')
 const a=src.getSize(new Vector3()),b=target.getSize(new Vector3())
 assert([a.x,a.y,a.z,b.x,b.y,b.z].every(Number.isFinite),'Nonfinite fit bounds.')
 const ratios=[0,1,2].filter(i=>a.getComponent(i)>1e-7).map(i=>b.getComponent(i)*coverage/a.getComponent(i))
 assert(ratios.length&&ratios.every(x=>x>0),'Degenerate skeleton or reference bounds.')
 const factor=Math.min(...ratios),offset=target.getCenter(new Vector3()).sub(src.getCenter(new Vector3()).multiplyScalar(factor)).toArray()
 return {template:transformTemplate(t,factor,offset),factor,offset}
}
export function preset(kind){
 let t=emptyTemplate({'quadruped':'Mechanical quadruped','turret':'Stationary base and turret','wheels':'Four-wheel chassis','biped':'Mechanical biped'}[kind]??'Empty rig')
 const add=(id,parent,p)=>{t=addJoint(t,id,id,parent,p)}
 if(kind==='quadruped'){
  add('chassis',null,[0,.25,0])
  for(const [end,z] of [['front',-.18],['rear',.18]])for(const [side,x] of [['L',-.14],['R',.14]]){
   const hip=end+'.'+side+'.hip',knee=end+'.'+side+'.knee',ankle=end+'.'+side+'.ankle'
   // IDs cannot contain dots; names match the semantic Scout profile.
   const h=hip.replaceAll('.','-'),k=knee.replaceAll('.','-'),f=ankle.replaceAll('.','-')
   add(h,'chassis',[x,0,z]);add(k,h,[0,-.11,z<0?.04:-.04]);add(f,k,[0,-.11,z<0?-.04:.04])
   for(const [id,name] of [[h,hip],[k,knee],[f,ankle]])t.joints.find(j=>j.id===id).name=name
  }
 }else if(kind==='turret'){
  add('base',null,[0,0,0]);add('aim_pivot','base',[0,.25,0]);add('recoil_slide','aim_pivot',[0,.08,-.05]);add('muzzle_01','recoil_slide',[0,0,-.25])
 }else if(kind==='wheels'){
  add('chassis',null,[0,.15,0]);for(const [end,z] of [['front',-.2],['rear',.2]])for(const [side,x] of [['L',-.17],['R',.17]])add(end+'-'+side+'-wheel','chassis',[x,-.08,z])
 }else if(kind==='biped'){
  add('body',null,[0,.5,0]);add('head','body',[0,.25,0]);for(const [side,x] of [['L',-.12],['R',.12]]){add('hip-'+side,'body',[x,0,0]);add('knee-'+side,'hip-'+side,[0,-.23,.03]);add('ankle-'+side,'knee-'+side,[0,-.23,-.03]);add('shoulder-'+side,'body',[x*1.5,.16,0]);add('elbow-'+side,'shoulder-'+side,[x,-.15,0]);add('hand-'+side,'elbow-'+side,[0,-.15,0])}
 }else throw Error('Unknown preset.')
 return validateTemplate(t)
}
