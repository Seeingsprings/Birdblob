/* Windows dove atlas. The indexed standing pose follows dove-chick-reference-v1;
 * the alternating foot and round closed-eye poses follow dove-chick-pose-study-v1.
 * The fan is indexed from the approved dove-chick-flight-study-v1.
 * Keep the collar, eyes and feet on the same hard pixel grid as the other birds.
 */
const fs = require('node:fs');
const path = require('node:path');

// Row 49 on the 96 px canvas, column 26. The two feet are animated separately.
const standing = [
  '                           001110',
  '                        111888877111',
  '                      008888887777741',
  '                    100778887777777771',
  '                   01777777777777777771',
  '                  0156777777777777777771',
  '                  0356777777777777777770',
  '                 016666777777777700877770',
  '                 1017666657777770E0077770',
  '                11E01666666567770000777701',
  '              111E11E111A965667771077771331',
  '            1156610E11E119AAAABBBBBBB7112331',
  '           1466666111111010BBBBBBBBBBB940111',
  '          046666665111E11111BBBBBBBBBBA91',
  '          0666665555111111E112BBBBBBBAA41',
  '         0566655566661111111E11BBBBBBBAAA1',
  '        03555556666666665111111ABBBBBBBAAA0',
  '       04555556666666555554113AAABBBBBBBAA1',
  '       0555466666666555555599AAAAABBBBBBBAA1',
  '      1555366666655555555554AA9AAABBBBBBBAA1',
  '      1553366666355555555544AAAAABBBBBBBAAA1',
  '      1333336663355555554444AAAABBBBBBBAAAA1',
  '     04435433333555553334443AAAABBBBBBAAAAA1',
  '     03345544333333333344443AAABBBBBBAAAAA0',
  '   200155554333344443344442AAAABBBBBAAAAAA0',
  '  133331554345444453344442AAABBBBBBAAAAAA91',
  ' 0433333112555544532444429AABBBBBBAAAAAA91',
  ' 134333333325554222222229AAABBBB9999AAAA50',
  '001232333333222222222999AAAAAA9999999A951',
  '0332220010222222499999999AAAA999999999541',
  '0343333321444444999999999999999999994441',
  ' 11333331113444444444999999999999944441',
  '   10011   134444444444449999444444411',
  '            013444444444444444444411',
  '              011111111111111111111',
];

// The loose wing in the flight study. Keep the separate round feather tips and
// warm coverts when rotating the fan through intermediate poses.
const flightFan = [
  '     01110',
  '    1333301',
  '   0333336611',
  '   033336666611',
  '   03333666666010',
  '   0133366666666310',
  '   11333366666666641',
  '  11012336666666666601',
  ' 13333211266666666666911',
  '13333334622466666666999910',
  '03333366666222666664999969010',
  '133335666666662222343999996921',
  '1133336666666666649999999999611',
  ' 103333666666666649999999999991',
  '  11333366666666633669999999991',
  '   1111111256666653339999999990',
  '  02333323222222223399999999991',
  '  1333335666666666399999999991',
  '  0333336666666666633929999991',
  '  13333336666666666213699999A1',
  '   23333376666664222499999990',
  '   033333366651113554A9949991',
  '    001111112166665553339991',
  '     00033336666665663234410',
  '     0133333666666551453331',
  '     013333366666621555540',
  '     12233333655211555540',
  '      103333322135555520',
  '        111222333455001',
  '          03333333314',
  '           13333200',
  '            01111',
];

