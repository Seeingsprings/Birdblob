import type {Engine} from '../core/engine';
import {SpriteRenderer,carriedPosition,drawEffect,drawGift,drawItem,effectPosition,isCarrying,orderedBirds} from '../animation/renderer';
import {layoutBubbles} from './bubbleLayout';
import {bubbleFont,drawBubble} from './renderer';

type Surface={canvas:HTMLCanvasElement;paint:string;place:string};
type Bounds={x:number;y:number;width:number;height:number};
const box=(x:number,y:number,width:number,height:number):Bounds=>({x:Math.floor(x),y:Math.floor(y),width,height});

/** The fullscreen input plane owns no bitmap. Each visible object owns only
 * the pixels it needs; sprites use their native 96×96 resolution at any DPI. */
export class DesktopScene{
  private surfaces=new Map<string,Surface>();
  private measure?:CanvasRenderingContext2D;
  private drop(id:string,s:Surface){
    s.canvas.width=s.canvas.height=0;s.canvas.remove();this.surfaces.delete(id);
  }
  clear(){
    for(const [id,s] of this.surfaces)this.drop(id,s);
    this.measure=undefined;
  }
  draw(host:HTMLElement,e:Engine,r:SpriteRenderer){
    r.drawCount++;
    const live=new Set<string>(),scale=e.scale,dpr=window.devicePixelRatio||1;
    let depth=0;
    const put=(id:string,b:Bounds,key:string,draw:(ctx:CanvasRenderingContext2D)=>void,pixelSprite=false,mirrored=false)=>{
      live.add(id);const z=++depth;
      let s=this.surfaces.get(id);
      if(!s){
        const canvas=document.createElement('canvas');
        canvas.className=pixelSprite?'desktop-sprite':'desktop-surface';
        s={canvas,paint:'',place:''};this.surfaces.set(id,s);
      }
      if(s.canvas.parentNode!==host)host.append(s.canvas);
      const place=[b.x,b.y,b.width,b.height,z,mirrored].join(':');
      if(s.place!==place){
        Object.assign(s.canvas.style,{left:b.x+'px',top:b.y+'px',width:b.width+'px',height:b.height+'px',zIndex:String(z),transform:mirrored?'scaleX(-1)':''});
        s.place=place;
      }
      const w=pixelSprite?96:Math.ceil(b.width*dpr),h=pixelSprite?96:Math.ceil(b.height*dpr);
      if(s.canvas.width!==w||s.canvas.height!==h){s.canvas.width=w;s.canvas.height=h;s.paint=''}
      if(s.paint===key)return;
      const ctx=s.canvas.getContext('2d')!;
      ctx.resetTransform();ctx.clearRect(0,0,w,h);ctx.imageSmoothingEnabled=false;
      if(!pixelSprite)ctx.setTransform(dpr,0,0,dpr,-b.x*dpr,-b.y*dpr);
      draw(ctx);s.paint=key;
    };
    const glint=Math.sin(e.time*4)>.4;
    const loose=(id:string,kind:string,x:number,y:number,size:number)=>{
      const b=box(x-40,y-52,80,56);
      put(id,b,[dpr,kind,glint,x-b.x,y-b.y].join(':'),ctx=>drawItem(ctx,kind,x,y,size,e.time));
    };
    for(const g of e.gifts){
      const b=box(g.x-40,g.y-56,80,56);
      put('gift:'+g.id,b,[dpr,g.kind,glint,g.x-b.x,g.y-b.y].join(':'),ctx=>drawGift(ctx,g,e.time));
    }
    for(const item of e.items)if(!e.birds.some(b=>isCarrying(b,item)))loose('item:'+item.id,item.kind,item.x,item.y-4,3);
    for(const bird of orderedBirds(e)){
      const def=r.definition(bird),left=bird.direction===1?def.anchor.x:96-def.anchor.x;
      const b=box(Math.round(bird.x)-left*scale,Math.round(bird.y)-def.anchor.y*scale,96*scale,96*scale);
      put('bird:'+bird.id,b,[def.file,r.frame(bird,def)].join(':'),ctx=>r.drawSprite(ctx,bird,0,0,def),true,bird.direction===-1);
      const item=e.items.find(i=>isCarrying(bird,i));
      if(item){const {x,y}=carriedPosition(bird,scale);loose('carried:'+bird.id,item.kind,x,y,2)}
    }
    for(const effect of e.effects){
      const {x,y}=effectPosition(effect,e.time),b=box(x-16,y-25,32,28);
      put('effect:'+effect.id,b,[dpr,e.time,x-b.x,y-b.y].join(':'),ctx=>drawEffect(ctx,effect,e.time));
    }
    if(e.settings.bubbles&&e.birds.some(b=>b.speech)){
      if(!this.measure){
        const scratch=document.createElement('canvas');scratch.width=scratch.height=1;this.measure=scratch.getContext('2d')!;
      }
      const size=e.settings.uiSize==='large'?18:16,measure=this.measure;
      bubbleFont(measure,size);
      for(const bubble of layoutBubbles(e.birds,e.width,e.height,scale,size,s=>measure.measureText(s).width)){
        const b=box(bubble.x-2,bubble.y-2,Math.ceil(bubble.width)+5,Math.ceil(bubble.height)+14);
        const tail=Math.max(bubble.x+20,Math.min(bubble.x+bubble.width-20,bubble.bird.x));
        put('bubble:'+bubble.bird.id,b,[dpr,size,bubble.width,bubble.height,bubble.x-b.x,bubble.y-b.y,tail-b.x,...bubble.lines].join('\n'),ctx=>{bubbleFont(ctx,size);drawBubble(ctx,bubble,size)});
      }
    }
    for(const [id,s] of this.surfaces)if(!live.has(id))this.drop(id,s);
  }
}
