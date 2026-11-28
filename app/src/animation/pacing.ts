import type {Bird} from '../core/types';
export function drawInterval(birds:Pick<Bird,'state'>[],pointerActive:boolean){
 return pointerActive||birds.some(b=>b.state==='dragged')?1000/60:1000/30;
}
/** Only canvas presentation is throttled. The engine keeps its real frame clock. */
export class DrawPacer {
 private key='';private at=-Infinity;
 shouldDraw(now:number,key:string,interval:number){if(this.key===key||now-this.at+0.01<interval)return false;this.key=key;this.at=now;return true}
}
