import {useId} from 'react';
import type {Bird,Language,IntentionKey} from '../../core/types';
const labels:Record<Language,string[]>={'zh-CN':['想吃点东西','想亲近','想探索','想休息'],en:['A little snack','Some closeness','Explore','Rest']};
const keys:IntentionKey[]=['food','closeness','exploration','rest'];
export function BirdStatusCard({bird,language,compact=false}:{bird:Bird;language:Language;compact?:boolean}){
 const id=useId();
 return <div className={`bird-status ${compact?'compact-status':''}`}>{!compact&&<p>{language==='en'?'What feels nice right now. Nothing is overdue.':'现在想做些什么。没有需要补满的进度。'}</p>}{keys.map((key,i)=>{
 const value=bird.intentions[key],level=value>.65?2:value>.3?1:0;
 const text=language==='en'?['Not especially','A little','Quite interested'][level]:['暂时不太想','有点想','很想'][level];
 return <div className="intention" key={key}><label htmlFor={id+key}>{labels[language][i]}</label><meter id={id+key} min={0} max={1} value={value} title={text}/>{!compact&&<span>{text}</span>}</div>})}</div>;
}
