// Native window focus and Chromium input focus are separate. A non-activating
// desktop window must restore the latter after the user switches applications.
class DesktopInput {
  constructor(window){this.window=window;this.ignore=undefined;this.lastFocus=-Infinity}
  invalidate(){this.ignore=undefined;this.lastFocus=-Infinity}
  refresh({hit=false,panel=false,dragging=false},now=Date.now()){
    const window=this.window;if(window.isDestroyed()||!window.isVisible())return;
    const active=hit||panel||dragging,next=!active,entering=this.ignore!==false&&active;
    if(next!==this.ignore){window.setIgnoreMouseEvents(next,next?{forward:true}:undefined);this.ignore=next}
    if(active&&!window.webContents.isFocused()&&(entering||now-this.lastFocus>=200)){
      window.webContents.focus();this.lastFocus=now;
    }
  }
}
module.exports={DesktopInput};
