import { assetUrl } from '../animation/renderer';
import type { Settings, SoundEvent, Species } from '../core/types';
export class SoundPlayer {
  enabled=false;private context?:AudioContext;private buffers=new Map<string,AudioBuffer>();private loading=new Map<string,Promise<AudioBuffer>>();private last=new Map<string,number>();private active=new Map<AudioBufferSourceNode,string|undefined>();private generation=0;private voices=new Map<string,object>();private previewTimers=new Set<ReturnType<typeof setTimeout>>();
  private buffer(name:string){
    const cached=this.buffers.get(name);if(cached)return Promise.resolve(cached);
    let pending=this.loading.get(name);if(!pending){const context=this.context!;pending=(async()=>{const res=await fetch(assetUrl(`assets/audio/${name}.wav`));if(!res.ok)throw Error('Missing audio');const buffer=await context.decodeAudioData(await res.arrayBuffer());if(this.context===context)this.buffers.set(name,buffer);return buffer})();this.loading.set(name,pending);void pending.finally(()=>this.loading.delete(name)).catch(()=>{})}return pending;
  }
  async unlock(){if(!this.context)this.context=new AudioContext();await this.context.resume();this.enabled=this.context.state==='running';if(this.enabled)await Promise.all([this.buffer('dove-call-1'),this.buffer('dove-coo-long')]).catch(()=>{});return this.enabled}
  private cancelVoice(voice:string){this.voices.set(voice,{});for(const [source,key]of this.active)if(key===voice){try{source.stop()}catch{}}}
  async preview(bird:Species,settings:Settings){
    this.stop();const generation=this.generation;if(!await this.unlock()||generation!==this.generation||settings.muted||settings.volume<=0)return;
    if(bird!=='dove'){await this.play({name:'call',bird,voice:'preview',preview:true},settings);return}
    for(const [i,at]of [0,280,560].entries()){const timer=setTimeout(()=>{this.previewTimers.delete(timer);if(generation===this.generation)void this.play({name:'coo_note',bird,voice:'preview',cooLength:i===2?'long':'short'},settings)},at);this.previewTimers.add(timer)}
  }
  async play(event:SoundEvent,settings:Settings){
    if(event.name==='stop_all'){this.stop();return}
    if(event.name==='cancel_voice'||event.name==='forget_voice'){if(event.voice){this.cancelVoice(event.voice);if(event.name==='forget_voice'){this.voices.delete(event.voice);this.last.delete('hop:'+event.voice)}}return}
    // Legacy atlases must not reintroduce walking sounds.
    if(event.name==='step'||!this.enabled||settings.muted||settings.volume<=0||event.automatic&&!settings.autoCalls||!this.context)return;
    const generation=this.generation;if(event.voice&&!this.voices.has(event.voice))this.voices.set(event.voice,{});const voiceToken=event.voice?this.voices.get(event.voice):undefined;
    const name=event.name==='hop_land'?'step':event.name==='coo_note'?(event.cooLength==='long'?'dove-coo-long':'dove-call-1'):event.name==='call'?`${event.bird}-call-${1+Math.floor(Math.random()*3)}`:event.name;
    const now=this.context.currentTime,key=event.name==='hop_land'?'hop:'+event.voice:event.name;
    if(!event.preview&&event.name!=='coo_note'&&now-(this.last.get(key)??-99)<(key==='call'?2:.12))return;this.last.set(key,now);
    try{
      const buffer=await this.buffer(name);
      if(settings.muted||generation!==this.generation||event.voice&&voiceToken!==this.voices.get(event.voice))return;
      const source=this.context.createBufferSource(),gain=this.context.createGain();source.buffer=buffer;gain.gain.value=settings.volume;source.connect(gain);gain.connect(this.context.destination);source.onended=()=>{this.active.delete(source);source.disconnect();gain.disconnect()};this.active.set(source,event.voice);source.start();
    }catch{/* Audio remains optional when a browser or device refuses playback. */}
  }
  stop(){this.generation++;for(const timer of this.previewTimers)clearTimeout(timer);this.previewTimers.clear();for(const s of this.active.keys()){try{s.stop()}catch{}}this.active.clear()}
  dispose(){this.stop();this.buffers.clear();this.loading.clear();this.voices.clear();this.last.clear();this.enabled=false;void this.context?.close();this.context=undefined}
}
