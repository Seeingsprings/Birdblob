import {needLines} from './needs';import type {NeedEvent} from '../core/needs';
import {careLines} from './care';import type {CareKind} from '../core/careReminders';
import zh from './zh-CN';import tw from './zh-TW';import en from './en';
import type { Language, Species } from '../core/types';
import {newBirds} from './newBirds';
import {greetingLines} from './greetings';
export const dictionaries={'zh-CN':{...zh,...newBirds['zh-CN']},'zh-TW':{...tw,...newBirds['zh-TW']},en:{...en,...newBirds.en}};
export function lines(language:Language,species:Species,event:string):string[]{
 if(/^(needs|thanks|content)_/.test(event))return needLines(language,species,event as NeedEvent);
 if(event.startsWith('care_'))return careLines[language][species][event.slice(5) as CareKind]||[];
 if(event==='morning'||event==='midday'||event==='evening')return greetingLines[language][species][event];
 const bank=dictionaries[language][species] as Record<string,string[]>;
 if(species==='crow'&&event==='duplicate')return {'zh-CN':['这件见过！还是很闪。','收藏里已经有一件啦。'],'zh-TW':['這件見過！還是很閃。','收藏裡已經有一件啦。'],en:['Seen this one! Still shiny.','Already got one in my collection.']}[language];
 if(species==='crow'&&event.startsWith('fries_'))return ({'zh-CN':{fries_notice:['嘎？薯条！'],fries_pickup:['嘎！这根归我！'],fries_escape:['带走带走。'],fries_lost:['下一根再比！']},'zh-TW':{fries_notice:['嘎？薯條！'],fries_pickup:['嘎！這根歸我！'],fries_escape:['帶走帶走。'],fries_lost:['下一根再比！']},en:{fries_notice:['Caw? Fries!'],fries_pickup:['Caw! This one is mine!'],fries_escape:['Taking this with me.'],fries_lost:['Race you for the next one!']}}[language] as Record<string,string[]>)[event]||bank.idle;
 return bank[event]||bank.idle;
}
