import zh from './zh-CN';import tw from './zh-TW';import en from './en';
import type { Language, Species } from '../core/types';
export const dictionaries={'zh-CN':zh,'zh-TW':tw,en};
export function lines(language:Language,species:Species,event:string):string[]{const bank=dictionaries[language][species] as Record<string,string[]>;return bank[event]||bank.idle;}
