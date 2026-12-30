import { randomBytes } from 'node:crypto';
import { readFileSync } from 'node:fs';

const rooms = new Map();
const roomLimit = 128;
const requestedCapacity = Number(process.env.ROADSTER_ROOM_CAPACITY ?? 100);
const playerLimit = Number.isInteger(requestedCapacity) && requestedCapacity >= 2 && requestedCapacity <= 100
  ? requestedCapacity : 100;
const raceLimit = 12;
const communityRaceLimit = 6;
const privateLimit = 12;
const capacity = room => room.public ? playerLimit : privateLimit;
const lifetime = 45000;
let lastCleanup = 0;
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
    .map(([code, room]) => ({ code, name: room.name, count: room.players.size, maximum: capacity(room) }))
    .sort((a, b) => b.count - a.count);
}

function addDriver(room, now, data) {
  const id = randomBytes(16).toString('hex');
  room.players.set(id, { publicId: randomBytes(8).toString('hex'), name: label(data.name, 'Driver'),
    seen: now, pose: null, color: paintChoices.has(data.color) ? data.color : 'silver',
    race: null, ready: false, invites: new Map(), nearbyInvites: new Map() });
  room.last = now;
  return id;
}

function beginRace(room, entries, rules, now, community = false) {
  const id = randomBytes(8).toString('hex');
  const racers = new Map();
  entries.forEach((entry, lane) => {
    entry.race = id;
    entry.pose = null;
    entry.invites.clear();
    racers.set(entry.publicId, { lane, name: entry.name, color: entry.color, gate: 0, finished: null, distance: Infinity });
  });
  const total = routeById.get(rules.route).checks * rules.laps;
  room.races.set(id, { startAt: now + rules.countdown * 1000, racers, total, rules, community });
}

function nearby(first, second) {
  const a = first.pose, b = second.pose;
  return !first.race && !second.race && a && b && Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]) <= 26;
}

function communityRace(room) {
  return [...room.races].find(([, race]) => race.community);
}

