import {readFileSync} from 'node:fs'
import {inventory,profile,match} from './inventory.js'
const b=readFileSync(process.argv[2]);const info=inventory(b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength))
const m=match(info,profile(JSON.parse(readFileSync(process.argv[3],'utf8'))))
if(info.bones.length!==13||m.matched!==13||m.missingClips.length)throw Error('Scout inventory mismatch')
console.log('RS_CUSTOM_WORKSPACE_FIXTURE_OK bones=13 clips='+info.clips.join(','))
