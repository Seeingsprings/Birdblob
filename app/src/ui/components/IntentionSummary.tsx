import type {Bird,Language} from '../../core/types';import {intentionSummary} from '../intentionSummary';import {BirdStatusCard} from './BirdStatusCard';
export function IntentionSummary({bird,language}:{bird:Bird;language:Language}){
 return <details className="intention-summary"><summary aria-label={language==='en'?'Expand current intentions':language==='zh-TW'?'展開目前意願':'展开当前意愿'}>{intentionSummary(bird,language)}</summary><BirdStatusCard bird={bird} language={language} compact/></details>;
}
