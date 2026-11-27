import test from 'node:test';import assert from 'node:assert/strict';
import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';
import {foodsFor,specialActions,type SpecialAction} from '../src/characters/capabilities';
import {speciesList} from '../src/characters/config';

test('special actions reject incompatible birds without adding birds or items',()=>{
 const e=new Engine(cleanSave({settings:{birds:speciesList,autoCalls:false,autoTreasure:false}}));
 for(const b of e.birds)for(const action of ['shiny','fries','neck','coo'] as SpecialAction[]){
  if(specialActions[b.species].includes(action))continue;
  const before=JSON.stringify(e.snapshot());assert.equal(e.special(b.id,action),false);assert.equal(JSON.stringify(e.snapshot()),before);assert.equal(e.items.length,0);
 }
 assert.deepEqual(foodsFor('dove').map(f=>f.id),['grain']);assert.deepEqual(foodsFor('gull').map(f=>f.id),['fish','shrimp','fries']);
 assert.ok(!e.special('missing','shiny'));assert.equal(e.birds.length,4);
});

test('explicit dove request works with automatic calls off and is canceled by user input',()=>{
 const e=new Engine(cleanSave({settings:{birds:['dove'],autoCalls:false,activity:0}}));const b=e.birds[0];let calls=0;
 e.onSound=s=>{if(s.name==='coo_note')calls++};assert.ok(e.special(b.id,'coo'));e.tick(.01);assert.equal(calls,1);
 e.drag(b.id,b.x,b.y);for(let i=0;i<300;i++)e.tick(.01);assert.equal(calls,1);
});

test('new birds explore nearby while old modes survive until a user bulk change',()=>{
 const d=cleanSave({version:1,settings:{birds:['crow','heron']},collection:[{kind:'coin',count:37,discoveredAt:'2026-01-01T00:00:00.000Z'}]});
 const e=new Engine(d);e.resize(1200,700);assert.deepEqual(e.birds.map(b=>b.roaming),['bottom','bottom']);
 const added=e.addBird('gull')!;assert.equal(added.roaming,'nearby');
 e.setRoaming(e.birds[0].id,'desktop');e.drag(e.birds[0].id,400,350);e.release(e.birds[0].id);for(let i=0;i<100;i++)e.tick(.01);
 const positions=e.birds.map(b=>[b.x,b.y]),collection=structuredClone(e.collection),intentions=e.birds.map(b=>({...b.intentions}));
 e.setAllNearby();assert.ok(e.birds.every(b=>b.roaming==='nearby'));assert.deepEqual(e.birds.map(b=>[b.x,b.y]),positions);assert.deepEqual(e.collection,collection);assert.deepEqual(e.birds.map(b=>b.intentions),intentions);
 const restored=new Engine(cleanSave(e.snapshot()));restored.resize(1200,700);assert.ok(restored.birds.every(b=>b.roaming==='nearby'));assert.deepEqual(restored.collection,collection);
 assert.ok(Math.abs(restored.birds[0].y-e.birds[0].y)<.01);
});
