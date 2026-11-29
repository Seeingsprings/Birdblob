import test from 'node:test';import assert from 'node:assert/strict';import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';
const advance=(e:Engine,t:number)=>{for(let i=0;i<t*100;i++)e.tick(.01)};
function make(random=()=>0){const e=new Engine(cleanSave({settings:{birds:['gull','crow'],autoTreasure:false,activity:0}}),random,()=>new Date(2026,10,27,14));e.resize(1200,700);const [g,c]=e.birds;g.x=450;c.x=530;return e}
test('gull rushes, picks up, escapes within its range and eats each fry once',()=>{
 const e=make(()=>.8);e.setSettings({needsEnabled:true});const g=e.birds[0],before=g.intentions.food,item=e.spawn('food','fries',490)!;assert.equal(g.state,'run');let states=new Set<string>(),saves=0;e.onSave=()=>saves++;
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
test('every eligible pair competes without probability or cooldown; hiding cancels safely',()=>{
 const e=make(),[g,c]=e.birds;e.spawn('food','fries',490);advance(e,.1);e.setPaused('hidden',true);const snapshot=JSON.stringify(e.birds),time=e.time;advance(e,100);assert.equal(e.time,time);assert.equal(JSON.stringify(e.birds),snapshot);e.setPaused('hidden',false);advance(e,8);
 assert.ok(e.birds.every(b=>b.targetItem===undefined));g.x=300;c.x=900;e.random=()=>.99;e.spawn('food','fries',600);assert.equal(g.state,'run');assert.equal(c.state,'run');advance(e,10);g.x=450;c.x=530;e.spawn('food','fries',490);assert.equal(g.state,'run');assert.equal(c.state,'run');
});

test('discovery and both species victory lines are readable and user interruption cancels pending results',()=>{
 for(const crowWins of [false,true]){const e=make(()=>.99),[g,c]=e.birds;c.x=crowWins?495:650;e.spawn('food','fries',490);
  advance(e,1.19);assert.equal(g.speech?.key,'fries_notice');assert.equal(c.speech?.key,'fries_notice');advance(e,.03);
  const [winner,loser]=crowWins?[c,g]:[g,c];assert.equal(winner.speech?.key,'fries_pickup');assert.equal(loser.speech?.key,'fries_lost');
  const text=winner.speech?.text;e.say(winner,'food');assert.equal(winner.speech?.text,text);advance(e,2.4);assert.equal(winner.speech?.text,text);
  e.click(winner.id);assert.equal(winner.speech?.key,'click');
 }
 const e=make();e.spawn('food','fries',490);advance(e,.3);e.drag(e.birds[0].id,450,600);advance(e,1.5);assert.equal(e.birds[0].speech?.key,'drag');assert.notEqual(e.birds[1].speech?.key,'fries_lost');
});

test('only nearest one per species participates, unreachable birds wait, and crow can eat alone',()=>{
 const e=make(()=>.99),[g,c]=e.birds,extra=e.addBird('gull')!;e.setRoaming(extra.id,'bottom');extra.x=950;g.x=450;c.x=530;e.spawn('food','fries',490);assert.equal(g.state,'run');assert.notEqual(extra.state,'run');assert.equal(c.state,'run');
 const solo=new Engine(cleanSave({settings:{birds:['crow'],activity:0,autoTreasure:false}}));solo.resize(1200,700);solo.spawn('food','fries',solo.birds[0].x);advance(solo,5);assert.equal(solo.items.length,0);
 const far=make(),bird=far.birds[1];far.setRoaming(bird.id,'nearby');far.drag(bird.id,1000,350);far.release(bird.id);advance(far,1);far.spawn('food','fries',450);assert.notEqual(bird.state,'run');
});

test('very short windows sequence results rather than covering both bubbles',()=>{
 const e=make();e.resize(350,210);e.birds.forEach(b=>b.x=170);e.spawn('food','fries',170);advance(e,1.22);assert.equal(e.birds[0].speech?.key,'fries_pickup');assert.equal(e.birds[1].speech?.key,'fries_notice');advance(e,3.05);assert.equal(e.birds[1].speech?.key,'fries_lost');
});
test('nearby escape remains inside the original anchor and full scene rejects extra food',()=>{
 const e=make(()=>.8),g=e.birds[0];e.setRoaming(g.id,'nearby');advance(e,3);e.spawnNear('food','fries',g.id);for(let i=0;i<1000;i++){e.tick(.01);assert.ok(Math.hypot(g.x-g.anchor.x*e.width,g.surfaceY-g.anchor.y*e.ground)<=220.5)}
 e.birds.forEach(b=>e.rest(b.id));for(let i=0;i<16;i++)e.spawn('food','fries',500);assert.equal(e.items.length,16);assert.equal(e.spawn('food','fries',500),undefined);
});
