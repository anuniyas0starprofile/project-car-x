import { handleRoomAction, readRoomSnapshot } from './rooms.mjs';

export function attachRoomStream(server, WebSocketServer) {
  const stream = new WebSocketServer({ noServer: true, maxPayload: 1024, perMessageDeflate: false });
  const clients = new Map();

  server.on('upgrade', (request, socket, head) => {
    if (request.url !== '/api/room-stream' || stream.clients.size >= 512) {
      socket.destroy();
      return;
    }
    stream.handleUpgrade(request, socket, head, client => stream.emit('connection', client));
  });

  stream.on('connection', client => {
    let session, updatedAt = 0;
    const timeout = setTimeout(() => {
      if (!session) client.terminate();
    }, 5000);
    client.on('error', () => client.terminate());
    client.on('close', () => {
      clearTimeout(timeout);
      if (clients.get(session?.id)?.client === client) clients.delete(session.id);
    });
    client.on('message', (raw, binary) => {
      if (session && clients.get(session.id) !== session) return;
      let data;
      try { data = binary ? null : JSON.parse(raw.toString()); } catch { /* Reject malformed input below. */ }
      if (data?.action !== 'sync' || (session && (session.id !== data.id || session.code !== data.code))) {
        client.close(1008, 'Invalid room update');
        return;
      }
      const now = Date.now();
      if (now - updatedAt < 80) return;
      updatedAt = now;
      handleRoomAction(data, (status, value) => {
        if (status !== 204) {
          client.send(JSON.stringify({ status, error: value.error }));
          client.close(1008, 'Room update failed');
          return;
        }
        if (!session) {
          session = { client, code: data.code, id: data.id };
          clients.get(data.id)?.client.close(1000, 'Replaced');
          clients.set(data.id, session);
        }
        if (Number.isFinite(data.sentAt) && client.bufferedAmount <= 32768)
          client.send(JSON.stringify({ echo: data.sentAt }));
      }, '', true);
    });
  });

  const ticker = setInterval(() => {
    const now = Date.now();
    for (const { client, code, id } of clients.values()) {
      if (client.readyState !== 1 || client.bufferedAmount > 32768) continue;
      const snapshot = readRoomSnapshot(code, id, now);
      if (snapshot) client.send(JSON.stringify({ snapshot }));
      else {
        client.send(JSON.stringify({ status: 410, error: 'Connection expired. Rejoin the room.' }));
        client.close(1000, 'Session expired');
      }
    }
  }, 100);
  ticker.unref();
  server.on('close', () => clearInterval(ticker));
}
