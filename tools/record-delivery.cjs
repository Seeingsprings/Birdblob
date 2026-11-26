const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),cp=require('node:child_process');
const root=path.resolve(__dirname,'..'),out=path.join(root,'output');
const names=['Bird.exe-Web-Demo.html','Bird.exe-Web-Build.zip','Bird.exe-source.zip','Bird-0.1.0-Windows.exe'];
const files=names.map(name=>{const file=path.join(out,name),bytes=fs.readFileSync(file);return {file:name,bytes:bytes.length,sha256:crypto.createHash('sha256').update(bytes).digest('hex')}});
if(fs.readFileSync(path.join(out,names[3])).subarray(0,2).toString()!=='MZ')throw Error('Windows executable missing PE header');
const listed=cp.spawnSync('tar.exe',['-tf',path.join(out,'Bird.exe-source.zip')],{encoding:'utf8'});if(listed.status!==0)throw Error('Cannot inspect source archive');
const entries=listed.stdout.split(/\r?\n/).filter(Boolean);if(entries.some(f=>/app\/(node_modules|\.runtime43|release|dist|\.git)(\/|$)/.test(f)))throw Error('Source archive contains excluded runtime/cache');
const manifest=JSON.parse(fs.readFileSync(path.join(root,'assets/game/manifest.json'),'utf8'));
const animations=Object.values(manifest).flatMap(c=>Object.values(c.animations));
const result={date:'2026-11-26',version:'0.1.0',files,sourceArchiveEntries:entries.length,
  checks:{typescript:'passed',coreTests:{passed:12,failed:0},webBuild:'passed',offlineHtmlStructure:'passed',offlineFileProtocolBrowserQA:'not performed: browser policy allows only HTTP/HTTPS',dependencyAudit:{knownVulnerabilities:0},sprites:{sheets:animations.length,frames:animations.reduce((s,a)=>s+a.frameCount,0)},audioWavs:12},
  desktop:{runtime:'43.8.13',build:'last successful portable build',realTransparentWindow:'verified',backgroundMousePassthrough:'verified with native background click counter 0 -> 1',heronMenuAction:'verified',sourceMatchesLatest:false,pendingSourceFixes:['Cancel queued audio after muting','Preserve speech during continuous petting','Synchronize quiet state in system tray'],latestRebuild:'not executed: automatic approval review usage limit'},
  publication:{siteProjectId:'appgprj_6b0704061684819189cf031d00001eed',published:false,blocker:'Automatic review rejected source repository preparation/push; explicit authorization is needed before uploading source and assets to Sites and publishing publicly'}};
fs.writeFileSync(path.join(out,'delivery.json'),JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify({files:files.map(({file,bytes})=>({file,bytes})),sourceArchiveEntries:entries.length,sourceArchiveExcludesCaches:true},null,2));
