import test from 'node:test';import assert from 'node:assert/strict';import type {Bird,Manifest} from '../src/core/types';import {DrawPacer,drawInterval} from '../src/animation/pacing';import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';
test('adaptive drawing preserves 30/60 cadence on 30/60/120Hz hosts and skips identical scenes',()=>{
 for(const hz of [30,60,120])for(const dragging of [false,true]){const p=new DrawPacer();let draws=0;for(let i=0;i<hz;i++)draws+=Number(p.shouldDraw(i*1000/hz,String(i),drawInterval([{state:dragging?'dragged':'walk'}],dragging)));assert.equal(draws,Math.min(hz,dragging?60:30))}
 const p=new DrawPacer();assert.ok(p.shouldDraw(0,'idle',0));assert.equal(p.shouldDraw(10000,'idle',0),false);assert.ok(p.shouldDraw(10001,'bubble',0));
});
test('species atlases share loads, pack masks, preserve hit geometry, retry failures and release after 30 seconds',async()=>{
 const original={document:globalThis.document,Image:globalThis.Image,fetch:globalThis.fetch};let fail='',hold='';const urls:string[]=[];
 const pixels=new Uint8ClampedArray(96*96*4);for(let y=65;y<=85;y++)for(let x=40;x<=60;x++)pixels[(y*96+x)*4+3]=255;
 class FakeImage {width=96;height=96;naturalWidth=96;complete=false;onload:(()=>void)|null=null;onerror:(()=>void)|null=null;set src(value:string){if(!value)return;urls.push(value);if(value.includes(hold)&&hold)return;queueMicrotask(()=>{if(fail&&value.includes(fail))this.onerror?.();else{this.complete=true;this.onload?.()}})}}
 const manifest=Object.fromEntries(['crow','heron','gull','dove'].map(s=>[s,{animations:{idle:{file:`assets/${s}.png`,frameWidth:96,frameHeight:96,frameCount:1,fps:6,loop:true,anchor:{x:48,y:86},next:null}}}])) as Manifest;
 globalThis.document={getElementById:()=>null,baseURI:'https://bird.test/',createElement:()=>({width:0,height:0,getContext:()=>({drawImage(){},getImageData:()=>({data:pixels})})})} as unknown as Document;globalThis.Image=FakeImage as unknown as typeof Image;globalThis.fetch=(async()=>({ok:true,json:async()=>manifest})) as unknown as typeof fetch;
 try{const {SpriteRenderer}=await import('../src/animation/renderer');const r=new SpriteRenderer();await Promise.all([r.load(['crow']),r.ensureSpecies('crow')]);assert.equal(urls.filter(u=>u.includes('crow')).length,1);assert.equal(r.resourceStats().sheets,1);assert.equal(r.resourceStats().maskBytes,63);
 const b={id:'a',species:'crow',state:'idle',elapsed:0,direction:1,x:200,y:250} as Bird;const rects=r.rects(b,3);assert.equal(rects.length,21);assert.deepEqual(rects[0],{x:176,y:187,width:63,height:3});assert.equal(r.rects(b,3),rects);b.direction=-1;assert.deepEqual(r.rects(b,3)[0],{x:161,y:187,width:63,height:3});
 await r.ensureSpecies('gull');r.syncReferences(['crow','gull'],0);r.syncReferences(['crow'],0);r.collectUnused(29999);assert.equal(r.resourceStats().sheets,2);r.collectUnused(30000);assert.equal(r.resourceStats().sheets,1);assert.ok(r.hasSpecies('crow'));
 fail='dove';await assert.rejects(r.ensureSpecies('dove'));assert.ok(r.hasSpecies('crow'));fail='';await r.ensureSpecies('dove');assert.ok(r.hasSpecies('dove'));
 hold='heron';const pending=r.ensureSpecies('heron'),rejected=assert.rejects(pending);await new Promise(resolve=>setTimeout(resolve,0));r.dispose();await rejected;assert.equal(r.resourceStats().sheets,0);assert.equal(r.resourceStats().pending,0);
 }finally{Object.assign(globalThis,original)}
});
