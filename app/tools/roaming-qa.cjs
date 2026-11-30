// Owned, memory-only UI integration. Never attaches to an existing browser.
const {app,BrowserWindow}=require('electron');
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
app.disableHardwareAcceleration();
const out=path.resolve(__dirname,'../../output/qa'),sleep=ms=>new Promise(r=>setTimeout(r,ms));
app.whenReady().then(async()=>{
 fs.mkdirSync(out,{recursive:true});fs.writeFileSync(path.join(out,'roaming-results.json'),JSON.stringify({passed:false,status:'running'}));
 const root=path.resolve(__dirname,'../dist'),server=require('node:http').createServer((req,res)=>{
  const url=new URL(req.url,'http://localhost'),file=path.resolve(root,'.'+(url.pathname==='/'?'/index.html':decodeURIComponent(url.pathname)));
  if(!file.startsWith(root+path.sep)){res.writeHead(403).end();return}
  res.setHeader('Content-Type',({'.js':'text/javascript','.css':'text/css','.json':'application/json','.png':'image/png','.html':'text/html','.wav':'audio/wav'})[path.extname(file)]||'application/octet-stream');
  const stream=fs.createReadStream(file);stream.on('error',()=>res.writeHead(404).end());stream.pipe(res);
 });await new Promise(r=>server.listen(0,'127.0.0.1',r));
 const win=new BrowserWindow({show:false,title:'Bird.exe roaming QA',width:1120,height:1000,alwaysOnTop:true,webPreferences:{partition:'roaming-qa-'+Date.now(),sandbox:true,contextIsolation:true,nodeIntegration:false,backgroundThrottling:false,offscreen:true}});
 const run=code=>win.webContents.executeJavaScript(code,true),click=async text=>{assert.ok(await run(`(()=>{const b=[...document.querySelectorAll('button')].find(b=>b.textContent.trim()===${JSON.stringify(text)}||b.getAttribute('aria-label')===${JSON.stringify(text)});if(!b)return false;b.click();return true})()`),text);await sleep(100)};
 const ready=async()=>{for(let i=0;i<160;i++){if(await run("!!document.querySelector('.bird-canvas')&&!document.querySelector('.loading')"))return;await sleep(50)}throw Error('Assets not ready: '+await run('document.body.innerText'))};
 const snap=async name=>fs.writeFileSync(path.join(out,name+'.png'),(await win.webContents.capturePage()).toPNG());
 const errors=[];win.webContents.on('render-process-gone',(_e,d)=>errors.push(d));
 win.webContents.on('console-message',(_e,details)=>{if(details.level==='error')console.error('Renderer:',details.message)});
 const bindEngine=()=>run(`(()=>{const root=document.getElementById('root'),key=Object.keys(root).find(k=>k.startsWith('__reactContainer$'));let f=root[key];const q=[f?.stateNode?.current||f];while(q.length){const n=q.shift();if(!n)continue;for(let h=n.memoizedState;h&&typeof h==='object';h=h.next)if(h.memoizedState?.birds&&h.memoizedState?.tick){window.__qaEngine=h.memoizedState;return true}q.push(n.child,n.sibling)}return false})()`);
 try{
  await win.loadURL('http://127.0.0.1:'+server.address().port+'/');await ready();assert.ok(await bindEngine());
  await run("window.__qaEngine.setSettings({activity:0,autoTreasure:false,muted:true});window.__qaEngine.setPaused('qa',true)");await click('鸟舍');
  assert.equal(await run("document.querySelectorAll('.roaming-control select').length"),2);
  await run("(()=>{const c=document.querySelector('.roaming-control select');c.value='desktop';c.dispatchEvent(new Event('change',{bubbles:true}))})()");await sleep(100);
  assert.deepEqual(await run("window.__qaEngine.birds.map(b=>b.roaming)"),['desktop','bottom']);await click('关闭');
  await run("(()=>{const e=window.__qaEngine,b=e.birds[0];e.drag(b.id,e.width*.4,300);e.release(b.id);e.setPaused('qa',false);for(let i=0;i<90;i++)e.tick(1/60);e.setPaused('qa',true)})()");await sleep(100);
  const perch=await run("window.__qaEngine.snapshot().profiles[0].perch");assert.ok(perch.y<1);
  await click('喂一点');assert.equal(await run("document.querySelector('.food-choice strong').textContent"),'坚果');await run("document.querySelector('.food-choice').click()");await sleep(100);assert.ok(await run("(()=>{const e=window.__qaEngine;return e.items[0].y===e.birds[0].surfaceY&&e.items[0].y<e.ground})()"));
  await run("(()=>{const e=window.__qaEngine;e.setPaused('qa',false);for(let i=0;i<600;i++)e.tick(1/60);e.setPaused('qa',true)})()");assert.equal(await run('window.__qaEngine.items.length'),0);
  const saved=await run("window.__qaEngine.snapshot().profiles[0].perch");win.reload();await sleep(300);await ready();assert.ok(await bindEngine());
  assert.equal(await run("window.__qaEngine.birds[0].roaming"),'desktop');const restored=await run("window.__qaEngine.snapshot().profiles[0].perch");assert.ok(Math.abs(saved.y-restored.y)<.01);
  await run("window.__qaEngine.setPaused('qa',true);window.__qaEngine.setSettings({language:'en'})");await click('Birdhouse');assert.ok(await run("document.querySelector('.roaming-control').textContent.includes('Whole desktop')"));await snap('roaming-controls');await click('Close');
  await click('Preferences');const beforePreview=await run('JSON.stringify({birds:window.__qaEngine.birds,collection:window.__qaEngine.collection})');
  await run("(()=>{const inputs=document.querySelectorAll('.fall-controls input'),set=Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set;for(const [i,v]of [[0,20],[1,80]]){set.call(inputs[i],v);inputs[i].dispatchEvent(new Event('input',{bubbles:true}))}})()");await sleep(100);assert.deepEqual(await run('[window.__qaEngine.settings.fallStrength,window.__qaEngine.settings.fallBounce]'),[.2,.8]);
  await click('Try a drop');const hash=()=>run("(()=>{const c=document.querySelector('.fall-preview canvas');return Array.from(c.getContext('2d').getImageData(0,0,c.width,c.height).data).reduce((s,v,i)=>(s+v*(i%97))%2147483647,0)})()");const first=await hash();await sleep(700);assert.notEqual(await hash(),first);assert.equal(await run('JSON.stringify({birds:window.__qaEngine.birds,collection:window.__qaEngine.collection})'),beforePreview);await snap('drop-preview');await click('Reset drop settings');assert.deepEqual(await run('[window.__qaEngine.settings.fallStrength,window.__qaEngine.settings.fallBounce]'),[.5,.15]);await click('Close');
  // A random upward endpoint can clamp to the top edge and legally have zero
  // arc height. This altitude check needs a horizontal target with headroom.
  await run("(()=>{const e=window.__qaEngine,b=e.birds[0];e.random=()=>.5;e.setPaused('qa',false);e.drag(b.id,e.width/2,e.ground);e.release(b.id);for(let i=0;i<90&&b.state==='land';i++)e.tick(1/120);e.command(b.id,'hop');for(let i=0;i<144&&(b.state!=='hop'||b.altitude<=2);i++)e.tick(1/120);e.setPaused('qa',true)})()");assert.ok(await run('window.__qaEngine.birds[0].state===\'hop\'&&window.__qaEngine.birds[0].altitude>0'));await snap('actual-hop');
  fs.writeFileSync(path.join(out,'roaming-results.json'),JSON.stringify({passed:true,isolatedProfile:true,checks:['per-bird mode control','other birds unchanged','free landing','nearby food placement and pickup','reload mode/perch persistence','English controls','both drop sliders','detached animated drop preview','reset drop defaults','real engine hop altitude']},null,2));console.log('Roaming UI integration passed.');
 }finally{win.destroy();server.close();app.quit()}
}).catch(e=>{console.error(e);app.exit(1)});
