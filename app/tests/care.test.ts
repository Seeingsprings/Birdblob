import test from 'node:test';import assert from 'node:assert/strict';import {CareReminders} from '../src/core/careReminders';import {cleanSave} from '../src/storage/store';import {careLines} from '../src/dialogue/care';import {intentionSummary} from '../src/ui/intentionSummary';import {Engine} from '../src/core/engine';
test('one shared reminder every 30 active minutes rotates categories and available birds',()=>{
 const c=new CareReminders(),seen:string[]=[];const emit=(id:string,kind:string)=>{seen.push(id+':'+kind);return true};c.advance(1799,true,true,['a','b'],emit);assert.deepEqual(seen,[]);c.advance(1,true,true,['a','b'],emit);c.advance(1800,true,true,['a','b'],emit);c.advance(1800,true,true,['a','b'],emit);assert.deepEqual(seen,['a:water','b:stretch','a:eyes']);
});
test('busy reminders expire, pause discards pending, toggles reset and rejected speech waits',()=>{
 const c=new CareReminders(),seen:string[]=[];const emit=(_id:string,kind:string)=>{seen.push(kind);return true};c.advance(1800,true,true,[],emit);c.advance(120,true,true,['a'],emit);assert.deepEqual(seen,[]);c.advance(1680,true,true,['a'],()=>false);c.advance(1,true,true,['a'],emit);assert.deepEqual(seen,['water']);c.advance(1800,true,true,[],emit);c.pause();c.advance(1,true,true,['a'],emit);assert.equal(seen.length,1);c.advance(1800,false,true,['a'],emit);c.advance(1799,true,true,['a'],emit);assert.equal(seen.length,1);c.advance(1,true,false,['a'],emit);assert.equal(seen.length,1);
});
test('old saves default reminders off and every species has three lines per category in three languages',()=>{
 for(const version of [1,2])assert.equal(cleanSave({version,settings:{careReminders:'yes'}}).settings.careReminders,false);assert.equal(cleanSave({settings:{careReminders:true}}).settings.careReminders,true);for(const bank of Object.values(careLines))for(const species of Object.values(bank))for(const lines of Object.values(species)){assert.ok(lines.length>=3);assert.equal(new Set(lines).size,lines.length)}
});
test('engine reminders wait for sleep/interaction, use one bird, and do not survive restart',()=>{
 const e=new Engine(cleanSave({settings:{careReminders:true,autoCalls:false,autoTreasure:false,activity:0,birds:['crow','heron']}}),()=>.99,()=>new Date(2026,10,28,14));e.birds.forEach(b=>{b.state='sleep';b.duration=Infinity;b.nextSpeech=Infinity});for(let i=0;i<18000;i++)e.tick(.1);assert.ok(e.birds.every(b=>!b.speech));const b=e.birds[0];b.state='idle';b.duration=Infinity;e.tick(.1);assert.equal(b.speech?.key,'care_water');e.click(b.id);assert.ok(!b.speech?.key.startsWith('care_'));const restored=new Engine(e.snapshot(),()=>.99,()=>new Date(2026,10,28,14));restored.tick(.1);assert.ok(restored.birds.every(b=>!b.speech?.key.startsWith('care_')));
});
test('intention summary uses existing order for ties and content text for low values',()=>{
 const bird={intentions:{food:.2,closeness:.2,exploration:.2,rest:.2}};assert.equal(intentionSummary(bird,'zh-CN'),'现在挺悠闲');bird.intentions.food=.8;bird.intentions.rest=.8;assert.equal(intentionSummary(bird,'zh-CN'),'想吃点东西');bird.intentions.rest=.9;assert.equal(intentionSummary(bird,'en'),'A little rest sounds nice');
});

test('deferred reminders keep a full thirty-minute gap and rotate beyond two birds',()=>{
 const c=new CareReminders(),seen:string[]=[],emit=(id:string)=>{seen.push(id);return true};const ids=['a','b','c','d'];c.advance(1800,true,true,[],emit);c.advance(100,true,true,ids,emit);assert.deepEqual(seen,['a']);c.advance(1700,true,true,ids,emit);assert.deepEqual(seen,['a']);c.advance(100,true,true,ids,emit);c.advance(1800,true,true,ids,emit);c.advance(1800,true,true,ids,emit);c.advance(1800,true,true,ids,emit);assert.deepEqual(seen,['a','b','c','d','a']);
});
