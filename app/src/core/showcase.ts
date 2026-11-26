import type {Bird,BirdState} from './types';
/** Detached preview pose: never runs an Engine or mutates the companion. */
export function showcasePose(source:Bird,seconds:number,playing:boolean):Bird{
 let state:BirdState='idle',elapsed=seconds,x=160;
 if(playing&&seconds<5){
  if(seconds<.9){state='walk';x=80+80*seconds/.9}
  else if(seconds<1.5){state='look_around';elapsed-=.9}
  else if(seconds<2.1){state='pickup_item';elapsed-=1.5}
  else if(seconds<3){state='carry_item';elapsed-=2.1}
  else{state='showoff';elapsed-=3}
 }
 return {...source,id:'collection-preview',x,y:184,surfaceY:184,altitude:0,fall:undefined,hop:undefined,direction:1,state,elapsed,targetX:160,targetItem:undefined,task:undefined,speech:undefined,flight:undefined,pendingCommand:undefined};
}
