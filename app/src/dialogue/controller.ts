import type {NeedEvent} from '../core/needs';
import type {Bird} from '../core/types';
export type DialogueEvent='idle'|'click'|'repeat'|'pet'|'drag'|'drop'|'shiny'|'acquired'|'showoff'|'received'|'gift'|'gift_ack'|'food'|'food_fish'|'stare'|'sleep'|'wake'|'night_wake'|'meet'|'walk'|'crouch'|'takeoff'|'fly'|'land'|'habitat'|'photo'|'neck'|'super'|'retract'|'fish'|'oneleg'|'pair'|'fries_notice'|'fries_pickup'|'fries_escape'|'fries_lost'|'coo'|'echo'|'duplicate'|'morning'|'evening'|'care_water'|'care_stretch'|'care_eyes'|NeedEvent;
const priority=(event:string)=>event==='idle'||event==='stare'||event.startsWith('care_')||event.startsWith('needs_')?0:event.startsWith('thanks_')||event.startsWith('content_')?1:event==='neck'||event==='retract'?1:event==='pair'?2:3;
export class DialogueController {
  private history=new Map<string,string[]>();
  private pending=new Map<string,{at:number;run:()=>void}>();
  cancel(id:string){this.pending.delete(id)}
  forget(id:string){this.cancel(id);this.history.delete(id)}
  clear(){this.pending.clear()}
  tick(time:number){for(const [id,p] of this.pending)if(time>=p.at){this.pending.delete(id);p.run()}}
  speak(b:Bird,event:DialogueEvent,bank:string[],time:number,random:()=>number,text?:string,minimumSeconds=0){
    if(b.speech&&b.speech.until>time&&(time<(b.speech.minimumUntil??0)||priority(event)<priority(b.speech.key)))return false;
    if(priority(event)===0&&this.pending.has(b.id))return false;
    this.cancel(b.id);
    const recent=this.history.get(b.id)||[];let choices=bank.filter(x=>!recent.includes(x));
    if(!choices.length)choices=bank.filter(x=>x!==recent.at(-1));if(!choices.length)choices=bank;
    const chosen=text||choices[Math.floor(random()*choices.length)];if(!chosen)return false;
    const emit=()=>{this.history.set(b.id,[...recent,chosen].slice(-3));b.lastLine=chosen;b.speech={key:event,text:chosen,until:time+(event==='click'&&b.species==='heron'?.7:0)+Math.max(minimumSeconds,2.5,Math.min(6,2.3+[...chosen].length*.09)),...(minimumSeconds?{minimumUntil:time+minimumSeconds}:{})}};
    if(b.species==='heron'&&event==='click')this.pending.set(b.id,{at:time+.3+random()*.4,run:emit});else emit();
    return true;
  }
}
