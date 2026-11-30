import {useLayoutEffect,useRef,useState,type ReactNode} from 'react';
import {menuPosition} from '../menuPosition';
export function BirdContextMenu({x,y,header,footer,children}:{x:number;y:number;header:ReactNode;footer:ReactNode;children:ReactNode}){
 const ref=useRef<HTMLDivElement>(null),[position,setPosition]=useState({left:8,top:8});
 useLayoutEffect(()=>{
  const node=ref.current!;
  const update=()=>{const r=node.getBoundingClientRect(),next=menuPosition(x,y,r.width,r.height,window.innerWidth,window.innerHeight);setPosition(old=>old.left===next.left&&old.top===next.top?old:next)};
  const observer=new ResizeObserver(update);observer.observe(node);update();window.addEventListener('resize',update);window.visualViewport?.addEventListener('resize',update);
  node.querySelector<HTMLButtonElement>('button')?.focus({preventScroll:true});
  return()=>{observer.disconnect();window.removeEventListener('resize',update);window.visualViewport?.removeEventListener('resize',update)};
 },[x,y]);
 return <div ref={ref} className="context-menu frame" data-ui role="dialog" aria-label="Bird" style={position}><div className="context-status">{header}</div><div className="context-actions">{children}</div>{footer}</div>;
}
