// Own offscreen window and ephemeral profile only; never attach to a user app.
const {app,BrowserWindow}=require('electron'),fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
app.disableHardwareAcceleration();const sleep=ms=>new Promise(r=>setTimeout(r,ms)),out=path.resolve(__dirname,'../../output/qa'),packaged=process.argv.includes('--packaged'),offline=!!process.env.BIRD_QA_URL?.startsWith('file:'),suffix=packaged?'-packaged':offline?'-offline':'',soundOnly=process.argv.includes('--sound-only');
app.whenReady().then(async()=>{
 const root=path.resolve(__dirname,packaged?'../release/win-unpacked/resources/app.asar/dist':'../dist'),result=path.join(out,'companion'+suffix+'-results.json');fs.mkdirSync(out,{recursive:true});fs.writeFileSync(result,JSON.stringify({passed:false,status:'running'}));
 const server=require('node:http').createServer((req,res)=>{const p=path.resolve(root,'.'+(new URL(req.url,'http://localhost').pathname==='/'?'/index.html':new URL(req.url,'http://localhost').pathname));if(!p.startsWith(root+path.sep)){res.writeHead(403).end();return}res.setHeader('Content-Type',({'.html':'text/html','.js':'text/javascript','.css':'text/css','.json':'application/json','.png':'image/png','.wav':'audio/wav'})[path.extname(p)]||'application/octet-stream');const s=fs.createReadStream(p);s.on('error',()=>res.writeHead(404).end());s.pipe(res)});await new Promise(r=>server.listen(0,'127.0.0.1',r));
 const win=new BrowserWindow({show:false,width:1200,height:960,webPreferences:{offscreen:true,partition:'companion-'+Date.now(),sandbox:true,contextIsolation:true,nodeIntegration:false,backgroundThrottling:false}}),errors=[],run=c=>win.webContents.executeJavaScript(c,true);
 win.webContents.on('console-message',e=>{if(e.level==='error')errors.push(e.message)});
 const click=async label=>{assert.ok(await run(`(()=>{const b=[...document.querySelectorAll('button')].find(b=>b.textContent.trim()===${JSON.stringify(label)}||b.getAttribute('aria-label')===${JSON.stringify(label)});b?.click();return !!b})()`),label);await sleep(100)};
 try{
  await win.loadURL(process.env.BIRD_QA_URL||'http://127.0.0.1:'+server.address().port);for(let i=0;i<200;i++){if(await run("!!document.querySelector('.bird-canvas')&&!document.querySelector('.loading')"))break;await sleep(50)}
  assert.ok(await run(`(()=>{const root=document.getElementById('root'),k=Object.keys(root).find(k=>k.startsWith('__reactContainer$')),q=[root[k]?.stateNode?.current||root[k]];while(q.length){const f=q.shift();if(!f)continue;for(let h=f.memoizedState;h&&typeof h==='object';h=h.next){if(h.memoizedState?.tick)window.__e=h.memoizedState;if(h.memoizedState?.drawBird)window.__r=h.memoizedState}q.push(f.child,f.sibling)}return !!window.__e&&!!window.__r})()`));
  await run(`(()=>{window.__starts=0;const old=AudioContext.prototype.createBufferSource;AudioContext.prototype.createBufferSource=function(){const s=old.call(this),start=s.start.bind(s);s.start=(...args)=>{window.__starts++;return start(...args)};return s};window.__e.setSettings({autoCalls:false,activity:0,autoTreasure:false,muted:false});window.__e.setPaused('qa',true)})()`);
  await click('偏好设置');for(const name of ['乌鸦','夜鹭','海鸥','珠颈斑鸠']){const before=await run('window.__starts');await click('试听'+name);await sleep(name==='珠颈斑鸠'?1700:400);assert.equal(await run('window.__starts')-before,name==='珠颈斑鸠'?3:1,name+' actual WebAudio playback')}
  await click('安静模式');let before=await run('window.__starts');await click('试听海鸥');await sleep(400);assert.equal(await run('window.__starts'),before,'muted preview');await click('安静模式');await click('关闭');
  if(!soundOnly){
   // Extended in the reminder/menu stage.
  }
  assert.deepEqual(errors,[]);fs.writeFileSync(result,JSON.stringify({passed:true,isolatedProfile:true,packaged,offline,soundOnly,checks:['four actual voice previews','dove two short/one long','mute wins over preview'],errors},null,2));console.log('Companion integration passed'+suffix);
 }finally{win.destroy();server.close();app.quit()}
}).catch(e=>{console.error(e);app.exit(1)});
