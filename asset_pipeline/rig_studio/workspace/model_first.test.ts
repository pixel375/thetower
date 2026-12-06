import {describe,it,expect} from 'vitest'
import {Group,AnimationClip,VectorKeyframeTrack} from 'three'
import {OriginalPlayback} from './original_playback.js'
import {loadTemplates,saveTemplate,removeTemplate} from './template_library.js'
import {preset} from './template_fit.js'
const memory=()=>{const data=new Map();return {getItem:k=>data.get(k)??null,setItem:(k,v)=>data.set(k,v)}}
describe('model-first preview and saved rigs',()=>{
 it('plays and scrubs original animation, restores rest when editing',()=>{const r=new Group(),o=new Group();o.name='moving';r.add(o);const c=new AnimationClip('Move',1,[new VectorKeyframeTrack('moving.position',[0,.5,1],[0,0,0,0,1,0,0,0,0])]);const p=new OriginalPlayback(r,[c]);p.select(0,true);p.tick(.1);expect(o.position.y).toBeGreaterThan(0);p.seek(.5);expect(o.position.y).toBeCloseTo(1);expect(p.playing).toBe(false);p.select(-1);expect(o.position.y).toBe(0);p.dispose()})
 it('stores reusable named rigs and refuses accidental overwrite',()=>{const s=memory(),t=preset('quadruped');saveTemplate(s,t);expect(loadTemplates(s)[0]).toEqual(t);expect(()=>saveTemplate(s,t)).toThrow();saveTemplate(s,t,true);expect(loadTemplates(s).length).toBe(1);removeTemplate(s,t.name);expect(loadTemplates(s)).toEqual([])})
 it('rejects corrupted saved library instead of overwriting it',()=>{const s=memory();s.setItem('tower-skeleton-library.v1','bad');expect(()=>saveTemplate(s,preset('turret'))).toThrow();expect(s.getItem('tower-skeleton-library.v1')).toBe('bad')})
})
