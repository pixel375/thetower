// Use the exact existing Rig Studio retime implementation, not a duplicate exporter.
import {readFileSync,writeFileSync} from 'node:fs'
import {retimeClip} from '../workspace/clip_timing.js'
import {readGlb} from '../workspace/gait_export.js'
const [input,output]=process.argv.slice(2)
const data=readFileSync(input),source=data.buffer.slice(data.byteOffset,data.byteOffset+data.byteLength)
const before=readGlb(source),result=retimeClip(source,'Attack',2),after=readGlb(result.bytes)
const check=(ok,msg)=>{if(!ok)throw Error(msg)}
check(Buffer.from(before.bin).equals(Buffer.from(after.bin.subarray(0,before.bin.length))),'Original binary changed')
for(const table of ['nodes','skins','meshes','materials','images','textures'])check(JSON.stringify(before.json[table])===JSON.stringify(after.json[table]),'Changed '+table)
check(JSON.stringify(before.json.animations.find(a=>a.name==='Idle'))===JSON.stringify(after.json.animations.find(a=>a.name==='Idle')),'Idle changed')
const old=before.json.animations.find(a=>a.name==='Attack'),next=after.json.animations.find(a=>a.name==='Attack')
check(JSON.stringify(old.channels)===JSON.stringify(next.channels)&&old.samplers.every((s,i)=>s.output===next.samplers[i].output),'Attack values changed')
writeFileSync(output,new Uint8Array(result.bytes),{flag:'wx'})
console.log('RS_PILOT_RETIME_OK duration='+result.duration)
