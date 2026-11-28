/* Normalize approved image_gen artwork into the existing game's pixel scale.
 * Compare opaque area as well as canvas dimensions: a 96px frame alone does
 * not make two birds equally sized. Never rescale or recolor the old birds.
 */
const fs=require('node:fs'),path=require('node:path');
let sharp;try{sharp=require('sharp')}catch{sharp=require(path.join(process.env.BIRD_IMAGE_MODULES||'C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1123-915-0_26.1123.915.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules','sharp'))}
const root=path.resolve(__dirname,'../assets/birds');
const palettes={
 gull:['16151f','292d3e','41485b','667186','8994a6','a8b0bc','c5cbd0','dce0e1','edf0ee','fafbf5','8d713a','a88a46','b29353','d0b46a','e3bc62','f1d187'],
 dove:['16151f','302f36','4c4b52','65616a','80777a','9c9294','b5adb1','d0cbd0','eee9e5','fff8eb','756c68','92817a','b49a94','c9afaa','86676d','a06e79']
};
const rgb=s=>[0,2,4].map(i=>parseInt(s.slice(i,i+2),16));
// The gull has a white head/chest, longer oval body and distinct black/white tail.
// Keep all birds at the same occupied scale rather than stretching anatomy.
const specs={gull:{source:'gull-long-tail-reference-v1.png',facing:'right',areaFactor:.9,heightLimit:50,widthLimit:62,sampleOffset:[0,-.25]},dove:{source:'dove-long-tail-reference-v1.png',facing:'right',areaFactor:1,heightLimit:52,widthLimit:68,sampleOffset:[-.25,-.25]}};
function inspect(data,width,height){
 let left=width,right=-1,top=height,bottom=-1,opaque=0,partialAlpha=0;const used=new Set();
 for(let y=0;y<height;y++)for(let x=0;x<width;x++){
  const i=(y*width+x)*4,a=data[i+3];if(a&&a!==255)partialAlpha++;
  if(a<128)continue;opaque++;left=Math.min(left,x);right=Math.max(right,x);top=Math.min(top,y);bottom=Math.max(bottom,y);used.add(data.subarray(i,i+3).toString('hex'));
 }
 if(!opaque)throw Error('Empty bird source');
 return {left,right,top,bottom,width:right-left+1,height:bottom-top+1,opaque,partialAlpha,colors:used.size};
}
(async()=>{
 const reports=[],originals=[];
 for(const name of ['crow','night-heron-rest']){
  const data=await sharp(path.join(root,name+'.png')).ensureAlpha().raw().toBuffer();
  originals.push({name,data,metrics:inspect(data,96,96)});
 }
 const targetArea=originals.reduce((sum,b)=>sum+b.metrics.opaque,0)/originals.length;
 const maxHeight=Math.max(...originals.map(b=>b.metrics.height)),maxWidth=Math.max(...originals.map(b=>b.metrics.width));
 const rendered=[];
 for(const kind of ['gull','dove']){
  const {data,info}=await sharp(path.join(root,'source',specs[kind].source)).ensureAlpha().raw().toBuffer({resolveWithObject:true});
  const source=inspect(data,info.width,info.height);
  const occupiedTarget=targetArea*specs[kind].areaFactor,heightLimit=Math.min(maxHeight,specs[kind].heightLimit),widthLimit=specs[kind].widthLimit;
  // A longer tail needs a wider box, while occupied area keeps the gull at the
  // same desktop-pet scale. Do not squeeze the elongated body back into a square.
  const scale=Math.min(Math.sqrt(occupiedTarget/source.opaque),widthLimit/source.width,heightLimit/source.height),cx=(source.left+source.right)/2,colors=palettes[kind].map(rgb);let out=Buffer.alloc(96*96*4);
  for(let y=0;y<96;y++)for(let x=0;x<96;x++){
   // Canonical game sprites face right; original sources and prior previews
   // remain preserved. Mirroring here does not distort the approved anatomy.
   const [sampleX,sampleY]=specs[kind].sampleOffset;
   const sx=Math.round(cx+((specs[kind].facing==='left'?47.5-x:x-47.5)+sampleX)/scale),sy=Math.round(source.bottom+(y-85+sampleY)/scale);if(sx<0||sx>=info.width||sy<0||sy>=info.height)continue;
   const i=(sy*info.width+sx)*4;if(data[i+3]<128)continue;
   let chosen=colors[0],distance=Infinity;for(const c of colors){const d=c.reduce((n,v,k)=>n+(v-data[i+k])**2,0);if(d<distance){distance=d;chosen=c}}
   const dest=(y*96+x)*4;out[dest]=chosen[0];out[dest+1]=chosen[1];out[dest+2]=chosen[2];out[dest+3]=255;
  }
  // A narrow toe at the source's last opaque row can fall between nearest
  // samples. Align the actual exported feet, not just the source bounds.
  const sampled=inspect(out,96,96),offset=85-sampled.bottom;
  if(offset>0){const aligned=Buffer.alloc(out.length);out.copy(aligned,offset*96*4,0,(96-offset)*96*4);out=aligned}
  const metrics=inspect(out,96,96);
  if(metrics.bottom!==85||metrics.partialAlpha||metrics.colors<12||metrics.colors>18||metrics.height>heightLimit||metrics.width>widthLimit)throw Error(`${kind}: ${JSON.stringify(metrics)}`);
  if(Math.abs(metrics.opaque/occupiedTarget-1)>.08)throw Error(`${kind}: occupied area does not match its size specification: ${JSON.stringify({metrics,occupiedTarget,source})}`);
  await sharp(out,{raw:{width:96,height:96,channels:4}}).png().toFile(path.join(root,kind+'.png'));
  await sharp(out,{raw:{width:96,height:96,channels:4}}).resize(768,768,{kernel:'nearest'}).png().toFile(path.join(root,kind+'@8x.png'));
  reports.push({species:kind,source:specs[kind].source,frame:[96,96],...metrics,baseline:85,anchor:[48,86],alpha:[0,255],facing:'right',occupiedTarget,areaRatio:metrics.opaque/targetArea,targetRatio:metrics.opaque/occupiedTarget});
  rendered.push({name:kind,data:out});
 }
 fs.writeFileSync(path.join(root,'new-bird-validation.json'),JSON.stringify({date:'2026-11-28',reference:originals.map(b=>({name:b.name,...b.metrics})),targetArea,maxHeight,maxWidth,sprites:reports},null,2)+'\n');
 const old=JSON.parse(fs.readFileSync(path.join(root,'palettes.json')));fs.writeFileSync(path.join(root,'palettes.json'),JSON.stringify({...old,...palettes},null,2)+'\n');
 const birds=[...originals,...rendered],pixels=Buffer.alloc(96*4*96*4);
 birds.forEach((b,column)=>{for(let y=0;y<96;y++)b.data.copy(pixels,(y*384+column*96)*4,y*96*4,(y+1)*96*4)});
 const review=path.resolve(root,'../../output/art-review');fs.mkdirSync(review,{recursive:true});
 await sharp(pixels,{raw:{width:384,height:96,channels:4}}).png().toFile(path.join(review,'four-birds-scale.png'));
 await sharp(pixels,{raw:{width:384,height:96,channels:4}}).resize(1536,384,{kernel:'nearest'}).png().toFile(path.join(review,'four-birds-scale@4x.png'));
 await sharp(pixels,{raw:{width:384,height:96,channels:4}}).flatten({background:'#e8e6da'}).resize(1536,384,{kernel:'nearest'}).png().toFile(path.join(review,'four-birds-scale-background.png'));
 console.log(reports);
})().catch(e=>{console.error(e);process.exitCode=1});
