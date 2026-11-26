import type {Bird,IntentionKey,Intentions} from './types';import {baseIntentions} from '../storage/migrations';
export function updateIntentions(b:Bird,dt:number){
 const base=baseIntentions(b.species);
 for(const key of Object.keys(base) as IntentionKey[])b.intentions[key]=Math.max(0,Math.min(1,b.intentions[key]+(base[key]-b.intentions[key])*dt/180));
 if(['walk','fly','hop'].includes(b.state))b.intentions.rest=Math.min(1,b.intentions.rest+dt*.002);
 if(b.state==='sleep'||b.state==='crouch_hold')b.intentions.rest=Math.max(0,b.intentions.rest-dt*.018);
}
export function satisfy(values:Intentions,key:IntentionKey){values[key]=Math.max(0,values[key]-.45)}
export function intentionWeight(b:Bird,state:string){
 if(state==='sleep'||state==='crouch_down')return .8+b.intentions.rest*.4;
 if(['walk','takeoff','neck_extend','neck_super_extend'].includes(state))return .8+b.intentions.exploration*.4;
 return 1;
}
