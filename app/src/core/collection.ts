import {treasures} from '../characters/config';
const ids=treasures.map(t=>t.id) as string[];
export function cleanCollectionOrder(raw:unknown):string[]{
  const supplied=Array.isArray(raw)?raw.filter((id):id is string=>typeof id==='string'&&ids.includes(id)):[];
  return [...new Set([...supplied,...ids])];
}
export function moveTreasure(order:string[],kind:string,target:string):string[]{
  const result=cleanCollectionOrder(order),from=result.indexOf(kind),to=result.indexOf(target);
  if(from<0||to<0||from===to)return result;
  result.splice(from,1);result.splice(to,0,kind);return result;
}
