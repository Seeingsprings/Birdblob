const {app,BrowserWindow,screen,Tray,Menu,nativeImage,ipcMain,session,protocol,net,dialog}=require('electron');
const path=require('node:path');
const fs=require('node:fs');
const {pathToFileURL}=require('node:url');
const {DesktopInput,configureWindow}=require('./input.cjs');
const {inputDiagnostics}=require('./input-diagnostics.cjs');
const {DesktopPresence}=require('./presence.cjs');
// Keep legacy saves; isolated harnesses already specify their own data path.
if(app.getPath('userData')===path.join(app.getPath('appData'),app.getName()))app.setPath('userData',path.join(app.getPath('appData'),'bird-exe'));
app.setName('Birdblob');
protocol.registerSchemesAsPrivileged([{scheme:'bird',privileges:{standard:true,secure:true,supportFetchAPI:true,corsEnabled:true}}]);
// Transparent Windows overlays use software rendering for driver compatibility.
app.disableHardwareAcceleration();
if(!app.requestSingleInstanceLock())app.exit(0);
app.on('second-instance',()=>show());
let window,tray,input,mask=[],panel=false,dragging=false,poll,displayId,quiet=false;
let diagnostics,presence,restartRequest,restartToken=0,restarting=false;
const dist=path.join(__dirname,'../dist');
const send=(command)=>{if(window&&!window.isDestroyed())window.webContents.send('bird:command',command)};
const refreshInput=()=>{if(!input||!window||window.isDestroyed()||!window.isVisible())return;const p=screen.getCursorScreenPoint(),b=window.getBounds(),x=p.x-b.x,y=p.y-b.y;const hit=mask.some(r=>x>=r.x&&x<r.x+r.width&&y>=r.y&&y<r.y+r.height);input.refresh({hit,panel,dragging})};
const stopPolling=()=>{clearInterval(poll);poll=undefined};
const startPolling=()=>{if(poll)return;refreshInput();poll=setInterval(refreshInput,25)};
const show=()=>presence?.show();
function alignDisplay(id){const display=screen.getAllDisplays().find(d=>d.id===id)||screen.getPrimaryDisplay();displayId=display.id;window?.setBounds(display.workArea,false)}
function trayMenu(){return Menu.buildFromTemplate([
  {label:'叫小鸟回来 / Show birds',click:show},
  {label:'鸟舍 / Birdhouse',click:()=>presence?.show('birdhouse')},
  {label:'偏好设置 / Preferences',click:()=>presence?.show('settings')},
  {label:'安静模式 / Quiet',type:'checkbox',checked:quiet,click:item=>{quiet=item.checked;send('mute')}},
  {label:'暂时隐藏 / Hide',click:()=>presence?.hide()},
  {type:'separator'},...screen.getAllDisplays().map((d,i)=>({label:`显示器 ${i+1}${d.id===screen.getPrimaryDisplay().id?' (主屏)':''}`,click:()=>alignDisplay(d.id)})),
  {type:'separator'},{label:'重启 Birdblob / Restart',click:requestRestart},{label:'退出 Birdblob / Quit',click:()=>app.quit()}
])}
function isSender(event){return window&&!window.isDestroyed()&&event.sender===window.webContents}
const restartMessages={
  'zh-CN':{save:'尚未保存或无法保存本机数据。',launch:'找不到可用的 Birdblob 启动文件。'},
  'zh-TW':{save:'尚未儲存或無法儲存本機資料。',launch:'找不到可用的 Birdblob 啟動檔案。'},
  en:{save:'Local data could not be saved.',launch:'The Birdblob launcher could not be started.'}
};
function cancelRestart(reason,language){
  clearTimeout(restartRequest?.timeout);restartRequest=undefined;restarting=false;send('restart-canceled');
  const message=Object.hasOwn(restartMessages,language)?restartMessages[language][reason]:restartMessages['zh-CN'][reason]+' '+restartMessages.en[reason];
  void dialog.showMessageBox({type:'warning',title:'Birdblob',message});
}
function requestRestart(){
  if(restartRequest||restarting||!window||window.isDestroyed())return;
  const token=++restartToken;restartRequest={token,timeout:setTimeout(()=>cancelRestart('save'),5000)};
  window.webContents.send('bird:prepare-restart',token);
}
function finishRestart(saved,language){
  if(!saved){cancelRestart('save',language);return}
  clearTimeout(restartRequest.timeout);restartRequest=undefined;restarting=true;
  try{window.webContents.session.flushStorageData()}catch{cancelRestart('save',language);return}
  const originalDirectory=process.cwd();
  try{
    const launcher=app.isPackaged&&process.env.PORTABLE_EXECUTABLE_FILE;
    if(launcher){
      if(!path.isAbsolute(launcher)||path.extname(launcher).toLowerCase()!=='.exe'||!fs.statSync(launcher).isFile())throw Error('Portable launcher unavailable');
      process.chdir(path.dirname(launcher));
      app.relaunch({execPath:launcher,args:process.argv.slice(1)});
    }else app.relaunch();
  }catch(error){console.error('[Birdblob restart]',error.message);cancelRestart('launch',language);return}
  finally{try{process.chdir(originalDirectory)}catch{/* Renamed or deleted since launch. */}}
  app.quit();
}
app.whenReady().then(async()=>{
  diagnostics=inputDiagnostics(process.argv.includes('--input-diagnostics'),app.getPath('userData'));
  diagnostics.record('start',{version:app.getVersion()});
  if(process.argv.includes('--diagnostics'))console.log('[Bird environment]',JSON.stringify({platform:process.platform,version:process.versions.electron,dist,exists:require('node:fs').existsSync(path.join(dist,'index.html'))}));
  protocol.handle('bird',request=>{const url=new URL(request.url);if(url.host!=='app')return new Response('Forbidden',{status:403});let relative;try{relative=decodeURIComponent(url.pathname)}catch{return new Response('Bad path',{status:400})}const file=path.resolve(dist,'.'+relative);if(!file.startsWith(dist+path.sep))return new Response('Forbidden',{status:403});return net.fetch(pathToFileURL(file).href)});
  session.defaultSession.setPermissionRequestHandler((_webContents,_permission,callback)=>callback(false));
  session.defaultSession.setPermissionCheckHandler(()=>false);
  const area=screen.getPrimaryDisplay().workArea;displayId=screen.getPrimaryDisplay().id;
  window=new BrowserWindow({...area,title:'Birdblob',icon:path.join(__dirname,'icon.ico'),transparent:true,frame:false,hasShadow:false,resizable:false,movable:false,skipTaskbar:true,focusable:false,alwaysOnTop:true,show:false,backgroundColor:'#00000000',webPreferences:{preload:path.join(__dirname,'preload.cjs'),nodeIntegration:false,contextIsolation:true,sandbox:true,webSecurity:true,backgroundThrottling:false}});
  presence=new DesktopPresence(window,send);
  window.setIgnoreMouseEvents(true,{forward:true});input=new DesktopInput(window,diagnostics.record);refreshInput();
  const cancelInput=reason=>{diagnostics.record('native:cancel',{reason,dragging});dragging=false;input.invalidate();send('cancel-input')};
  window.on('blur',()=>cancelInput('blur'));window.on('hide',()=>{presence.hidden=true;cancelInput('hide');stopPolling()});window.on('show',()=>{presence.hidden=false;diagnostics.record('native:show');input.invalidate();startPolling()});
  window.webContents.on('did-finish-load',()=>input.invalidate());
  window.webContents.setWindowOpenHandler(()=>({action:'deny'}));
  if(process.argv.includes('--diagnostics')){window.webContents.on('console-message',(_event,...args)=>console.log('[Bird renderer]',...args));window.webContents.on('did-fail-load',(_event,...args)=>console.log('[Bird load failed]',...args));window.webContents.on('preload-error',(_event,...args)=>console.log('[Bird preload]',...args));}
  window.webContents.on('will-navigate',(e,url)=>{if(typeof url==='string'&&!url.startsWith('bird://app/'))e.preventDefault()});
  if(process.argv.includes('--diagnostics'))session.defaultSession.webRequest.onErrorOccurred(details=>console.log('[Bird request error]',details.url,details.error));
  window.once('ready-to-show',()=>presence.refresh());await window.loadURL('bird://app/index.html?desktop=1');
  const image=nativeImage.createFromPath(path.join(__dirname,'tray.png'));image.addRepresentation({scaleFactor:2,buffer:require('node:fs').readFileSync(path.join(__dirname,'tray@2x.png'))});tray=new Tray(image);tray.setToolTip('Birdblob · Little blobs by your side.');tray.setContextMenu(trayMenu());tray.on('click',show);
  if(window.isVisible())startPolling();
  for(const event of ['display-added','display-removed','display-metrics-changed'])screen.on(event,()=>{alignDisplay(displayId);tray?.setContextMenu(trayMenu())});
}).catch(error=>{console.error('[Bird.exe startup]',error);app.quit()});
ipcMain.on('bird:hitboxes',(event,rects)=>{if(!isSender(event)||!Array.isArray(rects))return;mask=rects.slice(0,4000).filter(r=>r&&['x','y','width','height'].every(k=>typeof r[k]==='number'&&Number.isFinite(r[k]))&&r.width>0&&r.height>0&&r.width<20000&&r.height<20000)});
ipcMain.on('bird:configure',(event,options)=>{
  if(!isSender(event)||!options||typeof options!=='object')return;
  if(typeof options.interactive==='boolean')panel=options.interactive;
  if(typeof options.dragging==='boolean')dragging=options.dragging;
  if(typeof options.dragging==='boolean')diagnostics?.record('native:dragging',{dragging});
  const focusabilityChanged=configureWindow(window,options,input);
  if(focusabilityChanged)diagnostics?.record('native:focusability',{interactive:options.interactive});
  presence?.configure(options.interactive);refreshInput();
  if(typeof options.muted==='boolean'&&quiet!==options.muted){quiet=options.muted;tray?.setContextMenu(trayMenu())}
});
ipcMain.handle('bird:input-diagnostics-enabled',event=>isSender(event)&&!!diagnostics?.enabled);
ipcMain.on('bird:input-diagnostics',(event,raw)=>{if(isSender(event))diagnostics?.renderer(raw)});
ipcMain.on('bird:presence',(event,count)=>{if(isSender(event))presence?.update(count)});
ipcMain.on('bird:hide',event=>{if(isSender(event))presence?.hide()});ipcMain.on('bird:quit',event=>{if(isSender(event))app.quit()});
ipcMain.on('bird:restart',event=>{if(isSender(event))requestRestart()});
ipcMain.on('bird:restart-ready',(event,token,saved,language)=>{if(isSender(event)&&restartRequest&&restartRequest.token===token&&typeof saved==='boolean')finishRestart(saved,language)});
ipcMain.handle('bird:displays',event=>isSender(event)?screen.getAllDisplays().map((d,i)=>({id:d.id,name:d.label||`Display ${i+1}`,primary:d.id===screen.getPrimaryDisplay().id})):[]);
ipcMain.on('bird:display',(event,id)=>{if(isSender(event)&&Number.isInteger(id))alignDisplay(id)});
app.on('window-all-closed',()=>app.quit());app.on('before-quit',()=>{clearTimeout(restartRequest?.timeout);stopPolling();tray?.destroy()});
process.on('uncaughtException',error=>{console.error('[Bird.exe]',error.message);app.quit()});
