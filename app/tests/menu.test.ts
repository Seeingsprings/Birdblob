import test from 'node:test';import assert from 'node:assert/strict';import {menuPosition} from '../src/ui/menuPosition';
test('measured menus fit every corner at standard, large and constrained sizes',()=>{
 for(const [vw,vh,w,h]of [[1280,720,300,530],[390,844,300,680],[320,360,300,344]])for(const [x,y]of [[0,0],[vw,vh],[vw,0],[0,vh],[vw/2,vh/2]]){
  const p=menuPosition(x,y,w,h,vw,vh);assert.ok(p.left>=8&&p.top>=8);assert.ok(p.left+w<=vw-8);assert.ok(p.top+h<=vh-8);
 }
 assert.equal(menuPosition(100,700,300,530,1280,720).top,170);
});
