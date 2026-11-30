// Real OS input observation only. This harness never synthesizes mouse events.
// Drive the two returned Birdblob windows with computer-use or a physical mouse.
const {app,BrowserWindow,screen,ipcMain}=require('electron');
const fs=require('node:fs'),path=require('node:path');
const out=path.resolve(__dirname,'../../output/qa','native-input-'+Date.now()+'-'+process.pid);
fs.mkdirSync(out,{recursive:true});
app.setPath('userData',path.join(out,'profile'));
const command=path.join(out,'command.json'),report=path.join(out,'report.json');
const record={startedAt:new Date().toISOString(),events:[],configurations:[],displays:[],backgroundClicks:0};
const originalIgnore=BrowserWindow.prototype.setIgnoreMouseEvents;
BrowserWindow.prototype.setIgnoreMouseEvents=function(value,options){record.passthrough=record.passthrough||[];record.passthrough.push({at:Date.now(),value,cursor:screen.getCursorScreenPoint()});record.passthrough=record.passthrough.slice(-500);return originalIgnore.call(this,value,options)};
ipcMain.on('bird:configure',(_e,options)=>{record.configurations.push({at:Date.now(),...options});record.configurations=record.configurations.slice(-500)});
process.argv.push('--input-diagnostics');require(process.argv.includes('--packaged')?path.join(process.env.BIRD_QA_ASAR||path.resolve(__dirname,'../release/win-unpacked/resources/app.asar'),'electron/main.cjs'):'../electron/main.cjs');
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
app.on('before-quit',()=>console.log('Native input test closing.'));
app.whenReady().then(async()=>{
  record.displays=screen.getAllDisplays().map(({id,bounds,workArea,scaleFactor})=>({id,bounds,workArea,scaleFactor}));
  let bird;for(let i=0;i<100;i++){bird=BrowserWindow.getAllWindows().find(w=>w.webContents.getURL().startsWith('bird://app/'));if(bird&&!bird.webContents.isLoading())break;await sleep(100)}
  if(!bird)throw new Error('Bird window not ready');
  const background=new BrowserWindow({...screen.getPrimaryDisplay().workArea,title:'Birdblob isolated input surface',frame:false,backgroundColor:'#e3e9dc',webPreferences:{sandbox:true,contextIsolation:true,nodeIntegration:false}});
  const compare=process.argv.includes('--compare-renderers');
  await background.loadURL('data:text/html;charset=utf-8,'+encodeURIComponent('<style>body{margin:0;background:#e3e9dc;color:#394934;font:24px sans-serif}main{padding:40px}button{font:24px sans-serif;padding:25px}</style><main><h1>Birdblob isolated input surface</h1><p>Local test surface. No other application content.</p><button onclick="this.textContent=\'Background clicks: \'+(++window.clicks)">Background clicks: 0</button>'+(compare?'<p><button onclick="window.reference=!window.reference;this.textContent=window.reference?\'B: original canvas\':\'A: local canvas\'">A: local canvas</button></p>':'')+'</main><script>window.clicks=0;window.reference=false</script>'));
  if(process.argv.includes('--isolate-test-surface')){background.setAlwaysOnTop(true,'floating');background.show();bird.setAlwaysOnTop(true,'pop-up-menu');bird.moveTop()}
  const setup=async()=>{
    // Change the live engine before saving. Writing localStorage then reloading
    // races the application's pagehide save and silently restores two birds.
    await bird.webContents.executeJavaScript(`(async()=>{const root=document.getElementById('root'),k=Object.keys(root).find(k=>k.startsWith('__reactContainer$')),q=[root[k]?.stateNode?.current||root[k]];let engine,renderer;while(q.length){const f=q.shift();if(!f)continue;for(let h=f.memoizedState;h&&typeof h==='object';h=h.next){if(h.memoizedState?.tick&&h.memoizedState?.birds)engine=h.memoizedState;if(h.memoizedState?.ensureSpecies)renderer=h.memoizedState}q.push(f.child,f.sibling)}if(!engine||!renderer)throw Error('Live engine not ready');window.__qaRenderer=renderer;const kinds=${JSON.stringify(process.argv.includes('--four-birds')?['crow','heron','gull','dove']:['crow','heron'])};for(const kind of kinds){await renderer.ensureSpecies(kind);if(!engine.birds.some(b=>b.species===kind))engine.addBird(kind)}engine.setSettings({activity:0,muted:true,autoTreasure:false,autoCalls:false});})()`);
    await bird.webContents.executeJavaScript(`(()=>{window.__nativeInput=[];if(!window.__qaListening){window.__qaListening=true;for(const type of ['pointerdown','pointermove','pointerup','pointercancel','gotpointercapture','lostpointercapture','blur','focus','error'])window.addEventListener(type,e=>{if(type==='pointermove'&&!e.buttons)return;window.__nativeInput.push({type,at:Date.now(),variant:window.__qaVariant||'local',x:e.clientX,y:e.clientY,buttons:e.buttons,button:e.button,pointerId:e.pointerId,target:e.target?.tagName,message:e.message,captured:e.target?.hasPointerCapture?.(e.pointerId)});if(window.__nativeInput.length>2000)window.__nativeInput.shift()},true)}
      const root=document.getElementById('root'),key=Object.keys(root).find(k=>k.startsWith('__reactContainer$'));let start=root[key];start=start?.stateNode?.current||start;const queue=[start];while(queue.length){const f=queue.shift();if(!f)continue;for(let hook=f.memoizedState;hook&&typeof hook==='object';hook=hook.next){const engine=hook.memoizedState;if(engine?.birds&&typeof engine.tick==='function'){window.__qaCalls=[];engine.settings.autoTreasure=false;engine.settings.autoCalls=false;engine.chooseBehavior=b=>{b.state='idle';b.elapsed=0;b.duration=1000000};engine.pair=()=>{};engine.birds.forEach((b,i)=>{b.x=engine.width*(i+1)/(engine.birds.length+1);b.state='idle';b.elapsed=0;b.duration=1000000});if(window.__qaEngine!==engine)for(const method of ['click','drag','release']){const original=engine[method];engine[method]=function(...args){window.__qaCalls.push({method,args,variant:window.__qaVariant||'local',at:Date.now()});return original.apply(this,args)}}window.__qaEngine=engine;return}}queue.push(f.child,f.sibling)}
    })()`);
    // An opaque renderer-only test curtain prevents desktop content from being
    // captured. Native transparent-window flags and hit-test masks stay intact.
    if(process.argv.includes('--transparent-observation')){
      record.captureGuard={allAppPixelsOpaque:false,description:'Transparent input observation; never take a native screenshot'};
      bird.moveTop();bird.showInactive();return;
    }
    await bird.webContents.executeJavaScript(`document.documentElement.style.setProperty('background','#e3e9dc','important');document.body.style.setProperty('background','#e3e9dc','important')`);
    bird.moveTop();bird.showInactive();await sleep(350);
    const safeImage=await bird.webContents.capturePage(),pixels=safeImage.toBitmap();
    let clear=0;for(let i=3;i<pixels.length;i+=4)if(pixels[i]!==255)clear++;
    if(clear)throw Error('Opaque observation curtain incomplete; native capture must not proceed');
    record.captureGuard={allAppPixelsOpaque:true,totalPixels:pixels.length/4,nonOpaquePixels:clear,description:'Opaque test curtain in Bird renderer; native transparent window and input masks unchanged'};
    bird.setTitle('Birdblob opaque input test');
    bird.moveTop();bird.showInactive();
  };
  await setup();
  let reference=false;
  let lastCommand=fs.existsSync(command)?fs.readFileSync(command,'utf8'):'';
  const timer=setInterval(async()=>{try{
    if(bird.isDestroyed()||background.isDestroyed()){clearInterval(timer);app.quit();return}
    record.events=await bird.webContents.executeJavaScript('window.__nativeInput||[]');
    record.game=await bird.webContents.executeJavaScript(`({calls:window.__qaCalls||[],birds:window.__qaEngine?.birds.map(b=>({id:b.id,species:b.species,x:b.x,y:b.y,state:b.state,speech:b.speech?.text}))})`);
    const backgroundState=await background.webContents.executeJavaScript('({clicks:window.clicks,reference:window.reference})');
    record.backgroundClicks=backgroundState.clicks;
    if(compare&&backgroundState.reference!==reference){
      reference=backgroundState.reference;record.renderer=reference?'reference':'local';
      await bird.webContents.executeJavaScript(`(()=>{const c=document.querySelector('.bird-canvas'),layer=document.querySelector('.desktop-scene');if(!c||!layer)throw Error('Renderer comparison requires the desktop scene');cancelAnimationFrame(window.__qaReferenceFrame);window.__qaVariant=${JSON.stringify(record.renderer)};layer.style.visibility=${reference?"'hidden'":"''"};if(!${reference}){c.width=c.height=0;return}const draw=()=>{window.__qaRenderer.draw(c,window.__qaEngine);window.__qaReferenceFrame=requestAnimationFrame(draw)};draw()})()`);
    }
    record.window={bounds:bird.getBounds(),focusable:bird.isFocusable(),focused:bird.isFocused(),webFocused:bird.webContents.isFocused()};
    fs.writeFileSync(report,JSON.stringify(record,null,2));
    if(fs.existsSync(command)){const raw=fs.readFileSync(command,'utf8');if(raw!==lastCommand){lastCommand=raw;const next=JSON.parse(raw);if(next.action==='close'){clearInterval(timer);app.quit()}else if(next.action==='reset'){record.events=[];record.configurations=[];await setup()}}}
  }catch(e){console.error(e);clearInterval(timer);app.quit()}},250);
  console.log('Native input surface ready; report:',report);
  const timeout=Math.min(600,Number(process.env.BIRD_QA_NATIVE_TIMEOUT)||0);
  if(timeout>0)setTimeout(()=>{console.log('Native input test timed out.');clearInterval(timer);app.quit()},timeout*1000).unref();
}).catch(e=>{console.error(e);app.exit(1)});
