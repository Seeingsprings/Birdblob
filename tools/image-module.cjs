// Optional external module directory remains useful for offline art tooling.
const path=require('node:path'),{createRequire}=require('node:module');
module.exports=()=>process.env.BIRD_IMAGE_MODULES?require(path.join(process.env.BIRD_IMAGE_MODULES,'sharp')):createRequire(path.join(__dirname,'../app/package.json'))('sharp');
