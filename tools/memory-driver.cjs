// Connect only to the loopback port of a new, isolated performance test app.
const fs=require('node:fs'),path=require('node:path');
const [port,count,action='init',phase='baseline']=process.argv.slice(2);
if(!/^\d+$/.test(port)||Number(port)<1||Number(port)>65535||!['0','2','4','6'].includes(count)||!/^[\w-]+$/.test(phase))throw Error('Invalid isolated memory QA arguments');
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{
 let page;for(let i=0;i<600;i++){try{page=(await(await fetch(`http://127.0.0.1:${port}/json/list`)).json()).find(p=>p.url==='bird://app/index.html?desktop=1');if(page)break}catch{}await sleep(100)}if(!page)throw Error('Owned renderer not ready');
 const endpoint=new URL(page.webSocketDebuggerUrl);
 if(endpoint.protocol!=='ws:'||endpoint.hostname!=='127.0.0.1'||endpoint.port!==port||!endpoint.pathname.startsWith('/devtools/page/'))throw Error('Unexpected debugger endpoint');
 const ws=new WebSocket(endpoint);await new Promise((resolve,reject)=>{ws.onopen=resolve;ws.onerror=reject});let id=0;
 const evaluate=expression=>new Promise((resolve,reject)=>{const key=++id;const listener=event=>{const result=JSON.parse(event.data);if(result.id!==key)return;ws.removeEventListener('message',listener);if(result.error||result.result?.exceptionDetails)reject(Error(JSON.stringify(result)));else resolve(result.result.result?.value)};ws.addEventListener('message',listener);ws.send(JSON.stringify({id:key,method:'Runtime.evaluate',params:{expression,returnByValue:true,awaitPromise:true}}))});
 try{
  for(let i=0;i<150;i++){if(await evaluate(`(()=>{if(!document.querySelector('.bird-canvas')||document.querySelector('.loading'))return false;const root=document.getElementById('root'),key=Object.keys(root).find(k=>k.startsWith('__reactContainer$')),q=[root[key]?.stateNode?.current||root[key]];while(q.length){const f=q.shift();if(!f)continue;for(let h=f.memoizedState;h&&typeof h==='object';h=h.next){if(h.memoizedState?.tick)window.__memoryEngine=h.memoizedState;if(h.memoizedState?.drawBird)window.__memoryRenderer=h.memoizedState}q.push(f.child,f.sibling)}return !!window.__memoryEngine})()`))break;await sleep(100)}
  if(action==='init')await evaluate(`(()=>{const e=window.__memoryEngine;e.setSettings({muted:true,activity:${Number(count)===2?.6:1},autoTreasure:true});const species=['crow','heron','gull','dove','crow','dove'];for(const b of e.birds.slice(${Number(count)}))e.removeBird(b.id);while(e.birds.length<${Number(count)})e.addBird(species[e.birds.length]);return true})()`);
  if(action==='init')for(let i=0;i<200;i++){if(await evaluate('!window.__memoryRenderer?.resourceStats?.().pending'))break;await sleep(25)}
  const wait=async expression=>{for(let i=0;i<60;i++){if(await evaluate(expression))return;await sleep(50)}throw Error('Timed out waiting for '+expression)};
  if(action==='tour'||action==='tour-hide'){
   const open=async label=>{
    await evaluate(`(()=>{const legacy=document.querySelector('.desktop-toggle');if(legacy){legacy.click();return}const e=window.__memoryEngine,r=window.__memoryRenderer,c=document.querySelector('.bird-canvas'),o=c.getBoundingClientRect();const p=e.birds.flatMap(b=>r.rects(b,e.scale)).map(s=>({x:s.x+s.width/2,y:s.y+s.height/2})).find(s=>s.x>=0&&s.x<o.width&&s.y>=0&&s.y<o.height&&r.hit(e,s.x,s.y));if(!p)throw Error('Owned bird outline unavailable');c.dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,button:2,clientX:o.left+p.x,clientY:o.top+p.y}))})()`);
    await wait(`(()=>{const details=document.querySelector('.context-more');if(details)details.open=true;const b=[...document.querySelectorAll('.context-menu button,.toolbar button')].find(b=>b.textContent.trim()===${JSON.stringify(label)}||b.getAttribute('aria-label')===${JSON.stringify(label)});if(!b)return false;b.click();return true})()`);
   };
   // The same common operations on the old and new builds. Do not compare
   // the removed photo path with a different new-build workload.
   const birdhouse=await evaluate("document.querySelector('.desktop-scene')?'鸟舍':'小鸟们'");
   for(const [label,selector] of [[birdhouse,'.modal-birds'],['宝贝箱','.modal-collection']])for(let i=0;i<10;i++){
    await open(label);await wait('!!document.querySelector('+JSON.stringify(selector)+')');await sleep(150);
    await evaluate("[...document.querySelectorAll('.modal button')].find(b=>b.getAttribute('aria-label')==='关闭')?.click()");
    await wait('!document.querySelector('+JSON.stringify(selector)+')');await sleep(100);
   }
   if(action==='tour-hide'){
    await evaluate('window.birdDesktop.hide()');
    await wait('window.__memoryEngine.paused && !document.querySelector(".desktop-scene canvas")');
   }
  }
  if(action==='restore'){
   await wait('!!document.querySelector(".modal-birds")');
   await evaluate(`[...document.querySelectorAll('.modal button')].find(b=>b.getAttribute('aria-label')==='关闭')?.click()`);
   await wait('!window.__memoryEngine.paused && !document.querySelector(".modal-birds") && !!document.querySelector(".desktop-scene canvas")');
  }
  const state=await evaluate(`({birds:window.__memoryEngine.birds.length,species:window.__memoryEngine.birds.map(b=>b.species),viewport:[innerWidth,innerHeight],canvas:[document.querySelector('.bird-canvas')?.width??0,document.querySelector('.bird-canvas')?.height??0],dpr:devicePixelRatio,localCanvases:[...document.querySelectorAll('.desktop-scene canvas')].reduce((n,c)=>n+c.width*c.height*4,0),paused:window.__memoryEngine.paused,heap:performance.memory?{used:performance.memory.usedJSHeapSize,total:performance.memory.totalJSHeapSize,limit:performance.memory.jsHeapSizeLimit}:null,resources:window.__memoryRenderer?.resourceStats?.()||null})`);
  if(state.birds!==Number(count)||action==='inspect'&&(state.resources?.pending||Number(count)>0&&state.paused))throw Error('Unexpected isolated scene: '+JSON.stringify(state));
  fs.writeFileSync(path.resolve(__dirname,`../output/qa/memory-${phase}-${count}-${action}-state.json`),JSON.stringify(state,null,2));console.log(JSON.stringify(state));
 }finally{ws.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
