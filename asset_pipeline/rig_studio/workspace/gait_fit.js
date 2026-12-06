import {bakeGait} from './gait.js'
import {auditPlayback,scoutQuality} from './gait_audit.js'
// Discrete descending search. This is not a proof of continuous/global optimum.
// Never change chassis lowering, source mesh scale, cycle duration, or knee limit.
export function fitScoutGait(root,source,rig,requested,lower,bend,{samples=65,maxTrials=12}={}){
  if(!Number.isFinite(requested)||requested<1||requested>3)throw Error('Fit requires travel multiplier 1–3×.')
  const factors=[requested]
  // Bound work at large multipliers, sample down toward 1x in evenly spaced steps.
  const step=Math.max(.05,(requested-1)/(maxTrials-1))
  for(let n=1;n<maxTrials&&requested-n*step>1+1e-8;n++)factors.push(Math.round((requested-n*step)*1000)/1000)
  if(factors.at(-1)>1+1e-8)factors.push(1)
  const trials=[]
  for(const factor of factors){
    const result=bakeGait(root,source,rig,factor,lower,bend)
    const audit=auditPlayback(root,result.clip,rig,{samples})
    const quality=scoutQuality(audit,bend)
    trials.push({factor,quality,minBendDeg:audit.minBendDeg,seamMm:audit.maxLoopVertexDeltaMm,legs:result.stats.legs})
    if(quality.pass)return {result,audit,quality,factor,trials}
  }
  return {result:null,trials}
}
