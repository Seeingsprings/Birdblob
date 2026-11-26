import test from 'node:test';import assert from 'node:assert/strict';import {readFileSync} from 'node:fs';
import {Engine} from '../src/core/engine';import {cleanSave} from '../src/storage/store';import {layoutBubbles} from '../src/scene/bubbleLayout';import {drawBubbles} from '../src/scene/renderer';
test('bubble uses rounded contour and curved tail in the shared scene renderer',()=>{
 const e=new Engine(cleanSave(null));e.birds[0].speech={key:'click',text:'嘎？',until:5};const calls:string[]=[];
 const ctx={beginPath(){},roundRect(){calls.push('rounded')},fill(){},stroke(){},moveTo(){},quadraticCurveTo(){calls.push('curve')},fillRect(){},fillText(){calls.push('text')},measureText:(s:string)=>({width:s.length*16})} as unknown as CanvasRenderingContext2D;
 drawBubbles(ctx,e);assert.deepEqual(calls,['rounded','curve','curve','text']);
});
test('heron bubble follows neck progress without jumping at extension or retraction',()=>{
 const e=new Engine(cleanSave(null)),b=e.birds[1];b.speech={key:'neck',text:'嗯？',until:10};b.duration=1;b.y=600;
 const y=()=>layoutBubbles([b],1000,700,3,16,s=>s.length*16)[0].y;
 b.state='idle';const rest=y();b.state='neck_extend';b.elapsed=0;assert.equal(y(),rest);b.elapsed=.5;const halfway=y();b.elapsed=1;const tall=y();assert.ok(rest>halfway&&halfway>tall);b.state='neck_retract';b.elapsed=0;assert.equal(y(),tall);b.elapsed=1;assert.equal(y(),rest);
});
test('both pixel wing cycles have twelve distinct frames and continuous angular steps',()=>{
 const source=JSON.parse(readFileSync(new URL('../../assets/animation-source/wing-poses.json',import.meta.url),'utf8'));
 const validation=JSON.parse(readFileSync(new URL('../../assets/game/validation.json',import.meta.url),'utf8'));
 for(let i=0;i<source.angles.length;i++)assert.ok(Math.abs(source.angles[i]-source.angles[(i+1)%source.angles.length])<=30);
 for(const species of ['crow','heron'])for(const state of ['fly','dragged']){const a=validation.sprites.find((a:{species:string;state:string})=>a.species===species&&a.state===state);assert.equal(a.frames,12);assert.equal(a.uniqueFrames,12);assert.equal(a.partialAlpha,0);assert.ok(a.colors<=18)}
});
