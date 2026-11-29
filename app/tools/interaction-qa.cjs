// Owned isolated renderer only. Covers both serving modes and the final ASAR.
const {app,BrowserWindow}=require('electron'),fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
app.disableHardwareAcceleration();const sleep=ms=>new Promise(r=>setTimeout(r,ms));
const packaged=process.argv.includes('--packaged'),offline=!!process.env.BIRD_QA_URL?.startsWith('file:'),suffix=packaged?'-packaged':offline?'-offline':'';
const out=path.resolve(__dirname,'../../output/qa');
app.whenReady().then(async()=>{
 const root=path.resolve(__dirname,packaged?'../release/win-unpacked/resources/app.asar/dist':'../dist');
 const server=require('node:http').createServer((req,res)=>{const url=new URL(req.url,'http://localhost'),file=path.resolve(root,'.'+(url.pathname==='/'?'/index.html':decodeURIComponent(url.pathname)));if(!file.startsWith(root+path.sep)){res.writeHead(403).end();return}res.setHeader('Content-Type',({'.js':'text/javascript','.css':'text/css','.json':'application/json','.png':'image/png','.wav':'audio/wav','.html':'text/html'})[path.extname(file)]||'application/octet-stream');const s=fs.createReadStream(file);s.on('error',()=>res.writeHead(404).end());s.pipe(res)});await new Promise(r=>server.listen(0,'127.0.0.1',r));
 const win=new BrowserWindow({show:false,title:'Bird.exe interaction QA',width:1280,height:1000,webPreferences:{partition:'interactions-'+Date.now(),sandbox:true,contextIsolation:true,nodeIntegration:false,backgroundThrottling:false,offscreen:true}}),run=c=>win.webContents.executeJavaScript(c,true),errors=[];
 win.webContents.on('render-process-gone',(_e,d)=>errors.push(d));win.webContents.on('console-message',e=>{if(e.level==='error')errors.push(e.message)});
 const click=async(text,scope='document')=>{assert.ok(await run(`(()=>{const b=[...${scope}.querySelectorAll('button')].find(b=>b.textContent.trim()===${JSON.stringify(text)}||b.getAttribute('aria-label')===${JSON.stringify(text)});if(!b)return false;b.click();return true})()`),text);await sleep(100)};
 const context=async species=>{assert.ok(await run(`(()=>{const e=window.__e,b=e.birds.find(b=>b.species===${JSON.stringify(species)}),c=document.querySelector('.bird-canvas'),r=c.getBoundingClientRect(),p=window.__r.rects(b,e.scale).filter(p=>p.width>12).sort((a,b)=>b.width-a.width)[0];c.dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,button:2,clientX:r.left+p.x+p.width/2,clientY:r.top+p.y}));return true})()`));await sleep(110)};
 try{
  fs.mkdirSync(out,{recursive:true});fs.writeFileSync(path.join(out,'interactions'+suffix+'-results.json'),JSON.stringify({passed:false}));
  await win.loadURL(process.env.BIRD_QA_URL||'http://127.0.0.1:'+server.address().port);
  for(let i=0;i<150;i++){if(await run("!!document.querySelector('.bird-canvas')&&!document.querySelector('.loading')"))break;await sleep(50)}
  assert.ok(await run(`(()=>{const r=document.getElementById('root'),k=Object.keys(r).find(k=>k.startsWith('__reactContainer$')),q=[r[k]?.stateNode?.current||r[k]];while(q.length){const f=q.shift();if(!f)continue;for(let h=f.memoizedState;h&&typeof h==='object';h=h.next){if(h.memoizedState?.tick)window.__e=h.memoizedState;if(h.memoizedState?.drawBird)window.__r=h.memoizedState}q.push(f.child,f.sibling)}return !!window.__e&&!!window.__r})()`));
  await run("(()=>{const e=window.__e;e.setPaused('qa',true);e.setSettings({needsEnabled:true,muted:true,activity:0,autoTreasure:false,scale:2});e.addBird('gull');e.addBird('dove');e.birds.forEach((b,i)=>{b.x=e.width*(i+1)/5});window.__r.draw(document.querySelector('.bird-canvas'),e)})()");
  const expected={crow:['放亮晶晶',4],heron:['伸长脖子',2],gull:['放薯条',3],dove:['咕咕回应',1]},specials=Object.values(expected).map(v=>v[0]);
  for(const [species,[special,count]]of Object.entries(expected)){
   await context(species);assert.equal(await run("document.querySelectorAll('.context-status meter').length"),4);
   assert.deepEqual(await run(`([...document.querySelectorAll('.context-actions button')].map(b=>b.textContent.trim()).filter(t=>${JSON.stringify(specials)}.includes(t)))`),[special]);
   assert.ok(await run("!!document.querySelector('.context-actions .roaming-control select')"));
   await click('喂一点',"document.querySelector('.context-menu')");assert.equal(await run("document.querySelectorAll('.food-choice').length"),count);
   await run("document.querySelector('.food-choice').click()");await sleep(120);
   assert.ok(await run(`(()=>{const e=window.__e,b=e.birds.find(b=>b.species===${JSON.stringify(species)});return e.birds.length===4&&e.items.some(i=>i.y===b.surfaceY&&Math.abs(i.x-b.x)<100)})()`));
   await run("window.__e.birds.forEach(b=>window.__e.setRoaming(b.id,b.roaming));window.__e.items=[]");
  }
  for(const crowWins of [false,true]){
   const result=await run(`(()=>{const e=window.__e;e.random=()=>.99;e.birds.forEach(b=>e.setRoaming(b.id,'bottom'));const g=e.birds.find(b=>b.species==='gull'),c=e.birds.find(b=>b.species==='crow');g.x=e.width*.4;c.x=g.x+160;e.spawn('food','fries',g.x+${crowWins?155:5});e.setPaused('qa',false);for(let i=0;i<130;i++)e.tick(.01);e.setPaused('qa',true);window.__r.draw(document.querySelector('.bird-canvas'),e);return {g:g.speech?.key,c:c.speech?.key}})()`);
   assert.deepEqual(result,crowWins?{g:'fries_lost',c:'fries_pickup'}:{g:'fries_pickup',c:'fries_lost'});
   await sleep(180);fs.writeFileSync(path.join(out,'fries-victory-'+(crowWins?'crow':'gull')+suffix+'.png'),(await win.webContents.capturePage()).toPNG());
   await run("(()=>{const e=window.__e;e.setPaused('qa',false);for(let i=0;i<600;i++)e.tick(.01);e.setPaused('qa',true)})()");assert.equal(await run('window.__e.items.length'),0);
  }
  await run("(()=>{const e=window.__e;e.now=()=>new Date(2026,10,27,14);e.birds.forEach(b=>e.setRoaming(b.id,b.roaming));e.setSettings({autoCalls:false});window.__cooDurations=[];const old=AudioContext.prototype.createBufferSource;AudioContext.prototype.createBufferSource=function(){const source=old.call(this),start=source.start.bind(source);source.start=(...args)=>{window.__cooDurations.push(source.buffer.duration);return start(...args)};return source}})()");
  await click(await run("document.querySelector('.tool[aria-label=\"开启声音\"]')?'开启声音':'安静模式'"));await run("window.__e.special(window.__e.birds.find(b=>b.species==='dove').id,'coo');window.__e.setPaused('qa',false)");await sleep(1080);
  assert.deepEqual(await run('window.__cooDurations.map(d=>Math.round(d*100))'),[18,18,85]);assert.equal(await run("window.__e.birds.find(b=>b.species==='dove').cooLength"),'long');
  fs.writeFileSync(path.join(out,'dove-sustain'+suffix+'.png'),(await win.webContents.capturePage()).toPNG());await run("window.__e.setPaused('qa',true);window.__e.setSettings({muted:true})");
  await run("(()=>{const e=window.__e;e.birds.forEach(b=>{e.setRoaming(b.id,b.roaming);b.greetings={};b.speech=undefined});e.now=()=>new Date(2026,10,28,9);e.setPaused('qa',false);for(let i=0;i<500;i++)e.tick(.01);e.setPaused('qa',true);window.__r.draw(document.querySelector('.bird-canvas'),e)})()");
  assert.ok(await run("(()=>{const n=window.__e.birds.filter(b=>b.greetings.morning==='2026-11-28').length;return n>0&&n<4})()"));
  await run("(()=>{const e=window.__e;e.setPaused('qa',false);for(let i=0;i<2500;i++)e.tick(.01);e.setPaused('qa',true)})()");assert.ok(await run("window.__e.birds.every(b=>b.greetings.morning==='2026-11-28')"));
  await click('小鸟们');await click('全部改为附近活动');assert.ok(await run("window.__e.birds.every(b=>b.roaming==='nearby')"));await click('关闭');
  await run("window.__e.birds.forEach(b=>window.__e.switchBird(b.id,'dove'))");await click('放亮晶晶');assert.equal(await run('window.__e.birds.length'),4);assert.equal(await run('window.__e.items.length'),0);assert.ok(await run("document.querySelector('.toast').textContent.includes('添加一只乌鸦')"));
  win.reload();await sleep(400);for(let i=0;i<150&&await run("!!document.querySelector('.loading')");i++)await sleep(50);
  await click('小鸟们');assert.ok(await run("[...document.querySelectorAll('.roaming-control select')].every(s=>s.value==='nearby')"));await click('关闭');
  assert.deepEqual(errors,[]);fs.writeFileSync(path.join(out,'interactions'+suffix+'-results.json'),JSON.stringify({passed:true,isolatedProfile:true,packagedAsar:packaged,offlineFile:offline,checks:['four species-specific menus and immediate status','context food filtering and local placement','direct roaming controls','bulk nearby mode and reload','no implicit crow creation','both species fry victories and loser reactions','unique fry consumption','actual short-short-long WebAudio buffers','sustained puff pose','staggered four-species greetings'],errors},null,2));console.log('Interaction integration passed'+suffix);
 }finally{win.destroy();server.close();app.quit()}
}).catch(e=>{console.error(e);app.exit(1)});
