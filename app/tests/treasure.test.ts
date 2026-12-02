import test from 'node:test';import assert from 'node:assert/strict';
import {AmbientTreasure} from '../src/core/ambientTreasure';
import {cleanCollectionOrder,moveTreasure} from '../src/core/collection';
import {Engine} from '../src/core/engine';import {cleanSave,loadSave,saveData} from '../src/storage/store';
import {showcasePose} from '../src/core/showcase';
import {treasures} from '../src/characters/config';
const advance=(e:Engine,seconds:number)=>{for(let i=0;i<Math.round(seconds*10);i++)e.tick(.1)};

test('ambient clock uses 300–600 active seconds and freezes when disabled or crowless',()=>{
 for(const [random,interval]of [[0,300],[.5,450],[1,600]]){
  const clock=new AmbientTreasure(()=>random);assert.equal(clock.advance(interval-1,true,true),false);
  assert.equal(clock.advance(1000,false,true),false);assert.equal(clock.advance(1000,true,false),false);
  assert.equal(clock.advance(1,true,true),true);assert.equal(clock.advance(1000,true,true),true);
  clock.discovered();assert.equal(clock.advance(interval-1,true,true),false);
 }
});
test('one ambient opportunity is shared by six crows, defers while busy, and collects once',()=>{
 const e=new Engine(cleanSave({settings:{birds:Array(6).fill('crow'),activity:0}}),()=>0);
 e.birds.forEach(b=>e.drag(b.id,b.x,b.y));advance(e,650);assert.equal(e.items.length,0);
 const b=e.birds[0];e.release(b.id);advance(e,25);
 assert.equal(e.collection.reduce((sum,t)=>sum+t.count,0),1);assert.equal(e.items.length,0);
 advance(e,20);assert.equal(e.collection[0].count,1);
});
test('ambient discovery respects pause, no crow, item capacity, and restart without offline rewards',()=>{
 const e=new Engine(cleanSave({settings:{birds:['heron'],activity:0}}),()=>0);
 advance(e,400);assert.equal(e.items.length,0);e.addBird('crow');e.setPaused('hidden',true);advance(e,400);e.setPaused('hidden',false);
 advance(e,200);assert.equal(e.collection.length,0);
 for(let i=0;i<16;i++)e.spawn('food','fish');e.birds.forEach(b=>e.drag(b.id,b.x,b.y));advance(e,150);assert.equal(e.items.length,16);
 e.items=[];e.release(e.birds[1].id);advance(e,30);assert.equal(e.collection[0]?.count,1);
 const restored=new Engine(cleanSave(e.snapshot()),()=>0,()=>new Date('2035-01-01'));advance(restored,200);assert.equal(restored.collection[0]?.count,1);
});
test('interrupted ambient treasure can be reclaimed after switch/remove without duplicate count',()=>{
 for(const action of ['drag','switch','remove']as const){
  const e=new Engine(cleanSave({settings:{birds:['crow','crow'],activity:0}}),()=>0);e.birds.forEach(b=>e.drag(b.id,b.x,b.y));advance(e,301);
  const first=e.birds[0];e.release(first.id);advance(e,.6);const item=e.items[0];assert.ok(item);
  if(action==='drag'){e.drag(first.id,first.x,first.y);e.release(first.id)}else if(action==='switch')e.switchBird(first.id,'heron');else e.removeBird(first.id);
  e.birds.filter(b=>b.state==='dragged').forEach(b=>e.release(b.id));advance(e,30);
  assert.equal(e.collection.reduce((sum,t)=>sum+t.count,0),1,action);assert.equal(e.items.length,0,action);
 }
});
test('collection order is sanitized, reorderable and persists without changing treasures',()=>{
 const old={version:2,settings:{autoTreasure:false,collectionOrder:['star','invalid','star','coin',null]},collection:[{kind:'coin',count:4,discoveredAt:'2026-01-01T00:00:00.000Z'}]};
 const cleaned=cleanSave(old);assert.equal(cleaned.settings.autoTreasure,false);assert.equal(cleaned.settings.collectionOrder.length,treasures.length);assert.deepEqual(cleaned.settings.collectionOrder.slice(0,2),['star','coin']);
 const before=structuredClone(cleaned.collection);cleaned.settings.collectionOrder=moveTreasure(cleaned.settings.collectionOrder,'coin','star');assert.equal(cleaned.settings.collectionOrder[0],'coin');
 const memory=new Map<string,string>(),storage={getItem:(k:string)=>memory.get(k)||null,setItem:(k:string,v:string)=>{memory.set(k,v)}};
 assert.ok(saveData(storage,cleaned));assert.deepEqual(loadSave(storage),cleaned);assert.deepEqual(cleaned.collection,before);
 assert.equal(cleanSave(null).settings.autoTreasure,true);assert.equal(cleanCollectionOrder(null).length,treasures.length);
});

test('ambient discovery selects all equal unseen buckets and claims its shiny ahead of nearby food',()=>{
 const kinds=treasures.map(t=>t.id);
 for(let index=0;index<kinds.length;index++){
  let random=0;const e=new Engine(cleanSave({settings:{birds:['crow'],activity:0}}),()=>random),b=e.birds[0];
  e.drag(b.id,b.x,b.y);advance(e,301);e.spawn('food','nut',b.x);random=(index+.5)/kinds.length;
  e.release(b.id);advance(e,.5);advance(e,.1);const shiny=e.items.find(i=>i.type==='shiny');
  assert.equal(shiny?.kind,kinds[index]);assert.equal(b.targetItem,shiny?.id);assert.equal(b.task,'shiny');
 }
});
test('collection preview animates detached poses without moving or rewarding live birds',()=>{
 const e=new Engine(cleanSave(null)),before=structuredClone(e.snapshot()),bird=structuredClone(e.birds[0]);const states=new Set<string>();
 for(let i=0;i<100;i++){const pose=showcasePose(e.birds[0],i/10,true);states.add(pose.state);assert.notEqual(pose,e.birds[0])}
 for(const state of ['walk','look_around','pickup_item','carry_item','showoff','idle'])assert.ok(states.has(state));
 assert.deepEqual(e.birds[0],bird);assert.deepEqual(e.snapshot(),before);
});
