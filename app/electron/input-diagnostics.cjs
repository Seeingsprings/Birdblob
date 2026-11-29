const fs=require('node:fs'),path=require('node:path');
const kinds=new Set(['pointerdown','pointermove','pointerup','pointercancel','lostpointercapture','gotpointercapture','blur','focus','contextmenu','begin','move','finish','cancel']);
function inputDiagnostics(enabled,directory){
  let bytes=0;const file=path.join(directory,'input-diagnostics.jsonl');
  const record=(kind,data={})=>{
    if(!enabled||bytes>2*1024*1024)return;
    const line=JSON.stringify({at:Date.now(),kind,...data})+'\n';
    try{fs.mkdirSync(directory,{recursive:true});fs.appendFileSync(file,line);bytes+=Buffer.byteLength(line)}catch{/* Optional diagnostics must never break desktop input. */}
  };
  return {enabled,file,record,renderer(raw){
    if(!enabled||!raw||!kinds.has(raw.type))return;
    if(raw.type==='pointermove'&&!raw.buttons)return;
    const data={};for(const key of ['x','y','button','buttons','pointerId','hitX','hitY'])if(typeof raw[key]==='number'&&Number.isFinite(raw[key]))data[key]=raw[key];
    for(const key of ['id','target','reason'])if(typeof raw[key]==='string')data[key]=raw[key].slice(0,80);
    for(const key of ['captured','active'])if(typeof raw[key]==='boolean')data[key]=raw[key];
    record('renderer:'+raw.type,data);
  }};
}
module.exports={inputDiagnostics};
