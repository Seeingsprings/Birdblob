import type {Bird,Item} from './types';import {fitRoamingPoint,reachable,type RoamingSpace} from './roaming';
export interface FrySession {item:string;birds:string[];arrival:Record<string,number>;noticeUntil:number;phase:'approach'|'pickup'|'escape'|'eat';winner?:string}
export const rushSpeed=(b:Bird)=>b.species==='gull'?190:175;
export function canRush(b:Bird,item:Item,space:RoamingSpace,time:number){
 return ['gull','crow'].includes(b.species)&&!b.manual&&!b.fall&&b.altitude<.01&&!b.targetItem&&time>=(b.interactionUntil??0)&&time>=(b.speech?.minimumUntil??0)&&['idle','blink','walk','look_around','preen','call','stare'].includes(b.state)&&reachable(b,item,space);
}
export function escapePoint(b:Bird,space:RoamingSpace,fromX:number){
 const away=b.x>=fromX?1:-1,a=fitRoamingPoint(b,{x:b.x+away*120,y:b.surfaceY},space),other=fitRoamingPoint(b,{x:b.x-away*120,y:b.surfaceY},space);
 return Math.abs(a.x-b.x)>=Math.abs(other.x-b.x)?a:other;
}
