import test from 'node:test';import assert from 'node:assert/strict';import {readFileSync} from 'node:fs';
import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';import type {Manifest} from '../src/core/types';
const manifest=JSON.parse(readFileSync(new URL('../../assets/game/manifest.json',import.meta.url),'utf8')) as Manifest;
test('new birds support ground and airborne commands, feeding, sleep, click and drag',()=>{
 for(const species of ['gull','dove'] as const){
  const e=new Engine(cleanSave({settings:{birds:[species],activity:0,autoTreasure:false}}),()=>.55);e.manifest=manifest;e.resize(1200,700);const b=e.birds[0];
  for(const cmd of ['walk','hop','crouch','fly'] as const){e.command(b.id,cmd);let lifted=false;for(let i=0;i<500;i++){e.tick(.02);lifted||=b.altitude>2}if(cmd==='hop'||cmd==='fly')assert.ok(lifted);assert.ok(!b.manual);assert.equal(b.altitude,0);assert.ok(manifest[species].animations[b.state]);}
  const item=e.spawnNear('food',species==='gull'?'fish':'grain',b.id)!;for(let i=0;i<600;i++)e.tick(.02);assert.ok(!e.items.includes(item));e.rest(b.id);assert.equal(b.state,'sleep');e.click(b.id);assert.equal(b.state,'wake_up');e.pet(b.id);assert.equal(b.state,'pet_happy');e.drag(b.id,350,150);assert.equal(b.state,'dragged');e.release(b.id);for(let i=0;i<400;i++)e.tick(.02);assert.equal(b.altitude,0);assert.notEqual(b.state,'dragged');
 }
});
test('new sprite definitions include real wing cycles and species-specific actions',()=>{
 const validation=JSON.parse(readFileSync(new URL('../../assets/game/validation.json',import.meta.url),'utf8'));
 for(const species of ['gull','dove'] as const){for(const state of ['fly','dragged']){const v=validation.sprites.find((v:{species:string;state:string})=>v.species===species&&v.state===state);assert.equal(v.frames,12);assert.equal(v.uniqueFrames,12);assert.equal(v.partialAlpha,0);assert.ok(v.colors<=18)}assert.ok(manifest[species].animations.idle);assert.equal(manifest[species].animations.neck_extend,undefined)}
 assert.ok(manifest.gull.animations.run.frameCount>1);assert.ok(manifest.gull.animations.fries_pickup.frameCount>1);assert.ok(manifest.dove.animations.coo.frameCount>1);
});
