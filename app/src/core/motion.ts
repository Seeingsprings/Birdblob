export type BirdCommand='walk'|'crouch'|'fly'|'rest'|'neck'|'super_neck';
export interface Flight {startX:number;endX:number;ground:number;lift:number}
export const clamp=(v:number,a:number,b:number)=>Math.min(Math.max(v,a),Math.max(a,b));
export function flightPoint(f:Flight,t:number){const p=clamp(t,0,1),ease=p*p*(3-2*p);return {x:f.startX+(f.endX-f.startX)*ease,y:f.ground-f.lift*Math.sin(Math.PI*p)}}
export function flightPlan(x:number,target:number,width:number,ground:number,scale:number):Flight{
 const margin=Math.min(width/2,46*scale);return {startX:clamp(x,margin,width-margin),endX:clamp(target,margin,width-margin),ground,lift:Math.max(0,Math.min(110,ground-80*scale-8))};
}
