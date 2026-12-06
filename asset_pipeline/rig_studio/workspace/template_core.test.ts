import {describe,it,expect} from 'vitest'
import {emptyTemplate,addJoint,updateJoint,removeLeaf,reparent,worldMatrices,TemplateHistory,validateTemplate,fromGlb,moveJointWorld} from './template_core.js'
import {encodeGlb} from './gait_export.js'
import {Quaternion,Vector3} from 'three'
const basic=()=>addJoint(addJoint(emptyTemplate(),'root','Root',null,[1,0,0]),'child','Child','root',[0,1,0])
describe('editable skeleton templates',()=>{
 it('adds and edits local joints',()=>{const t=updateJoint(basic(),'child',{position:[0,2,0]});expect(worldMatrices(t).get('child').elements.slice(12,15)).toEqual([1,2,0])})
 it('preserves world pose on reparent',()=>{const t=basic(),a=worldMatrices(t).get('child').elements;expect(worldMatrices(reparent(t,'child',null)).get('child').elements).toEqual(a)})
 it('drags a single world-space point without moving its child or unrelated joints',()=>{const t=addJoint(addJoint(basic(),'tip','Tip','child',[0,1,0]),'other','Other','root',[0,0,1]);const moved=moveJointWorld(t,'child',[2,3,4]),a=worldMatrices(t),b=worldMatrices(moved);expect(b.get('child').elements.slice(12,15)).toEqual([2,3,4]);for(const id of ['root','tip','other'])expect(b.get(id).elements).toEqual(a.get(id).elements);expect(t.joints[1].position).toEqual([0,1,0])})
 it('converts drag to rotated/scaled parent coordinates',()=>{const t=updateJoint(basic(),'root',{rotation:new Quaternion().setFromAxisAngle(new Vector3(0,0,1),Math.PI/2).toArray(),scale:[2,2,2]}),m=moveJointWorld(t,'child',[3,4,5]);expect(new Vector3().setFromMatrixPosition(worldMatrices(m).get('child')).distanceTo(new Vector3(3,4,5))).toBeLessThan(1e-9)})
 it('treats a completed drag as one undoable edit',()=>{const h=new TemplateHistory(basic()),initial=h.current;const preview=moveJointWorld(initial,'child',[3,4,5]);h.commit(preview);expect(h.past.length).toBe(1);h.undo();expect(h.current).toEqual(initial);h.redo();expect(h.current).toEqual(preview)})
 it('rejects cycles and protects non-leaf removal',()=>{expect(()=>reparent(basic(),'root','child')).toThrow();expect(()=>removeLeaf(basic(),'root')).toThrow();expect(removeLeaf(basic(),'child').joints.length).toBe(1)})
 it('rejects duplicate names and invalid transforms',()=>{expect(()=>addJoint(basic(),'other','Root',null)).toThrow();expect(()=>updateJoint(basic(),'root',{scale:[0,1,1]})).toThrow()})
 it('undoes and redoes topology edits',()=>{const h=new TemplateHistory(basic());h.commit(removeLeaf(h.current,'child'));h.undo();expect(h.current.joints.length).toBe(2);h.redo();expect(h.current.joints.length).toBe(1)})
 it('folds nonjoint parent transforms into imported rest geometry',()=>{const d={asset:{version:'2.0'},buffers:[{byteLength:4}],nodes:[{translation:[1,0,0],children:[1]},{name:'Root',children:[2]},{translation:[0,2,0],children:[3]},{name:'Tip',translation:[0,1,0]}],skins:[{joints:[1,3]}]};const t=fromGlb(encodeGlb(d,new Uint8Array(4)),'Test');expect(t.joints[1].position).toEqual([0,3,0]);expect(worldMatrices(t).get('j3').elements.slice(12,15)).toEqual([1,3,0]);expect(validateTemplate(t)).toEqual(t)})
})
