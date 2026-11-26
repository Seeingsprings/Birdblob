import {useId} from 'react';import type {Language,RoamingMode} from '../../core/types';
export function RoamingControl({value,language,onChange}:{value:RoamingMode;language:Language;onChange:(mode:RoamingMode)=>void}){
 const id=useId(),labels=language==='en'?['Movement area','Along the bottom','Near this perch','Whole desktop']:language==='zh-TW'?['活動範圍','底部散步','附近探索','全桌面']:['活动范围','底部散步','附近探索','全桌面'];
 return <div className="roaming-control"><label htmlFor={id}>{labels[0]}</label><select id={id} value={value} onChange={e=>onChange(e.target.value as RoamingMode)}>{(['bottom','nearby','desktop'] as const).map((mode,i)=><option key={mode} value={mode}>{labels[i+1]}</option>)}</select></div>;
}
