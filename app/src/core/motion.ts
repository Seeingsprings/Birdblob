export type BirdCommand='walk'|'crouch'|'fly'|'hop'|'rest'|'neck'|'super_neck'|'call';
export interface Flight {startX:number;endX:number;ground:number;lift:number;startY:number;endY:number}
export const clamp=(v:number,a:number,b:number)=>Math.min(Math.max(v,a),Math.max(a,b));
export function flightPoint(f:Flight,t:number){const p=clamp(t,0,1),ease=p*p*(3-2*p),surfaceY=f.startY+(f.endY-f.startY)*ease,altitude=f.lift*Math.sin(Math.PI*p);return {x:f.startX+(f.endX-f.startX)*ease,y:surfaceY-altitude,surfaceY,altitude}}
export function flightPlan(x:number,target:number,width:number,ground:number,scale:number,startY=ground,endY=ground):Flight{
 const margin=Math.min(width/2,46*scale);return {startX:clamp(x,margin,width-margin),endX:clamp(target,margin,width-margin),ground,startY,endY,lift:Math.max(0,Math.min(110,Math.min(startY,endY)-85*scale-8))};
}
export function hopPoint(f:Flight,t:number){return flightPoint(f,clamp((t-.15)/.65,0,1))}
