/* Windows-only pixel poses and scritches cursors. */
const fs = require('node:fs');
const path = require('node:path');
const sharp = require('./image-module.cjs')();
const root = path.resolve(__dirname, '..');
const target = path.join(root, 'assets/windows/special');
const W = 96, H = 96, B = 4;
const blank = () => Buffer.alloc(W * H * B);
const ink = color => Buffer.from(color + 'ff', 'hex');
const px = (frame, x, y) => frame.subarray((y * W + x) * B, (y * W + x + 1) * B);
const put = (frame, x, y, color) => color.copy(frame, (y * W + x) * B);
const line = (frame, [x, y], [ex, ey], color) => {
  const n = Math.max(Math.abs(ex - x), Math.abs(ey - y), 1);
  for (let i = 0; i <= n; i++) put(frame, Math.round(x + (ex - x) * i / n), Math.round(y + (ey - y) * i / n), color);
};
function polygon(frame, points, color, rim = color) {
  for (let y = Math.min(...points.map(p => p[1])); y <= Math.max(...points.map(p => p[1])); y++) {
    const cuts = [];
    points.forEach((a, i) => {
      const b = points[(i + 1) % points.length];
      if (a[1] <= y && y < b[1] || b[1] <= y && y < a[1]) cuts.push(a[0] + (y - a[1]) * (b[0] - a[0]) / (b[1] - a[1]));
    });
    cuts.sort((a, b) => a - b);
    for (let i = 0; i + 1 < cuts.length; i += 2)
      for (let x = Math.ceil(cuts[i]); x <= Math.floor(cuts[i + 1]); x++) put(frame, x, y, color);
  }
  points.forEach((p, i) => line(frame, p, points[(i + 1) % points.length], rim));
}

async function frames(file) {
  const {data, info} = await sharp(path.join(root, file)).ensureAlpha().raw().toBuffer({resolveWithObject: true});
  if (info.height !== H || info.width % W) throw Error('Unexpected source sheet: ' + file);
  return Array.from({length: info.width / W}, (_, i) => {
    const out = blank();
    for (let y = 0; y < H; y++) data.copy(out, y * W * B, (y * info.width + i * W) * B, (y * info.width + (i + 1) * W) * B);
    return out;
  });
}
function sway(frame, offset, feet) {
  const out = blank();
  for (let y = 0; y < H; y++) {
    const dx = Math.round(offset * Math.min(1, Math.max(0, (feet - y) / 17)));
    for (let x = Math.max(0, -dx); x < Math.min(W, W - dx); x++)
      put(out, x + dx, y, px(frame, x, y));
  }
  return out;
}

const outline = ink('343d4d'), white = ink('f9f9f7'), flank = ink('b3bfc9'),
  plumeRim = ink('697b90'), wing = ink('405778'), ochre = ink('c4a171');

function curve(frame, points) {
  const spine = Array.from({length: 29}, (_, i) => {
    const t = i / 28, u = 1 - t;
    return [0, 1].map(axis => Math.round(u**3 * points[0][axis] + 3*u*u*t * points[1][axis] +
      3*u*t*t * points[2][axis] + t**3 * points[3][axis]));
  });
  for (const [dx, dy] of [[-1,0],[1,0],[0,-1],[0,1],[0,0]])
    for (let i = 1; i < spine.length; i++)
      line(frame, [spine[i-1][0]+dx, spine[i-1][1]+dy], [spine[i][0]+dx, spine[i][1]+dy], plumeRim);
  for (let i = 1; i < spine.length; i++) line(frame, spine[i-1], spine[i], white);
}

function heronRear(phase) {
  const f = blank();
  curve(f, [[49,42],[52,19],[36,16],[34,30]]);
  curve(f, [[54,42],[63,21],[79,16],[78,34]]);
  for (const [base, foot, step] of [[54,82,phase],[59,77,(phase+4)%8]]) {
    const reach = [1,2,2,1,-1,-2,-2,-1][step], lift = [0,0,1,2,3,3,2,1][step];
    polygon(f, [[-2,-6],[0,-6],[0,-1],[4,-1],[4,1],[1,1],[0,2],[-2,1]]
      .map(([x,y]) => [base+x+reach,foot+y-lift]), ochre, outline);
  }
  polygon(f, [[40,43],[46,38],[53,37],[59,39],[63,43],[66,49],[66,56],[63,63],
    [59,69],[54,74],[46,80],[36,85],[33,85],[30,81],[29,74],[30,64],[33,55],[36,49]], white, outline);
  polygon(f, [[45,44],[51,44],[56,47],[60,53],[61,59],[58,66],[53,71],[45,77],[35,83],
    [33,79],[38,56]], flank);
  polygon(f, [[39,45],[44,43],[49,44],[54,48],[57,53],[57,59],[54,64],[49,69],[43,75],
    [35,83],[32,79],[31,73],[33,62],[36,53]], wing, outline);
  return f;
}

