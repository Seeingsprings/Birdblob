import {Needs} from './needs';
import {CareReminders} from './careReminders';
import {AmbientCalls} from './ambientCalls';
import {updateIntentions,intentionWeight} from './motivation';
import {createFall,advanceFall} from './fall';
import {chooseTreasure} from './treasureChoice';
import {CooRhythms} from './coo';
import {greetingDue} from './greetings';
import {cleanNickname} from './nicknames';
import {AmbientTreasure} from './ambientTreasure';
import {canRush,rushSpeed,escapePoint,type FrySession} from './fries';
import {fitPoint,roamingPoint,reachable,itemPoint,fitRoamingPoint,birdMargin} from './roaming';
import type {RoamingMode} from './types';
import type {DisplayGift} from './types';
import {flightPlan,flightPoint,hopPoint,type BirdCommand} from './motion';
import {DialogueController, type DialogueEvent} from '../dialogue/controller';
import {baseIntentions} from '../storage/migrations';
import { characters, foods, treasures, canEat, speciesList, defaultName } from '../characters/config';
import {specialActions,type SpecialAction} from '../characters/capabilities';
import { lines, dictionaries } from '../dialogue';
import { collect } from '../storage/store';
import type { Bird, BirdState, Effect, Item, Manifest, SaveData, Settings, SoundEvent, Species } from './types';

