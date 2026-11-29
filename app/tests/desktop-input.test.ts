import test from 'node:test';import assert from 'node:assert/strict';import {createRequire} from 'node:module';
import {mkdtempSync,readFileSync,existsSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import path from 'node:path';
const {DesktopInput,configureWindow}=createRequire(import.meta.url)('../electron/input.cjs');
function setup(){let focused=false;const calls:unknown[][]=[];const window={isDestroyed:()=>false,isVisible:()=>true,setIgnoreMouseEvents:(...args:unknown[])=>calls.push(['ignore',...args]),webContents:{isFocused:()=>focused,focus:()=>{calls.push(['web-focus']);focused=true}},focus:()=>{throw Error('Must not activate native window')}};return {input:new DesktopInput(window),calls,blur:()=>{focused=false}}}
test('desktop recovers Chromium input after an application switch without activating the OS window',()=>{
 const {input,calls,blur}=setup();input.refresh({},0);input.refresh({hit:true},1);assert.deepEqual(calls,[['ignore',true,{forward:true}],['ignore',false,undefined],['web-focus']]);
 blur();input.refresh({hit:true},250);assert.deepEqual(calls.at(-1),['web-focus']);assert.equal(calls.filter(c=>c[0]==='ignore').length,2);
 input.refresh({},300);assert.deepEqual(calls.at(-1),['ignore',true,{forward:true}]);
});

test('optional input diagnostics stay off by default and sanitize renderer payloads',()=>{
 const {inputDiagnostics}=createRequire(import.meta.url)('../electron/input-diagnostics.cjs');
 const directory=mkdtempSync(path.join(tmpdir(),'birdblob-input-test-'));
 try{
  const off=inputDiagnostics(false,directory);off.record('ignored');off.renderer({type:'pointerdown'});assert.equal(existsSync(off.file),false);
  const log=inputDiagnostics(true,directory);log.renderer({type:'unknown',text:'never recorded'});log.renderer({type:'pointermove',buttons:0});assert.equal(existsSync(log.file),false);
  log.renderer({type:'pointerdown',x:20,y:30,id:'bird-1',buttons:1,pointerId:2,target:'CANVAS',captured:true,privateText:'not included',hitX:NaN});
  const rows=readFileSync(log.file,'utf8').trim().split('\n').map(row=>JSON.parse(row));assert.equal(rows.length,1);assert.equal(rows[0].kind,'renderer:pointerdown');assert.equal(rows[0].id,'bird-1');assert.equal(rows[0].privateText,undefined);assert.equal(rows[0].hitX,undefined);
 }finally{rmSync(directory,{recursive:true})}
});
test('dragging and panels hold input; hide/blur invalidation reapplies native state safely',()=>{
 const {input,calls}=setup();input.refresh({dragging:true},0);input.refresh({dragging:true},1);assert.equal(calls.filter(c=>c[0]==='ignore').length,1);
 input.invalidate();input.refresh({},10);assert.deepEqual(calls.at(-1),['ignore',true,{forward:true}]);input.refresh({panel:true},20);assert.deepEqual(calls.at(-1),['ignore',false,undefined]);
});
test('changing focusability preserves requested topmost state and skips redundant style changes',()=>{
 let focusable=false,top=true,changes=0;const window={isFocusable:()=>focusable,isAlwaysOnTop:()=>top,setFocusable:(value:boolean)=>{focusable=value;top=false;changes++},focus:()=>{},setAlwaysOnTop:(value:boolean)=>{assert.notEqual(top,value,'skip redundant native style writes');top=value}};
 configureWindow(window,{interactive:false,alwaysOnTop:true});assert.equal(changes,0);assert.equal(top,true);
 configureWindow(window,{interactive:true,alwaysOnTop:true});assert.equal(changes,1);assert.equal(top,true);
 configureWindow(window,{interactive:false,alwaysOnTop:true});assert.equal(changes,2);assert.equal(top,true);
 configureWindow(window,{interactive:false,alwaysOnTop:false});assert.equal(changes,2);assert.equal(top,false);
});

test('rapid panel closure restores Chromium input after the native focusability change',()=>{
 let focused=false,focusable=false,top=true;const calls:string[]=[];
 const window={isDestroyed:()=>false,isVisible:()=>true,isFocusable:()=>focusable,isAlwaysOnTop:()=>top,
  setIgnoreMouseEvents:()=>{},setFocusable:(value:boolean)=>{focusable=value;focused=false;calls.push('style')},
  focus:()=>{focused=true},setAlwaysOnTop:(value:boolean)=>{top=value},
  webContents:{isFocused:()=>focused,focus:()=>{focused=true;calls.push('web-focus')}}};
 const input=new DesktopInput(window);input.refresh({hit:true},0);
 configureWindow(window,{interactive:true},input);input.refresh({panel:true},20);assert.equal(focused,true);
 // Close within the 200ms focus retry interval while the cursor stays on a bird.
 configureWindow(window,{interactive:false},input);input.refresh({hit:true},50);
 assert.equal(focused,true,'a rapid click must not wait for the next focus retry');assert.deepEqual(calls.slice(-2),['style','web-focus']);
});
