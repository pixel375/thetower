// Run with Node 24; no npm installation, file mutation or network access.
import {readFileSync,statSync} from 'node:fs'
import {validateContracts,checkGlbContract} from './rig_contracts.js'
try{
 const [id,path,...rest]=process.argv.slice(2)
 if(!id||!path||rest.length)throw Error('Usage: node check_rig_contract.mjs FAMILY MODEL.glb')
 const contracts=validateContracts(JSON.parse(readFileSync(new URL('./rig_contracts.json',import.meta.url),'utf8')))
 const family=contracts.families.find(f=>f.id===id)
 if(!family)throw Error('Unknown family. Choose: '+contracts.families.map(f=>f.id).join(', '))
 const st=statSync(path)
 if(!st.isFile()||st.size<20||st.size>32*1024*1024)throw Error('Expected local GLB file, 20 bytes to 32 MiB.')
 const b=readFileSync(path),r=checkGlbContract(b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength),family)
 console.log(JSON.stringify(r,null,2))
 process.exitCode=r.pass?0:1
}catch(e){console.error(String(e));process.exitCode=2}
