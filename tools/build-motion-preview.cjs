// Developer preview: existing Engine motion plus the compiled pixel atlases.
const fs=require('node:fs'),path=require('node:path');
const sharp=require('C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1123-915-0_26.1123.915.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules/sharp');
const {Engine}=require('../app/src/core/engine.ts'),{cleanSave}=require('../app/src/storage/store.ts');
const root=path.resolve(__dirname,'..'),manifest=require('../assets/game/manifest.json'),version=require('../app/package.json').version,species=process.argv[2]||'gull';
(async()=>{
 const sheets={};for(const [state,def]of Object.entries(manifest[species].animations)){const {data,info}=await sharp(path.join(root,def.file)).ensureAlpha().raw().toBuffer({resolveWithObject:true});sheets[state]={data,width:info.width,def}}
 const width=576,height=240,frames=60,scale=2,all=Buffer.alloc(width*height*4*frames),engines=['walk','hop','fly'].map(cmd=>{const e=new Engine(cleanSave({settings:{birds:[species],scale,activity:0,autoTreasure:false,muted:true}}),()=>.9);e.manifest=manifest;e.resize(900,650);e.command(e.birds[0].id,cmd);return e}),maxAltitude=[0,0,0],states=[new Set(),new Set(),new Set()];
 for(let f=0;f<frames;f++){
  const frameStart=f*width*height*4;for(let i=frameStart;i<frameStart+width*height*4;i+=4){all[i]=232;all[i+1]=230;all[i+2]=218;all[i+3]=255}
  for(let col=0;col<3;col++){const e=engines[col],b=e.birds[0],cmd=['walk','hop','fly'][col];if(f>0&&b.state==='idle'&&((cmd==='hop'&&f%18===0)||cmd==='walk'))e.command(b.id,cmd);e.tick(1/15);states[col].add(b.state);maxAltitude[col]=Math.max(maxAltitude[col],b.altitude);
   const sheet=sheets[b.state]||sheets.idle,def=sheet.def,n=Math.floor(b.elapsed*def.fps),index=def.loop?n%def.frameCount:Math.min(n,def.frameCount-1),anchorX=col*192+96,anchorY=Math.round(216-b.altitude);
   for(let y=0;y<96;y++)for(let x=0;x<96;x++){const p=(y*sheet.width+index*96+x)*4;if(!sheet.data[p+3])continue;for(let yy=0;yy<scale;yy++)for(let xx=0;xx<scale;xx++){const dx=anchorX+(x-48)*scale+xx,dy=anchorY+(y-86)*scale+yy;if(dx<0||dx>=width||dy<0||dy>=height)throw Error('Preview clipped');const q=frameStart+(dy*width+dx)*4;sheet.data.copy(all,q,p,p+4)}}
  }
 }
 const file=path.join(root,`output/art-review/${species}-${version}-motion.gif`);await sharp(all,{raw:{width,height:height*frames,channels:4,pageHeight:height}}).gif({loop:0,delay:67,colours:32,dither:0,effort:3}).toFile(file);
 const result={file,frames,maxAltitude,states:states.map(s=>[...s]),source:'Compiled pixel sprites driven by the actual Engine; no native window capture'};fs.writeFileSync(path.join(root,`output/art-review/${species}-${version}-motion-results.json`),JSON.stringify(result,null,2));console.log(result);
})().catch(e=>{console.error(e);process.exitCode=1});
