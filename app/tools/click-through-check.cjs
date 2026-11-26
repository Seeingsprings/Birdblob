// Disposable local window used to check real OS mouse passthrough behind Bird.exe.
const {app,BrowserWindow}=require('electron');
app.disableHardwareAcceleration();
app.whenReady().then(async()=>{
  const window=new BrowserWindow({title:'Bird.exe passthrough check',width:920,height:640,backgroundColor:'#f6f1e5',webPreferences:{contextIsolation:true,sandbox:true,nodeIntegration:false}});
  await window.loadURL('data:text/html;charset=utf-8,'+encodeURIComponent('<!doctype html><html><head><title>Bird.exe passthrough check</title><style>body{font:20px monospace;background:#f6f1e5;color:#41483e;padding:50px}button{font:20px monospace;padding:30px;margin:25px;border:3px solid #41483e;background:#dce3d4}small{display:block;margin-top:50px}</style></head><body><h1>Bird.exe passthrough check</h1><p>A disposable verification window behind the desktop birds.</p><button id="count" onclick="this.textContent=\'Background clicks: \'+(++window.clicks)">Background clicks: 0</button><small>Close this window when finished. It contains no user data.</small><script>window.clicks=0</script></body></html>'));
});
app.on('window-all-closed',()=>app.quit());