function advanceCommunityEvent(room, now) {
  const proposal = room.proposal;
  if (!proposal?.community || now < proposal.expires) return;
  const freeDrivers = new Map([...room.players.values()].filter(driver => !driver.race)
    .map(driver => [driver.publicId, driver]));
  const starters = [...proposal.answers].filter(([id, state]) => state === 'ready' && freeDrivers.has(id))
    .slice(0, communityRaceLimit).map(([id]) => freeDrivers.get(id));
  if (starters.length >= 2) beginRace(room, starters, proposal.rules, now, true);
  room.proposal = null;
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
    advanceCommunityEvent(room, now);
    if (room.proposal && !room.proposal.community && (now > room.proposal.expires ||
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
  return handleRoomAction(data, (status, value) => reply(response, status, value), inviteBase);
}

export function handleRoomAction(data, respond, inviteBase = '', updateOnly = false) {
  if (!data || typeof data !== 'object') return respond(400, { error: 'Invalid request.' });

  const now = Date.now();
  if (!updateOnly || now - lastCleanup >= 100) {
    clean(now);
    lastCleanup = now;
  }
  if (data.action === 'list') return respond(200, { rooms: publicRooms(), routes: publicRoutes });
  if (data.action === 'quickJoin') {
    const available = publicRooms().find(room => room.count < playerLimit);
    const code = available?.code ?? createRoom(now, { public: true });
    if (!code) return respond(503, { error: 'Server rooms are full.' });
    const id = addDriver(rooms.get(code), now, data);
    return respond(200, { code, id, inviteBase, routes: publicRoutes });
  }
  if (data.action === 'create' || data.action === 'quick') {
    const existing = data.action === 'quick' && publicRooms().find(room => room.count < playerLimit);
    const code = existing ? existing.code : createRoom(now, {
      ...data, public: data.action === 'quick' || data.public === true
    });
    return code ? respond(201, { code }) : respond(503, { error: 'Server rooms are full.' });
  }

  if (typeof data.code !== 'string' || !/^[A-F0-9]{8}$/.test(data.code))
    return respond(400, { error: 'Enter an eight-character room code.' });
  const room = rooms.get(data.code);
  if (!room) return respond(404, { error: 'Room closed. Ask your friend for a new invite.' });

  if (data.action === 'join') {
    if (room.players.size >= capacity(room)) return respond(409, { error: 'This room is full.' });
    const id = addDriver(room, now, data);
    return respond(200, { id, inviteBase, routes: publicRoutes });
  }

  const player = room.players.get(data.id);
  if (!player || now - player.seen > lifetime)
    return respond(410, { error: 'Connection expired. Rejoin the room.' });
  if (data.action === 'leave') {
    room.players.delete(data.id);
    return respond(200, {});
  }
  const roster = data.action === 'sync' ? [] : [...room.players.values()];
  const host = roster[0];
  if (data.action === 'challengeNearby' || data.action === 'acceptNearby') {
    const opponent = roster.find(driver => driver.publicId === data.target);
    if (!room.public || !opponent || opponent === player || !nearby(player, opponent))
      return respond(409, { error: 'Drive within 26 metres of a free driver to start a public race.' });
    if (room.proposal || communityRace(room))
      return respond(409, { error: 'This room already has a race announcement or a live race.' });
    if (data.action === 'challengeNearby') {
      opponent.nearbyInvites.set(player.publicId, now + 25000);
      return respond(200, {});
    }
    if ((player.nearbyInvites.get(opponent.publicId) ?? 0) < now)
      return respond(410, { error: 'The nearby challenge expired.' });
    player.nearbyInvites.clear();
    opponent.nearbyInvites.clear();
    room.proposal = { community: true, host: opponent.publicId, expires: now + 16000,
      rules: { route: 'ridge', start: 0, laps: 1, countdown: 6 },
      answers: new Map([[opponent.publicId, 'ready'], [player.publicId, 'ready']]) };
    return respond(201, {});
  }
  if (data.action === 'propose') {
    if (player !== host) return respond(403, { error: 'The room host sets up the race.' });
    if (player.race || roster.filter(driver => !driver.race).length < 2)
      return respond(409, { error: 'Two available drivers are needed.' });
    const route = routeById.get(data.route);
    if (!route || ![0, 1].includes(data.start) || !Number.isInteger(data.laps) || data.laps < 1 ||
        data.laps > route.maxLaps || ![5, 8, 12].includes(data.countdown))
      return respond(400, { error: 'Select valid race settings.' });
    room.proposal = { host: player.publicId, expires: now + 90000,
      rules: { route: route.id, start: data.start, laps: data.laps, countdown: data.countdown },
      answers: new Map([[player.publicId, 'ready']]) };
    return respond(201, {});
  }
  if (data.action === 'raceReply' || data.action === 'raceStart' || data.action === 'raceCancel') {
    const proposal = room.proposal;
    if (!proposal) return respond(409, { error: 'This race invitation has closed.' });
    if (data.action === 'raceReply') {
      if (player.race || !['joined', 'ready', 'declined'].includes(data.answer))
        return respond(409, { error: 'Return to free drive before joining a race.' });
      const entered = answer => answer === 'joined' || answer === 'ready';
      const limit = proposal.community ? communityRaceLimit : raceLimit;
      if (entered(data.answer) && !entered(proposal.answers.get(player.publicId)) &&
          roster.filter(driver => entered(proposal.answers.get(driver.publicId))).length >= limit)
        return respond(409, { error: 'The starting grid is full.' });
      proposal.answers.set(player.publicId, proposal.community && entered(data.answer) ? 'ready' : data.answer);
      return respond(200, {});
    }
    if (proposal.community) return respond(409, { error: 'The public race starts automatically.' });
    if (player !== host) return respond(403, { error: 'Only the host can start or cancel this race.' });
    if (data.action === 'raceStart') {
      const entered = roster.filter(driver => !driver.race &&
        ['joined', 'ready'].includes(proposal.answers.get(driver.publicId)));
      if (entered.length < 2 || entered.some(driver => proposal.answers.get(driver.publicId) !== 'ready'))
        return respond(409, { error: 'At least two drivers must join, and all entrants must be ready.' });
      beginRace(room, entered, proposal.rules, now);
    }
    room.proposal = null;
    return respond(200, {});
  }
  if (data.action === 'exitRace') {
    player.race = null;
    player.pose = null;
    return respond(200, {});
  }
  if (data.action === 'invite' || data.action === 'accept') {
    const friend = roster.find(entry => entry.publicId === data.target);
    if (!friend || friend === player || friend.race || player.race)
      return respond(409, { error: 'Both drivers must be available in free drive.' });
    if (data.action === 'invite') {
      friend.invites.set(player.publicId, now + 20000);
      return respond(200, {});
    }
    if ((player.invites.get(friend.publicId) ?? 0) < now)
      return respond(410, { error: 'That race invitation expired.' });
    beginRace(room, [friend, player], { route: 'ridge', start: 0, laps: 1, countdown: 6.5 }, now);
    return respond(200, {});
  }
  if (data.action !== 'sync' || (data.pose !== null && !validPose(data.pose)))
    return respond(400, { error: 'Invalid player position.' });
  player.seen = room.last = now;
  if (paintChoices.has(data.color)) player.color = data.color;
  if (typeof data.name === 'string') player.name = label(data.name, 'Driver');
  if (typeof data.ready === 'boolean') player.ready = data.ready;
  const isRacePose = data.pose && data.pose[0] < -1400;
  player.pose = Boolean(isRacePose) === Boolean(player.race) ? data.pose : null;
  const race = room.races.get(player.race);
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
  }
  if (updateOnly) return respond(204, null);
  return respond(200, snapshot(room, player, data.code, now));
}

export function readRoomSnapshot(code, id, now) {
  const room = rooms.get(code);
  const player = room?.players.get(id);
  if (!player || now - player.seen > lifetime) return null;
  return snapshot(room, player, code, now);
}

function snapshot(room, player, code, now) {
  const roster = [...room.players.values()];
  const host = roster[0];
  const race = room.races.get(player.race);
  let raceState = null;
  if (race) {
    const racer = race.racers.get(player.publicId);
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
    if ((player.nearbyInvites.get(other.publicId) ?? 0) < now) player.nearbyInvites.delete(other.publicId);
    drivers.push({ id: other.publicId, name: other.name, color: other.color, ready: other.ready,
      host: other === host, racing: Boolean(other.race), invite: player.invites.has(other.publicId),
      nearby: Boolean(room.public && nearby(player, other)),
      challenge: player.nearbyInvites.has(other.publicId) });
    if (!other.pose || other.race !== player.race) continue;
    const [x, y, z, qx, qy, qz, qw] = other.pose;
    const distance = player.pose ? Math.hypot(x - player.pose[0], y - player.pose[1], z - player.pose[2]) : 0;
    if (capacity(room) <= 12 || (player.pose && distance <= 200))
      peers.push({ id: other.publicId, name: other.name, color: other.color, x, y, z, qx, qy, qz, qw, distance,
        poseTime: (other.seen - room.epoch) / 1000 });
  }
  if (capacity(room) > 12) {
    peers.sort((a, b) => a.distance - b.distance);
    peers.splice(20);
  }
  const lobby = { name: room.name, code, public: room.public, maximum: capacity(room),
    self: { name: player.name, ready: player.ready, host: player === host } };
  const proposal = room.proposal;
  const event = proposal ? { ...proposal.rules, answer: proposal.answers.get(player.publicId) ?? '',
    community: Boolean(proposal.community), remaining: Math.max(0, Math.ceil((proposal.expires - now) / 1000)),
    entrants: roster.filter(driver => proposal.answers.has(driver.publicId) &&
      proposal.answers.get(driver.publicId) !== 'declined')
      .map(driver => ({ name: driver.name, color: driver.color, ready: proposal.answers.get(driver.publicId) === 'ready' }))
  } : null;
  const active = communityRace(room);
  const watch = active ? {
    countdown: Math.max(0, Math.ceil((active[1].startAt - now) / 1000)),
    drivers: [...active[1].racers].map(([id, racer]) => {
      const pose = roster.find(driver => driver.publicId === id && driver.race === active[0])?.pose;
      return { name: racer.name, color: racer.color, x: pose?.[0] ?? -1488, z: pose?.[2] ?? 0,
        gate: racer.gate, distance: Number.isFinite(racer.distance) ? racer.distance : 999,
        finished: racer.finished ?? -1 };
    }).sort((a, b) => (a.finished < 0 ? Infinity : a.finished) - (b.finished < 0 ? Infinity : b.finished) ||
      b.gate - a.gate || a.distance - b.distance)
  } : null;
  return { peers, drivers, lobby, event, race: raceState, watch, color: player.color,
    count: room.players.size, seconds: (now - room.epoch) / 1000 };
}
