import palettes from '../../public/assets/habitats/palettes.json';
import type {Language,Settings} from '../core/types';
export type Habitat=Settings['habitat'];
export const habitatPalettes=palettes;
export const habitatLabels:Record<Language,Record<Habitat,string>>={
 'zh-CN':{simple:'安静小角落',wetland:'芦苇湿地',woodland:'林间空地'},
 'zh-TW':{simple:'安靜小角落',wetland:'蘆葦濕地',woodland:'林間空地'},
 en:{simple:'Quiet corner',wetland:'Reed wetland',woodland:'Woodland clearing'}
};
