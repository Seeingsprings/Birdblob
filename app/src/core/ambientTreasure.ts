/** One session-wide clock. No wall-clock or offline time is consumed. */
export class AmbientTreasure {
  private remaining:number;
  constructor(private random:()=>number=Math.random){this.remaining=this.interval()}
  private interval(){return 300+Math.max(0,Math.min(1,this.random()))*300}
  advance(seconds:number,enabled:boolean,hasCrow:boolean){
    if(enabled&&hasCrow)this.remaining=Math.max(0,this.remaining-seconds);
    return enabled&&hasCrow&&this.remaining===0;
  }
  discovered(){this.remaining=this.interval()}
}
