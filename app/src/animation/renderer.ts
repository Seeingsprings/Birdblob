import type { Engine } from '../core/engine';
import type { AnimationDef, Bird, Manifest } from '../core/types';
import { treasures } from '../characters/config';

export type Rect={x:number;y:number;width:number;height:number};
const embeddedNode=document.getElementById('bird-offline-assets');
const embeddedAssets:Record<string,string>=embeddedNode?JSON.parse(embeddedNode.textContent||'{}'):{};
export const assetUrl=(file:string)=>{const clean=file.replace(/^\//,'');return embeddedAssets[clean]||new URL(clean,document.baseURI).href};
type Loaded={image:HTMLImageElement;masks:Rect[][]};
export class SpriteRenderer {
  manifest!:Manifest;private sheets=new Map<string,Loaded>();
  async load(){
    const res=await fetch(assetUrl('assets/game/manifest.json'));if(!res.ok)throw new Error('角色清单加载失败');this.manifest=await res.json();
    const defs=Object.values(this.manifest).flatMap(c=>Object.values(c.animations));
    await Promise.all([...new Map(defs.map(d=>[d.file,d])).values()].map(async(def)=>{
      const image=new Image();image.src=assetUrl(def.file);await image.decode();
      if(image.width!==def.frameWidth*def.frameCount||image.height!==def.frameHeight)throw new Error('素材帧尺寸不一致：'+def.file);
      const canvas=document.createElement('canvas');canvas.width=image.width;canvas.height=image.height;const ctx=canvas.getContext('2d',{willReadFrequently:true})!;ctx.drawImage(image,0,0);const data=ctx.getImageData(0,0,image.width,image.height).data;
      const masks:Rect[][]=[];for(let f=0;f<def.frameCount;f++){
        const mask:Rect[]=[];for(let y=0;y<96;y++){let start=-1;for(let x=0;x<=96;x++){
          const opaque=x<96&&data[(y*image.width+f*96+x)*4+3]>127;
          if(opaque&&start<0)start=x;if(!opaque&&start>=0){mask.push({x:start,y,width:x-start,height:1});start=-1}
        }}masks.push(mask);
      }this.sheets.set(def.file,{image,masks});
    }));return this.manifest;
  }
  definition(b:Bird){return this.manifest[b.species].animations[b.state]||this.manifest[b.species].animations.idle}
  frame(b:Bird,def=this.definition(b)){const frame=Math.floor(b.elapsed*def.fps);return def.loop?frame%def.frameCount:Math.min(def.frameCount-1,frame)}
  rects(b:Bird,scale:number):Rect[]{
    const def=this.definition(b),loaded=this.sheets.get(def.file);if(!loaded)return [];
    return loaded.masks[this.frame(b,def)].map(r=>({x:Math.round(b.x+(b.direction===1?r.x-def.anchor.x:def.anchor.x-r.x-r.width)*scale),y:Math.round(b.y+(r.y-def.anchor.y)*scale),width:r.width*scale,height:r.height*scale}));
  }
  hitGift(engine:Engine,x:number,y:number){return engine.gifts.find(g=>Math.abs(x-g.x)<22&&y>=g.y-38&&y<=g.y+6)}
  hit(engine:Engine,x:number,y:number){return [...engine.birds].reverse().find(b=>this.rects(b,engine.scale).some(r=>x>=r.x&&x<r.x+r.width&&y>=r.y&&y<r.y+r.height))}
  drawBird(ctx:CanvasRenderingContext2D,b:Bird,scale:number){
    const def=this.definition(b),loaded=this.sheets.get(def.file);if(!loaded)return;
    ctx.save();ctx.translate(Math.round(b.x),Math.round(b.y));ctx.scale(b.direction*scale,scale);ctx.imageSmoothingEnabled=false;
    ctx.drawImage(loaded.image,this.frame(b,def)*96,0,96,96,-def.anchor.x,-def.anchor.y,96,96);ctx.restore();
  }
  draw(canvas:HTMLCanvasElement,engine:Engine){
    const ratio=window.devicePixelRatio||1,w=Math.round(engine.width*ratio),h=Math.round(engine.height*ratio);if(canvas.width!==w||canvas.height!==h){canvas.width=w;canvas.height=h}
    const ctx=canvas.getContext('2d')!;ctx.setTransform(ratio,0,0,ratio,0,0);ctx.clearRect(0,0,engine.width,engine.height);ctx.imageSmoothingEnabled=false;
    engine.gifts.forEach(g=>{drawItem(ctx,g.kind,g.x,g.y-5,3,engine.time);pixel(ctx,spark,g.x,g.y-35,1,'#e4c76f')});
    engine.items.forEach(item=>{if(engine.birds.some(b=>b.targetItem===item.id&&['carry_item','showoff','pickup_item'].includes(b.state)))return;drawItem(ctx,item.kind,item.x,item.y-4,3,engine.time)});
    [...engine.birds].sort((a,b)=>a.y-b.y).forEach(b=>{
      this.drawBird(ctx,b,engine.scale);
      const item=engine.items.find(i=>i.id===b.targetItem);if(item&&['carry_item','showoff','pickup_item'].includes(b.state))drawItem(ctx,item.kind,b.x+b.direction*25*engine.scale,b.y-34*engine.scale,2,engine.time);
    });
    engine.effects.forEach(e=>{const remain=e.until-engine.time,offset=(1.5-remain)*20;ctx.globalAlpha=Math.min(1,remain*2);if(e.type==='heart')pixel(ctx,heart,e.x,e.y-offset,3,'#bb7f78');else pixel(ctx,spark,e.x,e.y-offset,3,'#e0ba62');ctx.globalAlpha=1});
  }
  photo(bird:Bird,card=false){
    const canvas=document.createElement('canvas');canvas.width=card?480:384;canvas.height=card?480:384;const ctx=canvas.getContext('2d')!;ctx.imageSmoothingEnabled=false;
    if(card){ctx.fillStyle='#f4eedf';ctx.fillRect(0,0,480,480);ctx.strokeStyle='#3f443b';ctx.lineWidth=4;ctx.strokeRect(18,18,444,444);ctx.fillStyle='#3f443b';ctx.font='16px monospace';ctx.fillText('BIRD.EXE  /  little moments',36,51);ctx.font='13px monospace';ctx.fillText(new Date().toLocaleDateString(),36,435)}
    this.drawBird(ctx,{...bird,x:card?240:192,y:card?388:344},4);return canvas;
  }
}
const heart=['0110110','1111111','1111111','0111110','0011100','0001000'];
const spark=['00100','00100','11111','00100','00100'];
export function pixel(ctx:CanvasRenderingContext2D,pattern:string[],x:number,y:number,scale:number,color:string){ctx.fillStyle=color;pattern.forEach((row,yy)=>[...row].forEach((v,xx)=>{if(v==='1')ctx.fillRect(Math.round(x+(xx-row.length/2)*scale),Math.round(y+(yy-pattern.length)*scale),scale,scale)}))}
const itemPatterns:Record<string,string[]>={coin:['0011100','0111110','1111111','1111111','1111111','0111110','0011100'],marble:['0011100','0111110','1111111','1111111','1111111','0111110','0011100'],cap:['0111110','1101011','1111111','1101011','0111110'],clip:['001110','010010','010010','010010','010110','010100','001000'],key:['01110000','11011000','11011111','01110011','00000010'],button:['0011100','0111110','1101011','1111111','1101011','0111110','0011100'],crystal:['001100','011110','111111','011110','001100','001100'],star:['001000','011100','111110','011100','010100'],nut:['001110','011111','111111','111111','011110','001100'],berry:['001000','000110','011110','111111','111111','011110'],bug:['0010100','0111110','1111111','0111110','1111111','0010100'],fish:['00110000','01111010','11111110','01111010','00110000'],shrimp:['0011110','0110001','1100010','0101100','0011000']};
export function drawItem(ctx:CanvasRenderingContext2D,kind:string,x:number,y:number,scale:number,time=0){
  const pattern=itemPatterns[kind]||itemPatterns.coin;const treasure=treasures.find(t=>t.id===kind);const color=treasure?.color||({berry:'#af646c',fish:'#8aadb4',shrimp:'#c78f80',bug:'#8a9f6f',nut:'#ba9268'} as Record<string,string>)[kind]||'#bc9e63';
  pixel(ctx,pattern,x,y,scale,'#444a42');pixel(ctx,pattern,x,y-scale,Math.max(1,scale-.5),color);
  ctx.fillStyle='#fff1cd';ctx.fillRect(Math.round(x-scale),Math.round(y-pattern.length*scale+scale),scale,scale);
  if(treasure&&Math.sin(time*4)>0.4)pixel(ctx,spark,x+14,y-16,1,'#e4c76f');
}
