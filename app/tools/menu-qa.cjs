// Own app window and memory partition only; no existing desktop/browser capture.
const {app,BrowserWindow}=require('electron'),fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');app.disableHardwareAcceleration();
const sleep=ms=>new Promise(r=>setTimeout(r,ms)),out=path.resolve(__dirname,'../../output/qa');
app.whenReady().then(async()=>{
 const root=path.resolve(__dirname,'../dist'),server=require('node:http').createServer((req,res)=>{const file=path.resolve(root,'.'+(new URL(req.url,'http://localhost').pathname==='/'?'/index.html':decodeURIComponent(new URL(req.url,'http://localhost').pathname)));if(!file.startsWith(root+path.sep)){res.writeHead(403).end();return}res.setHeader('Content-Type',({'.js':'text/javascript','.css':'text/css','.json':'application/json','.png':'image/png','.html':'text/html','.wav':'audio/wav'})[path.extname(file)]||'application/octet-stream');const s=fs.createReadStream(file);s.on('error',()=>res.writeHead(404).end());s.pipe(res)});await new Promise(r=>server.listen(0,'127.0.0.1',r));
 const win=new BrowserWindow({show:false,width:1280,height:960,webPreferences:{partition:'menu-qa-'+Date.now(),sandbox:true,contextIsolation:true,nodeIntegration:false,backgroundThrottling:false,offscreen:true}}),run=c=>win.webContents.executeJavaScript(c,true);
 try{
  await win.loadURL('http://127.0.0.1:'+server.address().port);for(let i=0;i<100&&!(await run("!!document.querySelector('.bird-canvas')&&!document.querySelector('.loading')"));i++)await sleep(50);
  assert.ok(await run(`(()=>{const r=document.getElementById('root'),k=Object.keys(r).find(k=>k.startsWith('__reactContainer$')),q=[r[k]?.stateNode?.current||r[k]];while(q.length){const f=q.shift();if(!f)continue;for(let h=f.memoizedState;h&&typeof h==='object';h=h.next)if(h.memoizedState?.tick){window.__qaEngine=h.memoizedState;window.__qaFiber=f;window.__qaEngine.setPaused('qa',true);window.__qaEngine.setSettings({needsEnabled:true});return true}q.push(f.child,f.sibling)}return false})()`));
  await run(`(()=>{const c=document.querySelector('.bird-canvas'),r=c.getBoundingClientRect(),e=window.__qaEngine,b=e.birds[0];c.dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,button:2,clientX:r.left+b.x,clientY:r.top+b.y-35*e.scale}))})()`);await sleep(100);
  assert.equal(await run("document.querySelectorAll('.context-status meter').length"),4);
  assert.ok(await run(`(()=>{for(let h=window.__qaFiber.memoizedState;h;h=h.next){const v=h.memoizedState;if(v?.id&&typeof v.x==='number'&&typeof v.y==='number'){window.__qaContext=h.queue.dispatch;window.__qaContextValue=v;return true}}return false})()`));
  let cases=0;
  for(const [width,height]of [[1280,960],[390,844],[320,360]]){
   win.setContentSize(width,height);await sleep(100);
   for(const language of ['zh-CN','zh-TW','en'])for(const size of ['standard','large']){
    await run(`window.__qaEngine.setSettings({language:${JSON.stringify(language)},uiSize:${JSON.stringify(size)}})`);
    for(const [x,y]of [[0,0],[width,height],[width,0],[0,height]]){
     await run(`window.__qaContext({...window.__qaContextValue,x:${x},y:${y}})`);await sleep(50);
     for(const expanded of [false,true]){
      await run(`document.querySelector('.context-more').open=${expanded}`);await sleep(50);
      const box=await run(`(()=>{const r=document.querySelector('.context-menu').getBoundingClientRect(),s=document.querySelector('.context-status').getBoundingClientRect();return {x:r.x,y:r.y,right:r.right,bottom:r.bottom,statusBottom:s.bottom,footer:[...document.querySelectorAll('.context-manage button')].map(b=>{const r=b.getBoundingClientRect();return {top:r.top,bottom:r.bottom,text:b.textContent}}),meters:document.querySelectorAll('.context-status meter').length}})()`);
      assert.ok(box.x>=7&&box.y>=7&&box.right<=width-7&&box.bottom<=height-7,JSON.stringify({width,height,language,size,box}));assert.equal(box.meters,4);assert.ok(box.statusBottom<=box.bottom);assert.equal(box.footer.length,2);assert.ok(box.footer.every(b=>b.top>=box.statusBottom&&b.bottom<=box.bottom&&b.text));cases++;
     }
    }
   }
  }
  win.setContentSize(720,860);await run(`window.__qaEngine.setSettings({language:'zh-CN',uiSize:'large'});window.__qaContext({...window.__qaContextValue,x:710,y:850})`);await sleep(150);fs.mkdirSync(out,{recursive:true});fs.writeFileSync(path.join(out,'context-menu.png'),(await win.webContents.capturePage()).toPNG());fs.writeFileSync(path.join(out,'menu-results.json'),JSON.stringify({passed:true,isolatedProfile:true,cases,checks:['four intention details within compact summary','all corners','standard/large','three languages','expanded/collapsed','320x360 constrained screen']},null,2));console.log('Measured context menu integration passed:',cases,'cases');
 }finally{win.destroy();server.close();app.quit()}
}).catch(e=>{console.error(e);app.exit(1)});
