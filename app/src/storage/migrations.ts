import type {BirdProfile, Intentions, Species} from '../core/types';
export const baseIntentions=(species:Species):Intentions=>species==='crow'
  ?{food:.45,closeness:.4,exploration:.75,rest:.25}
  :{food:.5,closeness:.3,exploration:.4,rest:.6};
export function migrateProfiles(raw:unknown,species:Species[]):BirdProfile[]{
  const source=Array.isArray(raw)?raw:[],ids=new Set<string>();
  return species.map((s,i)=>{
    const p=source[i],base=baseIntentions(s);
    let id=typeof p?.id==='string'&&/^[\w-]{1,80}$/.test(p.id)?p.id:`saved-bird-${i+1}`;
    while(ids.has(id))id+='-copy';ids.add(id);
    const intentions={...base};
    for(const key of Object.keys(base) as (keyof Intentions)[]){const value=p?.intentions?.[key];if(typeof value==='number'&&Number.isFinite(value))intentions[key]=Math.max(0,Math.min(1,value))}
    return {id,species:s,intentions};
  });
}
