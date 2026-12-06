import {Vector3,Quaternion,Euler} from 'three'
const clone=s=>({position:[...s.position],quaternion:[...s.quaternion],scale:[...s.scale]})
export function snapshot(bone){return {position:bone.position.toArray(),quaternion:bone.quaternion.toArray(),scale:bone.scale.toArray()}}
export function restore(bone,state){bone.position.fromArray(state.position);bone.quaternion.fromArray(state.quaternion);bone.scale.fromArray(state.scale);bone.updateMatrixWorld(true)}
export function offsetPose(initial,translation,rotation){
  if(translation.length!==3||rotation.length!==3||![...translation,...rotation].every(Number.isFinite))throw Error('Use finite XYZ values.')
  if(translation.some(x=>Math.abs(x)>1000)||rotation.some(x=>Math.abs(x)>180))throw Error('Offsets limited to ±1000 mm and ±180°.')
  const position=new Vector3().fromArray(initial.position).add(new Vector3(...translation).multiplyScalar(.001))
  const q=new Quaternion().fromArray(initial.quaternion).multiply(new Quaternion().setFromEuler(new Euler(...rotation.map(x=>x*Math.PI/180),'XYZ'))).normalize()
  return {position:position.toArray(),quaternion:q.toArray(),scale:[...initial.scale]}
}
export class PoseSession {
  constructor(bones){this.bones=new Map(bones);this.initial=new Map([...this.bones].map(([id,b])=>[id,snapshot(b)]));this.undoStack=[];this.redoStack=[]}
  apply(id,state){const bone=this.bones.get(id);if(!bone)throw Error('Joint is not available.');const before=snapshot(bone),after=clone(state);restore(bone,after);this.undoStack.push({id,before,after});if(this.undoStack.length>100)this.undoStack.shift();this.redoStack=[]}
  offset(id,t,r){const initial=this.initial.get(id);if(!initial)throw Error('Joint is not available.');this.apply(id,offsetPose(initial,t,r))}
  resetJoint(id){const s=this.initial.get(id);if(s)this.apply(id,s)}
  undo(){const c=this.undoStack.pop();if(!c)return false;restore(this.bones.get(c.id),c.before);this.redoStack.push(c);return true}
  redo(){const c=this.redoStack.pop();if(!c)return false;restore(this.bones.get(c.id),c.after);this.undoStack.push(c);return true}
  reset(){for(const [id,s] of this.initial)restore(this.bones.get(id),s);this.undoStack=[];this.redoStack=[]}
}
