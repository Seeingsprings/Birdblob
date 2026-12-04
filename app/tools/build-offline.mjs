import {readFileSync,writeFileSync,readdirSync,mkdirSync} from 'node:fs';
import path from 'node:path';import {createHash} from 'node:crypto';
const root=path.resolve(import.meta.dirname,'..'),dist=path.join(root,'dist');
let html=readFileSync(path.join(dist,'index.html'),'utf8');
const scriptMatch=html.match(/<script type="module"[^>]*src="([^"]+)"[^>]*><\/script>/);
const styleMatch=html.match(/<link rel="stylesheet"[^>]*href="([^"]+)"[^>]*>/);
if(!scriptMatch||!styleMatch)throw Error('Expected one Vite entry and stylesheet');
const script=readFileSync(path.resolve(dist,scriptMatch[1]),'utf8').replace(/\n?\/\/# sourceMappingURL=.*$/m,'');
const style=readFileSync(path.resolve(dist,styleMatch[1]),'utf8');
const assets={};
const mime={'.png':'image/png','.json':'application/json','.wav':'audio/wav'};
for(const folder of ['game','audio','birds','habitats']){
  const walk=(dir)=>{for(const entry of readdirSync(dir,{withFileTypes:true})){const file=path.join(dir,entry.name);if(entry.isDirectory())walk(file);else if(mime[path.extname(file)]&&!entry.name.includes('@')&&!(folder==='birds'&&!['crow.png','night-heron-rest.png','night-heron-curious.png','night-heron-tall.png','gull.png','dove.png'].includes(entry.name))){assets[path.relative(dist,file).split(path.sep).join('/')]='data:'+mime[path.extname(file)]+';base64,'+readFileSync(file).toString('base64')}}};
  walk(path.join(dist,'assets',folder));
}
const hash=createHash('sha256').update(script).digest('base64');
html=html.replace(scriptMatch[0],'').replace(styleMatch[0],()=>'<style>'+style+'</style>');
html=html.replace("script-src 'self'",`script-src 'sha256-${hash}'`).replace("connect-src 'self'","connect-src 'self' data:");
html=html.replace('</body>',()=>`<script id="bird-offline-assets" type="application/json">${JSON.stringify(assets)}</script><script type="module">${script}</script></body>`);
const file=process.argv[2]?path.resolve(process.argv[2]):path.resolve(root,'../output/Birdblob-Web-Demo.html');
mkdirSync(path.dirname(file),{recursive:true});writeFileSync(file,html);
console.log('Self-contained offline Web Demo: '+file+' ('+Buffer.byteLength(html)+' bytes)');
