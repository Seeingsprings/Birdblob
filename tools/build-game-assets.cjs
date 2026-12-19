/* Bird.exe production asset exporter. Original character art: assets/birds.
 * Frames below are deterministic pixel animation derived from that artwork,
 * not separately hand-painted images. No antialiasing or new colors are used.
 * Audio is original offline synthesis (see assets/audio/PROVENANCE.md).
 */
const fs = require('node:fs');
const path = require('node:path');
const audioOnly = process.argv.includes('--audio-only');
const sharp = audioOnly ? null : require('./image-module.cjs')();
const root = path.resolve(__dirname, '..');
const gameRoot = path.join(root, 'assets/game');
const audioRoot = path.join(root, 'assets/audio');
const W = 96, H = 96, CHANNELS = 4;
const blank = () => Buffer.alloc(W * H * CHANNELS);
const clone = (src) => Buffer.from(src);
const hex = (s) => [...Buffer.from(s, 'hex'), 255];
const dark = {crow: hex('16151f'), heron: hex('181b2a'),gull:hex('16151f'),dove:hex('16151f')};
const anatomy={gull:{foot:hex('d0b46a'),eyeFill:hex('fafbf5'),eye:[62,48,68,50],lid:49},dove:{foot:hex('a06e79'),eyeFill:hex('b5adb1'),eye:[67,44,71,47],lid:46}};
const pixel = (src, x, y) => src.subarray((y * W + x) * 4, (y * W + x) * 4 + 4);
function set(dst, x, y, color) {
  if (x < 0 || x >= W || y < 0 || y >= H) return;
  const p = (y * W + x) * 4;
  for (let i = 0; i < 4; i++) dst[p + i] = color[i];
}
function blit(dst, src, x0, y0, x1, y1, dx = 0, dy = 0) {
  for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
    const c = pixel(src, x, y);
    if (c[3]) set(dst, x + dx, y + dy, c);
  }
  return dst;
}
function move(src, dx = 0, dy = 0) {
  return blit(blank(), src, 0, 0, 95, 95, dx, dy);
}
function upperWarp(src, {dx = 0, dy = 0, sx = 1, sy = 1, footY = 81} = {}) {
  const dst = blank();
  for (let y = 0; y < footY; y++) for (let x = 0; x < W; x++) {
    const ox = Math.round((x - 48 - dx) / sx + 48);
    const oy = Math.round((y - footY - dy) / sy + footY);
    if (ox >= 0 && ox < W && oy >= 0 && oy < footY)
      set(dst, x, y, pixel(src, ox, oy));
  }
  return blit(dst, src, 0, footY, 95, 95);
}
function line(dst, x0, y0, x1, y1, color) {
  const steps = Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0));
  for (let t = 0; t <= steps; t++) {
    const u = steps ? t / steps : 0;
    set(dst, Math.round(x0 + (x1 - x0) * u), Math.round(y0 + (y1 - y0) * u), color);
  }
}
function polygon(dst, points, fill, outline) {
  const minY = Math.min(...points.map(p => p[1])), maxY = Math.max(...points.map(p => p[1]));
  for (let y = minY; y <= maxY; y++) {
    const cuts = [];
    for (let i = 0; i < points.length; i++) {
      const a = points[i], b = points[(i + 1) % points.length];
      if ((a[1] <= y && b[1] > y) || (b[1] <= y && a[1] > y))
        cuts.push(a[0] + (y - a[1]) * (b[0] - a[0]) / (b[1] - a[1]));
    }
    cuts.sort((a, b) => a - b);
    for (let i = 0; i < cuts.length; i += 2)
      for (let x = Math.ceil(cuts[i]); x <= Math.floor(cuts[i + 1]); x++) set(dst, x, y, fill);
  }
  for (let i = 0; i < points.length; i++) line(dst, ...points[i], ...points[(i + 1) % points.length], outline);
}
function blink(src, species) {
  const dst = clone(src);
  if (species === 'crow') {
    for (let y = 47; y <= 51; y++) for (let x = 54; x <= 58; x++)
      set(dst, x, y, hex('403a54'));
    line(dst, 54, 50, 58, 50, dark.crow);
  } else if(species==='heron') {
    const coords = [];
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      const p = pixel(dst, x, y);
      if (p[0] === 0x90 && p[1] === 0x46 && p[2] === 0x4b) coords.push([x, y]);
    }
    if (coords.length) {
      const y = Math.round(coords.reduce((n, p) => n + p[1], 0) / coords.length);
      const left = Math.min(...coords.map(p => p[0]));
      const right = Math.max(...coords.map(p => p[0]));
      coords.forEach(([x, yy]) => set(dst, x, yy, hex('eee0c7')));
      line(dst, left - 1, y, right + 1, y, dark.heron);
    }
  }else{
    // Cover the eye, including the iris and catchlight; the bill and neck
    // markings are outside this small patch of facial feathers.
    const {eye:[left,top,right,bottom],eyeFill,lid}=anatomy[species];
    for(let y=top;y<=bottom;y++)for(let x=left;x<=right;x++)set(dst,x,y,eyeFill);
    line(dst,left+1,lid,right-1,lid,dark[species]);
  }
  return dst;
}
const wingPoses=JSON.parse(fs.readFileSync(path.join(root,'assets/animation-source/wing-poses.json'),'utf8'));
function crouch(src, amount=1) {
  const dst=blank(), sy=1-.22*amount;
  for(let y=0;y<=85;y++)for(let x=0;x<W;x++){
    const oy=Math.round(80+(y-(80+5*amount))/sy);
    if(oy>=0&&oy<=80)set(dst,x,y,pixel(src,x,oy));
  }
  if(amount<.6)blit(dst,src,0,81,95,85);
  return dst;
}
function steps(src, species) {
  return [0, 1, 2, 3, 4, 5].map((phase) => {
    const out=upperWarp(src,{dy:phase%3===1?-1:0});
    if(species==='dove'){
      // Preserve the low tail and abdomen; remove only the old standing feet.
      for(let y=80;y<96;y++)for(let x=44;x<=63;x++){const p=pixel(out,x,y);if(y>=82||p[3]&&p[0]===160&&p[1]===110&&p[2]===121)set(out,x,y,[0,0,0,0]);}
    }else out.fill(0,(anatomy[species]?82:80)*W*4);
    if(species==='gull'){
      for(let y=77;y<82;y++)for(let x=25;x<70;x++){
        const p=pixel(out,x,y);if(p[3]&&p[0]>p[2]+40&&p[1]>p[2]+25)set(out,x,y,[0,0,0,0]);
      }
      // Remove detached standing-foot outline remnants before finding hips.
      const attached=new Set([60*W+48]),queue=[[48,60]];
      while(queue.length){const [x,y]=queue.pop();for(let dy=-1;dy<=1;dy++)for(let dx=-1;dx<=1;dx++){const xx=x+dx,yy=y+dy,k=yy*W+xx;if(xx>=0&&xx<W&&yy>=0&&yy<H&&!attached.has(k)&&pixel(out,xx,yy)[3]){attached.add(k);queue.push([xx,yy])}}}
      for(let y=77;y<82;y++)for(let x=25;x<70;x++)if(!attached.has(y*W+x))set(out,x,y,[0,0,0,0]);
    }
    const color=anatomy[species]?.foot||(species==='heron'?hex('d0b46a'):hex('403a54'));
    const left=phase<3,shift=[-4,0,4,4,0,-4][phase];
    const hips=species==='gull'?[47,58]:species==='dove'?[47,59]:[42,56];
    for(const [cx,up,hip] of [[hips[0]+shift,left,hips[0]],[hips[1]-shift,!left,hips[1]]]){
      const lift=up&&phase%3===1?3:0;
      if(species==='gull'){
        const toe=cx+(up?2:-1),sole=85-lift;
        // Hips stay attached to the bobbing abdomen; only ankles/toes stride.
        let rootY=81;
        while(rootY>70&&!pixel(out,hip,rootY)[3])rootY--;
        line(out,hip,rootY,toe,sole-2,hex('b29353'));line(out,hip+1,rootY,toe+1,sole-2,color);
        line(out,toe-1,sole-1,toe+2,sole-1,hex('e3bc62'));
        line(out,toe-2,sole,toe+3,sole,color);set(out,toe,sole-1,hex('f1d187'));
      }else if(species==='dove'){
        let rootY=80;while(rootY>72&&!pixel(out,hip,rootY)[3])rootY--;
        const toe=cx+(up?2:-1),sole=85-lift;line(out,hip,rootY,toe,sole-1,color);line(out,toe-2,sole,toe+3,sole,color);
      }else{
        line(out,cx,79,cx+(up?2:-1),84-lift,color);
        line(out,cx-2,85-lift,cx+4,85-lift,color);
      }
    }
    return out;
  });
}
// Pixel-authored feather fan, textured from the bird's existing folded wing.
// Rotate the complete raster rather than drawing sharp flat vector-like spikes.
function featherFan(src,species){
  const cfg=wingPoses[species],mask=blank(),out=blank();
  polygon(mask,wingPoses.outline,hex(cfg.base),dark[species]);
  for(let y=1;y<=20;y++)for(let x=1;x<=31;x++){
    if(!pixel(mask,x,y)[3])continue;
    const edge=[[x-1,y],[x+1,y],[x,y-1],[x,y+1]].some(([xx,yy])=>!pixel(mask,xx,yy)[3]);
    const [sx,sy,ex,ey]=cfg.sample,c=pixel(src,Math.round(sx+(ex-sx)*x/31),Math.round(sy+(ey-sy)*y/20));
    let color=c[3]&&(species==='dove'||c[2]>=c[0]&&c[2]>=c[1])?c:hex(cfg.base);
    if(y>12&&x<23)color=hex(cfg.shade);
    if(edge&&x<27)color=dark[species];
    set(out,x,y,color);
  }
  // Broad overlapping covert clusters; short staggered feather seams.
  polygon(out,[[26,5],[20,4],[13,6],[8,10],[11,12],[19,10],[27,10]],hex(cfg.base),hex(cfg.base));
  line(out,12,8,22,5,hex(cfg.highlight));line(out,9,13,17,10,hex(cfg.base));
  line(out,14,16,22,12,hex(cfg.base));
  return out;
}
function tuckedBody(src,species){
  if(species==='gull'){
    // Keep the entire longer abdomen/tail; fold only the standing legs.
    const dst=blit(blank(),src,0,0,95,78);
    line(dst,46,79,49,79,anatomy.gull.foot);line(dst,57,79,60,78,anatomy.gull.foot);return dst;
  }
  if(anatomy[species]){
    const dst=blit(blank(),src,0,0,95,81);
    line(dst,47,82,50,82,anatomy[species].foot);line(dst,59,82,62,81,anatomy[species].foot);return dst;
  }
  // Preserve the whole abdomen and tail. Only the standing feet are replaced.
  // Heron's lower belly continues well below row 79; a horizontal crop cut it off.
  const dst=blit(blank(),src,0,0,95,species==='heron'?80:79);
  if(species==='heron'){
    for(const [y,left,right]of [[81,33,58],[82,36,54]]){
      for(let x=left;x<=right;x++)set(dst,x,y,x===left||x===right?dark.heron:hex('b5b5b2'));
    }
    line(dst,41,83,50,83,dark.heron);
    line(dst,37,81,41,82,hex('d0b46a'));line(dst,52,81,55,80,hex('d0b46a'));
  }else{
    line(dst,42,79,46,80,hex('403a54'));line(dst,54,79,58,80,hex('403a54'));
  }
  return dst;
}
function wing(src,species,angle,spread=1,tuck=true){
  const cfg=wingPoses[species],fan=featherFan(src,species),dst=blank(),[px,py]=wingPoses.pivot;
  function layer(root,theta,size,far){
    const a=theta*Math.PI/180,cos=Math.cos(a),sin=Math.sin(a);
    for(let y=1;y<95;y++)for(let x=1;x<95;x++){
      const dx=x-root[0],dy=y-root[1],u=Math.round((dx*cos+dy*sin)/size+px),v=Math.round((-dx*sin+dy*cos)/size+py);
      if(u<0||u>=W||v<0||v>=H)continue;const c=pixel(fan,u,v);if(c[3])set(dst,x,y,far?hex(cfg.shade):c);
    }
  }
  // Far wing is smaller and offset behind the body, not a mirrored pair of horns.
  layer([cfg.root[0]+11,cfg.root[1]-3],-angle*.8,.72*spread,true);
  blit(dst,tuck?tuckedBody(src,species):src,0,0,95,95);
  layer(cfg.root,angle,spread,false);
  return dst;
}

