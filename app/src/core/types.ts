import type {BirdCommand,Flight} from './motion';
import type {Fall} from './fall';
import type {GreetingMarks} from './greetings';
import type {CooLength} from './coo';
export type Species = 'crow' | 'heron' | 'gull' | 'dove';
export type Language = 'zh-CN' | 'zh-TW' | 'en';
export type RoamingMode='bottom'|'nearby'|'desktop';
export interface Point {x:number;y:number}
export type BirdState = 'crouch_down'|'crouch_hold'|'stand_up'|'idle'|'blink'|'walk'|'hop'|'takeoff'|'fly'|'land'|'look_around'|'preen'|'eat'|'call'|'pet_happy'|'dragged'|'sleep'|'wake_up'|'shiny_notice'|'shiny_excite'|'pickup_item'|'carry_item'|'showoff'|'gift_item'|'neck_extend'|'neck_hold'|'neck_retract'|'neck_super_extend'|'neck_super_hold'|'neck_super_retract'|'one_leg_stand'|'stare'|'run'|'fries_pickup'|'fries_escape'|'coo';
export interface Settings {
  volume:number; muted:boolean; autoCalls:boolean; bubbles:boolean; scale:number;
  activity:number; language:Language; background:'sage'|'sand'|'night';
  alwaysOnTop:boolean; birds:Species[];
  uiSize:'standard'|'large'; habitat:'simple'|'wetland'|'woodland';
  autoTreasure:boolean; collectionOrder:string[]; careReminders:boolean; needsEnabled:boolean;
  fallStrength:number;fallBounce:number;
}
export interface Treasure { kind:string; count:number; discoveredAt?:string }
export type IntentionKey='food'|'closeness'|'exploration'|'rest';
export type Intentions=Record<IntentionKey,number>;
export interface BirdProfile {id:string;species:Species;nickname?:string;intentions:Intentions;roaming:RoamingMode;perch?:Point;anchor?:Point;greetings?:GreetingMarks}
export interface SaveData { version:1|2; settings:Settings; collection:Treasure[]; profiles?:BirdProfile[] }
export interface Bubble { key:string; text:string; until:number; minimumUntil?:number }
export interface Bird {
  id:string; species:Species; nickname?:string; x:number; y:number; direction:1|-1;
  state:BirdState; elapsed:number; duration:number; targetX:number;
  /** y is the shared rendered foot position: surfaceY - altitude. */
  surfaceY:number;altitude:number;targetY:number;roaming:RoamingMode;perch:Point;anchor:Point;
  fall?:Fall;hop?:Flight;hopsRemaining?:number;
  targetItem?:string; task?:'shiny'|'food'; speech?:Bubble;
  nextSpeech:number; nextCall:number; lastLine?:string; clicks:number; lastClick:number;
  intentions:Intentions;pendingCommand?:BirdCommand;manual?:boolean;flight?:Flight;landFrom?:number;wasDragged?:boolean;nextGift?:number;interactionUntil?:number;
  greetings:GreetingMarks;cooLength?:CooLength;
}
export interface Item { id:string; kind:string; type:'shiny'|'food'; x:number; y:number; claimedBy?:string; origin?:'user'|'ambient' }
export interface DisplayGift {id:string;owner:string;kind:string;x:number;y:number;until:number}
export interface Effect { id:number; type:'heart'|'sparkle'|'note'; x:number; y:number; until:number }
export interface AnimationDef { file:string; frameWidth:number; frameHeight:number; frameCount:number; fps:number; loop:boolean; anchor:{x:number;y:number}; next:BirdState|null; soundFrames?:{frame:number;sound:string}[] }
export type Manifest=Record<Species,{animations:Record<BirdState,AnimationDef>}>;
export interface SoundEvent { name:string; bird?:Species;voice?:string;cooLength?:CooLength;automatic?:boolean;preview?:boolean }
