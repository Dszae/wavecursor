/*!
 * WaveCursor v1.0.0
 * A developer cursor with a sine-wave tail, a ring that wraps around buttons,
 * a text caret, an element inspector, a line/column readout inside code,
 * pixel rulers and a hold-Shift measuring tape. One file, no dependencies.
 *
 * Usage
 *   <script src="wave-cursor.js"></script>
 *   <script>
 *     const cursor = WaveCursor.init({ theme: 'ocean', trail: 'wave' });
 *     cursor.set({ theme: 'synth' });     // change options live
 *     cursor.toggle('crosshair');         // flip a boolean option
 *     cursor.toast('Saved');              // short message beside the pointer
 *     cursor.on('state', (s) => {});      // 'default' | 'link' | 'snap' | 'text' | 'edit' | 'code' | 'disc' | 'disabled' | 'hidden' | 'native'
 *     cursor.on('change', (opts) => {});  // fired after set() / toggle() / hotkeys
 *     cursor.info;                        // live { x, y, speed, state, target }
 *     cursor.destroy();                   // remove everything, restore the system cursor
 *   </script>
 *
 * Element attributes
 *   data-cursor="snap|link|code|none|native"
 *   data-cursor-text="Play"        the cursor becomes a labelled disc
 *   data-cursor-label="Drag"       adds a note to the readout
 *   data-cursor-color="#ff6b81"    tints the cursor over this element
 *   data-magnetic="0.4"            pulls the element toward the pointer (0-1)
 *
 * Turns itself off on touch-only devices and follows prefers-reduced-motion
 * (no trail, no wobble, no magnet) unless you pass { force: true }.
 */
