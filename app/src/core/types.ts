export type Species = 'crow' | 'heron';
export type Language = 'zh-CN' | 'zh-TW' | 'en';
export type BirdState = 'idle'|'blink'|'walk'|'hop'|'takeoff'|'fly'|'land'|'look_around'|'preen'|'eat'|'call'|'pet_happy'|'dragged'|'sleep'|'wake_up'|'shiny_notice'|'shiny_excite'|'pickup_item'|'carry_item'|'showoff'|'gift_item'|'neck_extend'|'neck_hold'|'neck_retract'|'neck_super_extend'|'neck_super_hold'|'neck_super_retract'|'one_leg_stand'|'stare';
export interface Settings {
  volume:number; muted:boolean; autoCalls:boolean; bubbles:boolean; scale:number;
  activity:number; language:Language; background:'sage'|'sand'|'night';
  alwaysOnTop:boolean; nicknames:Record<Species,string>; birds:Species[];
}
export interface Treasure { kind:string; count:number; discoveredAt:string }
export interface SaveData { version:1; settings:Settings; collection:Treasure[] }
export interface Bubble { key:string; text:string; until:number }
export interface Bird {
  id:string; species:Species; x:number; y:number; direction:1|-1;
  state:BirdState; elapsed:number; duration:number; targetX:number;
  targetItem?:string; task?:'shiny'|'food'; speech?:Bubble;
  nextSpeech:number; nextCall:number; lastLine?:string; clicks:number; lastClick:number;
}
export interface Item { id:string; kind:string; type:'shiny'|'food'; x:number; y:number; claimedBy?:string }
export interface Effect { id:number; type:'heart'|'sparkle'|'note'; x:number; y:number; until:number }
export interface AnimationDef { file:string; frameWidth:number; frameHeight:number; frameCount:number; fps:number; loop:boolean; anchor:{x:number;y:number}; next:BirdState|null; soundFrames?:{frame:number;sound:string}[] }
export type Manifest=Record<Species,{animations:Record<BirdState,AnimationDef>}>;
export interface SoundEvent { name:string; bird?:Species }
