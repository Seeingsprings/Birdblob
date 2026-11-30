import {drawHabitat,drawBubbles} from '../scene/renderer';
import type { Engine } from '../core/engine';
import type { AnimationDef, Bird, Item, Manifest, Species } from '../core/types';
import {drawPixelItem,itemArt} from './items';
import {cooFrame} from '../core/coo';

export type Rect={x:number;y:number;width:number;height:number};
const embeddedNode=document.getElementById('bird-offline-assets');
const embeddedAssets:Record<string,string>=embeddedNode?JSON.parse(embeddedNode.textContent||'{}'):{};
export const assetUrl=(file:string)=>{const clean=file.replace(/^\//,'');return embeddedAssets[clean]||new URL(clean,document.baseURI).href};
type Loaded={image:HTMLImageElement;masks:Uint8Array[]};
export class SpriteRenderer {
  manifest!:Manifest;private sheets=new Map<string,Loaded>();private loading=new Map<Species,Promise<void>>();private manifestTask?:Promise<Manifest>;private controller=new AbortController();private disposed=false;
  private references=new Map<Species,{count:number;unusedAt:number}>();private rectCache=new Map<string,{key:string;rects:Rect[]}>();private revision=0;private releaseTimer?:ReturnType<typeof setTimeout>;drawCount=0;
  private ensureManifest(){
    if(this.disposed)return Promise.reject(new Error('Renderer disposed'));
    if(!this.manifestTask)this.manifestTask=(async()=>{const response=await fetch(assetUrl('assets/game/manifest.json'),{signal:this.controller.signal});if(!response.ok)throw Error('角色清单加载失败');return this.manifest=await response.json()})().catch(error=>{this.manifestTask=undefined;throw error});
    return this.manifestTask;
  }
  async load(species:Species[]=['crow','heron','gull','dove']){await this.ensureManifest();await Promise.all([...new Set(species)].map(s=>this.ensureSpecies(s)));return this.manifest}
  hasSpecies(species:Species){return !!this.manifest&&Object.values(this.manifest[species].animations).every(d=>this.sheets.has(d.file))}
  async ensureSpecies(species:Species):Promise<void>{
    await this.ensureManifest();if(this.disposed)throw Error('Renderer disposed');if(this.hasSpecies(species))return;const pending=this.loading.get(species);if(pending)return pending;
    const task=(async()=>{
      const defs=[...new Map(Object.values(this.manifest[species].animations).map(d=>[d.file,d])).values()];
      const loaded=await Promise.all(defs.map(async def=>{
        const image=new Image(),signal=this.controller.signal;
        await new Promise<void>((resolve,reject)=>{
          const cleanup=()=>{image.onload=null;image.onerror=null;signal.removeEventListener('abort',abort)};
          const abort=()=>{cleanup();image.src='';reject(Error('Asset load canceled'))};
          image.onload=()=>{cleanup();resolve()};image.onerror=()=>{cleanup();reject(Error('角色图片加载失败：'+def.file))};signal.addEventListener('abort',abort,{once:true});image.src=assetUrl(def.file);if(image.complete&&image.naturalWidth>0){cleanup();resolve()}
        });
        if(image.width!==def.frameWidth*def.frameCount||image.height!==def.frameHeight)throw Error('素材帧尺寸不一致：'+def.file);
        const canvas=document.createElement('canvas');canvas.width=image.width;canvas.height=image.height;const ctx=canvas.getContext('2d',{willReadFrequently:true})!;ctx.drawImage(image,0,0);const data=ctx.getImageData(0,0,image.width,image.height).data;
        const masks:Uint8Array[]=[];for(let f=0;f<def.frameCount;f++){
          const mask:number[]=[];for(let y=0;y<96;y++){let start=-1;for(let x=0;x<=96;x++){
            const opaque=x<96&&data[(y*image.width+f*96+x)*4+3]>127;
            if(opaque&&start<0)start=x;if(!opaque&&start>=0){mask.push(start,y,x-start);start=-1}
          }}masks.push(Uint8Array.from(mask));
        }
        canvas.width=canvas.height=0;return [def.file,{image,masks}] as const;
      }));
      if(this.disposed)throw Error('Renderer disposed');for(const [file,value]of loaded)this.sheets.set(file,value);
      if(!this.references.has(species))this.references.set(species,{count:0,unusedAt:performance.now()});this.revision++;
    })();this.loading.set(species,task);
    try{await task}finally{if(this.loading.get(species)===task)this.loading.delete(species);this.scheduleRelease()}
  }
  private scheduleRelease(now=performance.now()){
    clearTimeout(this.releaseTimer);this.releaseTimer=undefined;if(this.disposed)return;
    const due=[...this.references].filter(([species,ref])=>!ref.count&&!this.loading.has(species)).map(([,ref])=>ref.unusedAt+30000);
    if(due.length)this.releaseTimer=setTimeout(()=>this.collectUnused(),Math.max(1,Math.min(...due)-now));
  }
  syncReferences(species:Species[],now=performance.now()){
    const counts=new Map<Species,number>();for(const kind of species)counts.set(kind,(counts.get(kind)||0)+1);
    for(const kind of new Set([...this.references.keys(),...counts.keys()])){const count=counts.get(kind)||0,old=this.references.get(kind);this.references.set(kind,{count,unusedAt:count?now:old?.count?now:old?.unusedAt??now})}this.scheduleRelease(now);
  }
  collectUnused(now=performance.now()){
    for(const [species,ref]of this.references)if(!ref.count&&!this.loading.has(species)&&now-ref.unusedAt>=30000){for(const def of Object.values(this.manifest[species].animations))this.sheets.delete(def.file);this.references.delete(species);this.rectCache.clear();this.revision++}this.scheduleRelease(now);
  }
  forgetBirds(ids:string[]){for(const id of this.rectCache.keys())if(id!=='collection-preview'&&!ids.includes(id))this.rectCache.delete(id)}
  resourceStats(){return {sheets:this.sheets.size,pending:this.loading.size,maskBytes:[...this.sheets.values()].reduce((n,s)=>n+s.masks.reduce((v,m)=>v+m.byteLength,0),0),decodedPixelBytes:[...this.sheets.values()].reduce((n,s)=>n+s.image.width*s.image.height*4,0),species:[...this.references].map(([species,ref])=>({species,references:ref.count,loaded:this.hasSpecies(species)})),rectCaches:this.rectCache.size,draws:this.drawCount}}
  sceneKey(e:Engine){return [this.revision,e.width,e.height,window.devicePixelRatio,e.scale,e.settings.habitat,e.settings.background,e.settings.uiSize,e.settings.bubbles,e.birds.map(b=>[b.id,b.species,b.state,this.frame(b),Math.round(b.x),Math.round(b.y),b.direction,b.speech?.text,b.state.startsWith('neck_')?Math.floor(b.elapsed*30):0,b.targetItem].join(',')).join(';'),e.items.map(i=>[i.id,i.kind,Math.round(i.x),Math.round(i.y)].join(',')).join(';'),e.gifts.map(g=>[g.id,g.kind,g.x,g.y].join(',')).join(';'),e.effects.map(x=>[x.id,Math.round((x.until-e.time)*20)].join(',')).join(';'),e.items.length||e.gifts.length?Math.sin(e.time*4)>.4:0].join('|')}
  dispose(){this.disposed=true;clearTimeout(this.releaseTimer);this.controller.abort();this.sheets.clear();this.loading.clear();this.references.clear();this.rectCache.clear()}
  definition(b:Bird){return this.manifest[b.species].animations[b.state==='land'&&b.fall&&!b.fall.settled?'dragged':b.state]||this.manifest[b.species].animations.idle}
  frame(b:Bird,def=this.definition(b)){if(b.state==='coo'&&b.cooLength)return Math.min(def.frameCount-1,cooFrame(b.elapsed,b.cooLength));const frame=Math.floor(b.elapsed*def.fps);return def.loop?frame%def.frameCount:Math.min(def.frameCount-1,frame)}
  rects(b:Bird,scale:number):Rect[]{
    const def=this.definition(b),loaded=this.sheets.get(def.file);if(!loaded)return [];
    const frame=this.frame(b,def),key=[def.file,frame,scale,b.direction,Math.round(b.x),Math.round(b.y)].join(':'),cached=this.rectCache.get(b.id);if(cached?.key===key)return cached.rects;
    const mask=loaded.masks[frame],rects:Rect[]=[];for(let i=0;i<mask.length;i+=3){const x=mask[i],y=mask[i+1],width=mask[i+2];rects.push({x:Math.round(b.x+(b.direction===1?x-def.anchor.x:def.anchor.x-x-width)*scale),y:Math.round(b.y+(y-def.anchor.y)*scale),width:width*scale,height:scale})}this.rectCache.set(b.id,{key,rects});return rects;
  }
  hitGift(engine:Engine,x:number,y:number){return engine.gifts.find(g=>Math.abs(x-g.x)<22&&y>=g.y-38&&y<=g.y+6)}
  hit(engine:Engine,x:number,y:number){return [...engine.birds].sort((a,b)=>a.surfaceY-b.surfaceY).reverse().find(b=>this.rects(b,engine.scale).some(r=>x>=r.x&&x<r.x+r.width&&y>=r.y&&y<r.y+r.height))}
  drawSprite(ctx:CanvasRenderingContext2D,b:Bird,x:number,y:number,def=this.definition(b)){
    const loaded=this.sheets.get(def.file);
    if(loaded)ctx.drawImage(loaded.image,this.frame(b,def)*96,0,96,96,x,y,96,96);
  }
  drawBird(ctx:CanvasRenderingContext2D,b:Bird,scale:number){
    const def=this.definition(b);
    ctx.save();ctx.translate(Math.round(b.x),Math.round(b.y));ctx.scale(b.direction*scale,scale);ctx.imageSmoothingEnabled=false;
    this.drawSprite(ctx,b,-def.anchor.x,-def.anchor.y,def);ctx.restore();
  }
  draw(canvas:HTMLCanvasElement,engine:Engine){
    this.drawCount++;const ratio=window.devicePixelRatio||1,w=Math.round(engine.width*ratio),h=Math.round(engine.height*ratio);if(canvas.width!==w||canvas.height!==h){canvas.width=w;canvas.height=h}
    const ctx=canvas.getContext('2d')!;ctx.setTransform(ratio,0,0,ratio,0,0);ctx.clearRect(0,0,engine.width,engine.height);ctx.imageSmoothingEnabled=false;
    drawHabitat(ctx,engine);
    engine.gifts.forEach(g=>drawGift(ctx,g,engine.time));
    engine.items.forEach(item=>{if(!engine.birds.some(b=>isCarrying(b,item)))drawItem(ctx,item.kind,item.x,item.y-4,3,engine.time)});
    orderedBirds(engine).forEach(b=>{
      this.drawBird(ctx,b,engine.scale);
      const item=engine.items.find(i=>isCarrying(b,i));if(item){const {x,y}=carriedPosition(b,engine.scale);drawItem(ctx,item.kind,x,y,2,engine.time)}
    });
    engine.effects.forEach(e=>drawEffect(ctx,e,engine.time));
    if(engine.settings.bubbles)drawBubbles(ctx,engine);
  }
}
const heart=['0110110','1111111','1111111','0111110','0011100','0001000'];
const spark=['00100','00100','11111','00100','00100'];
export function orderedBirds(e:Engine){return [...e.birds].sort((a,b)=>a.surfaceY-b.surfaceY)}
export function isCarrying(b:Bird,item:Item){return b.targetItem===item.id&&(['carry_item','showoff','pickup_item','fries_pickup','fries_escape'].includes(b.state)||b.state==='eat'&&item.kind==='fries')}
export function carriedPosition(b:Bird,scale:number){return {x:b.x+b.direction*(b.species==='gull'?26:25)*scale,y:b.y-34*scale}}
export function drawGift(ctx:CanvasRenderingContext2D,g:Engine['gifts'][number],time:number){drawItem(ctx,g.kind,g.x,g.y-5,3,time);pixel(ctx,spark,g.x,g.y-35,1,'#e4c76f')}
export function effectPosition(e:Engine['effects'][number],time:number){return {x:e.x,y:e.y-(1.5-(e.until-time))*20}}
export function drawEffect(ctx:CanvasRenderingContext2D,e:Engine['effects'][number],time:number){
  const {x,y}=effectPosition(e,time);ctx.globalAlpha=Math.max(0,Math.min(1,(e.until-time)*2));
  if(e.type==='heart')pixel(ctx,heart,x,y,3,'#bb7f78');else if(e.type==='note')pixel(ctx,['0010','0011','0010','1110','1100'],x,y,2,'#8b817c');else pixel(ctx,spark,x,y,3,'#e0ba62');ctx.globalAlpha=1;
}
export function pixel(ctx:CanvasRenderingContext2D,pattern:string[],x:number,y:number,scale:number,color:string){ctx.fillStyle=color;pattern.forEach((row,yy)=>[...row].forEach((v,xx)=>{if(v==='1')ctx.fillRect(Math.round(x+(xx-row.length/2)*scale),Math.round(y+(yy-pattern.length)*scale),scale,scale)}))}
const foodPatterns:Record<string,string[]>={nut:['001110','011111','111111','111111','011110','001100'],berry:['001000','000110','011110','111111','111111','011110'],bug:['0010100','0111110','1111111','0111110','1111111','0010100'],fish:['00110000','01111010','11111110','01111010','00110000'],shrimp:['0011110','0110001','1100010','0101100','0011000']};
export function drawItem(ctx:CanvasRenderingContext2D,kind:string,x:number,y:number,scale:number,time=0){
  if(!drawPixelItem(ctx,kind,x,y,scale)){
    const pattern=foodPatterns[kind]||foodPatterns.nut,color=({berry:'#af646c',fish:'#8aadb4',shrimp:'#c78f80',bug:'#8a9f6f',nut:'#ba9268'} as Record<string,string>)[kind]||'#bc9e63';
    pixel(ctx,pattern,x,y,scale,'#444a42');pixel(ctx,pattern,x,y-scale,Math.max(1,scale-.5),color);
    ctx.fillStyle='#fff1cd';ctx.fillRect(Math.round(x-scale),Math.round(y-pattern.length*scale+scale),scale,scale);
  }
  if(itemArt[kind]&&!['fries','grain'].includes(kind)&&Math.sin(time*4)>.4)pixel(ctx,spark,x+14,y-16,1,'#e4c76f');
}
