// Connect only to the loopback port of a new, isolated performance test app.
const fs=require('node:fs'),path=require('node:path');
const [port,count,action='init',phase='baseline']=process.argv.slice(2);
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{
 let page;for(let i=0;i<600;i++){try{page=(await(await fetch(`http://127.0.0.1:${port}/json/list`)).json()).find(p=>p.url==='bird://app/index.html?desktop=1');if(page)break}catch{}await sleep(100)}if(!page)throw Error('Owned renderer not ready');
 const ws=new WebSocket(page.webSocketDebuggerUrl);await new Promise((resolve,reject)=>{ws.onopen=resolve;ws.onerror=reject});let id=0;
 const evaluate=expression=>new Promise((resolve,reject)=>{const key=++id;const listener=event=>{const result=JSON.parse(event.data);if(result.id!==key)return;ws.removeEventListener('message',listener);if(result.error||result.result?.exceptionDetails)reject(Error(JSON.stringify(result)));else resolve(result.result.result?.value)};ws.addEventListener('message',listener);ws.send(JSON.stringify({id:key,method:'Runtime.evaluate',params:{expression,returnByValue:true,awaitPromise:true}}))});
 try{
  for(let i=0;i<150;i++){if(await evaluate(`(()=>{if(!document.querySelector('.bird-canvas')||document.querySelector('.loading'))return false;const root=document.getElementById('root'),key=Object.keys(root).find(k=>k.startsWith('__reactContainer$')),q=[root[key]?.stateNode?.current||root[key]];while(q.length){const f=q.shift();if(!f)continue;for(let h=f.memoizedState;h&&typeof h==='object';h=h.next){if(h.memoizedState?.tick)window.__memoryEngine=h.memoizedState;if(h.memoizedState?.drawBird)window.__memoryRenderer=h.memoizedState}q.push(f.child,f.sibling)}return !!window.__memoryEngine})()`))break;await sleep(100)}
  if(action==='init')await evaluate(`(()=>{const e=window.__memoryEngine;e.setSettings({muted:true,activity:${Number(count)===2?.6:1},autoTreasure:true});const species=['crow','heron','gull','dove','crow','dove'];while(e.birds.length<${Number(count)})e.addBird(species[e.birds.length]);return true})()`);
  if(action==='init')for(let i=0;i<200;i++){if(await evaluate('!window.__memoryRenderer?.resourceStats?.().pending'))break;await sleep(25)}
  if(action==='tour'){
   // Repeatedly allocate and release the game's own screenshot and preview UI.
   for(let i=0;i<20;i++){await evaluate(`document.querySelector('.desktop-toggle')?.click()`);await sleep(100);await evaluate(`(()=>{const buttons=[...document.querySelectorAll('button')],b=buttons.find(b=>b.textContent.trim()==='拍张照'||b.getAttribute('aria-label')==='拍张照');if(!b)throw Error('Snapshot entry missing');b.click()})()`);await sleep(100);await evaluate(`[...document.querySelectorAll('button')].find(b=>b.textContent.trim()==='取消')?.click()`);await sleep(100)}
   for(let i=0;i<20;i++){await evaluate(`document.querySelector('.desktop-toggle')?.click()`);await sleep(100);await evaluate(`[...document.querySelectorAll('button')].find(b=>b.getAttribute('aria-label')==='宝贝箱')?.click()`);await sleep(100);await evaluate(`[...document.querySelectorAll('button')].find(b=>b.getAttribute('aria-label')==='关闭')?.click()`);await sleep(100)}
  }
  const state=await evaluate(`({birds:window.__memoryEngine.birds.length,canvas:[document.querySelector('.bird-canvas').width,document.querySelector('.bird-canvas').height],dpr:devicePixelRatio,paused:window.__memoryEngine.paused,heap:performance.memory?{used:performance.memory.usedJSHeapSize,total:performance.memory.totalJSHeapSize,limit:performance.memory.jsHeapSizeLimit}:null,resources:window.__memoryRenderer?.resourceStats?.()||null})`);fs.writeFileSync(path.resolve(__dirname,`../output/qa/memory-${phase}-${count}-${action}-state.json`),JSON.stringify(state,null,2));console.log(JSON.stringify(state));
 }finally{ws.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
