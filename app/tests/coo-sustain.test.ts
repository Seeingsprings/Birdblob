import test from 'node:test';import assert from 'node:assert/strict';import {readFileSync} from 'node:fs';
import {CooRhythms,cooFrame} from '../src/core/coo';import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';
test('autonomous and manual phrases end in one long note and stay alive through its release',()=>{
 const c=new CooRhythms();c.ambient('a',0,()=>.99);const notes=[];for(let i=0;i<142;i++){const events=c.advance(i/100);notes.push(...events.filter(e=>e.kind==='beat'))}assert.deepEqual(notes.map(n=>n.length),['short','short','long']);assert.deepEqual(notes.map(n=>n.duration),[.18,.18,.85]);assert.ok(c.busy);c.advance(1.54);assert.equal(c.busy,false);
 c.tap('b',3);c.tap('b',3.2);c.tap('b',3.6);const beats=[];for(let i=430;i<600;i++)beats.push(...c.advance(i/100).filter(e=>e.kind==='beat'));assert.deepEqual(beats.map(e=>e.length),['short','short','long']);
});
test('long coo keeps the chest inflated, releases before completion and cancels at 30/60/120 FPS',()=>{
 assert.equal(cooFrame(.2,'long'),3);assert.equal(cooFrame(.65,'long'),3);assert.equal(cooFrame(.75,'long'),4);assert.equal(cooFrame(.84,'long'),5);assert.equal(cooFrame(.2,'short'),5);
 for(const fps of [30,60,120]){const e=new Engine(cleanSave({settings:{birds:['dove'],activity:0,autoCalls:false}}),()=>.99,()=>new Date(2026,10,27,14));const b=e.birds[0],notes:string[]=[];e.onSound=s=>{if(s.name==='coo_note'){notes.push(s.cooLength!);assert.equal(b.cooLength,s.cooLength);assert.equal(b.state,'coo')}};
  e.special(b.id,'coo');for(let i=0;i<fps;i++)e.tick(1/fps);assert.deepEqual(notes,['short','short','long']);assert.equal(b.cooLength,'long');assert.equal(b.state,'coo');
  e.drag(b.id,b.x,b.y);for(let i=0;i<fps;i++)e.tick(1/fps);assert.equal(notes.length,3);assert.equal(b.cooLength,undefined);
 }
});
test('the synthesized sustained WAV has the promised duration and no clipping',()=>{
 const wav=readFileSync(new URL('../../assets/audio/dove-coo-long.wav',import.meta.url));assert.equal(wav.toString('ascii',0,4),'RIFF');const rate=wav.readUInt32LE(24),samples=wav.readUInt32LE(40)/2;assert.ok(Math.abs(samples/rate-.85)<1/rate);
 let peak=0;for(let i=44;i<wav.length;i+=2)peak=Math.max(peak,Math.abs(wav.readInt16LE(i)));assert.ok(peak>1000&&peak<32000);
});
