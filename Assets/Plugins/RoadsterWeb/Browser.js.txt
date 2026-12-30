document.addEventListener('DOMContentLoaded', () => {
  if (location.hostname === 'project-car-x.onrender.com') {
    const game = new URL(location.href);
    game.hostname = 'roadster-world-tour.onrender.com';
    location.replace(game.href);
    return;
  }

  const mobile = /iPhone|iPad|iPod|Android/i.test(navigator.userAgent) ||
    (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
  const css = document.createElement('style');
  css.textContent = '#roadster-friends{position:fixed;z-index:20;left:50%;top:8px;transform:translateX(-50%);width:min(340px,94vw);font:14px system-ui;color:#e8f6fb;pointer-events:none}#roadster-friends summary{margin:auto;width:max-content;padding:6px 14px;border:1px solid #577782;border-radius:6px;background:#152a38;cursor:pointer;pointer-events:auto}#roadster-friends section,#roadster-rotate section{margin-top:6px;background:#10232f;padding:12px;border:1px solid #577782;border-radius:8px;pointer-events:auto}#roadster-friends label{display:block;margin-bottom:6px}#roadster-friends input,#roadster-friends button,#roadster-rotate button{color:#e8f6fb;background:#203d4e;border:1px solid #678694;border-radius:4px;padding:6px;font:inherit}#roadster-friends input{width:55%;box-sizing:border-box}#roadster-friends button{margin:3px 6px 3px 0;cursor:pointer}#roadster-friends input[readonly]{width:100%;margin-top:6px}#room-status{margin:6px 0 0}#roadster-rotate{display:none;position:fixed;inset:0;z-index:30;background:#0b1821;color:#e8f6fb;align-items:center;justify-content:center;text-align:center;font:16px system-ui}#roadster-rotate section{max-width:260px}@media (orientation:portrait){#roadster-rotate.touch-phone{display:flex}}';
  document.head.appendChild(css);
  const lobby = document.createElement('details');
  lobby.id = 'roadster-friends';
  css.textContent += '#roadster-friends{width:min(418px,94vw)}#roadster-friends section{max-height:calc(100dvh - 62px);overflow:auto;background:#10232ff5}#roadster-friends fieldset{border:0;border-top:1px solid #46616d;margin:10px 0 4px;padding:8px 0 0}#roadster-friends legend{color:#a8dbe6;padding-right:8px}#roadster-friends input[type=checkbox]{width:auto}#roadster-friends select{color:#e8f6fb;background:#203d4e;padding:5px;border:1px solid #678694;border-radius:4px;font:inherit}#roadster-friends button:hover{background:#365a6e}#roadster-friends button:disabled{opacity:.55;cursor:default}#room-lobby-title{color:#c3eef2;font-size:16px;margin:9px 0 2px}#room-drivers>div,#room-event>p{margin:4px 0}#roadster-friends .swatch{display:inline-block;width:11px;height:11px;border-radius:50%;border:1px solid #d9e9ee;margin-right:6px}';
  css.textContent += '#roadster-friends{top:auto;bottom:calc(env(safe-area-inset-bottom,0px) + 58px);display:flex;flex-direction:column-reverse}#roadster-friends[hidden],#roadster-friends:not([open]) section{display:none}#roadster-friends section{margin:0 0 6px;max-height:calc(100dvh - 115px)}#room-profile-actions{display:flex;flex-wrap:wrap;gap:6px}#room-player-list{display:flex;gap:6px;flex-wrap:wrap}#room-player-list span{background:#203d4e;border-radius:4px;padding:3px 6px}';
  lobby.hidden = true;
  lobby.innerHTML = `<summary>Players</summary><section>
    <fieldset><legend>Player profile</legend>
      <label>Name <input id="room-name" maxlength="18" placeholder="Driver"></label>
      <label>Car colour <select id="room-color"><option>silver</option><option>cyan</option><option>red</option><option>gold</option><option>blue</option><option>green</option></select></label>
    </fieldset>
    <div id="room-join-actions">
      <div id="room-profile-actions"><button id="room-quick">Join Multiplayer</button><button id="room-close">Close</button></div>
    </div>
    <p id="room-status" role="status"></p>
    <div id="room-active" hidden>
      <h2 id="room-lobby-title"></h2>
      <div id="room-player-list"></div>
      <input id="room-invite" aria-label="Invite link" readonly hidden>
      <button id="room-copy">Copy invite link</button>
      <div id="room-ready-option" hidden><label><input type="checkbox" id="room-ready"> Ready to drive</label></div>
      <div id="room-event"></div>
      <fieldset id="room-race-drivers" tabindex="-1"><legend>Race with other drivers</legend>
        <p id="room-race-help"></p><div id="room-drivers"></div></fieldset>
      <fieldset id="room-plan" hidden><legend>Plan a race</legend>
        <label>Route <select id="race-route"></select></label>
        <label>Starting grid <select id="race-start"><option value="0">East</option><option value="1">West</option></select></label>
        <label>Laps <select id="race-laps"></select></label>
        <label>Countdown <select id="race-timer"><option>5</option><option selected>8</option><option>12</option></select> seconds</label>
        <button id="race-create">Invite room to race</button>
      </fieldset>
      <div id="room-results"></div>
      <button id="room-exit-race" hidden>Return to free drive</button><button id="room-leave">Leave session</button>
      <details><summary>Private rooms</summary>
        <label>Room name <input id="room-title" maxlength="30" placeholder="Swiss Free Drive"></label>
        <button id="room-create">Create private room</button>
        <label>Room code <input id="room-code" maxlength="8" autocomplete="off" spellcheck="false"></label>
        <button id="room-join">Join by code</button>
      </details>
    </div>
  </section>`;
  document.body.appendChild(lobby);
  const raceShortcut = document.createElement('button');
  raceShortcut.id = 'roadster-races';
  raceShortcut.hidden = true;
  raceShortcut.textContent = 'Races';
  css.textContent += '#roadster-races{position:fixed;z-index:20;left:50%;transform:translateX(-50%);bottom:calc(env(safe-area-inset-bottom,0px) + 102px);padding:6px 14px;border:1px solid #577782;border-radius:6px;background:#152a38;color:#e8f6fb;font:14px system-ui;cursor:pointer}#roadster-friends[open]+#roadster-races{visibility:hidden}';
  lobby.after(raceShortcut);

  const status = lobby.querySelector('#room-status');
  const codeField = lobby.querySelector('#room-code');
  const invite = lobby.querySelector('#room-invite');
  const copyLink = lobby.querySelector('#room-copy');
  const name = lobby.querySelector('#room-name');
  const color = lobby.querySelector('#room-color');
  const drivers = lobby.querySelector('#room-drivers');
  const raceHelp = lobby.querySelector('#room-race-help');
  raceShortcut.onclick = () => {
    lobby.open = true;
    const target = lobby.querySelector('#room-event fieldset') || lobby.querySelector('#room-race-drivers');
    target.scrollIntoView({ block: 'nearest' });
  };
  const results = lobby.querySelector('#room-results');
  const exitRace = lobby.querySelector('#room-exit-race');
  const element = id => lobby.querySelector('#' + id);
  const active = element('room-active');
  const playerSummary = lobby.querySelector('summary');
  const playerList = element('room-player-list');
  const joinActions = element('room-join-actions');
  const ready = element('room-ready');
  const readyOption = element('room-ready-option');
  const notice = element('room-event');
  const plan = element('room-plan');
  const course = element('race-route');
  const laps = element('race-laps');
  let routes = [], eventKey = '', activeRace = null, eventAnnounced = false;
  let tilt = 0, neutral = null, tiltEnabled = false, tiltSample = 0, tiltSupported = false;
  const tiltButton = mobile ? document.createElement('button') : null;
  if (tiltButton) {
    tiltButton.id = 'roadster-tilt';
    tiltButton.hidden = true;
    tiltButton.textContent = 'Tilt steering';
    tiltButton.setAttribute('aria-pressed', 'false');
    css.textContent += '#roadster-tilt{position:fixed;z-index:19;left:max(12px,env(safe-area-inset-left));top:calc(env(safe-area-inset-top,0px) + 156px);color:#e8f6fb;background:#152a38;border:1px solid #577782;border-radius:6px;padding:7px 12px;font:14px system-ui}';
    document.body.appendChild(tiltButton);
    tiltButton.onclick = async () => {
      if (!tiltEnabled) {
        try {
          const sensor = window.DeviceOrientationEvent;
          if (!isSecureContext || !sensor ||
              (typeof sensor.requestPermission === 'function' && await sensor.requestPermission() !== 'granted')) {
            tiltButton.textContent = 'Tilt unavailable';
            return;
          }
        } catch {
          tiltButton.textContent = 'Tilt unavailable';
          return;
        }
      }
      tiltEnabled = !tiltEnabled;
      tiltButton.textContent = tiltEnabled ? 'Tilt on' : 'Tilt steering';
      tiltButton.setAttribute('aria-pressed', String(tiltEnabled));
      neutral = null;
      tilt = tiltSample = 0;
      document.querySelector('canvas')?.focus();
    };
    addEventListener('deviceorientation', event => {
      if (!tiltEnabled || !Number.isFinite(event.beta)) return;
      const angle = (screen.orientation?.angle ?? window.orientation ?? 0) + 360;
      const lean = event.beta * (angle % 360 === 270 ? -1 : 1);
      neutral ??= lean;
      const difference = lean - neutral;
      const target = Math.sign(difference) * Math.min(1, Math.max(0, Math.abs(difference) - 3) / 23);
      tilt += (target - tilt) * .32;
      tiltSample = Date.now();
    });
    screen.orientation?.addEventListener('change', () => { neutral = null; tilt = tiltSample = 0; });
  }
  const swatches = { silver: '#aebfc8', cyan: '#23aaaf', red: '#c62d32', gold: '#e9ab2d', blue: '#426dcb', green: '#388f61' };
  try { name.value = localStorage.getItem('roadster-display-name') ?? ''; } catch { /* Private browser storage. */ }
  name.addEventListener('change', () => {
    try { localStorage.setItem('roadster-display-name', name.value); } catch { /* Private browser storage. */ }
  });
  let session, packet, busy = false, joining = false, startDrive = false;
  let pendingSync = false;
  let lastPose = null, lastSync = 0;
  let roomSocket = null, socketRetryAt = 0, lastSocketMessage = 0, socketTransit = 0;
  let startGame = window.roadsterStartGame;
  let rosterKey = '', resultKey = '';
  async function request(data) {
    const abort = new AbortController();
    const timeout = setTimeout(() => abort.abort(), data.action === 'sync' ? 3500 : 10000);
    try {
      const response = await fetch('/api/room', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        cache: 'no-store', body: JSON.stringify(data), signal: abort.signal
      });
      const json = await response.json().catch(() => null);
      if (!response.ok || !json) {
        const message = json?.error || 'Multiplayer server unavailable. Open the shared game link and try again.';
        throw Object.assign(new Error(message), { status: response.status });
      }
      return json;
    } finally {
      clearTimeout(timeout);
    }
  }
  function clear() {
    closeRoomStream();
    socketRetryAt = 0;
    pendingSync = false;
    raceShortcut.hidden = true;
    if (session) request({ action: 'leave', ...session }).catch(() => {});
    session = null;
    invite.hidden = true;
    invite.value = '';
    packet = '{"peers":[],"count":0}';
    startDrive = false;
    drivers.replaceChildren();
    playerList.replaceChildren();
    playerSummary.textContent = 'Players';
    results.replaceChildren();
    exitRace.hidden = true;
    active.hidden = true;
    joinActions.hidden = false;
    ready.checked = false;
    readyOption.hidden = true;
    notice.replaceChildren();
    activeRace = null;
    eventAnnounced = false;
    rosterKey = resultKey = eventKey = '';
  }
  function urlFor(code) {
    const url = new URL(location.href);
    if (code) url.searchParams.set('room', code);
    else url.searchParams.delete('room');
    return url;
  }
  function enterFreeDrive() {
    startDrive = true;
    lobby.open = false;
    document.querySelector('canvas')?.focus();
    startIfReady();
  }
  function startIfReady() {
    if (!startDrive || !startGame) return;
    startDrive = false;
    if (!lastPose) startGame();
  }
  async function waitForHostedRoomServer() {
    if (location.hostname !== 'roadster-world-tour.onrender.com') return;
    const deadline = Date.now() + 75000;
    while (Date.now() < deadline) {
      const abort = new AbortController();
      const timeout = setTimeout(() => abort.abort(), 6000);
      let response, ready = false;
      try {
        response = await fetch('/healthz', { cache: 'no-store', signal: abort.signal });
        ready = response.ok && (await response.text()).trim() === 'OK';
      } catch {
        // The host may drop a health request while the free instance is starting.
      } finally {
        clearTimeout(timeout);
      }
      if (ready) return;
      if (response?.status === 404) break;
      status.textContent = 'Starting the multiplayer server…';
      lobby.hidden = false;
      lobby.open = true;
      await new Promise(resolve => setTimeout(resolve, 2500));
    }
    throw Object.assign(new Error('The multiplayer server is still unavailable. Please try again shortly.'), { status: 503 });
  }
  async function join(create, requested) {
    if (joining) return;
    joining = true;
    clear();
    status.textContent = 'Connecting…';
    try {
      await waitForHostedRoomServer();
      const profile = { name: name.value, color: color.value };
      const publicMatchmaking = create === 'quickJoin';
      let code, entry;
      if (publicMatchmaking) {
        entry = await request({ action: 'quickJoin', ...profile });
        code = entry.code;
      } else {
        code = create ? (await request({ action: 'create', roomName: element('room-title').value })).code
          : (requested ?? codeField.value).trim().toUpperCase();
        entry = await request({ action: 'join', code, ...profile });
      }
      const { id, inviteBase, routes: availableRoutes } = entry;
      session = { code, id };
      codeField.value = code;
      lobby.hidden = false;
      const url = urlFor(publicMatchmaking ? undefined : code);
      history.replaceState(null, '', url);
      invite.value = inviteBase && ['127.0.0.1', 'localhost', '[::1]'].includes(url.hostname)
        ? new URL(url.pathname + url.search, inviteBase).href : url.href;
      invite.hidden = false;
      invite.setAttribute('aria-label', publicMatchmaking ? 'Game link' : 'Room invite link');
      copyLink.textContent = publicMatchmaking ? 'Copy game link' : 'Copy invite link';
      active.hidden = false;
      joinActions.hidden = true;
      routes = availableRoutes ?? [];
      course.replaceChildren(...routes.map(route => new Option(route.title, route.id)));
      populateLaps();
      status.textContent = publicMatchmaking ? 'Joined public free drive.' : 'Room ' + code + ' · Share the invite';
      enterFreeDrive();
    } catch (error) {
      status.textContent = error.status ? error.message : 'Could not reach the multiplayer server. Check your connection and try again.';
      lobby.hidden = false;
      lobby.open = true;
    } finally { joining = false; }
  }
  element('room-create').onclick = () => join('create');
  element('room-join').onclick = () => join();
  element('room-quick').onclick = () => join('quickJoin');
  element('room-close').onclick = () => { lobby.open = false; lobby.hidden = !session; };
  lobby.querySelector('#room-leave').onclick = () => {
    if (joining) return;
    clear();
    lobby.hidden = true;
    history.replaceState(null, '', urlFor());
    status.textContent = 'Room left.';
  };
  invite.onclick = () => invite.select();
  copyLink.onclick = async () => {
    invite.select();
    try {
      await navigator.clipboard.writeText(invite.value);
      status.textContent = 'Link copied.';
    } catch { document.execCommand('copy'); }
  };
  function populateLaps() {
    const max = routes.find(route => route.id === course.value)?.maxLaps ?? 1;
    laps.replaceChildren(...Array.from({ length: max }, (_, i) => new Option(String(i + 1))));
  }
  course.onchange = populateLaps;
  element('race-create').onclick = () => raceAction('propose', {
    route: course.value, start: Number(element('race-start').value), laps: Number(laps.value),
    countdown: Number(element('race-timer').value)
  });
  async function raceAction(action, params = {}) {
    if (!session) return;
    try {
      await request({ action, ...params, ...session });
      if (action === 'invite') status.textContent = 'Race invite sent.';
      if (action === 'accept' || action === 'exitRace' || action === 'raceReply' && params.answer === 'declined')
        lobby.open = false;
    } catch (error) { status.textContent = error.message; }
  }
  exitRace.onclick = () => raceAction('exitRace');
  function driverRow(driver, suffix = '') {
    const row = document.createElement('div');
    const swatch = document.createElement('span');
    swatch.className = 'swatch';
    swatch.style.backgroundColor = swatches[driver.color] || swatches.silver;
    row.append(swatch, driver.name + suffix);
    return row;
  }
  function showEvent(data) {
    const { lobby: sessionInfo, event } = data;
    const next = JSON.stringify([event, sessionInfo?.self?.host, Boolean(data.race)]);
    plan.hidden = !(sessionInfo?.self?.host && !sessionInfo.public && !event && !data.race && data.count > 1);
    if (next === eventKey) return;
    eventKey = next;
    notice.replaceChildren();
    if (!event || data.race) {
      eventAnnounced = false;
      return;
    }
    const form = document.createElement('fieldset');
    const legend = document.createElement('legend');
    legend.textContent = routes.find(route => route.id === event.route)?.title ?? 'Race invitation';
    const rules = document.createElement('p');
    rules.textContent = event.community
      ? 'First 6 drivers · Sign-up closes in ' + event.remaining + ' s'
      : (event.start ? 'West' : 'East') + ' grid · ' + event.laps + ' lap(s) · ' + event.countdown + ' second countdown';
    form.append(legend, rules);
    for (const driver of event.entrants) form.appendChild(driverRow(driver, driver.ready ? ' · Ready' : ' · Joined'));
    const button = (label, action, params, disabled = false) => {
      const item = document.createElement('button');
      item.textContent = label;
      item.disabled = disabled;
      item.onclick = () => raceAction(action, params);
      form.appendChild(item);
    };
    if (event.answer === 'joined') button('Ready to race', 'raceReply', { answer: 'ready' });
    if (!event.answer || event.answer === 'declined') button('Join race', 'raceReply', { answer: 'joined' });
    if (event.answer !== 'declined') button('Continue exploring', 'raceReply', { answer: 'declined' });
    if (sessionInfo?.self?.host && !event.community) {
      button('Start race', 'raceStart', {}, event.entrants.length < 2 || event.entrants.some(driver => !driver.ready));
      button('Cancel race', 'raceCancel', {});
    }
    notice.appendChild(form);
    if (!event.answer && !eventAnnounced) {
      eventAnnounced = true;
      lobby.open = true;
    }
  }
  function showRace(data) {
    const raceId = data.race?.id ?? null;
    if (raceId && raceId !== activeRace) lobby.open = false;
    activeRace = raceId;
    const self = data.lobby?.self;
    readyOption.hidden = data.lobby?.public !== false;
    if (data.lobby) {
      const roomLabel = data.lobby.public ? data.lobby.name : data.lobby.name + ' · ' + data.lobby.code;
      element('room-lobby-title').textContent = roomLabel + ' · ' + data.count + '/' + data.lobby.maximum;
    }
    playerSummary.textContent = data.count + (data.count === 1 ? ' player online' : ' players online');
    raceShortcut.hidden = Boolean(data.race) || !lastPose;
    raceHelp.hidden = !raceHelp.textContent || Boolean(data.race) || Boolean(data.event);
    const next = JSON.stringify({ self, roster: data.drivers, racing: Boolean(data.race), color: data.color });
    if (next !== rosterKey) {
      rosterKey = next;
      const nearby = data.drivers.some(driver => !driver.racing && (driver.nearby || driver.challenge));
      raceHelp.textContent = data.lobby?.public && !nearby
        ? 'Drive within 26 m of another player to challenge them.' : '';
      raceHelp.hidden = !raceHelp.textContent || Boolean(data.race) || Boolean(data.event);
      drivers.replaceChildren();
      if (self) drivers.appendChild(driverRow({ ...self, color: data.color },
        ' · You' + (self.host ? ' · Host' : '') + (self.ready ? ' · Ready' : '')));
      const ordered = [...data.drivers].sort((a, b) =>
        Number(b.challenge || b.invite) - Number(a.challenge || a.invite) || Number(b.nearby) - Number(a.nearby));
      playerList.replaceChildren(...[self, ...ordered].filter(Boolean).slice(0, 5).map(driver => {
        const chip = document.createElement('span');
        chip.textContent = driver.name;
        return chip;
      }));
      for (const driver of ordered) {
        const row = driverRow(driver, ' #' + driver.id.slice(0, 5) +
          (driver.host ? ' · Host' : '') + (driver.ready ? ' · Ready' : '') + ' ');
        if (!data.race && !driver.racing && (!data.lobby?.public || driver.nearby || driver.challenge)) {
          const button = document.createElement('button');
          const community = data.lobby?.public;
          button.textContent = community ? driver.challenge ? 'Accept nearby challenge' : 'Challenge nearby driver'
            : driver.invite ? 'Accept race' : 'Invite to race';
          button.onclick = () => raceAction(community
            ? driver.challenge ? 'acceptNearby' : 'challengeNearby'
            : driver.invite ? 'accept' : 'invite', { target: driver.id });
          row.appendChild(button);
        }
        drivers.appendChild(row);
      }
      if (!data.race && data.drivers.some(driver => driver.invite || driver.challenge)) lobby.open = true;
    }
    showEvent(data);
    exitRace.hidden = !data.race;
    const nextResults = JSON.stringify(data.race?.results ?? []);
    if (nextResults === resultKey) return;
    resultKey = nextResults;
    results.replaceChildren();
    for (const [index, result] of (data.race?.results ?? []).entries()) {
      const row = document.createElement('p');
      row.textContent = (index === 0 ? 'Winner · ' : (index + 1) + '. ') +
        result.name + ' · ' + result.seconds.toFixed(1) + ' s';
      results.appendChild(row);
    }
    if (data.race?.finished) lobby.open = true;
  }
  const requestedRoom = new URLSearchParams(location.search).get('room');
  if (requestedRoom) {
    codeField.value = requestedRoom;
    join(null, requestedRoom);
  }
  function applyRoomSnapshot(data, transit) {
    data.transit = transit;
    packet = JSON.stringify(data);
    status.textContent = (data.lobby?.public ? 'Public free drive' : 'Room ' + session.code) +
      ' · ' + data.count + (data.count === 1 ? ' driver' : ' drivers');
    showRace(data);
  }
  function showSyncError(error) {
    if (error.status === 404 || error.status === 410) {
      clear();
      lobby.open = true;
    }
    status.textContent = !error.status || error.status >= 500 ? 'Reconnecting…' : error.message;
  }
  function closeRoomStream() {
    const socket = roomSocket;
    roomSocket = null;
    socket?.close();
  }
  function sendRoomUpdate(update) {
    const now = Date.now();
    if (roomSocket && now - lastSocketMessage > 3500) {
      closeRoomStream();
      socketRetryAt = now + 10000;
    }
    if (!roomSocket && now >= socketRetryAt && typeof WebSocket === 'function') {
      const url = new URL('/api/room-stream', location.href);
      url.protocol = location.protocol === 'https:' ? 'wss:' : 'ws:';
      const socket = new WebSocket(url);
      roomSocket = socket;
      lastSocketMessage = now;
      socketTransit = 0;
      socket.addEventListener('open', () => {
        if (roomSocket === socket) lastSocketMessage = Date.now();
      });
      socket.addEventListener('message', event => {
        if (roomSocket !== socket || !session) return;
        let message;
        try { message = JSON.parse(event.data); } catch { return; }
        if (!message) return;
        lastSocketMessage = Date.now();
        if (Number.isFinite(message.echo)) {
          socketTransit = Math.min(.125, Math.max(0, (performance.now() - message.echo) / 2000));
        } else if (message.snapshot) {
          applyRoomSnapshot(message.snapshot, socketTransit);
        } else if (message.status) {
          showSyncError({ status: message.status, message: message.error });
        }
      });
      socket.addEventListener('close', () => {
        if (roomSocket !== socket) return;
        roomSocket = null;
        socketRetryAt = Date.now() + 10000;
        if (session) void window.roadsterRooms.sync(lastPose);
      });
    }
    if (roomSocket?.readyState !== 1) return false;
    if (roomSocket.bufferedAmount < 2048) {
      roomSocket.send(JSON.stringify({ ...update, sentAt: performance.now() }));
    }
    return true;
  }
  addEventListener('pagehide', () => {
    closeRoomStream();
    if (session) navigator.sendBeacon('/api/room', new Blob([JSON.stringify({ action: 'leave', ...session })], { type: 'application/json' }));
  });
  window.roadsterRooms = {
    steering() {
      tiltSupported = true;
      return tiltEnabled && !lobby.open && Date.now() - tiltSample < 650 ? tilt : 0;
    },
    attachGame(start) {
      startGame = start;
      startIfReady();
    },
    color() { return color.selectedIndex; },
    selectColor(index) { color.selectedIndex = index; },
    open() { lobby.hidden = false; lobby.open = true; },
    enter() {
      if (session) {
        enterFreeDrive();
        return;
      }
      if (mobile && !name.value.trim()) { lobby.hidden = false; lobby.open = true; }
      else join('quickJoin');
    },
    leave() { lobby.querySelector('#room-leave').click(); lobby.open = false; },
    take() { const value = packet; packet = null; return value; },
    async sync(pose) {
      lastPose = pose;
      if (tiltButton) tiltButton.hidden = !pose || !tiltSupported;
      if (!session) return;
      if (busy) {
        pendingSync = Boolean(pose);
        return;
      }
      const current = session;
      pendingSync = false;
      lastSync = Date.now();
      const update = { action: 'sync', ...current, pose, color: color.value, name: name.value, ready: ready.checked };
      if (sendRoomUpdate(update)) return;
      busy = true;
      const sentAt = performance.now();
      try {
        const data = await request(update);
        if (session !== current) return;
        applyRoomSnapshot(data, Math.min(.125, (performance.now() - sentAt) / 2000));
      } catch (error) {
        if (session !== current) return;
        showSyncError(error);
      } finally {
        busy = false;
        if (session && pendingSync && Date.now() - lastSync >= 160)
          void window.roadsterRooms.sync(lastPose);
      }
    }
  };
  setInterval(() => {
    if (session && Date.now() - lastSync >= 2500) window.roadsterRooms.sync(lastPose);
  }, 2500);

  if (mobile) {
    const rotate = document.createElement('div');
    rotate.id = 'roadster-rotate';
    rotate.className = 'touch-phone';
    rotate.innerHTML = '<section><strong>Turn your phone sideways</strong><p>Roadster is set up for landscape driving.</p><button>Try landscape fullscreen</button></section>';
    rotate.querySelector('button').onclick = async () => {
      try {
        if (!document.fullscreenElement) await document.documentElement.requestFullscreen();
        if (screen.orientation?.lock) await screen.orientation.lock('landscape');
      } catch { /* The rotate prompt stays available when the browser controls orientation. */ }
    };
    document.body.appendChild(rotate);
  }
});
