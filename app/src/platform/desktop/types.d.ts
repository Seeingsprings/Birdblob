import type { Rect } from '../../animation/renderer';
declare global {interface Window {
  birdDesktop?:{
    setBirdCount:(count:number)=>void;
    inputDiagnosticsEnabled:()=>Promise<boolean>;
    traceInput:(event:Record<string,unknown>)=>void;
    setHitboxes:(rects:Rect[])=>void;
    configure:(options:{alwaysOnTop?:boolean;interactive?:boolean;dragging?:boolean;muted?:boolean})=>void;
    quit:()=>void;hide:()=>void;restart:()=>void;
    onPrepareRestart:(callback:(token:number)=>void)=>()=>void;
    restartReady:(token:number,saved:boolean,language:string)=>void;
    onCommand:(callback:(command:string)=>void)=>()=>void;
    getDisplays:()=>Promise<{id:number;name:string;primary:boolean}[]>;
    moveToDisplay:(id:number)=>void;
  };
}}
export {};
