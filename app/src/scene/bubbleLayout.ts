import type {Bird} from '../core/types';
import {clamp} from '../core/motion';
export interface BubbleLayout {bird:Bird;x:number;y:number;width:number;height:number;lines:string[]}
export function layoutBubbles(birds:Bird[],width:number,height:number,scale:number,fontSize:number,measure:(s:string)=>number):BubbleLayout[]{
 const result:BubbleLayout[]=[];
 for(const bird of [...birds].sort((a,b)=>Number(!!b.speech?.key.startsWith('fries_'))-Number(!!a.speech?.key.startsWith('fries_')))){if(!bird.speech)continue;const max=Math.max(40,Math.min(260,width-40)),lines:string[]=[];let line='';
  for(const char of bird.speech.text){if(line&&measure(line+char)>max){lines.push(line);line=char}else line+=char}if(line)lines.push(line);
  const w=Math.min(width-8,Math.max(52,...lines.map(measure))+24),h=lines.length*fontSize*1.6+20;
  let top=58;
  if(bird.species==='heron'&&bird.state.startsWith('neck_')){
   const peak=bird.state.includes('super')?91:85,p=clamp(bird.elapsed/Math.max(.01,bird.duration),0,1),ease=p*p*(3-2*p);
   top=bird.state.endsWith('hold')?peak:bird.state.endsWith('retract')?peak-(peak-58)*ease:58+(peak-58)*ease;
  }
  const origin={x:clamp(bird.x-w/2,4,width-w-4),y:clamp(bird.y-top*scale-h-12,4,height-h-12)};
  const xs=[origin.x,4,width-w-4,...result.flatMap(o=>[o.x-w-8,o.x+o.width+8])],ys=[origin.y,bird.y+12,4,height-h-12,...result.flatMap(o=>[o.y-h-10,o.y+o.height+10])];
  const choices=xs.flatMap(x=>ys.map(y=>({x:clamp(x,4,width-w-4),y:clamp(y,4,height-h-12)}))).filter(p=>result.every(o=>p.x>=o.x+o.width+6||p.x+w+6<=o.x||p.y>=o.y+o.height+6||p.y+h+6<=o.y)).sort((a,b)=>Math.hypot(a.x-origin.x,a.y-origin.y)-Math.hypot(b.x-origin.x,b.y-origin.y));
  const r={bird,...(choices[0]||origin),width:w,height:h,lines};
  result.push(r);
 }return result;
}
