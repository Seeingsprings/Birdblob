// Separate profiles only; exercise real UI and main/preload lifecycle, not OS mouse acceptance.
const {app,BrowserWindow}=require('electron'),fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const web=process.argv.includes('--web'),packaged=process.argv.includes('--packaged'),out=path.resolve(__dirname,'../../output/qa'),suffix=web?'web':packaged?'packaged':'desktop';
fs.mkdirSync(out,{recursive:true});app.setPath('userData',path.join(out,'presence-'+suffix+'-'+Date.now()));
if(!web)require(packaged?path.join(process.env.BIRD_QA_ASAR||path.resolve(__dirname,'../release/win-unpacked/resources/app.asar'),'electron/main.cjs'):'../electron/main.cjs');else app.disableHardwareAcceleration();
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
app.whenReady().then(async()=>{
 let win,server;
 if(web){const root=path.resolve(__dirname,'../dist');server=require('node:http').createServer((req,res)=>{const file=path.resolve(root,'.'+(req.url==='/'?'/index.html':new URL(req.url,'http://localhost').pathname));if(!file.startsWith(root+path.sep)){res.writeHead(403).end();return}res.setHeader('Content-Type',({'.js':'text/javascript','.css':'text/css','.json':'application/json','.png':'image/png','.html':'text/html'})[path.extname(file)]||'application/octet-stream');fs.createReadStream(file).on('error',()=>res.writeHead(404).end()).pipe(res)});await new Promise(r=>server.listen(0,'127.0.0.1',r));win=new BrowserWindow({show:false,width:1100,height:900,webPreferences:{offscreen:true,sandbox:true,contextIsolation:true,nodeIntegration:false,partition:'presence-'+Date.now(),backgroundThrottling:false}});await win.loadURL('http://127.0.0.1:'+server.address().port+'/')}
 else for(let i=0;i<100;i++){win=BrowserWindow.getAllWindows().find(w=>w.webContents.getURL().startsWith('bird://app/'));if(win&&!win.webContents.isLoading())break;await sleep(100)}
 const run=code=>win.webContents.executeJavaScript(code,true),wait=async predicate=>{for(let i=0;i<100;i++){if(await predicate())return;await sleep(50)}throw Error('Timed out: '+predicate.toString())};
 await wait(()=>run("!!document.querySelector('.bird-canvas')&&!document.querySelector('.loading')"));
 const bind=()=>run(`(()=>{const r=document.getElementById('root'),k=Object.keys(r).find(k=>k.startsWith('__reactContainer$')),q=[r[k]?.stateNode?.current||r[k]];while(q.length){const f=q.shift();if(!f)continue;for(let h=f.memoizedState;h&&typeof h==='object';h=h.next){if(h.memoizedState?.tick)window.__e=h.memoizedState;if(h.memoizedState?.drawBird)window.__r=h.memoizedState}q.push(f.child,f.sibling)}return !!window.__e&&!!window.__r})()`);
 assert.ok(await bind());assert.equal(await run("!!document.querySelector('.desktop-toggle')"),false);assert.ok((await run('document.title')).startsWith('Birdblob'));
 await run("window.__e.setPaused('qa',true);window.__e.collection=[{kind:'coin',count:3,discoveredAt:'2026-01-01T00:00:00.000Z'}];window.__e.setSettings({muted:true})");
 for(let i=0;i<2;i++){
  assert.ok(await run(`(()=>{const b=window.__e.birds[0],r=window.__r.rects(b,window.__e.scale).find(r=>r.width>6),c=document.querySelector('.bird-canvas'),o=c.getBoundingClientRect();c.dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,button:2,clientX:o.left+r.x+r.width/2,clientY:o.top+r.y+r.height/2}));return true})()`));
  await wait(()=>run("!!document.querySelector('.context-menu')"));
  assert.ok(await run(`(()=>{const b=[...document.querySelectorAll('.context-menu button')].find(b=>b.textContent.trim()==='移除这只鸟');if(!b||b.closest('details'))return false;b.click();return true})()`));await sleep(150);
 }
 assert.equal(await run('window.__e.birds.length'),0);assert.equal(await run('window.__e.collection[0].count'),3);
 if(!web){await wait(()=>!win.isVisible());assert.equal(await run("document.querySelector('.bird-canvas').width"),0,'empty desktop releases its drawing surface');win.showInactive();win.webContents.send('bird:command','show');await wait(()=>run("!!document.querySelector('.modal-birds')"));assert.equal(win.isVisible(),true)}else assert.ok(await run("!!document.querySelector('.empty-flock button')"));
 await run('window.__e.setSettings({})');win.reload();await wait(()=>run("!!document.querySelector('.bird-canvas')&&!document.querySelector('.loading')"));assert.ok(await bind());assert.equal(await run('window.__e.birds.length'),0);assert.equal(await run('window.__e.collection[0].count'),3);
 if(!web){await wait(()=>!win.isVisible());assert.equal(await run("document.querySelector('.bird-canvas').width"),0,'empty desktop releases its drawing surface');win.showInactive();win.webContents.send('bird:command','show');await wait(()=>run("!!document.querySelector('.modal-birds')"))}else await run("document.querySelector('.empty-flock button').click()");
 await wait(()=>run("!!document.querySelector('.modal-birds')"));await run("[...document.querySelectorAll('button')].find(b=>b.getAttribute('aria-label')==='邀请海鸥').click()");await wait(()=>run('window.__e.birds.length===1'));
 await run("document.querySelector('.modal .close-button').click()");await sleep(200);assert.equal(await run("window.__e.birds[0].species"),'gull');if(!web)assert.equal(win.isVisible(),true);
 fs.writeFileSync(path.join(out,'presence-'+suffix+'-results.json'),JSON.stringify({passed:true,isolatedProfile:true,checks:['Birdblob branding','no desktop corner button','main menu remove without details','remove last bird','empty save survives reload','collection retained','tray/add-panel recovery','new bird resources prepared before adding'],scope:'UI and native window lifecycle, not simulated OS mouse acceptance'},null,2));
 console.log('Presence checks passed:',suffix);if(web){win.destroy();server.close()}app.quit();
}).catch(error=>{console.error(error);app.exit(1)});
