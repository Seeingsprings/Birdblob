import test from 'node:test';import assert from 'node:assert/strict';import {createRequire} from 'node:module';
import {Engine} from '../src/core/engine';import {cleanSave,saveData,loadSave,collect} from '../src/storage/store';
const {DesktopPresence}=createRequire(import.meta.url)('../electron/presence.cjs');

test('removing the last bird preserves an intentional empty save and global data',()=>{
 const e=new Engine(cleanSave(null));e.collection=collect([],'coin',new Date('2026-01-01T00:00:00Z'));e.settings.muted=true;
 const oldIds=e.birds.map(b=>b.id),voices:string[]=[];e.onSound=s=>{if(s.name==='forget_voice')voices.push(s.voice!)};
 e.spawn('food','nut',100);e.effects.push({id:1,type:'heart',x:0,y:0,until:20});
 for(const id of oldIds)e.removeBird(id);
 assert.equal(e.birds.length,0);assert.equal(e.items.length,0);assert.equal(e.effects.length,0);assert.deepEqual(voices,oldIds);
 const time=e.time;for(let i=0;i<100;i++)e.tick(.1);assert.equal(e.time,time,'no activity clock with no birds');
 let value='';const storage={setItem:(_key:string,v:string)=>{value=v},getItem:()=>value};assert.equal(saveData(storage,e.snapshot()),true);
 const loaded=loadSave(storage);assert.deepEqual(loaded.settings.birds,[]);assert.deepEqual(loaded.profiles,[]);assert.equal(loaded.settings.muted,true);assert.deepEqual(loaded.collection,e.collection);
 const restarted=new Engine(loaded);assert.equal(restarted.birds.length,0);const added=restarted.addBird('heron')!;assert.equal(added.species,'heron');assert.deepEqual(added.greetings,{});
 assert.deepEqual(cleanSave(null).settings.birds,['crow','heron']);assert.deepEqual(cleanSave({settings:{birds:['invalid']}}).settings.birds,['crow','heron']);
});

test('empty desktop starts tray-only, supports explicit panels and never undoes user hiding',()=>{
 let visible=false;const commands:string[]=[];let showCount=0;
 const window={isDestroyed:()=>false,isVisible:()=>visible,showInactive:()=>{visible=true;showCount++},hide:()=>{visible=false}};
 const p=new DesktopPresence(window,(command:string)=>commands.push(command));p.refresh();assert.equal(showCount,0,'no startup flash before renderer ready');
 p.update(0);assert.equal(visible,false);p.show();assert.equal(visible,true);assert.equal(commands.at(-1),'show');p.configure(true);p.update(0);assert.equal(visible,true,'the add panel is usable without birds');
 p.configure(false);assert.equal(visible,false);p.show();p.configure(true);p.update(1);p.configure(false);assert.equal(visible,true);
 p.hide();assert.equal(visible,false);p.update(2);p.configure(false);assert.equal(visible,false,'resource updates do not undo hiding');p.show('settings');assert.equal(visible,true);assert.equal(commands.at(-1),'settings');
 p.update(-1);p.update(7);p.update(NaN);assert.equal(p.count,2);
});
