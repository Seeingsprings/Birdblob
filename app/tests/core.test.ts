import test from 'node:test';import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {Engine} from '../src/core/engine';import {cleanSave,collect,saveData,loadSave,STORAGE_KEY} from '../src/storage/store';import type {Manifest} from '../src/core/types';
const manifest=JSON.parse(readFileSync(new URL('../public/assets/game/manifest.json',import.meta.url),'utf8')) as Manifest;
function make(random=()=>.4){const e=new Engine(cleanSave(null),random,()=>new Date('2026-11-26T12:00:00+08:00'));e.manifest=manifest;return e}
const advance=(e:Engine,s:number)=>{for(let i=0;i<s*20;i++)e.tick(.05)};
test('crow notices, claims, picks up, shows off and saves an item exactly once',()=>{
  const e=make();const crow=e.birds.find(b=>b.species==='crow')!;e.spawn('shiny','coin',crow.x+40);
  const states=new Set<string>();let saves=0;e.onSave=()=>saves++;
  for(let i=0;i<400;i++){e.tick(.05);states.add(crow.state)}
  for(const state of ['shiny_notice','shiny_excite','walk','pickup_item','carry_item','showoff'])assert.ok(states.has(state),state);
  assert.equal(e.collection[0]?.kind,'coin');assert.equal(e.collection[0]?.count,1);assert.equal(e.items.length,0);assert.ok(saves>=1);assert.equal(e.collection[0].count,1);
});
test('interrupting a collection releases the item for another attempt',()=>{
  const e=make();const b=e.birds[0],item=e.spawn('shiny','marble',b.x+100)!;e.tick(.05);assert.equal(item.claimedBy,b.id);
  e.drag(b.id,b.x,100);assert.equal(item.claimedBy,undefined);assert.equal(b.targetItem,undefined);advance(e,2);assert.equal(b.state,'dragged');e.release(b.id);advance(e,22);assert.equal(e.collection.find(t=>t.kind==='marble')?.count,1);
});
test('feeding a preferred bird consumes food and returns to a legal state',()=>{
  const e=make();const b=e.birds.find(b=>b.species==='heron')!;e.spawn('food','fish',b.x);advance(e,8);assert.equal(e.items.length,0);assert.notEqual(b.state,'eat');assert.equal(e.collection.length,0);
});
test('neck animation completion chains through hold and retract, without moving the base',()=>{
  const e=make();const b=e.birds[1],x=b.x,y=b.y;const seen=new Set<string>();e.neck(b.id);
  for(let i=0;i<120;i++){e.tick(.05);seen.add(b.state);assert.equal(b.x,x);assert.equal(b.y,y)}
  for(const s of ['neck_extend','neck_hold','neck_retract','idle'])assert.ok(seen.has(s),s);
});
test('super extension has a separate extended hold and reverse sequence',()=>{
  const e=make();const b=e.birds[1],seen=new Set<string>();e.neck(b.id,true);for(let i=0;i<160;i++){e.tick(.05);seen.add(b.state)}
  for(const s of ['neck_super_extend','neck_super_hold','neck_super_retract','idle'])assert.ok(seen.has(s),s);
});
test('drag, release, narrow-screen resize and prolonged random activity stay bounded',()=>{
  let seed=123;const rng=()=>((seed=(seed*1664525+1013904223)>>>0)/4294967296);const e=make(rng);
  for(const [w,h] of [[1200,550],[320,430],[210,240],[1920,1000]]){
    e.resize(w,h);for(const b of e.birds){e.drag(b.id,-999,-999);assert.ok(b.x>=e.margin);e.release(b.id)}advance(e,6);
    for(let i=0;i<2500;i++){if(i%220===0)e.spawn('shiny');e.tick(.05);for(const b of e.birds){assert.ok(Number.isFinite(b.x)&&Number.isFinite(b.y));assert.ok(b.x>=e.margin&&b.x<=Math.max(e.margin,e.width-e.margin));assert.ok(b.y<=e.ground);assert.notEqual(b.state,'dragged')}}
  }
});
test('clicks and petting override sleep and do not pile up bubbles',()=>{
  const e=make();const b=e.birds[0];e.rest(b.id);e.click(b.id);assert.equal(b.state,'wake_up');for(let i=0;i<10;i++)e.click(b.id);assert.equal(b.speech?.key,'repeat');e.pet(b.id);assert.equal(b.state,'pet_happy');assert.ok(!Array.isArray(b.speech));e.setSettings({bubbles:false});assert.equal(b.speech,undefined);
});
test('resizing preserves relative positions instead of piling birds at one edge',()=>{
  const e=make();e.resize(350,420);assert.ok(Math.abs(e.birds[0].x-e.birds[1].x)>140);for(const b of e.birds){e.resize(210,200);e.drag(b.id,10,10);assert.ok(b.y<=e.ground)}
});
test('treasure deduplication preserves first discovery without growing duplicate counts',()=>{
  const first=new Date('2026-11-25T01:00:00Z'),second=new Date('2026-11-26T01:00:00Z');let c=collect([],'key',first);c=collect(c,'key',second);assert.equal(c.length,1);assert.equal(c[0].count,1);assert.equal(c[0].discoveredAt,first.toISOString());assert.deepEqual(collect(c,'invalid',second),c);
});
test('storage recovers from corrupt JSON and sanitizes untrusted persisted settings',()=>{
  assert.deepEqual(loadSave({getItem:()=>'{broken'}),cleanSave(null));const data=cleanSave({settings:{scale:999,volume:NaN,activity:-2,language:'invalid',birds:['dinosaur'],nicknames:{crow:'x'.repeat(80)}},collection:[{kind:'coin',count:2,discoveredAt:'bad date'}]});assert.equal(data.settings.scale,4);assert.equal(data.settings.volume,.2);assert.equal(data.settings.activity,0);assert.equal(data.settings.language,'zh-CN');assert.equal(data.settings.nicknames.crow.length,16);assert.equal(data.collection.length,0);assert.ok(data.settings.birds.length);
});
test('settings, names, species and treasures round-trip; storage failure is recoverable',()=>{
  const map=new Map<string,string>(),storage={getItem:(k:string)=>map.get(k)||null,setItem:(k:string,v:string)=>{map.set(k,v)}};const e=make();e.setSettings({muted:true,nicknames:{...e.settings.nicknames,crow:'小煤球',heron:'小夜'}});e.collection=collect([],'star',new Date());const data={version:1 as const,settings:e.settings,collection:e.collection};assert.ok(saveData(storage,data));assert.ok(map.has(STORAGE_KEY));assert.deepEqual(loadSave(storage),cleanSave(data));assert.equal(saveData({setItem:()=>{throw Error('quota')}},data),false);
});
test('manifest contains valid completion targets, sound triggers and real frame counts',()=>{
  for(const [species,character]of Object.entries(manifest))for(const [state,anim]of Object.entries(character.animations)){
    assert.equal(anim.frameWidth,96);assert.equal(anim.frameHeight,96);assert.ok(anim.fps>=6&&anim.fps<=12);assert.ok(anim.frameCount>=1);assert.ok(anim.file.startsWith('/assets/game/'+species+'/'));if(!anim.loop)assert.ok(anim.next&&character.animations[anim.next],species+'/'+state);for(const trigger of anim.soundFrames||[])assert.ok(trigger.frame>=0&&trigger.frame<anim.frameCount);
  }
});
