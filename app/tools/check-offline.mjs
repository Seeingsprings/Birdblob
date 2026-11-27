import {readFileSync} from 'node:fs';import path from 'node:path';import {createHash} from 'node:crypto';import {SourceTextModule} from 'node:vm';import assert from 'node:assert/strict';
const file=path.resolve(import.meta.dirname,'../../output/Bird.exe-Web-Demo.html');
const html=readFileSync(file,'utf8');
const assets=JSON.parse(html.match(/<script id="bird-offline-assets" type="application\/json">([\s\S]*?)<\/script>/)[1]);
const code=html.match(/<script type="module">([\s\S]*?)<\/script>/)[1];
new SourceTextModule(code); // Parse only: never executes application or browser code.
const hash=createHash('sha256').update(code).digest('base64');assert.ok(html.includes("'sha256-"+hash+"'"));
assert.ok(!/<script[^>]+src=|<link[^>]+rel="stylesheet"/.test(html));
const decode=(name)=>{assert.ok(assets[name],name+' must be embedded');return Buffer.from(assets[name].split(',')[1],'base64')};
const manifest=JSON.parse(decode('assets/game/manifest.json').toString());let frames=0,sheets=0;
for(const c of Object.values(manifest))for(const animation of Object.values(c.animations)){
  const png=decode(animation.file.replace(/^\//,''));assert.equal(png.subarray(1,4).toString(),'PNG');assert.equal(png.readUInt32BE(16),96*animation.frameCount);assert.equal(png.readUInt32BE(20),96);frames+=animation.frameCount;sheets++;
}
for(const bird of ['crow','heron','gull','dove'])for(let n=1;n<=3;n++){const wav=decode(`assets/audio/${bird}-call-${n}.wav`);assert.equal(wav.subarray(0,4).toString(),'RIFF');assert.equal(wav.subarray(8,12).toString(),'WAVE')}
for(const name of ['flap','peck','step','shiny','collect','pet','dove-coo-long'])decode(`assets/audio/${name}.wav`);
for(const name of ['crow','night-heron-rest','night-heron-curious','night-heron-tall','gull','dove'])decode(`assets/birds/${name}.png`);
console.log(`Offline HTML validation passed: valid module syntax, matching CSP hash, ${sheets} sheets / ${frames} frames, 19 WAVs, no external entry or stylesheet.`);
