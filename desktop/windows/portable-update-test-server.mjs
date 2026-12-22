import { createReadStream, readFileSync, statSync, appendFileSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { basename, join } from 'node:path';

const [root, zip] = process.argv.slice(2);
const manifestName = 'windows-portable-v2.json';
const manifest = join(root, manifestName);
const log = join(root, 'http.log');

const server = createServer((request, response) => {
  appendFileSync(log, `${request.method} ${request.url}\n`);
  if (request.method === 'GET' && request.url === `/${manifestName}`) {
    const body = readFileSync(manifest);
    response.writeHead(200, { 'content-type': 'application/json', 'content-length': body.length });
    response.end(body);
  } else if (request.method === 'GET' && request.url === `/${basename(zip)}`) {
    response.writeHead(200, { 'content-type': 'application/zip', 'content-length': statSync(zip).size });
    createReadStream(zip).pipe(response);
  } else {
    response.writeHead(404).end();
  }
});
server.listen(0, '127.0.0.1', () => writeFileSync(join(root, 'port.txt'), String(server.address().port)));
