// Deterministic pixel icon export. Does not change the game sprites.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
let sharp;try{sharp=require('sharp')}catch{sharp=require(path.join(process.env.BIRD_IMAGE_MODULES||'C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1123-915-0_26.1123.915.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules','sharp'))}
const root=path.resolve(__dirname,'..'),source=require('../assets/icon-source.json'),dest=path.join(root,'app/electron');
async function main(){
 const small=Buffer.alloc(16*16*4);source.small.forEach((row,y)=>{assert.equal(row.length,16);[...row].forEach((p,x)=>Buffer.from(source.palette[p],'hex').copy(small,(y*16+x)*4))});
 const {data,info}=await sharp(path.join(root,'assets/birds/night-heron-rest.png')).ensureAlpha().raw().toBuffer({resolveWithObject:true});
 let left=info.width,top=info.height,right=0,bottom=0;for(let y=0;y<info.height;y++)for(let x=0;x<info.width;x++)if(data[(y*info.width+x)*4+3]){left=Math.min(left,x);right=Math.max(right,x);top=Math.min(top,y);bottom=Math.max(bottom,y)}
 const width=right-left+1,height=bottom-top+1,frames=[];
 for(const size of [16,24,32,48,64,128,256]){
  let png;
  if(size<=48)png=await sharp(small,{raw:{width:16,height:16,channels:4}}).resize(size,size,{kernel:'nearest'}).png().toBuffer();
  else{
   const scale=Math.max(1,Math.floor((size-8)/Math.max(width,height))),w=width*scale,h=height*scale;
   const bird=await sharp(data,{raw:info}).extract({left,top,width,height}).resize(w,h,{kernel:'nearest'}).png().toBuffer();
   png=await sharp({create:{width:size,height:size,channels:4,background:'#00000000'}}).composite([{input:bird,left:Math.floor((size-w)/2),top:Math.floor((size-h)/2)}]).png().toBuffer();
  }
  const rgba=await sharp(png).ensureAlpha().raw().toBuffer();for(let i=3;i<rgba.length;i+=4)assert.ok(rgba[i]===0||rgba[i]===255,'binary transparency');
  frames.push({size,png});
 }
 const header=Buffer.alloc(6+16*frames.length);header.writeUInt16LE(1,2);header.writeUInt16LE(frames.length,4);let offset=header.length;
 frames.forEach(({size,png},i)=>{const p=6+i*16;header[p]=size===256?0:size;header[p+1]=header[p];header.writeUInt16LE(1,p+4);header.writeUInt16LE(32,p+6);header.writeUInt32LE(png.length,p+8);header.writeUInt32LE(offset,p+12);offset+=png.length});
 fs.writeFileSync(path.join(dest,'icon.ico'),Buffer.concat([header,...frames.map(f=>f.png)]));
 for(const [file,size]of [['icon.png',256],['tray.png',24],['tray@2x.png',48]])fs.writeFileSync(path.join(dest,file),frames.find(f=>f.size===size).png);
 console.log('Night-heron icons: 16/24/32/48/64/128/256; binary alpha; original game sprites unchanged.');
}
main().catch(e=>{console.error(e);process.exitCode=1});