const limit=(v:number,a:number,b:number)=>Math.min(Math.max(v,a),Math.max(a,b));
const defaultTimes:Partial<Record<BirdState,number>>={blink:.5,hop:.75,preen:1.8,eat:1.5,call:.8,pet_happy:1.5,look_around:1.5,shiny_notice:.6,shiny_excite:.7,pickup_item:.6,carry_item:1,showoff:2,gift_item:1,neck_extend:1.15,neck_retract:1.15,neck_super_extend:1.15,takeoff:.7,land:.5,wake_up:1};
const interactive=new Set<BirdState>(['hop','crouch_down','crouch_hold','stand_up','takeoff','dragged','pet_happy','eat','pickup_item','carry_item','showoff','gift_item','neck_extend','neck_hold','neck_retract','neck_super_extend','neck_super_hold','neck_super_retract']);
type Scheduled={at:number;birds:string[];kind?:'fries';run:()=>void};
export class Engine {
  private needs=new Needs();
  private advanceNeeds(dt:number){if(this.settings.needsEnabled)this.needs.advance(dt,this.birds,this.settings.bubbles,b=>this.idleForCompany(b),(b,event)=>this.say(b,event,undefined,2.5))}
  private care=new CareReminders();companyBlocked=false;
  private advanceCare(dt:number){this.care.advance(dt,this.settings.careReminders,this.settings.bubbles,this.birds.filter(b=>this.idleForCompany(b)).map(b=>b.id),(id,kind)=>this.say(this.birds.find(b=>b.id===id)!,'care_'+kind as DialogueEvent))}
  private ambientCalls=new AmbientCalls(()=>this.random());
  private idleForCompany(b:Bird){return !this.companyBlocked&&!b.manual&&!b.fall&&!b.targetItem&&!this.coo.has(b.id)&&!this.fryFor(b.id)&&b.altitude<.01&&this.time>=(b.interactionUntil??0)&&!this.scheduled.some(s=>s.birds.includes(b.id))&&!(b.speech&&b.speech.until>this.time)&&['idle','blink','look_around','stare','one_leg_stand'].includes(b.state)}
  private advanceCalls(){const id=this.ambientCalls.advance(this.time,this.settings.autoCalls,this.birds.map(b=>b.id),id=>{const b=this.birds.find(b=>b.id===id)!;return this.idleForCompany(b)&&!this.coo.busy});if(!id)return;const b=this.birds.find(b=>b.id===id)!;if(b.species==='dove'){if(this.coo.ambient(id,this.time,this.random))this.enter(b,'coo',Infinity)}else this.enter(b,'call')}
  callBird(id:string){const b=this.birds.find(b=>b.id===id);if(!b||b.state==='dragged')return false;if(b.species==='dove')return this.special(id,'coo');this.command(id,'call');return true}
  private coo=new CooRhythms();
  private cancelCoo(b:Bird,keepInput=false){this.coo.cancel(b.id,keepInput);this.onSound({name:'cancel_voice',voice:b.id});if(b.state==='coo')this.enter(b,'idle',1)}
  private advanceCoo(){for(const event of this.coo.advance(this.time)){const b=this.birds.find(b=>b.id===event.bird);if(!b)continue;if(event.kind==='start')this.say(b,event.echo?'echo':'coo');if(event.kind==='beat'){this.enter(b,'coo',event.duration+.12);b.cooLength=event.length;this.onSound({name:'coo_note',bird:'dove',voice:b.id,cooLength:event.length});this.effects.push({id:++this.counter,type:'note',x:b.x,y:b.y-45*this.scale,until:this.time+.6})}if(event.kind==='done'&&b.state==='coo')this.enter(b,'idle',1)}}
  private nextGreetingCheck=0;private nextGreetingAt=0;
  private advanceGreetings(){
    if(!this.settings.bubbles||this.time<this.nextGreetingCheck||this.time<this.nextGreetingAt)return;
    this.nextGreetingCheck=this.time+1;const date=this.now();
    for(const b of this.birds){
      const due=greetingDue(b.greetings,date);if(!due||b.manual||b.fall||b.targetItem||this.coo.has(b.id)||this.fryFor(b.id)||b.altitude>.01||this.time<(b.interactionUntil??0)||this.scheduled.some(s=>s.birds.includes(b.id))||b.speech&&b.speech.until>this.time||!['idle','blink','look_around','stare','one_leg_stand'].includes(b.state))continue;
      if(this.say(b,due.kind,undefined,2.5)){b.greetings[due.kind]=due.key;this.nextGreetingAt=(b.speech?.until??this.time+2.5)+1;this.persist();break}
    }
  }
  private frySessions=new Map<string,FrySession>();
  private fryFor(id:string){return [...this.frySessions.values()].find(s=>s.birds.includes(id))}
  private cancelFries(id:string){
    const session=this.fryFor(id);if(!session)return;this.frySessions.delete(session.item);
    const item=this.items.find(i=>i.id===session.item);if(item)item.claimedBy=undefined;
    this.scheduled=this.scheduled.filter(s=>s.kind!=='fries'||!s.birds.includes(id));
    for(const key of session.birds){const bird=this.birds.find(b=>b.id===key);if(!bird)continue;bird.targetItem=undefined;bird.task=undefined;bird.manual=false;if(bird.speech?.key.startsWith('fries_'))bird.speech=undefined;this.enter(bird,'idle',1)}
  }
  private findFries(){
    for(const item of this.items.filter(i=>i.kind==='fries'&&!i.claimedBy)){
      const participants=(['gull','crow'] as const).flatMap(species=>this.birds.filter(b=>b.species===species&&canRush(b,item,this,this.time)&&!this.fryFor(b.id)&&!this.scheduled.some(s=>s.kind==='fries'&&s.birds.includes(b.id))).sort((a,b)=>Math.hypot(a.x-item.x,a.surfaceY-item.y)-Math.hypot(b.x-item.x,b.surfaceY-item.y)).slice(0,1));if(!participants.length)continue;
      const session:FrySession={item:item.id,birds:participants.map(b=>b.id),arrival:{},noticeUntil:this.time+1.2,phase:'approach'};
      for(const b of participants){this.interrupt(b);b.targetItem=item.id;b.task='food';b.targetX=item.x;b.targetY=item.y;b.direction=item.x>=b.x?1:-1;session.arrival[b.id]=this.time+Math.hypot(b.x-item.x,b.surfaceY-item.y)/rushSpeed(b);this.enter(b,'run',Infinity);this.say(b,'fries_notice',undefined,1.2)}
      item.claimedBy='fries:'+item.id;this.frySessions.set(item.id,session);
    }
  }
  private advanceFries(){
    for(const session of [...this.frySessions.values()]){
      const item=this.items.find(i=>i.id===session.item),birds=session.birds.map(id=>this.birds.find(b=>b.id===id)).filter((b):b is Bird=>!!b);
      if(!item||birds.length!==session.birds.length){this.cancelFries(session.birds[0]);continue}
      if(session.phase==='approach'){
        const arrived=birds.filter(b=>Math.hypot(b.x-item.x,b.surfaceY-item.y)<.1).sort((a,b)=>(session.arrival[a.id]-session.arrival[b.id])||(a.species==='gull'?-1:1));
        const winner=arrived[0];if(!winner)continue;session.winner=winner.id;session.phase='pickup';item.claimedBy=winner.id;
        for(const b of birds)if(b!==winner){b.targetItem=undefined;b.task=undefined;this.enter(b,'run',Infinity)}
        this.enter(winner,'fries_pickup',.6);this.sound('peck');
        const at=Math.max(this.time,session.noticeUntil),ids=[...session.birds];
        // On very short windows, show the loser after the winner has been readable.
        for(const b of [winner,...birds.filter(b=>b!==winner)])this.scheduled.push({at:at+(b!==winner&&this.height<230?3:0),birds:ids,kind:'fries',run:()=>this.say(b,b===winner?'fries_pickup':'fries_lost',undefined,2.5)});
      }
      const winner=birds.find(b=>b.id===session.winner);if(!winner)continue;
      item.x=winner.x;item.y=winner.surfaceY;
      for(const loser of birds.filter(b=>b!==winner))if(session.phase==='escape'||session.phase==='pickup'){
        const p=fitRoamingPoint(loser,{x:winner.x-winner.direction*35,y:winner.surfaceY},this);loser.targetX=p.x;loser.targetY=p.y;
      }
    }
  }
  private ambientTreasure:AmbientTreasure;private lastFinder?:string;private restoredPerches=new Map<string,{x:number;y:number}>();private recalled=new Set<string>();private relocated=new Set<string>();
  gifts:DisplayGift[]=[];private nextAutosave=10;
  birds:Bird[]=[];items:Item[]=[];effects:Effect[]=[];time=0;width=1000;height=460;private pauseReasons=new Set<string>();
  get paused(){return this.pauseReasons.size>0}
  set paused(value:boolean){this.setPaused('legacy',value)}
  setPaused(reason:string,value:boolean){if(value&&!this.pauseReasons.has(reason)){this.needs.clearFeedback();this.care.pause();this.birds.forEach(b=>this.cancelCoo(b));if(reason==='hidden'){for(const b of this.birds){this.cancelFries(b.id);if(b.speech?.key.startsWith('fries_'))b.speech=undefined}this.scheduled=this.scheduled.filter(s=>s.kind!=='fries')}}if(value)this.pauseReasons.add(reason);else this.pauseReasons.delete(reason)}
  settings:Settings;collection:SaveData['collection'];manifest?:Manifest;
  onSound:(event:SoundEvent)=>void=()=>{};onSave:(data:SaveData)=>void=()=>{};
  private dialogue=new DialogueController();private counter=0;private scheduled:Scheduled[]=[];private pairAt=30;private dayHour=12;
  constructor(data:SaveData,public random:()=>number=Math.random,public now:()=>Date=()=>new Date()){
    this.ambientTreasure=new AmbientTreasure(random);
    this.settings=structuredClone(data.settings);this.collection=structuredClone(data.collection);
    this.dayHour=this.now().getHours();data.settings.birds.forEach((s,i)=>{const b=this.addBird(s,false)!;const profile=data.profiles?.[i];if(profile){b.id=profile.id;b.nickname=profile.nickname;b.intentions={...profile.intentions};b.greetings={...profile.greetings};b.roaming=profile.roaming||'bottom';if(profile.perch){const p=fitPoint({x:profile.perch.x*this.width,y:profile.perch.y*this.ground},this,b.roaming);b.x=p.x;b.y=b.surfaceY=p.y;b.targetX=p.x;b.targetY=p.y;b.perch={...profile.perch};this.restoredPerches.set(b.id,{...profile.perch});b.anchor=profile.anchor?{...profile.anchor}:{...b.perch}}}});
  }
  get ground(){return Math.max(86,this.height-28)}
  get scale(){return Math.max(1,Math.min(this.settings.scale,Math.floor((this.width-16)/92),Math.floor((this.ground-8)/86)))}
  get margin(){return birdMargin*this.scale}
  private range(a:number,b:number){return a+this.random()*(b-a)}
  private sound(name:string,bird?:Species,voice?:string,automatic=false){this.onSound({name,bird,voice,automatic})}
  snapshot():SaveData{this.settings.birds=this.birds.map(b=>b.species);return {version:2,settings:structuredClone(this.settings),collection:structuredClone(this.collection),profiles:this.birds.map(b=>({id:b.id,species:b.species,...(b.nickname?{nickname:b.nickname}:{}),intentions:{...b.intentions},roaming:b.roaming,perch:{...b.perch},anchor:{...b.anchor},greetings:{...b.greetings}}))}}
  private persist(){this.settings.birds=this.birds.map(b=>b.species);this.onSave(this.snapshot())}
  setSettings(patch:Partial<Settings>){if(patch.needsEnabled!==undefined&&patch.needsEnabled!==this.settings.needsEnabled){this.needs=new Needs();this.birds.forEach(b=>{if(b.speech&&/^(needs|thanks|content)_/.test(b.speech.key))b.speech=undefined})}if(patch.language||patch.bubbles===false)this.needs.clearFeedback();if(patch.language||patch.bubbles===false){this.dialogue.clear();this.birds.forEach(b=>b.speech=undefined)}if(patch.autoCalls===false){for(const b of this.birds)if(b.state==='call'&&!b.manual)this.interrupt(b)}if(patch.autoCalls===false)for(const id of this.coo.automaticBirds()){const b=this.birds.find(b=>b.id===id);if(b)this.cancelCoo(b)}const sizeChanged=patch.scale!==undefined&&patch.scale!==this.settings.scale;this.settings={...this.settings,...patch};if(patch.muted===true||patch.volume===0)this.sound('stop_all');if(!this.settings.bubbles)this.birds.forEach(b=>b.speech=undefined);if(sizeChanged)this.resize(this.width,this.height,true);this.persist()}
  private remember(b:Bird){b.perch={x:b.x/this.width,y:b.surfaceY/this.ground}}
  private landed(b:Bird){this.remember(b);const moved=this.relocated.delete(b.id),recalled=this.recalled.delete(b.id);if(moved||recalled)b.anchor={...b.perch};this.persist()}
  private startLanding(b:Bird){b.fall=createFall(b.altitude);this.enter(b,'land',b.fall.settled?undefined:Infinity);if(b.fall.settled){b.fall=undefined;this.landed(b)}}
  private startHop(b:Bird,count=1){
    const p=roamingPoint(b,this,this.random),dx=p.x-b.x,dy=p.y-b.surfaceY,distance=Math.hypot(dx,dy),step=Math.min(distance,characters[b.species].hopStep),ratio=distance>0?step/distance:0;
    const endY=b.surfaceY+dy*ratio,top=Math.min(this.ground,85*this.scale+8);
    b.hop={startX:b.x,startY:b.surfaceY,endX:b.x+dx*ratio,endY,ground:this.ground,lift:Math.max(0,Math.min(characters[b.species].hopLift,Math.min(b.surfaceY,endY)-top))};b.hopsRemaining=count-1;b.direction=dx>=0?1:-1;this.enter(b,'hop',.7);
  }
  setRoaming(id:string,mode:RoamingMode){const b=this.birds.find(b=>b.id===id);if(!b||!['bottom','nearby','desktop'].includes(mode))return;this.restoredPerches.delete(b.id);this.interrupt(b);b.roaming=mode;const p=fitPoint({x:b.x,y:b.y},this,mode);b.x=p.x;b.surfaceY=p.y;b.altitude=Math.max(0,p.y-b.y);b.y=p.y-b.altitude;b.targetX=b.x;b.targetY=p.y;this.remember(b);b.anchor={...b.perch};if(b.altitude>0)this.startLanding(b);else b.fall=undefined;this.persist()}
  setAllNearby(){for(const b of this.birds)this.setRoaming(b.id,'nearby')}
  special(id:string,action:SpecialAction):boolean{
    const b=this.birds.find(b=>b.id===id);if(!b||!specialActions[b.species].includes(action))return false;
    if(action==='shiny'||action==='fries')return !!this.spawnNear(action==='shiny'?'shiny':'food',action==='fries'?'fries':undefined,b.id);
    if(action==='neck'){this.neck(id,true);return true}
    this.interrupt(b,true);for(const other of this.birds)if(other!==b&&this.coo.has(other.id))this.cancelCoo(other);
    return this.coo.ambient(id,this.time,this.random,false);
  }
  recall(id:string){const b=this.birds.find(b=>b.id===id);if(!b)return;this.interrupt(b);this.recalled.add(b.id);b.manual=true;b.surfaceY=this.ground;b.altitude=Math.max(0,this.ground-b.y);b.targetX=b.x;b.targetY=this.ground;this.startLanding(b);b.wasDragged=false}
  resize(width:number,height:number,force=false){
    const oldWidth=this.width,oldGround=this.ground,newWidth=Math.max(190,width),newHeight=Math.max(190,height);if(!force&&this.width===newWidth&&this.height===newHeight&&!this.restoredPerches.size)return;
    this.width=newWidth;this.height=newHeight;
    this.birds.forEach(b=>{
      const saved=this.restoredPerches.get(b.id),anchor=fitPoint({x:b.anchor.x*this.width,y:b.anchor.y*this.ground},this,b.roaming);
      b.anchor={x:anchor.x/this.width,y:anchor.y/this.ground};
      const p=fitRoamingPoint(b,saved?{x:saved.x*this.width,y:saved.y*this.ground}:{x:b.x/oldWidth*this.width,y:b.y/oldGround*this.ground},this);
      this.interrupt(b);b.x=p.x;b.y=b.surfaceY=p.y;b.altitude=0;b.fall=undefined;b.targetX=p.x;b.targetY=p.y;this.remember(b);
    });
    this.restoredPerches.clear();
    for(const i of [...this.items,...this.gifts]){const p=fitPoint({x:i.x/oldWidth*this.width,y:i.y/oldGround*this.ground},this,'desktop');i.x=p.x;i.y=p.y}
  }
  addBird(species:Species,persist=true){
    if(this.birds.length>=6)return;
    const x=limit(this.width*(this.birds.length%2===0?.26:.74)+this.range(-20,20),this.margin,this.width-this.margin);
    let id:string;do{id='bird-'+(++this.counter)}while(this.birds.some(b=>b.id===id));
    const b:Bird={id,greetings:{},intentions:baseIntentions(species),species,x,y:this.ground,direction:1,state:'idle',elapsed:0,duration:this.range(2,5),targetX:x,targetY:this.ground,surfaceY:this.ground,altitude:0,roaming:'bottom',perch:{x:x/this.width,y:1},anchor:{x:x/this.width,y:1},nextSpeech:this.range(45,120),nextCall:this.range(30,70),clicks:0,lastClick:-100};
    b.roaming='nearby';this.birds.push(b);if(persist)this.persist();return b;
  }
  birdName(b:Bird){return b.nickname??defaultName(b.species,this.settings.language)}
  renameBird(id:string,value:string){const b=this.birds.find(b=>b.id===id),nickname=cleanNickname(value);if(!b||b.nickname===nickname)return;b.nickname=nickname;this.persist()}
  removeBird(id:string){const b=this.birds.find(b=>b.id===id);if(!b)return;this.recalled.delete(id);this.relocated.delete(id);this.restoredPerches.delete(id);this.gifts=this.gifts.filter(g=>g.owner!==id);this.dialogue.forget(b.id);this.needs.forget(b.id);this.cancelCoo(b);this.onSound({name:'forget_voice',voice:b.id});this.cancelTask(b);this.birds=this.birds.filter(b=>b.id!==id);this.scheduled=this.scheduled.filter(s=>!s.birds.includes(id));this.ambientCalls.advance(this.time,this.settings.autoCalls,this.birds.map(b=>b.id),()=>false);if(!this.birds.length){this.items=[];this.effects=[];this.care=new CareReminders()}this.persist()}
  switchBird(id:string,species:Species){const b=this.birds.find(b=>b.id===id);if(!b||!speciesList.includes(species))return;this.interrupt(b);this.gifts=this.gifts.filter(g=>g.owner!==id);b.species=species;b.intentions=baseIntentions(b.species);this.enter(b,'idle');this.persist()}
  say(b:Bird,event:DialogueEvent,text?:string,minimumSeconds=0){
    if(!this.settings.bubbles)return false;
    return this.dialogue.speak(b,event,lines(this.settings.language,b.species,event),this.time,this.random,text,minimumSeconds);
  }
  private enter(b:Bird,state:BirdState,duration?:number){
    if(state!=='coo')b.cooLength=undefined;
    b.state=state;b.elapsed=0;if(state==='land')b.landFrom=b.y;
    if(state==='stare')this.say(b,'stare');if(state==='crouch_down')this.say(b,'crouch');if(state==='takeoff')this.say(b,'takeoff');
    const anim=this.manifest?.[b.species].animations[state];
    b.duration=duration??(anim&&!anim.loop?anim.frameCount/anim.fps:defaultTimes[state]??this.range(3,7));
    if(state==='sleep'){b.duration=this.range(10,25);this.say(b,'sleep')}
    if(state==='one_leg_stand')this.say(b,'oneleg');
    // Manifest frame events own autonomous call playback.
    if(state==='neck_extend')this.say(b,'neck');
    if(state==='neck_super_extend')this.say(b,'neck');
  }
  private cancelTask(b:Bird){this.cancelFries(b.id);for(const i of this.items)if(i.claimedBy===b.id)i.claimedBy=undefined;b.targetItem=undefined;b.task=undefined}
  private interrupt(b:Bird,byUser=false,keepCooInput=false){this.needs.cancel(b.id);this.cancelCoo(b,keepCooInput);if(byUser)b.interactionUntil=this.time+2;this.recalled.delete(b.id);this.dialogue.cancel(b.id);this.cancelTask(b);this.scheduled=this.scheduled.filter(s=>!s.birds.includes(b.id));b.speech=undefined;b.pendingCommand=undefined;b.manual=false;b.flight=undefined;b.hop=undefined;b.hopsRemaining=0;b.fall=b.altitude>.01?createFall(b.altitude):undefined;this.enter(b,'idle')}
  click(id:string,x?:number){const b=this.birds.find(b=>b.id===id);if(!b)return;const sleeping=b.state==='sleep';this.interrupt(b,true,b.species==='dove'&&!sleeping);b.clicks=this.time-b.lastClick<1?b.clicks+1:1;b.lastClick=this.time;if(x!==undefined)b.direction=x>=b.x?1:-1;this.enter(b,sleeping?'wake_up':b.species==='heron'&&this.random()<.5?'neck_extend':'look_around');if(this.settings.needsEnabled&&b.state==='neck_extend'){b.manual=true;this.needs.begin(b,'exploration',true)}this.say(b,sleeping?(this.now().getHours()<7||this.now().getHours()>=19?'night_wake':'wake'):b.clicks>=3?'repeat':'click');if(b.species==='dove'&&!sleeping){this.birds.filter(other=>other.id!==b.id&&this.coo.has(other.id)).forEach(other=>this.cancelCoo(other));this.coo.tap(b.id,this.time)}else this.sound('call',b.species,b.id)}
  pet(id:string){const b=this.birds.find(b=>b.id===id);if(!b)return;const first=b.state!=='pet_happy',speech=b.speech;this.interrupt(b,true);this.enter(b,'pet_happy');if(this.settings.needsEnabled)this.needs.begin(b,'closeness',true);if(first){this.say(b,'pet')}else b.speech=speech;this.effects.push({id:++this.counter,type:'heart',x:b.x+this.range(-20,20),y:b.y-45*this.scale,until:this.time+1.5})}
  drag(id:string,x:number,y:number){const b=this.birds.find(b=>b.id===id);if(!b)return;if(b.state!=='dragged'){this.interrupt(b,true);this.enter(b,'dragged',Infinity);this.say(b,'drag');this.sound('flap')};const p=fitPoint({x,y},this,'desktop');b.x=p.x;b.y=p.y;b.surfaceY=p.y;b.altitude=0;b.fall=undefined;this.restoredPerches.delete(b.id)}
  release(id:string){const b=this.birds.find(b=>b.id===id);if(!b)return;b.manual=true;b.wasDragged=true;b.surfaceY=b.roaming==='bottom'?this.ground:Math.min(this.ground,b.y+12);b.altitude=b.surfaceY-b.y;this.relocated.add(b.id);this.startLanding(b);this.sound('flap')}
  neck(id?:string,superLong=false){const b=id?this.birds.find(b=>b.id===id&&b.species==='heron'):this.birds.find(b=>b.species==='heron');if(b)this.command(b.id,superLong?'super_neck':'neck')}
  rest(id:string){this.command(id,'rest')}
  command(id:string,command:BirdCommand){const b=this.birds.find(b=>b.id===id);if(!b||((command==='neck'||command==='super_neck')&&b.species!=='heron'))return;const sleep=b.state==='sleep';this.interrupt(b,true);b.manual=true;if(this.settings.needsEnabled&&['walk','hop','fly','neck','super_neck','rest','crouch'].includes(command))this.needs.begin(b,['rest','crouch'].includes(command)?'rest':'exploration',true);
    if(b.altitude>.01){b.pendingCommand=command;this.startLanding(b);return}
    if(sleep){b.pendingCommand=command;this.enter(b,'wake_up');return}this.startCommand(b,command);
  }
  private startCommand(b:Bird,command:BirdCommand){
    b.manual=true;
    if(command==='call'){this.enter(b,'call');return}
    if(command==='hop'){this.startHop(b);return}
    if(command==='rest'){this.enter(b,'sleep');return}
    if((command==='neck'||command==='super_neck')&&b.species==='heron'){this.enter(b,command==='neck'?'neck_extend':'neck_super_extend');return}
    if(command==='crouch'){this.enter(b,'crouch_down');return}
    const target=roamingPoint(b,this,this.random,true);b.targetX=target.x;b.targetY=target.y;b.direction=b.targetX>=b.x?1:-1;
    if(command==='fly'){
      const f=flightPlan(b.x,b.targetX,this.width,this.ground,this.scale,b.surfaceY,b.targetY);b.flight=f;
      if(Math.abs(f.startX-b.x)>1){b.targetX=f.startX;b.targetY=b.surfaceY;b.pendingCommand='fly';this.enter(b,'walk',60);return}
      b.targetX=f.endX;this.enter(b,'takeoff');return;
    }
    this.say(b,'walk');this.enter(b,'walk',Math.hypot(b.targetX-b.x,b.targetY-b.surfaceY)/characters[b.species].speed+1);
  }
  private choose<T>(entries:[T,number][]):T{let n=this.random()*entries.reduce((s,[,w])=>s+w,0);for(const[v,w]of entries){n-=w;if(n<=0)return v}return entries.at(-1)![0]}
  private chooseBehavior(b:Bird){
    this.dayHour=this.now().getHours();
    const active=(this.dayHour>=7&&this.dayHour<19)===characters[b.species].dayActive;
    if(this.random()>.2+this.settings.activity*.8){this.enter(b,'idle',this.range(4,10));return}
    const weights=characters[b.species].idle.map(([s,w])=>[s,(s==='sleep'?w*(active?1:4):w)*(this.settings.needsEnabled?intentionWeight(b,s):1)] as [BirdState,number]);
    let state=this.choose(weights);if(state==='call')state='blink';
    if(b.species==='heron'&&this.random()<.018)state='neck_super_extend';
    if(this.settings.needsEnabled&&['walk','hop','takeoff','neck_extend','neck_super_extend','sleep','crouch_down'].includes(state))this.needs.begin(b,['sleep','crouch_down'].includes(state)?'rest':'exploration',false);
    if(state==='hop'){this.startHop(b,b.species==='crow'?1+Math.min(2,Math.floor(this.random()*3)):1);return}
    if(state==='walk'){const p=roamingPoint(b,this,this.random,true);b.targetX=p.x;b.targetY=p.y;b.direction=b.targetX>=b.x?1:-1}
    if(state==='takeoff'){this.startCommand(b,'fly');b.manual=false;return}
    this.enter(b,state,state==='walk'?Math.max(1,Math.hypot(b.targetX-b.x,b.targetY-b.surfaceY)/characters[b.species].speed):undefined);
  }
  spawn(type:'food'|'shiny',kind?:string,x?:number,y?:number):Item|undefined{
    if(this.items.length>=16)return;
    const selected=kind||(type==='shiny'?treasures[Math.min(treasures.length-1,Math.floor(this.random()*treasures.length))].id:foods[Math.min(foods.length-1,Math.floor(this.random()*foods.length))].id);
    if(x===undefined)return this.spawnNear(type,selected);
    const p=fitPoint({x,y:y??this.ground},this,'desktop'),item:Item={id:'item-'+(++this.counter),kind:selected,type,x:p.x,y:p.y,origin:'user'};this.items.push(item);if(selected==='fries')this.findFries();if(type==='shiny')this.sound('shiny');return item;
  }
  spawnNear(type:'food'|'shiny',kind?:string,preferredId?:string):Item|undefined{
    const species=type==='shiny'?'crow':foods.find(f=>f.id===kind)?.species;
    const compatible=(b:Bird)=>type==='shiny'?b.species==='crow':canEat(b.species,kind||'');
    const b=this.birds.find(b=>b.id===preferredId&&compatible(b))||this.birds.find(b=>b.species===species&&compatible(b))||this.birds.find(compatible);if(!b)return;
    const p=itemPoint(b,this,this.random);
    const item=this.spawn(type,kind,p.x,p.y);if(item)this.findItem(b,item.id);return item;
  }
  private findItem(b:Bird,preferredId?:string){
    if(this.coo.has(b.id)||this.fryFor(b.id)||b.manual||b.altitude>.01||interactive.has(b.state)||b.state==='sleep'||b.state==='land'||b.state==='fly'||b.targetItem)return;
    const candidates=this.items.filter(i=>!i.claimedBy&&i.kind!=='fries'&&reachable(b,i,this)&&(i.type==='shiny'?b.species==='crow':canEat(b.species,i.kind))).sort((a,c)=>Math.hypot(a.x-b.x,a.y-b.surfaceY)-Math.hypot(c.x-b.x,c.y-b.surfaceY));
    const item=preferredId?candidates.find(i=>i.id===preferredId):candidates[0];if(!item)return;this.needs.cancel(b.id);item.claimedBy=b.id;b.targetItem=item.id;b.task=item.type==='shiny'?'shiny':'food';b.targetX=limit(item.x,this.margin,this.width-this.margin);b.targetY=item.y;b.direction=b.targetX>=b.x?1:-1;
    if(b.task==='shiny'){this.enter(b,'shiny_notice');this.say(b,this.random()<.25?'received':'shiny')}else {this.enter(b,'walk',Math.hypot(b.targetX-b.x,b.targetY-b.surfaceY)/characters[b.species].speed+1);if(item.kind==='fish')this.say(b,'fish')}
  }
  private findAmbientTreasure(dt:number){
    const due=this.ambientTreasure.advance(dt,this.settings.autoTreasure,this.birds.some(b=>b.species==='crow'));
    if(!due||this.items.length>=16||this.items.some(i=>i.type==='shiny'))return;
    const available=this.birds.filter(b=>b.species==='crow'&&b.altitude<.01&&!b.manual&&!b.targetItem&&['idle','blink','look_around','preen'].includes(b.state));
    const b=available.find(b=>b.id!==this.lastFinder)||available[0];if(!b)return;
    const kind=chooseTreasure(this.collection,this.random);
    const p=itemPoint(b,this,this.random,90);
    const item=this.spawn('shiny',kind,p.x,p.y);if(!item)return;item.origin='ambient';
    // Let the selected crow claim before another idle crow can reserve it.
    this.findItem(b,item.id);this.lastFinder=b.id;this.ambientTreasure.discovered();
  }
  private complete(b:Bird){
    const state=b.state,fries=this.fryFor(b.id);
    if(state==='run'&&fries){b.elapsed=0;return}
    if(state==='fries_pickup'&&fries){
      const other=this.birds.find(bird=>fries.birds.includes(bird.id)&&bird.id!==b.id),p=escapePoint(b,this,other?.x??b.x-b.direction);
      b.targetX=p.x;b.targetY=p.y;b.direction=p.x>=b.x?1:-1;fries.phase='escape';this.enter(b,'fries_escape',Math.max(.8,Math.hypot(p.x-b.x,p.y-b.surfaceY)/rushSpeed(b)));return;
    }
    if(state==='fries_escape'&&fries){
      fries.phase='eat';for(const id of fries.birds.filter(id=>id!==b.id)){const loser=this.birds.find(b=>b.id===id);if(loser){loser.targetItem=undefined;loser.task=undefined;this.enter(loser,'look_around',1)}}fries.birds=[b.id];this.enter(b,'eat',1.5);return;
    }
    if(state==='eat'&&fries)this.frySessions.delete(fries.item);
    if(b.pendingCommand&&['wake_up','land','walk'].includes(state)){const command=b.pendingCommand;b.pendingCommand=undefined;if(state==='land'){b.y=b.surfaceY;b.altitude=0;this.remember(b)}this.startCommand(b,command);return}
    if(state==='hop'){if(b.hop&&b.hop.lift>0)this.sound('hop_land',b.species,b.id);if(b.hop){b.x=b.hop.endX;b.surfaceY=b.hop.endY}b.hop=undefined;b.altitude=0;b.y=b.surfaceY;if(b.hopsRemaining){this.startHop(b,b.hopsRemaining);return}}
    if(state==='crouch_down'){this.enter(b,'crouch_hold',this.range(3,6));return}
    if(state==='crouch_hold'){if(this.settings.needsEnabled)this.needs.complete(b,'rest');this.enter(b,'stand_up');return}

    if(state==='shiny_notice'){this.enter(b,'shiny_excite');return}
    if(state==='shiny_excite'){if(b.surfaceY>85*this.scale+8)this.sound('hop_land',b.species,b.id);b.altitude=0;b.y=b.surfaceY;this.enter(b,'walk',Math.hypot(b.targetX-b.x,b.targetY-b.surfaceY)/characters[b.species].speed+1);return}
    if(state==='walk'&&b.targetItem){this.enter(b,b.task==='food'?'eat':'pickup_item');this.sound('peck');return}
    if(state==='pickup_item'){this.enter(b,'carry_item');return}
    if(state==='carry_item'){this.enter(b,'showoff');this.say(b,'showoff');return}
    if(state==='showoff'){
      const item=this.items.find(i=>i.id===b.targetItem),duplicate=!!item&&this.collection.some(t=>t.kind===item.kind);
      if(item){if(this.settings.needsEnabled)this.needs.complete(b,'exploration',item.origin!=='ambient');this.collection=collect(this.collection,item.kind);this.items=this.items.filter(i=>i.id!==item.id);this.sound('collect');this.effects.push({id:++this.counter,type:'sparkle',x:b.x,y:b.y-30*this.scale,until:this.time+1.5});this.persist()}
      const gift=!!item&&this.random()<.15&&this.time>=(b.nextGift??0)&&!this.gifts.length;this.cancelTask(b);if(item)this.say(b,duplicate?'duplicate':'acquired');if(gift){b.nextGift=this.time+180;this.gifts.push({id:'gift-'+(++this.counter),owner:b.id,kind:item!.kind,x:limit(b.x+b.direction*45,this.margin,this.width-this.margin),y:b.surfaceY,until:this.time+60});this.enter(b,'gift_item');this.say(b,'gift');return}
    }
    if(state==='eat'){const eaten=this.items.find(i=>i.id===b.targetItem);if(eaten){if(this.settings.needsEnabled)this.needs.complete(b,'food',eaten.origin!=='ambient');this.persist()}const food=eaten?.kind;this.items=this.items.filter(i=>i.id!==b.targetItem);this.cancelTask(b);this.say(b,food==='fish'?'food_fish':'food');this.sound('pet')}
    if(state==='neck_extend'||state==='neck_super_extend'){this.enter(b,state==='neck_super_extend'?'neck_super_hold':'neck_hold',state==='neck_super_extend'?4:2.5);if(state==='neck_super_extend')this.say(b,'super');return}
    if(state==='neck_hold'){if(this.settings.needsEnabled)this.needs.complete(b,'exploration');this.enter(b,'neck_retract');this.say(b,'retract');return}
    if(state==='neck_super_hold'){if(this.settings.needsEnabled)this.needs.complete(b,'exploration');this.enter(b,'neck_super_retract');this.say(b,'retract');return}
    if(state==='takeoff'){b.flight=flightPlan(b.x,b.targetX,this.width,this.ground,this.scale,b.surfaceY,b.targetY);this.enter(b,'fly',Math.max(characters[b.species].flyTime,Math.hypot(b.targetX-b.x,b.targetY-b.surfaceY)/characters[b.species].flySpeed));this.say(b,'fly');return}
    if(state==='fly'){if(b.flight){b.x=b.flight.endX;b.surfaceY=b.flight.endY}b.y=b.surfaceY;b.altitude=0;b.flight=undefined;this.enter(b,'land',.65);return}
    if(state==='sleep'){if(this.settings.needsEnabled)this.needs.complete(b,'rest');this.enter(b,'wake_up');this.say(b,this.now().getHours()<7||this.now().getHours()>=19?'night_wake':'wake');return}
    if(state==='land'){b.y=b.surfaceY;b.altitude=0;b.fall=undefined;this.landed(b);this.say(b,b.wasDragged?'drop':'land');b.wasDragged=false}
    if(this.settings.needsEnabled){if(state==='pet_happy')this.needs.complete(b,'closeness');if(state==='walk'||state==='hop'||state==='land'&&!b.wasDragged)this.needs.complete(b,'exploration')}
    if(b.altitude<.01)this.remember(b);b.manual=false;this.enter(b,'idle',this.range(1.5,5));
  }
  receiveGift(id:string){const g=this.gifts.find(g=>g.id===id);if(!g)return;this.gifts=this.gifts.filter(x=>x.id!==id);const b=this.birds.find(b=>b.id===g.owner);if(b)this.say(b,'gift_ack');this.sound('pet')}
  private pair(){
    if(this.time<this.pairAt)return;this.pairAt=this.time+this.range(75,140);
    const crow=this.birds.find(b=>b.species==='crow'&&b.state==='idle');const heron=this.birds.find(b=>b.species==='heron'&&(b.state==='idle'||b.state==='stare'));
    if(!crow||!heron||Math.hypot(crow.x-heron.x,crow.y-heron.y)>250||this.random()>.5)return;
    const available=dictionaries[this.settings.language].pair;const conversation=this.random()<.5?available[Math.floor(this.random()*available.length)]:[lines(this.settings.language,'crow','meet').filter(s=>this.collection.length||!s.includes('宝贝'))[0],lines(this.settings.language,'heron',this.time-crow.lastClick<5?'meet_noisy':'meet')[0]];
    const ids=[crow.id,heron.id];crow.duration=heron.duration=conversation.length*3+2;crow.elapsed=heron.elapsed=0;
    conversation.forEach((text,i)=>this.scheduled.push({at:this.time+i*3,birds:ids,run:()=>{const b=i%2===0?crow:heron;this.say(b,'pair',text);if(i===1)this.enter(heron,'neck_extend')}}));
  }
  tick(seconds:number){
    if(this.paused||!this.birds.length)return;const dt=limit(seconds,0,.1);this.time+=dt;this.dialogue.tick(this.time);this.gifts=this.gifts.filter(g=>g.until>this.time);if(this.time>=this.nextAutosave){this.nextAutosave=this.time+10;this.persist()}
    this.effects=this.effects.filter(e=>e.until>this.time);
    this.advanceCoo();this.findAmbientTreasure(dt);this.findFries();
    const due=this.scheduled.filter(s=>s.at<=this.time);this.scheduled=this.scheduled.filter(s=>s.at>this.time);due.forEach(s=>s.run());
    for(const b of this.birds){
      if(this.settings.needsEnabled)updateIntentions(b,dt);if(b.speech&&b.speech.until<=this.time)b.speech=undefined;
      if(b.state==='dragged')continue;
      if(b.fall){advanceFall(b.fall,dt,this.settings.fallStrength,this.settings.fallBounce);b.altitude=b.fall.height;b.y=b.surfaceY-b.altitude;if(b.fall.settled){b.fall=undefined;this.landed(b);if(b.state==='land')this.enter(b,'land')}}
      if(!b.fall)this.findItem(b);const before=b.elapsed;b.elapsed+=dt;
      const anim=this.manifest?.[b.species].animations[b.state];
      if(anim)for(const trigger of anim.soundFrames||[]){const first=Math.floor(before*anim.fps),last=Math.floor(b.elapsed*anim.fps);for(let f=first+1;f<=last;f++)if((anim.loop?f%anim.frameCount:f)===trigger.frame)this.sound(trigger.sound.endsWith('_call')?'call':trigger.sound,b.species,b.id,trigger.sound.endsWith('_call')&&!b.manual)}
      if(['walk','run','fries_escape'].includes(b.state)&&!b.fall){
        const dx=b.targetX-b.x,dy=b.targetY-b.surfaceY,distance=Math.hypot(dx,dy),step=Math.min(distance,(b.state==='walk'?characters[b.species].speed:rushSpeed(b))*dt);
        if(distance>0){b.x+=dx/distance*step;b.surfaceY+=dy/distance*step;b.direction=dx>=0?1:-1}b.y=b.surfaceY;
        if(distance<=step+.01)b.elapsed=b.duration;
      }
      if(b.state==='fly'&&b.flight){const p=flightPoint(b.flight,b.elapsed/b.duration);b.x=p.x;b.surfaceY=p.surfaceY;b.altitude=p.altitude;b.y=p.y}
      else if(b.state==='hop'&&b.hop){const p=hopPoint(b.hop,b.elapsed/b.duration);b.x=p.x;b.surfaceY=p.surfaceY;b.altitude=p.altitude;b.y=p.y}
      else if(b.state==='shiny_excite'&&!b.fall){b.altitude=Math.max(0,Math.min(14,b.surfaceY-85*this.scale-8))*Math.sin(Math.PI*Math.min(1,b.elapsed/b.duration));b.y=b.surfaceY-b.altitude}
      b.x=limit(b.x,this.margin,this.width-this.margin);
      if(b.elapsed>=b.duration&&!b.fall&&!this.coo.has(b.id)){if(b.state==='idle'||b.state==='stare'||b.state==='one_leg_stand')this.chooseBehavior(b);else this.complete(b)}
      if(this.time>=b.nextSpeech&&['idle','stare','one_leg_stand'].includes(b.state)){this.say(b,b.state==='stare'?'stare':'idle');b.nextSpeech=this.time+this.range(45,120)}
    }
    this.advanceFries();this.pair();this.advanceGreetings();this.advanceCalls();this.advanceNeeds(dt);this.advanceCare(dt);
  }
}
