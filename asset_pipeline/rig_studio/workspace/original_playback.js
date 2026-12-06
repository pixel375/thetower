import {AnimationMixer,LoopRepeat} from 'three'
// Original mesh/skin animation playback only. Template edits never touch this scene.
export class OriginalPlayback{
 constructor(root,clips){this.root=root;this.clips=[...clips];this.originalCount=clips.length;this.mixer=new AnimationMixer(root);this.action=null;this.index=-1;this.playing=false;this.speed=1}
 select(index,play=false){
  this.mixer.stopAllAction();this.action=null;this.playing=false;this.index=-1
  if(index<0)return
  const clip=this.clips[index];if(!clip)throw Error('Unknown clip.')
  this.index=index;this.action=this.mixer.clipAction(clip);this.action.reset().setLoop(LoopRepeat,Infinity).play();this.mixer.update(0);this.playing=play
 }
 replacePreview(clip){this.clearPreview();this.clips.push(clip);return this.clips.length-1}
 clearPreview(){
  if(this.clips.length===this.originalCount)return
  if(this.index>=this.originalCount)this.select(-1)
  for(const clip of this.clips.slice(this.originalCount))this.mixer.uncacheClip(clip)
  this.clips.length=this.originalCount
 }
 seek(value){if(!this.action)return;this.playing=false;const n=Number(value);if(!Number.isFinite(n))return;this.action.time=Math.max(0,Math.min(n,Math.max(0,this.duration-.000001)));this.mixer.update(0)}
 get duration(){return this.action?.getClip().duration??0}
 get time(){return this.action?.time??0}
 tick(dt){if(this.playing)this.mixer.update(Math.min(.1,Math.max(0,dt))*this.speed)}
 dispose(){this.select(-1);this.clearPreview();this.mixer.uncacheRoot(this.root)}
}
