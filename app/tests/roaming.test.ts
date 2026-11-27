import test from 'node:test';import assert from 'node:assert/strict';import {Engine} from '../src/core/engine';import {cleanSave,collect} from '../src/storage/store';import {roamingPoint,reachable,itemPoint} from '../src/core/roaming';
const advance=(e:Engine,seconds:number)=>{for(let i=0;i<seconds*60;i++)e.tick(1/60)};
function make(){const e=new Engine(cleanSave({settings:{activity:0,autoTreasure:false}}),()=>.99);e.resize(1400,900);return e}
test('per-bird roaming and normalized stable perch survive restart without restoring flight',()=>{
 const e=make(),b=e.birds[0];e.setRoaming(b.id,'desktop');e.drag(b.id,500,400);e.release(b.id);advance(e,1);assert.equal(b.y,412);assert.equal(b.altitude,0);assert.equal(e.birds[1].roaming,'bottom');
 const stable=structuredClone(b.perch);e.command(b.id,'fly');advance(e,1);assert.equal(b.state,'fly');
 const restored=new Engine(cleanSave(e.snapshot()),()=>.99);restored.resize(1400,900);const bird=restored.birds[0];assert.equal(bird.roaming,'desktop');assert.equal(bird.state,'idle');assert.equal(bird.altitude,0);assert.ok(Math.abs(bird.x-stable.x*1400)<.01);assert.ok(Math.abs(bird.y-stable.y*restored.ground)<.01);
 restored.resize(320,360);assert.ok(bird.y<=restored.ground&&bird.y>=85*restored.scale);assert.equal(bird.flight,undefined);
});
test('nearby targets and dropped items stay inside the independent 220 DIP region',()=>{
 const e=make(),b=e.birds[0];e.setRoaming(b.id,'nearby');e.drag(b.id,600,400);e.release(b.id);advance(e,1);const center={...b.anchor};
 let seed=32;const rng=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
 for(let i=0;i<1000;i++){const p=roamingPoint(b,e,rng,true);assert.ok(reachable(b,p,e));b.x=p.x;b.y=b.surfaceY=p.y;assert.ok(reachable(b,itemPoint(b,e,rng,90),e))}
 assert.deepEqual(b.anchor,center);e.setRoaming(e.birds[1].id,'desktop');assert.equal(b.roaming,'nearby');
});
test('free walking uses both coordinates and free pickup never pulls the bird to the bottom',()=>{
 const e=make(),b=e.birds[0];e.setRoaming(b.id,'desktop');e.drag(b.id,400,380);e.release(b.id);advance(e,1);
 const food=e.spawnNear('food','nut',b.id)!;assert.equal(food.y,b.surfaceY);assert.ok(food.y<e.ground);advance(e,8);assert.equal(e.items.length,0);assert.ok(b.y<e.ground);assert.equal(b.altitude,0);
 const startY=b.y;e.random=()=>.5;e.command(b.id,'walk');advance(e,12);assert.notEqual(b.y,startY);assert.equal(b.y,b.surfaceY);assert.equal(b.altitude,0);
 const item=e.spawnNear('shiny','coin',b.id)!;assert.ok(item.y<e.ground);advance(e,12);assert.equal(e.collection[0].count,1);assert.equal(e.items.length,0);
});
test('high-level pickup releases reservations on drag, switch and removal without duplicate accounting',()=>{
 for(const action of ['drag','switch','remove']){
  const e=make(),b=e.birds[0];e.addBird('crow');e.setRoaming(b.id,'desktop');e.drag(b.id,500,350);e.release(b.id);advance(e,1);const i=e.spawnNear('shiny','key',b.id)!;assert.equal(i.claimedBy,b.id);
  if(action==='drag'){e.drag(b.id,b.x,b.y);e.release(b.id)}else if(action==='switch')e.switchBird(b.id,'heron');else e.removeBird(b.id);
  assert.equal(i.claimedBy,undefined);const other=e.birds.find(b=>b.species==='crow')!;e.setRoaming(other.id,'desktop');advance(e,25);assert.equal(e.collection.reduce((n,t)=>n+t.count,0),1);assert.equal(e.items.length,0);
 }
});
test('old saves default to bottom and corrupt new profile fields preserve collections',()=>{
 const collection=collect([],'coin',new Date('2026-01-01'));for(const version of [1,2]){
  const d=cleanSave({version,settings:{birds:['crow']},collection,profiles:[{id:'crow',roaming:'bad',perch:{x:NaN,y:1},anchor:{x:-4,y:8}}]});assert.equal(d.profiles![0].roaming,'bottom');assert.equal(d.profiles![0].perch,undefined);assert.deepEqual(d.profiles![0].anchor,{x:0,y:1});assert.deepEqual(d.collection,collection);
 }
});
test('recall reaches the bottom and keeps the selected freedom setting',()=>{const e=make(),b=e.birds[0];e.setRoaming(b.id,'desktop');e.drag(b.id,400,330);e.release(b.id);advance(e,1);e.recall(b.id);advance(e,4);assert.equal(b.y,e.ground);assert.equal(b.altitude,0);assert.equal(b.roaming,'desktop')});
test('resizing a nearby bird keeps both its anchor and stable position within the resized region',()=>{
 const e=make(),b=e.birds[0];e.setRoaming(b.id,'nearby');e.drag(b.id,600,400);e.release(b.id);advance(e,1);b.x+=200;b.targetX=b.x;e.resize(2800,1800);assert.ok(reachable(b,{x:b.x,y:b.surfaceY},e));e.resize(320,360);assert.ok(reachable(b,{x:b.x,y:b.surfaceY},e));assert.equal(b.altitude,0);
});
