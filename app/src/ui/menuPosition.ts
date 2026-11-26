/** Uses the measured outer dimensions, including its constrained scroll area. */
export function menuPosition(x:number,y:number,width:number,height:number,viewportWidth:number,viewportHeight:number){
 const fit=(v:number,size:number,total:number)=>Math.max(8,Math.min(v,Math.max(8,total-size-8)));
 return {left:fit(x+width>viewportWidth-8?x-width:x,width,viewportWidth),top:fit(y+height>viewportHeight-8?y-height:y,height,viewportHeight)};
}
