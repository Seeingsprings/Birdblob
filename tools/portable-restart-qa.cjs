// Only attach to the loopback port of the disposable portable smoke test.
const assert=require('node:assert/strict'),fs=require('node:fs');
const [port,resultFile]=process.argv.slice(2),base='http://127.0.0.1:'+port;
const delay=ms=>new Promise(r=>setTimeout(r,ms));
async function waitFor(check){
 for(let i=0;i<160;i++){try{const value=await check();if(value)return value}catch{}await delay(250)}
 throw Error('Timed out waiting for the isolated Birdblob app');
}
async function connect(url){
 const ws=new WebSocket(url);let id=0;
 await new Promise((resolve,reject)=>{ws.onopen=resolve;ws.onerror=reject});
 const call=(method,params={})=>new Promise((resolve,reject)=>{
  const key=++id,timer=setTimeout(()=>finish(Error(method+' timed out')),3500);
  const listener=e=>{const r=JSON.parse(e.data);if(r.id===key)finish(r.error||r.result?.exceptionDetails?Error(JSON.stringify(r)):null,r.result)};
  function finish(error,result){clearTimeout(timer);ws.removeEventListener('message',listener);if(error)reject(error);else resolve(result)}
  ws.addEventListener('message',listener);ws.send(JSON.stringify({id:key,method,params}));
 });
 return {call,close:()=>ws.close(),async run(expression){return (await call('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true})).result.value}};
}
async function getApp(old){
 return waitFor(async()=>{
  const v=await(await fetch(base+'/json/version')).json();
  if(v.webSocketDebuggerUrl===old?.browser)return;
  const p=(await(await fetch(base+'/json/list')).json()).find(x=>x.url==='bird://app/index.html?desktop=1');
  if(!p||p.id===old?.page)return;
  const c=await connect(p.webSocketDebuggerUrl);
  try{
   const ready=await c.run(`(()=>{const root=document.getElementById('root');if(!root||document.querySelector('.loading'))return false;const k=Object.keys(root).find(k=>k.startsWith('__reactContainer$')),q=[root[k]?.stateNode?.current||root[k]];while(q.length){const f=q.shift();if(!f)continue;for(let h=f.memoizedState;h&&typeof h==='object';h=h.next){if(h.memoizedState?.tick)window.__e=h.memoizedState;if(h.memoizedState?.drawBird)window.__r=h.memoizedState}q.push(f.child,f.sibling)}return !!window.__e&&!!document.querySelector('.bird-canvas')})()`);
   if(!ready){c.close();return}
   const b=await connect(v.webSocketDebuggerUrl);
   try{return {browser:v.webSocketDebuggerUrl,page:p.id,pid:(await b.call('SystemInfo.getProcessInfo')).processInfo.find(p=>p.type==='browser')?.id,c}}
   finally{b.close()}
  }catch(e){c.close();throw e}
 });
}
const snapshot="JSON.stringify(JSON.parse(localStorage.getItem('bird.exe.v2')))";
const restart="setTimeout(()=>{window.birdDesktop.restart();window.birdDesktop.restart();window.birdDesktop.restart()},75);true";
const exited=pid=>{try{process.kill(pid,0);return false}catch(e){if(e.code==='ESRCH')return true;throw e}};
(async()=>{
 let app=await getApp();const runs=[];
 try{
  await app.c.run("window.__e.setSettings({nicknames:{...window.__e.settings.nicknames,crow:'Restart QA'},activity:0,autoTreasure:false,muted:true});window.__e.setRoaming(window.__e.birds[0].id,'nearby');true");
  for(const scenario of ['preferences','hidden','empty']){
   let request=restart;
   if(scenario==='preferences'){
    await app.c.run(`(()=>{const o=document.querySelector('.bird-canvas'),r=o.getBoundingClientRect(),p=window.__r.rects(window.__e.birds[0],window.__e.scale).find(p=>p.width>=6);o.dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,button:2,clientX:r.left+p.x+2,clientY:r.top+p.y+1}));return true})()`);
    await waitFor(()=>app.c.run("!!document.querySelector('.context-more')"));
    await app.c.run("[...document.querySelectorAll('.context-more button')].find(b=>b.textContent.trim()==='偏好设置').click()");
    await waitFor(()=>app.c.run("!!document.querySelector('.modal-settings')"));
    request="setTimeout(()=>{const b=[...document.querySelectorAll('button')].find(b=>b.textContent.trim()==='重启 Birdblob');b.click();b.click()},75);true";
   }
   if(scenario==='hidden'){await app.c.run('window.birdDesktop.hide();true');await waitFor(()=>app.c.run("!!document.querySelector('.rest-screen')"))}
   if(scenario==='empty'){
    await app.c.run("window.__e.birds.map(b=>b.id).forEach(id=>window.__e.removeBird(id));true");
    await waitFor(()=>app.c.run("!document.querySelector('.desktop-sprite')"));
   }
   const saved=await app.c.run(snapshot),old=app;
   await old.c.run(request);old.c.close();app=await getApp(old);
   assert.ok(old.pid&&app.pid&&old.pid!==app.pid,'new Windows app process');
   await waitFor(()=>exited(old.pid));
   assert.equal(await app.c.run(snapshot),saved,'bird IDs, saved positions, settings and collection survived');
   runs.push({scenario,old:old.pid,new:app.pid,savePreserved:true});
  }
  fs.writeFileSync(resultFile,JSON.stringify({passed:true,runs},null,2));console.log('Portable restart, hidden and empty cases passed');
 }finally{
  await app.c.run("setTimeout(()=>window.birdDesktop.quit(),50);true").catch(()=>{});app.c.close();
 }
})().catch(e=>{console.error(e);process.exitCode=1});
