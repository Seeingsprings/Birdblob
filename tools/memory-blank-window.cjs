// Diagnostic only: identical minimal pages in full and small transparent windows.
const {app,BrowserWindow,screen}=require('electron');
const {writeFileSync}=require('node:fs');
const path=require('node:path');
const mode=process.argv.find(s=>s.startsWith('--bird-probe='))?.split('=')[1];
const profile=process.argv.find(s=>s.startsWith('--user-data-dir='))?.slice('--user-data-dir='.length);
if(!['Full','Small'].includes(mode)||!profile||!path.isAbsolute(profile)||app.getPath('userData')!==profile){
  throw Error('An isolated user data path and diagnostic mode are required');
}
app.disableHardwareAcceleration();
app.whenReady().then(async()=>{
  const display=screen.getPrimaryDisplay(),area=display.workArea;
  const bounds=mode==='Full'?area:{x:area.x+area.width-288,y:area.y+area.height-288,width:288,height:288};
  const win=new BrowserWindow({...bounds,show:false,transparent:true,frame:false,hasShadow:false,focusable:false,resizable:false,movable:false,skipTaskbar:true,alwaysOnTop:true,backgroundColor:'#00000000',webPreferences:{sandbox:true,contextIsolation:true,nodeIntegration:false,webSecurity:true,backgroundThrottling:false}});
  await win.loadURL('data:text/html;charset=utf-8,'+encodeURIComponent('<!doctype html><meta charset="utf-8"><title>Birdblob memory control</title><style>html{background:transparent}i{position:fixed;bottom:0;right:0;width:1px;height:1px;background:rgba(0,0,0,.05)}</style><i></i>'));
  win.setIgnoreMouseEvents(true);
  win.showInactive();
  writeFileSync(path.join(profile,'blank-probe-ready.json'),JSON.stringify({mode,bounds:win.getBounds(),displayScale:display.scaleFactor}));
}).catch(error=>{console.error(error);app.exit(1)});
