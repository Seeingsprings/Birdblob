import type {Bird} from '../core/types';
import {clamp} from '../core/motion';
export interface BubbleLayout {bird:Bird;x:number;y:number;width:number;height:number;lines:string[]}
export function layoutBubbles(birds:Bird[],width:number,height:number,scale:number,fontSize:number,measure:(s:string)=>number):BubbleLayout[]{
 const result:BubbleLayout[]=[];
 for(const bird of birds){if(!bird.speech)continue;const max=Math.max(40,Math.min(260,width-40)),lines:string[]=[];let line='';
  for(const char of bird.speech.text){if(line&&measure(line+char)>max){lines.push(line);line=char}else line+=char}if(line)lines.push(line);
  const w=Math.min(width-8,Math.max(52,...lines.map(measure))+24),h=lines.length*fontSize*1.6+20;
  let top=58;
  if(bird.species==='heron'&&bird.state.startsWith('neck_')){
   const peak=bird.state.includes('super')?91:85,p=clamp(bird.elapsed/Math.max(.01,bird.duration),0,1),ease=p*p*(3-2*p);
   top=bird.state.endsWith('hold')?peak:bird.state.endsWith('retract')?peak-(peak-58)*ease:58+(peak-58)*ease;
  }
  const r={bird,x:clamp(bird.x-w/2,4,width-w-4),y:clamp(bird.y-top*scale-h-12,4,height-h-12),width:w,height:h,lines};
  for(const other of result)if(r.x<other.x+other.width+4&&r.x+r.width>other.x&&r.y<other.y+other.height+4&&r.y+r.height>other.y)r.y=Math.max(4,other.y-h-10);
  result.push(r);
 }return result;
}
