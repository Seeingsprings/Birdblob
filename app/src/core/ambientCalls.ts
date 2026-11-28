/** Activity clock only: one deferred opportunity per bird, no backlog. */
export class AmbientCalls {
 private due=new Map<string,number>();private globalAt=0;
 constructor(private random:()=>number){}
 advance(time:number,enabled:boolean,ids:string[],available:(id:string)=>boolean){
  const alive=new Set(ids);for(const id of this.due.keys())if(!alive.has(id))this.due.delete(id);
  if(!enabled){this.due.clear();return}
  for(const id of ids)if(!this.due.has(id))this.due.set(id,time+90+this.random()*90);
  if(time<this.globalAt)return;
  const id=ids.find(id=>time>=this.due.get(id)!&&available(id));if(!id)return;
  this.due.set(id,time+90+this.random()*90);this.globalAt=time+15;return id;
 }
}
