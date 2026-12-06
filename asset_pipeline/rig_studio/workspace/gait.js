import {Vector3,Quaternion,AnimationMixer,AnimationClip,QuaternionKeyframeTrack,VectorKeyframeTrack,PropertyBinding,LoopOnce} from 'three'
const wp=o=>o.getWorldPosition(new Vector3()),wq=o=>o.getWorldQuaternion(new Quaternion())
const clamp=(x,l,h)=>Math.min(h,Math.max(l,x))
const assert=(x,m)=>{if(!x)throw Error(m)}
const EPS=1e-7
export function resolveLegs(info,actual,profile){
  const find=role=>{const name=profile.role_bones[role],matches=info.bones.filter(b=>b.name===name);assert(matches.length===1&&actual.has(matches[0].index),'Missing unique mapped joint: '+role);return actual.get(matches[0].index)}
  const body=find('body'),legs=['FL','FR','RL','RR'].map(id=>({id,hip:find('hip_'+id),knee:find('knee_'+id),foot:find('foot_'+id)}))
  assert(new Set([body,...legs.flatMap(l=>[l.hip,l.knee,l.foot])]).size===13,'Joint roles overlap.')
  for(const l of legs)assert(l.hip.parent===body&&l.knee.parent===l.hip&&l.foot.parent===l.knee,'Direct hip/knee/ankle chain required: '+l.id)
  return {body,legs}
}
function uniform(o){const s=o.getWorldScale(new Vector3());return s.x>EPS&&Math.abs(s.x-s.y)<1e-5&&Math.abs(s.x-s.z)<1e-5}
function rotateWorld(o,from,to){
  assert(from.length()>EPS&&to.length()>EPS,'Degenerate joint segment.')
  const delta=new Quaternion().setFromUnitVectors(from.clone().normalize(),to.clone().normalize())
  const desired=delta.multiply(wq(o))
  const parent=o.parent?wq(o.parent).invert():new Quaternion()
  o.quaternion.copy(parent.multiply(desired).normalize());o.updateWorldMatrix(true,true)
}
export function solveLeg(hip,knee,foot,target,minBendDeg=10){
  assert(Number.isFinite(minBendDeg)&&minBendDeg>=5&&minBendDeg<=30,'Minimum knee bend must be 5–30 degrees.')
  for(const o of [hip,knee,foot])assert(uniform(o),'Nonuniform or invalid scale in IK chain.')
  const h=wp(hip),k=wp(knee),f=wp(foot),footRotation=wq(foot)
  const a=h.distanceTo(k),b=k.distanceTo(f)
  assert(a>EPS&&b>EPS,'Zero length limb.')
  const ray=target.clone().sub(h),requested=ray.length()
  assert(requested>EPS,'Foot target at hip.')
  const axis=ray.normalize(),lo=Math.abs(a-b)+EPS
  const hi=Math.min(a+b-EPS,Math.sqrt(a*a+b*b+2*a*b*Math.cos(minBendDeg*Math.PI/180)))
  assert(hi>lo,'Invalid limb reach interval.')
  const d=clamp(requested,lo,hi),end=h.clone().addScaledVector(axis,d)
  const pole=k.clone().sub(h);pole.addScaledVector(axis,-pole.dot(axis))
  // Preserve the current knee plane. Do not invent a bend direction for a straight limb.
  assert(pole.length()>EPS,'Indeterminate knee bend direction.')
  pole.normalize()
  const x=(a*a-b*b+d*d)/(2*d),y=Math.sqrt(Math.max(0,a*a-x*x))
  const newK=h.clone().addScaledVector(axis,x).addScaledVector(pole,y)
  rotateWorld(hip,k.clone().sub(h),newK.clone().sub(h))
  const actualK=wp(knee)
  rotateWorld(knee,wp(foot).sub(actualK),end.clone().sub(actualK))
  foot.quaternion.copy(wq(foot.parent).invert().multiply(footRotation).normalize());foot.updateWorldMatrix(true,true)
  const error=wp(foot).distanceTo(end)
  assert(error<1e-4,'IK residual too large: '+error)
  const bend=180-Math.acos(clamp((a*a+b*b-d*d)/(2*a*b),-1,1))*180/Math.PI
  return {clamped:Math.abs(d-requested)>1e-6,bend,error,targetError:wp(foot).distanceTo(target)}
}
function snapshotTree(root){const map=new Map();root.traverse(o=>map.set(o,[o.position.clone(),o.quaternion.clone(),o.scale.clone()]));return map}
function resetTree(root,map){for(const [o,[p,q,s]] of map){o.position.copy(p);o.quaternion.copy(q);o.scale.copy(s)}root.updateMatrixWorld(true)}
function spans(values){return values.map(v=>({min:Math.min(...v),max:Math.max(...v)}))}
export function bakeGait(root,source,rig,factor,lowerMm,minBendDeg=10,liftFactor=1){
  assert(Number.isFinite(liftFactor)&&liftFactor>=1&&liftFactor<=4,'Invalid swing lift multiplier.')
  assert(Number.isFinite(minBendDeg)&&minBendDeg>=5&&minBendDeg<=30,'Minimum knee bend must be 5–30 degrees.')
  assert(source?.name==='Move'&&Number.isFinite(source.duration)&&source.duration>0&&source.duration<=10,'Select an authored Move clip (up to 10 seconds).')
  assert(Number.isFinite(factor)&&factor>=.5&&factor<=3&&Number.isFinite(lowerMm)&&lowerMm>=0&&lowerMm<=20,'Invalid gait controls.')
  const frames=Math.ceil(source.duration*60),times=Array.from({length:frames+1},(_,i)=>source.duration*i/frames)
  const changed=rig.legs.flatMap(l=>[l.hip,l.knee,l.foot]),body=rig.body
  const before=snapshotTree(root),mixer=new AnimationMixer(root),action=mixer.clipAction(source)
  action.setLoop(LoopOnce,1);action.clampWhenFinished=true;action.play()
  const axis=new Vector3(0,0,-1).applyQuaternion(wq(root)).normalize(),up=new Vector3(0,1,0).applyQuaternion(wq(root)).normalize()
  // IK mutates joints after each sample. Deactivate before restoring the baseline so
  // PropertyMixer cannot skip writing an unchanged track against a manually reset pose.
  const sample=t=>{action.stop();resetTree(root,before);action.reset().play();action.time=t;mixer.update(0);root.updateMatrixWorld(true)}
  const measure=()=>rig.legs.map(l=>wp(l.foot).sub(wp(body)).dot(axis))
  const heights=rig.legs.map(()=>[]),base=rig.legs.map(()=>[]),adjusted=rig.legs.map(()=>[]),values=new Map(changed.map(o=>[o,[]])),bodyValues=[]
  let clamps=0,minBend=180,minAnkle=Infinity,maxTargetError=0
  try{
    for(const t of times){sample(t);measure().forEach((x,i)=>base[i].push(x));rig.legs.forEach((l,i)=>heights[i].push(wp(l.foot).dot(up)))}
    const ranges=spans(base),centers=ranges.map(r=>(r.min+r.max)/2),floors=heights.map(v=>Math.min(...v))
    for(const t of times){
      sample(t)
      const original=measure(),targets=rig.legs.map((l,i)=>wp(l.foot).addScaledVector(axis,(factor-1)*(original[i]-centers[i])).addScaledVector(up,(liftFactor-1)*Math.max(0,wp(l.foot).dot(up)-floors[i])))
      if(lowerMm){const world=wp(body).addScaledVector(up,-lowerMm*.001);body.position.copy(body.parent?body.parent.worldToLocal(world):world);root.updateMatrixWorld(true)}
      if(factor!==1||lowerMm||liftFactor!==1)for(let i=0;i<rig.legs.length;i++){const l=rig.legs[i],result=solveLeg(l.hip,l.knee,l.foot,targets[i],minBendDeg);if(result.clamped)clamps++;minBend=Math.min(minBend,result.bend);maxTargetError=Math.max(maxTargetError,result.targetError)}
      measure().forEach((x,i)=>adjusted[i].push(x))
      for(const l of rig.legs)minAnkle=Math.min(minAnkle,wp(l.foot).dot(up))
      for(const o of changed){const v=values.get(o),q=o.quaternion.clone();if(v.length){const prev=new Quaternion().fromArray(v,v.length-4);if(prev.dot(q)<0)q.set(-q.x,-q.y,-q.z,-q.w)}v.push(...q.toArray())}
      bodyValues.push(...body.position.toArray())
    }
    const kept=source.tracks.filter(track=>{
      const p=PropertyBinding.parseTrackName(track.name),node=PropertyBinding.findNode(root,p.nodeName)
      return !(changed.includes(node)&&p.propertyName==='quaternion')&&!(lowerMm&&node===body&&p.propertyName==='position')
    }).map(t=>t.clone())
    for(const o of changed)kept.push(new QuaternionKeyframeTrack(o.uuid+'.quaternion',times,values.get(o)))
    if(lowerMm)kept.push(new VectorKeyframeTrack(body.uuid+'.position',times,bodyValues))
    const result=spans(adjusted)
    return {clip:new AnimationClip('Move (gait preview)',source.duration,kept),stats:{samples:times.length,clamps,requestedFactor:factor,requestedLiftFactor:liftFactor,requestedMinBendDeg:minBendDeg,maxTargetErrorMm:maxTargetError*1000,minBend:factor===1&&!lowerMm?null:minBend,minAnkleMm:minAnkle*1000,legs:rig.legs.map((l,i)=>({id:l.id,baselineMm:(ranges[i].max-ranges[i].min)*1000,requestedMm:(ranges[i].max-ranges[i].min)*1000*factor,achievedMm:(result[i].max-result[i].min)*1000}))}}
  }finally{action.stop();mixer.uncacheRoot(root);resetTree(root,before)}
}
