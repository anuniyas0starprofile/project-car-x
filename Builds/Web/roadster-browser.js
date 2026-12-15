document.addEventListener('DOMContentLoaded', () => {
  const css = document.createElement('style');
  css.textContent = '#roadster-friends{position:fixed;z-index:20;left:50%;top:8px;transform:translateX(-50%);width:min(340px,94vw);font:14px system-ui;color:#e8f6fb;pointer-events:none}#roadster-friends summary{margin:auto;width:max-content;padding:6px 14px;border:1px solid #577782;border-radius:6px;background:#152a38;cursor:pointer;pointer-events:auto}#roadster-friends section,#roadster-rotate section{margin-top:6px;background:#10232f;padding:12px;border:1px solid #577782;border-radius:8px;pointer-events:auto}#roadster-friends label{display:block;margin-bottom:6px}#roadster-friends input,#roadster-friends button,#roadster-rotate button{color:#e8f6fb;background:#203d4e;border:1px solid #678694;border-radius:4px;padding:6px;font:inherit}#roadster-friends input{width:55%;box-sizing:border-box}#roadster-friends button{margin:3px 6px 3px 0;cursor:pointer}#roadster-friends input[readonly]{width:100%;margin-top:6px}#room-status{margin:6px 0 0}#roadster-rotate{display:none;position:fixed;inset:0;z-index:30;background:#0b1821;color:#e8f6fb;align-items:center;justify-content:center;text-align:center;font:16px system-ui}#roadster-rotate section{max-width:260px}@media (orientation:portrait){#roadster-rotate.touch-phone{display:flex}}';
  document.head.appendChild(css);
  const lobby = document.createElement('details');
  lobby.id = 'roadster-friends';
  lobby.innerHTML = '<summary>Friends &amp; races</summary><section><label>Name <input id="room-name" maxlength="18" placeholder="Driver"></label><label>Car color <select id="room-color"><option>silver</option><option>cyan</option><option>red</option><option>gold</option><option>blue</option><option>green</option></select></label><label>Room code <input id="room-code" maxlength="8" autocomplete="off" spellcheck="false"></label><button id="room-create">Create room</button><button id="room-join">Join</button><button id="room-leave">Leave room</button><input id="room-invite" aria-label="Invite link" readonly hidden><p id="room-status" role="status">Create a room or open a friend’s invite.</p><div id="room-drivers"></div><div id="room-results"></div><button id="room-exit-race" hidden>Return to free drive</button></section>';
  document.body.appendChild(lobby);

  const status = lobby.querySelector('#room-status');
  const codeField = lobby.querySelector('#room-code');
  const invite = lobby.querySelector('#room-invite');
  const name = lobby.querySelector('#room-name');
  const color = lobby.querySelector('#room-color');
  const drivers = lobby.querySelector('#room-drivers');
  const results = lobby.querySelector('#room-results');
  const exitRace = lobby.querySelector('#room-exit-race');
  let session, packet, busy = false, joining = false;
  let lastPose = null, lastSync = 0;
  let rosterKey = '', resultKey = '';
  async function request(data) {
    const response = await fetch('/api/room', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data), signal: AbortSignal.timeout(4500)
    });
    const json = await response.json();
    if (!response.ok) throw Object.assign(new Error(json.error), { status: response.status });
    return json;
  }
  function clear() {
    if (session) request({ action: 'leave', ...session }).catch(() => {});
    session = null;
    invite.hidden = true;
    invite.value = '';
    packet = '{"peers":[],"count":0}';
    lastPose = null;
    drivers.replaceChildren();
    results.replaceChildren();
    exitRace.hidden = true;
    rosterKey = resultKey = '';
  }
  function urlFor(code) {
    const url = new URL(location.href);
    if (code) url.searchParams.set('room', code);
    else url.searchParams.delete('room');
    return url;
  }
  async function join(create) {
    if (joining) return;
    joining = true;
    clear();
    status.textContent = 'Connecting…';
    try {
      const code = create ? (await request({ action: 'create' })).code : codeField.value.trim().toUpperCase();
      const { id, inviteBase } = await request({ action: 'join', code, name: name.value, color: color.value });
      session = { code, id };
      codeField.value = code;
      const url = urlFor(code);
      history.replaceState(null, '', url);
      invite.value = inviteBase && ['127.0.0.1', 'localhost', '[::1]'].includes(url.hostname)
        ? new URL(url.pathname + url.search, inviteBase).href : url.href;
      invite.hidden = false;
      status.textContent = 'Room ' + code + ' · Share the link';
      document.querySelector('canvas')?.focus();
    } catch (error) {
      status.textContent = error.status ? error.message : 'Room server unavailable.';
    } finally { joining = false; }
  }
  lobby.querySelector('#room-create').onclick = () => join(true);
  lobby.querySelector('#room-join').onclick = () => join(false);
  lobby.querySelector('#room-leave').onclick = () => {
    if (joining) return;
    clear();
    history.replaceState(null, '', urlFor());
    status.textContent = 'Room left.';
  };
  invite.onclick = () => invite.select();
  async function raceAction(action, target) {
    if (!session) return;
    try {
      await request({ action, target, ...session });
      if (action === 'invite') status.textContent = 'Race invite sent.';
      if (action === 'accept' || action === 'exitRace') lobby.open = false;
    } catch (error) { status.textContent = error.message; }
  }
  exitRace.onclick = () => raceAction('exitRace');
  function showRace(data) {
    const next = JSON.stringify({ roster: data.drivers, racing: Boolean(data.race) });
    if (next !== rosterKey) {
      rosterKey = next;
      drivers.replaceChildren();
      for (const driver of data.drivers) {
        const row = document.createElement('div');
        row.textContent = driver.name + ' #' + driver.id.slice(0, 5) + ' ';
        if (!data.race && !driver.racing) {
          const button = document.createElement('button');
          button.textContent = driver.invite ? 'Accept race' : 'Invite to race';
          button.onclick = () => raceAction(driver.invite ? 'accept' : 'invite', driver.id);
          row.appendChild(button);
        }
        drivers.appendChild(row);
      }
      if (!data.race && data.drivers.some(driver => driver.invite)) lobby.open = true;
    }
    exitRace.hidden = !data.race;
    const nextResults = JSON.stringify(data.race?.results ?? []);
    if (nextResults === resultKey) return;
    resultKey = nextResults;
    results.replaceChildren();
    for (const [index, result] of (data.race?.results ?? []).entries()) {
      const row = document.createElement('p');
      row.textContent = (index + 1) + '. ' + result.name + ' · ' + result.seconds.toFixed(1) + ' s';
      results.appendChild(row);
    }
    if (data.race?.finished) lobby.open = true;
  }
  const requestedRoom = new URLSearchParams(location.search).get('room');
  if (requestedRoom) { codeField.value = requestedRoom; lobby.open = true; }
  addEventListener('pagehide', () => {
    if (session) navigator.sendBeacon('/api/room', new Blob([JSON.stringify({ action: 'leave', ...session })], { type: 'application/json' }));
  });
  window.roadsterRooms = {
    color() { return color.selectedIndex; },
    selectColor(index) { color.selectedIndex = index; },
    open() { lobby.open = true; },
    leave() { lobby.querySelector('#room-leave').click(); lobby.open = false; },
    take() { const value = packet; packet = null; return value; },
    async sync(pose) {
      lastPose = pose;
      if (!session || busy) return;
      const current = session;
      busy = true;
      lastSync = Date.now();
      try {
        const data = await request({ action: 'sync', ...current, pose, color: color.value });
        if (session !== current) return;
        packet = JSON.stringify(data);
        status.textContent = 'Room ' + current.code + ' · ' + data.count + (data.count === 1 ? ' driver' : ' drivers');
        showRace(data);
      } catch (error) {
        if (session !== current) return;
        if (error.status === 404 || error.status === 410) clear();
        status.textContent = error.status ? error.message : 'Reconnecting…';
      } finally { busy = false; }
    }
  };
  setInterval(() => {
    if (session && Date.now() - lastSync >= 2500) window.roadsterRooms.sync(lastPose);
  }, 2500);

  if (/iPhone|iPad|iPod|Android/i.test(navigator.userAgent) ||
      (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1)) {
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
