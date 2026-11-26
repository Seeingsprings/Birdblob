/** Vertical height above a virtual perch; velocity is positive downwards. */
export interface Fall {height:number;velocity:number;remainder:number;impacts:number;settled:boolean}
export const fallDefaults={fallStrength:.5,fallBounce:.15};
export function createFall(height:number):Fall{return {height:Math.max(0,height),velocity:0,remainder:0,impacts:0,settled:height<=0}}
export function advanceFall(f:Fall,seconds:number,strength:number,bounce:number){
 if(f.settled)return;
 const step=1/120,g=400+Math.max(0,Math.min(1,strength))*1600,restitution=Math.max(0,Math.min(1,bounce))*.4;
 f.remainder+=Math.max(0,Math.min(.1,seconds));
 while(f.remainder+1e-10>=step&&!f.settled){
  f.remainder=Math.max(0,f.remainder-step);f.velocity=Math.min(1500,f.velocity+g*step);f.height-=f.velocity*step;
  if(f.height<=0){f.height=0;f.impacts++;f.velocity=-Math.abs(f.velocity)*restitution;if(Math.abs(f.velocity)<35||f.impacts>=3){f.velocity=0;f.settled=true;f.remainder=0}}
 }
}
