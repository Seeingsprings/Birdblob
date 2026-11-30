import test from 'node:test';import assert from 'node:assert/strict';
import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';import {layoutBubbles} from '../src/scene/bubbleLayout';
test('both competing birds have separate bubbles even at the top and side edges',()=>{
 for(const [w,h]of [[320,360],[1280,700]])for(const font of [16,18])for(const x of [0,w/2,w]){
  const e=new Engine(cleanSave(null));e.birds.forEach((b,i)=>{b.x=x;b.y=20;b.speech={key:'fries_pickup',text:i?'嘎！这根归我！':'我宣布，这是我的薯条。',until:10}});
  const [a,b]=layoutBubbles(e.birds,w,h,2,font,s=>s.length*font);assert.ok(a.x>=4&&b.x>=4&&a.x+a.width<=w-4&&b.x+b.width<=w-4);assert.ok(a.y>=4&&b.y>=4&&a.y+a.height<=h-12&&b.y+b.height<=h-12);
  assert.ok(a.x+a.width<=b.x||b.x+b.width<=a.x||a.y+a.height<=b.y||b.y+b.height<=a.y);
 }
});

test('long bubbles wrap and clamp inside the visible scene',()=>{
 const e=new Engine(cleanSave(null));e.birds[0].x=0;e.birds[0].speech={key:'click',text:'这是一句用来验证边缘换行的长台词。'.repeat(3),until:10};const [b]=layoutBubbles(e.birds,320,420,3,18,s=>s.length*18);assert.ok(b.x>=0&&b.x+b.width<=320);assert.ok(b.y>=0);assert.ok(b.lines.length>1);
});
