(() => {
  'use strict';

  // ==================== CONSTANTS ====================
  const COLS = 10;
  const ROWS = 20;
  const HIDDEN_ROWS = 2;
  const TOTAL_ROWS = ROWS + HIDDEN_ROWS;
  const CELL = 30;

  const COLORS = {
    I: '#00e5ff',
    O: '#ffd600',
    T: '#c048ff',
    S: '#34d358',
    Z: '#ff3b47',
    J: '#2979ff',
    L: '#ff9100'
  };

  // Standard Guideline SRS rotation matrices (4 states each)
  const SHAPES = {
    I: [
      [[0,1],[1,1],[2,1],[3,1]],
      [[2,0],[2,1],[2,2],[2,3]],
      [[0,2],[1,2],[2,2],[3,2]],
      [[1,0],[1,1],[1,2],[1,3]]
    ],
    O: [
      [[1,0],[2,0],[1,1],[2,1]],
      [[1,0],[2,0],[1,1],[2,1]],
      [[1,0],[2,0],[1,1],[2,1]],
      [[1,0],[2,0],[1,1],[2,1]]
    ],
    T: [
      [[1,0],[0,1],[1,1],[2,1]],
      [[1,0],[1,1],[2,1],[1,2]],
      [[0,1],[1,1],[2,1],[1,2]],
      [[1,0],[0,1],[1,1],[1,2]]
    ],
    S: [
      [[1,0],[2,0],[0,1],[1,1]],
      [[1,0],[1,1],[2,1],[2,2]],
      [[1,1],[2,1],[0,2],[1,2]],
      [[0,0],[0,1],[1,1],[1,2]]
    ],
    Z: [
      [[0,0],[1,0],[1,1],[2,1]],
      [[2,0],[1,1],[2,1],[1,2]],
      [[0,1],[1,1],[1,2],[2,2]],
      [[1,0],[0,1],[1,1],[0,2]]
    ],
    J: [
      [[0,0],[0,1],[1,1],[2,1]],
      [[1,0],[2,0],[1,1],[1,2]],
      [[0,1],[1,1],[2,1],[2,2]],
      [[1,0],[1,1],[0,2],[1,2]]
    ],
    L: [
      [[2,0],[0,1],[1,1],[2,1]],
      [[1,0],[1,1],[1,2],[2,2]],
      [[0,1],[1,1],[2,1],[0,2]],
      [[0,0],[1,0],[1,1],[1,2]]
    ]
  };

  // Official SRS Wall Kick Data (y-axis positive DOWN in screen coordinates)
  const KICKS_JLSTZ = {
    '0>1': [[0,0],[-1,0],[-1,-1],[0,2],[-1,2]],
    '1>0': [[0,0],[1,0],[1,1],[0,-2],[1,-2]],
    '1>2': [[0,0],[1,0],[1,1],[0,-2],[1,-2]],
    '2>1': [[0,0],[-1,0],[-1,-1],[0,2],[-1,2]],
    '2>3': [[0,0],[1,0],[1,-1],[0,2],[1,2]],
    '3>2': [[0,0],[-1,0],[-1,1],[0,-2],[-1,-2]],
    '3>0': [[0,0],[-1,0],[-1,1],[0,-2],[-1,-2]],
    '0>3': [[0,0],[1,0],[1,-1],[0,2],[1,2]]
  };

  const KICKS_I = {
    '0>1': [[0,0],[-2,0],[1,0],[-2,1],[1,-2]],
    '1>0': [[0,0],[2,0],[-1,0],[2,-1],[-1,2]],
    '1>2': [[0,0],[-1,0],[2,0],[-1,-2],[2,1]],
    '2>1': [[0,0],[1,0],[-2,0],[1,2],[-2,-1]],
    '2>3': [[0,0],[2,0],[-1,0],[2,-1],[-1,2]],
    '3>2': [[0,0],[-2,0],[1,0],[-2,1],[1,-2]],
    '3>0': [[0,0],[1,0],[-2,0],[1,2],[-2,-1]],
    '0>3': [[0,0],[-1,0],[2,0],[-1,-2],[2,1]]
  };

  const PIECE_TYPES = ['I', 'O', 'T', 'S', 'Z', 'J', 'L'];
  const LOCK_DELAY_MS = 500;
  const MAX_LOCK_RESETS = 15;
  const DAS_MS = 133;
  const ARR_MS = 28;
  const SOFT_DROP_MS = 35;
  const CLEAR_FLASH_MS = 170;

  const STORAGE_KEY_SCORES = 'real_tetris_leaderboard_v1';
  const STORAGE_KEY_HISTORY = 'real_tetris_history_v1';
  const STORAGE_KEY_PLAYER = 'real_tetris_player_v1';
  const STORAGE_KEY_SFX = 'real_tetris_sfx_v1';

  // ==================== DOM ====================
  const boardCanvas = document.getElementById('boardCanvas');
  const ctx = boardCanvas.getContext('2d');
  const holdCanvas = document.getElementById('holdCanvas');
  const holdCtx = holdCanvas.getContext('2d');
  const nextCanvas = document.getElementById('nextCanvas');
  const nextCtx = nextCanvas.getContext('2d');
  const bgCanvas = document.getElementById('bgCanvas');
  const bgCtx = bgCanvas.getContext('2d');

  const boardFrame = document.getElementById('boardFrame');
  const actionToast = document.getElementById('actionToast');

  const startOverlay = document.getElementById('startOverlay');
  const pauseOverlay = document.getElementById('pauseOverlay');
  const gameOverOverlay = document.getElementById('gameOverOverlay');
  const startForm = document.getElementById('startForm');
  const playerInput = document.getElementById('playerInput');
  const startLevelSelect = document.getElementById('startLevel');

  const statScore = document.getElementById('statScore');
  const statBest = document.getElementById('statBest');
  const statLevel = document.getElementById('statLevel');
  const statLines = document.getElementById('statLines');
  const levelProgress = document.getElementById('levelProgress');
  const playerNameDisplay = document.getElementById('playerNameDisplay');

  const finalScoreEl = document.getElementById('finalScore');
  const finalBestEl = document.getElementById('finalBest');
  const finalLinesEl = document.getElementById('finalLines');
  const finalLevelEl = document.getElementById('finalLevel');
  const newBestBadge = document.getElementById('newBestBadge');

  const btnSfx = document.getElementById('btnSfx');
  const btnMusic = document.getElementById('btnMusic');
  const btnPauseTop = document.getElementById('btnPauseTop');
  const leaderboardModal = document.getElementById('leaderboardModal');
  const leaderboardBody = document.getElementById('leaderboardBody');

  // ==================== AUDIO ENGINE (Web Audio API) ====================
  const audio = {
    ctx: null,
    sfxEnabled: localStorage.getItem(STORAGE_KEY_SFX) !== 'false',
    musicEnabled: false,
    musicTimer: null,
    musicIdx: 0,

    ensureContext() {
      if (!this.ctx) {
        const AudioCtx = window.AudioContext || window.webkitAudioContext;
        if (AudioCtx) this.ctx = new AudioCtx();
      }
      if (this.ctx && this.ctx.state === 'suspended') {
        this.ctx.resume().catch(() => {});
      }
    },

    tone(freq, dur, type = 'triangle', gainVal = 0.08, slideTo = null, delay = 0) {
      if (!this.sfxEnabled) return;
      this.ensureContext();
      if (!this.ctx) return;
      const now = this.ctx.currentTime + delay;
      const osc = this.ctx.createOscillator();
      const gain = this.ctx.createGain();
      osc.type = type;
      osc.frequency.setValueAtTime(freq, now);
      if (slideTo) {
        osc.frequency.exponentialRampToValueAtTime(Math.max(20, slideTo), now + dur);
      }
      gain.gain.setValueAtTime(gainVal, now);
      gain.gain.exponentialRampToValueAtTime(0.0001, now + dur);
      osc.connect(gain);
      gain.connect(this.ctx.destination);
      osc.start(now);
      osc.stop(now + dur + 0.02);
    },

    playMove()   { this.tone(240, 0.035, 'sine', 0.035); },
    playRotate() { this.tone(420, 0.055, 'triangle', 0.055, 560); },
    playHold()   { this.tone(330, 0.06, 'sine', 0.05, 495); },
    playDrop()   { this.tone(170, 0.09, 'triangle', 0.11, 55); },
    playLock()   { this.tone(140, 0.05, 'square', 0.03, 95); },
    playClear(n) {
      const notes = n >= 4 ? [523, 659, 784, 1046] : n === 3 ? [440, 554, 659] : n === 2 ? [440, 554] : [440, 587];
      notes.forEach((f, i) => this.tone(f, n >= 4 ? 0.18 : 0.12, 'triangle', 0.08, null, i * 0.05));
    },
    playLevelUp() {
      [523, 659, 784, 1046, 1318].forEach((f, i) => this.tone(f, 0.11, 'sine', 0.06, null, i * 0.045));
    },
    playGameOver() {
      [392, 349, 311, 261].forEach((f, i) => this.tone(f, 0.24, 'sawtooth', 0.045, f * 0.85, i * 0.16));
    },

    // Korobeiniki melody (classic Tetris folk tune)
    melody: [
      [659,4],[494,2],[523,2],[587,4],[523,2],[494,2],
      [440,4],[440,2],[523,2],[659,4],[587,2],[523,2],
      [494,6],[523,2],[587,4],[659,4],
      [523,4],[440,4],[440,6],[0,2],
      [587,4],[698,2],[880,4],[784,2],[698,2],
      [659,6],[523,2],[659,4],[587,2],[523,2],
      [494,4],[494,2],[523,2],[587,4],[659,4],
      [523,4],[440,4],[440,4],[0,4]
    ],

    startMusic() {
      this.stopMusic();
      if (!this.musicEnabled) return;
      this.ensureContext();
      const step = () => {
        if (!this.musicEnabled || state.mode !== 'playing') return;
        const [freq, beats] = this.melody[this.musicIdx % this.melody.length];
        this.musicIdx++;
        const ms = beats * 105;
        if (freq > 0 && this.ctx) {
          const now = this.ctx.currentTime;
          const osc = this.ctx.createOscillator();
          const gain = this.ctx.createGain();
          osc.type = 'triangle';
          osc.frequency.setValueAtTime(freq, now);
          gain.gain.setValueAtTime(0.032, now);
          gain.gain.exponentialRampToValueAtTime(0.0001, now + ms / 1000 * 0.9);
          osc.connect(gain);
          gain.connect(this.ctx.destination);
          osc.start(now);
          osc.stop(now + ms / 1000);
        }
        this.musicTimer = setTimeout(step, ms);
      };
      step();
    },

    stopMusic() {
      if (this.musicTimer) {
        clearTimeout(this.musicTimer);
        this.musicTimer = null;
      }
    }
  };

  // ==================== STORAGE / LEADERBOARD ====================
  function loadScores() {
    try {
      const raw = localStorage.getItem(STORAGE_KEY_SCORES);
      const parsed = raw ? JSON.parse(raw) : [];
      return Array.isArray(parsed) ? parsed : [];
    } catch {
      return [];
    }
  }

  function saveScores(list) {
    try {
      localStorage.setItem(STORAGE_KEY_SCORES, JSON.stringify(list));
    } catch {}
  }

  function loadHistory() {
    try {
      const raw = localStorage.getItem(STORAGE_KEY_HISTORY);
      const parsed = raw ? JSON.parse(raw) : [];
      return Array.isArray(parsed) ? parsed : [];
    } catch {
      return [];
    }
  }

  function saveHistory(list) {
    try {
      localStorage.setItem(STORAGE_KEY_HISTORY, JSON.stringify(list));
    } catch {}
  }

  function recordScore(name, score, lines, level) {
    const clean = (name || 'Guest').trim().slice(0, 20) || 'Guest';

    // Always record every completed match for real player statistics & progression charts
    const history = loadHistory();
    history.push({
      name: clean,
      score: Math.max(0, Math.round(score)),
      lines: Math.max(0, Math.round(lines)),
      level: Math.max(1, Math.round(level)),
      playedAtUtc: new Date().toISOString()
    });
    saveHistory(history.slice(-500));

    const list = loadScores();
    const prevBest = getPlayerBest(clean);
    const existing = list.find(e => e.name.toLowerCase() === clean.toLowerCase());
    if (existing) {
      if (score > existing.score) {
        existing.score = score;
        existing.lines = lines;
        existing.level = level;
        existing.date = Date.now();
      }
    } else if (score > 0) {
      list.push({ name: clean, score, lines, level, date: Date.now() });
    }
    list.sort((a, b) => b.score - a.score);
    saveScores(list.slice(0, 50));
    return score > prevBest && score > 0;
  }

  function getPlayerBest(name) {
    const clean = (name || 'Guest').trim().toLowerCase();
    const list = loadScores();
    const found = list.find(e => e.name.toLowerCase() === clean);
    return found ? found.score : 0;
  }

  function escapeHtml(str) {
    return str.replace(/[&<>"']/g, c => ({
      '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
    }[c]));
  }

  function renderLeaderboard() {
    const list = loadScores();
    if (!list.length) {
      leaderboardBody.innerHTML = '<tr><td colspan="5" class="lb-empty">No scores yet — play a round to claim #1!</td></tr>';
      return;
    }
    leaderboardBody.innerHTML = list.slice(0, 20).map((entry, idx) => {
      const rank = idx + 1;
      const cls = rank <= 3 ? `lb-rank-${rank}` : '';
      return `<tr class="${cls}">
        <td>${rank}</td>
        <td>${escapeHtml(entry.name)}</td>
        <td>${entry.lines}</td>
        <td>${entry.level}</td>
        <td>${entry.score.toLocaleString()}</td>
      </tr>`;
    }).join('');
  }

  // ==================== BACKGROUND AMBIENT CANVAS ====================
  const bgPieces = [];
  function resizeBg() {
    bgCanvas.width = window.innerWidth;
    bgCanvas.height = window.innerHeight;
  }
  function initBgPieces() {
    resizeBg();
    bgPieces.length = 0;
    for (let i = 0; i < 14; i++) {
      const type = PIECE_TYPES[i % PIECE_TYPES.length];
      bgPieces.push({
        type,
        rot: Math.floor(Math.random() * 4),
        x: Math.random() * window.innerWidth,
        y: Math.random() * window.innerHeight,
        size: 16 + Math.random() * 14,
        speed: 12 + Math.random() * 20
      });
    }
  }
  function drawBg(dt) {
    bgCtx.clearRect(0, 0, bgCanvas.width, bgCanvas.height);
    for (const p of bgPieces) {
      p.y += p.speed * dt;
      if (p.y > bgCanvas.height + 100) {
        p.y = -100;
        p.x = Math.random() * bgCanvas.width;
      }
      const shape = SHAPES[p.type][p.rot];
      bgCtx.fillStyle = COLORS[p.type];
      for (const [cx, cy] of shape) {
        bgCtx.fillRect(p.x + cx * p.size, p.y + cy * p.size, p.size - 2, p.size - 2);
      }
    }
  }

  // ==================== GAME STATE ====================
  const state = {
    mode: 'start', // start | playing | paused | gameover
    board: createEmptyBoard(),
    bag: [],
    queue: [],
    current: null,
    hold: null,
    holdUsed: false,
    playerName: localStorage.getItem(STORAGE_KEY_PLAYER) || '',
    startLevel: 1,
    level: 1,
    score: 0,
    best: 0,
    lines: 0,
    combo: -1,
    backToBack: false,
    lastMoveWasRotate: false,
    lastKickUsed: false,

    gravityAcc: 0,
    lockTimer: 0,
    lockResets: 0,
    onGround: false,

    clearingRows: [],
    clearTimer: 0,
    particles: [],
    dropTrail: null,
    toastTimer: 0,

    // Input state
    keys: { left: false, right: false, down: false },
    moveDir: 0,
    dasTimer: 0,
    arrTimer: 0,
    softDropTimer: 0
  };

  function createEmptyBoard() {
    return Array.from({ length: TOTAL_ROWS }, () => Array(COLS).fill(null));
  }

  function shuffle(arr) {
    for (let i = arr.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [arr[i], arr[j]] = [arr[j], arr[i]];
    }
    return arr;
  }

  function pullFromBag() {
    if (state.bag.length === 0) {
      state.bag = shuffle([...PIECE_TYPES]);
    }
    return state.bag.pop();
  }

  function ensureQueue() {
    while (state.queue.length < 5) {
      state.queue.push(pullFromBag());
    }
  }

  function gravityMs(level) {
    // Tetris Guideline gravity formula (seconds per row -> ms)
    const lvl = Math.min(level, 20);
    const sec = Math.pow(0.8 - (lvl - 1) * 0.007, lvl - 1);
    return Math.max(16, sec * 1000);
  }

  function spawnPiece(type) {
    const piece = {
      type,
      rot: 0,
      x: 3, // centered for 4-wide SRS matrix
      y: type === 'I' ? 0 : 1
    };
    if (collides(piece.type, piece.rot, piece.x, piece.y)) {
      // Try one row higher in buffer
      piece.y -= 1;
      if (collides(piece.type, piece.rot, piece.x, piece.y)) {
        triggerGameOver();
        return null;
      }
    }
    state.gravityAcc = 0;
    state.lockTimer = 0;
    state.lockResets = 0;
    state.onGround = false;
    state.lastMoveWasRotate = false;
    state.lastKickUsed = false;
    return piece;
  }

  function collides(type, rot, px, py) {
    const cells = SHAPES[type][rot];
    for (const [cx, cy] of cells) {
      const x = px + cx;
      const y = py + cy;
      if (x < 0 || x >= COLS || y >= TOTAL_ROWS) return true;
      if (y >= 0 && state.board[y][x]) return true;
    }
    return false;
  }

  function getGhostY() {
    const p = state.current;
    if (!p) return 0;
    let gy = p.y;
    while (!collides(p.type, p.rot, p.x, gy + 1)) {
      gy++;
    }
    return gy;
  }

  function resetLockIfNeeded() {
    if (state.onGround && state.lockResets < MAX_LOCK_RESETS) {
      state.lockTimer = 0;
      state.lockResets++;
    }
  }

  function tryMove(dx, dy, fromPlayer = false) {
    const p = state.current;
    if (!p || state.clearingRows.length > 0) return false;
    if (!collides(p.type, p.rot, p.x + dx, p.y + dy)) {
      p.x += dx;
      p.y += dy;
      state.lastMoveWasRotate = false;
      if (dx !== 0) {
        resetLockIfNeeded();
        if (fromPlayer) audio.playMove();
      }
      if (dy > 0) {
        state.gravityAcc = 0;
      }
      state.onGround = collides(p.type, p.rot, p.x, p.y + 1);
      if (!state.onGround) {
        state.lockTimer = 0;
      }
      return true;
    }
    return false;
  }

  function tryRotate(dir) {
    const p = state.current;
    if (!p || state.clearingRows.length > 0) return false;
    if (p.type === 'O') return false;

    const from = p.rot;
    const to = (from + dir + 4) % 4;
    const key = `${from}>${to}`;
    const kicks = p.type === 'I' ? KICKS_I[key] : KICKS_JLSTZ[key];

    for (let i = 0; i < kicks.length; i++) {
      const [kx, ky] = kicks[i];
      if (!collides(p.type, to, p.x + kx, p.y + ky)) {
        p.rot = to;
        p.x += kx;
        p.y += ky;
        state.lastMoveWasRotate = true;
        state.lastKickUsed = i > 0;
        resetLockIfNeeded();
        state.onGround = collides(p.type, p.rot, p.x, p.y + 1);
        if (!state.onGround) state.lockTimer = 0;
        audio.playRotate();
        return true;
      }
    }
    return false;
  }

  function holdPiece() {
    if (state.mode !== 'playing' || state.holdUsed || !state.current || state.clearingRows.length > 0) return;
    state.holdUsed = true;
    const currentType = state.current.type;
    if (state.hold === null) {
      state.hold = currentType;
      ensureQueue();
      state.current = spawnPiece(state.queue.shift());
      ensureQueue();
    } else {
      const swapType = state.hold;
      state.hold = currentType;
      state.current = spawnPiece(swapType);
    }
    audio.playHold();
    drawHold();
    drawNext();
  }

  function hardDrop() {
    const p = state.current;
    if (state.mode !== 'playing' || !p || state.clearingRows.length > 0) return;
    const startY = p.y;
    const endY = getGhostY();
    const dist = endY - startY;

    // Build visual drop trail
    const trailCells = SHAPES[p.type][p.rot].map(([cx, cy]) => ({
      x: p.x + cx,
      yStart: startY + cy - HIDDEN_ROWS,
      yEnd: endY + cy - HIDDEN_ROWS
    }));
    state.dropTrail = { cells: trailCells, color: COLORS[p.type], alpha: 0.42 };

    p.y = endY;
    addScore(dist * 2);
    audio.playDrop();
    triggerShake();
    lockCurrentPiece();
  }

  function detectTSpin() {
    const p = state.current;
    if (!p || p.type !== 'T' || !state.lastMoveWasRotate) return false;
    // Pivot of T piece is (p.x + 1, p.y + 1)
    const cx = p.x + 1;
    const cy = p.y + 1;
    const corners = [[cx - 1, cy - 1], [cx + 1, cy - 1], [cx - 1, cy + 1], [cx + 1, cy + 1]];
    let filled = 0;
    for (const [x, y] of corners) {
      if (x < 0 || x >= COLS || y >= TOTAL_ROWS || (y >= 0 && state.board[y][x])) {
        filled++;
      }
    }
    return filled >= 3;
  }

  function lockCurrentPiece() {
    const p = state.current;
    if (!p) return;

    const tSpin = detectTSpin();
    let lockedAboveVisible = true;
    const cells = SHAPES[p.type][p.rot];

    for (const [cx, cy] of cells) {
      const x = p.x + cx;
      const y = p.y + cy;
      if (y >= HIDDEN_ROWS) lockedAboveVisible = false;
      if (y >= 0 && y < TOTAL_ROWS && x >= 0 && x < COLS) {
        state.board[y][x] = COLORS[p.type];
      }
    }

    audio.playLock();
    state.current = null;

    // Check completed rows
    const full = [];
    for (let y = 0; y < TOTAL_ROWS; y++) {
      if (state.board[y].every(Boolean)) {
        full.push(y);
      }
    }

    if (full.length > 0) {
      state.clearingRows = full;
      state.clearTimer = CLEAR_FLASH_MS;
      spawnLineParticles(full);
      processLineClearScore(full.length, tSpin);
      audio.playClear(full.length);
      return;
    }

    // No lines cleared
    if (tSpin) {
      addScore(400 * state.level);
      showToast('T-SPIN!', 'purple');
    }
    state.combo = -1;

    if (lockedAboveVisible) {
      triggerGameOver();
      return;
    }

    spawnNext();
  }

  function finishLineClear() {
    const rows = state.clearingRows;
    state.clearingRows = [];

    const remaining = state.board.filter((_, idx) => !rows.includes(idx));
    while (remaining.length < TOTAL_ROWS) {
      remaining.unshift(Array(COLS).fill(null));
    }
    state.board = remaining;

    // Check All Clear / Perfect Clear
    const isBoardEmpty = state.board.every(row => row.every(cell => !cell));
    if (isBoardEmpty) {
      const pcPoints = [0, 800, 1200, 1800, 2000][rows.length] || 2000;
      addScore(pcPoints * state.level);
      showToast('PERFECT CLEAR!', 'cyan');
    }

    spawnNext();
  }

  function processLineClearScore(count, tSpin) {
    state.combo++;
    state.lines += count;

    let base = 0;
    let label = '';
    let tone = '';
    let difficult = false;

    if (tSpin) {
      difficult = true;
      tone = 'purple';
      if (count === 1) { base = 800; label = 'T-SPIN SINGLE'; }
      else if (count === 2) { base = 1200; label = 'T-SPIN DOUBLE'; }
      else { base = 1600; label = 'T-SPIN TRIPLE'; }
    } else if (count === 1) {
      base = 100; label = 'SINGLE'; tone = 'cyan';
    } else if (count === 2) {
      base = 300; label = 'DOUBLE'; tone = 'cyan';
    } else if (count === 3) {
      base = 500; label = 'TRIPLE'; tone = 'cyan';
    } else {
      base = 800; label = 'TETRIS!'; tone = '';
      difficult = true;
    }

    if (difficult && state.backToBack) {
      base = Math.floor(base * 1.5);
      label = `B2B ${label}`;
    }
    state.backToBack = difficult;

    const comboBonus = state.combo > 0 ? 50 * state.combo * state.level : 0;
    addScore(base * state.level + comboBonus);

    if (state.combo > 0) {
      label += `  ×${state.combo + 1}`;
    }
    showToast(label, tone);

    const newLevel = state.startLevel + Math.floor(state.lines / 10);
    if (newLevel > state.level) {
      state.level = newLevel;
      audio.playLevelUp();
      setTimeout(() => {
        if (state.mode === 'playing') showToast(`LEVEL ${state.level}`, 'cyan');
      }, 650);
    }

    updateStatsUI();
  }

  function spawnNext() {
    state.holdUsed = false;
    ensureQueue();
    state.current = spawnPiece(state.queue.shift());
    ensureQueue();
    drawHold();
    drawNext();
    updateStatsUI();
  }

  function addScore(points) {
    state.score += points;
    if (state.score > state.best) {
      state.best = state.score;
    }
    updateStatsUI();
  }

  function updateStatsUI() {
    statScore.textContent = state.score.toLocaleString();
    statBest.textContent = state.best.toLocaleString();
    statLevel.textContent = state.level;
    statLines.textContent = state.lines;
    const pct = ((state.lines % 10) / 10) * 100;
    levelProgress.style.width = `${pct}%`;
  }

  function showToast(text, tone = '') {
    actionToast.textContent = text;
    actionToast.className = 'action-toast show' + (tone ? ` ${tone}` : '');
    state.toastTimer = 1100;
  }

  function triggerShake() {
    boardFrame.classList.remove('shake');
    void boardFrame.offsetWidth;
    boardFrame.classList.add('shake');
    setTimeout(() => boardFrame.classList.remove('shake'), 90);
  }

  function spawnLineParticles(rows) {
    for (const r of rows) {
      const py = (r - HIDDEN_ROWS) * CELL + CELL / 2;
      for (let x = 0; x < COLS; x++) {
        const color = state.board[r][x] || '#ffffff';
        const px = x * CELL + CELL / 2;
        for (let i = 0; i < 3; i++) {
          state.particles.push({
            x: px,
            y: py,
            vx: (Math.random() - 0.5) * 240,
            vy: -Math.random() * 140 - 40,
            size: 3 + Math.random() * 4,
            color,
            life: 0.45 + Math.random() * 0.25,
            maxLife: 0.7
          });
        }
      }
    }
  }

  // ==================== GAME FLOW ====================
  function startGame() {
    const typed = playerInput.value.trim().slice(0, 20);
    state.playerName = typed || 'Guest';
    localStorage.setItem(STORAGE_KEY_PLAYER, state.playerName);
    playerNameDisplay.textContent = state.playerName;

    state.startLevel = parseInt(startLevelSelect.value, 10) || 1;
    state.board = createEmptyBoard();
    state.bag = [];
    state.queue = [];
    state.hold = null;
    state.holdUsed = false;
    state.score = 0;
    state.lines = 0;
    state.level = state.startLevel;
    state.best = getPlayerBest(state.playerName);
    state.combo = -1;
    state.backToBack = false;
    state.clearingRows = [];
    state.clearTimer = 0;
    state.particles = [];
    state.dropTrail = null;
    state.keys.left = state.keys.right = state.keys.down = false;
    state.moveDir = 0;
    state.dasTimer = 0;
    state.arrTimer = 0;
    state.softDropTimer = 0;
    state.mode = 'playing';

    ensureQueue();
    state.current = spawnPiece(state.queue.shift());
    ensureQueue();

    startOverlay.classList.add('hidden');
    pauseOverlay.classList.add('hidden');
    gameOverOverlay.classList.add('hidden');
    btnPauseTop.hidden = false;
    updatePauseButton();

    updateStatsUI();
    drawHold();
    drawNext();
    audio.ensureContext();
    if (audio.musicEnabled) audio.startMusic();
  }

  function togglePause() {
    if (state.mode === 'playing') {
      state.mode = 'paused';
      pauseOverlay.classList.remove('hidden');
      audio.stopMusic();
      updatePauseButton();
    } else if (state.mode === 'paused') {
      state.mode = 'playing';
      pauseOverlay.classList.add('hidden');
      if (audio.musicEnabled) audio.startMusic();
      updatePauseButton();
    }
  }

  function updatePauseButton() {
    const icon = document.getElementById('pauseIcon');
    const lbl = btnPauseTop.querySelector('.btn-label');
    if (state.mode === 'paused') {
      icon.textContent = '▶';
      lbl.textContent = 'Resume';
    } else {
      icon.textContent = '⏸';
      lbl.textContent = 'Pause';
    }
  }

  function triggerGameOver() {
    state.mode = 'gameover';
    audio.stopMusic();
    audio.playGameOver();

    const isNewBest = recordScore(state.playerName, state.score, state.lines, state.level);
    state.best = Math.max(state.best, getPlayerBest(state.playerName));

    finalScoreEl.textContent = state.score.toLocaleString();
    finalBestEl.textContent = state.best.toLocaleString();
    finalLinesEl.textContent = state.lines;
    finalLevelEl.textContent = state.level;
    newBestBadge.classList.toggle('hidden', !isNewBest);

    btnPauseTop.hidden = true;
    gameOverOverlay.classList.remove('hidden');
    updateStatsUI();
  }

  function returnToMenu() {
    state.mode = 'start';
    audio.stopMusic();
    pauseOverlay.classList.add('hidden');
    gameOverOverlay.classList.add('hidden');
    startOverlay.classList.remove('hidden');
    btnPauseTop.hidden = true;
    playerInput.value = state.playerName === 'Guest' ? '' : state.playerName;
    state.best = getPlayerBest(state.playerName);
    updateStatsUI();
  }

  // ==================== RENDERING ====================
  function drawBlock(targetCtx, x, y, size, color, opts = {}) {
    const pad = opts.pad ?? 1;
    const bx = x + pad;
    const by = y + pad;
    const s = size - pad * 2;
    const r = Math.max(2, Math.floor(size * 0.14));

    if (opts.ghost) {
      targetCtx.save();
      targetCtx.fillStyle = hexToRgba(color, 0.14);
      roundRect(targetCtx, bx, by, s, s, r);
      targetCtx.fill();
      targetCtx.strokeStyle = hexToRgba(color, 0.68);
      targetCtx.lineWidth = 1.6;
      roundRect(targetCtx, bx + 0.8, by + 0.8, s - 1.6, s - 1.6, r);
      targetCtx.stroke();
      targetCtx.restore();
      return;
    }

    targetCtx.save();
    targetCtx.globalAlpha = opts.alpha ?? 1;

    // Base fill
    targetCtx.fillStyle = color;
    roundRect(targetCtx, bx, by, s, s, r);
    targetCtx.fill();

    // Top-left bevel highlight
    targetCtx.fillStyle = 'rgba(255,255,255,0.34)';
    targetCtx.fillRect(bx + 2, by + 2, s - 4, Math.max(2, Math.floor(s * 0.12)));
    targetCtx.fillRect(bx + 2, by + 2, Math.max(2, Math.floor(s * 0.12)), s - 4);

    // Bottom-right bevel shadow
    targetCtx.fillStyle = 'rgba(0,0,0,0.32)';
    const bw = Math.max(2, Math.floor(s * 0.12));
    targetCtx.fillRect(bx + 2, by + s - bw - 1, s - 4, bw);
    targetCtx.fillRect(bx + s - bw - 1, by + 2, bw, s - 4);

    // Inner glossy square
    targetCtx.fillStyle = 'rgba(255,255,255,0.12)';
    const inset = Math.floor(s * 0.24);
    targetCtx.fillRect(bx + inset, by + inset, s - inset * 2, s - inset * 2);

    targetCtx.restore();
  }

  function roundRect(c, x, y, w, h, r) {
    c.beginPath();
    c.moveTo(x + r, y);
    c.arcTo(x + w, y, x + w, y + h, r);
    c.arcTo(x + w, y + h, x, y + h, r);
    c.arcTo(x, y + h, x, y, r);
    c.arcTo(x, y, x + w, y, r);
    c.closePath();
  }

  function hexToRgba(hex, a) {
    const n = parseInt(hex.slice(1), 16);
    return `rgba(${(n >> 16) & 255},${(n >> 8) & 255},${n & 255},${a})`;
  }

  function drawBoard() {
    ctx.clearRect(0, 0, boardCanvas.width, boardCanvas.height);

    // Subtle board grid
    ctx.strokeStyle = 'rgba(130, 160, 220, 0.08)';
    ctx.lineWidth = 1;
    for (let c = 1; c < COLS; c++) {
      ctx.beginPath();
      ctx.moveTo(c * CELL + 0.5, 0);
      ctx.lineTo(c * CELL + 0.5, ROWS * CELL);
      ctx.stroke();
    }
    for (let r = 1; r < ROWS; r++) {
      ctx.beginPath();
      ctx.moveTo(0, r * CELL + 0.5);
      ctx.lineTo(COLS * CELL, r * CELL + 0.5);
      ctx.stroke();
    }

    // Hard drop trail
    if (state.dropTrail && state.dropTrail.alpha > 0.01) {
      ctx.save();
      for (const cell of state.dropTrail.cells) {
        const x = cell.x * CELL + 2;
        const y0 = Math.max(0, cell.yStart * CELL);
        const y1 = cell.yEnd * CELL + CELL;
        const grad = ctx.createLinearGradient(0, y0, 0, y1);
        grad.addColorStop(0, hexToRgba(state.dropTrail.color, 0));
        grad.addColorStop(1, hexToRgba(state.dropTrail.color, state.dropTrail.alpha));
        ctx.fillStyle = grad;
        ctx.fillRect(x, y0, CELL - 4, y1 - y0);
      }
      ctx.restore();
    }

    // Locked blocks
    for (let y = HIDDEN_ROWS; y < TOTAL_ROWS; y++) {
      const isClearing = state.clearingRows.includes(y);
      for (let x = 0; x < COLS; x++) {
        const color = state.board[y][x];
        if (!color) continue;
        const py = (y - HIDDEN_ROWS) * CELL;
        if (isClearing) {
          const flash = 0.5 + 0.5 * Math.sin(state.clearTimer * 0.06);
          ctx.fillStyle = `rgba(255,255,255,${0.55 + flash * 0.45})`;
          ctx.fillRect(x * CELL, py, CELL, CELL);
        } else {
          drawBlock(ctx, x * CELL, py, CELL, color);
        }
      }
    }

    // Ghost & active piece
    if (state.current && state.mode !== 'gameover') {
      const p = state.current;
      const ghostY = getGhostY();
      const cells = SHAPES[p.type][p.rot];

      if (ghostY > p.y) {
        for (const [cx, cy] of cells) {
          const gy = ghostY + cy - HIDDEN_ROWS;
          if (gy >= 0) {
            drawBlock(ctx, (p.x + cx) * CELL, gy * CELL, CELL, COLORS[p.type], { ghost: true });
          }
        }
      }

      // Slight dim pulse when piece is about to lock
      const lockAlpha = state.onGround ? (0.85 + 0.15 * Math.cos(state.lockTimer * 0.03)) : 1;
      for (const [cx, cy] of cells) {
        const py = p.y + cy - HIDDEN_ROWS;
        if (py >= 0) {
          drawBlock(ctx, (p.x + cx) * CELL, py * CELL, CELL, COLORS[p.type], { alpha: lockAlpha });
        }
      }
    }

    // Particles
    for (const pt of state.particles) {
      const a = Math.max(0, pt.life / pt.maxLife);
      ctx.save();
      ctx.globalAlpha = a;
      ctx.fillStyle = pt.color;
      ctx.fillRect(pt.x - pt.size / 2, pt.y - pt.size / 2, pt.size, pt.size);
      ctx.restore();
    }
  }

  function drawPieceCentered(targetCtx, type, boxX, boxY, boxW, boxH, size, alpha = 1) {
    if (!type) return;
    const cells = SHAPES[type][0];
    let minX = 99, maxX = -99, minY = 99, maxY = -99;
    for (const [cx, cy] of cells) {
      minX = Math.min(minX, cx);
      maxX = Math.max(maxX, cx + 1);
      minY = Math.min(minY, cy);
      maxY = Math.max(maxY, cy + 1);
    }
    const w = (maxX - minX) * size;
    const h = (maxY - minY) * size;
    const ox = boxX + (boxW - w) / 2 - minX * size;
    const oy = boxY + (boxH - h) / 2 - minY * size;
    for (const [cx, cy] of cells) {
      drawBlock(targetCtx, ox + cx * size, oy + cy * size, size, COLORS[type], { alpha });
    }
  }

  function drawHold() {
    holdCtx.clearRect(0, 0, holdCanvas.width, holdCanvas.height);
    if (state.hold) {
      drawPieceCentered(holdCtx, state.hold, 0, 0, holdCanvas.width, holdCanvas.height, 26, state.holdUsed ? 0.35 : 1);
    }
  }

  function drawNext() {
    nextCtx.clearRect(0, 0, nextCanvas.width, nextCanvas.height);
    for (let i = 0; i < 3; i++) {
      const type = state.queue[i];
      if (!type) continue;
      const slotH = 90;
      const size = i === 0 ? 26 : 22;
      drawPieceCentered(nextCtx, type, 0, i * slotH, nextCanvas.width, slotH, size, i === 0 ? 1 : 0.82);
    }
  }

  // ==================== LOOP ====================
  let lastTime = performance.now();

  function update(dtMs) {
    const dtSec = dtMs / 1000;
    drawBg(dtSec);

    if (state.toastTimer > 0) {
      state.toastTimer -= dtMs;
      if (state.toastTimer <= 0) {
        actionToast.classList.remove('show');
      }
    }

    if (state.dropTrail) {
      state.dropTrail.alpha -= dtSec * 2.2;
      if (state.dropTrail.alpha <= 0) state.dropTrail = null;
    }

    // Update particles even if paused slightly? Better only during play/gameover
    if (state.mode !== 'paused') {
      for (let i = state.particles.length - 1; i >= 0; i--) {
        const pt = state.particles[i];
        pt.x += pt.vx * dtSec;
        pt.y += pt.vy * dtSec;
        pt.vy += 460 * dtSec;
        pt.life -= dtSec;
        if (pt.life <= 0) state.particles.splice(i, 1);
      }
    }

    if (state.mode !== 'playing') return;

    // Clearing flash phase
    if (state.clearingRows.length > 0) {
      state.clearTimer -= dtMs;
      if (state.clearTimer <= 0) {
        finishLineClear();
      }
      return;
    }

    // DAS / ARR horizontal repeat
    const heldDir = (state.keys.left && !state.keys.right) ? -1 :
                    (state.keys.right && !state.keys.left) ? 1 : 0;

    if (heldDir === 0) {
      state.moveDir = 0;
      state.dasTimer = 0;
      state.arrTimer = 0;
    } else if (heldDir !== state.moveDir) {
      state.moveDir = heldDir;
      state.dasTimer = 0;
      state.arrTimer = 0;
      tryMove(heldDir, 0, true);
    } else {
      state.dasTimer += dtMs;
      if (state.dasTimer >= DAS_MS) {
        state.arrTimer += dtMs;
        while (state.arrTimer >= ARR_MS) {
          state.arrTimer -= ARR_MS;
          if (!tryMove(heldDir, 0, false)) break;
        }
      }
    }

    // Soft drop
    if (state.keys.down) {
      state.softDropTimer += dtMs;
      while (state.softDropTimer >= SOFT_DROP_MS) {
        state.softDropTimer -= SOFT_DROP_MS;
        if (tryMove(0, 1, false)) {
          addScore(1);
        } else {
          break;
        }
      }
    } else {
      state.softDropTimer = 0;
    }

    // Gravity & lock delay
    const p = state.current;
    if (!p) return;

    state.onGround = collides(p.type, p.rot, p.x, p.y + 1);
    if (state.onGround) {
      state.gravityAcc = 0;
      state.lockTimer += dtMs;
      if (state.lockTimer >= LOCK_DELAY_MS) {
        lockCurrentPiece();
      }
    } else {
      state.lockTimer = 0;
      state.gravityAcc += dtMs;
      const interval = gravityMs(state.level);
      while (state.gravityAcc >= interval) {
        state.gravityAcc -= interval;
        if (!tryMove(0, 1, false)) {
          state.onGround = true;
          break;
        }
      }
    }
  }

  function loop(now) {
    const dtMs = Math.min(50, Math.max(0, now - lastTime));
    lastTime = now;
    update(dtMs);
    drawBoard();
    requestAnimationFrame(loop);
  }

  // ==================== INPUT ====================
  function isTypingTarget(el) {
    return el && (el.tagName === 'INPUT' || el.tagName === 'SELECT' || el.tagName === 'TEXTAREA');
  }

  document.addEventListener('keydown', (e) => {
    const code = e.code;

    if (code === 'Escape' && !leaderboardModal.classList.contains('hidden')) {
      leaderboardModal.classList.add('hidden');
      return;
    }

    if (isTypingTarget(document.activeElement)) return;

    const gameKeys = [
      'ArrowLeft', 'ArrowRight', 'ArrowDown', 'ArrowUp',
      'Space', 'KeyW', 'KeyA', 'KeyS', 'KeyD', 'KeyZ', 'KeyX', 'KeyC',
      'ShiftLeft', 'ShiftRight', 'KeyP', 'Escape', 'KeyR', 'KeyM', 'KeyL'
    ];
    if (gameKeys.includes(code)) e.preventDefault();

    if (code === 'KeyM' && !e.repeat) {
      toggleSfx();
      return;
    }

    if (code === 'KeyL' && !e.repeat) {
      if (state.mode === 'playing') togglePause();
      openLeaderboard();
      return;
    }

    if ((code === 'KeyP' || code === 'Escape') && !e.repeat) {
      if (state.mode === 'playing' || state.mode === 'paused') {
        togglePause();
      }
      return;
    }

    if (code === 'KeyR' && !e.repeat && (state.mode === 'playing' || state.mode === 'paused' || state.mode === 'gameover')) {
      startGame();
      return;
    }

    if (state.mode !== 'playing') return;

    if (code === 'ArrowLeft' || code === 'KeyA') {
      if (!state.keys.left) {
        state.keys.left = true;
        state.moveDir = -1;
        state.dasTimer = 0;
        state.arrTimer = 0;
        tryMove(-1, 0, true);
      }
    } else if (code === 'ArrowRight' || code === 'KeyD') {
      if (!state.keys.right) {
        state.keys.right = true;
        state.moveDir = 1;
        state.dasTimer = 0;
        state.arrTimer = 0;
        tryMove(1, 0, true);
      }
    } else if (code === 'ArrowDown' || code === 'KeyS') {
      if (!state.keys.down) {
        state.keys.down = true;
        state.softDropTimer = 0;
        if (tryMove(0, 1, false)) addScore(1);
      }
    } else if ((code === 'ArrowUp' || code === 'KeyW' || code === 'KeyX') && !e.repeat) {
      tryRotate(1);
    } else if (code === 'KeyZ' && !e.repeat) {
      tryRotate(-1);
    } else if (code === 'Space' && !e.repeat) {
      hardDrop();
    } else if ((code === 'KeyC' || code === 'ShiftLeft' || code === 'ShiftRight') && !e.repeat) {
      holdPiece();
    }
  });

  document.addEventListener('keyup', (e) => {
    const code = e.code;
    if (code === 'ArrowLeft' || code === 'KeyA') state.keys.left = false;
    if (code === 'ArrowRight' || code === 'KeyD') state.keys.right = false;
    if (code === 'ArrowDown' || code === 'KeyS') state.keys.down = false;
  });

  // Pause automatically on tab blur so you don't lose while switching tabs
  document.addEventListener('visibilitychange', () => {
    if (document.hidden && state.mode === 'playing') {
      togglePause();
    }
  });

  // Touch buttons
  document.querySelectorAll('.touch-btn').forEach((btn) => {
    const action = btn.dataset.action;
    const press = (e) => {
      e.preventDefault();
      if (state.mode !== 'playing') return;
      if (action === 'left') { state.keys.left = true; state.moveDir = -1; state.dasTimer = 0; tryMove(-1, 0, true); }
      else if (action === 'right') { state.keys.right = true; state.moveDir = 1; state.dasTimer = 0; tryMove(1, 0, true); }
      else if (action === 'down') { state.keys.down = true; if (tryMove(0, 1, false)) addScore(1); }
      else if (action === 'cw') tryRotate(1);
      else if (action === 'ccw') tryRotate(-1);
      else if (action === 'hard') hardDrop();
      else if (action === 'hold') holdPiece();
    };
    const release = (e) => {
      e.preventDefault();
      if (action === 'left') state.keys.left = false;
      else if (action === 'right') state.keys.right = false;
      else if (action === 'down') state.keys.down = false;
    };
    btn.addEventListener('pointerdown', press);
    btn.addEventListener('pointerup', release);
    btn.addEventListener('pointercancel', release);
    btn.addEventListener('pointerleave', release);
  });

  // ==================== UI WIRING ====================
  function updateSfxButton() {
    btnSfx.classList.toggle('active', audio.sfxEnabled);
    document.getElementById('sfxIcon').textContent = audio.sfxEnabled ? '🔊' : '🔇';
    btnSfx.querySelector('.btn-label').textContent = audio.sfxEnabled ? 'SFX: On' : 'SFX: Off';
  }

  function toggleSfx() {
    audio.sfxEnabled = !audio.sfxEnabled;
    localStorage.setItem(STORAGE_KEY_SFX, String(audio.sfxEnabled));
    updateSfxButton();
  }

  function toggleMusic() {
    audio.musicEnabled = !audio.musicEnabled;
    btnMusic.classList.toggle('active', audio.musicEnabled);
    btnMusic.querySelector('.btn-label').textContent = audio.musicEnabled ? 'Music: On' : 'Music: Off';
    if (audio.musicEnabled && state.mode === 'playing') {
      audio.startMusic();
    } else {
      audio.stopMusic();
    }
  }

  function openLeaderboard() {
    renderLeaderboard();
    leaderboardModal.classList.remove('hidden');
  }

  function closeLeaderboard() {
    leaderboardModal.classList.add('hidden');
  }

  startForm.addEventListener('submit', (e) => {
    e.preventDefault();
    startGame();
  });

  btnSfx.addEventListener('click', toggleSfx);
  btnMusic.addEventListener('click', toggleMusic);
  btnPauseTop.addEventListener('click', togglePause);

  document.getElementById('btnResume').addEventListener('click', togglePause);
  document.getElementById('btnRestartPause').addEventListener('click', startGame);
  document.getElementById('btnMenuPause').addEventListener('click', returnToMenu);
  document.getElementById('btnPlayAgain').addEventListener('click', startGame);
  document.getElementById('btnMenuOver').addEventListener('click', returnToMenu);

  document.getElementById('btnLeaderboardTop').addEventListener('click', () => {
    if (state.mode === 'playing') togglePause();
    openLeaderboard();
  });
  document.getElementById('btnLeaderboardStart').addEventListener('click', openLeaderboard);
  document.getElementById('btnLeaderboardOver').addEventListener('click', openLeaderboard);
  document.getElementById('btnCloseLeaderboard').addEventListener('click', closeLeaderboard);
  document.getElementById('btnDoneLeaderboard').addEventListener('click', closeLeaderboard);
  leaderboardModal.querySelector('.modal-backdrop').addEventListener('click', closeLeaderboard);
  document.getElementById('btnClearLeaderboard').addEventListener('click', () => {
    if (confirm('Clear all saved leaderboard scores?')) {
      saveScores([]);
      state.best = 0;
      updateStatsUI();
      renderLeaderboard();
    }
  });

  window.addEventListener('resize', resizeBg);

  // ==================== INIT ====================
  playerInput.value = state.playerName;
  playerNameDisplay.textContent = state.playerName || 'Guest';
  state.best = getPlayerBest(state.playerName);
  updateSfxButton();
  updateStatsUI();
  initBgPieces();
  drawHold();
  drawNext();
  requestAnimationFrame(loop);
})();
