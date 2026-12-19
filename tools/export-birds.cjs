/* Normalize image_gen artwork into the requested game sprite format.
 * Uses nearest-neighbor sampling, binary alpha, and a shared per-species palette.
 * Resolve sharp normally, or set BIRD_IMAGE_MODULES to a bundled node_modules.
 */
const fs = require('node:fs');
const path = require('node:path');
const sharp = require(process.env.BIRD_IMAGE_MODULES
  ? path.join(process.env.BIRD_IMAGE_MODULES, 'sharp') : 'sharp');

const root = path.resolve(__dirname, '../assets/birds');
const review = path.resolve(__dirname, '../output/art-review');
const size = 96;
const baseline = 85;
const sourcePixelsPerPixel = 16;
const palettes = {
  crow: ['16151f','21202c','2b293a','353146','403a54','4c4560','57516e','636083',
    '79759b','464463','55537c','686d9f','3d2b55','53396a','715187','fff3d8'],
  heron: ['181b2a','222737','2f354b','3b4259','4f586e','68758c','7e899c','99a3b4',
    'b5b5b2','c4bbac','d8cdb9','eee0c7','786142','b29353','d0b46a','90464b'],
};
const names = ['crow', 'night-heron-rest', 'night-heron-curious', 'night-heron-tall'];
const rgb = (hex) => [0, 2, 4].map((p) => parseInt(hex.slice(p, p + 2), 16));

async function read(name) {
  const {data, info} = await sharp(path.join(root, 'source', name + '.png'))
    .ensureAlpha().raw().toBuffer({resolveWithObject: true});
  let left = info.width, right = 0, top = info.height, bottom = 0;
  for (let y = 0; y < info.height; y++) for (let x = 0; x < info.width; x++) {
    if (data[(y * info.width + x) * 4 + 3] >= 128) {
      left = Math.min(left, x); right = Math.max(right, x);
      top = Math.min(top, y); bottom = Math.max(bottom, y);
    }
  }
  return {data, ...info, bounds: {left, right, top, bottom}};
}

function sample(source, center, palette) {
  const pixels = Buffer.alloc(size * size * 4);
  const colors = palette.map(rgb);
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const sx = Math.round(center + (x - 47.5) * sourcePixelsPerPixel);
    const sy = source.bounds.bottom - 5 + (y - baseline) * sourcePixelsPerPixel;
    if (sx < 0 || sx >= source.width || sy < 0 || sy >= source.height) continue;
    const src = (sy * source.width + sx) * 4;
    if (source.data[src + 3] < 128) continue;
    let chosen = colors[0], distance = Infinity;
    for (const color of colors) {
      const d = color.reduce((sum, v, c) => sum + (v - source.data[src + c]) ** 2, 0);
      if (d < distance) { chosen = color; distance = d; }
    }
    const dst = (y * size + x) * 4;
    pixels[dst] = chosen[0]; pixels[dst + 1] = chosen[1];
    pixels[dst + 2] = chosen[2]; pixels[dst + 3] = 255;
  }
  return pixels;
}

async function write(name, data, width = size, height = size) {
  await sharp(data, {raw: {width, height, channels: 4}})
    .png().toFile(path.join(root, name));
}

(async () => {
  fs.mkdirSync(review, {recursive: true});
  const source = await Promise.all(names.map((name) =>
    read(name === 'night-heron-tall' ? 'night-heron-tall-v2' : name)));
  const heronCenter = (source[1].bounds.left + source[1].bounds.right) / 2;
  const frames = source.map((s, i) => sample(s,
    i === 0 ? (s.bounds.left + s.bounds.right) / 2 : heronCenter,
    i === 0 ? palettes.crow : palettes.heron));

  // A shared base guarantees stable feet and lower-body pixels between poses.
  const sharedBaseY = 62;
  for (const i of [2, 3]) frames[1].copy(frames[i], sharedBaseY * size * 4,
    sharedBaseY * size * 4);

  const report = [];
  for (let i = 0; i < names.length; i++) {
    await write(names[i] + '.png', frames[i]);
    await sharp(frames[i], {raw: {width: size, height: size, channels: 4}})
      .resize(768, 768, {kernel: 'nearest'}).png()
      .toFile(path.join(review, names[i] + '@8x.png'));
    const used = new Set();
    let lowest = -1, highest = size, left = size, right = -1, partialAlpha = 0;
    for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
      const p = (y * size + x) * 4, a = frames[i][p + 3];
      if (a > 0 && a < 255) partialAlpha++;
      if (a) {
        used.add(frames[i].subarray(p, p + 3).toString('hex'));
        highest = Math.min(highest, y); lowest = Math.max(lowest, y);
        left = Math.min(left, x); right = Math.max(right, x);
      }
    }
    if (lowest !== baseline || partialAlpha || used.size < 12 || used.size > 18)
      throw new Error('Invalid sprite export: ' + names[i] + ' ' + JSON.stringify({lowest, partialAlpha, colors: used.size}));
    report.push({file: names[i] + '.png', width: size, height: size,
      opaqueColors: used.size, palette: [...used], alphaValues: [0, 255],
      bounds: [left, highest, right, lowest], baseline, anchor: [48, 86]});
  }

  async function sheet(file, indices) {
    const width = size * indices.length;
    const data = Buffer.alloc(width * size * 4);
    indices.forEach((idx, column) => {
      for (let y = 0; y < size; y++) frames[idx].copy(data,
        (y * width + column * size) * 4, y * size * 4, (y + 1) * size * 4);
    });
    await write(file + '.png', data, width, size);
    await sharp(data, {raw: {width, height: size, channels: 4}})
      .resize(width * 4, size * 4, {kernel: 'nearest'}).png()
      .toFile(path.join(review, file + '@4x.png'));
  }
  await sheet('night-heron-poses', [1, 2, 3]);
  await sheet('all-characters', [0, 1, 2, 3]);
  fs.writeFileSync(path.join(root, 'validation.json'), JSON.stringify({
    date: '2026-11-25', sourcePixelsPerPixel, sharedHeronBaseFromY: sharedBaseY,
    heronBasePixelsIdentical: frames[1].subarray(sharedBaseY * size * 4)
      .equals(frames[2].subarray(sharedBaseY * size * 4)) &&
      frames[1].subarray(sharedBaseY * size * 4).equals(frames[3].subarray(sharedBaseY * size * 4)),
    sprites: report,
  }, null, 2) + '\n');
  fs.writeFileSync(path.join(root, 'palettes.json'), JSON.stringify(palettes, null, 2) + '\n');
  console.log(JSON.stringify(report, null, 2));
})().catch((err) => { console.error(err); process.exitCode = 1; });
