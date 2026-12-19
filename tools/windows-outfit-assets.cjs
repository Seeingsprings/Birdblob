/* The single enlarged hat swatch from the approved comparison, sampled on a 31 × 21 grid. */
const path = require('node:path');
const sharp = require('./image-module.cjs')();
const dir = path.resolve(__dirname, '../assets/windows/outfits');

const hat = [
  '..............ooooo............',
  '.............oRRRRRoo..........',
  '............oRRRRRRRoo.........',
  '.........oooRRRRRRRRRRo........',
  '........oRRRRRRrRRRRRRRoRo.....',
  '.......oRRRRRRsrRRRRRRrooo.....',
  '......oRRRRRRorRRRRooooWWWooo..',
  '......oRRRRRorrRoooWWWWWWWWWWo.',
  '.....oRRRrssrrroWWWWWWWWWWWWWWo',
  '....oRRRoorrroDWWWWWWWWWWWWWWWo',
  '....oRRRo.orsDWWWWWWWDDDDDDDDWo',
  '...ooRRs...sRDWWWWDDDDDkkkkkDDo',
  '..oWWWWo...oDDWWDDDoooo.....oo.',
  '.oWWWWWDo..oDDDDooo............',
  'ooWWWWWWoo.oDDDoo..............',
  'oWWWWWWWWo..ooo................',
  'oWWWWWWWWo.....................',
  'oDDWWWWDDo.....................',
  '.oDDDDDDo......................',
  '..oDDDDo.......................',
  '...oooo........................'
];
const palette = Object.fromEntries(Object.entries({
  o: '46122e', s: '7b1f3c', r: 'ae3d51', R: 'da5966',
  k: '896765', D: 'e1d1c7', W: 'fcf5eb'
}).map(([key, hex]) => [key, Buffer.from(hex + 'ff', 'hex')]));
const swatchHeight = hat.length;
const swatchWidth = hat[0].length;

async function main() {
  if (hat.some(row => row.length !== swatchWidth)) throw Error('Inconsistent Santa hat swatch width.');
  for (const [style, width, height] of [['standard', 31, 21], ['slim', 28, 19], ['small', 26, 18]]) {
    const data = Buffer.alloc(width * height * 4);
    // Nearest pixel keeps the reference silhouette and colors without drawing a new style for each bird.
    for (let y = 0; y < height; y++) for (let x = 0; x < width; x++) {
      const pixel = hat[Math.floor((y + 0.5) * swatchHeight / height)][Math.floor((x + 0.5) * swatchWidth / width)];
      if (pixel !== '.') palette[pixel].copy(data, (y * width + x) * 4);
    }
    await sharp(data, {raw: {width, height, channels: 4}}).png().toFile(path.join(dir, `christmas-hat-${style}.png`));
  }
}
main().catch(error => { console.error(error); process.exitCode = 1; });
