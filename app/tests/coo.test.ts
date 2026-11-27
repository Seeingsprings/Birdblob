import test from 'node:test';
import assert from 'node:assert/strict';
import {CooRhythms} from '../src/core/coo';
import {Engine} from '../src/core/engine';
import {cleanSave} from '../src/storage/store';
import {characters} from '../src/characters/config';
const advance=(e:Engine,t:number,fps=100)=>{for(let i=0;i<Math.round(t*fps);i++)e.tick(1/fps)};
const make=()=>{const e=new Engine(cleanSave({settings:{birds:['dove','dove'],autoCalls:false,autoTreasure:false,activity:0}}),()=>.9);e.resize(1200,700);return e};

test('coo phrases preserve intervals, clamp rapid taps and keep at most six beats',()=>{
 const c=new CooRhythms();for(const t of [0,.2,.65])c.tap('a',t);
 assert.deepEqual(c.advance(1.34),[]);assert.deepEqual(c.advance(1.35).map(e=>e.kind),['start','beat']);
 assert.equal(c.advance(1.54).length,0);assert.equal(c.advance(1.55)[0].kind,'beat');assert.equal(c.advance(2)[0].kind,'beat');assert.equal(c.advance(2.98)[0].kind,'done');assert.equal(c.busy,false);
 for(let i=0;i<10;i++)c.tap('a',i*.01);let beats=0;for(let t=.8;t<3;t+=.01)beats+=c.advance(t).filter(e=>e.kind==='beat').length;assert.equal(beats,6);
 c.tap('a',10);c.tap('a',13.1);assert.equal(c.advance(13.8).filter(e=>e.kind==='beat').length,1);c.cancel('a');assert.equal(c.busy,false);
});

test('ambient coo is mutually exclusive and cancellation leaves no delayed sequence',()=>{
 const c=new CooRhythms();assert.ok(c.ambient('a',0,()=>0));assert.equal(c.ambient('b',0,()=>0),false);assert.equal(c.advance(0).filter(e=>e.kind==='beat').length,1);c.clear();assert.deepEqual(c.advance(20),[]);
 c.tap('a',30);c.cancel('a',true);assert.ok(c.has('a'));c.cancel('a');assert.equal(c.busy,false);
});

test('engine coo sound and puff start together at 30/60/120 FPS',()=>{
 for(const fps of [30,60,120]){const e=make(),b=e.birds[0],notes:number[]=[];e.onSound=event=>{if(event.name==='coo_note'){notes.push(e.time);assert.equal(b.state,'coo');assert.ok(e.effects.every(x=>x.type==='note'))}};
  e.click(b.id);advance(e,.2,fps);e.click(b.id);advance(e,.45,fps);e.click(b.id);advance(e,2.5,fps);
  assert.equal(notes.length,3);assert.ok(Math.abs(notes[1]-notes[0]-.2)<2/fps);assert.ok(Math.abs(notes[2]-notes[1]-.45)<2/fps);assert.equal(b.state,'idle');
 }
});

test('single tap replies normally; new input replaces playback and mute keeps animation',()=>{
 const e=make(),b=e.birds[0],notes:number[]=[];e.onSound=s=>{if(s.name==='coo_note')notes.push(e.time)};e.setSettings({muted:true});e.click(b.id);assert.equal(b.speech?.key,'click');advance(e,.71);assert.equal(notes.length,1);assert.equal(b.state,'coo');
 e.click(b.id);advance(e,.2);e.click(b.id);advance(e,.5);assert.equal(notes.length,1);advance(e,1.5);assert.equal(notes.length,3);assert.equal(b.state,'idle');
});

test('drag, pet, remove, switch, resize, command and pause cancel recorded and playing coos',()=>{
 for(const playing of [false,true])for(const action of ['drag','pet','remove','switch','resize','rest','pause'] as const){const e=make(),b=e.birds[0];let notes=0,cancels=0;e.onSound=s=>{if(s.name==='coo_note')notes++;if(s.name==='cancel_voice')cancels++};e.click(b.id);advance(e,.2);e.click(b.id);if(playing)advance(e,.71);const before=notes;
  if(action==='drag')e.drag(b.id,b.x,b.y);else if(action==='pet')e.pet(b.id);else if(action==='remove')e.removeBird(b.id);else if(action==='switch')e.switchBird(b.id,'gull');else if(action==='resize')e.resize(1100,700);else if(action==='rest')e.rest(b.id);else{e.setPaused('hidden',true);advance(e,20);e.setPaused('hidden',false)}
  advance(e,3);assert.equal(notes,before,action);assert.ok(cancels>0);
 }
});

test('another dove input cancels the first voice and does not queue an overlap',()=>{
 const e=make(),[a,b]=e.birds,voices:string[]=[];e.onSound=s=>{if(s.name==='coo_note')voices.push(s.voice!)};e.click(a.id);advance(e,.2);e.click(a.id);advance(e,.71);e.click(b.id);advance(e,2);assert.deepEqual(voices,[a.id,b.id]);
});

test('autonomous coos share a voice slot, respect cooldown and stop when auto calls are disabled',()=>{
 const original=characters.dove.idle;characters.dove.idle=[['call',1]];
 try{const e=make();e.setSettings({autoCalls:true,activity:1});e.birds.forEach(b=>{b.duration=0;b.nextCall=0});e.tick(.01);assert.equal(e.birds.filter(b=>b.state==='coo').length,1);const notes:string[]=[];e.onSound=s=>{if(s.name==='coo_note')notes.push(s.voice!)};e.tick(.01);assert.equal(notes.length,1);
  e.setSettings({autoCalls:false});advance(e,3);assert.equal(notes.length,1);assert.ok(e.birds.every(b=>b.state!=='coo'));e.click(e.birds[1].id);advance(e,1);assert.equal(notes.length,2);
 }finally{characters.dove.idle=original}
});
