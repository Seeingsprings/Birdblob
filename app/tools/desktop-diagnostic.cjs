const {app,BrowserWindow}=require('electron');
app.disableHardwareAcceleration();
app.whenReady().then(async()=>{
  const window=new BrowserWindow({title:'Bird.exe runtime check',width:500,height:300,show:true,webPreferences:{contextIsolation:true,sandbox:true,nodeIntegration:false}});
  window.webContents.on('render-process-gone',(_e,d)=>console.error('Renderer gone',d));
  try{await window.loadURL('data:text/html;charset=utf-8,'+encodeURIComponent('<h1>Bird desktop diagnostic</h1>'));console.log('Minimal Electron renderer loaded successfully');}catch(e){console.error('Minimal Electron renderer failed',e)}finally{setTimeout(()=>{window.destroy();app.quit()},20000)}
});
