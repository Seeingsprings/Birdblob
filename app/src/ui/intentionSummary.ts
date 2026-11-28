import type {Bird,IntentionKey,Language} from '../core/types';
const keys:IntentionKey[]=['food','closeness','exploration','rest'];
const labels:Record<Language,string[]>={'zh-CN':['想吃点东西','想亲近你','想探索一下','想休息一会儿'],'zh-TW':['想吃點東西','想親近你','想探索一下','想休息一會兒'],en:['A snack sounds nice','Some company sounds nice','Ready to explore','A little rest sounds nice']};
export function intentionSummary(bird:Pick<Bird,'intentions'>,language:Language){
 let selected=0;for(let i=1;i<keys.length;i++)if(bird.intentions[keys[i]]>bird.intentions[keys[selected]])selected=i;
 return bird.intentions[keys[selected]]<=.3?{'zh-CN':'现在挺悠闲','zh-TW':'現在挺悠閒',en:'Quite content right now'}[language]:labels[language][selected];
}
