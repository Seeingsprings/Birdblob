import test from 'node:test';import assert from 'node:assert/strict';import {createRequire} from 'node:module';
const {DesktopInput}=createRequire(import.meta.url)('../electron/input.cjs');
function setup(){let focused=false;const calls:unknown[][]=[];const window={isDestroyed:()=>false,isVisible:()=>true,setIgnoreMouseEvents:(...args:unknown[])=>calls.push(['ignore',...args]),webContents:{isFocused:()=>focused,focus:()=>{calls.push(['web-focus']);focused=true}},focus:()=>{throw Error('Must not activate native window')}};return {input:new DesktopInput(window),calls,blur:()=>{focused=false}}}
test('desktop recovers Chromium input after an application switch without activating the OS window',()=>{
 const {input,calls,blur}=setup();input.refresh({},0);input.refresh({hit:true},1);assert.deepEqual(calls,[['ignore',true,{forward:true}],['ignore',false,undefined],['web-focus']]);
 blur();input.refresh({hit:true},250);assert.deepEqual(calls.at(-1),['web-focus']);assert.equal(calls.filter(c=>c[0]==='ignore').length,2);
 input.refresh({},300);assert.deepEqual(calls.at(-1),['ignore',true,{forward:true}]);
});
test('dragging and panels hold input; hide/blur invalidation reapplies native state safely',()=>{
 const {input,calls}=setup();input.refresh({dragging:true},0);input.refresh({dragging:true},1);assert.equal(calls.filter(c=>c[0]==='ignore').length,1);
 input.invalidate();input.refresh({},10);assert.deepEqual(calls.at(-1),['ignore',true,{forward:true}]);input.refresh({panel:true},20);assert.deepEqual(calls.at(-1),['ignore',false,undefined]);
});
