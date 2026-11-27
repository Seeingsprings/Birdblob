import type {Species} from '../core/types';
import {foods,canEat} from './config';

export type SpecialAction='shiny'|'fries'|'neck'|'coo';
export const specialActions:Record<Species,readonly SpecialAction[]>={crow:['shiny'],heron:['neck'],gull:['fries'],dove:['coo']};
export const foodsFor=(species:Species)=>foods.filter(food=>canEat(species,food.id));
