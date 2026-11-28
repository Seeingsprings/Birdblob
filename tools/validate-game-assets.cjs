const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');let sharp;try{sharp=require('sharp')}catch{sharp=require(path.join(process.env.BIRD_IMAGE_MODULES||'C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1123-915-0_26.1123.915.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules','sharp'))}
const root=path.resolve(__dirname,'..');
(async()=>{const manifest=JSON.parse(fs.readFileSync(path.join(root,'assets/game/manifest.json'))),base=await sharp(path.join(root,'assets/birds/night-heron-rest.png')).ensureAlpha().raw().toBuffer();let sheets=0,frames=0;
const gull=await sharp(path.join(root,'assets/birds/gull.png')).ensureAlpha().raw().toBuffer();
const dove=await sharp(path.join(root,'assets/birds/dove.png')).ensureAlpha().raw().toBuffer();
let pearls=0,patch=0;for(let y=49;y<=59;y++)for(let x=49;x<=65;x++){const p=dove.subarray((y*96+x)*4,(y*96+x)*4+4);if(p[3]&&Math.min(...p.subarray(0,3))>225)pearls++;if(p[3]&&Math.max(...p.subarray(0,3))<90)patch++}
assert.ok(pearls>=8&&patch>=25,'dove neck must retain bright pearls against a clearly dark patch');
const gp=(x,y)=>gull.subarray((y*96+x)*4,(y*96+x)*4+4),ink=p=>p[3]===255&&p[0]+p[1]+p[2]<240;
let white=0,glints=0,bill=0,billTip=0,feet=0;
for(let y=0;y<96;y++)for(let x=0;x<96;x++){const p=gp(x,y);if(!p[3])continue;
 if(Math.min(...p.subarray(0,3))>220&&Math.max(...p.subarray(0,3))-Math.min(...p.subarray(0,3))<20)white++;
 if(x>=63&&x<=67&&y>=47&&y<=50&&Math.min(...p.subarray(0,3))>235&&ink(gp(x+1,y))&&ink(gp(x,y+1)))glints++;
 if(x>=69&&y>=49&&y<=55&&p[0]>p[2]+55&&p[1]>p[2]+35){bill++;billTip=Math.max(billTip,x)}
 if(y===85)feet++;
}
assert.ok(white>100,'gull plumage must read neutral white, not cream');assert.ok(glints>0,'gull eye catchlight must survive the logical-size export');assert.ok(bill>=12&&billTip>=76,'gull bill must project beyond the face');assert.ok(feet>0,'gull standing baseline must stay at row85');
// A distinct, extended rear tail must retain both white feathers and dark tips.
let tailWhite=0,tailDark=0;for(let y=62;y<=75;y++)for(let x=16;x<=29;x++){const p=gp(x,y);if(!p[3])continue;if(Math.min(...p.subarray(0,3))>220)tailWhite++;if(ink(p))tailDark++}
assert.ok(tailWhite>=8&&tailDark>=8,'gull longer black-and-white tail must remain readable');
for(const [species,c] of Object.entries(manifest))for(const [state,a] of Object.entries(c.animations)){
 const {data,info}=await sharp(path.join(root,a.file)).ensureAlpha().raw().toBuffer({resolveWithObject:true});assert.equal(info.width,96*a.frameCount);assert.equal(info.height,96);const colors=new Set();
 if(species==='gull'&&state==='blink')for(const f of [1,2])for(let y=47;y<=50;y++)for(let x=63;x<=67;x++){
  const i=(y*info.width+f*96+x)*4;assert.ok(!(data[i]>data[i+2]+40&&data[i+1]>data[i+2]+25),'gull closed eye must not leave the ochre iris visible');
 }
 if(species==='gull'&&['fly','dragged'].includes(state))for(let f=0;f<a.frameCount;f++)for(let y=60;y<=76;y++)for(let x=16;x<=30;x++)if(gp(x,y)[3])assert.equal(data[(y*info.width+f*96+x)*4+3],255,`gull/${state} frame ${f}: extended tail clipped at ${x},${y}`);
 if(species==='dove'&&['fly','dragged'].includes(state))for(let f=0;f<a.frameCount;f++)for(let y=65;y<=84;y++)for(let x=13;x<=35;x++)if(dove[(y*96+x)*4+3])assert.equal(data[(y*info.width+f*96+x)*4+3],255,`dove/${state}: extended tail clipped`);
 if((species==='gull'&&['walk','run','fries_escape'].includes(state)||species==='dove'&&state==='walk'))for(let f=0;f<a.frameCount;f++){
  const opaque=(x,y)=>x>=0&&x<96&&y>=0&&y<96&&data[(y*info.width+f*96+x)*4+3]===255;
  const seen=new Set(),queue=[[48,60]];seen.add(60*96+48);
  while(queue.length){const [x,y]=queue.pop();for(let dy=-1;dy<=1;dy++)for(let dx=-1;dx<=1;dx++){const xx=x+dx,yy=y+dy,k=yy*96+xx;if(opaque(xx,yy)&&!seen.has(k)){seen.add(k);queue.push([xx,yy])}}}
  for(let y=species==='dove'?82:79;y<=85;y++)for(let x=25;x<70;x++)if(opaque(x,y))assert.ok(seen.has(y*96+x),`${species}/${state} frame ${f}: detached leg or foot at ${x},${y}`);
  assert.ok([...Array(96).keys()].some(x=>opaque(x,85)),`gull/${state} frame ${f}: no planted foot`);
 }
 if(state==='fly'){
  const original=species==='heron'?base:await sharp(path.join(root,'assets/birds',species+'.png')).ensureAlpha().raw().toBuffer();
  for(let f=0;f<a.frameCount;f++){
   for(let y=77;y<=(species==='gull'?78:species==='dove'?81:species==='heron'?80:79);y++)for(let x=20;x<70;x++)if(original[(y*96+x)*4+3])assert.equal(data[(y*info.width+f*96+x)*4+3],255,`${species} lower body missing: frame ${f}/${x}/${y}`);
   if(species==='heron')for(let x=41;x<=49;x++)assert.equal(data[(81*info.width+f*96+x)*4+3],255,'heron abdomen must extend below old crop');
  }
 }
 for(let f=0;f<a.frameCount;f++)for(let y=0;y<96;y++)for(let x=0;x<96;x++){const i=(y*info.width+f*96+x)*4,alpha=data[i+3];assert.ok(alpha===0||alpha===255);if(alpha){colors.add(data.subarray(i,i+3).toString('hex'));assert.ok(x>0&&x<95&&y>0&&y<95,`${species}/${state} edge`)}if(species==='heron'&&state.startsWith('neck_')&&y>=62)assert.ok(data.subarray(i,i+4).equals(base.subarray((y*96+x)*4,(y*96+x)*4+4)),state+' base')}
 assert.ok(colors.size<=18);sheets++;frames+=a.frameCount;
}console.log(`Validated actual PNG pixels: ${sheets} sheets, ${frames} frames, binary alpha, <=18 colors, clear edges, locked neck base; gull white plumage, eye catchlight, projecting bill and baseline.`)})().catch(e=>{console.error(e);process.exitCode=1});
