/* Normalize approved image_gen artwork into the existing game's pixel scale.
 * Compare opaque area as well as canvas dimensions: a 96px frame alone does
 * not make two birds equally sized. Never rescale or recolor the old birds.
 */
const fs=require('node:fs'),path=require('node:path');
const sharp=require('./image-module.cjs')();
const root=path.resolve(__dirname,'../assets/birds');
const review=path.resolve(__dirname,'../output/art-review');
const palettes={
 gull:['16151f','292d3e','41485b','667186','8994a6','a8b0bc','c5cbd0','dce0e1','edf0ee','fafbf5','8d713a','a88a46','b29353','d0b46a','e3bc62','f1d187'],
 dove:['16151f','302f36','4c4b52','65616a','80777a','9c9294','b5adb1','d0cbd0','eee9e5','fff8eb','756c68','92817a','b49a94','c9afaa','86676d','a06e79']
};
const rgb=s=>[0,2,4].map(i=>parseInt(s.slice(i,i+2),16));
// The gull has a white head/chest, longer oval body and distinct black/white tail.
// Keep all birds at the same occupied scale rather than stretching anatomy.
const specs={gull:{source:'gull-smug-v1.png',clearPaper:true,facing:'right',areaFactor:.9,heightLimit:50,widthLimit:68,sampleOffset:[0,-.25]},dove:{source:'dove-blank-stare-v1.png',facing:'right',areaFactor:1,heightLimit:54,widthLimit:68,sampleOffset:[-.25,-.25]}};
// Hand-drawn planes on the 96px frame, back to front. Reuse the approved
// outline, but do not sample individual feather colors from the source.
const pixelArt={
 gull:{
  base:9,
  planes:[
   [7,[[42,39],[53,40],[56,43],[53,48],[55,52],[61,54],[62,60],[43,59]]],
   [7,[[25,68],[49,70],[60,70],[67,65],[72,60],[76,66],[71,76],[50,80],[30,78]]],
   [8,[[48,41],[54,39],[59,40],[60,42],[56,43],[55,45],[52,46],[51,49],[53,52],[56,54],[58,54],[59,56],[56,57],[52,55],[48,52],[47,48]]],
   [8,[[34,71],[52,73],[59,72],[64,69],[68,65],[70,61],[73,61],[72,65],[69,70],[63,74],[58,75],[51,76],[42,76],[37,74]]],
   [6,[[33,76],[41,77],[49,78],[54,78],[59,77],[63,75],[65,75],[63,78],[59,80],[46,81],[37,79]]],
   [1,[[15,66],[30,63],[44,65],[49,69],[39,72],[30,73],[25,72],[16,72]]],
   [9,[[19,67],[23,66],[24,68],[22,70],[19,70]]],
   [9,[[26,68],[30,67],[31,69],[29,72],[25,72]]],
   [6,[[24,73],[31,72],[37,72],[34,74],[28,75],[23,75]]],
   [3,[[28,66],[35,61],[46,55],[53,55],[59,57],[64,60],[64,63],[61,66],[54,69],[45,72],[35,72],[28,69]]],
   [2,[[27,66],[31,65],[34,68],[40,69],[46,69],[54,67],[56,67],[54,69],[49,71],[44,72],[34,73],[29,71]]],
   [5,[[31,65],[39,60],[47,56],[54,56],[61,58],[64,61],[61,64],[55,65],[48,68],[38,69],[32,68]]],
   // Stagger the ends of the coverts so the shading follows the feather rows.
   [4,[[32,65],[37,63],[42,63],[45,62],[48,62],[51,60],[55,60],[58,59],[61,59],[63,61],[60,64],[55,66],[51,66],[49,68],[44,68],[40,70],[35,70],[32,68]]],
   [5,[[36,66],[41,64],[45,64],[48,62],[52,62],[54,61],[57,61],[56,63],[51,65],[48,65],[44,67],[39,67],[37,68]]],
   [6,[[39,61],[46,57],[51,56],[56,57],[54,58],[49,58],[46,60],[42,61],[40,63],[36,64]]],
   [4,[[32,69],[37,70],[42,70],[40,71],[35,71],[33,70]]]
  ],
  eye:{x:62,y:48,rows:['0000002','9a90019','99b1109']}
 },
 dove:{
  base:12,
  planes:[
   [6,[[43,34],[76,34],[78,44],[75,48],[72,49],[68,49],[64,47],[60,47],[56,47],[52,49],[47,50]]],
   [7,[[53,41],[58,38],[64,37],[66,38],[63,41],[60,41],[56,44],[53,44]]],
   [5,[[51,43],[55,43],[56,45],[59,46],[63,46],[67,49],[64,50],[61,48],[57,48],[53,47],[51,46]]],
   [11,[[36,70],[55,74],[64,72],[69,70],[73,66],[76,64],[76,77],[65,82],[44,82],[36,78]]],
   [13,[[66,48],[71,49],[70,52],[68,53],[70,57],[72,57],[72,60],[71,63],[72,65],[70,68],[67,69],[64,72],[60,74],[56,74],[60,71],[64,69],[66,65],[67,61],[65,57],[63,53]]],
   [10,[[43,77],[51,79],[57,79],[62,78],[66,76],[68,76],[68,79],[63,82],[48,82],[44,81]]],
   [2,[[13,78],[21,74],[33,69],[47,70],[49,74],[43,77],[29,79],[23,82],[13,82]]],
   [3,[[18,77],[31,72],[44,71],[41,75],[30,77],[21,80],[16,81]]],
   [10,[[20,77],[30,74],[40,73],[36,75],[27,77],[22,79],[18,79]]],
   [3,[[25,72],[35,64],[41,59],[49,55],[56,56],[61,58],[65,62],[64,66],[60,70],[54,74],[43,76],[34,76],[27,75]]],
   [4,[[28,72],[36,65],[44,59],[51,56],[58,57],[63,60],[64,63],[61,67],[55,71],[48,72],[44,74],[37,74],[32,75]]],
   [5,[[33,70],[38,65],[43,59],[49,56],[55,56],[60,58],[63,61],[60,64],[56,65],[53,64],[50,67],[46,67],[44,66],[41,69],[37,69]]],
   [6,[[42,62],[46,58],[51,56],[56,57],[59,58],[58,60],[54,60],[52,59],[49,61],[46,61],[44,63]]],
   [5,[[34,71],[40,70],[44,70],[49,68],[53,68],[58,66],[57,68],[53,70],[48,70],[44,72],[40,71],[37,73],[34,73]]],
   [1,[[49,51],[52,47],[56,49],[59,50],[64,52],[67,55],[68,57],[66,60],[64,59],[60,57],[57,56],[54,55],[50,55],[48,53]]]
  ],
  pearls:[[54,49],[56,50],[58,51],[61,52],[53,51],[55,52],[57,53],[59,54],[62,54],[64,55],[65,57],[52,53],[55,54]],
  eye:{x:67,y:44,rows:['.000.','09001','00001','.111.']}
 }
};
function contains(points,x,y){
 let hit=false;
 for(let i=0,j=points.length-1;i<points.length;j=i++){
  const [ax,ay]=points[i],[bx,by]=points[j];
  if((ay>y)!==(by>y)&&x<(bx-ax)*(y-ay)/(by-ay)+ax)hit=!hit;
 }
 return hit;
}
function retouchPixels(out,kind){
 const {base,planes,pearls=[],eye}=pixelArt[kind],colors=palettes[kind].map(s=>Buffer.from(s+'ff','hex'));
 const index=(x,y)=>(y*96+x)*4,original=Buffer.from(out);
 const opaque=(x,y)=>x>=0&&x<96&&y>=0&&y<96&&original[index(x,y)+3]===255;
 const cardinal=[[-1,0],[1,0],[0,-1],[0,1]];
 for(let y=0;y<96;y++)for(let x=0;x<96;x++){
  if(!opaque(x,y))continue;
  const i=index(x,y),source=colors.findIndex(c=>c.equals(original.subarray(i,i+4)));
  let fill=base;
  for(const [tone,shape] of planes)if(contains(shape,x+.5,y+.5))fill=tone;
  if(cardinal.some(([dx,dy])=>!opaque(x+dx,y+dy)))fill=1;
  // Keep the anatomy in the source's bill and toes; collapse the source
  // shades into solid accent colors without recoloring nearby feathers.
  if(kind==='gull'&&(x>=69&&y>=49&&y<=55||y>=79)&&source>=10)fill=source<13?10:y>=79?13:14;
  if(kind==='dove'){
   if(x>=72&&y>=45&&y<=52&&source<=3)fill=source<=1?1:2;
   if(y>=81&&source>=14)fill=15;
  }
  colors[fill].copy(out,i);
 }
 for(const [x,y] of pearls){const i=index(x,y);if(opaque(x,y)&&colors[1].equals(out.subarray(i,i+4)))colors[9].copy(out,i);}
 // A one-pixel glint gives the compact, upright dove eye a clear focal point.
 // The gull keeps its long upper lid and small ochre iris.
 eye.rows.forEach((row,dy)=>[...row].forEach((p,dx)=>{
  if(p==='.')return;
  const i=index(eye.x+dx,eye.y+dy);
  if(out[i+3]!==255)throw Error(kind+': eye patch left the face');
  colors[parseInt(p,16)].copy(out,i);
 }));
}
// Remove only the exterior paper field of the approved gull preview. The
// white plumage enclosed by the charcoal outline must stay opaque.
function clearPaper(data,w,h){
 const queue=new Int32Array(w*h);let first=0,last=0;
 const visit=i=>{const p=i*4;if(data[p+3]&&Math.min(data[p],data[p+1],data[p+2])>=224&&Math.max(data[p],data[p+1],data[p+2])-Math.min(data[p],data[p+1],data[p+2])<24){data[p+3]=0;queue[last++]=i}};
 for(let x=0;x<w;x++){visit(x);visit((h-1)*w+x)}
 for(let y=0;y<h;y++){visit(y*w);visit(y*w+w-1)}
 while(first<last){const i=queue[first++],x=i%w;if(x>0)visit(i-1);if(x<w-1)visit(i+1);if(i>=w)visit(i-w);if(i<(h-1)*w)visit(i+w)}
}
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
 fs.mkdirSync(review,{recursive:true});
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
  if(specs[kind].clearPaper)clearPaper(data,info.width,info.height);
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
  retouchPixels(out,kind);
  const metrics=inspect(out,96,96);
  if(metrics.bottom!==85||metrics.partialAlpha||metrics.colors>16||metrics.height>heightLimit||metrics.width>widthLimit)throw Error(`${kind}: ${JSON.stringify(metrics)}`);
  if(Math.abs(metrics.opaque/occupiedTarget-1)>.08)throw Error(`${kind}: occupied area does not match its size specification: ${JSON.stringify({metrics,occupiedTarget,source})}`);
  await sharp(out,{raw:{width:96,height:96,channels:4}}).png().toFile(path.join(root,kind+'.png'));
  await sharp(out,{raw:{width:96,height:96,channels:4}}).resize(768,768,{kernel:'nearest'}).png().toFile(path.join(review,kind+'@8x.png'));
  reports.push({species:kind,source:specs[kind].source,frame:[96,96],...metrics,baseline:85,anchor:[48,86],alpha:[0,255],facing:'right',occupiedTarget,areaRatio:metrics.opaque/targetArea,targetRatio:metrics.opaque/occupiedTarget});
  rendered.push({name:kind,data:out});
 }
 fs.writeFileSync(path.join(root,'new-bird-validation.json'),JSON.stringify({reference:originals.map(b=>({name:b.name,...b.metrics})),targetArea,maxHeight,maxWidth,sprites:reports},null,2)+'\n');
 const old=JSON.parse(fs.readFileSync(path.join(root,'palettes.json')));fs.writeFileSync(path.join(root,'palettes.json'),JSON.stringify({...old,...palettes},null,2)+'\n');
 const birds=[...originals,...rendered],pixels=Buffer.alloc(96*4*96*4);
 birds.forEach((b,column)=>{for(let y=0;y<96;y++)b.data.copy(pixels,(y*384+column*96)*4,y*96*4,(y+1)*96*4)});
 await sharp(pixels,{raw:{width:384,height:96,channels:4}}).png().toFile(path.join(review,'four-birds-scale.png'));
 await sharp(pixels,{raw:{width:384,height:96,channels:4}}).resize(1536,384,{kernel:'nearest'}).png().toFile(path.join(review,'four-birds-scale@4x.png'));
 await sharp(pixels,{raw:{width:384,height:96,channels:4}}).flatten({background:'#e8e6da'}).resize(1536,384,{kernel:'nearest'}).png().toFile(path.join(review,'four-birds-scale-background.png'));
 console.log(reports);
})().catch(e=>{console.error(e);process.exitCode=1});
