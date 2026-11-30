import type {Engine} from '../core/engine';import {habitatPalettes} from './config';import {layoutBubbles,type BubbleLayout} from './bubbleLayout';
export function drawHabitat(ctx:CanvasRenderingContext2D,e:Engine){
 const {width:w,height:h}=e,kind=e.settings.habitat;
 const simple=e.settings.background==='sand'?['#e4d8c3','#ddccb1','#96785c','#d3c4a6','#8a826c']:e.settings.background==='night'?['#7d8990','#929b97','#69777a','#778585','#667877']:['#dce3d4','#c6cfb7','#99a48b','#cfd6c0','#839173'];
 const p=kind==='simple'?simple:habitatPalettes[kind];ctx.fillStyle=p[0];ctx.fillRect(0,0,w,h);
 const rect=(x:number,y:number,rw:number,rh:number,c:string)=>{ctx.fillStyle=c;ctx.fillRect(Math.round(x/4)*4,Math.round(y/4)*4,Math.round(rw/4)*4,Math.round(rh/4)*4)};
 if(kind==='wetland'){
  rect(0,h*.54,w,h*.46,p[1]);rect(0,h*.54,w,8,p[2]);
  for(let i=0;i<24;i++){const x=(i*137+31)%w,y=h*.6+(i*29)%Math.max(20,h*.3);rect(x,y,20+(i%4)*8,4,p[0])}
  for(const x of [20,40,w-64,w-36]){rect(x,h*.44,4,h*.5,p[4]);rect(x-4,h*.42,12,24,p[2]);rect(x+4,h*.7,12,4,p[4])}
 }else if(kind==='woodland'){
  for(let i=0;i<9;i++){const x=i*w/8-24;rect(x+24,0,12,h*.77,p[4]);rect(x,h*.03,72,72,p[2]);rect(x-20,h*.18,112,52,p[1])}
  rect(0,h*.68,w,h*.32,p[3]);for(let i=0;i<20;i++)rect((i*83)%w,h*.76+(i*13)%Math.max(16,h*.16),12,4,p[2]);
 }else{for(let y=8;y<h-28;y+=16)for(let x=8;x<w;x+=16)rect(x,y,4,4,'#cbd5c2')}
 rect(0,e.ground,w,28,p[3]);rect(0,e.ground,w,4,p[2]);
}
export function bubbleFont(ctx:CanvasRenderingContext2D,size:number){
 ctx.font=size+'px "Microsoft YaHei", "PingFang SC", sans-serif';ctx.textBaseline='top';
}
export function drawBubbles(ctx:CanvasRenderingContext2D,e:Engine){
 const size=e.settings.uiSize==='large'?18:16;bubbleFont(ctx,size);
 for(const b of layoutBubbles(e.birds,e.width,e.height,e.scale,size,s=>ctx.measureText(s).width))drawBubble(ctx,b,size);
}
export function drawBubble(ctx:CanvasRenderingContext2D,b:BubbleLayout,size:number){
  // UI curves are deliberately smooth; character raster pixels remain untouched.
  ctx.beginPath();ctx.roundRect(b.x+1,b.y+1,b.width-2,b.height-2,Math.min(15,b.height/3));
  ctx.fillStyle='#fff8e7';ctx.fill();ctx.strokeStyle='#41483e';ctx.lineWidth=2;ctx.stroke();
  const tail=Math.max(b.x+20,Math.min(b.x+b.width-20,b.bird.x)),bottom=b.y+b.height-1;
  ctx.beginPath();ctx.moveTo(tail-7,bottom-1);ctx.quadraticCurveTo(tail-5,bottom+4,tail+1,bottom+9);ctx.quadraticCurveTo(tail+5,bottom+5,tail+7,bottom-1);
  ctx.fill();ctx.stroke();ctx.fillRect(tail-6,bottom-3,12,4);
  ctx.fillStyle='#464b3f';b.lines.forEach((line,i)=>ctx.fillText(line,b.x+(b.width-ctx.measureText(line).width)/2,b.y+10+i*size*1.6));
}
