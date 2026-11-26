import { assetUrl } from '../animation/renderer';
import type { Settings, SoundEvent } from '../core/types';
export class SoundPlayer {
  enabled=false;private context?:AudioContext;private buffers=new Map<string,AudioBuffer>();private last=new Map<string,number>();private active=new Set<AudioBufferSourceNode>();private generation=0;
  async unlock(){if(!this.context)this.context=new AudioContext();await this.context.resume();this.enabled=this.context.state==='running';return this.enabled}
  async play(event:SoundEvent,settings:Settings){
    if(!this.enabled||settings.muted||settings.volume<=0||!this.context)return;
    const generation=this.generation;
    const name=event.name==='call'?`${event.bird}-call-${1+Math.floor(Math.random()*3)}`:event.name;
    const now=this.context.currentTime,key=event.name==='call'?'call':event.name;
    if(now-(this.last.get(key)??-99)<(key==='call'?2:key==='step'?.2:.12))return;this.last.set(key,now);
    try{
      let buffer=this.buffers.get(name);if(!buffer){const res=await fetch(assetUrl(`assets/audio/${name}.wav`));if(!res.ok)return;buffer=await this.context.decodeAudioData(await res.arrayBuffer());this.buffers.set(name,buffer)}
      if(settings.muted||generation!==this.generation)return;
      const source=this.context.createBufferSource(),gain=this.context.createGain();source.buffer=buffer;gain.gain.value=settings.volume;source.connect(gain);gain.connect(this.context.destination);source.onended=()=>{this.active.delete(source);source.disconnect();gain.disconnect()};this.active.add(source);source.start();
    }catch{/* Audio remains optional when a browser or device refuses playback. */}
  }
  stop(){this.generation++;this.active.forEach(s=>{try{s.stop()}catch{}});this.active.clear()}
}
