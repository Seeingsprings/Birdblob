import {updateIntentions,satisfy,intentionWeight} from './motivation';
import {AmbientTreasure} from './ambientTreasure';
import type {DisplayGift} from './types';
import {flightPlan,flightPoint,type BirdCommand} from './motion';
import {DialogueController, type DialogueEvent} from '../dialogue/controller';
import {baseIntentions} from '../storage/migrations';
import { characters, foods, treasures } from '../characters/config';
import { lines, dictionaries } from '../dialogue';
import { collect } from '../storage/store';
import type { Bird, BirdState, Effect, Item, Manifest, SaveData, Settings, SoundEvent, Species } from './types';

const limit=(v:number,a:number,b:number)=>Math.min(Math.max(v,a),Math.max(a,b));
const defaultTimes:Partial<Record<BirdState,number>>={blink:.5,hop:.75,preen:1.8,eat:1.5,call:.8,pet_happy:1.5,look_around:1.5,shiny_notice:.6,shiny_excite:.7,pickup_item:.6,carry_item:1,showoff:2,gift_item:1,neck_extend:1.15,neck_retract:1.15,neck_super_extend:1.15,takeoff:.7,land:.7,wake_up:1};
const interactive=new Set<BirdState>(['crouch_down','crouch_hold','stand_up','takeoff','dragged','pet_happy','eat','pickup_item','carry_item','showoff','gift_item','neck_extend','neck_hold','neck_retract','neck_super_extend','neck_super_hold','neck_super_retract']);
type Scheduled={at:number;birds:string[];run:()=>void};
export class Engine {
  private ambientTreasure:AmbientTreasure;private lastFinder?:string;
  gifts:DisplayGift[]=[];private nextAutosave=10;
  birds:Bird[]=[];items:Item[]=[];effects:Effect[]=[];time=0;width=1000;height=460;private pauseReasons=new Set<string>();
  get paused(){return this.pauseReasons.size>0}
  set paused(value:boolean){this.setPaused('legacy',value)}
  setPaused(reason:string,value:boolean){if(value)this.pauseReasons.add(reason);else this.pauseReasons.delete(reason)}
  settings:Settings;collection:SaveData['collection'];manifest?:Manifest;
  onSound:(event:SoundEvent)=>void=()=>{};onSave:(data:SaveData)=>void=()=>{};
  private dialogue=new DialogueController();private counter=0;private scheduled:Scheduled[]=[];private pairAt=30;private dayHour=12;
  constructor(data:SaveData,public random:()=>number=Math.random,public now:()=>Date=()=>new Date()){
    this.ambientTreasure=new AmbientTreasure(random);
    this.settings=structuredClone(data.settings);this.collection=structuredClone(data.collection);
    this.dayHour=this.now().getHours();data.settings.birds.forEach((s,i)=>{const b=this.addBird(s,false)!;const profile=data.profiles?.[i];if(profile){b.id=profile.id;b.intentions={...profile.intentions}}});
  }
  get ground(){return Math.max(86,this.height-28)}
  get scale(){return Math.max(1,Math.min(this.settings.scale,Math.floor((this.width-16)/92),Math.floor((this.ground-8)/86)))}
  get margin(){return 30*this.scale}
  private range(a:number,b:number){return a+this.random()*(b-a)}
  private sound(name:string,bird?:Species){this.onSound({name,bird})}
  snapshot():SaveData{this.settings.birds=this.birds.map(b=>b.species);return {version:2,settings:structuredClone(this.settings),collection:structuredClone(this.collection),profiles:this.birds.map(b=>({id:b.id,species:b.species,intentions:{...b.intentions}}))}}
  private persist(){this.settings.birds=this.birds.map(b=>b.species);this.onSave(this.snapshot())}
  setSettings(patch:Partial<Settings>){if(patch.language||patch.bubbles===false){this.dialogue.clear();this.birds.forEach(b=>b.speech=undefined)}this.settings={...this.settings,...patch};if(!this.settings.bubbles)this.birds.forEach(b=>b.speech=undefined);this.resize(this.width,this.height);this.persist()}
  resize(width:number,height:number){const oldWidth=this.width;this.width=Math.max(190,width);this.height=Math.max(190,height);const ratio=this.width/oldWidth;this.birds.forEach(b=>{b.x=limit(b.x*ratio,this.margin,this.width-this.margin);b.y=Math.min(b.y,this.ground);b.targetX=limit(b.targetX*ratio,this.margin,this.width-this.margin);if(b.flight||b.state==='takeoff'){b.flight=undefined;b.pendingCommand=undefined;this.enter(b,'land',.5)}});this.items.forEach(i=>{i.x=limit(i.x*ratio,16,this.width-16);i.y=this.ground});this.gifts.forEach(g=>{g.x=limit(g.x*ratio,16,this.width-16);g.y=this.ground})}
  addBird(species:Species,persist=true){
    if(this.birds.length>=6)return;
    const x=limit(this.width*(this.birds.length%2===0?.26:.74)+this.range(-20,20),this.margin,this.width-this.margin);
    let id:string;do{id='bird-'+(++this.counter)}while(this.birds.some(b=>b.id===id));
    const b:Bird={id,intentions:baseIntentions(species),species,x,y:this.ground,direction:1,state:'idle',elapsed:0,duration:this.range(2,5),targetX:x,nextSpeech:this.range(45,120),nextCall:this.range(30,70),clicks:0,lastClick:-100};
    this.birds.push(b);if(persist)this.persist();return b;
  }
  removeBird(id:string){const b=this.birds.find(b=>b.id===id);if(!b||this.birds.length<=1)return;this.gifts=this.gifts.filter(g=>g.owner!==id);this.dialogue.forget(b.id);this.cancelTask(b);this.birds=this.birds.filter(b=>b.id!==id);this.scheduled=this.scheduled.filter(s=>!s.birds.includes(id));this.persist()}
  switchBird(id:string){const b=this.birds.find(b=>b.id===id);if(!b)return;this.interrupt(b);this.gifts=this.gifts.filter(g=>g.owner!==id);b.species=b.species==='crow'?'heron':'crow';b.intentions=baseIntentions(b.species);this.enter(b,'idle');this.persist()}
  say(b:Bird,event:DialogueEvent,text?:string){
    if(!this.settings.bubbles)return;
    this.dialogue.speak(b,event,lines(this.settings.language,b.species,event),this.time,this.random,text);
  }
  private enter(b:Bird,state:BirdState,duration?:number){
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
  private cancelTask(b:Bird){for(const i of this.items)if(i.claimedBy===b.id)i.claimedBy=undefined;b.targetItem=undefined;b.task=undefined}
  private interrupt(b:Bird){this.dialogue.cancel(b.id);this.cancelTask(b);this.scheduled=this.scheduled.filter(s=>!s.birds.includes(b.id));b.speech=undefined;b.pendingCommand=undefined;b.manual=false;b.flight=undefined;this.enter(b,'idle')}
  click(id:string,x?:number){const b=this.birds.find(b=>b.id===id);if(!b)return;const sleeping=b.state==='sleep';this.interrupt(b);b.clicks=this.time-b.lastClick<1?b.clicks+1:1;b.lastClick=this.time;if(x!==undefined)b.direction=x>=b.x?1:-1;this.enter(b,sleeping?'wake_up':b.species==='heron'&&this.random()<.5?'neck_extend':'look_around');this.say(b,sleeping?(this.now().getHours()<7||this.now().getHours()>=19?'night_wake':'wake'):b.clicks>=3?'repeat':'click');this.sound('call',b.species)}
  pet(id:string){const b=this.birds.find(b=>b.id===id);if(!b)return;const first=b.state!=='pet_happy',speech=b.speech;this.interrupt(b);this.enter(b,'pet_happy');if(first){satisfy(b.intentions,'closeness');this.persist();this.say(b,'pet')}else b.speech=speech;this.effects.push({id:++this.counter,type:'heart',x:b.x+this.range(-20,20),y:b.y-45*this.scale,until:this.time+1.5})}
  drag(id:string,x:number,y:number){const b=this.birds.find(b=>b.id===id);if(!b)return;if(b.state!=='dragged'){this.interrupt(b);this.enter(b,'dragged',Infinity);this.say(b,'drag');this.sound('flap')};b.x=limit(x,this.margin,this.width-this.margin);b.y=limit(y,Math.min(85*this.scale,this.ground),this.ground)}
  release(id:string){const b=this.birds.find(b=>b.id===id);if(!b)return;b.manual=true;b.wasDragged=true;this.enter(b,'land',Math.max(.45,(this.ground-b.y)/260));this.sound('flap')}
  neck(id?:string,superLong=false){const b=id?this.birds.find(b=>b.id===id&&b.species==='heron'):this.birds.find(b=>b.species==='heron');if(b)this.command(b.id,superLong?'super_neck':'neck')}
  rest(id:string){this.command(id,'rest')}
  command(id:string,command:BirdCommand){const b=this.birds.find(b=>b.id===id);if(!b)return;const sleep=b.state==='sleep';this.interrupt(b);b.manual=true;
    if(b.y<this.ground){b.pendingCommand=command;this.enter(b,'land',.8);return}
    if(sleep){b.pendingCommand=command;this.enter(b,'wake_up');return}this.startCommand(b,command);
  }
  private startCommand(b:Bird,command:BirdCommand){
    b.manual=true;
    if(command==='rest'){this.enter(b,'sleep');return}
    if(command==='neck'||command==='super_neck'){this.enter(b,command==='neck'?'neck_extend':'neck_super_extend');return}
    if(command==='crouch'){this.enter(b,'crouch_down');return}
    b.targetX=limit(b.x+this.range(-180,180),this.margin,this.width-this.margin);b.direction=b.targetX>=b.x?1:-1;
    if(command==='fly'){
      const f=flightPlan(b.x,b.targetX,this.width,this.ground,this.scale);b.flight=f;
      if(Math.abs(f.startX-b.x)>1){b.targetX=f.startX;b.pendingCommand='fly';this.enter(b,'walk',60);return}
      b.targetX=f.endX;this.enter(b,'takeoff');return;
    }
    this.say(b,'walk');this.enter(b,'walk',60);
  }
  private choose<T>(entries:[T,number][]):T{let n=this.random()*entries.reduce((s,[,w])=>s+w,0);for(const[v,w]of entries){n-=w;if(n<=0)return v}return entries.at(-1)![0]}
  private chooseBehavior(b:Bird){
    this.dayHour=this.now().getHours();
    const active=(this.dayHour>=7&&this.dayHour<19)===characters[b.species].dayActive;
    if(this.random()>.2+this.settings.activity*.8){this.enter(b,'idle',this.range(4,10));return}
    const weights=characters[b.species].idle.map(([s,w])=>[s,(s==='sleep'?w*(active?1:4):w)*intentionWeight(b,s)] as [BirdState,number]);
    let state=this.choose(weights);if(state==='call'&&(!this.settings.autoCalls||this.time<b.nextCall))state='blink';
    if(state==='call')b.nextCall=this.time+this.range(30,80);
    if(b.species==='heron'&&this.random()<.018)state='neck_super_extend';
    if(state==='walk'||state==='takeoff'){b.targetX=limit(b.x+this.range(-180,180),this.margin,this.width-this.margin);b.direction=b.targetX>=b.x?1:-1}
    if(state==='takeoff'){this.startCommand(b,'fly');b.manual=false;return}
    this.enter(b,state,state==='walk'?Math.max(1,Math.abs(b.targetX-b.x)/characters[b.species].speed):undefined);
  }
  spawn(type:'food'|'shiny',kind?:string,x?:number){
    if(this.items.length>=16)return;
    const selected=kind||(type==='shiny'?treasures[Math.floor(this.random()*treasures.length)].id:foods[Math.floor(this.random()*foods.length)].id);
    const item:Item={id:'item-'+(++this.counter),kind:selected,type,x:limit(x??this.range(this.margin,this.width-this.margin),18,this.width-18),y:this.ground};this.items.push(item);if(type==='shiny')this.sound('shiny');return item;
  }
  private findItem(b:Bird,preferredId?:string){
    if(b.manual||b.y<this.ground||interactive.has(b.state)||b.state==='sleep'||b.state==='land'||b.state==='fly'||b.targetItem)return;
    const candidates=this.items.filter(i=>!i.claimedBy&&(i.type==='shiny'?b.species==='crow':foods.find(f=>f.id===i.kind)?.species===b.species)).sort((a,c)=>Math.abs(a.x-b.x)-Math.abs(c.x-b.x));
    const item=preferredId?candidates.find(i=>i.id===preferredId):candidates[0];if(!item)return;item.claimedBy=b.id;b.targetItem=item.id;b.task=item.type==='shiny'?'shiny':'food';b.targetX=limit(item.x,this.margin,this.width-this.margin);b.direction=b.targetX>=b.x?1:-1;
    if(b.task==='shiny'){this.enter(b,'shiny_notice');this.say(b,this.random()<.25?'received':'shiny')}else {this.enter(b,'walk',60);if(item.kind==='fish')this.say(b,'fish')}
  }
  private findAmbientTreasure(dt:number){
    const due=this.ambientTreasure.advance(dt,this.settings.autoTreasure,this.birds.some(b=>b.species==='crow'));
    if(!due||this.items.length>=16||this.items.some(i=>i.type==='shiny'))return;
    const available=this.birds.filter(b=>b.species==='crow'&&b.y===this.ground&&!b.manual&&!b.targetItem&&['idle','blink','look_around','preen'].includes(b.state));
    const b=available.find(b=>b.id!==this.lastFinder)||available[0];if(!b)return;
    const kind=treasures[Math.min(treasures.length-1,Math.floor(this.random()*treasures.length))].id;
    const offset=this.random()<.5?-90:90,x=limit(b.x+offset,this.margin,this.width-this.margin);
    const item=this.spawn('shiny',kind,x);if(!item)return;
    // Let the selected crow claim before another idle crow can reserve it.
    this.findItem(b,item.id);this.lastFinder=b.id;this.ambientTreasure.discovered();
  }
  private complete(b:Bird){
    const state=b.state;
    if(b.pendingCommand&&['wake_up','land','walk'].includes(state)){const command=b.pendingCommand;b.pendingCommand=undefined;if(state==='land')b.y=this.ground;this.startCommand(b,command);return}
    if(state==='crouch_down'){this.enter(b,'crouch_hold',this.range(3,6));return}
    if(state==='crouch_hold'){this.enter(b,'stand_up');return}

    if(state==='shiny_notice'){this.enter(b,'shiny_excite');return}
    if(state==='shiny_excite'){this.enter(b,'walk',60);return}
    if(state==='walk'&&b.targetItem){this.enter(b,b.task==='food'?'eat':'pickup_item');this.sound('peck');return}
    if(state==='pickup_item'){this.enter(b,'carry_item');return}
    if(state==='carry_item'){this.enter(b,'showoff');this.say(b,'showoff');return}
    if(state==='showoff'){
      const item=this.items.find(i=>i.id===b.targetItem);
      if(item){satisfy(b.intentions,'exploration');this.collection=collect(this.collection,item.kind,this.now());this.items=this.items.filter(i=>i.id!==item.id);this.sound('collect');this.effects.push({id:++this.counter,type:'sparkle',x:b.x,y:b.y-30*this.scale,until:this.time+1.5});this.persist()}
      const gift=!!item&&this.random()<.15&&this.time>=(b.nextGift??0)&&!this.gifts.length;this.cancelTask(b);this.say(b,'acquired');if(gift){b.nextGift=this.time+180;this.gifts.push({id:'gift-'+(++this.counter),owner:b.id,kind:item!.kind,x:limit(b.x+b.direction*45,this.margin,this.width-this.margin),y:this.ground,until:this.time+60});this.enter(b,'gift_item');this.say(b,'gift');return}
    }
    if(state==='eat'){satisfy(b.intentions,'food');this.persist();const food=this.items.find(i=>i.id===b.targetItem)?.kind;this.items=this.items.filter(i=>i.id!==b.targetItem);this.cancelTask(b);this.say(b,food==='fish'?'food_fish':'food');this.sound('pet')}
    if(state==='neck_extend'||state==='neck_super_extend'){this.enter(b,state==='neck_super_extend'?'neck_super_hold':'neck_hold',state==='neck_super_extend'?4:2.5);if(state==='neck_super_extend')this.say(b,'super');return}
    if(state==='neck_hold'){satisfy(b.intentions,'exploration');this.enter(b,'neck_retract');this.say(b,'retract');return}
    if(state==='neck_super_hold'){satisfy(b.intentions,'exploration');this.enter(b,'neck_super_retract');this.say(b,'retract');return}
    if(state==='takeoff'){b.flight=flightPlan(b.x,b.targetX,this.width,this.ground,this.scale);this.enter(b,'fly',b.species==='crow'?2.4:3.2);this.say(b,'fly');return}
    if(state==='fly'){b.y=this.ground;b.flight=undefined;this.enter(b,'land',.65);return}
    if(state==='sleep'){this.enter(b,'wake_up');this.say(b,this.now().getHours()<7||this.now().getHours()>=19?'night_wake':'wake');return}
    if(state==='land'){b.y=this.ground;this.say(b,b.wasDragged?'drop':'land');b.wasDragged=false}
    b.manual=false;this.enter(b,'idle',this.range(1.5,5));
  }
  receiveGift(id:string){const g=this.gifts.find(g=>g.id===id);if(!g)return;this.gifts=this.gifts.filter(x=>x.id!==id);const b=this.birds.find(b=>b.id===g.owner);if(b)this.say(b,'gift_ack');this.sound('pet')}
  private pair(){
    if(this.time<this.pairAt)return;this.pairAt=this.time+this.range(75,140);
    const crow=this.birds.find(b=>b.species==='crow'&&b.state==='idle');const heron=this.birds.find(b=>b.species==='heron'&&(b.state==='idle'||b.state==='stare'));
    if(!crow||!heron||Math.abs(crow.x-heron.x)>250||this.random()>.5)return;
    const available=dictionaries[this.settings.language].pair;const conversation=this.random()<.5?available[Math.floor(this.random()*available.length)]:[lines(this.settings.language,'crow','meet').filter(s=>this.collection.length||!s.includes('宝贝'))[0],lines(this.settings.language,'heron',this.time-crow.lastClick<5?'meet_noisy':'meet')[0]];
    const ids=[crow.id,heron.id];crow.duration=heron.duration=conversation.length*3+2;crow.elapsed=heron.elapsed=0;
    conversation.forEach((text,i)=>this.scheduled.push({at:this.time+i*3,birds:ids,run:()=>{const b=i%2===0?crow:heron;this.say(b,'pair',text);if(i===1)this.enter(heron,'neck_extend')}}));
  }
  tick(seconds:number){
    if(this.paused)return;const dt=limit(seconds,0,.1);this.time+=dt;this.dialogue.tick(this.time);this.gifts=this.gifts.filter(g=>g.until>this.time);if(this.time>=this.nextAutosave){this.nextAutosave=this.time+10;this.persist()}
    this.effects=this.effects.filter(e=>e.until>this.time);
    this.findAmbientTreasure(dt);
    const due=this.scheduled.filter(s=>s.at<=this.time);this.scheduled=this.scheduled.filter(s=>s.at>this.time);due.forEach(s=>s.run());
    for(const b of this.birds){
      updateIntentions(b,dt);if(b.speech&&b.speech.until<=this.time)b.speech=undefined;
      if(b.state==='dragged')continue;
      this.findItem(b);const before=b.elapsed;b.elapsed+=dt;
      const anim=this.manifest?.[b.species].animations[b.state];
      if(anim)for(const trigger of anim.soundFrames||[]){const first=Math.floor(before*anim.fps),last=Math.floor(b.elapsed*anim.fps);for(let f=first+1;f<=last;f++)if((anim.loop?f%anim.frameCount:f)===trigger.frame)this.sound(trigger.sound==='crow_call' || trigger.sound==='heron_call'?'call':trigger.sound,b.species)}
      if(b.state==='walk'){
        const distance=b.targetX-b.x,speed=characters[b.species].speed;
        b.x+=Math.sign(distance)*Math.min(Math.abs(distance),speed*dt);b.direction=distance>=0?1:-1;
        if(Math.abs(b.targetX-b.x)<1)b.elapsed=b.duration;
      }
      if(b.state==='fly'&&b.flight){const p=flightPoint(b.flight,b.elapsed/b.duration);b.x=p.x;b.y=p.y}
      else if(b.state==='land')b.y=(b.landFrom??b.y)+(this.ground-(b.landFrom??b.y))*Math.min(1,b.elapsed/b.duration);
      else if(b.y<this.ground)b.y=Math.min(this.ground,b.y+260*dt);
      b.x=limit(b.x,this.margin,this.width-this.margin);
      if(b.elapsed>=b.duration){if(b.state==='idle'||b.state==='stare'||b.state==='one_leg_stand')this.chooseBehavior(b);else this.complete(b)}
      if(this.time>=b.nextSpeech&&['idle','stare','one_leg_stand'].includes(b.state)){this.say(b,b.state==='stare'?'stare':'idle');b.nextSpeech=this.time+this.range(45,120)}
    }
    this.pair();
  }
}
