// Regenerate the checked-in data used by the independent .NET build.
import { readFileSync, writeFileSync } from 'node:fs';
import { characters, foods, treasures } from '../src/characters/config';
import { itemArt } from '../src/animation/items';
import { nativeBubbles } from './native-bubble-catalog.mts';
import { doveFoodArt, doveFoods } from './native-dove-foods.mts';
import { sparrowCharacter, sparrowFoodArt, sparrowFoods } from './native-sparrow.mts';

// The renderer reads the optional offline bundle marker at module load.
Object.defineProperty(globalThis, 'document', { configurable: true, value: { getElementById: () => null } });
const { drawItem } = await import('../src/animation/renderer');
delete (globalThis as { document?: Document }).document;

const foodArt = Object.fromEntries(foods.filter(food => !itemArt[food.id]).map(food => {
  const layers: Array<[string, number, number, number, number]> = [];
  const ctx = { fillStyle: '', fillRect(x: number, y: number, w: number, h: number) {
    layers.push([this.fillStyle, x, y, w, h]);
  }};
  drawItem(ctx as unknown as CanvasRenderingContext2D, food.id, 0, 0, 2);
  return [food.id, layers];
}));
const data = {
  foods: [...foods.map(food => ['grain','berry','bug'].includes(food.id)
    ? {...food, edibleBy: [...food.edibleBy, 'sparrow']} : food), ...sparrowFoods, ...doveFoods],
  treasures, itemArt: {...itemArt, ...sparrowFoodArt, ...doveFoodArt}, foodArt,
  characters: {...characters, sparrow:sparrowCharacter}, bubbles: nativeBubbles(),
};
const output = new URL('../../desktop/windows/item-data.json', import.meta.url);
const text = '{\n' + Object.entries(data).map(([key, value]) =>
  '  ' + JSON.stringify(key) + ': ' + (Array.isArray(value)
    ? '[\n' + value.map(item => '    ' + JSON.stringify(item)).join(',\n') + '\n  ]'
    : '{\n' + Object.entries(value).map(([id, item]) => '    ' + JSON.stringify(id) + ': ' + JSON.stringify(item)).join(',\n') + '\n  }')
).join(',\n') + '\n}\n';
if (process.argv.includes('--check')) {
  if (readFileSync(output, 'utf8').replace(/\r\n/g, '\n') !== text) throw new Error('Native item data is out of date.');
} else writeFileSync(output, text);
