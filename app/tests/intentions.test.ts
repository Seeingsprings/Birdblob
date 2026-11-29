import test from 'node:test';import assert from 'node:assert/strict';import {readFileSync} from 'node:fs';
import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';import type {Manifest} from '../src/core/types';
const manifest=JSON.parse(readFileSync(new URL('../public/assets/game/manifest.json',import.meta.url),'utf8')) as Manifest;
const advance=(e:Engine,s:number)=>{for(let i=0;i<s*20;i++)e.tick(.05)};
test('intentions respond to petting and food, remain independent and never decay offline',()=>{
 const e=new Engine(cleanSave({settings:{needsEnabled:true}}),()=>.4,()=>new Date('2026-01-01'));e.manifest=manifest;const b=e.birds[0],before=b.intentions.closeness;e.pet(b.id);advance(e,2);assert.ok(b.intentions.closeness<before);assert.ok(e.birds[1].intentions.closeness>0);
 e.spawn('food','nut',b.x);advance(e,8);assert.ok(b.intentions.food<.2);
 const snapshot=e.snapshot(),restored=new Engine(cleanSave(snapshot),()=>.4,()=>new Date('2026-12-31'));assert.deepEqual(restored.birds[0].intentions,b.intentions);
 e.setPaused('hidden',true);const v=structuredClone(b.intentions);advance(e,100);assert.deepEqual(b.intentions,v);
});
test('display gift is click-once, expires, respects cooldown and never changes collection',()=>{
 const e=new Engine(cleanSave(null),()=>.1);e.manifest=manifest;const b=e.birds[0];e.spawn('shiny','coin',b.x);advance(e,8);assert.equal(e.collection[0].count,1);assert.equal(e.gifts.length,1);const id=e.gifts[0].id;e.receiveGift(id);e.receiveGift(id);assert.equal(e.gifts.length,0);assert.equal(e.collection[0].count,1);
 e.spawn('shiny','coin',b.x);advance(e,10);assert.equal(e.gifts.length,0);assert.equal(e.collection[0].count,1);
 e.gifts.push({id:'temporary',owner:b.id,kind:'coin',x:200,y:e.ground,until:e.time+.1});advance(e,.2);assert.equal(e.gifts.length,0);
});
test('removing gift owner or switching species cleans gift and reservations',()=>{
 const e=new Engine(cleanSave(null));const b=e.birds[0];e.gifts.push({id:'x',owner:b.id,kind:'coin',x:100,y:100,until:50});e.switchBird(b.id,'heron');assert.equal(e.gifts.length,0);e.gifts.push({id:'y',owner:b.id,kind:'coin',x:100,y:100,until:50});e.removeBird(b.id);assert.equal(e.gifts.length,0);
});
