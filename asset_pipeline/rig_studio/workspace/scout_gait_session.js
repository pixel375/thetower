import {resolveLegs,bakeGait} from './gait.js'
import {auditPlayback,scoutQuality} from './gait_audit.js'
import {fitScoutGait} from './gait_fit.js'
import {exportMoveCandidate,patchesForPreview} from './gait_export.js'
export class ScoutGaitSession{
 constructor({root,clips,info,actual,profile,source}){
  this.root=root;this.source=source;this.actual=actual;this.rig=resolveLegs(info,actual,profile)
  this.move=clips.find(c=>c.name==='Move')
  if(!this.move)throw Error('No authored Move clip.')
  this.preview=null
 }
 bake({factor,lower,bend,fit=false}){
  const fitted=fit?fitScoutGait(this.root,this.move,this.rig,factor,lower,bend,{samples:129}):null
  if(fit&&!fitted.result)throw Error('No tested multiplier fits Scout bounds. Try a different chassis height.')
  const result=fitted?.result??bakeGait(this.root,this.move,this.rig,factor,lower,bend)
  const audit=fitted?.audit??auditPlayback(this.root,result.clip,this.rig,{samples:129})
  const quality=scoutQuality(audit,bend)
  this.preview={...result,audit,quality,lower,bend,factor:fitted?.factor??factor,requested:factor,trials:fitted?.trials.length??1}
  return this.preview
 }
 export(){
  const p=this.preview;if(!p)throw Error('Bake a gait preview first.')
  if(!scoutQuality(auditPlayback(this.root,p.clip,this.rig,{samples:129}),p.bend).pass)throw Error('Export blocked by sampled mesh quality. Fit Scout bounds first.')
  return exportMoveCandidate(this.source,patchesForPreview(p.clip,this.rig,this.actual,p.lower))
 }
 discard(){this.preview=null}
}
