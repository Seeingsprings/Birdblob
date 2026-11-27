import test from 'node:test';import assert from 'node:assert/strict';import {readFileSync} from 'node:fs';import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';import type {Manifest,Item} from '../src/core/types';import type {FrySession} from '../src/core/fries';
const manifest=JSON.parse(readFileSync(new URL('../public/assets/game/manifest.json',import.meta.url),'utf8')) as Manifest;
function reservation(e:Engine,item:Item){
 if(item.claimedBy==='fries:'+item.id){const s=(e as unknown as {frySessions:Map<string,FrySession>}).frySessions.get(item.id);assert.equal(s?.phase,'approach');assert.ok(s!.birds.length>=1&&s!.birds.length<=2);for(const id of s!.birds)assert.ok(e.birds.some(b=>b.id===id&&b.targetItem===item.id));}
 else assert.ok(e.birds.some(b=>b.id===item.claimedBy&&b.targetItem===item.id));
}
test('six birds run for 30 simulated minutes with varied commands and bounded queues',()=>{
 let seed=351;const rng=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);const data=cleanSave({settings:{birds:['crow','heron','crow','heron','crow','heron']}}),e=new Engine(data,rng);e.manifest=manifest;e.resize(1440,900);
 for(let i=0;i<36000;i++){
  const b=e.birds[Math.floor(rng()*6)];if(i%260===0)e.spawn('shiny');if(i%430===0)e.spawn('food');if(i%550===0)e.command(b.id,['walk','crouch','fly'][i%3] as 'walk'|'crouch'|'fly');if(i%370===0)e.pet(b.id);if(i%710===0){e.drag(b.id,300,200);e.release(b.id)}if(i%900===0&&e.gifts.length)e.receiveGift(e.gifts[0].id);
  e.tick(.05);assert.ok(e.items.length<=16);assert.ok(e.gifts.length<=1);assert.ok((e as unknown as {scheduled:unknown[]}).scheduled.length<=24);
  for(const bird of e.birds){assert.ok(Number.isFinite(bird.x)&&Number.isFinite(bird.y));assert.ok(bird.x>=e.margin&&bird.x<=e.width-e.margin);assert.ok(bird.y<=e.ground+.001);for(const v of Object.values(bird.intentions))assert.ok(v>=0&&v<=1)}
  for(const item of e.items)if(item.claimedBy)reservation(e,item);
 }
 assert.ok(e.time>=1799);assert.ok(e.collection.length>0);
});
test('resizing an airborne bird cancels the obsolete flight path and lands safely',()=>{
 const e=new Engine(cleanSave(null),()=>.7);e.manifest=manifest;const b=e.birds[0];e.command(b.id,'fly');for(let i=0;i<35;i++)e.tick(.05);e.resize(320,240);for(let i=0;i<50;i++){e.tick(.05);assert.ok(b.y<=e.ground+.001);assert.ok(b.x>=e.margin&&b.x<=e.width-e.margin)}
});
test('collection confirmation sound is emitted only when the collection commits',()=>{
 const e=new Engine(cleanSave(null),()=>.4);e.manifest=manifest;let count=0;e.onSound=s=>{if(s.name==='collect')count++};e.spawn('shiny','coin',e.birds[0].x);for(let i=0;i<200;i++)e.tick(.05);assert.equal(e.collection[0].count,1);assert.equal(count,1);
});

test('six birds in mixed roaming modes keep shared screen coordinates and tasks legal for 30 minutes',()=>{
 let seed=374;const rng=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296),e=new Engine(cleanSave({settings:{birds:['crow','heron','crow','heron','crow','heron']}}),rng);e.manifest=manifest;e.resize(1600,1000);
 e.birds.forEach((b,i)=>{e.setRoaming(b.id,(['bottom','nearby','desktop'] as const)[i%3]);if(b.roaming!=='bottom'){e.drag(b.id,300+i*150,400+i*50);e.release(b.id)}});
 let hops=0;
 for(let i=0;i<36000;i++){
  const b=e.birds[i%6];if(i%350===0)e.spawnNear('shiny','coin',e.birds.find(b=>b.species==='crow')!.id);if(i%510===0)e.spawnNear('food',b.species==='crow'?'nut':'fish',b.id);
  if(i%600===0)e.command(b.id,['walk','hop','fly'][Math.floor(i/600)%3] as 'walk'|'hop'|'fly');if(i%1200===0){e.drag(b.id,b.x,380);e.release(b.id)}
  e.tick(.05);
  for(const bird of e.birds){assert.ok(Number.isFinite(bird.x)&&Number.isFinite(bird.y));assert.ok(Math.abs(bird.y-(bird.surfaceY-bird.altitude))<1e-6);assert.ok(bird.altitude>=-1e-8);assert.ok(bird.surfaceY<=e.ground+1e-6);assert.ok(bird.x>=e.margin&&bird.x<=e.width-e.margin);assert.ok(bird.y>=85*e.scale+7.99);if(bird.state==='hop'){hops++;assert.ok((bird.hopsRemaining??0)<=2)}}
  for(const item of e.items)if(item.claimedBy)reservation(e,item);assert.ok(e.items.length<=16);
 }
 assert.ok(hops>0);assert.ok(e.collection.length>0);
});
