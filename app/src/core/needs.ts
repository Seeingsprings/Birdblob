import type {Bird,IntentionKey} from './types';import {baseIntentions} from '../storage/migrations';import {satisfy} from './motivation';
export type NeedEvent=`needs_${IntentionKey}`|`thanks_${IntentionKey}`|`content_${IntentionKey}`;
type Action={key:IntentionKey;user:boolean;interested:boolean};
const keys:IntentionKey[]=['food','closeness','exploration','rest'];
export function interested(b:Bird,key:IntentionKey){return b.intentions[key]>=Math.max(.2,baseIntentions(b.species)[key]*.75)}
/** Transient active-time state only. No persisted deadlines or offline pressure. */
export class Needs {
 private clock=0;private nextRequest=60;private requests=new Map<string,number>();private lastBird?:string;
 private actions=new Map<string,Action>();private feedback=new Map<string,{event:NeedEvent;until:number}>();private feedbackAt=new Map<string,number>();
 begin(b:Bird,key:IntentionKey,user:boolean){this.actions.set(b.id,{key,user,interested:interested(b,key)})}
 cancel(id:string){this.actions.delete(id);this.feedback.delete(id)}
 forget(id:string){this.cancel(id);for(const key of this.requests.keys())if(key.startsWith(id+':'))this.requests.delete(key);for(const key of this.feedbackAt.keys())if(key.startsWith(id+':'))this.feedbackAt.delete(key)}
 clearFeedback(){this.feedback.clear()}
 complete(b:Bird,key:IntentionKey,source?:boolean){
  const action=this.actions.get(b.id);if(source===undefined&&action?.key!==key)return false;
  this.actions.delete(b.id);const wanted=action?.key===key?action.interested:interested(b,key),token=b.id+':'+key;
  satisfy(b.intentions,key);
  if(wanted&&this.clock>=(this.feedbackAt.get(token)??0)){
   this.feedback.set(b.id,{event:`${source??action!.user?'thanks':'content'}_${key}`,until:this.clock+20});this.feedbackAt.set(token,this.clock+60);
  }
  return true;
 }
 advance(dt:number,birds:Bird[],bubbles:boolean,available:(b:Bird)=>boolean,emit:(b:Bird,event:NeedEvent)=>boolean){
  this.clock+=dt;
  if(!bubbles){this.feedback.clear();this.nextRequest=Math.max(this.nextRequest,this.clock+60);return}
  for(const [id,pending]of this.feedback){const b=birds.find(b=>b.id===id);if(!b||this.clock>=pending.until){this.feedback.delete(id);continue}if(available(b)&&emit(b,pending.event)){this.feedback.delete(id);return}}
  if(this.clock<this.nextRequest)return;
  const start=Math.max(0,birds.findIndex(b=>b.id===this.lastBird)+1),ordered=[...birds.slice(start),...birds.slice(0,start)];
  for(const b of ordered){if(!available(b))continue;const key=keys.filter(key=>interested(b,key)&&this.clock>=(this.requests.get(b.id+':'+key)??0)).sort((a,c)=>b.intentions[c]-b.intentions[a])[0];if(!key)continue;
   if(emit(b,`needs_${key}`)){this.lastBird=b.id;this.requests.set(b.id+':'+key,this.clock+900);this.nextRequest=this.clock+300;return}
  }
 }
}
