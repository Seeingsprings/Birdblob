// A saved empty flock stays in the tray; an explicitly opened panel stays usable.
class DesktopPresence {
  constructor(window,send){this.window=window;this.send=send;this.ready=false;this.count=0;this.interactive=false;this.hidden=false}
  update(count){if(!Number.isInteger(count)||count<0||count>6)return;this.ready=true;this.count=count;this.refresh()}
  configure(interactive){if(typeof interactive==='boolean')this.interactive=interactive;this.refresh()}
  refresh(){if(!this.ready||this.window.isDestroyed())return;if(this.hidden||(!this.count&&!this.interactive)){if(this.window.isVisible())this.window.hide()}else if(!this.window.isVisible())this.window.showInactive()}
  show(command='show'){this.hidden=false;if(!this.window.isDestroyed())this.window.showInactive();this.send(command)}
  hide(){this.hidden=true;this.send('hide');if(!this.window.isDestroyed())this.window.hide()}
}
module.exports={DesktopPresence};