module.exports = async function buildDove({root, sharp, W, H, blank, clone, hex, pixel, set, line, polygon, sheetPixels, validateFrames}) {
  const colors = ['282326', '37343a', '5d545b', '797076', '8e8082', '9d8d8d', 'a99899', 'b6a9ac',
    'c8bbbd', 'a98e88', 'bb9c95', 'cdaeaa', 'af7284', 'd094a0', 'f7f4e9'].map(hex);
  const [ink, , , , , , , face, , , cheek, , foot, toe] = colors;
  const eyeColors = [ink, colors[1], colors[14]].map(color => Buffer.from(color));
  const base = blank();
  standing.forEach((row, y) => [...row].forEach((key, x) => {
    if (key !== ' ') set(base, 26 + x, 49 + y, colors[parseInt(key, 16)]);
  }));

  // Keep the expression on its own pixel grid so body motion cannot resize it.
  const eyeLeft = 58, eyeTop = 56;
  const eyePixels = [];
  const faceBase = clone(base);
  for (let y = eyeTop; y < eyeTop + 4; y++) for (let x = eyeLeft; x < eyeLeft + 4; x++) {
    const color = pixel(base, x, y);
    if (eyeColors.some(eyeColor => color.equals(eyeColor))) {
      eyePixels.push([x - eyeLeft, y - eyeTop, color]);
      set(faceBase, x, y, face);
    }
  }

  function drawEye(dst, lid, left, top) {
    if (lid === 'open') {
      for (const [x, y, color] of eyePixels) set(dst, left + x, top + y, color);
      return;
    }
    const arc = lid === 'closed' ? [2, 3, 3, 2] : [2, 1, 1, 2];
    arc.forEach((y, x) => set(dst, left + x, top + y, ink));
    if (lid === 'soft') {
      set(dst, left + 1, top + 2, ink);
      set(dst, left + 2, top + 2, ink);
    }
    if (lid === 'happy') {
      set(dst, left + 2, top + 4, cheek);
      set(dst, left + 3, top + 4, cheek);
    }
  }

  function drawFace(bill) {
    if (!bill) return faceBase;
    const dst = clone(faceBase);
    line(dst, 64, 61, 69, 61, ink);
    line(dst, 65, 62, 69-bill, 62+bill, ink);
    line(dst, 65, 62, 68-bill, 61+bill, foot);
    return dst;
  }

  function drawFoot(dst, x, y) {
    polygon(dst, [[x-2,y-3],[x+1,y-3],[x+2,y-2],[x+3,y-2],[x+3,y-1],
      [x+1,y-1],[x+1,y],[x-1,y],[x-1,y-1],[x-3,y-1],[x-3,y-2]], foot, ink);
    set(dst, x, y-2, toe);
    set(dst, x+1, y-2, toe);
  }

  const wingAngles = [50, 25, 0, -37, -76];
  function drawWing(dst, pivotX, pivotY, angle, scaleX = 1, scaleY = 1, tucked = false) {
    const c = Math.cos(angle * Math.PI / 180), s = Math.sin(angle * Math.PI / 180);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      const dx = x - pivotX, dy = y - pivotY;
      const u = Math.round(28 + (dx*c + dy*s) / scaleX);
      const v = Math.round(15 + (dy*c - dx*s) / scaleY);
      const key = flightFan[v]?.[u];
      if (!key || key === ' ') continue;
      const index = parseInt(key, 16);
      // The far wing peeks out behind the neck, in shadow.
      const shade = tucked && index > 1 ? (index === 2 ? 2 : 4) : index;
      set(dst, x, y, colors[shade]);
    }
  }

  function body({bend = 0, tilt = 0, nod = 0, stretch = 0, dx = 0, dy = 0,
    step = [0,0,0,0], lid = 'open', bill = 0, glance = 0, wingbeat = null} = {}) {
    const dst = blank(), src = drawFace(bill);
    const upperAt = y => Math.max(0, Math.min(1, (83 + dy - y) / 31));
    const frontAt = x => Math.max(0, Math.min(1, (x - 43) / 18));
    if (wingbeat !== null && wingbeat < 3)
      drawWing(dst, 53, 55+dy, 78-wingbeat*10, .48, .45, true);
    for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) {
      const upper = upperAt(y), front = frontAt(x);
      const sx = Math.round(52 + (x - 52 - dx - (tilt + nod * front) * upper) / (1 + stretch * upper));
      const sy = Math.round(y - dy - (bend + nod * front) * upper);
      if (sx >= 0 && sx < W && sy >= 0 && sy < H) {
        const color = pixel(src, sx, sy);
        if (color[3]) set(dst, x, y, color);
      }
    }
    // Follow the deformed head with the eye center, then draw the eye at its
    // original size. Sampling it with the body duplicates or drops pixels.
    const u = eyeLeft + glance + 1.5, v = eyeTop + 1.5;
    let eyeX = u + dx, eyeY = v + dy;
    for (let i = 0; i < 6; i++) {
      const upper = upperAt(eyeY), front = frontAt(eyeX);
      eyeX = 52 + dx + (tilt + nod * front) * upper + (u - 52) * (1 + stretch * upper);
      eyeY = v + dy + (bend + nod * front) * upper;
    }
    drawEye(dst, lid, Math.round(eyeX - 1.5), Math.round(eyeY - 1.5));
    if (wingbeat !== null) {
      // Hinge the near wing below the speckled collar. Foreshorten the ends of
      // the stroke so the fan curls back without changing the head or feet.
      const vertical = wingbeat === 0 || wingbeat === 4;
      drawWing(dst, wingbeat === 0 ? 47 : 50, (wingbeat === 4 ? 64 : 66)+dy, wingAngles[wingbeat],
        wingbeat === 0 ? .85 : .94, vertical ? .81 : .89);
    }
    if (step) {
      const [farDx, farLift, nearDx, nearLift] = step;
      drawFoot(dst, 57+farDx+dx, 85+dy-farLift);
      drawFoot(dst, 46+nearDx+dx, 85+dy-nearLift);
    }
    return dst;
  }

  const neutral = body();
  function peck(depth) {
    if (!depth) return neutral;
    const dst = clone(neutral);
    const src = clone(drawFace(depth >= 8 ? 1 : 0));
    drawEye(src, depth >= 8 ? 'closed' : 'open', eyeLeft, eyeTop);
    const headBottom = 61, join = 76;
    for (let x = 0; x < W; x++) {
      // Translate the head without resampling its one-pixel outline. Blend
      // the lower neck back into the stationary belly and feet.
      const shift = Math.round(depth * Math.max(0, Math.min(1, (x - 39) / 17)));
      const headEnd = headBottom + shift;
      for (let y = 0; y < join; y++) {
        const sy = y <= headEnd ? y - shift : Math.round(headBottom + (y - headEnd) * (join - headBottom) / (join - headEnd));
        set(dst, x, y, sy >= 0 ? pixel(src, x, sy) : [0,0,0,0]);
      }
    }
    return dst;
  }
  const sequence = (inputs, draw) => inputs.map(draw);
  const crouch = (bend) => body({bend, stretch: bend * .012});
  const wings = (steps, dy = 0) => sequence(steps, (wingbeat) => body({wingbeat, dy, step: null, tilt: 2}));
  const frames = {
    idle: [neutral,neutral,neutral,body({bend:-1,stretch:.028}),neutral,neutral],
    blink: sequence(['open','closed','closed','open'], lid => body({lid})),
    look_around: sequence([0,-2,-2,0], glance => body({glance, tilt:glance})),
    walk: sequence([[0,0,0,0],[2,2,-1,0],[4,0,-2,0],[0,0,0,0],[-1,0,2,2],[-2,0,4,0]],
      (step, i) => body({step, tilt:[0,1,2,0,1,2][i], bend:[0,-1,0,0,-1,0][i]})),
    hop: sequence([0,3,-1,-2,-1,2,0], bend => body({bend, tilt: 1, stretch: bend * .015})),
    crouch_down: sequence([0,2,4,5], crouch),
    crouch_hold: sequence([5,4], crouch),
    stand_up: sequence([5,3,1,0], crouch),
    takeoff: [crouch(3),crouch(1),...wings([3,1,0,2,3],-2)],
    fly: wings([0,0,1,2,3,4,4,3,2,1,0,0], -3),
    land: [...wings([1,2,3], -2), crouch(4),crouch(2),neutral],
    dragged: sequence([0,1,2,2,1,0,0,-1,-2,-2,-1,0],
      (tilt, i) => body({tilt, stretch:-.06, step:[-2,i%3,3,(i+1)%3]})),
    preen: sequence([0,3,6,6,3,0], (nod, i) => body({nod, tilt:-nod*1.4, lid:i>=2&&i<=3?'closed':'open'})),
    eat: sequence([0,4,9,9,4,0], peck),
    call: sequence([0,1,2,1,0], bill => body({bill, bend:-bill, tilt:bill})),
    coo: sequence([0,1,2,2,1,0], bill => body({bill, bend:-bill, stretch:bill*.036})),
    pet_happy: sequence([0,2,4,3], (bend, i) => body({bend, stretch:.065, lid:i === 0 ? 'soft' : 'happy'})),
    scritch_content: sequence([3,6,8,8,6,4], (bend, i) => body({bend, stretch:bend*.015, lid:i === 5 ? 'soft' : 'happy'})),
    sleep: sequence([6,5], bend => body({bend, stretch:.08, lid:'closed'})),
    wake_up: sequence([6,4,2,-1,0], (bend, i) => body({bend, lid:i<2?'closed':'open'})),
    special_67: sequence([0,2,4,3,0,-3,-4,-2,0,2,4,3,0,-3,-1,0], tilt => body({tilt})),
  };
  const shared = require('../assets/game/manifest.json').dove;
  const {special_67} = require('../assets/windows/special/manifest.json').dove.animations;
  const metadata = {...shared.animations, scritch_content: {...shared.animations.pet_happy, frameCount: 6, fps: 10}, special_67};
  const target = path.join(root, 'assets/windows/dove');
  fs.mkdirSync(path.join(target, 'sheet'), {recursive:true});
  const animations = {};
  for (const [state, def] of Object.entries(metadata)) {
    const list = frames[state];
    if (list?.length !== def.frameCount) throw new Error(`Wrong frame count for dove/${state}`);
    validateFrames('dove', state, list);
    const filename = `${state}.png`;
    await sharp(sheetPixels(list), {raw:{width:W*list.length,height:H,channels:4}}).png()
      .toFile(path.join(target, 'sheet', filename));
    animations[state] = {...def, file:`windows-dove/${filename}`};
  }
  fs.writeFileSync(path.join(target, 'manifest.json'), JSON.stringify({dove:{...shared, animations}}, null, 2)+'\n');
  console.log(`Built ${Object.keys(animations).length} Windows dove animations.`);
};
