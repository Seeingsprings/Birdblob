import type {Bird,Point,RoamingMode} from './types';import {clamp} from './motion';
export interface RoamingSpace {width:number;ground:number;scale:number}
export const birdMargin=34;
export function fitPoint(p:Point,s:RoamingSpace,mode:RoamingMode):Point{
 const margin=birdMargin*s.scale,minY=Math.min(s.ground,85*s.scale+8);
 return {x:clamp(p.x,margin,s.width-margin),y:mode==='bottom'?s.ground:clamp(p.y,minY,s.ground)};
}
export function roamingPoint(b:Bird,s:RoamingSpace,random:()=>number,wide=false):Point{
 const center={x:b.anchor.x*s.width,y:b.anchor.y*s.ground};
 if(b.roaming==='bottom')return fitPoint({x:b.x+(random()*2-1)*180,y:s.ground},s,b.roaming);
 if(b.roaming==='desktop'&&wide)return fitPoint({x:random()*s.width,y:random()*s.ground},s,b.roaming);
 const radius=b.roaming==='nearby'?220:300,angle=random()*Math.PI*2,distance=Math.sqrt(random())*radius;
 const origin=b.roaming==='nearby'?center:{x:b.x,y:b.surfaceY};
 return fitPoint({x:origin.x+Math.cos(angle)*distance,y:origin.y+Math.sin(angle)*distance},s,b.roaming);
}
export function reachable(b:Bird,p:Point,s:RoamingSpace){
 if(b.roaming==='bottom')return Math.abs(p.y-s.ground)<1;
 return b.roaming!=='nearby'||Math.hypot(p.x-b.anchor.x*s.width,p.y-b.anchor.y*s.ground)<=220.5;
}
export function fitRoamingPoint(b:Bird,p:Point,s:RoamingSpace):Point{
 const fitted=fitPoint(p,s,b.roaming);if(b.roaming!=='nearby')return fitted;
 const center=fitPoint({x:b.anchor.x*s.width,y:b.anchor.y*s.ground},s,b.roaming),dx=fitted.x-center.x,dy=fitted.y-center.y,distance=Math.hypot(dx,dy);
 return distance<=220?fitted:fitPoint({x:center.x+dx/distance*220,y:center.y+dy/distance*220},s,b.roaming);
}
export function itemPoint(b:Bird,s:RoamingSpace,random:()=>number,distance=60):Point{
 const center={x:b.anchor.x*s.width,y:b.anchor.y*s.ground},away=b.roaming==='nearby'&&Math.hypot(b.x-center.x,b.surfaceY-center.y)>120;
 return fitPoint(away?{x:center.x+(b.x-center.x)*.6,y:center.y+(b.surfaceY-center.y)*.6}:{x:b.x+(random()<.5?-distance:distance),y:b.surfaceY},s,b.roaming);
}