function preen(src, species) {
  const yLimit = anatomy[species]?55:species === 'crow' ? 58 : 61;
  return [0, 1, 2, 1, 0, -1].map((shift) => {
    const out = clone(src);
    out.fill(0, 0, (yLimit + 1) * W * 4);
    blit(out, blink(src, species), 0, 0, 95, yLimit, -shift, Math.abs(shift));
    return out;
  });
}
function eatFrames(src, species) {
  return [0, 1, 2, 3, 2, 0].map((phase) => upperWarp(
    phase > 1 ? blink(src, species) : src,
    {dx: phase > 1 ? 2 : 0, dy: phase > 0 ? 1 : 0, sy: 1 - phase * 0.015}));
}
function oneLeg(src) {
  const out = clone(src);
  for (let y = 81; y < H; y++) for (let x = 51; x < 65; x++) set(out, x, y, [0, 0, 0, 0]);
  line(out, 54, 81, 57, 82, hex('b29353'));
  line(out, 57, 82, 59, 81, hex('b29353'));
  return out;
}
function neckWarp(src, headBottom, sourceTop, targetTop, bodyY = 62) {
  const out = blank(), delta = targetTop - sourceTop;
  // Head retains its size; only its position changes. The neck is resampled
  // between the unchanged head and fixed shoulders, without any alpha blend.
  blit(out, src, 0, sourceTop, 95, headBottom - 1, 0, delta);
  for (let y = headBottom + delta; y < bodyY; y++) {
    const h = bodyY - headBottom - delta;
    const sy = headBottom + Math.round((y - headBottom - delta) *
      (bodyY - headBottom - 1) / Math.max(1, h - 1));
    for (let x = 0; x < W; x++) set(out, x, y, pixel(src, x, Math.min(bodyY - 1, sy)));
  }
  return blit(out, src, 0, bodyY, 95, 95);
}
async function png(name) {
  return sharp(path.join(root, 'assets/birds', name + '.png')).ensureAlpha().raw().toBuffer();
}
function sheetPixels(frames) {
  const width = W * frames.length, out = Buffer.alloc(width * H * 4);
  for (let i = 0; i < frames.length; i++) for (let y = 0; y < H; y++)
    frames[i].copy(out, (y * width + i * W) * 4, y * W * 4, (y + 1) * W * 4);
  return out;
}
const validation = {version: 1, sprites: [], audio: [], warnings: []};
function validateFrames(species, state, frames, fixedBase) {
  const colors = new Set();
  let partialAlpha = 0, edgePixels = 0;
  for (const data of frames) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const p = (y * W + x) * 4, a = data[p + 3];
    if (a && a !== 255) partialAlpha++;
    if (a) {
      colors.add(data.subarray(p, p + 3).toString('hex'));
      if (x === 0 || x === 95 || y === 0 || y === 95) edgePixels++;
    }
  }
  if (partialAlpha || edgePixels || colors.size > 18) throw new Error(`Invalid ${species}/${state}`);
  if (fixedBase && frames.some(f => !f.subarray(62 * W * 4).equals(fixedBase.subarray(62 * W * 4))))
    throw new Error('Neck base drift in ' + state);
  const uniqueFrames = new Set(frames.map(f => f.toString('base64'))).size;
  validation.sprites.push({species, state, frames: frames.length, uniqueFrames,
    colors: colors.size, partialAlpha, edgePixels, fixedBase: Boolean(fixedBase)});
}
async function spriteAssets() {
  const reviewRoot = path.join(root, 'output/art-review');
  fs.mkdirSync(reviewRoot, {recursive: true});
  const crow = await png('crow'), rest = await png('night-heron-rest');
  const curious = await png('night-heron-curious'), tall = await png('night-heron-tall');
  const neck = [rest,
    neckWarp(curious, 45, 29, 40), neckWarp(curious, 45, 29, 36),
    neckWarp(curious, 45, 29, 32), curious,
    neckWarp(tall, 28, 10, 24), neckWarp(tall, 28, 10, 19),
    neckWarp(tall, 28, 10, 14), tall].map((frame) => {
      const f = clone(frame); rest.copy(f, 62 * W * 4, 62 * W * 4); return f;
    });
  const superNeck = [...neck, neckWarp(tall, 28, 10, 7), neckWarp(tall, 28, 10, 4)]
    .map((frame) => {
      const f = clone(frame); rest.copy(f, 62 * W * 4, 62 * W * 4); return f;
    });
  const manifest = {},sources={crow,heron:rest,gull:await png('gull'),dove:await png('dove')};
  for (const species of ['crow', 'heron','gull','dove']) {
    const src = sources[species];
    const close = blink(src, species);
    const idle = [src, src, src, upperWarp(src, {sx: 1.025}), src, src];
    // Height is simulated by the engine, never duplicated as a sprite offset.
    const hop = [src,crouch(src,.35),src,tuckedBody(src,species),src,crouch(src,.35),src];
    const flap=wingPoses.angles.map(angle=>wing(src,species,angle));
    const carriedFlap=wingPoses.angles.map(angle=>wing(src,species,angle,1,false));
    const sleep = [upperWarp(close, {sx: 1.04, sy: .91}), upperWarp(close, {sx: 1.06, sy: .90})];
    const happy = [close, upperWarp(close, {sx: 1.05, sy: .97}), close,
      upperWarp(close, {sx: 1.025, sy: .99})];
    const call = [src, upperWarp(src, {dy: -1, sx: 1.02}), src,
      upperWarp(src, {dy: -1, sx: 1.02}), src];
    const look = [src, upperWarp(src, {dx: -1}), upperWarp(src, {dx: 1}), src];
    const walk = steps(src, species);
    const folded=crouch(src);
    const definitions = {
      crouch_down:[[src,crouch(src,.35),crouch(src,.7),folded],8,false,'crouch_hold'],
      crouch_hold:[[folded,folded],6,true],
      stand_up:[[folded,crouch(src,.7),crouch(src,.35),src],8,false,'idle'],
      idle: [idle, 6, true],
      blink: [[src, close, close, src], 10, false],
      walk: [walk, species === 'crow' ? 10 : 6, true, null, []],
      hop: [hop, 10, false, 'idle', []],
      takeoff: [[src,crouch(src,.5),folded,wing(src,species,0,.6),wing(src,species,24,.8),wing(src,species,45),flap[0]], 12, false, 'fly', [{frame: 1, sound: 'flap'}]],
      fly: [flap, 12, true, null, [{frame: 0, sound: 'flap'}]],
      land: [[wing(src,species,10),wing(src,species,5,.8,false),wing(src,species,0,.55,false),src,crouch(src,.5),src], 12, false, 'idle'],
      look_around: [look, 6, false],
      preen: [preen(src, species), 8, false],
      eat: [eatFrames(src, species), 8, false, 'idle', [{frame: 2, sound: 'peck'}, {frame: 4, sound: 'peck'}]],
      call: [call, 8, false, 'idle', [{frame: 1, sound: species + '_call'}]],
      pet_happy: [happy, 6, false, 'idle', [{frame: 1, sound: 'pet'}]],
      dragged: [carriedFlap, 12, true, null, [{frame: 0, sound: 'flap'}]],
      sleep: [sleep, 6, true],
      wake_up: [[sleep[0], close, src, upperWarp(src, {dy: -1}), src], 8, false],
    };
    if (species === 'crow') Object.assign(definitions, {
      shiny_notice: [[src, upperWarp(src, {dx: 1, dy: -1}), src, upperWarp(src, {dx: 1})], 8, false, 'shiny_excite'],
      shiny_excite: [hop, 12, false, 'walk', [{frame: 1, sound: 'shiny'}]],
      pickup_item: [eatFrames(src, species), 10, false, 'carry_item', [{frame: 2, sound: 'peck'}]],
      carry_item: [walk, 10, true],
      showoff: [[src, upperWarp(src, {sx: 1.04, dy: -1}), src, upperWarp(src, {sx: 1.04, dy: -1})], 8, false, 'idle'],
      gift_item: [eatFrames(src, species), 8, false],
    });
    else if(species==='heron') Object.assign(definitions, {
      neck_extend: [neck, 8, false, 'neck_hold'],
      neck_hold: [[tall], 6, true],
      neck_retract: [[...neck].reverse(), 8, false, 'idle'],
      neck_super_extend: [superNeck, 8, false, 'neck_super_hold'],
      neck_super_hold: [[superNeck.at(-1)], 6, true],
      neck_super_retract: [[...superNeck].reverse(), 8, false, 'idle'],
      one_leg_stand: [[oneLeg(src), oneLeg(upperWarp(src, {sx: 1.025}))], 6, true],
      stare: [[src, src, src, close, src], 6, false],
    });
    if(species==='gull'||species==='crow')Object.assign(definitions,{run:[walk,12,true],fries_pickup:[eatFrames(src,species),10,false,'fries_escape'],fries_escape:[walk,12,true]});
    if(species==='dove'){const coo=[0,.4,.8,1,.65,0].map(p=>upperWarp(src,{sx:1+p*.055,sy:1+p*.015,dy:-Math.round(p)}));definitions.coo=[coo,10,false,'idle'];}
    const inspect=[...walk,...hop,src,folded,...flap,src],columns=4,rows=Math.ceil(inspect.length/columns),grid=Buffer.alloc(W*columns*H*rows*4);
    for(let f=0;f<inspect.length;f++)for(let y=0;y<H;y++)inspect[f].copy(grid,((Math.floor(f/columns)*H+y)*W*columns+(f%columns)*W)*4,y*W*4,(y+1)*W*4);
    await sharp(grid,{raw:{width:W*columns,height:H*rows,channels:4}}).resize(W*columns*2,H*rows*2,{kernel:'nearest'}).png().toFile(path.join(reviewRoot,species+'-motion-preview.png'));
    fs.mkdirSync(path.join(gameRoot, species), {recursive: true});
    manifest[species] = {name: ({crow:'小黑',heron:'夜师傅',gull:'小鸥',dove:'咕咕咕'})[species], animations: {}};
    for (const [state, [frames, fps, loop, next, soundFrames]] of Object.entries(definitions)) {
      validateFrames(species, state, frames, species === 'heron' && state.startsWith('neck_') ? rest : null);
      const file = path.join(gameRoot, species, state + '.png');
      await sharp(sheetPixels(frames), {raw: {width: W * frames.length, height: H, channels: 4}}).png().toFile(file);
      manifest[species].animations[state] = {
        file: `/assets/game/${species}/${state}.png`, frameWidth: W, frameHeight: H,
        frameCount: frames.length, fps, loop, anchor: {x: 48, y: 86},
        next: loop ? null : (next || 'idle'), soundFrames: soundFrames || [],
      };
    }
  }
  fs.writeFileSync(path.join(gameRoot, 'manifest.json'), JSON.stringify(manifest, null, 2) + '\n');
  const previews = [...neck, ...neck.slice(1, -1).reverse()];
  await sharp(sheetPixels(previews), {raw: {width: W * previews.length, height: H, channels: 4}})
    .png().toFile(path.join(reviewRoot, 'neck-cycle-inspection.png'));
  return manifest;
}

