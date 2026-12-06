import {describe,it,expect} from 'vitest'
import {Group,AnimationClip,VectorKeyframeTrack} from 'three'
import {OriginalPlayback} from './original_playback.js'
import {ScoutGaitSession} from './scout_gait_session.js'
describe('integrated preview lifecycle',()=>{
 it('keeps original clips and clears temporary preview',()=>{const root=new Group(),n=new Group();n.name='n';root.add(n);const clip=new AnimationClip('Move',1,[new VectorKeyframeTrack('n.position',[0,1],[0,0,0,0,1,0])]);const source=[clip],p=new OriginalPlayback(root,source);const i=p.replacePreview(clip.clone());expect(i).toBe(1);p.select(i);p.seek(.5);expect(n.position.y).toBeCloseTo(.5);p.clearPreview();expect(p.clips).toEqual(source);expect(source.length).toBe(1);expect(n.position.y).toBe(0);p.dispose()})
 it('rejects a model without mapped legs',()=>{expect(()=>new ScoutGaitSession({root:new Group(),clips:[],info:{bones:[]},actual:new Map(),profile:{role_bones:{}},source:null})).toThrow()})
})
