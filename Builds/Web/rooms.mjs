import { randomBytes } from 'node:crypto';
import { readFileSync } from 'node:fs';

const rooms = new Map();
const roomLimit = 128;
const playerLimit = 12;
const lifetime = 45000;
const paintChoices = new Set(['silver', 'cyan', 'red', 'gold', 'blue', 'green']);
const { routes } = JSON.parse(readFileSync(new URL('./race-rules.json', import.meta.url), 'utf8'));
const routeById = new Map(routes.map(route => [route.id, route]));
const publicRoutes = routes.map(({ id, title, maxLaps }) => ({ id, title, maxLaps }));
const label = (text, fallback, limit = 18) => typeof text === 'string'
  ? text.replace(/[^\p{L}\p{N} _-]/gu, '').trim().slice(0, limit) || fallback : fallback;

function checkpoint(rules, gate) {
  const route = routeById.get(rules.route);
  const step = gate % route.checks;
  const angle = (step + 1 + rules.start * 2) * Math.PI / 2;
  const x = -1600 + Math.cos(angle) * route.radiusX;
  const z = Math.sin(angle) * route.radiusZ;
  const ground = 16 + route.rise * (1 - Math.cos(angle)) / 2;
  const altitude = route.flight ? [6, 10, 15, 8][step] : route.jump && step === 1 ? 2.8 : 0;
  return { x, z, ground, altitude };
}

function createRoom(now, data) {
  if (rooms.size >= roomLimit) return null;
  let code;
  do { code = randomBytes(4).toString('hex').toUpperCase(); } while (rooms.has(code));
  rooms.set(code, { name: label(data.roomName, 'Swiss Free Drive', 30), public: data.public === true,
    epoch: now, last: now, players: new Map(), races: new Map(), proposal: null });
  return code;
}

function publicRooms() {
  return [...rooms].filter(([, room]) => room.public && room.players.size)
    .map(([code, room]) => ({ code, name: room.name, count: room.players.size, maximum: playerLimit }))
    .sort((a, b) => b.count - a.count);
}

function beginRace(room, entries, rules, now) {
  const id = randomBytes(8).toString('hex');
  const racers = new Map();
  entries.forEach((entry, lane) => {
    entry.race = id;
    entry.pose = null;
    entry.invites.clear();
    racers.set(entry.publicId, { lane, name: entry.name, color: entry.color, gate: 0, finished: null, distance: Infinity });
  });
  const total = routeById.get(rules.route).checks * rules.laps;
  room.races.set(id, { startAt: now + rules.countdown * 1000, racers, total, rules });
}

