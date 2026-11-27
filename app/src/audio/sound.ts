import { assetUrl } from '../animation/renderer';
import type { Settings, SoundEvent } from '../core/types';
export class SoundPlayer {
  enabled=false;private context?:AudioContext;private buffers=new Map<string,AudioBuffer>();private loading=new Map<string,Promise<AudioBuffer>>();private last=new Map<string,number>();private active=new Map<AudioBufferSourceNode,string|undefined>();private generation=0;private voices=new Map<string,number>();
  private buffer(name:string){
    const cached=this.buffers.get(name);if(cached)return Promise.resolve(cached);
    let pending=this.loading.get(name);if(!pending){pending=(async()=>{const res=await fetch(assetUrl(`assets/audio/${name}.wav`));if(!res.ok)throw Error('Missing audio');const buffer=await this.context!.decodeAudioData(await res.arrayBuffer());this.buffers.set(name,buffer);return buffer})();this.loading.set(name,pending);void pending.finally(()=>this.loading.delete(name)).catch(()=>{})}return pending;
  }
  async unlock(){if(!this.context)this.context=new AudioContext();await this.context.resume();this.enabled=this.context.state==='running';if(this.enabled)await Promise.all([this.buffer('dove-call-1'),this.buffer('dove-coo-long')]).catch(()=>{});return this.enabled}
  private cancelVoice(voice:string){this.voices.set(voice,(this.voices.get(voice)||0)+1);for(const [source,key]of this.active)if(key===voice){try{source.stop()}catch{}}}
  async play(event:SoundEvent,settings:Settings){
    if(event.name==='stop_all'){this.stop();return}if(event.name==='cancel_voice'){if(event.voice)this.cancelVoice(event.voice);return}
    if(!this.enabled||settings.muted||settings.volume<=0||!this.context)return;
    const generation=this.generation,voiceGeneration=event.voice?this.voices.get(event.voice)||0:0;
    const name=event.name==='coo_note'?(event.cooLength==='long'?'dove-coo-long':'dove-call-1'):event.name==='call'?`${event.bird}-call-${1+Math.floor(Math.random()*3)}`:event.name;
    const now=this.context.currentTime,key=event.name==='call'?'call':event.name;
    if(event.name!=='coo_note'&&now-(this.last.get(key)??-99)<(key==='call'?2:key==='step'?.2:.12))return;this.last.set(key,now);
    try{
      const buffer=await this.buffer(name);
      if(settings.muted||generation!==this.generation||event.voice&&voiceGeneration!==(this.voices.get(event.voice)||0))return;
      const source=this.context.createBufferSource(),gain=this.context.createGain();source.buffer=buffer;gain.gain.value=settings.volume;source.connect(gain);gain.connect(this.context.destination);source.onended=()=>{this.active.delete(source);source.disconnect();gain.disconnect()};this.active.set(source,event.voice);source.start();
    }catch{/* Audio remains optional when a browser or device refuses playback. */}
  }
  stop(){this.generation++;for(const s of this.active.keys()){try{s.stop()}catch{}}this.active.clear()}
}
