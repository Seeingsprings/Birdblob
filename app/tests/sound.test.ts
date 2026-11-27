import test from 'node:test';import assert from 'node:assert/strict';import {defaults} from '../src/storage/store';

test('coo notes bypass ordinary cooldown, and cancellation stops active and pending audio',async()=>{
 const originals={document:globalThis.document,AudioContext:globalThis.AudioContext,fetch:globalThis.fetch};let starts=0,stops=0,release:(()=>void)|undefined;
 class Context {state='running';currentTime=0;destination={};resume(){return Promise.resolve()}decodeAudioData(){return Promise.resolve({})}createGain(){return{gain:{value:0},connect(){},disconnect(){}}}createBufferSource(){return{buffer:undefined,onended:undefined as undefined|(()=>void),connect(){},disconnect(){},start(){starts++},stop(){stops++;this.onended?.()}}}}
 globalThis.document={getElementById:()=>null,baseURI:'https://bird.test/'} as unknown as Document;globalThis.AudioContext=Context as unknown as typeof AudioContext;
 globalThis.fetch=(async(url:unknown)=>{if(String(url).includes('late.wav'))await new Promise<void>(r=>release=r);return{ok:true,arrayBuffer:async()=>new ArrayBuffer(1)}}) as typeof fetch;
 try{const {SoundPlayer}=await import('../src/audio/sound');const p=new SoundPlayer();await p.unlock();const settings={...defaults};
  for(let i=0;i<3;i++)await p.play({name:'coo_note',bird:'dove',voice:'a'},settings);assert.equal(starts,3);
  await p.play({name:'cancel_voice',voice:'a'},settings);assert.equal(stops,3);
  const pending=p.play({name:'late',voice:'a'},settings);await p.play({name:'cancel_voice',voice:'a'},settings);release!();await pending;assert.equal(starts,3);
  await p.play({name:'coo_note',bird:'dove',voice:'a'},settings);assert.equal(starts,4);await p.play({name:'stop_all'},settings);assert.equal(stops,4);
  await p.play({name:'coo_note',voice:'a'},{...settings,muted:true});assert.equal(starts,4);
 }finally{Object.assign(globalThis,originals)}
});
