import type {Engine} from '../core/engine';import type {SpriteRenderer,Rect} from '../animation/renderer';
export interface FrozenScene {plain:HTMLCanvasElement;bubbles:HTMLCanvasElement;width:number;height:number;ratio:number;dispose?:()=>void}
export function selectionRect(x1:number,y1:number,x2:number,y2:number,width:number,height:number):Rect{
 const x=Math.max(0,Math.min(width,Math.min(x1,x2))),y=Math.max(0,Math.min(height,Math.min(y1,y2)));
 return {x,y,width:Math.max(0,Math.min(width,Math.max(x1,x2))-x),height:Math.max(0,Math.min(height,Math.max(y1,y2))-y)};
}
export function freezeScene(renderer:SpriteRenderer,e:Engine):FrozenScene{
 // Freeze scene data immediately, but rasterize only the layer the user needs.
 let frozen:Engine|undefined={birds:structuredClone(e.birds),items:structuredClone(e.items),gifts:structuredClone(e.gifts),effects:structuredClone(e.effects),settings:structuredClone(e.settings),time:e.time,width:e.width,height:e.height,scale:e.scale,ground:e.ground} as unknown as Engine;
 const layers:Partial<Record<'plain'|'bubbles',HTMLCanvasElement>>={},width=e.width,height=e.height,ratio=Math.round(e.width*(window.devicePixelRatio||1))/e.width;
 const layer=(kind:'plain'|'bubbles')=>{if(!frozen)throw Error('Capture released');if(!layers[kind]){const c=document.createElement('canvas');renderer.draw(c,frozen,{bubbles:kind==='bubbles'});layers[kind]=c}return layers[kind]!};
 return {get plain(){return layer('plain')},get bubbles(){return layer('bubbles')},width,height,ratio,dispose(){for(const c of Object.values(layers))c.width=c.height=0;delete layers.plain;delete layers.bubbles;frozen=undefined}};
}
export function cropScene(scene:FrozenScene,rect:Rect,bubbles:boolean){
 const r=selectionRect(rect.x,rect.y,rect.x+rect.width,rect.y+rect.height,scene.width,scene.height),ratio=scene.ratio;
 if(r.width<2||r.height<2)throw Error('Select at least 2 × 2 pixels');
 const x=Math.floor(r.x*ratio),y=Math.floor(r.y*ratio),w=Math.ceil((r.x+r.width)*ratio)-x,h=Math.ceil((r.y+r.height)*ratio)-y;
 if(w*h>32000000)throw Error('Selection too large. Please select a smaller area.');
 const canvas=document.createElement('canvas');canvas.width=w;canvas.height=h;const ctx=canvas.getContext('2d')!;ctx.imageSmoothingEnabled=false;ctx.drawImage(bubbles?scene.bubbles:scene.plain,x,y,w,h,0,0,w,h);return canvas;
}
