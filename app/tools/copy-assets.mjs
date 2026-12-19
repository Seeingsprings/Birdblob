import { cpSync, existsSync, mkdirSync } from 'node:fs';
import path from 'node:path';
const root = path.resolve(import.meta.dirname, '..');
const reviewImages = new Set(['all-characters@4x.png','night-heron-poses@4x.png','neck-cycle-inspection.png','neck-preview.png']);
for (const folder of ['game','audio','birds','habitats']) {
  const source = path.join(root,'../assets',folder);
  if (!existsSync(source)) {
    if (existsSync(path.join(root,'public/assets',folder))) continue;
    throw new Error('Missing game assets: '+source);
  }
  mkdirSync(path.join(root,'public/assets'),{recursive:true});
  cpSync(source,path.join(root,'public/assets',folder),{recursive:true,
    filter:(file)=>!file.includes(path.sep+'source') && !file.endsWith('@8x.png') && !file.endsWith('.md') && !reviewImages.has(path.basename(file))});
}
console.log('Copied character, sprite-sheet and audio assets.');