// Seeded noise keeps the synthesized sounds reproducible.
const RATE = 22050;
let seed = 0x43524f57;
const noise = () => ((seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 0xffffffff * 2 - 1);
const smoothEnv = (t, duration, attack = .012) => Math.min(1, t / attack) * Math.max(0, 1 - t / duration) ** 1.3;
function wav(samples) {
  const output = Buffer.alloc(44 + samples.length * 2);
  output.write('RIFF'); output.writeUInt32LE(output.length - 8, 4); output.write('WAVE', 8);
  output.write('fmt ', 12); output.writeUInt32LE(16, 16); output.writeUInt16LE(1, 20);
  output.writeUInt16LE(1, 22); output.writeUInt32LE(RATE, 24); output.writeUInt32LE(RATE * 2, 28);
  output.writeUInt16LE(2, 32); output.writeUInt16LE(16, 34); output.write('data', 36);
  output.writeUInt32LE(samples.length * 2, 40);
  for (let i = 0; i < samples.length; i++) output.writeInt16LE(Math.round(Math.max(-1, Math.min(1, samples[i])) * 32767), 44 + i * 2);
  return output;
}
function synth(duration, fn) {
  const data = new Float64Array(Math.round(RATE * duration));
  for (let i = 0; i < data.length; i++) data[i] = fn(i / RATE, duration, i);
  return data;
}
function curve(x, points) {
  for (let i = 1; i < points.length; i++) {
    const [start, a] = points[i - 1], [end, b] = points[i];
    if (x <= end) {
      const t = (x - start) / (end - start);
      return a + (b - a) * t * t * (3 - 2 * t);
    }
  }
  return points.at(-1)[1];
}
function heronVoice(variant) {
  // Shape one voice through a short rounded opening and a soft closing vowel.
  const [duration, peak, pitch, accent] = [
    [.225, .246, [[0, 265], [.21, 308], [.48, 242], [.67, 265], [1, 211]], .60],
    [.205, .224, [[0, 251], [.19, 278], [.54, 229], [.80, 245], [1, 203]], .46],
    [.250, .237, [[0, 265], [.18, 301], [.43, 254], [.70, 311], [1, 233]], .67],
  ][variant - 1];
  const envelope = [[0, 0], [.075, .80], [.18, 1], [.42, .52], [.59, accent], [.78, .31], [.97, 0], [1, 0]];
  const vowel = [[0, .34], [.20, 1], [.47, .55], [.63, .86], [1, .26]];
  const tau = 2 * Math.PI;
  let phase = 0, breath = 0, localSeed = 0x51554f4b + 2089 * variant;
  const samples = synth(duration, (t, d) => {
    const x = t / d;
    const mouth = curve(x, vowel);
    phase += tau * curve(x, pitch) * (1 + .012 * Math.sin(tau * 23 * t)) / RATE;
    localSeed = (Math.imul(localSeed, 1664525) + 1013904223) >>> 0;
    breath = .8 * breath + .2 * (localSeed / 0xffffffff * 2 - 1);
    const tone = .67 * Math.sin(phase) + (.20 + .19 * mouth) * Math.sin(2 * phase + .28)
      + (.14 + .31 * mouth) * Math.sin(3 * phase + .71) + .20 * mouth * Math.sin(4 * phase + 1.27)
      + .10 * mouth * Math.sin(5 * phase + 1.54) + .042 * mouth * Math.sin(6 * phase + 1.9);
    return curve(x, envelope) * (tone + .10 * Math.exp(-t / .022) * breath);
  });
  const scale = peak / Math.max(...samples.map(Math.abs));
  return samples.map(sample => sample * scale);
}
function callVoice(species, variant) {
  if(species==='dove')return synth(.16+variant*.015,(t,d)=>{const f=330+variant*12,phase=2*Math.PI*(f*t+1.1*Math.sin(t*24));return (Math.sin(phase)+.13*Math.sin(phase*2))*.15*Math.sin(Math.PI*t/d)**1.6});
  if (species === 'heron') return heronVoice(variant);
  const recipes = {
    crow:  {salt:0x43415721, voices:[[0,.20,390,-88,.132],[.23,.115,352,-76,.080]], rough:.17},
    gull:  {salt:0x47554c4c, voices:[[0,.132,661,197,.108],[.144,.178,874,-321,.112]], rough:.04},
  };
  const recipe = recipes[species];
  if (!recipe) throw new Error('No synthesized call for ' + species);
  const pitch = [1, .92, 1.08][variant - 1], length = [1, 1.12, .93][variant - 1];
  const tau = 2 * Math.PI;
  let localSeed = recipe.salt + 2089 * variant, breath = 0;
  const finish = Math.max(...recipe.voices.map(([start, duration]) => (start + duration) * length));
  return synth(finish + .015, t => {
    localSeed = (Math.imul(localSeed,1664525) + 1013904223) >>> 0;
    breath = breath * .82 + (localSeed / 0xffffffff * 2 - 1) * .18;
    return recipe.voices.reduce((out,[start, duration, frequency, sweep, gain]) => {
      const x = t - start * length, d = duration * length;
      if (x <= 0 || x >= d) return out;
      const envelope = Math.sin(Math.PI * Math.min(1, x / .025, (d - x) / .049) / 2) ** 2 * (1 - .31 * x / d);
      const phase = tau * pitch * (frequency * x + sweep * x * x / (2 * d)) + .14 * Math.sin(tau * 23 * x);
      const resonance = .22*Math.sin(phase*3) + .13*Math.sin(phase*2);
      const tremolo = 1 - recipe.rough * (1 + Math.sin(tau * 37 * x)) * .5;
      return out + gain * envelope * (tremolo * (Math.sin(phase) + resonance) + recipe.rough * breath);
    }, 0);
  });
}
function noteSound(frequencies, duration, strum = .07) {
  return synth(duration, (t, d) => frequencies.reduce((n, f, k) => {
    const dt = t - k * strum;
    return n + (dt < 0 ? 0 : (Math.sin(2 * Math.PI * f * dt) + .12 * Math.sin(2 * Math.PI * f * 2 * dt)) *
      Math.exp(-dt * 11) * Math.min(1, dt / .008) * .12);
  }, 0) * Math.max(0, 1 - (t / d) ** 8));
}
function noiseSound(duration, amplitude, filter = .85) {
  let p = 0;
  return synth(duration, (t, d) => { p = p * filter + noise() * (1 - filter); return p * amplitude * smoothEnv(t, d, .004); });
}
function audioAssets() {
  fs.mkdirSync(audioRoot, {recursive: true});
  const manifest = {sampleRate: RATE, channels: 1, bitsPerSample: 16,
    source: 'All clips are original offline game synthesis. See PROVENANCE.md.', files: {}};
  const save = (key, samples, description) => {
    const filename = key.replaceAll('_', '-') + '.wav';
    fs.writeFileSync(path.join(audioRoot, filename), wav(samples));
    const peak = Math.max(...samples.map(Math.abs));
    describe(key, filename, samples.length, peak, description);
  };
  function describe(key, filename, sampleCount, peak, description) {
    manifest.files[key] = {file: '/assets/audio/' + filename, duration: sampleCount / RATE, description};
    validation.audio.push({key, sampleCount, duration: sampleCount / RATE, peak, clipped: peak >= 1});
  }
  const voices = {crow:'Soft raspy double caw',heron:'Rounded quok with a clean onset and soft release',gull:'Bright two-note squeak',dove:'Soft fictional dove voice'};
  for (const species of ['crow','heron']) for (let i=1;i<=3;i++)
    save(species+'_call_'+i,callVoice(species,i),voices[species]+', variation '+i);
  // Bird voice duration changes must not change the shared effects' noise seed.
  seed=0x43524f57;for(const originalBase of [.32,.25])for(let variant=1;variant<=3;variant++)for(let n=0;n<Math.round((originalBase+variant*.035)*RATE);n++)noise();
  save('flap', noiseSound(.15, .30, .89), 'Soft feather flutter');
  save('peck', synth(.065, (t, d) => Math.sin(2 * Math.PI * (940 * t - 1900 * t * t)) * Math.exp(-t * 65) * .16 * smoothEnv(t, d, .002)), 'Tiny peck');
  save('step', noiseSound(.045, .20, .75), 'Very quiet pixel footstep');
  save('shiny', noteSound([1046.5, 1318.5, 1568], .46), 'Three-note discovery sparkle');
  save('collect', noteSound([659.3, 987.8, 1318.5], .42, .055), 'Gentle collection confirmation');
  save('pet', noteSound([659.3, 987.8], .32, .08), 'Soft two-note happy response');
  for(const species of ['gull','dove'])for(let i=1;i<=3;i++)save(species+'_call_'+i,callVoice(species,i),voices[species]+', variation '+i);
  save('dove_coo_long',synth(.85,(t,d)=>{
    const phase=2*Math.PI*(310*t-16*t*t+.003*Math.sin(t*12));
    const envelope=Math.max(0,Math.min(1,t/.025,(d-t)/.14));
    return (Math.sin(phase)+.18*Math.sin(phase*2)+.06*Math.sin(phase*3))*.12*envelope;
  }),'Sustained soft dove coo, 0.85 seconds, with a gentle breath release');
  fs.writeFileSync(path.join(audioRoot, 'manifest.json'), JSON.stringify(manifest, null, 2) + '\n');
}

(async () => {
  if (process.argv.includes('--windows-dove')) {
    await require('./windows-dove-assets.cjs')({
      root, sharp, W, H, blank, clone, hex, pixel, set, line, polygon, sheetPixels, validateFrames,
    });
    return;
  }
  if (process.argv.includes('--windows-sparrow')) {
    await require('./windows-sparrow-assets.cjs')({
      root, sharp, W, H, blank, clone, hex, pixel, set, blit, upperWarp, line,
      polygon, png, sheetPixels, validateFrames, validation, RATE, wav, synth,
    });
    return;
  }
  if (audioOnly) {
    audioAssets();
    const file = path.join(gameRoot, 'validation.json');
    if (fs.existsSync(file)) {
      const current = JSON.parse(fs.readFileSync(file, 'utf8'));
      current.audio = validation.audio;
      fs.writeFileSync(file, JSON.stringify(current, null, 2) + '\n');
    }
    console.log('Validated ' + validation.audio.length + ' PCM WAV clips.');
    return;
  }
  fs.mkdirSync(gameRoot, {recursive: true});
  await spriteAssets();
  audioAssets();
  fs.writeFileSync(path.join(gameRoot, 'validation.json'), JSON.stringify(validation, null, 2) + '\n');
  fs.writeFileSync(path.join(gameRoot, 'PROVENANCE.md'), `# Bird.exe animation assets\n\nOriginal AI-assisted character designs are preserved in ../birds, including the approved thick-neck tall heron. These sheets are programmatically authored pixel animation derived from those designs: head/neck layer movement, nearest-neighbor deformation, pixel eyelid and foot animation, and wing poses. They are not independent hand-painted frames.\n\nEvery frame is 96 × 96 RGBA, uses binary transparency and at most 18 opaque colors. The anchor is (48, 86). Grounded feet reach row 85; hop/takeoff/flight frames can lift above it. Heron neck-extension frames lock rows 62–95 exactly. The super-extension Easter egg adds six logical pixels of neck height beyond the ordinary tall form, raising the crown from row 10 to row 4 without changing the head size, thick-neck design, lower body or feet. Its 11-frame extension, single-frame hold and reversed 11-frame retraction all fit inside the 96 × 96 canvas without clipping.\n\nManifest entries explicitly describe fps, loop, next and optional soundFrames. Files are project assets and may be redistributed with Bird.exe. No third-party character art was added.\n`);
  console.log(JSON.stringify({spriteSheets: validation.sprites.length,
    frames: validation.sprites.reduce((n, s) => n + s.frames, 0), sounds: validation.audio.length,
    maxPalette: Math.max(...validation.sprites.map(s => s.colors)),
    maxAudioPeak: Math.max(...validation.audio.map(s => s.peak)),
    neckBaseLocked: validation.sprites.filter(s => s.state.startsWith('neck_')).every(s => s.fixedBase)}, null, 2));
})().catch(error => { console.error(error); process.exitCode = 1; });