function visibleBounds(poses) {
  let left = W, right = 0, top = H, bottom = 0;
  for (const pose of poses) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++)
    if (px(pose, x, y)[3]) {
      left = Math.min(left, x); right = Math.max(right, x + 1);
      top = Math.min(top, y); bottom = Math.max(bottom, y + 1);
    }
  return {left, top, right, bottom};
}

function mirrorVertically(frame, {top, bottom}) {
  const out = blank();
  const stride = W * B;
  // Mirror the occupied rows so the art keeps its position relative to the corner anchor.
  for (let y = top; y < bottom; y++)
    frame.copy(out, (top + bottom - 1 - y) * stride, y * stride, (y + 1) * stride);
  return out;
}

async function writeSheet(species, state, poses, fps, loop = false) {
  const width = poses.length * W, data = Buffer.alloc(width * H * B);
  for (const [i, pose] of poses.entries()) {
    for (let y = 0; y < H; y++) {
      for (let x = 0; x < W; x++) {
        const a = pose[(y * W + x) * B + 3];
        if (a !== 0 && (a !== 255 || x < 1 || x >= W - 1 || y < 1 || y >= H - 1))
          throw Error('Invalid sprite edge/alpha: ' + species + '/' + state);
      }
      pose.copy(data, (y * width + i * W) * B, y * W * B, (y + 1) * W * B);
    }
  }
  const file = species + '-' + state + '.png';
  await sharp(data, {raw: {width, height: H, channels: B}}).png().toFile(path.join(target, 'sheet', file));
  return {file, frameWidth: W, frameHeight: H, frameCount: poses.length, fps, loop, anchor: {x: 48, y: 86}};
}

function palm(size) {
  const shape = [
    '........##........',
    '....##..#o#..##...',
    '...#oo#.#o#.#oo#..',
    '...#oo#.#o##ooo#..',
    '....#o##oo##oo#...',
    '....#oo#oo#ooo#.#.',
    '.##.#oooooooo###o#',
    '#oo##oooooooo#oo#.',
    '#ooo#ooooooooooo#.',
    '.#oooooooooooooo#.',
    '..#oooooooooooo#..',
    '...#oooooooooos#..',
    '....#oooooooos#...',
    '.....#ooossso#....',
    '.....#ooooooo#....',
    '.....#sssssss#....',
    '.....#########....',
  ];
  const pixels = {'#': [129,74,26], o: [255,204,74], s: [232,154,45]};
  const density = size / 32;
  const span = Math.round(18 * density), height = Math.round(shape.length * density);
  const left = Math.floor((size - span) / 2), top = Math.floor((size - height) / 2);
  const xorSize = size * size * 4, andStride = Math.ceil(size / 32) * 4;
  const buf = Buffer.alloc(22 + 40 + xorSize + andStride * size);
  buf.writeUInt16LE(2, 2); buf.writeUInt16LE(1, 4);
  buf[6] = buf[7] = size;
  buf.writeUInt16LE(left + Math.round(9 * density), 10);
  buf.writeUInt16LE(top + Math.round(10 * density), 12);
  buf.writeUInt32LE(buf.length - 22, 14); buf.writeUInt32LE(22, 18); buf.writeUInt32LE(40, 22);
  buf.writeInt32LE(size, 26); buf.writeInt32LE(size * 2, 30);
  buf.writeUInt16LE(1, 34); buf.writeUInt16LE(32, 36);
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const rgb = pixels[shape[Math.floor((y - top) / density)]?.[Math.floor((x - left) / density)]];
    const row = size - 1 - y;
    if (!rgb) buf[62 + xorSize + row * andStride + (x >> 3)] |= 128 >> (x % 8);
    else buf.set([rgb[2],rgb[1],rgb[0],255], 62 + (row * size + x) * 4);
  }
  return buf;
}

(async () => {
  for (const sub of ['sheet','cursor']) fs.mkdirSync(path.join(target, sub), {recursive: true});
  const manifest = {};
  for (const [species, feet] of Object.entries({crow:80,heron:80,gull:78,dove:80,sparrow:83})) {
    const base = species === 'sparrow' ? 'assets/windows/sparrow/sheet' : 'assets/game/' + species;
    const [idle] = await frames(base + '/idle.png');
    const offsets = [-1,-2,-3,-4,-5,-4,-2,0,1,2,4,5,4,2,1,0];
    manifest[species] = {animations: {special_67: await writeSheet(species, 'special_67', offsets.map(dx => sway(idle,dx,feet)), 12)}};
    if (species === 'heron') {
      const up = Array.from({length: 8}, (_, i) => heronRear(i));
      const bounds = visibleBounds(up);
      const down = up.map(frame => mirrorVertically(frame, bounds));
      for (const [state, run] of [['special_roach', up], ['special_roach_down', down]]) {
        manifest.heron.animations[state] = {
          ...await writeSheet('heron',state,run,21,true), visibleBounds: bounds
        };
      }
    }
  }
  fs.writeFileSync(path.join(target,'manifest.json'), JSON.stringify(manifest,null,2)+'\n');
  for (const size of [32,48,64]) fs.writeFileSync(path.join(target,'cursor',`palm-${size}.cur`),palm(size));
})().catch(error => {console.error(error);process.exitCode=1;});
