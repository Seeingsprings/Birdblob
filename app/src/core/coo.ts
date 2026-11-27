export type CooLength='short'|'long';
export const cooDuration={short:.18,long:.85};
export type CooEvent={bird:string;kind:'start';echo:boolean}|{bird:string;kind:'beat';length:CooLength;duration:number}|{bird:string;kind:'done'};
export function cooFrame(elapsed:number,length:CooLength){
 if(length==='short')return Math.min(5,Math.floor(Math.max(0,elapsed)/cooDuration.short*6));
 if(elapsed<.15)return Math.min(3,Math.floor(Math.max(0,elapsed)/.15*4));
 return elapsed<.70?3:elapsed<.79?4:5;
}
type Phrase={taps?:number[];ready:number;beats:number[];next:number;end:number;started:boolean;echo:boolean;automatic:boolean};
/** One game clock drives both syllable sounds and puff animation triggers. */
export class CooRhythms {
 private phrases=new Map<string,Phrase>();
 has(id:string){return this.phrases.has(id)}
 get busy(){return this.phrases.size>0}
 automaticBirds(){return [...this.phrases].filter(([,p])=>p.automatic).map(([id])=>id)}
 cancel(id:string,keepInput=false){const p=this.phrases.get(id);if(!keepInput||!p?.taps)this.phrases.delete(id)}
 clear(){this.phrases.clear()}
 tap(id:string,time:number){
  const previous=this.phrases.get(id),old=previous?.taps;
  const taps=old&&time-old.at(-1)!<.7&&time-old[0]<=3?[...old.slice(-5),time]:[time];
  this.phrases.set(id,{taps,ready:time+.7,beats:[],next:0,end:0,started:false,echo:taps.length>=2,automatic:false});
 }
 ambient(id:string,time:number,_random:()=>number,automatic=true){
  if(this.busy)return false;
  const pattern=[0,.28,.56];
  this.phrases.set(id,{ready:time,beats:pattern.map(t=>time+t),next:0,end:time+pattern.at(-1)!+cooDuration.long+.12,started:false,echo:false,automatic});return true;
 }
 advance(time:number):CooEvent[]{
  const events:CooEvent[]=[];
  for(const [bird,p]of this.phrases){
   if(time<p.ready)continue;
   if(p.taps){let at=time;p.beats=[at];for(let i=1;i<p.taps.length;i++){at+=Math.max(.16,Math.min(.8,p.taps[i]-p.taps[i-1]));p.beats.push(at)}p.end=at+cooDuration.long+.12;p.taps=undefined}
   if(!p.started){events.push({bird,kind:'start',echo:p.echo});p.started=true}
   while(p.next<p.beats.length&&time>=p.beats[p.next]){const length=p.next===p.beats.length-1?'long':'short';events.push({bird,kind:'beat',length,duration:cooDuration[length]});p.next++}
   if(time>=p.end){events.push({bird,kind:'done'});this.phrases.delete(bird)}
  }
  return events;
 }
}
