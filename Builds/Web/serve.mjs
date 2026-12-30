import { createReadStream } from 'node:fs';
import { stat } from 'node:fs/promises';
import { createServer } from 'node:http';
import { extname, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import { handleRoom } from './rooms.mjs';
import { attachRoomStream } from './room-stream.mjs';

const { WebSocketServer } = await import('ws').catch(error => {
  if (error.code !== 'ERR_MODULE_NOT_FOUND') throw error;
  return {};
});

const root = fileURLToPath(new URL('.', import.meta.url));
const port = Number(process.env.ROADSTER_PORT ?? process.env.PORT ?? '8080');
const host = process.env.ROADSTER_HOST ?? (process.env.PORT ? '0.0.0.0' : '127.0.0.1');
const lanHost = process.env.ROADSTER_LAN_HOST;
const lanAlias = Number(process.env.ROADSTER_LAN_ALIAS_PORT || 0);
const inviteBase = process.env.ROADSTER_INVITE_URL ?? process.env.RENDER_EXTERNAL_URL ??
  (lanHost ? `http://${lanHost}:${port}/` : '');
const types = {
  '.css': 'text/css; charset=utf-8',
  '.html': 'text/html; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.ico': 'image/x-icon',
  '.svg': 'image/svg+xml',
  '.wasm': 'application/wasm',
};

const serve = async (request, response) => {
  if (request.url === '/api/room') {
    try { await handleRoom(request, response, inviteBase); }
    catch (error) {
      console.error('Room request failed', error);
      if (!response.headersSent) {
        response.writeHead(500, { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
        response.end(JSON.stringify({ error: 'The multiplayer server could not process the request. Try again.' }));
      }
    }
    return;
  }
  if (request.method !== 'GET' && request.method !== 'HEAD') {
    response.writeHead(405, { Allow: 'GET, HEAD' }).end();
    return;
  }
  try {
    const urlPath = decodeURIComponent(new URL(request.url, 'http://localhost').pathname);
    if (urlPath === '/healthz') {
      response.writeHead(200, { 'Content-Type': 'text/plain; charset=utf-8', 'Cache-Control': 'no-store' });
      response.end(request.method === 'HEAD' ? undefined : 'OK');
      return;
    }
    if (urlPath.includes('\\') || (urlPath !== '/' && urlPath !== '/index.html' &&
        urlPath !== '/roadster-browser.js' && !/^\/(Build|TemplateData)\/[^/]+$/.test(urlPath))) {
      response.writeHead(404).end();
      return;
    }
    const file = resolve(root, '.' + (urlPath === '/' ? '/index.html' : urlPath));
    if (!file.startsWith(resolve(root) + sep)) {
      response.writeHead(403).end();
      return;
    }
    const info = await stat(file);
    if (!info.isFile()) {
      response.writeHead(404).end();
      return;
    }
    const compressed = file.endsWith('.gz');
    const extension = extname(compressed ? file.slice(0, -3) : file);
    const etag = `W/"${info.size.toString(16)}-${Math.trunc(info.mtimeMs).toString(16)}"`;
    const lastModified = info.mtime.toUTCString();
    const headers = {
      'Content-Type': compressed && extension === '.data' ? 'application/gzip'
        : types[extension] ?? 'application/octet-stream',
      'Cache-Control': compressed ? 'no-cache, no-transform' : 'no-cache',
      ETag: etag,
      'Last-Modified': lastModified,
    };
    if (compressed) headers['Content-Encoding'] = 'gzip';
    const validators = request.headers['if-none-match']?.split(',').map(value => value.trim());
    if (validators ? validators.includes(etag) || validators.includes('*')
      : request.headers['if-modified-since'] === lastModified) {
      response.writeHead(304, headers).end();
      return;
    }
    response.writeHead(200, { ...headers, 'Content-Length': info.size });
    if (request.method === 'HEAD') response.end();
    else createReadStream(file).on('error', () => response.destroy()).pipe(response);
  } catch {
    response.writeHead(404).end('File not found. Build the Unity Web prototype first.');
  }
};

function listen(address, number) {
  const server = createServer(serve);
  if (WebSocketServer) attachRoomStream(server, WebSocketServer);
  server.listen(number, address, () => console.log(`Roadster is serving at http://${address}:${number}/`));
}

listen(host, port);
if (lanHost && lanHost !== host) listen(lanHost, port);
if (lanHost && lanAlias && lanAlias !== port) listen(lanHost, lanAlias);

