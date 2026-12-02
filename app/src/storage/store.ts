import type { SaveData, Settings, Treasure } from '../core/types';
import { treasures, speciesList, defaultNicknames, defaultName } from '../characters/config';
import {migrateProfiles} from './migrations';
import {cleanCollectionOrder} from '../core/collection';
import {fallDefaults} from '../core/fall';
export const STORAGE_KEY='bird.exe.v2';
export const LEGACY_KEY='bird.exe.v1';
export const defaults:Settings={...fallDefaults,needsEnabled:false,careReminders:false,volume:0.2,muted:false,autoCalls:true,bubbles:true,scale:3,activity:0.6,language:'zh-CN',background:'sage',uiSize:'standard',habitat:'simple',alwaysOnTop:true,nicknames:{...defaultNicknames},birds:['crow','heron'],autoTreasure:true,collectionOrder:cleanCollectionOrder(null)};
const clamp=(n:unknown,min:number,max:number,fallback:number)=>typeof n==='number'&&Number.isFinite(n)?Math.min(max,Math.max(min,n)):fallback;
export function cleanSave(raw:unknown):SaveData {
  const obj=(raw&&typeof raw==='object'?raw:{}) as Partial<SaveData>;
  const s=(obj.settings&&typeof obj.settings==='object'?obj.settings:{}) as Partial<Settings>;
  const language=['zh-CN','zh-TW','en'].includes(String(s.language))?s.language!:'zh-CN';
  const settings:Settings={...defaults,...s,volume:clamp(s.volume,0,1,.2),scale:Math.round(clamp(s.scale,2,4,3)),activity:clamp(s.activity,0,1,.6),
    muted:typeof s.muted==='boolean'?s.muted:false,autoCalls:typeof s.autoCalls==='boolean'?s.autoCalls:true,bubbles:typeof s.bubbles==='boolean'?s.bubbles:true,
    uiSize:s.uiSize==='large'?'large':'standard',
    fallStrength:clamp(s.fallStrength,0,1,fallDefaults.fallStrength),fallBounce:clamp(s.fallBounce,0,1,fallDefaults.fallBounce),
    autoTreasure:typeof s.autoTreasure==='boolean'?s.autoTreasure:true,
    needsEnabled:typeof s.needsEnabled==='boolean'?s.needsEnabled:false,
    careReminders:typeof s.careReminders==='boolean'?s.careReminders:false,
    collectionOrder:cleanCollectionOrder(s.collectionOrder),
    habitat:['simple','wetland','woodland'].includes(String(s.habitat))?s.habitat!:'simple',
    alwaysOnTop:typeof s.alwaysOnTop==='boolean'?s.alwaysOnTop:true,
    language,
    background:['sage','sand','night'].includes(String(s.background))?s.background!:'sage',
    nicknames:Object.fromEntries(speciesList.map(kind=>[kind,String(s.nicknames?.[kind]||defaultName(kind,language)).slice(0,16)])) as Settings['nicknames'],
    birds:Array.isArray(s.birds)?s.birds.filter((x)=>speciesList.includes(x)).slice(0,6):['crow','heron']};
  // Empty is intentional; a corrupt nonempty list falls back to the defaults.
  if(Array.isArray(s.birds)&&s.birds.length&&!settings.birds.length)settings.birds=['crow','heron'];
  const seen=new Set<string>();
  const collection:Treasure[]=[];
  if(Array.isArray(obj.collection))for(const t of obj.collection){
    if(t&&treasures.some(x=>x.id===t.kind)&&!seen.has(t.kind)&&Number.isFinite(t.count)&&t.count>=1){
      const date=typeof t.discoveredAt==='string'?Date.parse(t.discoveredAt):NaN;
      seen.add(t.kind);collection.push({kind:t.kind,count:Math.min(999999,Math.floor(t.count)),...(Number.isFinite(date)?{discoveredAt:new Date(date).toISOString()}:{})});
    }
  }
  return {version:2,settings,collection,profiles:migrateProfiles(obj.profiles,settings.birds)};
}
export function loadSave(storage:Pick<Storage,'getItem'>|undefined):SaveData{
  for(const key of [STORAGE_KEY,LEGACY_KEY])try{const raw=storage?.getItem(key);if(raw){const parsed=JSON.parse(raw);if(parsed&&typeof parsed==='object'&&(parsed.version===1||parsed.version===2)&&parsed.settings&&typeof parsed.settings==='object'&&Array.isArray(parsed.collection))return cleanSave(parsed)}}catch{/* Try preserved legacy data. */}
  return cleanSave(null);
}
export function saveData(storage:Pick<Storage,'setItem'>|undefined,data:SaveData):boolean{try{storage?.setItem(STORAGE_KEY,JSON.stringify(cleanSave(data)));return !!storage}catch{return false}}
export function collect(collection:Treasure[],kind:string):Treasure[]{
  if(!treasures.some(t=>t.id===kind))return collection;
  const existing=collection.find(t=>t.kind===kind);
  return existing?collection:[...collection,{kind,count:1}];
}
