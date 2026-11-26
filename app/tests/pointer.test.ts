import test from 'node:test';import assert from 'node:assert/strict';
import {BirdPointerSession} from '../src/core/pointerSession';
const setup=()=>{const events:unknown[][]=[];const s=new BirdPointerSession({drag:(...a)=>events.push(['drag',...a]),release:(...a)=>events.push(['release',...a]),click:(...a)=>events.push(['click',...a]),pet:(...a)=>events.push(['pet',...a]),nativeDragging:a=>events.push(['native',a])});return {s,events}};
test('pointer session distinguishes click, drag and pet without losing the grab offset',()=>{
 const {s,events}=setup();s.begin({id:'a',x:100,y:300},{x:110,y:270},1,false,0);s.move({x:113,y:273},1,.1);s.finish({x:113,y:273},1);assert.deepEqual(events,[['native',true],['native',false],['click','a',113]]);
 events.length=0;s.begin({id:'a',x:100,y:300},{x:110,y:270},1,false,0);s.move({x:310,y:70},1,.1);s.finish({x:310,y:70},1);assert.deepEqual(events,[['native',true],['drag','a',300,100],['native',false],['release','a']]);
 events.length=0;s.begin({id:'a',x:0,y:0},{x:0,y:0},2,true,1);s.move({x:100,y:100},2,1.1);s.move({x:200,y:200},2,1.4);s.finish({x:200,y:200},2);assert.equal(events.filter(e=>e[0]==='pet').length,2);assert.equal(events.filter(e=>e[0]==='click'||e[0]==='drag').length,0);
});
test('capture failure, blur, hide, remove and repeated cancellation release native input exactly once',()=>{
 const {s,events}=setup();s.begin({id:'a',x:0,y:0},{x:0,y:0},1,false,0);s.move({x:50,y:50},1,.1);s.cancel(2);assert.ok(s.current);s.cancel(1);s.cancel();s.finish({x:50,y:50},1);
 assert.equal(s.current,undefined);assert.equal(events.filter(e=>e[0]==='release').length,1);assert.equal(events.filter(e=>e[0]==='native'&&e[1]===false).length,1);
 events.length=0;s.begin({id:'a',x:0,y:0},{x:0,y:0},3,false,0);s.cancel();assert.deepEqual(events,[['native',true],['native',false]]);
});
