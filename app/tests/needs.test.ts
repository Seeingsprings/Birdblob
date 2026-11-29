import test from 'node:test';import assert from 'node:assert/strict';import {readFileSync} from 'node:fs';
import {Needs} from '../src/core/needs';import {needLines} from '../src/dialogue/needs';import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';import type {Manifest,IntentionKey,Language,Species} from '../src/core/types';
const manifest=JSON.parse(readFileSync(new URL('../public/assets/game/manifest.json',import.meta.url),'utf8')) as Manifest;
const advance=(e:Engine,seconds:number)=>{for(let i=0;i<Math.round(seconds*20);i++)e.tick(.05)};
function make(enabled=true){const e=new Engine(cleanSave({settings:{needsEnabled:enabled,autoCalls:false,autoTreasure:false,activity:0,birds:['crow']}}),()=>.99,()=>new Date(2026,10,29,14));e.manifest=manifest;e.birds.forEach(b=>{b.nextSpeech=Infinity;b.duration=Infinity});return e}

test('needs default off in old saves, freeze through interactions and have no offline progression',()=>{
 for(const version of [1,2])assert.equal(cleanSave({version,settings:{needsEnabled:'yes'}}).settings.needsEnabled,false);
 const e=make(false),b=e.birds[0],before={...b.intentions};e.pet(b.id);advance(e,3);e.spawnNear('food','nut',b.id);advance(e,15);e.command(b.id,'walk');advance(e,10);e.command(b.id,'rest');advance(e,30);assert.deepEqual(b.intentions,before);
 const restored=new Engine(cleanSave(e.snapshot()),()=>.4,()=>new Date(2030,1,1));assert.deepEqual(restored.birds[0].intentions,before);
 e.setSettings({needsEnabled:true});e.pet(b.id);advance(e,2);assert.ok(b.intentions.closeness<before.closeness);e.setSettings({needsEnabled:false});const frozen={...b.intentions};advance(e,200);assert.deepEqual(b.intentions,frozen);assert.ok(!/^(needs|thanks|content)_/.test(b.speech?.key||''));
});

test('requests use personality-relative interest, 60 second warmup and shared/per-kind spacing',()=>{
 const e=make(),b=e.birds[0],n=new Needs(),seen:{at:number;key:string}[]=[];b.intentions={food:.45,closeness:0,exploration:0,rest:0};let at=0;
 const emit=(_b:unknown,key:string)=>{seen.push({at,key});return true};
 at=59;n.advance(59,[b],true,()=>true,emit);assert.equal(seen.length,0);at=60;n.advance(1,[b],true,()=>true,emit);assert.equal(seen[0].key,'needs_food','crow food does not need an unreachable uniform .65 threshold');
 at=360;n.advance(300,[b],true,()=>true,emit);assert.equal(seen.length,1);at=959;n.advance(599,[b],true,()=>true,emit);assert.equal(seen.length,1);at=960;n.advance(1,[b],true,()=>true,emit);assert.equal(seen.length,2);
 const other=e.addBird('heron')!;at=1259;n.advance(299,[b,other],true,()=>true,emit);assert.equal(seen.length,2);at=1260;n.advance(1,[b,other],true,()=>true,emit);assert.equal(seen.length,3);
});

test('busy birds do not accumulate requests and bubbles-off does not build a backlog',()=>{
 const e=make(),n=new Needs(),b=e.birds[0],seen:string[]=[];const emit=(_b:unknown,key:string)=>{seen.push(key);return true};n.advance(2000,[b],true,()=>false,emit);n.advance(.1,[b],true,()=>true,emit);assert.equal(seen.length,1);n.advance(.1,[b],true,()=>true,emit);assert.equal(seen.length,1);
 n.advance(2000,[b],false,()=>true,emit);n.advance(59,[b],true,()=>true,emit);assert.equal(seen.length,1);n.advance(1,[b],true,()=>true,emit);assert.equal(seen.length,2);
});

test('only completed petting changes closeness; interruption cannot produce thanks',()=>{
 const e=make(),b=e.birds[0],before=b.intentions.closeness;e.pet(b.id);advance(e,.4);e.drag(b.id,b.x,300);advance(e,3);assert.equal(b.intentions.closeness,before);e.release(b.id);advance(e,2);
 e.pet(b.id);advance(e,5);assert.ok(b.intentions.closeness<.1);assert.equal(b.speech?.key,'thanks_closeness');e.click(b.id);assert.ok(!b.speech?.key.startsWith('thanks_'));
 for(let i=0;i<8;i++){e.pet(b.id);advance(e,.2)}assert.ok(!b.speech?.key.startsWith('thanks_'));
});

test('actual feeding thanks once, preserves initial food bubble and consumes only one item',()=>{
 const e=make(),b=e.birds[0];const item=e.spawnNear('food','nut',b.id)!;let thanks=0,last='';for(let i=0;i<240;i++){e.tick(.05);if(b.speech?.key!==last){last=b.speech?.key||'';if(last==='thanks_food')thanks++}}assert.equal(e.items.some(i=>i.id===item.id),false);assert.equal(thanks,1);assert.ok(b.intentions.food<.1);
});

test('completed exploration distinguishes user thanks from autonomous satisfaction',()=>{
 const e=make(),b=e.birds[0],n=new Needs(),seen:string[]=[];const emit=(_b:unknown,key:string)=>{seen.push(key);return true};
 n.begin(b,'exploration',false);n.complete(b,'exploration');n.advance(.1,[b],true,()=>true,emit);assert.deepEqual(seen,['content_exploration']);
 b.intentions.exploration=.75;n.begin(b,'exploration',true);n.cancel(b.id);assert.equal(n.complete(b,'exploration'),false);n.advance(60,[b],true,()=>false,emit);n.begin(b,'exploration',true);n.complete(b,'exploration');n.advance(.1,[b],true,()=>true,emit);assert.equal(seen.at(-1),'thanks_exploration');
 const before=b.intentions.exploration;e.command(b.id,'walk');advance(e,15);assert.ok(b.intentions.exploration<before);
});

test('pause freezes request clocks; disabling clears pending responses and keeps care independent',()=>{
 const e=make(),b=e.birds[0];advance(e,59);e.setPaused('hidden',true);advance(e,1000);assert.equal(Boolean(b.speech),false);e.setPaused('hidden',false);advance(e,1.2);assert.ok(b.speech?.key.startsWith('needs_'));e.pet(b.id);e.setSettings({needsEnabled:false,careReminders:true});advance(e,5);assert.ok(!/^(needs|thanks|content)_/.test(b.speech?.key||''));assert.equal(e.settings.careReminders,true);e.setSettings({needsEnabled:true});e.click(b.id);advance(e,40);assert.ok(!b.speech?.key.startsWith('needs_'));
});

test('all four birds have three-language requests, thanks and satisfaction for every intention',()=>{
 for(const language of ['zh-CN','zh-TW','en'] as Language[])for(const species of ['crow','heron','gull','dove'] as Species[])for(const key of ['food','closeness','exploration','rest'] as IntentionKey[])for(const kind of ['needs','thanks','content'] as const)assert.ok(needLines(language,species,`${kind}_${key}`)[0]?.length);
});
