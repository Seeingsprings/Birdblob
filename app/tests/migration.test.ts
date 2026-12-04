import test from 'node:test';import assert from 'node:assert/strict';
import {Engine} from '../src/core/engine';
import {cleanSave,loadSave,saveData,LEGACY_KEY,STORAGE_KEY} from '../src/storage/store';
test('v1 migration retains settings and treasures without overwriting backup',()=>{
  const old={version:1,settings:{birds:['heron','heron'],muted:true},collection:[{kind:'coin',count:7,discoveredAt:'2026-01-01T00:00:00Z'}]};
  const map=new Map([[LEGACY_KEY,JSON.stringify(old)]]),storage={getItem:(k:string)=>map.get(k)||null,setItem:(k:string,v:string)=>{map.set(k,v)}};
  const data=loadSave(storage);assert.equal(data.version,2);assert.equal(data.collection[0].count,7);assert.equal(data.settings.muted,true);assert.notEqual(data.profiles![0].id,data.profiles![1].id);
  assert.ok(saveData(storage,data));assert.equal(map.get(LEGACY_KEY),JSON.stringify(old));assert.ok(map.has(STORAGE_KEY));
});
test('corrupt v2 falls back to v1 and profiles retain independent identities',()=>{
  const old=cleanSave(null),map=new Map([[STORAGE_KEY,'bad'],[LEGACY_KEY,JSON.stringify(old)]]);
  const e=new Engine(loadSave({getItem:k=>map.get(k)||null}));e.birds[0].intentions.food=.1;
  const saved=cleanSave(e.snapshot()),again=new Engine(saved);assert.equal(again.birds[0].id,e.birds[0].id);assert.equal(again.birds[0].intentions.food,.1);
  const added=again.addBird('crow')!;assert.equal(new Set(again.birds.map(b=>b.id)).size,3);assert.notEqual(added.id,again.birds[0].id);
});
test('retired zh-TW changes only the saved language preference',()=>{
  const old={version:2,settings:{language:'zh-TW',birds:['heron','heron'],muted:true},
    profiles:[{id:'first',nickname:'夜師傅',intentions:{food:.1}},{id:'second',nickname:'小羽'}],collection:[{kind:'coin',count:7}]};
  const map=new Map([[STORAGE_KEY,JSON.stringify(old)]]);
  const storage={getItem:(key:string)=>map.get(key)??null,setItem:(key:string,value:string)=>{map.set(key,value)}};
  const data=loadSave(storage);
  assert.deepEqual(data,cleanSave({...old,settings:{...old.settings,language:'zh-CN'}}));
  assert.deepEqual(data.profiles?.map(b=>[b.id,b.nickname]),[['first','夜師傅'],['second','小羽']]);
  assert.equal(data.profiles?.[0].intentions.food,.1);
  assert.equal(data.collection[0].count,7);
  assert.equal(loadSave(storage).settings.language,'zh-CN');
  assert.ok(saveData(storage,data));
  assert.equal(JSON.parse(map.get(STORAGE_KEY)!).settings.language,'zh-CN');
});
test('legacy shared nicknames migrate only to current birds and leave default names localized',()=>{
  const data=cleanSave({settings:{birds:['crow','crow','crow','heron'],language:'en',nicknames:{crow:'Coal',heron:'夜师傅'}},
    profiles:[{id:'first'},{id:'second',nickname:'Moss'},{id:'third'}]});
  assert.equal(Object.hasOwn(data.settings,'nicknames'),false);
  assert.deepEqual(data.profiles!.map(b=>b.nickname),['Coal','Moss','Coal',undefined]);
  const e=new Engine(data);
  assert.equal(e.birdName(e.birds[3]),'Master Heron');
  assert.equal(e.birdName(e.addBird('crow')!),'Inky');
});
test('same-species nicknames stay independent across saves, species changes and invitations',()=>{
  const map=new Map<string,string>(),storage={getItem:(k:string)=>map.get(k)||null,setItem:(k:string,v:string)=>{map.set(k,v)}};
  const e=new Engine(cleanSave({settings:{birds:['crow','crow']}})),[first,second]=e.birds;
  e.onSave=data=>{assert.ok(saveData(storage,data))};
  e.renameBird(first.id,'  煤球  ');
  assert.deepEqual(e.birds.map(b=>e.birdName(b)),['煤球','小黑']);
  e.renameBird(second.id,'墨墨');
  const restored=new Engine(loadSave(storage));
  assert.deepEqual(restored.birds.map(b=>[b.id,restored.birdName(b)]),[[first.id,'煤球'],[second.id,'墨墨']]);
  restored.switchBird(first.id,'dove');
  assert.equal(restored.birdName(restored.birds[0]),'煤球');
  restored.renameBird(first.id,'  ');
  restored.setSettings({language:'en'});
  assert.deepEqual(restored.birds.map(b=>restored.birdName(b)),['Coo Coo Coo','墨墨']);
  restored.removeBird(second.id);
  const invited=restored.addBird('crow')!;
  assert.equal(restored.birdName(invited),'Inky');
});
test('independent pause reasons cannot accidentally resume one another',()=>{
  const e=new Engine(cleanSave(null));e.setPaused('hidden',true);e.setPaused('capture',true);e.setPaused('capture',false);e.tick(.1);assert.equal(e.time,0);e.setPaused('hidden',false);e.tick(.1);assert.equal(e.time,.1);
});
