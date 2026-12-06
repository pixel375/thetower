import {validateTemplate} from './template_core.js'
const KEY='tower-skeleton-library.v1',MAX=32,LIMIT=1024*1024
export function loadTemplates(storage){
 const raw=storage.getItem(KEY);if(!raw)return []
 if(raw.length>LIMIT)throw Error('Saved rig library exceeds storage limit.')
 const list=JSON.parse(raw)
 if(!Array.isArray(list)||list.length>MAX)throw Error('Invalid saved rig library.')
 const checked=list.map(validateTemplate)
 if(new Set(checked.map(t=>t.name)).size!==checked.length)throw Error('Duplicate saved rig name.')
 return checked
}
export function saveTemplate(storage,template,replace=false){
 const t=validateTemplate(template),list=loadTemplates(storage),i=list.findIndex(x=>x.name===t.name)
 if(!t.joints.length)throw Error('Add joints before saving a reusable rig.')
 if(i>=0&&!replace)throw Error('That rig name already exists.')
 if(i>=0)list[i]=t;else{if(list.length>=MAX)throw Error('Rig library is full. Remove an unused rig.');list.push(t)}
 const raw=JSON.stringify(list);if(raw.length>LIMIT)throw Error('Saved rig library exceeds storage limit.')
 storage.setItem(KEY,raw);return list
}
export function removeTemplate(storage,name){
 const list=loadTemplates(storage).filter(x=>x.name!==name);storage.setItem(KEY,JSON.stringify(list));return list
}
