import {describe,it,expect} from 'vitest'
import {Box3,Vector3} from 'three'
import {preset,fitTemplate,templateBounds,transformTemplate} from './template_fit.js'
import {worldMatrices,emptyTemplate,addJoint} from './template_core.js'
describe('template mesh fitting',()=>{
 it('creates explicit starter hierarchies',()=>{expect(preset('quadruped').joints.length).toBe(13);expect(preset('quadruped').joints.find(j=>j.name==='front.L.ankle')).toBeDefined();expect(preset('turret').joints.length).toBe(4);expect(preset('wheels').joints.length).toBe(5);expect(preset('biped').joints.length).toBe(14)})
 it('fits uniformly into reference AABB with centered coverage',()=>{const t=preset('quadruped'),target=new Box3(new Vector3(-.3,0,-.5),new Vector3(.3,.5,.5)),f=fitTemplate(t,target,.85),b=templateBounds(f.template);expect(b.getCenter(new Vector3()).distanceTo(target.getCenter(new Vector3()))).toBeLessThan(1e-9);expect(b.getSize(new Vector3()).x).toBeLessThanOrEqual(.51+1e-9);expect(b.getSize(new Vector3()).z).toBeLessThanOrEqual(.85+1e-9);expect(f.template.joints[0].scale).toEqual(t.joints[0].scale)})
 it('moves every joint by same world transform, leaves source intact',()=>{const t=preset('quadruped'),result=transformTemplate(t,2,[1,2,3]),a=worldMatrices(t),b=worldMatrices(result);for(const [id,m] of a){const p=new Vector3().setFromMatrixPosition(m).multiplyScalar(2).add(new Vector3(1,2,3));expect(p.distanceTo(new Vector3().setFromMatrixPosition(b.get(id)))).toBeLessThan(1e-9)}expect(t.joints[0].position).toEqual([0,.25,0])})
 it('rejects empty/degenerate or invalid input',()=>{const b=new Box3(new Vector3(-1,-1,-1),new Vector3(1,1,1));expect(()=>fitTemplate(emptyTemplate(),b)).toThrow();expect(()=>fitTemplate(addJoint(emptyTemplate(),'a','a',null,[0,0,0]),b)).toThrow();expect(()=>fitTemplate(preset('quadruped'),b,2)).toThrow();expect(()=>transformTemplate(preset('quadruped'),0,[0,0,0])).toThrow()})
})
