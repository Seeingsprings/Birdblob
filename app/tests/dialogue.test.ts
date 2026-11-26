import test from 'node:test';import assert from 'node:assert/strict';
import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';import {DialogueController} from '../src/dialogue/controller';import {dictionaries} from '../src/dialogue';
test('recent dialogue avoids three previous lines and idle cannot replace interaction',()=>{
 const b=new Engine(cleanSave(null)).birds[0],d=new DialogueController(),bank=['a','b','c','d'];const seen=[];
 for(let i=0;i<4;i++){d.speak(b,'click',bank,i*10,()=>0);seen.push(b.speech!.text)}assert.equal(new Set(seen).size,4);
 d.speak(b,'idle',['wrong'],31,()=>0);assert.notEqual(b.speech!.text,'wrong');
});
test('heron delayed response is canceled by drag and old speech never returns',()=>{
 const b=new Engine(cleanSave(null)).birds[1],d=new DialogueController();d.speak(b,'click',['late'],0,()=>0);assert.equal(b.speech,undefined);d.cancel(b.id);d.speak(b,'drag',['now'],.1,()=>0);d.tick(1);assert.equal(b.speech!.text,'now');
});
test('all languages cover all species events and fish-only dialogue stays specific',()=>{
 for(const species of ['crow','heron'] as const)for(const key of Object.keys(dictionaries['zh-CN'][species]))for(const lang of ['zh-CN','zh-TW','en'] as const)assert.ok((dictionaries[lang][species] as Record<string,string[]>)[key]?.length,`${lang}/${species}/${key}`);
 assert.ok(!dictionaries['zh-CN'].heron.food.some(s=>s.includes('鱼')));
});
