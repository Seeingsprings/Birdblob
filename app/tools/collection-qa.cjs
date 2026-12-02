// Owned, memory-only UI integration. Never attaches to an existing browser.
const {app,BrowserWindow}=require('electron');
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
app.disableHardwareAcceleration();
const out=path.resolve(__dirname,'../../output/qa'),sleep=ms=>new Promise(r=>setTimeout(r,ms));
app.whenReady().then(async()=>{
 const root=path.resolve(__dirname,'../dist'),server=require('node:http').createServer((req,res)=>{
  const url=new URL(req.url,'http://localhost'),file=path.resolve(root,'.'+(url.pathname==='/'?'/index.html':decodeURIComponent(url.pathname)));
  if(!file.startsWith(root+path.sep)){res.writeHead(403).end();return}
  res.setHeader('Content-Type',({'.js':'text/javascript','.css':'text/css','.json':'application/json','.png':'image/png','.html':'text/html','.wav':'audio/wav'})[path.extname(file)]||'application/octet-stream');
  const stream=fs.createReadStream(file);stream.on('error',()=>res.writeHead(404).end());stream.pipe(res);
 });await new Promise(r=>server.listen(0,'127.0.0.1',r));
 const win=new BrowserWindow({title:'Bird.exe collection QA',width:1120,height:1000,show:false,webPreferences:{partition:'collection-qa-'+Date.now(),sandbox:true,contextIsolation:true,nodeIntegration:false,backgroundThrottling:false,offscreen:true}});
 const run=code=>win.webContents.executeJavaScript(code,true),click=async text=>{assert.ok(await run(`(()=>{const b=[...document.querySelectorAll('button')].find(b=>b.textContent.trim()===${JSON.stringify(text)}||b.getAttribute('aria-label')===${JSON.stringify(text)});if(!b)return false;b.click();return true})()`),text);await sleep(100)};
 const ready=async()=>{for(let i=0;i<160;i++){if(await run("!!document.querySelector('.bird-canvas')&&!document.querySelector('.loading')"))return;await sleep(50)}throw Error('Assets not ready: '+await run('document.body.innerText'))};
 const snap=async name=>fs.writeFileSync(path.join(out,name+'.png'),(await win.webContents.capturePage()).toPNG());
 const errors=[];win.webContents.on('render-process-gone',(_e,d)=>errors.push(d));
 win.webContents.on('console-message',event=>{if(event.level==='error')errors.push(event.message)});
 const bindEngine=()=>run(`(()=>{const root=document.getElementById('root'),key=Object.keys(root).find(k=>k.startsWith('__reactContainer$'));let f=root[key];const q=[f?.stateNode?.current||f];while(q.length){const n=q.shift();if(!n)continue;for(let h=n.memoizedState;h&&typeof h==='object';h=h.next)if(h.memoizedState?.birds&&h.memoizedState?.tick){window.__qaEngine=h.memoizedState;return true}q.push(n.child,n.sibling)}return false})()`);
 try{
  await win.loadURL('http://127.0.0.1:'+server.address().port+'/');await ready();
  assert.ok(await bindEngine());await run(`(()=>{const e=window.__qaEngine;e.collection=['coin','marble','cap','clip','key','button','crystal','star'].map((kind,i)=>({kind,count:i+1,discoveredAt:'2026-01-01T00:00:00.000Z'}));e.setSettings({muted:true,activity:0,autoTreasure:false});e.setPaused('qa',true)})()`);await sleep(100);
  const before=await run('JSON.stringify({save:window.__qaEngine.snapshot(),birds:window.__qaEngine.birds})');
  await click('宝贝箱');assert.equal(await run("document.querySelectorAll('.treasure-grid>.treasure').length"),16);await click('旧硬币');
  assert.ok(!await run("document.querySelector('.treasure-detail').textContent.includes('第一次发现')"));
  const hash=()=>run(`(()=>{const c=document.querySelector('.collection-preview canvas');return Array.from(c.getContext('2d').getImageData(0,0,c.width,c.height).data).reduce((s,v,i)=>(s+v*(i%97))%2147483647,0)})()`);
  const first=await hash();await sleep(650);assert.notEqual(await hash(),first,'presentation animates');
  assert.equal(await run('JSON.stringify({save:window.__qaEngine.snapshot(),birds:window.__qaEngine.birds})'),before,'preview is detached');await snap('collection-desktop');
  await click('小钥匙');await click('向前移动');assert.equal(await run("JSON.parse(localStorage.getItem('bird.exe.v2')).settings.collectionOrder[3]"),'key');
  await run(`document.querySelector('.treasure[aria-label="小钥匙"]').dispatchEvent(new KeyboardEvent('keydown',{bubbles:true,key:'ArrowRight',altKey:true}))`);await sleep(100);assert.equal(await run("JSON.parse(localStorage.getItem('bird.exe.v2')).settings.collectionOrder[4]"),'key');
  await run(`(()=>{const from=document.querySelector('.treasure[aria-label="星星碎片"]'),to=document.querySelector('.treasure[aria-label="旧硬币"]'),dt=new DataTransfer();from.dispatchEvent(new DragEvent('dragstart',{bubbles:true,dataTransfer:dt}));to.dispatchEvent(new DragEvent('drop',{bubbles:true,dataTransfer:dt}))})()`);await sleep(100);
  assert.equal(await run("JSON.parse(localStorage.getItem('bird.exe.v2')).settings.collectionOrder[0]"),'star');
  const stored=await run("JSON.parse(localStorage.getItem('bird.exe.v2')).collection");assert.deepEqual(stored.map(t=>t.count),[1,2,3,4,5,6,7,8]);assert.ok(stored.every(t=>t.discoveredAt==='2026-01-01T00:00:00.000Z'));
  await click('关闭');win.reload();await sleep(350);await ready();await click('宝贝箱');assert.equal(await run("document.querySelector('.treasure-grid>.treasure').getAttribute('aria-label')"),'星星碎片');await click('关闭');
  win.setContentSize(390,844);await sleep(200);await click('偏好设置');await click('大字');await run("(()=>{const e=document.querySelector('#language');e.value='en';e.dispatchEvent(new Event('change',{bubbles:true}))})()");await sleep(100);await click('Close');await click('Treasure box');await click('Little key');
  assert.ok(await run("document.querySelector('.treasure-detail').textContent.includes('only birds know')"));assert.ok(await run('document.documentElement.scrollWidth<=innerWidth'));await snap('collection-mobile-en');await click('Close');
  await click('Preferences');await run("(()=>{const e=document.querySelector('#language');e.value='zh-TW';e.dispatchEvent(new Event('change',{bubbles:true}))})()");await sleep(100);await click('關閉');await click('寶貝箱');await click('小鑰匙');assert.ok(await run("document.querySelector('.treasure-detail').textContent.includes('一扇鳥知道的門')"));await click('關閉');
  assert.ok(await bindEngine());await run(`(()=>{const e=window.__qaEngine;for(const b of [...e.birds])if(b.species==='crow')e.removeBird(b.id);e.collection=e.collection.filter(t=>t.kind==='coin');e.setSettings({})})()`);win.reload();await sleep(350);await ready();await click('寶貝箱');assert.equal(await run("document.querySelectorAll('.treasure.found').length"),1);assert.ok(await run("document.querySelector('.collection-preview button').disabled"));await snap('collection-no-crow');
  assert.equal(errors.length,0);fs.writeFileSync(path.join(out,'collection-results.json'),JSON.stringify({passed:true,isolatedProfile:true,checks:['16 slots','animated detached preview','no live state or rewards changed','button sorting','keyboard sorting','HTML drag sorting','reload persistence','historic counts and dates preserved in the saved data','discovery dates hidden','large mobile English','Traditional Chinese description','unknown placeholders','no-crow preview disabled'],errors},null,2));console.log('Collection UI integration passed.');
 }finally{win.destroy();server.close();app.quit()}
}).catch(e=>{console.error(e);app.exit(1)});
