import test from 'node:test';import assert from 'node:assert/strict';import {selectionRect,cropScene} from '../src/capture/snapshot';import {layoutBubbles} from '../src/scene/bubbleLayout';import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';
test('reverse and out-of-bounds selection gives the exact clipped rectangle',()=>{
 assert.deepEqual(selectionRect(120,90,20,10,200,100),{x:20,y:10,width:100,height:80});assert.deepEqual(selectionRect(-20,-50,300,150,200,100),{x:0,y:0,width:200,height:100});assert.equal(selectionRect(-50,0,-10,10,100,100).width,0);
});
test('crop uses the selected frozen layer and DPR without including controls',()=>{
 const calls:unknown[][]=[];const prior=globalThis.document;
 globalThis.document={createElement:()=>({width:0,height:0,getContext:()=>({imageSmoothingEnabled:true,drawImage:(...args:unknown[])=>calls.push(args)})})} as unknown as Document;
 try{const plain={} as HTMLCanvasElement,bubbles={} as HTMLCanvasElement,scene={plain,bubbles,width:200,height:100,ratio:2};const c=cropScene(scene,{x:10,y:20,width:30,height:40},false);assert.equal(c.width,60);assert.equal(c.height,80);assert.deepEqual(calls[0],[plain,20,40,60,80,0,0,60,80]);cropScene(scene,{x:10,y:20,width:30,height:40},true);assert.equal(calls[1][0],bubbles);assert.throws(()=>cropScene(scene,{x:0,y:0,width:1,height:1},false));}finally{globalThis.document=prior}
});
test('long bubbles wrap and clamp inside the visible scene',()=>{
 const e=new Engine(cleanSave(null));e.birds[0].x=0;e.birds[0].speech={key:'click',text:'这是一句用来验证边缘换行的长台词。'.repeat(3),until:10};const [b]=layoutBubbles(e.birds,320,420,3,18,s=>s.length*18);assert.ok(b.x>=0&&b.x+b.width<=320);assert.ok(b.y>=0);assert.ok(b.lines.length>1);
});
