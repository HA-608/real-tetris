(() => {
  'use strict';

  // ==================== CONSTANTS ====================
  const STORAGE_KEY_SCORES = 'real_tetris_leaderboard_v1';
  const STORAGE_KEY_HISTORY = 'real_tetris_history_v1';
  const JSON_URL = './leaderboard_data.json';

  const RANK_COLORS = {
    1: '#ffd600',
    2: '#00e5ff',
    3: '#c048ff'
  };

  const PODIUM_SLOTS = [
    { rank: 1, x: 0.0, z: 0.0, color: '#ffd600' },
    { rank: 2, x: -2.6, z: 0.65, color: '#00e5ff' },
    { rank: 3, x: 2.6, z: 0.65, color: '#c048ff' }
  ];

  const STATS_ARENA_X = 11.5;

  // ==================== DOM ====================
  const canvas = document.getElementById('sceneCanvas');
  const ctx = canvas.getContext('2d');
  const lineCanvas = document.getElementById('lineChartCanvas');
  const lineCtx = lineCanvas.getContext('2d');

  const statusText = document.getElementById('statusText');
  const playerCountBadge = document.getElementById('playerCountBadge');
  const listPanel = document.getElementById('listPanel');
  const statsPanel = document.getElementById('statsPanel');
  const rankingsList = document.getElementById('rankingsList');
  const searchInput = document.getElementById('searchInput');
  const sortSelect = document.getElementById('sortSelect');
  const hoverBanner = document.getElementById('hoverBanner');

  const btnOverview = document.getElementById('btnViewOverview');
  const btnStats = document.getElementById('btnViewStats');
  const btnRefresh = document.getElementById('btnRefresh');
  const btnExport = document.getElementById('btnExport');

  const statsUsername = document.getElementById('statsUsername');
  const statsFullName = document.getElementById('statsFullName');
  const statsRankBadge = document.getElementById('statsRankBadge');
  const statsBestValue = document.getElementById('statsBestValue');
  const statsPercentileLabel = document.getElementById('statsPercentileLabel');
  const statsPercentileBar = document.getElementById('statsPercentileBar');
  const statsGames = document.getElementById('statsGames');
  const statsAvg = document.getElementById('statsAvg');
  const statsLines = document.getElementById('statsLines');
  const statsLevel = document.getElementById('statsLevel');
  const statsTrend = document.getElementById('statsTrend');
  const chartEmptyNotice = document.getElementById('chartEmptyNotice');
  const historyList = document.getElementById('historyList');

  // ==================== STATE ====================
  const state = {
    players: [],
    selectedUsername: null,
    hoveredUsername: null,
    viewMode: 'overview', // overview | stats
    sortMode: 'highScore',
    searchQuery: '',

    // Camera state
    camPos: { x: 0.9, y: 4.5, z: -10.8 },
    camLook: { x: 0.9, y: 1.9, z: 0 },
    camTargetPos: { x: 0.9, y: 4.5, z: -10.8 },
    camTargetLook: { x: 0.9, y: 1.9, z: 0 },
    orbitYaw: 0,
    orbitPitch: 0,
    zoomOffset: 0,
    dragging: false,
    dragMoved: false,
    lastMouse: { x: 0, y: 0 },

    // Animated podium values
    pillarHeights: [0.8, 0.6, 0.5],
    pillarTargets: [3.4, 2.5, 1.9],
    pillarCounters: [0, 0, 0],
    pillarTargetsScore: [0, 0, 0],
    hitBoxes: [], // { username, x0, y0, x1, y1, player }

    // Animated 3D bars
    barHeights: [],

    // Animated UI best counter
    uiBestCurrent: 0,
    uiBestTarget: 0,

    // Particles
    dust: [],
    bursts: []
  };

  // ==================== DATA LOADING & MERGING ====================
  function readLocalJson(key) {
    try {
      const raw = localStorage.getItem(key);
      const parsed = raw ? JSON.parse(raw) : [];
      return Array.isArray(parsed) ? parsed : [];
    } catch {
      return [];
    }
  }

  function recomputePlayer(p) {
    const hist = Array.isArray(p.history) ? p.history : [];
    p.history = hist;
    p.gamesPlayed = hist.length;
    p.hasMatchHistory = hist.length > 0;
    p.totalScore = 0;
    p.totalLinesCleared = 0;
    p.bestLevel = 0;
    for (const m of hist) {
      const s = Math.max(0, Number(m.score) || 0);
      const l = Math.max(0, Number(m.lines) || 0);
      const lv = Math.max(1, Number(m.level) || 1);
      p.totalScore += s;
      p.totalLinesCleared += l;
      if (lv > p.bestLevel) p.bestLevel = lv;
      if (s > p.highScore) p.highScore = s;
    }
    p.averageScore = p.gamesPlayed > 0 ? p.totalScore / p.gamesPlayed : 0;
    return p;
  }

  function assignRanks(players) {
    players.sort((a, b) => {
      if (b.highScore !== a.highScore) return b.highScore - a.highScore;
      return a.username.localeCompare(b.username, undefined, { sensitivity: 'base' });
    });
    let rank = 1;
    for (let i = 0; i < players.length; i++) {
      if (i > 0 && players[i].highScore < players[i - 1].highScore) {
        rank = i + 1;
      }
      players[i].rank = rank;
    }
  }

  function mergePlayer(map, incoming) {
    const uname = String(incoming.username || '').trim();
    if (!uname) return;
    const key = uname.toLowerCase();
    const existing = map.get(key);
    const high = Math.max(0, Number(incoming.highScore) || 0);
    const hist = Array.isArray(incoming.history) ? incoming.history : [];

    if (!existing) {
      map.set(key, recomputePlayer({
        username: uname,
        firstName: String(incoming.firstName || '').trim(),
        lastName: String(incoming.lastName || '').trim(),
        highScore: high,
        history: hist.slice()
      }));
    } else {
      if (high > existing.highScore) {
        existing.highScore = high;
        existing.username = uname;
        if (incoming.firstName) existing.firstName = String(incoming.firstName).trim();
        if (incoming.lastName) existing.lastName = String(incoming.lastName).trim();
      }
      if (hist.length > 0) {
        const seen = new Set(existing.history.map(m => `${m.score}|${m.lines}|${m.level}|${m.playedAtUtc}`));
        for (const m of hist) {
          const sig = `${m.score}|${m.lines}|${m.level}|${m.playedAtUtc}`;
          if (!seen.has(sig)) {
            existing.history.push(m);
            seen.add(sig);
          }
        }
      }
      recomputePlayer(existing);
    }
  }

  async function loadAllData() {
    const map = new Map();
    const sources = [];
    let fetchError = null;

    // 1. Load real Java-exported leaderboard_data.json if reachable
    try {
      const res = await fetch(JSON_URL + '?t=' + Date.now(), { cache: 'no-store' });
      if (res.ok) {
        const data = await res.json();
        if (data && Array.isArray(data.players)) {
          data.players.forEach(p => mergePlayer(map, p));
          sources.push('leaderboard_data.json');
        }
      }
    } catch (err) {
      fetchError = err;
    }

    // 2. Merge browser high scores from web Tetris localStorage
    const webScores = readLocalJson(STORAGE_KEY_SCORES);
    if (webScores.length > 0) {
      webScores.forEach(e => mergePlayer(map, {
        username: e.name,
        firstName: 'Web Player',
        lastName: '',
        highScore: e.score,
        history: []
      }));
      sources.push('Browser Scores');
    }

    // 3. Merge real browser match history from web Tetris localStorage
    const webHistory = readLocalJson(STORAGE_KEY_HISTORY);
    if (webHistory.length > 0) {
      const grouped = new Map();
      for (const h of webHistory) {
        const n = String(h.name || 'Guest').trim();
        const k = n.toLowerCase();
        if (!grouped.has(k)) grouped.set(k, { name: n, matches: [] });
        grouped.get(k).matches.push({
          score: Number(h.score) || 0,
          lines: Number(h.lines) || 0,
          level: Number(h.level) || 1,
          playedAtUtc: h.playedAtUtc || ''
        });
      }
      grouped.forEach(g => mergePlayer(map, {
        username: g.name,
        firstName: 'Web Player',
        lastName: '',
        highScore: 0,
        history: g.matches
      }));
      sources.push('Match History');
    }

    state.players = Array.from(map.values());
    assignRanks(state.players);

    if (state.players.length > 0) {
      const stillExists = state.players.find(p => p.username.toLowerCase() === String(state.selectedUsername || '').toLowerCase());
      if (!stillExists) {
        state.selectedUsername = state.players[0].username;
      } else {
        state.selectedUsername = stillExists.username;
      }
    } else {
      state.selectedUsername = null;
    }

    if (state.players.length === 0 && fetchError) {
      statusText.textContent = 'No scores loaded yet — play Tetris or serve over HTTP to load leaderboard_data.json';
      statusText.classList.add('error');
    } else {
      statusText.textContent = `Synced: ${sources.join(' + ') || 'Empty'}  •  ${state.players.length} players`;
      statusText.classList.remove('error');
    }

    updatePodiumTargets();
    renderRankings();
    updateStatsPanel();
  }

  function exportJson() {
    const payload = {
      schemaVersion: 1,
      lastUpdatedUtc: new Date().toISOString(),
      source: 'web-and-java-merged',
      players: state.players.map(p => ({
        username: p.username,
        firstName: p.firstName,
        lastName: p.lastName,
        highScore: p.highScore,
        gamesPlayed: p.gamesPlayed,
        totalScore: p.totalScore,
        averageScore: Number(p.averageScore.toFixed(2)),
        totalLinesCleared: p.totalLinesCleared,
        bestLevel: p.bestLevel,
        hasMatchHistory: p.hasMatchHistory,
        history: p.history
      }))
    };
    const blob = new Blob([JSON.stringify(payload, null, 2)], { type: 'application/json' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'leaderboard_data.json';
    a.click();
    URL.revokeObjectURL(url);
  }

  // ==================== UI RENDERING ====================
  function getSelectedPlayer() {
    return state.players.find(p => p.username.toLowerCase() === String(state.selectedUsername || '').toLowerCase()) || null;
  }

  function getDisplayName(p) {
    const full = `${p.firstName || ''} ${p.lastName || ''}`.trim();
    return full || p.username;
  }

  function escapeHtml(s) {
    return String(s).replace(/[&<>"']/g, c => ({
      '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
    }[c]));
  }

  function renderRankings() {
    const q = state.searchQuery.trim().toLowerCase();
    let list = state.players.filter(p =>
      !q ||
      p.username.toLowerCase().includes(q) ||
      getDisplayName(p).toLowerCase().includes(q)
    );

    list.sort((a, b) => {
      let cmp = 0;
      if (state.sortMode === 'gamesPlayed') cmp = b.gamesPlayed - a.gamesPlayed;
      else if (state.sortMode === 'averageScore') cmp = b.averageScore - a.averageScore;
      else if (state.sortMode === 'username') cmp = a.username.localeCompare(b.username, undefined, { sensitivity: 'base' });
      if (cmp !== 0) return cmp;
      if (b.highScore !== a.highScore) return b.highScore - a.highScore;
      return a.username.localeCompare(b.username, undefined, { sensitivity: 'base' });
    });

    playerCountBadge.textContent = String(list.length);

    if (list.length === 0) {
      rankingsList.innerHTML = '<div class="muted" style="text-align:center;padding:24px 8px">No matching players yet.</div>';
      return;
    }

    rankingsList.innerHTML = list.map(p => {
      const cls = p.rank <= 3 ? `r${p.rank}` : '';
      const sel = p.username === state.selectedUsername ? 'selected' : '';
      const meta = p.hasMatchHistory
        ? `${p.gamesPlayed} games • Avg ${Math.round(p.averageScore).toLocaleString()}`
        : escapeHtml(getDisplayName(p));
      return `<div class="rank-row ${cls} ${sel}" data-user="${escapeHtml(p.username)}" role="listitem">
        <span class="rank-num">#${p.rank}</span>
        <div>
          <div class="row-user">${escapeHtml(p.username)}</div>
          <div class="row-meta">${meta}</div>
        </div>
        <span class="row-score">${p.highScore.toLocaleString()}</span>
      </div>`;
    }).join('');

    rankingsList.querySelectorAll('.rank-row').forEach(row => {
      row.addEventListener('click', () => {
        const uname = row.getAttribute('data-user');
        const found = state.players.find(p => p.username === uname);
        if (found) selectPlayer(found, true);
      });
    });
  }

  function updateStatsPanel() {
    const p = getSelectedPlayer();
    const total = Math.max(1, state.players.length);

    if (!p) {
      statsUsername.textContent = 'No Player Selected';
      statsFullName.textContent = 'Play Tetris to record scores';
      statsRankBadge.textContent = '#—';
      state.uiBestTarget = 0;
      statsPercentileLabel.textContent = '—';
      statsPercentileBar.style.width = '0%';
      statsGames.textContent = '—';
      statsAvg.textContent = '—';
      statsLines.textContent = '—';
      statsLevel.textContent = '—';
      statsTrend.textContent = '—';
      statsTrend.className = 'trend-line';
      drawLineChart([]);
      chartEmptyNotice.classList.remove('hidden');
      chartEmptyNotice.textContent = 'No match data yet.';
      historyList.innerHTML = '';
      state.barHeights = [];
      return;
    }

    statsUsername.textContent = p.username;
    statsFullName.textContent = getDisplayName(p);
    statsRankBadge.textContent = `RANK #${p.rank} / ${total}`;
    state.uiBestTarget = p.highScore;

    const pct = Math.max(0, Math.min(100, ((total - p.rank + 1) / total) * 100));
    statsPercentileLabel.textContent = `Top ${Math.max(1, Math.round(100 - pct + (100 / total)))}%`;
    statsPercentileBar.style.width = `${pct.toFixed(1)}%`;

    statsGames.textContent = p.hasMatchHistory ? String(p.gamesPlayed) : '—';
    statsAvg.textContent = p.hasMatchHistory ? Math.round(p.averageScore).toLocaleString() : '—';
    statsLines.textContent = p.hasMatchHistory ? p.totalLinesCleared.toLocaleString() : '—';
    statsLevel.textContent = p.hasMatchHistory ? String(p.bestLevel) : '—';

    if (p.hasMatchHistory) {
      const hist = p.history;
      if (hist.length >= 2) {
        const delta = hist[hist.length - 1].score - hist[hist.length - 2].score;
        const sign = delta >= 0 ? '+' : '';
        statsTrend.textContent = `${delta > 0 ? 'Improving' : delta < 0 ? 'Dipping' : 'Steady'} (${sign}${delta.toLocaleString()} vs previous match)`;
        statsTrend.className = 'trend-line ' + (delta > 0 ? 'up' : delta < 0 ? 'down' : '');
      } else {
        statsTrend.textContent = 'First recorded match';
        statsTrend.className = 'trend-line';
      }

      const scores = hist.map(m => m.score);
      drawLineChart(scores);
      chartEmptyNotice.classList.add('hidden');
      state.barHeights = hist.slice(-10).map(() => 0.08);

      historyList.innerHTML = hist.slice(-12).reverse().map((m, idx) => {
        const num = hist.length - idx;
        return `<div class="hist-item">
          <span>Game #${num} &nbsp;<strong>${m.score.toLocaleString()} pts</strong></span>
          <span>${m.lines} lines • Lv ${m.level}</span>
        </div>`;
      }).join('');
    } else {
      statsTrend.textContent = 'Legacy high score only';
      statsTrend.className = 'trend-line';
      drawLineChart([]);
      chartEmptyNotice.classList.remove('hidden');
      chartEmptyNotice.textContent = `Legacy high score: ${p.highScore.toLocaleString()} pts (from scores.txt). Play matches on this page to record full history and progression charts.`;
      historyList.innerHTML = '<div class="muted" style="padding:8px 2px">No individual match entries recorded yet.</div>';
      state.barHeights = [];
    }
  }

  function drawLineChart(scores) {
    const w = lineCanvas.width;
    const h = lineCanvas.height;
    lineCtx.clearRect(0, 0, w, h);

    const padX = 16;
    const padY = 14;
    const innerW = w - padX * 2;
    const innerH = h - padY * 2;

    lineCtx.strokeStyle = 'rgba(130, 160, 220, 0.18)';
    lineCtx.lineWidth = 1;
    for (let i = 0; i <= 3; i++) {
      const y = padY + (innerH * i) / 3;
      lineCtx.beginPath();
      lineCtx.moveTo(padX, y);
      lineCtx.lineTo(w - padX, y);
      lineCtx.stroke();
    }

    if (!scores || scores.length === 0) return;

    const maxVal = Math.max(1, ...scores);
    const pts = scores.map((val, i) => ({
      x: padX + (scores.length === 1 ? 0.5 : i / (scores.length - 1)) * innerW,
      y: padY + (1 - val / maxVal) * innerH
    }));

    // Shaded area
    const grad = lineCtx.createLinearGradient(0, padY, 0, h - padY);
    grad.addColorStop(0, 'rgba(0, 229, 255, 0.28)');
    grad.addColorStop(1, 'rgba(0, 229, 255, 0.02)');
    lineCtx.beginPath();
    lineCtx.moveTo(pts[0].x, h - padY);
    pts.forEach(pt => lineCtx.lineTo(pt.x, pt.y));
    lineCtx.lineTo(pts[pts.length - 1].x, h - padY);
    lineCtx.closePath();
    lineCtx.fillStyle = grad;
    lineCtx.fill();

    // Line stroke
    lineCtx.beginPath();
    pts.forEach((pt, i) => (i === 0 ? lineCtx.moveTo(pt.x, pt.y) : lineCtx.lineTo(pt.x, pt.y)));
    lineCtx.strokeStyle = '#00e5ff';
    lineCtx.lineWidth = 2.6;
    lineCtx.stroke();

    // Data point dots
    for (const pt of pts) {
      lineCtx.beginPath();
      lineCtx.arc(pt.x, pt.y, 4.2, 0, Math.PI * 2);
      lineCtx.fillStyle = '#ffd600';
      lineCtx.fill();
      lineCtx.strokeStyle = '#070a12';
      lineCtx.lineWidth = 1.5;
      lineCtx.stroke();
    }
  }

  function selectPlayer(player, openStats) {
    state.selectedUsername = player.username;
    renderRankings();
    updateStatsPanel();
    updateHoverBanner(player);

    if (player.rank <= 3) {
      const slot = PODIUM_SLOTS[player.rank - 1];
      spawnBurst(slot.x, state.pillarTargets[player.rank - 1] + 0.8, slot.z, slot.color);
    }

    if (openStats) {
      setViewMode('stats');
    }
  }

  function setViewMode(mode) {
    state.viewMode = mode;
    const isStats = mode === 'stats';
    btnOverview.classList.toggle('active', !isStats);
    btnStats.classList.toggle('active', isStats);
    listPanel.classList.toggle('panel-hidden', isStats);
    statsPanel.classList.toggle('panel-hidden', !isStats);

    state.orbitYaw = 0;
    state.orbitPitch = 0;
    state.zoomOffset = 0;

    if (isStats) {
      state.camTargetPos = { x: STATS_ARENA_X - 2.3, y: 4.1, z: -9.5 };
      state.camTargetLook = { x: STATS_ARENA_X - 2.3, y: 1.7, z: 0 };
    } else {
      state.camTargetPos = { x: 0.9, y: 4.5, z: -10.8 };
      state.camTargetLook = { x: 0.9, y: 1.9, z: 0 };
    }
  }

  function updateHoverBanner(player) {
    if (!player) {
      hoverBanner.innerHTML = 'Click a podium pillar or row to inspect stats &nbsp;•&nbsp; Drag to orbit &nbsp;•&nbsp; Scroll to zoom &nbsp;•&nbsp; <kbd>Tab</kbd> switch view &nbsp;•&nbsp; <kbd>Esc</kbd> podium';
    } else {
      const extra = player.hasMatchHistory ? `(${player.gamesPlayed} games • Avg ${Math.round(player.averageScore).toLocaleString()})` : '(Legacy high score)';
      hoverBanner.textContent = `#${player.rank}  ${player.username}  —  High Score: ${player.highScore.toLocaleString()}  ${extra}`;
    }
  }

  function updatePodiumTargets() {
    const top = state.players.slice(0, 3);
    const maxScore = Math.max(0, ...top.map(p => p.highScore));
    const defaults = [3.6, 2.55, 1.85];
    for (let i = 0; i < 3; i++) {
      if (!top[i]) {
        state.pillarTargets[i] = 0.7;
        state.pillarTargetsScore[i] = 0;
      } else if (maxScore <= 0) {
        state.pillarTargets[i] = defaults[i] * 0.75;
        state.pillarTargetsScore[i] = 0;
      } else {
        const ratio = top[i].highScore / maxScore;
        state.pillarTargets[i] = 1.15 + defaults[i] * 0.25 + ratio * 1.95;
        state.pillarTargetsScore[i] = top[i].highScore;
      }
    }
  }

  // ==================== 3D PROJECTION ENGINE ====================
  let width = 1280;
  let height = 720;

  function resize() {
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    width = window.innerWidth;
    height = window.innerHeight;
    canvas.width = Math.floor(width * dpr);
    canvas.height = Math.floor(height * dpr);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  }

  function vecSub(a, b) { return { x: a.x - b.x, y: a.y - b.y, z: a.z - b.z }; }
  function vecNorm(v) {
    const l = Math.hypot(v.x, v.y, v.z) || 1;
    return { x: v.x / l, y: v.y / l, z: v.z / l };
  }
  function vecCross(a, b) {
    return {
      x: a.y * b.z - a.z * b.y,
      y: a.z * b.x - a.x * b.z,
      z: a.x * b.y - a.y * b.x
    };
  }
  function vecDot(a, b) { return a.x * b.x + a.y * b.y + a.z * b.z; }

  function buildCameraBasis(pos, look) {
    const forward = vecNorm(vecSub(look, pos));
    const right = vecNorm(vecCross({ x: 0, y: 1, z: 0 }, forward));
    const up = vecCross(forward, right);
    return { pos, forward, right, up, focal: Math.min(width, height) * 1.05 };
  }

  function project(pt, cam) {
    const d = vecSub(pt, cam.pos);
    const cz = vecDot(d, cam.forward);
    if (cz <= 0.15) return null;
    const cx = vecDot(d, cam.right);
    const cy = vecDot(d, cam.up);
    const scale = cam.focal / cz;
    return { x: width * 0.5 + cx * scale, y: height * 0.52 - cy * scale, z: cz, scale };
  }

  function hexToRgb(hex) {
    const n = parseInt(hex.slice(1), 16);
    return [(n >> 16) & 255, (n >> 8) & 255, n & 255];
  }

  function shadeColor(hex, factor, alpha = 1) {
    const [r, g, b] = hexToRgb(hex);
    return `rgba(${Math.min(255, Math.round(r * factor))},${Math.min(255, Math.round(g * factor))},${Math.min(255, Math.round(b * factor))},${alpha})`;
  }

  function drawFace(points, cam, fill, stroke) {
    const proj = points.map(p => project(p, cam));
    if (proj.some(p => !p)) return null;
    ctx.beginPath();
    ctx.moveTo(proj[0].x, proj[0].y);
    for (let i = 1; i < proj.length; i++) ctx.lineTo(proj[i].x, proj[i].y);
    ctx.closePath();
    ctx.fillStyle = fill;
    ctx.fill();
    if (stroke) {
      ctx.strokeStyle = stroke;
      ctx.lineWidth = 1;
      ctx.stroke();
    }
    const avgZ = proj.reduce((s, p) => s + p.z, 0) / proj.length;
    return { proj, avgZ };
  }

  function queueBox(queue, cx, y0, y1, cz, hw, hd, baseHex, edgeHex, glowBoost = 1) {
    const v = [
      { x: cx - hw, y: y0, z: cz - hd }, // 0
      { x: cx + hw, y: y0, z: cz - hd }, // 1
      { x: cx + hw, y: y0, z: cz + hd }, // 2
      { x: cx - hw, y: y0, z: cz + hd }, // 3
      { x: cx - hw, y: y1, z: cz - hd }, // 4
      { x: cx + hw, y: y1, z: cz - hd }, // 5
      { x: cx + hw, y: y1, z: cz + hd }, // 6
      { x: cx - hw, y: y1, z: cz + hd }  // 7
    ];
    const faces = [
      { pts: [v[4], v[5], v[6], v[7]], shade: 1.15 * glowBoost }, // top
      { pts: [v[0], v[1], v[5], v[4]], shade: 0.90 * glowBoost }, // front
      { pts: [v[3], v[0], v[4], v[7]], shade: 0.62 * glowBoost }, // left
      { pts: [v[1], v[2], v[6], v[5]], shade: 0.72 * glowBoost }, // right
      { pts: [v[2], v[3], v[7], v[6]], shade: 0.48 * glowBoost }  // back
    ];
    for (const f of faces) {
      const mid = {
        x: f.pts.reduce((s, p) => s + p.x, 0) / 4,
        y: f.pts.reduce((s, p) => s + p.y, 0) / 4,
        z: f.pts.reduce((s, p) => s + p.z, 0) / 4
      };
      queue.push({ kind: 'face', pts: f.pts, mid, fill: shadeColor(baseHex, f.shade, 0.96), stroke: edgeHex });
    }
  }

  function queueDiamond(queue, cx, cy, cz, r, angle, hex) {
    const c = Math.cos(angle);
    const s = Math.sin(angle);
    const rot = (x, z) => ({ x: cx + x * c - z * s, z: cz + x * s + z * c });
    const top = { x: cx, y: cy + r * 1.25, z: cz };
    const bot = { x: cx, y: cy - r * 1.25, z: cz };
    const ring = [
      { ...rot(r, 0), y: cy },
      { ...rot(0, r), y: cy },
      { ...rot(-r, 0), y: cy },
      { ...rot(0, -r), y: cy }
    ];
    for (let i = 0; i < 4; i++) {
      const a = ring[i];
      const b = ring[(i + 1) % 4];
      const shadeT = 0.85 + 0.35 * Math.sin(angle + i * Math.PI * 0.5);
      const shadeB = 0.55 + 0.25 * Math.sin(angle + i * Math.PI * 0.5);
      queue.push({ kind: 'face', pts: [top, a, b], mid: { x: (top.x + a.x + b.x) / 3, y: cy + r * 0.4, z: (top.z + a.z + b.z) / 3 }, fill: shadeColor(hex, shadeT, 0.96), stroke: 'rgba(255,255,255,0.35)' });
      queue.push({ kind: 'face', pts: [bot, b, a], mid: { x: (bot.x + a.x + b.x) / 3, y: cy - r * 0.4, z: (bot.z + a.z + b.z) / 3 }, fill: shadeColor(hex, shadeB, 0.96), stroke: 'rgba(255,255,255,0.2)' });
    }
  }

  // ==================== PARTICLES ====================
  function initDust() {
    state.dust = [];
    for (let i = 0; i < 55; i++) {
      state.dust.push({
        x: (Math.random() - 0.3) * 26,
        y: Math.random() * 7 + 0.2,
        z: (Math.random() - 0.5) * 14,
        speed: 0.15 + Math.random() * 0.25,
        phase: Math.random() * Math.PI * 2,
        size: 1.5 + Math.random() * 2
      });
    }
  }

  function spawnBurst(x, y, z, color) {
    for (let i = 0; i < 24; i++) {
      const a = Math.random() * Math.PI * 2;
      const spd = 1.2 + Math.random() * 3.0;
      state.bursts.push({
        x, y, z,
        vx: Math.cos(a) * spd,
        vy: 1.5 + Math.random() * 3.0,
        vz: Math.sin(a) * spd,
        life: 0.75 + Math.random() * 0.35,
        maxLife: 1.1,
        color
      });
    }
  }

  // ==================== MAIN LOOP ====================
  let lastNow = performance.now();

  function frame(now) {
    const dt = Math.min(0.05, (now - lastNow) / 1000);
    lastNow = now;
    const t = now * 0.001;

    // Smooth camera lerp
    state.camLook.x += (state.camTargetLook.x - state.camLook.x) * Math.min(1, dt * 4.5);
    state.camLook.y += (state.camTargetLook.y - state.camLook.y) * Math.min(1, dt * 4.5);
    state.camLook.z += (state.camTargetLook.z - state.camLook.z) * Math.min(1, dt * 4.5);

    const baseOff = vecSub(state.camTargetPos, state.camTargetLook);
    const baseDist = Math.hypot(baseOff.x, baseOff.y, baseOff.z) + state.zoomOffset;
    const yaw = state.orbitYaw + (state.dragging ? 0 : Math.sin(t * 0.35) * 0.045);
    const pitch = state.orbitPitch;
    const cy = Math.cos(yaw), sy = Math.sin(yaw);
    const cp = Math.cos(pitch), sp = Math.sin(pitch);
    const dir = vecNorm(baseOff);
    const rx = dir.x * cy - dir.z * sy;
    const rz = dir.x * sy + dir.z * cy;
    const desiredCam = {
      x: state.camLook.x + rx * cp * baseDist,
      y: state.camLook.y + Math.max(0.8, (dir.y + sp * 0.8)) * baseDist,
      z: state.camLook.z + rz * cp * baseDist
    };

    state.camPos.x += (desiredCam.x - state.camPos.x) * Math.min(1, dt * 5.2);
    state.camPos.y += (desiredCam.y - state.camPos.y) * Math.min(1, dt * 5.2);
    state.camPos.z += (desiredCam.z - state.camPos.z) * Math.min(1, dt * 5.2);

    const cam = buildCameraBasis(state.camPos, state.camLook);

    // Animate podium pillars & score counters
    for (let i = 0; i < 3; i++) {
      state.pillarHeights[i] += (state.pillarTargets[i] - state.pillarHeights[i]) * Math.min(1, dt * 5.5);
      state.pillarCounters[i] += (state.pillarTargetsScore[i] - state.pillarCounters[i]) * Math.min(1, dt * 6.0);
    }

    // Animate UI best counter
    state.uiBestCurrent += (state.uiBestTarget - state.uiBestCurrent) * Math.min(1, dt * 7.5);
    if (Math.abs(state.uiBestTarget - state.uiBestCurrent) < 0.8) state.uiBestCurrent = state.uiBestTarget;
    statsBestValue.textContent = Math.round(state.uiBestCurrent).toLocaleString();

    // Clear background
    ctx.clearRect(0, 0, width, height);

    // Ground grid
    ctx.lineWidth = 1;
    for (let gx = -10; gx <= 22; gx += 2) {
      const a = project({ x: gx, y: 0, z: -8 }, cam);
      const b = project({ x: gx, y: 0, z: 10 }, cam);
      if (a && b) {
        ctx.strokeStyle = 'rgba(0, 210, 255, 0.12)';
        ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(b.x, b.y); ctx.stroke();
      }
    }
    for (let gz = -8; gz <= 10; gz += 2) {
      const a = project({ x: -10, y: 0, z: gz }, cam);
      const b = project({ x: 22, y: 0, z: gz }, cam);
      if (a && b) {
        ctx.strokeStyle = 'rgba(0, 210, 255, 0.12)';
        ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(b.x, b.y); ctx.stroke();
      }
    }

    // Build depth-sorted draw queue
    const queue = [];
    state.hitBoxes = [];

    // 1. Podium pillars (top 3)
    const top3 = state.players.slice(0, 3);
    for (let i = 0; i < 3; i++) {
      const slot = PODIUM_SLOTS[i];
      const player = top3[i] || null;
      const h = state.pillarHeights[i];
      const isHovered = player && state.hoveredUsername === player.username;
      const isSelected = player && state.selectedUsername === player.username;
      const boost = isSelected ? 1.45 : isHovered ? 1.25 : 1.0;

      // Dark metallic pillar body
      queueBox(queue, slot.x, 0, h, slot.z, 0.92, 0.92, isSelected ? '#1a2744' : '#11182c', 'rgba(130, 175, 255, 0.25)', boost);
      // Glowing neon top ring
      queueBox(queue, slot.x, h, h + 0.11, slot.z, 0.98, 0.98, slot.color, 'rgba(255,255,255,0.45)', boost * 1.1);
      // Rotating diamond trophy
      const bob = Math.sin(t * 2.1 + i * 1.2) * 0.10 + (isSelected ? 0.18 : 0);
      queueDiamond(queue, slot.x, h + 1.05 + bob, slot.z, 0.28, t * (isSelected ? 1.6 : 0.85) + i, slot.color);

      // Compute clickable projected bounds
      if (player) {
        const pTop = project({ x: slot.x, y: h + 1.4, z: slot.z }, cam);
        const pBot = project({ x: slot.x, y: 0, z: slot.z }, cam);
        const pSide = project({ x: slot.x + 1.0, y: h * 0.5, z: slot.z }, cam);
        if (pTop && pBot && pSide) {
          const halfW = Math.max(36, Math.abs(pSide.x - pTop.x) * 1.15);
          state.hitBoxes.push({
            username: player.username,
            player,
            x0: pTop.x - halfW,
            x1: pTop.x + halfW,
            y0: pTop.y - 16,
            y1: pBot.y + 8
          });
        }
      }
    }

    // 2. 3D Score Progression Arena Platform & Bars
    queueBox(queue, STATS_ARENA_X, 0, 0.18, 0, 3.9, 1.35, '#11182c', 'rgba(0, 229, 255, 0.3)', 1.0);
    const selPlayer = getSelectedPlayer();
    const recent = selPlayer && selPlayer.hasMatchHistory ? selPlayer.history.slice(-10) : [];
    if (recent.length > 0) {
      const maxS = Math.max(1, ...recent.map(m => m.score));
      const spacing = 0.68;
      const startX = STATS_ARENA_X - ((recent.length - 1) * spacing) / 2;
      for (let i = 0; i < recent.length; i++) {
        const norm = recent[i].score / maxS;
        const targetH = 0.35 + norm * 3.1;
        if (state.barHeights[i] === undefined) state.barHeights[i] = 0.08;
        state.barHeights[i] += (targetH - state.barHeights[i]) * Math.min(1, dt * 6);
        const col = norm > 0.72 ? '#34d358' : norm > 0.38 ? '#00e5ff' : '#2979ff';
        queueBox(queue, startX + i * spacing, 0.18, 0.18 + state.barHeights[i], 0, 0.24, 0.24, col, 'rgba(255,255,255,0.28)', 1.0);
      }
    }

    // Sort far-to-near and paint
    queue.sort((a, b) => {
      const da = Math.hypot(a.mid.x - cam.pos.x, a.mid.y - cam.pos.y, a.mid.z - cam.pos.z);
      const db = Math.hypot(b.mid.x - cam.pos.x, b.mid.y - cam.pos.y, b.mid.z - cam.pos.z);
      return db - da;
    });
    for (const item of queue) {
      drawFace(item.pts, cam, item.fill, item.stroke);
    }

    // Draw world-space podium labels
    for (let i = 0; i < 3; i++) {
      const slot = PODIUM_SLOTS[i];
      const player = top3[i] || null;
      const h = state.pillarHeights[i];

      const rankPt = project({ x: slot.x, y: Math.max(0.45, h * 0.48), z: slot.z - 0.96 }, cam);
      if (rankPt) {
        ctx.font = `900 ${Math.round(Math.max(14, Math.min(34, rankPt.scale * 0.55)))}px Inter, sans-serif`;
        ctx.textAlign = 'center';
        ctx.fillStyle = slot.color;
        ctx.fillText(`#${player ? player.rank : i + 1}`, rankPt.x, rankPt.y);
      }

      const namePt = project({ x: slot.x, y: h + 0.58, z: slot.z }, cam);
      if (namePt) {
        ctx.font = `800 ${Math.round(Math.max(11, Math.min(18, namePt.scale * 0.28)))}px Inter, sans-serif`;
        ctx.textAlign = 'center';
        ctx.fillStyle = '#ffffff';
        ctx.fillText(player ? player.username : '—', namePt.x, namePt.y);
      }

      const scorePt = project({ x: slot.x, y: h + 0.26, z: slot.z }, cam);
      if (scorePt) {
        ctx.font = `800 ${Math.round(Math.max(11, Math.min(16, scorePt.scale * 0.24)))}px Inter, sans-serif`;
        ctx.textAlign = 'center';
        ctx.fillStyle = slot.color;
        ctx.fillText(player ? Math.round(state.pillarCounters[i]).toLocaleString() : '0', scorePt.x, scorePt.y);
      }
    }

    // Draw 3D Stats Arena Title & Bar Labels
    const arenaTitlePt = project({ x: STATS_ARENA_X, y: 4.1, z: 0 }, cam);
    if (arenaTitlePt) {
      ctx.font = `800 ${Math.round(Math.max(11, Math.min(18, arenaTitlePt.scale * 0.28)))}px Inter, sans-serif`;
      ctx.textAlign = 'center';
      ctx.fillStyle = '#00e5ff';
      ctx.fillText('MATCH SCORE PROGRESSION (3D)', arenaTitlePt.x, arenaTitlePt.y);
    }

    if (recent.length > 0) {
      const spacing = 0.68;
      const startX = STATS_ARENA_X - ((recent.length - 1) * spacing) / 2;
      for (let i = 0; i < recent.length; i++) {
        const pt = project({ x: startX + i * spacing, y: 0.45 + (state.barHeights[i] || 0.2), z: 0 }, cam);
        if (pt) {
          ctx.font = '700 11px Inter, sans-serif';
          ctx.textAlign = 'center';
          ctx.fillStyle = '#e6f2ff';
          ctx.fillText(recent[i].score.toLocaleString(), pt.x, pt.y);
        }
      }
    } else {
      const emptyPt = project({ x: STATS_ARENA_X, y: 1.8, z: 0 }, cam);
      if (emptyPt) {
        ctx.font = '600 13px Inter, sans-serif';
        ctx.textAlign = 'center';
        ctx.fillStyle = '#8fa3c4';
        ctx.fillText(selPlayer ? `Legacy high score: ${selPlayer.highScore.toLocaleString()} pts` : 'Select a player', emptyPt.x, emptyPt.y);
        ctx.fillText('Play matches to build 3D progression bars', emptyPt.x, emptyPt.y + 18);
      }
    }

    // Ambient dust particles
    for (const d of state.dust) {
      const p = project({ x: d.x, y: d.y + Math.sin(t * d.speed + d.phase) * 0.35, z: d.z }, cam);
      if (!p) continue;
      ctx.fillStyle = 'rgba(0, 229, 255, 0.28)';
      ctx.beginPath();
      ctx.arc(p.x, p.y, Math.max(0.8, Math.min(3.5, d.size * p.scale * 0.015)), 0, Math.PI * 2);
      ctx.fill();
    }

    // Celebration burst particles
    for (let i = state.bursts.length - 1; i >= 0; i--) {
      const b = state.bursts[i];
      b.x += b.vx * dt;
      b.y += b.vy * dt;
      b.z += b.vz * dt;
      b.vy -= 5.8 * dt;
      b.life -= dt;
      if (b.life <= 0) {
        state.bursts.splice(i, 1);
        continue;
      }
      const p = project({ x: b.x, y: b.y, z: b.z }, cam);
      if (!p) continue;
      const a = Math.max(0, b.life / b.maxLife);
      ctx.fillStyle = shadeColor(b.color, 1.15, a);
      ctx.beginPath();
      ctx.arc(p.x, p.y, Math.max(1.5, Math.min(6, 0.08 * p.scale)), 0, Math.PI * 2);
      ctx.fill();
    }

    requestAnimationFrame(frame);
  }

  // ==================== INPUT & EVENTS ====================
  function findHit(mx, my) {
    for (let i = 0; i < state.hitBoxes.length; i++) {
      const b = state.hitBoxes[i];
      if (mx >= b.x0 && mx <= b.x1 && my >= b.y0 && my <= b.y1) {
        return b.player;
      }
    }
    return null;
  }

  canvas.addEventListener('pointerdown', (e) => {
    state.dragging = true;
    state.dragMoved = false;
    state.lastMouse = { x: e.clientX, y: e.clientY };
  });

  window.addEventListener('pointermove', (e) => {
    if (state.dragging) {
      const dx = e.clientX - state.lastMouse.x;
      const dy = e.clientY - state.lastMouse.y;
      if (Math.abs(dx) + Math.abs(dy) > 3) state.dragMoved = true;
      state.lastMouse = { x: e.clientX, y: e.clientY };
      state.orbitYaw = Math.max(-0.75, Math.min(0.75, state.orbitYaw + dx * 0.005));
      state.orbitPitch = Math.max(-0.22, Math.min(0.35, state.orbitPitch + dy * 0.004));
      return;
    }
    const hit = findHit(e.clientX, e.clientY);
    const nextHover = hit ? hit.username : null;
    if (nextHover !== state.hoveredUsername) {
      state.hoveredUsername = nextHover;
      canvas.style.cursor = hit ? 'pointer' : 'grab';
      updateHoverBanner(hit || getSelectedPlayer());
    }
  });

  window.addEventListener('pointerup', (e) => {
    if (!state.dragging) return;
    state.dragging = false;
    if (!state.dragMoved) {
      const hit = findHit(e.clientX, e.clientY);
      if (hit) selectPlayer(hit, true);
    }
  });

  canvas.addEventListener('wheel', (e) => {
    e.preventDefault();
    state.zoomOffset = Math.max(-4.5, Math.min(5.5, state.zoomOffset + e.deltaY * 0.005));
  }, { passive: false });

  btnOverview.addEventListener('click', () => setViewMode('overview'));
  btnStats.addEventListener('click', () => setViewMode('stats'));
  btnRefresh.addEventListener('click', loadAllData);
  btnExport.addEventListener('click', exportJson);

  searchInput.addEventListener('input', () => {
    state.searchQuery = searchInput.value;
    renderRankings();
  });

  sortSelect.addEventListener('change', () => {
    state.sortMode = sortSelect.value;
    renderRankings();
  });

  document.addEventListener('keydown', (e) => {
    if (document.activeElement === searchInput) return;
    if (e.code === 'Escape') setViewMode('overview');
    else if (e.code === 'Tab') {
      e.preventDefault();
      setViewMode(state.viewMode === 'stats' ? 'overview' : 'stats');
    } else if (e.code === 'KeyR') {
      loadAllData();
    }
  });

  window.addEventListener('resize', resize);
  window.addEventListener('storage', loadAllData);

  // ==================== INIT ====================
  resize();
  initDust();
  loadAllData();
  requestAnimationFrame(frame);
})();
