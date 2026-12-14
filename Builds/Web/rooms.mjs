import { randomBytes } from 'node:crypto';

const rooms = new Map();
const roomLimit = 128;
const playerLimit = 12;
const lifetime = 45000;
const paintChoices = new Set(['silver', 'cyan', 'red', 'gold', 'blue', 'green']);
const gates = [[-1600, 70], [-1712, 0], [-1600, -70], [-1488, 0]];

function reply(response, status, data) {
  response.writeHead(status, { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
  response.end(JSON.stringify(data));
}

function clean(now) {
  for (const [code, room] of rooms) {
    for (const [id, player] of room.players) if (now - player.seen > lifetime) room.players.delete(id);
    for (const [id, race] of room.races) {
      if (now - race.startAt > 240000) {
        for (const player of room.players.values()) if (player.race === id) player.race = null;
        room.races.delete(id);
      } else if (![...room.players.values()].some(player => player.race === id)) room.races.delete(id);
    }
    if (room.players.size === 0 && now - room.last > lifetime) rooms.delete(code);
  }
}

async function body(request) {
  let length = 0;
  const chunks = [];
  for await (const chunk of request) {
    length += chunk.length;
    if (length > 1024) return null;
    chunks.push(chunk);
  }
  return JSON.parse(Buffer.concat(chunks).toString());
}

function validPose(pose) {
  return Array.isArray(pose) && pose.length === 7 && pose.every(Number.isFinite) &&
    pose.slice(0, 3).every(value => Math.abs(value) < 2000) &&
    Math.abs(Math.hypot(...pose.slice(3)) - 1) < .03;
}

export async function handleRoom(request, response, inviteBase = '') {
  if (request.method !== 'POST') return reply(response, 405, { error: 'Use POST.' });
  if (!request.headers['content-type']?.startsWith('application/json'))
    return reply(response, 415, { error: 'Expected JSON.' });
  let data;
  try { data = await body(request); } catch { return reply(response, 400, { error: 'Invalid request.' }); }
  if (!data || typeof data !== 'object') return reply(response, 400, { error: 'Invalid request.' });

  const now = Date.now();
  clean(now);
  if (data.action === 'create') {
    if (rooms.size >= roomLimit) return reply(response, 503, { error: 'Server rooms are full.' });
    let code;
    do { code = randomBytes(4).toString('hex').toUpperCase(); } while (rooms.has(code));
    rooms.set(code, { epoch: now, last: now, players: new Map(), races: new Map() });
    return reply(response, 201, { code });
  }

  if (typeof data.code !== 'string' || !/^[A-F0-9]{8}$/.test(data.code))
    return reply(response, 400, { error: 'Enter an eight-character room code.' });
  const room = rooms.get(data.code);
  if (!room) return reply(response, 404, { error: 'Room closed. Ask your friend for a new invite.' });

  if (data.action === 'join') {
    if (room.players.size >= playerLimit) return reply(response, 409, { error: 'This room is full.' });
    const id = randomBytes(16).toString('hex');
    const label = typeof data.name === 'string' ? data.name.replace(/[^\p{L}\p{N} _-]/gu, '').trim().slice(0, 18) : '';
    room.players.set(id, { publicId: randomBytes(8).toString('hex'), name: label || 'Driver',
      seen: now, pose: null, color: paintChoices.has(data.color) ? data.color : 'silver', race: null, invites: new Map() });
    room.last = now;
    return reply(response, 200, { id, inviteBase });
  }

  const player = room.players.get(data.id);
  if (!player) return reply(response, 410, { error: 'Connection expired. Rejoin the room.' });
  if (data.action === 'leave') {
    room.players.delete(data.id);
    return reply(response, 200, {});
  }
  const roster = [...room.players.values()];
  if (data.action === 'exitRace') {
    player.race = null;
    player.pose = null;
    return reply(response, 200, {});
  }
  if (data.action === 'invite' || data.action === 'accept') {
    const friend = roster.find(entry => entry.publicId === data.target);
    if (!friend || friend === player || friend.race || player.race)
      return reply(response, 409, { error: 'Both drivers must be available in free drive.' });
    if (data.action === 'invite') {
      friend.invites.set(player.publicId, now + 20000);
      return reply(response, 200, {});
    }
    if ((player.invites.get(friend.publicId) ?? 0) < now)
      return reply(response, 410, { error: 'That race invitation expired.' });
    player.invites.clear();
    friend.invites.clear();
    const id = randomBytes(8).toString('hex');
    const racers = new Map();
    [friend, player].forEach((entry, lane) => {
      entry.race = id;
      entry.pose = null;
      racers.set(entry.publicId, { lane, name: entry.name, gate: 0, finished: null });
    });
    room.races.set(id, { startAt: now + 6500, racers });
    return reply(response, 200, {});
  }
  if (data.action !== 'sync' || (data.pose !== null && !validPose(data.pose)))
    return reply(response, 400, { error: 'Invalid player position.' });
  player.seen = room.last = now;
  if (paintChoices.has(data.color)) player.color = data.color;
  const isRacePose = data.pose && data.pose[0] < -1400;
  player.pose = Boolean(isRacePose) === Boolean(player.race) ? data.pose : null;
  const race = room.races.get(player.race);
  let raceState = null;
  if (race) {
    const racer = race.racers.get(player.publicId);
    const pose = player.pose;
    if (pose && now >= race.startAt && racer.gate < gates.length && Math.abs(pose[1] - 16) < 7) {
      const [x, z] = gates[racer.gate];
      if (Math.hypot(pose[0] - x, pose[2] - z) < 20) {
        racer.gate++;
        if (racer.gate === gates.length) racer.finished = (now - race.startAt) / 1000;
      }
    }
    const results = [...race.racers.values()].filter(entry => entry.finished !== null)
      .sort((a, b) => a.finished - b.finished).map(entry => ({ name: entry.name, seconds: entry.finished }));
    raceState = { id: player.race, lane: racer.lane, gate: racer.gate,
      countdown: Math.max(0, (race.startAt - now) / 1000), results,
      finished: racer.finished !== null };
  }
  const peers = [];
  const drivers = [];
  for (const other of roster) {
    if (other === player) continue;
    if ((player.invites.get(other.publicId) ?? 0) < now) player.invites.delete(other.publicId);
    drivers.push({ id: other.publicId, name: other.name, racing: Boolean(other.race), invite: player.invites.has(other.publicId) });
    if (!other.pose || other.race !== player.race) continue;
    const [x, y, z, qx, qy, qz, qw] = other.pose;
    peers.push({ id: other.publicId, name: other.name, color: other.color, x, y, z, qx, qy, qz, qw });
  }
  return reply(response, 200, { peers, drivers, race: raceState, color: player.color,
    count: room.players.size, seconds: (now - room.epoch) / 1000 });
}