(function (root, factory) {
  if (typeof module === 'object' && module.exports) module.exports = factory();
  else root.WaveCursor = factory();
}(typeof self !== 'undefined' ? self : this, function () {
  'use strict';

  const VERSION = '1.0.0';

  const THEMES = Object.freeze({
    ocean:    { label: 'Ocean',     a: '#4FE3D6', b: '#5B8CFF', ink: '#04161A' },
    synth:    { label: 'Synthwave', a: '#FF5FD2', b: '#FFB454', ink: '#1F0619' },
    terminal: { label: 'Terminal',  a: '#5CFF9D', b: '#C9FF5C', ink: '#03160A' },
    ember:    { label: 'Ember',     a: '#FFA24C', b: '#FF5A6E', ink: '#1F0C02' },
    mono:     { label: 'Mono',      a: '#EEF2F8', b: '#8E9AB0', ink: '#0B0E14' },
  });

  const TRAILS = ['wave', 'glyphs', 'comet', 'none'];

  const DEFAULTS = Object.freeze({
    theme: 'ocean',        // ocean | synth | terminal | ember | mono
    trail: 'wave',         // wave | glyphs | comet | none
    trailLength: 36,       // points kept in the tail (4-120)
    waveAmplitude: 1,      // wave height multiplier (0-3)
    smoothing: 0.2,        // ring follow: 0.03 floaty ... 0.6 tight
    ringSize: 18,          // ring radius in px
    hud: true,             // readout pill: coordinates, Ln/Col, selection, scroll
    inspector: false,      // outline + name the element under the pointer
    crosshair: false,      // full-screen crosshair with pixel rulers
    keystrokes: false,     // echo shortcuts (Ctrl + K, Enter, arrows...)
    snap: true,            // ring wraps around buttons
    magnetic: true,        // buttons lean toward the pointer
    caret: true,           // caret over text and inside fields
    ripple: true,          // click ripples and sparks
    idle: true,            // breathing ring + sonar ping when idle
    scrollMeter: true,     // progress arc while scrolling
    measure: true,         // hold Shift to measure distance
    hotkeys: false,        // single-key shortcuts: T W X H I K ?
    easterEggs: true,      // type "sudo" or "rm -rf"
    fontFamily: 'ui-monospace, SFMono-Regular, Menlo, Consolas, "Liberation Mono", monospace',
    zIndex: 2147483000,
    force: false,          // run on touch-only devices / ignore reduced motion
  });

  const BOOLS = ['hud', 'inspector', 'crosshair', 'keystrokes', 'snap', 'magnetic', 'caret', 'ripple',
    'idle', 'scrollMeter', 'measure', 'hotkeys', 'easterEggs', 'force'];

  const GLYPHS = ['0', '1', '{', '}', '<', '>', '/', ';', '=', '(', ')', '[', ']', '#', '$', '*',
    '=>', '</>', '&&', '||', '::', '++', '!=', 'fn', '0x', 'λ'];

  const STRANDS = [
    { ph: 0, c: 'a', w: 2.2, al: 0.95, amp: 1 },
    { ph: Math.PI, c: 'b', w: 1.7, al: 0.85, amp: 1 },
    { ph: Math.PI / 2, c: 'a', w: 1, al: 0.35, amp: 0.5 },
  ];

  const BAD = [255, 107, 129];
  const PILL_BG = 'rgba(8,12,21,.88)';
  const PILL_FG = '#C9D3E6';
  const PILL_DIM = '#8794AD';

  const SEL_EDIT = 'textarea, input:not([type]), input[type="text"], input[type="search"], input[type="email"], ' +
    'input[type="url"], input[type="tel"], input[type="password"], input[type="number"]';
  const SEL_SNAP = 'button, [role="button"], input[type="button"], input[type="submit"], input[type="reset"], select, summary';
  const SEL_LINK = 'a[href], area[href], label, input, [role="link"], [role="tab"], [role="switch"], ' +
    '[role="checkbox"], [role="radio"], [role="option"], [role="menuitem"]';

  // ---------- helpers ----------
  const clamp = (v, lo, hi) => (v < lo ? lo : v > hi ? hi : v);
  const ease = (k, rate) => 1 - Math.pow(1 - rate, k); // frame-rate independent lerp factor
  const pick = (arr) => arr[(Math.random() * arr.length) | 0];
  const rgba = (c, a) => 'rgba(' + c[0] + ',' + c[1] + ',' + c[2] + ',' + clamp(a, 0, 1).toFixed(3) + ')';
  const mix = (a, b, t) => [
    Math.round(a[0] + (b[0] - a[0]) * t),
    Math.round(a[1] + (b[1] - a[1]) * t),
    Math.round(a[2] + (b[2] - a[2]) * t),
  ];
  const esc = (s) => String(s).replace(/[&<>"']/g, (ch) => (
    { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]
  ));

  function num(v, fallback, lo, hi) {
    if (v === null || v === undefined || v === '') return fallback;
    const n = +v;
    return Number.isFinite(n) ? clamp(n, lo, hi) : fallback;
  }

  function hsl(h, s, l) {
    h = (((h % 360) + 360) % 360) / 360;
    const q = l < 0.5 ? l * (1 + s) : l + s - l * s;
    const p = 2 * l - q;
    const f = (t) => {
      t = (t + 1) % 1;
      if (t < 1 / 6) return p + (q - p) * 6 * t;
      if (t < 1 / 2) return q;
      if (t < 2 / 3) return p + (q - p) * (2 / 3 - t) * 6;
      return p;
    };
    return [f(h + 1 / 3), f(h), f(h - 1 / 3)].map((v) => Math.round(v * 255));
  }

  function caretAt(x, y) {
    try {
      if (document.caretPositionFromPoint) {
        const p = document.caretPositionFromPoint(x, y);
        return p ? { node: p.offsetNode, offset: p.offset } : null;
      }
      if (document.caretRangeFromPoint) {
        const r = document.caretRangeFromPoint(x, y);
        return r ? { node: r.startContainer, offset: r.startOffset } : null;
      }
    } catch (err) { /* some engines throw outside the document */ }
    return null;
  }

  function isEditable(el) {
    if (!el || el.nodeType !== 1) return false;
    if (el.isContentEditable || el.tagName === 'SELECT') return true;
    try { return el.matches(SEL_EDIT); } catch (err) { return false; }
  }

  function isDisabled(el) {
    try { return el.matches(':disabled') || el.getAttribute('aria-disabled') === 'true'; } catch (err) { return false; }
  }

  function describe(el) {
    if (!el || el.nodeType !== 1) return { tag: '', rest: '' };
    const tag = el.tagName.toLowerCase();
    let rest = el.id ? '#' + el.id : '';
    const raw = typeof el.className === 'string' ? el.className : (el.getAttribute('class') || '');
    const cls = raw.trim().split(/\s+/).filter(Boolean).slice(0, 2);
    if (cls.length) rest += '.' + cls.join('.');
    if (rest.length > 30) rest = rest.slice(0, 29) + '…';
    return { tag, rest };
  }

  // ---------- init ----------
  function init(userOptions) {
    if (typeof window === 'undefined' || typeof document === 'undefined') return null;
    if (window.__waveCursor) window.__waveCursor.destroy();

    const opts = Object.assign({}, DEFAULTS);
    const listeners = {};
    const info = { active: false, x: 0, y: 0, speed: 0, state: 'default', target: '' };
    let api = null;

    function on(type, fn) { (listeners[type] || (listeners[type] = [])).push(fn); return api; }
    function off(type, fn) { if (listeners[type]) listeners[type] = listeners[type].filter((f) => f !== fn); return api; }
    function emit(type, data) {
      (listeners[type] || []).slice().forEach((fn) => {
        try { fn(data); } catch (err) { console.error('[WaveCursor]', err); }
      });
    }
    function get() { return Object.assign({}, opts); }

    function applyOptions(patch) {
      Object.keys(patch || {}).forEach((key) => {
        if (Object.prototype.hasOwnProperty.call(DEFAULTS, key)) opts[key] = patch[key];
      });
      if (!Object.prototype.hasOwnProperty.call(THEMES, opts.theme)) opts.theme = DEFAULTS.theme;
      if (TRAILS.indexOf(opts.trail) < 0) opts.trail = DEFAULTS.trail;
      opts.trailLength = Math.round(num(opts.trailLength, DEFAULTS.trailLength, 4, 120));
      opts.waveAmplitude = num(opts.waveAmplitude, DEFAULTS.waveAmplitude, 0, 3);
      opts.smoothing = num(opts.smoothing, DEFAULTS.smoothing, 0.03, 0.6);
      opts.ringSize = num(opts.ringSize, DEFAULTS.ringSize, 6, 48);
      opts.zIndex = Math.round(num(opts.zIndex, DEFAULTS.zIndex, 0, 2147483647));
      if (typeof opts.fontFamily !== 'string' || !opts.fontFamily.trim()) opts.fontFamily = DEFAULTS.fontFamily;
      BOOLS.forEach((k) => { opts[k] = !!opts[k]; });
    }
    applyOptions(userOptions);

    const mq = (q) => (window.matchMedia ? window.matchMedia(q) : null);
    const finePointer = !!(mq('(any-pointer: fine)') || {}).matches;

    // Touch-only device: keep the system behaviour, hand back an inert controller.
    if (!finePointer && !opts.force) {
      api = {
        active: false, version: VERSION, info, get, on, off,
        set(patch) { applyOptions(patch); emit('change', get()); return api; },
        toggle(key) { return typeof DEFAULTS[key] === 'boolean' ? api.set({ [key]: !opts[key] }) : api; },
        toast() { return api; },
        destroy() {},
      };
      return api;
    }

    const reduceMQ = mq('(prefers-reduced-motion: reduce)');
    let reduced = !!(reduceMQ && reduceMQ.matches) && !opts.force;

    // ---------- DOM ----------
    const html = document.documentElement;
    const style = document.createElement('style');
    style.setAttribute('data-wave-cursor', VERSION);
    const layer = document.createElement('div');
    layer.className = 'wc-layer';
    layer.setAttribute('aria-hidden', 'true');
    const canvas = document.createElement('canvas');
    canvas.className = 'wc-canvas';
    const hud = document.createElement('div');
    hud.className = 'wc-pill';
    const toastEl = document.createElement('div');
    toastEl.className = 'wc-pill wc-toast';
    layer.appendChild(canvas);
    layer.appendChild(hud);
    layer.appendChild(toastEl);
    const ctx = canvas.getContext('2d');
    const scratch = document.createElement('canvas').getContext('2d');

    function writeStyle() {
      style.textContent = [
        'html.wc-on, html.wc-on * { cursor: none !important; }',
        'html.wc-on [data-cursor="native"], html.wc-on [data-cursor="native"] * { cursor: auto !important; }',
        '.wc-layer { all: initial; position: fixed; inset: 0; pointer-events: none; z-index: ' + opts.zIndex + '; overflow: hidden; contain: layout style; }',
        '.wc-canvas { all: initial; position: absolute; inset: 0; width: 100%; height: 100%; display: block; pointer-events: none; }',
        '.wc-pill { all: initial; position: absolute; left: 0; top: 0; pointer-events: none; box-sizing: border-box; font: 500 11px/1.35 ' + opts.fontFamily + ';' +
          ' color: #E6ECF5; background: rgba(8, 12, 21, .86); border: 1px solid var(--wc-line); border-radius: 4px; padding: 4px 7px;' +
          ' white-space: nowrap; font-variant-numeric: tabular-nums; opacity: 0; transition: opacity .16s ease;' +
          ' box-shadow: 0 6px 18px rgba(0, 0, 0, .28); -webkit-backdrop-filter: blur(6px); backdrop-filter: blur(6px); }',
        '.wc-pill * { all: unset; }',
        '.wc-pill.wc-show { opacity: 1; }',
        '.wc-pill b { font-weight: 600; color: var(--wc-a); }',
        '.wc-pill i { color: #8794AD; }',
        '.wc-pill .wc-sep { color: #47536B; margin: 0 6px; }',
        '.wc-pill .wc-blink { animation: wc-blink 1.06s steps(1) infinite; }',
        '.wc-toast { background: var(--wc-a); color: var(--wc-ink); border-color: transparent; font-weight: 600;' +
          ' white-space: normal; max-width: min(420px, calc(100vw - 12px)); }',
        '@keyframes wc-blink { 50% { opacity: 0; } }',
      ].join('\n');
    }

    // ---------- state ----------
    const P = { x: 0, y: 0, px: 0, py: 0, speed: 0, has: false, visible: false, down: false, lastMove: 0 };
    const S = { cx: 0, cy: 0, vx: 0, vy: 0, w: 36, h: 36, r: 18, press: 1, alpha: 0 };
    let hover = { state: 'default', el: null };
    let target = null;
    let targetDesc = { tag: '', rest: '' };
    let hoverDirty = true;
    let caret = null;
    let lnCol = null;
    let colorOverride = null;
    let label = null;
    const trail = [];
    const NX = new Float32Array(128);
    const NY = new Float32Array(128);
    const particles = [];
    const ripples = [];
    const magnets = new Map();
    let measure = null;
    let scrollT = -1e9;
    let scrollPct = 0;
    let scrollDir = 1;
    const scrollMemo = new WeakMap();
    let selLen = 0;
    let typed = '';
    let rootUntil = 0;
    let explodeUntil = 0;
    let lastSonar = 0;
    let spawnAcc = 0;
    let toastUntil = 0, toastW = 0, toastH = 0, toastShown = false;
    let hudHTML = '', hudW = 0, hudH = 0, hudShown = false;
    let themeRGB = null;
    let cssKey = '';
    let W = 0, H = 0, raf = 0, last = 0, blank = false, mounted = false;
    const bound = [];

    function listen(t, type, fn, o) { t.addEventListener(type, fn, o); bound.push([t, type, fn, o]); }

    function parseColor(str) {
      scratch.fillStyle = '#000';
      scratch.fillStyle = String(str);
      const v = scratch.fillStyle;
      if (v[0] === '#') {
        const n = parseInt(v.slice(1, 7), 16);
        return [(n >> 16) & 255, (n >> 8) & 255, n & 255];
      }
      const m = v.match(/[\d.]+/g);
      return m ? [+m[0] | 0, +m[1] | 0, +m[2] | 0] : [255, 255, 255];
    }

    function computeTheme() {
      const t = THEMES[opts.theme] || THEMES.ocean;
      themeRGB = { a: parseColor(t.a), b: parseColor(t.b), ink: parseColor(t.ink) };
    }

    function colors(now) {
      let a = themeRGB.a, b = themeRGB.b, ink = themeRGB.ink;
      if (now < rootUntil) { const h = now / 8; a = hsl(h, 1, 0.66); b = hsl(h + 90, 1, 0.62); ink = [12, 8, 22]; }
      if (colorOverride) a = colorOverride;
      const key = a.join() + '|' + ink.join();
      if (key !== cssKey) {
        cssKey = key;
        layer.style.setProperty('--wc-a', rgba(a, 1));
        layer.style.setProperty('--wc-ink', rgba(ink, 1));
        layer.style.setProperty('--wc-line', rgba(a, 0.35));
      }
      return { a, b, ink };
    }

    function resize() {
      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      W = window.innerWidth;
      H = window.innerHeight;
      canvas.width = Math.round(W * dpr);
      canvas.height = Math.round(H * dpr);
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
      hoverDirty = true;
      blank = false;
    }

    // ---------- hover classification ----------
    function classify(el) {
      for (let n = el; n && n.nodeType === 1; n = n.parentElement) {
        const dc = n.getAttribute('data-cursor');
        if (dc === 'native') return { state: 'native', el: n };
        if (dc === 'none') return { state: 'hidden', el: n };
        if (n.hasAttribute('data-cursor-text')) return { state: 'disc', el: n };
        if (n.isContentEditable || n.matches(SEL_EDIT)) return { state: isDisabled(n) ? 'disabled' : 'edit', el: n };
        if (dc === 'snap' || n.matches(SEL_SNAP)) return { state: isDisabled(n) ? 'disabled' : 'snap', el: n };
        if (dc === 'link' || n.matches(SEL_LINK)) return { state: isDisabled(n) ? 'disabled' : 'link', el: n };
        if (dc === 'code' || n.tagName === 'PRE') return { state: 'code', el: n };
      }
      return { state: 'default', el: null };
    }

    // Returns the rect of the character under (x, y), with a little vertical
    // slack so the caret does not flicker in the gap between lines.
    function textAt(x, y) {
      const pos = caretAt(x, y);
      if (!pos || !pos.node || pos.node.nodeType !== 3) return null;
      const node = pos.node;
      const len = node.length;
      if (!len) return null;
      const range = document.createRange();
      for (let i = pos.offset - 1; i <= pos.offset; i++) {
        if (i < 0 || i >= len) continue;
        range.setStart(node, i);
        range.setEnd(node, i + 1);
        const rects = range.getClientRects();
        for (let j = 0; j < rects.length; j++) {
          const rc = rects[j];
          const pad = rc.height * 0.3;
          if (rc.width > 0 && x >= rc.left - 2 && x <= rc.right + 2 && y >= rc.top - pad && y <= rc.bottom + pad) return rc;
        }
      }
      return null;
    }

    function lineCol(pre, x, y) {
      const pos = caretAt(x, y);
      if (!pos || !pos.node || !pre.contains(pos.node)) return null;
      try {
        const r = document.createRange();
        r.setStart(pre, 0);
        r.setEnd(pos.node, pos.offset);
        const lines = r.toString().split('\n');
        return { ln: lines.length, col: lines[lines.length - 1].length + 1 };
      } catch (err) { return null; }
    }

    function resolveHover() {
      const el = document.elementFromPoint(P.x, P.y);
      const prev = hover.state;
      const h = el ? classify(el) : { state: 'default', el: null };
      caret = null;
      lnCol = null;

      if (h.state === 'snap') {
        const r = h.el.getBoundingClientRect();
        if (!opts.snap || r.width > 560 || r.height > 240) h.state = 'link';
        else h.br = parseFloat(getComputedStyle(h.el).borderTopLeftRadius) || 0;
      }
      if (h.state === 'edit') {
        if (!opts.caret) h.state = 'link';
        else {
          const fs = parseFloat(getComputedStyle(h.el).fontSize) || 14;
          const multi = h.el.tagName === 'TEXTAREA' || h.el.isContentEditable;
          const r = h.el.getBoundingClientRect();
          caret = { h: clamp(fs * 1.35, 10, 80), y: multi ? null : r.top + r.height / 2 };
        }
      }
      if (h.state === 'default' && opts.caret) {
        const rc = textAt(P.x, P.y);
        if (rc) { h.state = 'text'; caret = { h: clamp(rc.height, 10, 96), y: rc.top + rc.height / 2 }; }
      }
      if (h.state === 'code') lnCol = lineCol(h.el, P.x, P.y);

      hover = h;
      target = el;
      targetDesc = describe(el);
      colorOverride = null;
      label = null;
      if (el && el.closest) {
        const cEl = el.closest('[data-cursor-color]');
        if (cEl) colorOverride = parseColor(cEl.getAttribute('data-cursor-color'));
        const lEl = el.closest('[data-cursor-label]');
        if (lEl) label = lEl.getAttribute('data-cursor-label');
      }
      if (h.state !== prev) emit('state', h.state);
    }

    // ---------- magnetic elements ----------
    function updateMagnets(k) {
      let mEl = null;
      if (opts.magnetic && !reduced && P.visible && target && target.closest) {
        mEl = target.closest('[data-magnetic]');
        if (!mEl && hover.state === 'snap') mEl = hover.el;
        if (mEl && (isDisabled(mEl) || mEl.getAttribute('data-magnetic') === '0')) mEl = null;
      }
      if (mEl && !magnets.has(mEl)) magnets.set(mEl, { x: 0, y: 0 });
      const f = ease(k, 0.2);
      magnets.forEach((m, el) => {
        let tx = 0, ty = 0;
        if (el === mEl) {
          const r = el.getBoundingClientRect();
          const cx = r.left + r.width / 2 - m.x;
          const cy = r.top + r.height / 2 - m.y;
          const strength = num(el.getAttribute('data-magnetic'), 0.3, 0, 1);
          const max = clamp(Math.min(r.width, r.height) * 0.4, 6, 18);
          tx = clamp((P.x - cx) * strength, -max, max);
          ty = clamp((P.y - cy) * strength, -max, max);
        }
        m.x += (tx - m.x) * f;
        m.y += (ty - m.y) * f;
        if (el !== mEl && Math.abs(m.x) < 0.05 && Math.abs(m.y) < 0.05) {
          el.style.translate = '';
          magnets.delete(el);
        } else {
          el.style.translate = m.x.toFixed(2) + 'px ' + m.y.toFixed(2) + 'px';
        }
      });
    }

    function releaseMagnets() {
      magnets.forEach((m, el) => { el.style.translate = ''; });
      magnets.clear();
    }

    // ---------- ring shape (spring + morph) ----------
    function updateShape(now, k, idle) {
      const st = hover.state;
      const R = opts.ringSize;
      let tx = P.x, ty = P.y, tw = R * 2, th = R * 2, tr = R;
      let stiff = opts.smoothing;

      if (st === 'link') { tw = th = R * 2.6; tr = tw / 2; }
      else if (st === 'disc') { tw = th = 84; tr = 42; }
      else if (st === 'snap' && hover.el) {
        const r = hover.el.getBoundingClientRect();
        const pad = 6;
        tw = r.width + pad * 2;
        th = r.height + pad * 2;
        tr = Math.min((hover.br || 0) + pad, th / 2, tw / 2);
        const cx = r.left + r.width / 2, cy = r.top + r.height / 2;
        tx = cx + (P.x - cx) * 0.12;
        ty = cy + (P.y - cy) * 0.12;
        stiff = Math.max(stiff, 0.22);
      } else if ((st === 'text' || st === 'edit') && caret) {
        tw = 2.5; th = caret.h; tr = 1.25;
        ty = caret.y == null ? P.y : caret.y;
        stiff = Math.max(stiff, 0.4);
      } else if (st === 'code') { tw = th = 30; tr = 2; }

      if (idle) { const b = Math.sin(now / 380) * 2.4; tw += b * 2; th += b * 2; tr += b; }

      S.press += ((P.down ? 0.8 : 1) - S.press) * ease(k, 0.35);
      tw *= S.press; th *= S.press; tr *= S.press;

      if (reduced) {
        S.cx = tx; S.cy = ty; S.vx = 0; S.vy = 0;
      } else {
        // damped spring, sub-stepped so long frames stay stable
        const c = Math.min(0.98, 1.24 * Math.sqrt(stiff));
        const steps = Math.max(1, Math.ceil(k));
        const kk = k / steps;
        for (let i = 0; i < steps; i++) {
          S.vx += ((tx - S.cx) * stiff - c * S.vx) * kk;
          S.vy += ((ty - S.cy) * stiff - c * S.vy) * kk;
          S.cx += S.vx * kk;
          S.cy += S.vy * kk;
        }
      }
      const m = ease(k, 0.26);
      S.w += (tw - S.w) * m;
      S.h += (th - S.h) * m;
      S.r += (tr - S.r) * m;

      const visible = P.has && P.visible && st !== 'hidden' && st !== 'native' && now > explodeUntil;
      S.alpha += ((visible ? 1 : 0) - S.alpha) * ease(k, 0.25);
    }

    // ---------- effects ----------
    function addRipple(x, y, o) {
      ripples.push({
        x, y, t0: performance.now() + (o.delay || 0), max: o.max || 44, dur: o.dur || 600,
        c: o.c || 'a', wavy: !!o.wavy, alpha: o.alpha == null ? 1 : o.alpha, lw: o.lw || 1.5,
      });
      if (ripples.length > 40) ripples.shift();
    }

    function addParticle(p) {
      p.max = p.life;
      p.ch = p.ch || pick(GLYPHS);
      p.size = p.size || (11 + Math.random() * 4) | 0;
      p.rot = p.rot || 0;
      p.vr = p.vr == null ? (Math.random() - 0.5) * 0.06 : p.vr;
      p.g = p.g || 0;
      particles.push(p);
      if (particles.length > 180) particles.shift();
    }

    function explode() {
      if (!P.has) return;
      for (let i = 0; i < 34; i++) {
        const a = Math.random() * Math.PI * 2, sp = 2 + Math.random() * 5;
        addParticle({
          kind: 'glyph', x: P.x, y: P.y, vx: Math.cos(a) * sp, vy: Math.sin(a) * sp, g: 0.12,
          life: 1100 + Math.random() * 400, c: Math.random() < 0.5 ? 'a' : 'b', vr: (Math.random() - 0.5) * 0.2,
        });
      }
      explodeUntil = performance.now() + 1500;
    }

    // ---------- drawing ----------
    function roundRectPath(x, y, w, h, r) {
      r = Math.max(0, Math.min(r, w / 2, h / 2));
      ctx.beginPath();
      ctx.moveTo(x + r, y);
      ctx.arcTo(x + w, y, x + w, y + h, r);
      ctx.arcTo(x + w, y + h, x, y + h, r);
      ctx.arcTo(x, y + h, x, y, r);
      ctx.arcTo(x, y, x + w, y, r);
      ctx.closePath();
    }

    function drawPill(x, y, segs, c, center) {
      ctx.font = '500 10.5px ' + opts.fontFamily;
      ctx.textAlign = 'left';
      ctx.textBaseline = 'middle';
      let w = 12;
      const widths = segs.map((s) => { const m = ctx.measureText(s.t).width; w += m; return m; });
      const h = 19;
      const px = clamp(center ? x - w / 2 : x, 4, Math.max(4, W - w - 4));
      const py = clamp(y, 4, Math.max(4, H - h - 4));
      roundRectPath(px, py, w, h, 3);
      ctx.fillStyle = PILL_BG;
      ctx.fill();
      ctx.strokeStyle = rgba(c.a, 0.4);
      ctx.lineWidth = 1;
      ctx.stroke();
      let cx = px + 6;
      segs.forEach((s, i) => { ctx.fillStyle = s.c; ctx.fillText(s.t, cx, py + h / 2 + 0.5); cx += widths[i]; });
    }

    function drawCrosshair(c) {
      const RS = 18;
      const x = Math.round(P.x) + 0.5, y = Math.round(P.y) + 0.5;
      ctx.save();
      ctx.lineWidth = 1;
      ctx.setLineDash([3, 5]);
      ctx.strokeStyle = rgba(c.a, 0.32);
      ctx.beginPath();
      ctx.moveTo(x, RS); ctx.lineTo(x, H);
      ctx.moveTo(RS, y); ctx.lineTo(W, y);
      ctx.stroke();
      ctx.setLineDash([]);

      ctx.fillStyle = 'rgba(8,12,21,.86)';
      ctx.fillRect(0, 0, W, RS);
      ctx.fillRect(0, RS, RS, H - RS);
      ctx.strokeStyle = 'rgba(190,202,226,.3)';
      ctx.beginPath();
      for (let i = 0; i <= W; i += 10) {
        const l = i % 100 === 0 ? RS : i % 50 === 0 ? 8 : 4;
        ctx.moveTo(i + 0.5, RS); ctx.lineTo(i + 0.5, RS - l);
      }
      for (let j = RS + (10 - (RS % 10)); j <= H; j += 10) {
        const l = j % 100 === 0 ? RS : j % 50 === 0 ? 8 : 4;
        ctx.moveTo(RS, j + 0.5); ctx.lineTo(RS - l, j + 0.5);
      }
      ctx.stroke();

      ctx.font = '9px ' + opts.fontFamily;
      ctx.textBaseline = 'top';
      ctx.textAlign = 'left';
      ctx.fillStyle = 'rgba(190,202,226,.55)';
      for (let i = 100; i < W; i += 100) ctx.fillText(String(i), i + 3, 3);
      for (let j = 100; j < H; j += 100) {
        ctx.save(); ctx.translate(3, j - 3); ctx.rotate(-Math.PI / 2); ctx.fillText(String(j), 0, 0); ctx.restore();
      }

      // pointer markers on both rulers
      ctx.font = '600 9px ' + opts.fontFamily;
      const xs = String(Math.round(P.x)), ys = String(Math.round(P.y));
      const xw = ctx.measureText(xs).width + 6, yw = ctx.measureText(ys).width + 6;
      ctx.fillStyle = rgba(c.a, 1);
      ctx.fillRect(x - 0.5, 0, 1, RS);
      ctx.fillRect(0, y - 0.5, RS, 1);
      const bx = clamp(x + 3, RS, W - xw - 2);
      ctx.fillRect(bx, 3, xw, RS - 6);
      ctx.save();
      ctx.translate(3, clamp(y - 3, RS + yw, H - 2));
      ctx.rotate(-Math.PI / 2);
      ctx.fillRect(0, 0, yw, RS - 6);
      ctx.fillStyle = rgba(c.ink, 1);
      ctx.fillText(ys, 3, 2.5);
      ctx.restore();
      ctx.fillStyle = rgba(c.ink, 1);
      ctx.fillText(xs, bx + 3, 5.5);
      ctx.restore();
    }

    function drawInspector(c) {
      const el = target;
      if (!el || el === html || el === document.body || !el.getBoundingClientRect) return;
      const r = el.getBoundingClientRect();
      if (r.width < 1 || r.height < 1 || (r.width >= W * 0.96 && r.height >= H * 0.9)) return;
      ctx.save();
      ctx.fillStyle = rgba(c.a, 0.06);
      ctx.fillRect(r.left, r.top, r.width, r.height);
      ctx.setLineDash([4, 3]);
      ctx.strokeStyle = rgba(c.a, 0.6);
      ctx.lineWidth = 1;
      ctx.strokeRect(Math.round(r.left) + 0.5, Math.round(r.top) + 0.5, Math.max(0, Math.round(r.width) - 1), Math.max(0, Math.round(r.height) - 1));
      ctx.setLineDash([]);
      const segs = [{ t: targetDesc.tag, c: rgba(c.a, 1) }];
      if (targetDesc.rest) segs.push({ t: targetDesc.rest, c: PILL_FG });
      segs.push({ t: '  ' + Math.round(r.width) + '×' + Math.round(r.height), c: PILL_DIM });
      drawPill(r.left, r.top - 23 >= 4 ? r.top - 23 : r.bottom + 4, segs, c, false);
      ctx.restore();
    }

    function drawTrail(c, now) {
      if (reduced || opts.trail === 'none' || opts.trail === 'glyphs') return;
      const n = trail.length;
      if (n < 3) return;
      let span = 0;
      for (let i = 1; i < n; i++) span += Math.abs(trail[i].x - trail[i - 1].x) + Math.abs(trail[i].y - trail[i - 1].y);
      if (span < 2) return;
      ctx.save();
      ctx.lineCap = 'round';
      ctx.lineJoin = 'round';
      if (opts.trail === 'wave') drawWave(c, now, n); else drawComet(c, n);
      ctx.restore();
    }

    // Two strands half a period apart plus a faint centre line: a helix of
    // sine waves that travels down the tail and grows with pointer speed.
    function drawWave(c, now, n) {
      let lx = 0, ly = -1;
      for (let i = 0; i < n; i++) {
        const a = trail[Math.max(0, i - 1)], b = trail[Math.min(n - 1, i + 1)];
        const dx = b.x - a.x, dy = b.y - a.y, L = Math.hypot(dx, dy);
        if (L > 0.01) { lx = -dy / L; ly = dx / L; }
        NX[i] = lx; NY[i] = ly;
      }
      const amp = 10 * opts.waveAmplitude * clamp(0.3 + P.speed / 16, 0.3, 1.2);
      const t = now * 0.011;
      for (let s = 0; s < STRANDS.length; s++) {
        const st = STRANDS[s];
        const col = st.c === 'b' ? c.b : c.a;
        let px = trail[0].x, py = trail[0].y;
        for (let i = 1; i < n; i++) {
          const u = i / (n - 1);
          const env = Math.sin(Math.PI * Math.pow(u, 0.7));
          const off = Math.sin(t - i * 0.45 + st.ph) * amp * env * st.amp;
          const x = trail[i].x + NX[i] * off, y = trail[i].y + NY[i] * off;
          ctx.beginPath();
          ctx.moveTo(px, py);
          ctx.lineTo(x, y);
          ctx.strokeStyle = rgba(col, st.al * Math.pow(1 - u, 1.1));
          ctx.lineWidth = st.w * (1 - u * 0.75);
          ctx.stroke();
          px = x; py = y;
        }
      }
    }

    function drawComet(c, n) {
      ctx.beginPath();
      ctx.moveTo(trail[0].x, trail[0].y);
      for (let i = 1; i < n - 1; i++) {
        ctx.quadraticCurveTo(trail[i].x, trail[i].y, (trail[i].x + trail[i + 1].x) / 2, (trail[i].y + trail[i + 1].y) / 2);
      }
      ctx.strokeStyle = rgba(c.a, 0.12);
      ctx.lineWidth = 9;
      ctx.stroke();
      for (let i = 1; i < n; i++) {
        const u = i / (n - 1);
        ctx.beginPath();
        ctx.moveTo(trail[i - 1].x, trail[i - 1].y);
        ctx.lineTo(trail[i].x, trail[i].y);
        ctx.strokeStyle = rgba(mix(c.a, c.b, u), Math.pow(1 - u, 1.2));
        ctx.lineWidth = 3.2 * (1 - u) + 0.4;
        ctx.stroke();
      }
    }

    function drawParticles(c, dt, k) {
      for (let i = particles.length - 1; i >= 0; i--) {
        const p = particles[i];
        p.life -= dt;
        if (p.life <= 0) { particles.splice(i, 1); continue; }
        const drag = Math.pow(0.97, k);
        p.x += p.vx * k;
        p.y += p.vy * k;
        p.vx *= drag;
        p.vy = p.vy * drag + p.g * k;
        p.rot += p.vr * k;
        const al = Math.min(1, (p.life / p.max) * 1.6);
        const col = p.c === 'b' ? c.b : c.a;
        if (p.kind === 'spark') {
          ctx.beginPath();
          ctx.moveTo(p.x, p.y);
          ctx.lineTo(p.x - p.vx * 2.6, p.y - p.vy * 2.6);
          ctx.strokeStyle = rgba(col, al);
          ctx.lineWidth = 1.5;
          ctx.lineCap = 'round';
          ctx.stroke();
        } else {
          ctx.save();
          ctx.translate(p.x, p.y);
          ctx.rotate(p.rot);
          ctx.font = '600 ' + p.size + 'px ' + opts.fontFamily;
          ctx.textAlign = 'center';
          ctx.textBaseline = 'middle';
          ctx.fillStyle = rgba(col, al);
          ctx.fillText(p.ch, 0, 0);
          ctx.restore();
        }
      }
    }

    function drawRipples(c, now) {
      for (let i = ripples.length - 1; i >= 0; i--) {
        const rp = ripples[i];
        const p = (now - rp.t0) / rp.dur;
        if (p < 0) continue;
        if (p >= 1) { ripples.splice(i, 1); continue; }
        const e = 1 - Math.pow(1 - p, 3);
        const rad = 3 + e * rp.max;
        const al = Math.pow(1 - p, 1.5) * rp.alpha;
        ctx.beginPath();
        if (rp.wavy && !reduced) {
          const steps = 72, amp = 3.2 * (1 - p);
          for (let j = 0; j <= steps; j++) {
            const a = (j / steps) * Math.PI * 2;
            const rr = rad + Math.sin(a * 9 + p * 16) * amp;
            const x = rp.x + Math.cos(a) * rr, y = rp.y + Math.sin(a) * rr;
            if (j) ctx.lineTo(x, y); else ctx.moveTo(x, y);
          }
        } else {
          ctx.arc(rp.x, rp.y, rad, 0, Math.PI * 2);
        }
        ctx.strokeStyle = rgba(rp.c === 'b' ? c.b : c.a, al);
        ctx.lineWidth = rp.lw * (1 - p * 0.6);
        ctx.stroke();
      }
    }

    function drawMeasure(c) {
      const ax = measure.x, ay = measure.y, bx = P.x, by = P.y;
      const dx = bx - ax, dy = by - ay, d = Math.hypot(dx, dy);
      ctx.save();
      ctx.setLineDash([2, 4]);
      ctx.strokeStyle = rgba(c.b, 0.55);
      ctx.lineWidth = 1;
      ctx.strokeRect(Math.min(ax, bx) + 0.5, Math.min(ay, by) + 0.5, Math.abs(dx), Math.abs(dy));
      ctx.setLineDash([]);
      ctx.strokeStyle = rgba(c.a, 1);
      ctx.lineWidth = 1.25;
      ctx.beginPath();
      ctx.moveTo(ax, ay);
      ctx.lineTo(bx, by);
      if (d > 1) {
        const nx = (-dy / d) * 6, ny = (dx / d) * 6;
        ctx.moveTo(ax - nx, ay - ny); ctx.lineTo(ax + nx, ay + ny);
        ctx.moveTo(bx - nx, by - ny); ctx.lineTo(bx + nx, by + ny);
      }
      ctx.stroke();
      ctx.beginPath();
      ctx.arc(ax, ay, 3, 0, Math.PI * 2);
      ctx.fillStyle = rgba(c.a, 1);
      ctx.fill();
      const deg = Math.round(((Math.atan2(-dy, dx) * 180) / Math.PI + 360) % 360);
      drawPill((ax + bx) / 2, (ay + by) / 2 - 28, [
        { t: Math.round(d) + 'px', c: rgba(c.a, 1) },
        { t: '  ' + Math.abs(Math.round(dx)) + '×' + Math.abs(Math.round(dy)), c: PILL_FG },
        { t: '  ' + deg + '°', c: PILL_DIM },
      ], c, true);
      ctx.restore();
    }

    function drawRing(c, now) {
      if (S.alpha < 0.01) return;
      const st = hover.state;
      const w = S.w, h = S.h, r = S.r;
      ctx.save();
      ctx.globalAlpha = S.alpha;
      ctx.translate(S.cx, S.cy);

      if (st === 'text' || st === 'edit') {
        const blink = now - P.lastMove < 600 ? 1 : (Math.floor(now / 530) % 2 ? 0.45 : 1);
        roundRectPath(-w / 2, -h / 2, w, h, r);
        ctx.fillStyle = rgba(c.a, blink);
        ctx.fill();
        if (h > 12) { // I-beam serifs
          ctx.fillRect(-3.5, -h / 2, 7, 1.5);
          ctx.fillRect(-3.5, h / 2 - 1.5, 7, 1.5);
        }
      } else if (st === 'snap') {
        roundRectPath(-w / 2, -h / 2, w, h, r);
        ctx.fillStyle = rgba(c.a, 0.1);
        ctx.fill();
        ctx.strokeStyle = rgba(c.a, 0.8);
        ctx.lineWidth = 1.25;
        ctx.stroke();
      } else if (st === 'code') {
        const L = Math.min(w, h) * 0.32;
        ctx.strokeStyle = rgba(c.a, 0.95);
        ctx.lineWidth = 1.75;
        ctx.lineCap = 'round';
        ctx.beginPath();
        [[-1, -1], [1, -1], [1, 1], [-1, 1]].forEach(([sx, sy]) => {
          const x = (sx * w) / 2, y = (sy * h) / 2;
          ctx.moveTo(x, y - sy * L);
          ctx.lineTo(x, y);
          ctx.lineTo(x - sx * L, y);
        });
        ctx.stroke();
      } else if (st === 'disc') {
        const rad = Math.max(1, w / 2);
        ctx.beginPath();
        ctx.arc(0, 0, rad, 0, Math.PI * 2);
        ctx.fillStyle = rgba(c.a, 0.94);
        ctx.fill();
        ctx.beginPath();
        ctx.arc(0, 0, rad + 5, 0, Math.PI * 2);
        ctx.strokeStyle = rgba(c.a, 0.3);
        ctx.lineWidth = 1;
        ctx.stroke();
        const txt = String((hover.el && hover.el.getAttribute('data-cursor-text')) || '').toUpperCase().slice(0, 14);
        ctx.font = '700 11px ' + opts.fontFamily;
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        const spaced = 'letterSpacing' in ctx;
        if (spaced) ctx.letterSpacing = '1.5px';
        ctx.fillStyle = rgba(c.ink, 1);
        ctx.fillText(txt, spaced ? 0.75 : 0, 1);
        if (spaced) ctx.letterSpacing = '0px';
      } else {
        // default, link, disabled: a reticle that stretches along its velocity
        const sp = Math.hypot(S.vx, S.vy);
        if (!reduced && sp > 0.3) {
          const ang = Math.atan2(S.vy, S.vx), s = Math.min(sp / 40, 0.32);
          ctx.rotate(ang);
          ctx.scale(1 + s, 1 - s * 0.55);
          ctx.rotate(-ang);
        }
        const rad = Math.max(1, w / 2);
        const bad = st === 'disabled';
        const col = bad ? BAD : c.a;
        ctx.beginPath();
        ctx.arc(0, 0, rad, 0, Math.PI * 2);
        ctx.fillStyle = rgba(col, st === 'link' ? 0.16 : 0.05);
        ctx.fill();
        ctx.strokeStyle = 'rgba(0,0,0,.22)';
        ctx.lineWidth = 3;
        ctx.stroke();
        ctx.strokeStyle = rgba(col, 0.95);
        ctx.lineWidth = 1.5;
        ctx.stroke();
        ctx.lineCap = 'round';
        if (bad) {
          const q = rad * 0.7;
          ctx.beginPath();
          ctx.moveTo(-q, -q);
          ctx.lineTo(q, q);
          ctx.stroke();
        } else {
          const rot = reduced ? 0 : (now / 1800) * (st === 'link' ? 2.2 : 1);
          ctx.beginPath();
          for (let i = 0; i < 4; i++) {
            const a = rot + (i * Math.PI) / 2, ca = Math.cos(a), sa = Math.sin(a);
            ctx.moveTo(ca * (rad + 2.5), sa * (rad + 2.5));
            ctx.lineTo(ca * (rad + 6.5), sa * (rad + 6.5));
          }
          ctx.stroke();
        }
      }
      ctx.restore();
    }

    function drawScroll(c, now) {
      const st = hover.state;
      const age = now - scrollT;
      if (!opts.scrollMeter || age > 1000 || S.alpha < 0.01 || st === 'snap' || st === 'text' || st === 'edit') return;
      const f = 1 - clamp((age - 600) / 400, 0, 1);
      const rad = Math.max(S.w, S.h) / 2 + 9;
      ctx.save();
      ctx.globalAlpha = f * S.alpha;
      ctx.lineWidth = 2.25;
      ctx.lineCap = 'round';
      ctx.beginPath();
      ctx.arc(S.cx, S.cy, rad, 0, Math.PI * 2);
      ctx.strokeStyle = rgba(c.a, 0.16);
      ctx.stroke();
      ctx.beginPath();
      ctx.arc(S.cx, S.cy, rad, -Math.PI / 2, -Math.PI / 2 + Math.max(0.02, scrollPct) * Math.PI * 2);
      ctx.strokeStyle = rgba(c.a, 0.95);
      ctx.stroke();
      ctx.restore();
    }

    function drawDot(c) {
      const st = hover.state;
      if (S.alpha < 0.01 || st === 'text' || st === 'edit' || st === 'disc') return;
      const rad = (P.down ? 3.6 : 2.6) * (st === 'snap' ? 0.8 : 1);
      ctx.save();
      ctx.globalAlpha = S.alpha;
      ctx.beginPath();
      ctx.arc(P.x, P.y, rad + 4, 0, Math.PI * 2);
      ctx.fillStyle = rgba(c.a, 0.16);
      ctx.fill();
      ctx.beginPath();
      ctx.arc(P.x, P.y, rad, 0, Math.PI * 2);
      ctx.fillStyle = rgba(st === 'disabled' ? BAD : c.a, 1);
      ctx.fill();
      ctx.lineWidth = 1;
      ctx.strokeStyle = 'rgba(0,0,0,.35)';
      ctx.stroke();
      ctx.restore();
    }

    // ---------- readout + toast ----------
    function updateHud(now, idle) {
      const show = opts.hud && P.has && P.visible && S.alpha > 0.05;
      if (show) {
        const parts = ['<b>' + Math.round(P.x) + '</b><i>,</i><b>' + Math.round(P.y) + '</b>'];
        if (lnCol) parts.push('Ln ' + lnCol.ln + ', Col ' + lnCol.col);
        if (selLen) parts.push('sel ' + selLen);
        if (label) parts.push(esc(label));
        if (opts.scrollMeter && now - scrollT < 1000) parts.push((scrollDir < 0 ? '↑ ' : '↓ ') + Math.round(scrollPct * 100) + '%');
        if (idle) parts.push('idle<span class="wc-blink">_</span>');
        if (now < rootUntil) parts.push('<b>#</b> root');
        const markup = parts.join('<span class="wc-sep">|</span>');
        if (markup !== hudHTML) {
          hud.innerHTML = markup;
          hudHTML = markup;
          hudW = hud.offsetWidth;
          hudH = hud.offsetHeight;
        }
        let x = P.x + 18, y = P.y + 20;
        if (x + hudW > W - 6) x = P.x - 18 - hudW;
        if (y + hudH > H - 6) y = P.y - 20 - hudH;
        hud.style.transform = 'translate3d(' + Math.round(x) + 'px,' + Math.round(y) + 'px,0)';
      }
      if (show !== hudShown) { hud.classList.toggle('wc-show', show); hudShown = show; }
    }

    function toast(msg, ms) {
      if (msg == null || msg === '') return api;
      toastEl.textContent = String(msg);
      toastW = toastEl.offsetWidth;
      toastH = toastEl.offsetHeight;
      toastUntil = performance.now() + (ms || 1400);
      return api;
    }

    function updateToast(now) {
      const show = now < toastUntil;
      if (show) {
        let x, y;
        if (P.has && P.visible) {
          x = P.x + 16;
          y = P.y - 22 - toastH;
          if (x + toastW > W - 6) x = P.x - 16 - toastW;
          if (y < 6) y = P.y + 26 + (hudShown ? hudH + 6 : 0);
        } else {
          x = (W - toastW) / 2;
          y = H - toastH - 24;
        }
        x = clamp(x, 6, Math.max(6, W - toastW - 6));
        toastEl.style.transform = 'translate3d(' + Math.round(x) + 'px,' + Math.round(y) + 'px,0)';
      }
      if (show !== toastShown) { toastEl.classList.toggle('wc-show', show); toastShown = show; }
    }

    // ---------- main loop ----------
    function frame(now) {
      raf = requestAnimationFrame(frame);
      const dt = clamp(now - last, 1, 50);
      last = now;
      const k = dt / 16.667;

      const dx = P.x - P.px, dy = P.y - P.py;
      P.px = P.x; P.py = P.y;
      P.speed += (Math.hypot(dx, dy) / k - P.speed) * ease(k, 0.3);

      if (hoverDirty && P.has) { hoverDirty = false; resolveHover(); }
      const st = hover.state;
      const idle = opts.idle && !reduced && P.has && P.visible && st === 'default' && now - P.lastMove > 2600;

      updateMagnets(k);
      updateShape(now, k, idle);

      if (P.has) {
        const len = opts.trailLength;
        const pt = trail.length >= len ? trail.pop() : { x: 0, y: 0 };
        pt.x = P.x; pt.y = P.y;
        trail.unshift(pt);
        while (trail.length > len) trail.pop();
      }

      if (opts.trail === 'glyphs' && !reduced && P.visible) {
        spawnAcc += Math.hypot(dx, dy);
        while (spawnAcc > 18) {
          spawnAcc -= 18;
          addParticle({
            kind: 'glyph', x: P.x + (Math.random() - 0.5) * 6, y: P.y + (Math.random() - 0.5) * 6,
            vx: (Math.random() - 0.5) * 0.8 - dx * 0.03, vy: (Math.random() - 0.5) * 0.8 - dy * 0.03 - 0.2,
            g: -0.01, life: 700 + Math.random() * 500, c: Math.random() < 0.55 ? 'a' : 'b',
          });
        }
      } else spawnAcc = 0;

      if (idle) {
        if (now - lastSonar > 1800) { lastSonar = now; addRipple(S.cx, S.cy, { max: 52, dur: 1500, alpha: 0.55, lw: 1 }); }
      } else lastSonar = now - 900;

      const c = colors(now);
      const busy = S.alpha > 0.005 || particles.length > 0 || ripples.length > 0;
      if (busy || !blank) {
        ctx.clearRect(0, 0, W, H);
        blank = !busy;
        if (busy) {
          const live = P.has && P.visible;
          if (live && opts.crosshair) drawCrosshair(c);
          if (live && opts.inspector && st !== 'snap' && st !== 'hidden' && st !== 'native') drawInspector(c);
          if (live) drawTrail(c, now);
          drawParticles(c, dt, k);
          drawRipples(c, now);
          if (live && measure) drawMeasure(c);
          drawRing(c, now);
          drawScroll(c, now);
          drawDot(c);
        }
      }

      updateHud(now, idle);
      updateToast(now);

      info.x = P.x;
      info.y = P.y;
      info.speed = P.speed * 60;
      info.state = st;
      info.target = targetDesc.tag + targetDesc.rest;
    }

    // ---------- events ----------
    function onPointerMove(e) {
      if (e.pointerType === 'touch') { P.visible = false; return; }
      P.x = e.clientX;
      P.y = e.clientY;
      if (!P.has) { P.has = true; P.px = P.x; P.py = P.y; S.cx = P.x; S.cy = P.y; }
      P.visible = true;
      P.lastMove = performance.now();
      hoverDirty = true;
    }

    function onPointerDown(e) {
      if (e.pointerType === 'touch') return;
      onPointerMove(e);
      P.down = true;
      if (!opts.ripple) return;
      const c = e.button === 2 ? 'b' : 'a';
      addRipple(P.x, P.y, { max: 44, dur: 640, c, wavy: true, lw: 1.8 });
      addRipple(P.x, P.y, { max: 72, dur: 820, delay: 80, c, alpha: 0.45, lw: 1 });
      if (reduced) return;
      for (let i = 0; i < 8; i++) {
        const a = (i / 8) * Math.PI * 2 + Math.random() * 0.3, sp = 2.6 + Math.random() * 1.8;
        addParticle({ kind: 'spark', x: P.x, y: P.y, vx: Math.cos(a) * sp, vy: Math.sin(a) * sp, life: 360, c });
      }
    }

    function onPointerUp() { P.down = false; }

    function onDblClick() {
      if (opts.ripple && P.has) addRipple(P.x, P.y, { max: 96, dur: 900, c: 'b', wavy: true, lw: 1.4 });
    }

    function onMouseOut(e) {
      if (!e.relatedTarget) { P.visible = false; P.down = false; }
    }

    function onScroll(e) {
      const el = (!e || e.target === document || e.target === window) ? (document.scrollingElement || html) : e.target;
      if (!el || el.nodeType !== 1) return;
      const top = el.scrollTop;
      const max = Math.max(1, el.scrollHeight - el.clientHeight);
      const prev = scrollMemo.has(el) ? scrollMemo.get(el) : top;
      scrollMemo.set(el, top);
      if (top !== prev) scrollDir = top < prev ? -1 : 1;
      scrollPct = clamp(top / max, 0, 1);
      scrollT = performance.now();
      hoverDirty = true;
    }

    const isMac = /Mac|iPhone|iPad/.test(navigator.platform || navigator.userAgent || '');
    const KEY_NAMES = {
      ' ': 'Space', ArrowUp: '↑', ArrowDown: '↓', ArrowLeft: '←', ArrowRight: '→', Escape: 'Esc',
      Enter: 'Enter', Backspace: 'Backspace', Tab: 'Tab', Delete: 'Del',
    };
    function describeKey(e) {
      const key = e.key;
      if (!key || key === 'Shift' || key === 'Control' || key === 'Alt' || key === 'Meta') return null;
      const mods = [];
      if (e.ctrlKey) mods.push(isMac ? '⌃' : 'Ctrl');
      if (e.altKey) mods.push(isMac ? '⌥' : 'Alt');
      if (e.shiftKey && (key.length > 1 || mods.length)) mods.push(isMac ? '⇧' : 'Shift');
      if (e.metaKey) mods.push(isMac ? '⌘' : 'Win');
      if (!mods.length && key.length === 1) return null; // plain typing stays private
      const name = KEY_NAMES[key] || (key.length === 1 ? key.toUpperCase() : key);
      return mods.concat(name).join(' + ');
    }

    function flip(key, name) { toggle(key); toast(name + ': ' + (opts[key] ? 'on' : 'off')); }

    function hotkey(e) {
      const k = e.key.toLowerCase();
      if (k === 't') {
        const names = Object.keys(THEMES);
        set({ theme: names[(names.indexOf(opts.theme) + 1) % names.length] });
        toast('theme: ' + THEMES[opts.theme].label);
      } else if (k === 'w') {
        set({ trail: TRAILS[(TRAILS.indexOf(opts.trail) + 1) % TRAILS.length] });
        toast('trail: ' + opts.trail);
      } else if (k === 'x') flip('crosshair', 'rulers');
      else if (k === 'h') flip('hud', 'readout');
      else if (k === 'i') flip('inspector', 'inspector');
      else if (k === 'k') flip('keystrokes', 'keystrokes');
      else if (e.key === '?') toast('T theme · W trail · X rulers · H readout · I inspector · K keys · hold Shift to measure', 3600);
    }

    function onKeyDown(e) {
      const editing = isEditable(document.activeElement);
      if (e.key === 'Shift' && !e.repeat && opts.measure && !editing && P.has && P.visible) measure = { x: P.x, y: P.y };
      if (opts.keystrokes && !e.repeat) { const combo = describeKey(e); if (combo) toast(combo, 900); }
      if (opts.easterEggs && e.key && e.key.length === 1 && !e.ctrlKey && !e.metaKey) {
        typed = (typed + e.key.toLowerCase()).slice(-12);
        if (/sudo$/.test(typed)) {
          typed = '';
          rootUntil = performance.now() + 8000;
          toast('# root mode for 8 seconds', 1600);
          emit('egg', 'sudo');
        } else if (/rm -rf$/.test(typed)) {
          typed = '';
          explode();
          toast("rm: cannot remove 'cursor': Operation not permitted", 2000);
          emit('egg', 'rm -rf');
        }
      }
      if (opts.hotkeys && !editing && !e.ctrlKey && !e.metaKey && !e.altKey && !e.repeat) hotkey(e);
    }

    function onKeyUp(e) { if (e.key === 'Shift') measure = null; }
    function onBlur() { measure = null; P.down = false; }

    function onCopy() {
      let n = 0;
      try { n = String(window.getSelection ? window.getSelection() : '').length; } catch (err) { n = 0; }
      const a = document.activeElement;
      if (!n && a) {
        try {
          if (typeof a.selectionStart === 'number') n = Math.abs((a.selectionEnd || 0) - (a.selectionStart || 0));
        } catch (err) { /* input types without selection */ }
      }
      if (n) toast('copied ' + n + ' char' + (n === 1 ? '' : 's'));
    }

    function onSelection() {
      const s = window.getSelection ? window.getSelection() : null;
      selLen = s && !s.isCollapsed ? String(s).length : 0;
    }

    function onReduceChange(e) { reduced = e.matches && !opts.force; }

    // ---------- public API ----------
    function set(patch) {
      const prevTheme = opts.theme, prevFont = opts.fontFamily, prevZ = opts.zIndex;
      applyOptions(patch);
      if (opts.theme !== prevTheme) computeTheme();
      if (opts.fontFamily !== prevFont || opts.zIndex !== prevZ) writeStyle();
      reduced = !!(reduceMQ && reduceMQ.matches) && !opts.force;
      if (!opts.magnetic) releaseMagnets();
      hoverDirty = true;
      hudHTML = '';
      emit('change', get());
      return api;
    }

    function toggle(key) {
      if (typeof DEFAULTS[key] === 'boolean') set({ [key]: !opts[key] });
      return api;
    }

    function destroy() {
      cancelAnimationFrame(raf);
      bound.forEach(([t, type, fn, o]) => t.removeEventListener(type, fn, o));
      bound.length = 0;
      releaseMagnets();
      if (layer.parentNode) layer.parentNode.removeChild(layer);
      if (style.parentNode) style.parentNode.removeChild(style);
      html.classList.remove('wc-on');
      api.active = false;
      info.active = false;
      if (window.__waveCursor === api) window.__waveCursor = null;
      emit('destroy');
    }

    function mount() {
      if (mounted) return;
      mounted = true;
      (document.head || html).appendChild(style);
      document.body.appendChild(layer);
      html.classList.add('wc-on');
      resize();
      last = performance.now();
      raf = requestAnimationFrame(frame);
    }

    writeStyle();
    computeTheme();

    const passive = { passive: true };
    listen(window, 'pointermove', onPointerMove, passive);
    listen(window, 'pointerdown', onPointerDown, passive);
    listen(window, 'pointerup', onPointerUp, passive);
    listen(window, 'pointercancel', onPointerUp, passive);
    listen(window, 'dblclick', onDblClick, passive);
    listen(document, 'mouseout', onMouseOut, passive);
    listen(document, 'scroll', onScroll, { passive: true, capture: true });
    listen(window, 'resize', resize, passive);
    listen(window, 'keydown', onKeyDown);
    listen(window, 'keyup', onKeyUp);
    listen(window, 'blur', onBlur);
    listen(document, 'copy', onCopy);
    listen(document, 'selectionchange', onSelection);
    if (reduceMQ && reduceMQ.addEventListener) listen(reduceMQ, 'change', onReduceChange);

    api = { active: true, version: VERSION, info, set, get, toggle, toast, on, off, destroy };
    info.active = true;
    window.__waveCursor = api;

    if (document.body) mount();
    else listen(document, 'DOMContentLoaded', mount);

    return api;
  }

  return { init, themes: THEMES, trails: TRAILS.slice(), defaults: DEFAULTS, version: VERSION };
}));
