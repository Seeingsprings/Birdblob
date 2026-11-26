import type {ReactNode} from 'react';
export function BirdContextMenu({x,y,children}:{x:number;y:number;children:ReactNode}){
 return <div className="context-menu frame" data-ui role="menu" style={{left:Math.max(8,Math.min(x,window.innerWidth-276)),top:Math.max(8,Math.min(y,window.innerHeight-620))}}>{children}</div>;
}
