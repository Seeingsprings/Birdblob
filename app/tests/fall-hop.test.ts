import test from 'node:test';import assert from 'node:assert/strict';import {readFileSync} from 'node:fs';import {createFall,advanceFall,fallDefaults} from '../src/core/fall';import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';import type {Manifest} from '../src/core/types';
const manifest=JSON.parse(readFileSync(new URL('../public/assets/game/manifest.json',import.meta.url),'utf8')) as Manifest;
const make=()=>{const e=new Engine(cleanSave({settings:{activity:0,autoTreasure:false}}),()=>.7);e.resize(1200,900);e.manifest=manifest;return e};const advance=(e:Engine,s:number)=>{for(let i=0;i<s*120;i++)e.tick(1/120)};
test('fixed step fall produces identical heights at 30, 60 and 120 FPS including bounce',()=>{
 for(const strength of [0,.5,1])for(const bounce of [0,.15,1]){
  const outputs=[30,60,120].map(fps=>{const f=createFall(500),trace:number[]=[];for(let second=0;second<5;second++){for(let i=0;i<fps;i++)advanceFall(f,1/fps,strength,bounce);trace.push(f.height)}assert.ok(f.settled);assert.ok(f.impacts<=3);return trace});assert.deepEqual(outputs[0],outputs[1]);assert.deepEqual(outputs[1],outputs[2]);
 }
});
test('strength changes acceleration, bounce changes recoil and every case settles without crossing ground',()=>{
 const light=createFall(400),strong=createFall(400);for(let i=0;i<30;i++){advanceFall(light,1/120,0,0);advanceFall(strong,1/120,1,0)}assert.ok(strong.height<light.height);
 const f=createFall(400);let rebounded=false;for(let i=0;i<1000;i++){advanceFall(f,1/120,1,1);assert.ok(f.height>=0);if(f.impacts&&f.velocity<0)rebounded=true}assert.ok(rebounded);assert.ok(f.settled);assert.equal(f.height,0);
});
test('free release settles nearby, bottom release falls to floor and paused motion consumes no time',()=>{
 for(const mode of ['bottom','desktop','nearby'] as const){const e=make(),b=e.birds[0];e.setRoaming(b.id,mode);e.drag(b.id,450,350);const before=structuredClone(b.perch);e.release(b.id);if(mode==='bottom')assert.deepEqual(b.perch,before,'airborne position is not persisted');const y=b.y;e.setPaused('hidden',true);advance(e,5);assert.equal(b.y,y);e.setPaused('hidden',false);advance(e,4);assert.equal(b.y,mode==='bottom'?e.ground:362);assert.equal(b.altitude,0);assert.equal(b.fall,undefined)}
});
test('fall interruption, repeated drag, resize and queued command leave no stale motion',()=>{
 const e=make(),b=e.birds[0];e.drag(b.id,400,300);e.release(b.id);advance(e,.2);const y=b.y;e.pet(b.id);assert.equal(b.y,y);advance(e,3);assert.equal(b.y,e.ground);e.command(b.id,'hop');advance(e,.25);assert.ok(b.altitude>0);e.drag(b.id,500,400);assert.equal(b.hop,undefined);assert.equal(b.altitude,0);e.release(b.id);e.command(b.id,'crouch');advance(e,5);assert.ok(['crouch_down','crouch_hold','stand_up','idle'].includes(b.state));assert.equal(b.pendingCommand,undefined);e.drag(b.id,500,300);e.release(b.id);e.resize(320,360);assert.equal(b.fall,undefined);assert.equal(b.hop,undefined);assert.equal(b.altitude,0);
});
test('both species hop with real height and displacement exactly once for the manual command',()=>{
 for(const species of ['crow','heron'] as const){const e=make(),b=e.birds.find(b=>b.species===species)!,x=b.x;let max=0,finished=0,previous=b.state;e.command(b.id,'hop');for(let i=0;i<120;i++){e.tick(1/120);max=Math.max(max,b.altitude);if(previous==='hop'&&b.state!=='hop')finished++;previous=b.state}assert.ok(max>5);assert.notEqual(b.x,x);assert.equal(b.altitude,0);assert.equal(b.hop,undefined);assert.equal(finished,1)}
});
test('drop settings preserve in-flight trajectory and do not affect hop or flight cadence',()=>{
 const a=make(),b=make();a.setSettings({fallStrength:0,fallBounce:0});b.setSettings({fallStrength:1,fallBounce:1});for(const command of ['hop','fly'] as const){a.command(a.birds[0].id,command);b.command(b.birds[0].id,command);for(let i=0;i<240;i++){a.tick(1/120);b.tick(1/120);assert.equal(a.birds[0].y,b.birds[0].y);assert.equal(a.birds[0].x,b.birds[0].x)}}
 a.command(a.birds[0].id,'fly');advance(a,1);const flight=a.birds[0].flight;a.setSettings({...fallDefaults});assert.equal(a.birds[0].flight,flight);
 const cleaned=cleanSave({settings:{fallStrength:-99,fallBounce:Infinity}});assert.equal(cleaned.settings.fallStrength,0);assert.equal(cleaned.settings.fallBounce,fallDefaults.fallBounce);
});
