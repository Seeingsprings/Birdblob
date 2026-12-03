const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');

// Use the same 96px coordinate system and pixel tools as the other four birds.
module.exports = async function windowsSparrow({
  root, sharp, W, H, blank, clone, hex, pixel, set, blit, upperWarp, line, polygon, png, sheetPixels, validateFrames, validation,
  RATE, wav, synth,
}) {
  const output = path.join(root, 'assets/windows/sparrow');
  const src = await png('sparrow');
  const ink = hex('392e31'), eye = hex('251e22'), cap = hex('7b4f46');
  const ankle = hex('a37676'), shade = hex('503d36'), covert = hex('8b6a5b'), light = hex('bda48b');
  // Recolor only the inside of the original bill. Keep its tip, outline,
  // and every pixel of the surrounding face in the original artwork.
  const bill = hex('bf875f'), lowerBill = hex('9c7a67');
  set(src, 67, 60, lowerBill);
  set(src, 68, 60, light);
  line(src, 66, 61, 69, 61, bill);
  line(src, 65, 62, 67, 62, lowerBill);
  const transform = (image, options) => upperWarp(image, {footY: 82, ...options});
  const shut = clone(src);
  line(shut, 61, 58, 63, 58, cap);
  line(shut, 60, 59, 63, 59, eye);
  line(shut, 60, 60, 63, 60, light);

  function feet(frame, first, second, lift = -1) {
    for (const [i, [root, toe]] of [[44, first],[53, second]].entries()) {
      const y = i === lift ? 83 : 85;
      line(frame, root, 82, toe, y - 1, ankle);
      line(frame, toe - 1, y - 1, toe + 2, y - 1, ankle);
      line(frame, toe - 1, y, toe + 2, y, ink);
    }
    return frame;
  }
  function body(frame) {
    return blit(blank(), frame, 0, 0, 95, 82);
  }
  function low(frame, amount = 1) {
    return transform(body(frame), {dy: 1, sy: 1 - .18 * amount, sx: 1 + .07 * amount});
  }
  const folded = feet(low(src), 44, 53);
  const tuck = body(src);
  line(tuck, 43, 81, 47, 82, ankle);
  line(tuck, 51, 82, 54, 81, ankle);
  const tracks = [[42,55,-1],[43,53,0],[46,51,-1],[46,51,-1],[44,53,1],[42,55,-1]];
  const step = tracks.map(([a,b,lift]) => feet(body(src),a,b,lift));
  const puff = low(shut, .58);
  const hop = [src, feet(low(src,.4),44,53), tuck, tuck, src, feet(low(src,.35),44,53), src];
  const peek = [src, transform(src,{dx:1,sx:1.015}), transform(src,{dx:1,dy:1,sy:.97}), src];

  // Paint the shoulder and overlapping coverts separately from the silhouette.
  // The far wing stays behind the body; the near wing pivots independently.
  const fan = blank(), pivot = [51, 67];
  polygon(fan,[[52,64],[48,62],[42,62],[37,64],[32,67],[28,71],[28,73],[31,72],
    [30,75],[35,73],[35,76],[40,74],[44,73],[49,71],[52,69]],shade,ink);
  polygon(fan,[[49,64],[43,63],[37,65],[33,68],[34,70],[39,69],[44,68],[50,68]],covert,covert);
  line(fan,35,68,41,66,light);
  line(fan,41,66,47,65,light);
  line(fan,34,72,41,70,covert);
  line(fan,39,73,45,70,covert);
  function flight(angle, size = 1, feetOut = false) {
    const frame = blank();
    function layer([px,py], degrees, scale, far) {
      const rad = degrees * Math.PI / 180, cos = Math.cos(rad), sin = Math.sin(rad);
      for(let y=38;y<91;y++) for(let x=17;x<80;x++) {
        const dx=x-px,dy=y-py;
        const sx=Math.round((dx*cos+dy*sin)/scale+pivot[0]),sy=Math.round((-dx*sin+dy*cos)/scale+pivot[1]);
        if(sx<27||sx>53||sy<61||sy>77) continue;
        const c=pixel(fan,sx,sy);
        if(c[3]) set(frame,x,y,far?(c[0]===ink[0]?ink:shade):c);
      }
    }
    layer([58,64], .77 * angle + 11, .8 * size, true);
    blit(frame, feetOut ? src : tuck, 0, 0, 95, 95);
    layer(pivot, angle, size, false);
    return frame;
  }
  const angles = [71,62,43,14,-19,-46,-62,-50,-23,9,40,58];
  const chirp = clone(src);
  line(chirp,66,62,70,63,ink);
  set(chirp,67,62,ankle);
  const definitions = {
    idle: [[src,src,src,transform(src,{sx:1.025}),src,src],6,true],
    blink: [[src,shut,shut,src],10,false],
    look_around: [peek,6,false],
    walk: [step,9,true],
    hop: [hop,16,false],
    hop_stop: [peek,8,false],
    sparrow_retreat: [[...hop.slice(1,4),src,src],15,false],
    sparrow_peek: [[src,peek[2],peek[1],src],14,false],
    sparrow_return: [[hop[1],tuck,tuck,src,hop[5],src],16,false],
    takeoff: [[src,hop[1],folded,flight(8,.60,true),flight(47,.79),flight(71),flight(62)],14,false],
    fly: [angles.map(a=>flight(a)),18,true],
    land: [[flight(-14),flight(6,.86,true),flight(26,.70,true),src,hop[5],src],12,false],
    crouch_down: [[src,hop[1],hop[5],folded],8,false],
    crouch_hold: [[folded],6,true],
    stand_up: [[folded,hop[5],hop[1],src],8,false],
    sleep: [[puff,transform(puff,{sx:1.025})],4,true],
    wake_up: [[puff,shut,src,peek[1],src],8,false],
    preen: [[src,transform(shut,{dx:-2,dy:2,sy:.95}),shut,transform(shut,{dx:-2,dy:2,sy:.95}),src],7,false],
    eat: [[src,transform(src,{dx:1,dy:3,sy:.92}),transform(shut,{dx:2,dy:5,sy:.86}),src,
      transform(shut,{dx:2,dy:5,sy:.86}),src],8,false],
    call: [[src,chirp,src,chirp,src,src],8,false],
    pet_happy: [[src,shut,transform(shut,{sx:1.045,sy:.96}),shut],7,false],
    dragged: [angles.map(a=>flight(a,.85,true)),16,true],
  };
  await fs.promises.mkdir(path.join(output,'sheet'), {recursive:true});
  await fs.promises.mkdir(path.join(output,'audio'), {recursive:true});
  const animations = {};
  for(const [state,[frames,fps,loop]] of Object.entries(definitions)) {
    validateFrames('sparrow',state,frames);
    const name = state + '.png';
    await sharp(sheetPixels(frames),{raw:{width:W*frames.length,height:H,channels:4}}).png().toFile(path.join(output,'sheet',name));
    animations[state]={file:'sparrow/'+name,frameWidth:W,frameHeight:H,frameCount:frames.length,fps,loop,anchor:{x:48,y:86}};
  }
  assert.deepEqual(animations.idle.anchor, {x:48,y:86});
  assert(angles.length>=8 && validation.sprites.find(a=>a.state==='fly').uniqueFrames===angles.length);
  fs.writeFileSync(path.join(output,'manifest.json'), JSON.stringify({sparrow:{name:'栗栗',animations}},null,2)+'\n');

  // Light, curved notes with restrained harmonics and a breathy attack.
  const recipes = [
    [[0,.066,1330,2160],[.126,.088,1720,1160]],
    [[0,.118,1170,1910]],
    [[0,.058,1520,2110],[.102,.076,1690,1250],[.218,.064,1420,1770]],
  ];
  const audioStats = [];
  recipes.forEach((notes,i)=>{
    const duration = notes.at(-1)[0]+notes.at(-1)[1]+.016;
    const phase = notes.map(()=>0);
    let seed = 7331 + i, air = 0;
    const samples = synth(duration,t=>{
      seed = (Math.imul(seed,1664525)+1013904223)>>>0;
      air=.62*air+.38*(seed/0xffffffff*2-1);
      return notes.reduce((sum,[start,len,from,to],j)=>{
        const x=(t-start)/len;
        if(x<=0||x>=1)return sum;
        const bend=(1-Math.cos(Math.PI*x))/2, freq=from+(to-from)*bend+Math.sin(Math.PI*x)*210;
        phase[j]+=2*Math.PI*freq/RATE;
        const p=phase[j], env=Math.sin(Math.PI*x)**1.8;
        return sum+env*(Math.sin(p)+.11*Math.sin(2*p+.45)+.10*air*Math.exp(-5*x))*(j===0?.16:.133);
      },0);
    });
    const peak = Math.max(...samples.map(Math.abs));
    assert(samples[0]===0 && samples.at(-1)===0 && peak>.09 && peak<.30);
    const name='sparrow-call-'+(i+1)+'.wav';
    fs.writeFileSync(path.join(output,'audio',name),wav(samples));
    audioStats.push({name,duration:samples.length/RATE,peak});
  });
  fs.writeFileSync(path.join(output,'validation.json'),JSON.stringify({sprites:validation.sprites,audio:audioStats},null,2)+'\n');
  console.log(`Generated ${Object.keys(animations).length} Windows sparrow sheets and ${recipes.length} calls.`);
};
