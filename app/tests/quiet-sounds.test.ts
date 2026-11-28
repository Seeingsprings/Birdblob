import test from 'node:test';import assert from 'node:assert/strict';import {readFileSync} from 'node:fs';
import {AmbientCalls} from '../src/core/ambientCalls';import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';import type {Manifest} from '../src/core/types';
const manifest=JSON.parse(readFileSync(new URL('../../assets/game/manifest.json',import.meta.url),'utf8')) as Manifest;
const advance=(e:Engine,t:number)=>{for(let i=0;i<t*100;i++)e.tick(.01)};
test('locomotion atlases never emit footsteps; real hops land once and interrupted hops do not',()=>{
 for(const species of ['crow','heron','gull','dove'] as const){for(const state of ['walk','run','carry_item','fries_escape','hop'] as const)assert.ok(!(manifest[species].animations[state]?.soundFrames||[]).some(s=>s.sound==='step'));
 const e=new Engine(cleanSave({settings:{birds:[species],activity:0,autoCalls:false,autoTreasure:false}}),()=>.5,()=>new Date(2026,10,28,14));e.manifest=manifest;e.resize(1200,700);const b=e.birds[0],sounds:string[]=[];e.onSound=s=>sounds.push(s.name);e.command(b.id,'hop');advance(e,1);assert.equal(sounds.filter(s=>s==='hop_land').length,1);e.command(b.id,'hop');advance(e,.2);e.drag(b.id,300,300);advance(e,1);assert.equal(sounds.filter(s=>s==='hop_land').length,1)}
});
test('ambient voices share a 15 second gap, defer busy birds, forget removed birds and reset on disable',()=>{
 const c=new AmbientCalls(()=>0),ids=['a','b'];assert.equal(c.advance(0,true,ids,()=>true),undefined);assert.equal(c.advance(89.9,true,ids,()=>true),undefined);assert.equal(c.advance(90,true,ids,()=>false),undefined);assert.equal(c.advance(100,true,ids,()=>true),'a');assert.equal(c.advance(114.9,true,ids,()=>true),undefined);assert.equal(c.advance(115,true,ids,()=>true),'b');c.advance(116,false,ids,()=>true);assert.equal(c.advance(120,true,['b'],()=>true),undefined);assert.equal(c.advance(210,true,['b'],()=>true),'b');
});
test('manual calls survive disabled ambience and awake/land before calling',()=>{
 const e=new Engine(cleanSave({settings:{birds:['crow'],activity:0,autoCalls:false}}),()=>.5);e.manifest=manifest;const b=e.birds[0];e.rest(b.id);assert.ok(e.callBird(b.id));assert.equal(b.state,'wake_up');advance(e,2);assert.notEqual(b.state,'sleep');assert.equal(e.callBird('missing'),false);
});
