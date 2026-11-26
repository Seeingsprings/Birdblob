type Point={x:number;y:number};
type Target={id:string;x:number;y:number};
type Actions={drag:(id:string,x:number,y:number)=>void;release:(id:string)=>void;click:(id:string,x:number)=>void;pet:(id:string)=>void;nativeDragging:(active:boolean)=>void};
export class BirdPointerSession {
 current?:{id:string;pointerId:number;start:Point;offset:Point;active:boolean;petting:boolean;lastPet:number};
 constructor(private actions:Actions){}
 begin(target:Target,point:Point,pointerId:number,petting:boolean,time:number){
  this.cancel();this.current={id:target.id,pointerId,start:point,offset:{x:target.x-point.x,y:target.y-point.y},active:false,petting,lastPet:time};
  this.actions.nativeDragging(true);if(petting)this.actions.pet(target.id);
 }
 move(point:Point,pointerId:number,time:number){
  const s=this.current;if(!s||s.pointerId!==pointerId)return;
  if(s.petting){if(time-s.lastPet>.25){this.actions.pet(s.id);s.lastPet=time}return}
  if(s.active||Math.hypot(point.x-s.start.x,point.y-s.start.y)>6){s.active=true;this.actions.drag(s.id,point.x+s.offset.x,point.y+s.offset.y)}
 }
 finish(point:Point,pointerId:number){
  const s=this.current;if(!s||s.pointerId!==pointerId)return;this.current=undefined;this.actions.nativeDragging(false);
  if(s.active)this.actions.release(s.id);else if(!s.petting)this.actions.click(s.id,point.x);
 }
 cancel(pointerId?:number){
  const s=this.current;if(!s||(pointerId!==undefined&&s.pointerId!==pointerId))return;
  this.current=undefined;this.actions.nativeDragging(false);if(s.active)this.actions.release(s.id);
 }
}
