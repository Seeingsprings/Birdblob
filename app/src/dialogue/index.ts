import zh from './zh-CN';import tw from './zh-TW';import en from './en';
import type { Language, Species } from '../core/types';
import {newBirds} from './newBirds';
export const dictionaries={'zh-CN':{...zh,...newBirds['zh-CN']},'zh-TW':{...tw,...newBirds['zh-TW']},en:{...en,...newBirds.en}};
export function lines(language:Language,species:Species,event:string):string[]{const bank=dictionaries[language][species] as Record<string,string[]>;return bank[event]||bank.idle;}
