// Export a new clean snapshot. Never rewrite history, initialize a repo, or push.
const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'..'),version=require('../app/package.json').version;
if(cp.execFileSync('git',['status','--porcelain'],{cwd:root,encoding:'utf8'}).trim())throw Error('Commit reviewed source changes before exporting the public snapshot');
const destination=path.join(root,'output',`Birdblob-${version}-public-source-${Date.now()}`);
const files=cp.execFileSync('git',['ls-files','-z'],{cwd:root,encoding:'utf8'}).split('\0').filter(Boolean);
let exported=0;
fs.mkdirSync(destination,{recursive:true});
for(const relative of files){
 if(/(^|\/)(node_modules|\.git|\.codex|output|dist|release|bin|obj)(\/|$)/.test(relative)||/\.(exe|zip|pfx|pem|key|log)$/.test(relative))continue;
 const source=path.join(root,relative);if(!fs.statSync(source).isFile())continue;
 const target=path.join(destination,relative);fs.mkdirSync(path.dirname(target),{recursive:true});
 if(relative==='PLAN.md'||relative==='TEST-RESULTS.md')fs.writeFileSync(target,fs.readFileSync(source,'utf8').split(/\r?\n---\r?\n/)[0].trim()+'\n');else fs.copyFileSync(source,target);
 exported++;
}
const issues=[];const scan=directory=>{for(const entry of fs.readdirSync(directory,{withFileTypes:true})){const file=path.join(directory,entry.name);if(entry.isDirectory())scan(file);else if(/\.(md|json|[cm]?js|tsx?|ps1|yml|cs|csproj|html|css)$/.test(entry.name)){const text=fs.readFileSync(file,'utf8');if(/(?:[CD]:[\\/]|-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----|gh[pousr]_[A-Za-z0-9]{30,}|sk-[A-Za-z0-9]{40,})/.test(text))issues.push(path.relative(destination,file));}}};scan(destination);
if(issues.length)throw Error('Review local paths or credentials before export: '+issues.join(', '));
const archive=path.join(root,'output',`Birdblob-${version}-public-source.zip`);const result=cp.spawnSync('tar.exe',['-a','-cf',archive,'-C',destination,'.'],{encoding:'utf8'});if(result.status!==0)throw Error(result.stderr);
const bytes=fs.readFileSync(archive);fs.writeFileSync(path.join(root,'output',`public-source-${version}.json`),JSON.stringify({version,sourceCommit:cp.execFileSync('git',['rev-parse','HEAD'],{cwd:root,encoding:'utf8'}).trim(),archive:path.basename(archive),sha256:crypto.createHash('sha256').update(bytes).digest('hex'),files:exported,credentialAndPathScan:'passed',scope:'Clean working-source snapshot; no local Git history, no remote publication'},null,2));
console.log('Clean public source:',archive);
