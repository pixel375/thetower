// Independent playback sampling. Read-only; uses actual deformed mesh vertices.
import {AnimationMixer,LoopOnce,Vector3} from 'three'
const assert=(ok,msg)=>{if(!ok)throw Error(msg)}
const wp=o=>o.getWorldPosition(new Vector3())
export function auditPlayback(root,clip,rig,{samples=65,maxVertices=20000}={}){
  assert(Number.isInteger(samples)&&samples>=2&&samples<=129,'Invalid audit sample count.')
  const original=new Map(),meshes=[]
  root.traverse(o=>{original.set(o,[o.position.clone(),o.quaternion.clone(),o.scale.clone()]);if(o.isMesh)meshes.push(o)})
  const total=meshes.reduce((n,m)=>n+(m.geometry.attributes.position?.count??0),0)
  assert(total>0&&total<=maxVertices,'Mesh outside bounded CPU audit budget.')
  assert(meshes.some(m=>m.isSkinnedMesh),'No skinned mesh to audit.')
  const reset=()=>{for(const [o,[p,q,s]] of original){o.position.copy(p);o.quaternion.copy(q);o.scale.copy(s)}root.updateMatrixWorld(true)}
  const mixer=new AnimationMixer(root),action=mixer.clipAction(clip);action.setLoop(LoopOnce,1);action.clampWhenFinished=true
  const min=new Vector3(Infinity,Infinity,Infinity),max=new Vector3(-Infinity,-Infinity,-Infinity),point=new Vector3()
  let minBend=180,maxSeam=0,first=[],checked=0
  try{
    for(let sample=0;sample<samples;sample++){
      // Independent sequential replay: do not reset transforms behind active mixer bindings.
      if(sample===0){reset();action.reset().play()}
      action.time=clip.duration*sample/(samples-1);mixer.update(0);root.updateMatrixWorld(true)
      for(const l of rig.legs){
        const h=wp(l.hip),k=wp(l.knee),f=wp(l.foot)
        const bend=180-k.clone().sub(h).negate().angleTo(f.clone().sub(k))*180/Math.PI
        assert(Number.isFinite(bend),'Nonfinite knee bend.');minBend=Math.min(minBend,bend)
      }
      let offset=0
      for(const m of meshes){
        if(m.isSkinnedMesh)m.skeleton.update()
        const count=m.geometry.attributes.position.count
        for(let i=0;i<count;i++){
          m.getVertexPosition(i,point).applyMatrix4(m.matrixWorld)
          assert(Number.isFinite(point.x)&&Number.isFinite(point.y)&&Number.isFinite(point.z),'Nonfinite deformed vertex.')
          min.min(point);max.max(point)
          if(sample===0)first.push(point.clone())
          if(sample===samples-1)maxSeam=Math.max(maxSeam,point.distanceTo(first[offset+i]))
          checked++
        }
        offset+=count
      }
    }
    return {samples,vertices:total,checked,min:min.toArray(),max:max.toArray(),minBendDeg:minBend,maxLoopVertexDeltaMm:maxSeam*1000}
  }finally{action.stop();mixer.uncacheRoot(root);reset()}
}

export function scoutQuality(a,minBendDeg){
  const bounds=a.min[0]>=-.364&&a.max[0]<=.364&&a.min[1]>=-.003&&a.max[1]<=.724&&a.min[2]>=-.364&&a.max[2]<=.364
  const knee=a.minBendDeg>=minBendDeg-.25
  const seam=a.maxLoopVertexDeltaMm<=2
  return {bounds,knee,seam,pass:bounds&&knee&&seam,overrunMm:1000*Math.max(0,-.364-a.min[0],a.max[0]-.364,-.003-a.min[1],a.max[1]-.724,-.364-a.min[2],a.max[2]-.364)}
}