function reply(response, status, data) {
  response.writeHead(status, { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
  response.end(JSON.stringify(data));
}

function clean(now) {
  for (const [code, room] of rooms) {
    for (const [id, player] of room.players) if (now - player.seen > lifetime) room.players.delete(id);
    for (const [id, race] of room.races) {
      if (now - race.startAt > 480000) {
        for (const player of room.players.values()) if (player.race === id) player.race = null;
        room.races.delete(id);
      } else if (![...room.players.values()].some(player => player.race === id)) room.races.delete(id);
    }
    if (room.proposal && (now > room.proposal.expires ||
        ![...room.players.values()].some(player => player.publicId === room.proposal.host))) room.proposal = null;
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
  if (data.action === 'list') return reply(response, 200, { rooms: publicRooms(), routes: publicRoutes });
  if (data.action === 'create' || data.action === 'quick') {
    const existing = data.action === 'quick' && publicRooms().find(room => room.count < playerLimit);
    const code = existing ? existing.code : createRoom(now, {
      ...data, public: data.action === 'quick' || data.public === true
    });
    return code ? reply(response, 201, { code }) : reply(response, 503, { error: 'Server rooms are full.' });
  }

  if (typeof data.code !== 'string' || !/^[A-F0-9]{8}$/.test(data.code))
    return reply(response, 400, { error: 'Enter an eight-character room code.' });
  const room = rooms.get(data.code);
  if (!room) return reply(response, 404, { error: 'Room closed. Ask your friend for a new invite.' });

  if (data.action === 'join') {
    if (room.players.size >= playerLimit) return reply(response, 409, { error: 'This room is full.' });
    const id = randomBytes(16).toString('hex');
    room.players.set(id, { publicId: randomBytes(8).toString('hex'), name: label(data.name, 'Driver'),
      seen: now, pose: null, color: paintChoices.has(data.color) ? data.color : 'silver',
      race: null, ready: false, invites: new Map() });
    room.last = now;
    return reply(response, 200, { id, inviteBase, routes: publicRoutes });
  }

  const player = room.players.get(data.id);
  if (!player) return reply(response, 410, { error: 'Connection expired. Rejoin the room.' });
  if (data.action === 'leave') {
    room.players.delete(data.id);
    return reply(response, 200, {});
  }
  const roster = [...room.players.values()];
  const host = roster[0];
  if (data.action === 'propose') {
    if (player !== host) return reply(response, 403, { error: 'The room host sets up the race.' });
    if (player.race || roster.filter(driver => !driver.race).length < 2)
      return reply(response, 409, { error: 'Two available drivers are needed.' });
    const route = routeById.get(data.route);
    if (!route || ![0, 1].includes(data.start) || !Number.isInteger(data.laps) || data.laps < 1 ||
        data.laps > route.maxLaps || ![5, 8, 12].includes(data.countdown))
      return reply(response, 400, { error: 'Select valid race settings.' });
    room.proposal = { host: player.publicId, expires: now + 90000,
      rules: { route: route.id, start: data.start, laps: data.laps, countdown: data.countdown },
      answers: new Map([[player.publicId, 'ready']]) };
    return reply(response, 201, {});
  }
  if (data.action === 'raceReply' || data.action === 'raceStart' || data.action === 'raceCancel') {
    const proposal = room.proposal;
    if (!proposal) return reply(response, 409, { error: 'This race invitation has closed.' });
    if (data.action === 'raceReply') {
      if (player.race || !['joined', 'ready', 'declined'].includes(data.answer))
        return reply(response, 409, { error: 'Return to free drive before joining a race.' });
      proposal.answers.set(player.publicId, data.answer);
      return reply(response, 200, {});
    }
    if (player !== host) return reply(response, 403, { error: 'Only the host can start or cancel this race.' });
    if (data.action === 'raceStart') {
      const entered = roster.filter(driver => !driver.race &&
        ['joined', 'ready'].includes(proposal.answers.get(driver.publicId)));
      if (entered.length < 2 || entered.some(driver => proposal.answers.get(driver.publicId) !== 'ready'))
        return reply(response, 409, { error: 'At least two drivers must join, and all entrants must be ready.' });
      beginRace(room, entered, proposal.rules, now);
    }
    room.proposal = null;
    return reply(response, 200, {});
  }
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
    beginRace(room, [friend, player], { route: 'ridge', start: 0, laps: 1, countdown: 6.5 }, now);
    return reply(response, 200, {});
  }
  if (data.action !== 'sync' || (data.pose !== null && !validPose(data.pose)))
    return reply(response, 400, { error: 'Invalid player position.' });
  player.seen = room.last = now;
  if (paintChoices.has(data.color)) player.color = data.color;
  if (typeof data.name === 'string') player.name = label(data.name, 'Driver');
  if (typeof data.ready === 'boolean') player.ready = data.ready;
  const isRacePose = data.pose && data.pose[0] < -1400;
  player.pose = Boolean(isRacePose) === Boolean(player.race) ? data.pose : null;
  const race = room.races.get(player.race);
  let raceState = null;
  if (race) {
    const racer = race.racers.get(player.publicId);
    const pose = player.pose;
    if (pose && now >= race.startAt && racer.gate < race.total) {
      const { x, z, ground, altitude } = checkpoint(race.rules, racer.gate);
      racer.distance = Math.hypot(pose[0] - x, pose[2] - z);
      const clearance = pose[1] - ground;
      const allowedHeight = altitude ? Math.abs(clearance - altitude) < (altitude < 4 ? 1.7 : 3.5) :
        clearance > -4 && clearance < 7;
      if (racer.distance < (altitude ? 15 : 20) && allowedHeight) {
        racer.gate++;
        racer.distance = Infinity;
        if (racer.gate === race.total) racer.finished = (now - race.startAt) / 1000;
      }
    }
    const standings = [...race.racers.values()].sort((a, b) => (a.finished ?? Infinity) - (b.finished ?? Infinity) ||
      b.gate - a.gate || a.distance - b.distance || a.lane - b.lane);
    const results = standings.filter(entry => entry.finished !== null)
      .map(entry => ({ name: entry.name, seconds: entry.finished, color: entry.color }));
    raceState = { id: player.race, lane: racer.lane, gate: racer.gate,
      countdown: Math.max(0, (race.startAt - now) / 1000), results,
      finished: racer.finished !== null, route: race.rules.route, start: race.rules.start, total: race.total,
      position: standings.indexOf(racer) + 1, drivers: standings.length };
  }
  const peers = [];
  const drivers = [];
  for (const other of roster) {
    if (other === player) continue;
    if ((player.invites.get(other.publicId) ?? 0) < now) player.invites.delete(other.publicId);
    drivers.push({ id: other.publicId, name: other.name, color: other.color, ready: other.ready,
      host: other === host, racing: Boolean(other.race), invite: player.invites.has(other.publicId) });
    if (!other.pose || other.race !== player.race) continue;
    const [x, y, z, qx, qy, qz, qw] = other.pose;
    peers.push({ id: other.publicId, name: other.name, color: other.color, x, y, z, qx, qy, qz, qw });
  }
  const lobby = { name: room.name, code: data.code, public: room.public, maximum: playerLimit,
    self: { name: player.name, ready: player.ready, host: player === host } };
  const proposal = room.proposal;
  const event = proposal ? { ...proposal.rules, answer: proposal.answers.get(player.publicId) ?? '',
    entrants: roster.filter(driver => proposal.answers.has(driver.publicId) &&
      proposal.answers.get(driver.publicId) !== 'declined')
      .map(driver => ({ name: driver.name, color: driver.color, ready: proposal.answers.get(driver.publicId) === 'ready' }))
  } : null;
  return reply(response, 200, { peers, drivers, lobby, event, race: raceState, color: player.color,
    count: room.players.size, seconds: (now - room.epoch) / 1000 });
}
