// CDP real mouse events, no injected app test hooks or private model upload.
const [port,url,scout]=process.argv.slice(2)
const sleep=ms=>new Promise(r=>setTimeout(r,ms))
const assert=(ok,m)=>{if(!ok)throw Error(m)}
const tabs=await (await fetch('http://127.0.0.1:'+port+'/json/list')).json()
const page=tabs.find(x=>x.type==='page');assert(page,'No browser page')
const ws=new WebSocket(page.webSocketDebuggerUrl)
await new Promise((resolve,reject)=>{ws.addEventListener('open',resolve,{once:true});ws.addEventListener('error',reject,{once:true})})
let serial=0;const waiting=new Map(),errors=[]
ws.addEventListener('message',e=>{
 const m=JSON.parse(e.data)
 if(m.id&&waiting.has(m.id)){const [resolve,reject]=waiting.get(m.id);waiting.delete(m.id);m.error?reject(Error(JSON.stringify(m.error))):resolve(m.result)}
 if(m.method==='Runtime.exceptionThrown')errors.push(m.params.exceptionDetails.exception?.description??m.params.exceptionDetails.text)
})
function cmd(method,params={}){
 return new Promise((resolve,reject)=>{const id=++serial;waiting.set(id,[resolve,reject]);ws.send(JSON.stringify({id,method,params}))})
}
async function ev(expression){
 const v=await cmd('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true})
 if(v.exceptionDetails)throw Error(v.exceptionDetails.exception?.description??v.exceptionDetails.text)
 return v.result.value
}
async function wait(expression,description,ms=20000){
 const deadline=Date.now()+ms
 while(Date.now()<deadline){if(await ev(expression))return;await sleep(150)}
 throw Error('Timed out: '+description+'; page status: '+await ev("document.getElementById('status')?.textContent"))
}
const click=id=>ev("document.getElementById("+JSON.stringify(id)+").click()")
const field=()=>ev("['px','py','pz'].map(id=>Number(document.getElementById(id).value))")
const difference=(a,b)=>Math.hypot(...a.map((v,i)=>v-b[i]))
async function mouse(type,x,y,pressed=false){
 await cmd('Input.dispatchMouseEvent',{type,x,y,button:type==='mouseMoved'?'none':'left',buttons:pressed?1:0,clickCount:type==='mouseMoved'?0:1})
}
async function open(){
 await cmd('Page.navigate',{url})
 await wait("document.querySelector('#view canvas') && document.querySelector('#saved-status')?.textContent.includes('saved reusable rigs')",'main interface and WebGL')
}
try{
 await cmd('Runtime.enable');await cmd('Page.enable');await cmd('DOM.enable')
 await cmd('Emulation.setDeviceMetricsOverride',{width:1280,height:800,deviceScaleFactor:1,mobile:false})
 await open()
 // Single root starts at view center after fit. No application test hook.
 await click('add-root');await click('view-front');await sleep(500)
 const box=await ev("(()=>{const b=document.querySelector('#view canvas').getBoundingClientRect();return {x:b.x+b.width/2,y:b.y+b.height/2,w:b.width,h:b.height}})()")
 assert(box.w>250&&box.h>250,'Viewport too small')
 const initial=await field()
 await mouse('mouseMoved',box.x,box.y);await sleep(100)
 assert(await ev("document.querySelector('#view canvas').style.cursor")==='grab','Center point not hittable')
 await mouse('mousePressed',box.x,box.y,true)
 for(let i=1;i<=8;i++)await mouse('mouseMoved',box.x+i*7,box.y+i*3,true)
 await mouse('mouseReleased',box.x+56,box.y+24);await sleep(100)
 const moved=await field();assert(difference(initial,moved)>1,'Pointer did not move joint')
 assert(await ev("document.getElementById('status').textContent.includes('Point moved')"),'No drag commit feedback')
 await click('undo');assert(difference(initial,await field())<.001,'Undo did not restore point')
 await click('redo');assert(difference(moved,await field())<.001,'Redo did not restore dragged point')
 await click('fit');await sleep(200)
 const afterFit=await ev("(()=>{const b=document.querySelector('#view canvas').getBoundingClientRect();return [b.x+b.width/2,b.y+b.height/2]})()")
 await mouse('mousePressed',...afterFit,true);await mouse('mouseMoved',afterFit[0]+35,afterFit[1]+20,true)
 await cmd('Input.dispatchKeyEvent',{type:'keyDown',key:'Escape',code:'Escape',windowsVirtualKeyCode:27})
 await cmd('Input.dispatchKeyEvent',{type:'keyUp',key:'Escape',code:'Escape',windowsVirtualKeyCode:27})
 await mouse('mouseReleased',afterFit[0]+35,afterFit[1]+20)
 assert(difference(moved,await field())<.001,'Escape failed to cancel point drag')
 console.log('RS_BROWSER_DRAG_OK distance_mm='+difference(initial,moved).toFixed(2)+' undo=true redo=true cancel=true')
 // Reopen clean page to avoid replacing draft dialog. Import exact local Scout.
 await open()
 const doc=await cmd('DOM.getDocument'),input=await cmd('DOM.querySelector',{nodeId:doc.root.nodeId,selector:'#ref-glb'})
 await cmd('DOM.setFileInputFiles',{nodeId:input.nodeId,files:[scout]})
 await wait("document.getElementById('ref-status').textContent.includes('13 joints') && !document.getElementById('timeline').hidden",'actual Scout import and animation timeline',30000)
 assert(await ev("Array.from(document.getElementById('clip-preview').options).some(o=>o.textContent.startsWith('Move'))"),'Scout Move missing')
 await ev("(()=>{const s=document.getElementById('clip-preview');s.value=Array.from(s.options).find(o=>o.textContent.startsWith('Move')).value;s.dispatchEvent(new Event('change'))})()")
 await sleep(400)
 const t1=await ev("Number(document.getElementById('time-preview').value)")
 await sleep(240)
 const t2=await ev("Number(document.getElementById('time-preview').value)")
 assert(Math.abs(t1-t2)>.015,'Actual Scout timeline did not advance')
 await click('mode-edit');assert(await ev("document.getElementById('timeline').hidden&&!document.getElementById('editing-controls').hidden"),'Rig mode did not restore editor')
 await click('view-front');await sleep(200)
 // Search actual visible points using real hover input, then drag one.
 const b=await ev("(()=>{const r=document.querySelector('#view canvas').getBoundingClientRect();return {x:r.x,y:r.y,w:r.width,h:r.height}})()")
 let hit=null
 for(let y=b.y+b.h*.2;y<b.y+b.h*.8&&!hit;y+=12)for(let x=b.x+b.w*.18;x<b.x+b.w*.82&&!hit;x+=12){
  await mouse('mouseMoved',x,y)
  if(await ev("document.querySelector('#view canvas').style.cursor==='grab'"))hit=[x,y]
 }
 assert(hit,'No actual Scout point could be picked')
 await mouse('mousePressed',...hit,true)
 const before=await field()
 await mouse('mouseMoved',hit[0]+35,hit[1]+15,true);await mouse('mouseReleased',hit[0]+35,hit[1]+15)
 assert(difference(before,await field())>1,'Actual Scout point did not move')
 await click('undo');assert(difference(before,await field())<.002,'Scout undo mismatch')
 await click('mode-preview');assert(await ev("!document.getElementById('timeline').hidden"),'Animation mode unavailable after edit')
 assert(!errors.length,'Browser runtime errors: '+errors.join('; '))
 console.log('RS_BROWSER_SCOUT_OK actual_glb=true timeline=true rig_point_drag=true undo=true')
 console.log('RS_BROWSER_ACCEPTANCE_OK')
}finally{ws.close()}
