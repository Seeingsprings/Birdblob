const {contextBridge,ipcRenderer}=require('electron');
contextBridge.exposeInMainWorld('birdDesktop',Object.freeze({
  setBirdCount:(count)=>ipcRenderer.send('bird:presence',count),
  inputDiagnosticsEnabled:()=>ipcRenderer.invoke('bird:input-diagnostics-enabled'),
  traceInput:(event)=>ipcRenderer.send('bird:input-diagnostics',event),
  setHitboxes:(rects)=>ipcRenderer.send('bird:hitboxes',rects),
  configure:(options)=>ipcRenderer.send('bird:configure',options),
  hide:()=>ipcRenderer.send('bird:hide'),quit:()=>ipcRenderer.send('bird:quit'),
  restart:()=>ipcRenderer.send('bird:restart'),
  restartReady:(token,saved,language)=>ipcRenderer.send('bird:restart-ready',token,saved,language),
  onPrepareRestart:(callback)=>{const handler=(_event,token)=>callback(token);ipcRenderer.on('bird:prepare-restart',handler);return()=>ipcRenderer.removeListener('bird:prepare-restart',handler)},
  getDisplays:()=>ipcRenderer.invoke('bird:displays'),
  moveToDisplay:(id)=>ipcRenderer.send('bird:display',id),
  onCommand:(callback)=>{const handler=(_event,command)=>callback(command);ipcRenderer.on('bird:command',handler);return()=>ipcRenderer.removeListener('bird:command',handler)}
}));
