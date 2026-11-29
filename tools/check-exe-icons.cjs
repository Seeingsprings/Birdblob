// Read Windows resources; never modifies the executable or the OS icon cache.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const {NtExecutable,NtExecutableResource}=require('../app/node_modules/resedit');
const root=path.resolve(__dirname,'..'),ico=fs.readFileSync(path.join(root,'app/electron/icon.ico'));
const sha=buffer=>crypto.createHash('sha256').update(buffer).digest('hex');
const expected=[];for(let i=0;i<ico.readUInt16LE(4);i++){const p=6+i*16,offset=ico.readUInt32LE(p+12),length=ico.readUInt32LE(p+8);expected.push({size:ico[p]||256,hash:sha(ico.subarray(offset,offset+length))})}
const files=process.argv.slice(2);if(!files.length)files.push('app/release/win-unpacked/Birdblob.exe');
for(const relative of files){
 const file=path.resolve(root,relative);const executable=NtExecutable.from(fs.readFileSync(file),{ignoreCert:true}),resources=NtExecutableResource.from(executable);
 const hashes=new Set(resources.entries.filter(e=>e.type===3).map(e=>sha(Buffer.from(e.bin))));
 for(const {size,hash}of expected)assert.ok(hashes.has(hash),`${relative}: ${size}px heron icon missing`);
 console.log(relative+': verified original night-heron resources at '+expected.map(e=>e.size).join('/')+' px');
}
