import test from 'node:test';import assert from 'node:assert/strict';
import {collect,cleanSave,loadSave,saveData} from '../src/storage/store';
import {treasures} from '../src/characters/config';import {chooseTreasure} from '../src/core/treasureChoice';
import {itemArt,drawPixelItem} from '../src/animation/items';import {Engine} from '../src/core/engine';
const date=new Date('2026-01-01T00:00:00Z');const advance=(e:Engine,t:number)=>{for(let i=0;i<t*20;i++)e.tick(.05)};

test('the expanded shelf retains historic counts, dates and order across v1/v2 saves',()=>{
 for(const version of [1,2]){const old=cleanSave({version,settings:{collectionOrder:['star','coin','marble','cap','clip','key','button','crystal']},collection:[{kind:'coin',count:37,discoveredAt:date.toISOString()}]});
  const next=collect(old.collection,'coin');assert.equal(next,old.collection);assert.equal(next[0].count,37);assert.equal(next[0].discoveredAt,date.toISOString());assert.deepEqual(old.settings.collectionOrder.slice(8,10),['ring','gem']);assert.deepEqual(old.settings.collectionOrder.slice(10),['crescent-shell','little-bell','green-barrette','flower-pin','candy-foil','silver-spoon']);
  let full=next;for(const t of treasures)full=collect(full,t.id);for(let i=0;i<200;i++)full=collect(full,treasures[i%treasures.length].id);assert.equal(full.length,16);assert.equal(full[0].count,37);assert.ok(full.slice(1).every(t=>t.count===1&&t.discoveredAt===undefined));
  const m=new Map<string,string>(),storage={getItem:(k:string)=>m.get(k)||null,setItem:(k:string,v:string)=>{m.set(k,v)}};old.collection=full;saveData(storage,old);assert.deepEqual(loadSave(storage),old);
 }
});

test('unseen treasure receives exactly two tickets and collecting all still allows repeat finds',()=>{
 const owned=treasures.slice(0,5).map(t=>({kind:t.id,count:99,discoveredAt:date.toISOString()})),counts=new Map<string,number>();
 const tickets=treasures.length*2-owned.length;
 for(let i=0;i<tickets;i++){const kind=chooseTreasure(owned,()=>(i+.5)/tickets);counts.set(kind,(counts.get(kind)||0)+1)}
 for(let i=0;i<treasures.length;i++)assert.equal(counts.get(treasures[i].id),i<owned.length?1:2);
 const full=treasures.map(t=>({kind:t.id,count:1}));for(let i=0;i<treasures.length;i++)assert.equal(chooseTreasure(full,()=>(i+.5)/treasures.length),treasures[i].id);
 assert.equal(chooseTreasure([],()=>1),'silver-spoon');assert.equal(chooseTreasure([],()=>0),'coin');
});

test('duplicate pickup keeps its showoff, one consumption and all historic data after interruption',()=>{
 const e=new Engine(cleanSave({settings:{birds:['crow','crow'],activity:0,autoTreasure:false},collection:[{kind:'ring',count:5,discoveredAt:date.toISOString()}]}),()=>.8),b=e.birds[0],before=structuredClone(e.collection);e.spawn('shiny','ring',b.x+20);advance(e,2);e.drag(b.id,b.x,b.y);e.release(b.id);let showoff=false,duplicate=false;
 for(let i=0;i<600;i++){e.tick(.05);showoff||=e.birds.some(b=>b.state==='showoff');duplicate||=e.birds.some(b=>b.speech?.key==='duplicate')}
 assert.ok(showoff);assert.ok(duplicate);assert.equal(e.items.length,0);assert.deepEqual(e.collection,before);
});

test('treasure clusters have distinct silhouettes, flat palettes and integer pixel edges',()=>{
 const silhouettes=new Set<string>();for(const t of treasures){const a=itemArt[t.id];assert.ok(a);assert.ok(a.rows.length<=10);assert.ok(a.rows.every(r=>r.length===a.rows[0].length&&r.length<=10));assert.ok(a.colors.length<=7);assert.ok(a.rows.every(r=>[...r].every(v=>Number(v)<a.colors.length)));silhouettes.add(a.rows.map(r=>r.replace(/[1-9]/g,'1')).join('/'));assert.ok(t.note&&t.noteTw&&t.noteEn)}assert.equal(silhouettes.size,treasures.length);
 const rects:number[][]=[];const ctx={fillStyle:'',fillRect:(...r:number[])=>rects.push(r)} as unknown as CanvasRenderingContext2D;for(const t of treasures)drawPixelItem(ctx,t.id,35.2,55.6,3);assert.ok(rects.every(r=>r.every(Number.isInteger)));assert.ok(itemArt.ring.rows[6].includes('00000'));assert.notDeepEqual(itemArt.crystal.rows,itemArt.gem.rows);
});

test('six mixed birds remain bounded with new food, rhythms and duplicate treasures for 30 simulated minutes',()=>{
 let seed=27;const random=()=>{seed=(seed*1664525+1013904223)>>>0;return seed/4294967296};const e=new Engine(cleanSave({settings:{birds:['crow','heron','gull','dove','crow','dove']}}),random);e.resize(1280,800);e.birds.forEach((b,i)=>e.setRoaming(b.id,i%2?'desktop':'nearby'));
 for(let i=0;i<18000;i++){if(i%400===0){e.spawnNear('food','fries');e.spawnNear('food','grain');e.spawnNear('shiny',treasures[Math.floor(random()*treasures.length)].id);const d=e.birds.find(b=>b.species==='dove')!;e.click(d.id)}if(i%400===3)e.click(e.birds[3].id);if(i%700===0)e.command(e.birds[Math.floor(random()*6)].id,'hop');e.tick(.1);for(const b of e.birds){assert.ok(Number.isFinite(b.x+b.y));assert.ok(b.x>=e.margin-.1&&b.x<=e.width-e.margin+.1);if(b.targetItem)assert.ok(e.items.some(item=>item.id===b.targetItem))}assert.ok(e.items.length<=16);assert.ok(e.collection.length<=treasures.length)}
 assert.ok(e.collection.every(t=>t.count===1));
});
