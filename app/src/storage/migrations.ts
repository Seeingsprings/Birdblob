import type {BirdProfile, Intentions, Species,Point} from '../core/types';
import {cleanGreetings} from '../core/greetings';
export function normalizedPoint(raw:unknown):Point|undefined{
 if(!raw||typeof raw!=='object')return;const p=raw as Point;
 if(!Number.isFinite(p.x)||!Number.isFinite(p.y))return;
 return {x:Math.max(0,Math.min(1,p.x)),y:Math.max(0,Math.min(1,p.y))};
}
const intentions:Record<Species,Intentions>={crow:{food:.45,closeness:.4,exploration:.75,rest:.25},heron:{food:.5,closeness:.3,exploration:.4,rest:.6},gull:{food:.65,closeness:.35,exploration:.7,rest:.3},dove:{food:.4,closeness:.45,exploration:.35,rest:.45}};
export const baseIntentions=(species:Species):Intentions=>({...intentions[species]});
export function migrateProfiles(raw:unknown,species:Species[]):BirdProfile[]{
  const source=Array.isArray(raw)?raw:[],ids=new Set<string>();
  return species.map((s,i)=>{
    const p=source[i],base=baseIntentions(s);
    let id=typeof p?.id==='string'&&/^[\w-]{1,80}$/.test(p.id)?p.id:`saved-bird-${i+1}`;
    while(ids.has(id))id+='-copy';ids.add(id);
    const intentions={...base};
    for(const key of Object.keys(base) as (keyof Intentions)[]){const value=p?.intentions?.[key];if(typeof value==='number'&&Number.isFinite(value))intentions[key]=Math.max(0,Math.min(1,value))}
    return {id,species:s,intentions,roaming:['bottom','nearby','desktop'].includes(p?.roaming)?p.roaming:'bottom',perch:normalizedPoint(p?.perch),anchor:normalizedPoint(p?.anchor),greetings:cleanGreetings(p?.greetings)};
  });
}
