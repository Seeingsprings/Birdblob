import test from 'node:test';import assert from 'node:assert/strict';import {readFileSync} from 'node:fs';
import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';import type {Manifest} from '../src/core/types';import {flightPlan,flightPoint} from '../src/core/motion';
const manifest=JSON.parse(readFileSync(new URL('../public/assets/game/manifest.json',import.meta.url),'utf8')) as Manifest;
const make=()=>{const e=new Engine(cleanSave(null),()=>.7);e.manifest=manifest;return e};
test('both species complete walk, crouch and flight with visible altitude',()=>{
 for(const species of ['crow','heron'] as const)for(const command of ['walk','crouch','fly'] as const){
 const e=make(),b=e.birds.find(b=>b.species===species)!;e.command(b.id,command);const seen=new Set<string>();let highest=b.y;
 for(let i=0;i<300;i++){e.tick(.05);seen.add(b.state);highest=Math.min(highest,b.y);if(seen.has('idle'))break}
 assert.ok(seen.has('idle'));for(const state of command==='fly'?['takeoff','fly','land']:command==='crouch'?['crouch_down','crouch_hold','stand_up']:['walk'])assert.ok(seen.has(state),`${species}/${state}`);
 if(command==='fly')assert.ok(highest<e.ground-10);assert.equal(b.y,e.ground);
 }
});
test('airborne ground command lands first and drag cancels queued command',()=>{
 const e=make(),b=e.birds[0];e.command(b.id,'fly');for(let i=0;i<35;i++)e.tick(.05);assert.equal(b.state,'fly');e.command(b.id,'crouch');assert.equal(b.state,'land');assert.equal(b.pendingCommand,'crouch');e.drag(b.id,200,100);assert.equal(b.pendingCommand,undefined);e.release(b.id);for(let i=0;i<40;i++)e.tick(.05);assert.notEqual(b.state,'dragged');
});
test('flight curve starts and ends grounded and respects safe top and edges',()=>{
 const f=flightPlan(-100,9999,1000,430,3);for(let i=0;i<=100;i++){const p=flightPoint(f,i/100);assert.ok(p.x>=138&&p.x<=862);assert.ok(p.y>=248)}assert.equal(flightPoint(f,0).y,430);assert.ok(Math.abs(flightPoint(f,1).y-430)<1e-6);
});
