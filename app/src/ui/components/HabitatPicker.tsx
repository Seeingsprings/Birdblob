import type {Language} from '../../core/types';import {habitatLabels,type Habitat} from '../../scene/config';
export function HabitatPicker({language,value,onChange}:{language:Language;value:Habitat;onChange:(h:Habitat)=>void}){
 return <div className="habitat-picker">{(['simple','wetland','woodland'] as const).map(h=><button key={h} className={'habitat-option '+h+(h===value?' selected':'')} aria-pressed={h===value} onClick={()=>onChange(h)}>{habitatLabels[language][h]}</button>)}</div>;
}
