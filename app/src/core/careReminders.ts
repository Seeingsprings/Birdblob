export type CareKind='water'|'stretch'|'eyes';
/** Shared visible activity clock, never persisted and never catches up offline. */
export class CareReminders {
 private clock=0;private nextAt=1800;private pendingUntil?:number;private kind=0;private lastBird?:string;
 pause(){this.pendingUntil=undefined}
 advance(seconds:number,enabled:boolean,bubbles:boolean,available:string[],emit:(id:string,kind:CareKind)=>boolean){
  if(!enabled||!bubbles){this.clock=0;this.nextAt=1800;this.pendingUntil=undefined;return}
  this.clock+=seconds;
  if(this.clock>=this.nextAt){this.pendingUntil=this.clock+120;this.nextAt=this.clock+1800}
  if(this.pendingUntil===undefined)return;
  if(this.clock>=this.pendingUntil){this.pendingUntil=undefined;return}
  const previous=available.indexOf(this.lastBird??''),id=available[(previous+1)%available.length];if(!id)return;
  if(emit(id,(['water','stretch','eyes'] as const)[this.kind])){this.lastBird=id;this.kind=(this.kind+1)%3;this.nextAt=this.clock+1800;this.pendingUntil=undefined}
 }
}
