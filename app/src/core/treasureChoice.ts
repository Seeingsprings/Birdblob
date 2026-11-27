import {treasures} from '../characters/config';
import type {Treasure} from './types';
/** Unseen kinds get two tickets, owned kinds one; there is no rarity tier. */
export function chooseTreasure(collection:Treasure[],random:()=>number):string{
 const owned=new Set(collection.map(t=>t.kind)),weights=treasures.map(t=>owned.has(t.id)?1:2);
 let ticket=Math.max(0,Math.min(1,random()))*weights.reduce((a,b)=>a+b,0);
 for(let i=0;i<treasures.length;i++){ticket-=weights[i];if(ticket<0)return treasures[i].id}
 return treasures.at(-1)!.id;
}
