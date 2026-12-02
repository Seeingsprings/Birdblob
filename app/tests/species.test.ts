import test from 'node:test';import assert from 'node:assert/strict';
import {Engine} from '../src/core/engine';
import {cleanSave,loadSave,saveData} from '../src/storage/store';
import {characters,speciesList,canEat} from '../src/characters/config';
import {dictionaries,lines} from '../src/dialogue';

test('four species round-trip without replacing existing bird identity, perch or historic treasure',()=>{
 const old={version:1,settings:{birds:['crow','heron'],nicknames:{crow:'煤球',heron:'圆圆'},collectionOrder:['star','coin']},collection:[{kind:'coin',count:37,discoveredAt:'2025-01-01T00:00:00.000Z'}],profiles:[{id:'original',species:'crow',roaming:'nearby',perch:{x:.3,y:.7},anchor:{x:.4,y:.6},intentions:{food:.2}}]};
 const first=cleanSave(old);assert.deepEqual(first.settings.birds,['crow','heron']);assert.equal(first.settings.nicknames.crow,'煤球');assert.equal(first.profiles![0].id,'original');assert.equal(first.profiles![0].intentions.food,.2);assert.deepEqual(first.profiles![0].perch,{x:.3,y:.7});
 const e=new Engine(first);e.addBird('gull');e.addBird('dove');const map=new Map<string,string>(),storage={getItem:(key:string)=>map.get(key)||null,setItem:(key:string,value:string)=>{map.set(key,value)}};assert.ok(saveData(storage,e.snapshot()));const restored=loadSave(storage);
 assert.deepEqual(restored.settings.birds,speciesList);assert.deepEqual(restored.collection,old.collection);assert.deepEqual(restored.settings.collectionOrder.slice(0,2),['star','coin']);assert.equal(restored.settings.nicknames.dove,'咕咕咕');assert.equal(restored.settings.nicknames.heron,'圆圆');assert.equal(restored.profiles![0].id,'original');
});
test('food compatibility permits shared fish and fries while grain belongs to dove',()=>{
 assert.ok(canEat('gull','fish'));assert.ok(canEat('heron','fish'));assert.ok(canEat('gull','shrimp'));assert.ok(canEat('crow','fries'));assert.ok(canEat('gull','fries'));assert.ok(canEat('dove','grain'));assert.equal(canEat('dove','fries'),false);assert.equal(canEat('crow','fish'),false);
 const e=new Engine(cleanSave({settings:{birds:['gull','dove']}}),()=>.5);const gull=e.birds[0],dove=e.birds[1];assert.equal(e.spawnNear('food','fish',gull.id)?.claimedBy,gull.id);assert.equal(e.spawnNear('food','grain',dove.id)?.claimedBy,dove.id);
});
test('explicit species switching preserves individual roaming and cleans old reservations',()=>{
 const e=new Engine(cleanSave(null)),b=e.birds[0];e.setRoaming(b.id,'nearby');const item=e.spawnNear('shiny','coin',b.id)!;assert.equal(item.claimedBy,b.id);e.switchBird(b.id,'dove');assert.equal(b.species,'dove');assert.equal(b.roaming,'nearby');assert.equal(item.claimedBy,undefined);assert.equal(b.targetItem,undefined);assert.equal(e.snapshot().profiles![0].id,b.id);
 for(let i=0;i<10;i++)e.addBird('gull');assert.equal(e.birds.length,6);
});
test('new bird dialogue has matching three-language event coverage and supplied personalities',()=>{
 for(const kind of speciesList){assert.ok(characters[kind].speed>0);for(const lang of ['zh-CN','zh-TW','en'] as const)for(const key of Object.keys(dictionaries['zh-CN'][kind]))assert.ok(lines(lang,kind,key).length,`${lang}/${kind}/${key}`)}
 const gull=Object.values(dictionaries['zh-CN'].gull).flat(),dove=Object.values(dictionaries['zh-CN'].dove).flat();
 for(const text of ['薯条呢？','发现薯条！！','人生的意义就是去码头整点薯条','我宣布，这是我的薯条。','啊啊啊啊啊！','没有薯条的人生……','再给一根，就一根。','整点薯条吃吃','鸟吃薯条，天经地义。','今日巡逻任务：寻找薯条。'])assert.ok(gull.includes(text),text);
 for(const text of ['咕。','咕咕咕。','咕——','今天也在咕。','咕？你在叫我？','好像忘了什么。','走一走……咕。','这里适合站着。','不要着急，咕。','咕咕是一种生活态度。'])assert.ok(dove.includes(text),text);
});
