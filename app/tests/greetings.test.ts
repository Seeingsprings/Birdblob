import test from 'node:test';import assert from 'node:assert/strict';
import {greetingWindow,greetingDue,cleanGreetings} from '../src/core/greetings';
import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';import {lines} from '../src/dialogue';
const date=(day=27,hour=9,minute=0)=>new Date(2026,10,day,hour,minute);
const advance=(e:Engine,n:number)=>{for(let i=0;i<n*100;i++)e.tick(.01)};
const make=(now:()=>Date,birds=['crow'] as ('crow'|'heron'|'gull'|'dove')[])=>new Engine(cleanSave({settings:{birds,activity:0,autoCalls:false,autoTreasure:false}}),()=>.99,now);

test('local morning/evening windows include boundaries and keep one night across midnight',()=>{
 assert.deepEqual(greetingWindow(date(27,6,59)),{kind:'evening',key:'2026-11-26'});
 assert.deepEqual(greetingWindow(date(27,7)),{kind:'morning',key:'2026-11-27'});assert.equal(greetingWindow(date(27,11,59))?.kind,'morning');assert.equal(greetingWindow(date(27,12)),undefined);
 assert.equal(greetingWindow(date(27,18,59)),undefined);assert.deepEqual(greetingWindow(date(27,19)),{kind:'evening',key:'2026-11-27'});assert.deepEqual(greetingWindow(date(28,0)),greetingWindow(date(27,23)));
 assert.equal(greetingWindow(new Date(NaN)),undefined);
});

test('greetings stagger all four birds, persist on display and do not repeat after restart',()=>{
 const e=make(()=>date(),['crow','heron','gull','dove']);e.tick(.01);assert.equal(e.birds.filter(b=>b.speech?.key==='morning').length,1);assert.equal(e.birds.filter(b=>b.greetings.morning).length,1);
 advance(e,25);assert.ok(e.birds.every(b=>b.greetings.morning==='2026-11-27'));
 const saved=cleanSave(e.snapshot()),again=new Engine(saved,()=>.99,()=>date());again.tick(.01);assert.ok(again.birds.every(b=>b.speech?.key!=='morning'));assert.deepEqual(again.collection,e.collection);
});

test('greetings wait for interaction and sleep, respect bubbles, and discard expired morning after hiding',()=>{
 let now=date();const e=make(()=>now),b=e.birds[0];e.click(b.id);advance(e,1);assert.equal(b.speech?.key,'click');assert.equal(b.greetings.morning,undefined);advance(e,6);assert.equal(b.greetings.morning,'2026-11-27');
 const asleep=make(()=>date());asleep.rest(asleep.birds[0].id);asleep.tick(.1);assert.equal(asleep.birds[0].greetings.morning,undefined);assert.equal(asleep.birds[0].state,'sleep');
 const hidden=make(()=>now);hidden.setPaused('hidden',true);advance(hidden,10);now=date(27,12);hidden.setPaused('hidden',false);advance(hidden,2);assert.equal(hidden.birds[0].greetings.morning,undefined);
 const silent=make(()=>date());silent.setSettings({bubbles:false});advance(silent,2);assert.equal(silent.birds[0].greetings.morning,undefined);silent.setSettings({bubbles:true});advance(silent,2);assert.equal(silent.birds[0].greetings.morning,'2026-11-27');
});

test('crossing 07/19 triggers current greetings, clock rollback never replays an older date',()=>{
 let now=date(27,6,59);const e=make(()=>now),b=e.birds[0];advance(e,1);assert.equal(b.greetings.evening,'2026-11-26');advance(e,5);
 now=date(27,7);advance(e,2);assert.equal(b.greetings.morning,'2026-11-27');advance(e,5);now=date(27,19);advance(e,2);assert.equal(b.greetings.evening,'2026-11-27');
 advance(e,5);now=date(28,0);advance(e,2);assert.notEqual(b.speech?.key,'evening');now=date(27,9);advance(e,2);assert.equal(greetingDue(b.greetings,now),undefined);assert.equal(greetingDue(b.greetings,date(26,9)),undefined);
 now=date(28,7);advance(e,2);assert.equal(b.greetings.morning,'2026-11-28');
});

test('v1/v2 greeting migration validates dates and preserves bird identity and collection history',()=>{
 for(const version of [1,2] as const){const e=make(()=>date());const raw=e.snapshot();raw.version=version;raw.collection=[{kind:'coin',count:37,discoveredAt:'2025-01-01T00:00:00.000Z'}];raw.profiles![0].greetings={morning:'2026-11-27',evening:'2026-02-30'};
  const d=cleanSave(raw);assert.deepEqual(d.profiles![0].greetings,{morning:'2026-11-27'});assert.equal(d.profiles![0].id,e.birds[0].id);assert.equal(d.collection[0].count,37);
 }
 assert.deepEqual(cleanGreetings('bad'),{});assert.deepEqual(cleanGreetings({morning:5,evening:'x'}),{});
 for(const lang of ['zh-CN','zh-TW','en'] as const)for(const species of ['crow','heron','gull','dove'] as const)for(const event of ['morning','evening'])assert.ok(lines(lang,species,event)[0]);
 assert.ok(lines('zh-CN','heron','evening')[0].includes('站岗'));
});
