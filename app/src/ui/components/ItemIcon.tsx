import {useEffect,useRef} from 'react';
import {drawItem} from '../../animation/renderer';
export function ItemIcon({kind}:{kind:string}){
 const ref=useRef<HTMLCanvasElement>(null);
 useEffect(()=>{const ctx=ref.current!.getContext('2d')!;ctx.clearRect(0,0,64,56);if(kind==='unknown'){ctx.fillStyle='#b7bbab';ctx.font='28px monospace';ctx.fillText('?',23,36)}else drawItem(ctx,kind,32,43,4)},[kind]);
 return <canvas width="64" height="56" ref={ref} aria-hidden="true"/>;
}
