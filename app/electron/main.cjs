const {app,BrowserWindow,screen,Tray,Menu,nativeImage,ipcMain,session,protocol,net}=require('electron');
const path=require('node:path');
const {pathToFileURL}=require('node:url');
const {DesktopInput}=require('./input.cjs');
protocol.registerSchemesAsPrivileged([{scheme:'bird',privileges:{standard:true,secure:true,supportFetchAPI:true,corsEnabled:true}}]);
// Transparent Windows overlays use software rendering for driver compatibility.
app.disableHardwareAcceleration();
if(!app.requestSingleInstanceLock())app.exit(0);
app.on('second-instance',()=>show());
let window,tray,input,mask=[],panel=false,dragging=false,poll,displayId,quiet=false;
const dist=path.join(__dirname,'../dist');
const send=(command)=>{if(window&&!window.isDestroyed())window.webContents.send('bird:command',command)};
const refreshInput=()=>{if(!input||!window||window.isDestroyed())return;const p=screen.getCursorScreenPoint(),b=window.getBounds(),x=p.x-b.x,y=p.y-b.y;const hit=mask.some(r=>x>=r.x&&x<r.x+r.width&&y>=r.y&&y<r.y+r.height);input.refresh({hit,panel,dragging})};
const show=()=>{window?.showInactive();send('show')};
function alignDisplay(id){const display=screen.getAllDisplays().find(d=>d.id===id)||screen.getPrimaryDisplay();displayId=display.id;window?.setBounds(display.workArea,false)}
function trayMenu(){return Menu.buildFromTemplate([
  {label:'叫小鸟回来 / Show birds',click:show},
  {label:'偏好设置 / Preferences',click:()=>{window?.showInactive();send('settings')}},
  {label:'安静模式 / Quiet',type:'checkbox',checked:quiet,click:item=>{quiet=item.checked;send('mute')}},
  {label:'暂时隐藏 / Hide',click:()=>{send('hide');window?.hide()}},
  {type:'separator'},...screen.getAllDisplays().map((d,i)=>({label:`显示器 ${i+1}${d.id===screen.getPrimaryDisplay().id?' (主屏)':''}`,click:()=>alignDisplay(d.id)})),
  {type:'separator'},{label:'退出 Bird.exe / Quit',click:()=>app.quit()}
])}
function isSender(event){return window&&!window.isDestroyed()&&event.sender===window.webContents}
app.whenReady().then(async()=>{
  if(process.argv.includes('--diagnostics'))console.log('[Bird environment]',JSON.stringify({platform:process.platform,version:process.versions.electron,dist,exists:require('node:fs').existsSync(path.join(dist,'index.html'))}));
  protocol.handle('bird',request=>{const url=new URL(request.url);if(url.host!=='app')return new Response('Forbidden',{status:403});let relative;try{relative=decodeURIComponent(url.pathname)}catch{return new Response('Bad path',{status:400})}const file=path.resolve(dist,'.'+relative);if(!file.startsWith(dist+path.sep))return new Response('Forbidden',{status:403});return net.fetch(pathToFileURL(file).href)});
  session.defaultSession.setPermissionRequestHandler((_webContents,_permission,callback)=>callback(false));
  session.defaultSession.setPermissionCheckHandler(()=>false);
  const area=screen.getPrimaryDisplay().workArea;displayId=screen.getPrimaryDisplay().id;
  window=new BrowserWindow({...area,title:'Bird.exe',transparent:true,frame:false,hasShadow:false,resizable:false,movable:false,skipTaskbar:true,focusable:false,alwaysOnTop:true,show:false,backgroundColor:'#00000000',webPreferences:{preload:path.join(__dirname,'preload.cjs'),nodeIntegration:false,contextIsolation:true,sandbox:true,webSecurity:true,backgroundThrottling:false}});
  window.setIgnoreMouseEvents(true,{forward:true});input=new DesktopInput(window);refreshInput();window.setAlwaysOnTop(true,'floating');
  const cancelInput=()=>{dragging=false;input.invalidate();send('cancel-input')};
  window.on('blur',cancelInput);window.on('hide',cancelInput);window.on('show',()=>input.invalidate());
  window.webContents.on('did-finish-load',()=>input.invalidate());
  window.webContents.setWindowOpenHandler(()=>({action:'deny'}));
  if(process.argv.includes('--diagnostics')){window.webContents.on('console-message',(_event,...args)=>console.log('[Bird renderer]',...args));window.webContents.on('did-fail-load',(_event,...args)=>console.log('[Bird load failed]',...args));window.webContents.on('preload-error',(_event,...args)=>console.log('[Bird preload]',...args));}
  window.webContents.on('will-navigate',(e,url)=>{if(typeof url==='string'&&!url.startsWith('bird://app/'))e.preventDefault()});
  if(process.argv.includes('--diagnostics'))session.defaultSession.webRequest.onErrorOccurred(details=>console.log('[Bird request error]',details.url,details.error));
  window.once('ready-to-show',()=>window.showInactive());await window.loadURL('bird://app/index.html?desktop=1');
  const image=nativeImage.createFromPath(path.join(__dirname,'icon.png')).resize({width:24,height:24});tray=new Tray(image);tray.setToolTip('Bird.exe · 小鸟在这里');tray.setContextMenu(trayMenu());tray.on('click',show);
  poll=setInterval(refreshInput,25);
  for(const event of ['display-added','display-removed','display-metrics-changed'])screen.on(event,()=>{alignDisplay(displayId);tray?.setContextMenu(trayMenu())});
}).catch(error=>{console.error('[Bird.exe startup]',error);app.quit()});
ipcMain.on('bird:hitboxes',(event,rects)=>{if(!isSender(event)||!Array.isArray(rects))return;mask=rects.slice(0,4000).filter(r=>r&&['x','y','width','height'].every(k=>typeof r[k]==='number'&&Number.isFinite(r[k]))&&r.width>0&&r.height>0&&r.width<20000&&r.height<20000)});
ipcMain.on('bird:configure',(event,options)=>{if(!isSender(event)||!options||typeof options!=='object')return;if(typeof options.alwaysOnTop==='boolean')window.setAlwaysOnTop(options.alwaysOnTop,'floating');if(typeof options.interactive==='boolean'){panel=options.interactive;window.setFocusable(panel);if(panel){refreshInput();window.focus()}}if(typeof options.muted==='boolean'&&quiet!==options.muted){quiet=options.muted;tray?.setContextMenu(trayMenu())}if(typeof options.dragging==='boolean')dragging=options.dragging;refreshInput()});
ipcMain.on('bird:hide',event=>{if(isSender(event))window.hide()});ipcMain.on('bird:quit',event=>{if(isSender(event))app.quit()});
ipcMain.handle('bird:displays',event=>isSender(event)?screen.getAllDisplays().map((d,i)=>({id:d.id,name:d.label||`Display ${i+1}`,primary:d.id===screen.getPrimaryDisplay().id})):[]);
ipcMain.on('bird:display',(event,id)=>{if(isSender(event)&&Number.isInteger(id))alignDisplay(id)});
app.on('window-all-closed',()=>app.quit());app.on('before-quit',()=>{clearInterval(poll);tray?.destroy()});
process.on('uncaughtException',error=>{console.error('[Bird.exe]',error.message);app.quit()});
