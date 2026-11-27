import test from 'node:test';import assert from 'node:assert/strict';import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';
const advance=(e:Engine,t:number)=>{for(let i=0;i<t*100;i++)e.tick(.01)};
function make(random=()=>0){const e=new Engine(cleanSave({settings:{birds:['gull','crow'],autoTreasure:false,activity:0}}),random);e.resize(1200,700);const [g,c]=e.birds;g.x=450;c.x=530;return e}
test('gull rushes, picks up, escapes within its range and eats each fry once',()=>{
 const e=make(()=>.8),g=e.birds[0],before=g.intentions.food,item=e.spawn('food','fries',490)!;assert.equal(g.state,'run');let states=new Set<string>(),saves=0;e.onSave=()=>saves++;
 for(let i=0;i<800;i++){e.tick(.01);states.add(g.state);assert.ok(g.x>=e.margin&&g.x<=e.width-e.margin)}
 for(const state of ['run','fries_pickup','fries_escape','eat'])assert.ok(states.has(state),state);assert.ok(!e.items.includes(item));assert.ok(g.intentions.food<before);assert.equal(e.collection.length,0);assert.ok(saves>0);assert.equal(g.targetItem,undefined);
});
test('shared contest lets nearest arrival win and exact ties favour gull',()=>{
 const e=make(),[g,c]=e.birds;e.spawn('food','fries',520);assert.equal(g.state,'run');assert.equal(c.state,'run');advance(e,.2);assert.equal(c.state,'fries_pickup');advance(e,5);assert.equal(e.items.length,0);assert.equal(g.targetItem,undefined);assert.equal(c.targetItem,undefined);
 const tie=make(),[a,b]=tie.birds;a.x=b.x=500;tie.spawn('food','fries',500);tie.tick(.01);assert.equal(a.state,'fries_pickup');assert.notEqual(b.state,'fries_pickup');
});
test('user commands, sleep, existing food and flight are not interrupted by fries',()=>{
 for(const action of ['click','pet','drag','rest','walk','fly','eat'] as const){const e=make(),g=e.birds[0];e.birds[1].x=1000;
  if(action==='click')e.click(g.id);else if(action==='pet')e.pet(g.id);else if(action==='drag')e.drag(g.id,g.x,g.y);else if(action==='eat'){e.spawn('food','fish',g.x);e.tick(.01);}else e.command(g.id,action);
  const state=g.state;e.spawn('food','fries',g.x+20);assert.equal(g.state,state,action);e.tick(.01);assert.notEqual(g.state,'run',action);
 }
});
test('interrupting either bird releases one item and clears both tasks before reclamation',()=>{
 for(const phase of ['approach','pickup','escape'] as const)for(const action of ['drag','switch','remove','resize'] as const){
  const e=make(),g=e.birds[0],item=e.spawn('food','fries',490)!;if(phase==='pickup')advance(e,.3);if(phase==='escape')advance(e,.9);
  if(action==='drag')e.drag(g.id,g.x,g.y);else if(action==='switch')e.switchBird(g.id,'dove');else if(action==='remove')e.removeBird(g.id);else e.resize(1000,700);
  assert.equal(item.claimedBy,undefined,phase+'/'+action);for(const b of e.birds)assert.equal(b.targetItem,undefined);
  if(g.state==='dragged')e.release(g.id);advance(e,25);assert.equal(e.items.length,0,phase+'/'+action);assert.equal(e.collection.length,0);
 }
});
test('contest cooldown is global and pause freezes both motion and opportunity',()=>{
 const e=make(),[g,c]=e.birds;e.spawn('food','fries',490);advance(e,.1);e.setPaused('hidden',true);const snapshot=JSON.stringify(e.birds),time=e.time;advance(e,100);assert.equal(e.time,time);assert.equal(JSON.stringify(e.birds),snapshot);e.setPaused('hidden',false);advance(e,8);
 g.x=450;c.x=530;e.spawn('food','fries',490);assert.equal(g.state,'run');assert.notEqual(c.state,'run');advance(e,8);advance(e,80);g.x=450;c.x=530;e.spawn('food','fries',490);assert.equal(c.state,'run');
});
test('nearby escape remains inside the original anchor and full scene rejects extra food',()=>{
 const e=make(()=>.8),g=e.birds[0];e.setRoaming(g.id,'nearby');advance(e,3);e.spawnNear('food','fries',g.id);for(let i=0;i<1000;i++){e.tick(.01);assert.ok(Math.hypot(g.x-g.anchor.x*e.width,g.surfaceY-g.anchor.y*e.ground)<=220.5)}
 e.birds.forEach(b=>e.rest(b.id));for(let i=0;i<16;i++)e.spawn('food','fries',500);assert.equal(e.items.length,16);assert.equal(e.spawn('food','fries',500),undefined);
});
