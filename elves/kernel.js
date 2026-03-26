/**
 * kernel.js — PlanT engine
 * plan98 ported to game context.
 * MVCES: Model, View, Controller, Event, Skin
 *
 * DOM removed. diffHTML removed.
 * Render target: C# SceneRenderer via __draw_* bridge calls.
 */

// ─── Console shim ────────────────────────────────────────────────────────────
const console = {
  log: (...args) => __console_log(args.map(String).join(' ')),
  warn: (...args) => __console_log('[warn] ' + args.map(String).join(' ')),
  error: (...args) => __console_log('[error] ' + args.map(String).join(' ')),
}

// ─── Draw API ────────────────────────────────────────────────────────────────
const Draw = {
  sprite: (id, x, y, w, h, r=1, g=1, b=1, a=1) =>
    __draw_sprite(id, x, y, w, h, r, g, b, a),

  rect: (id, x, y, w, h, r=1, g=1, b=1, a=1) =>
    __draw_rect(id, x, y, w, h, r, g, b, a),

  text: (id, x, y, content, r=1, g=1, b=1, a=1) =>
    __draw_text(id, x, y, content, r, g, b, a),
}

// ─── Input API ───────────────────────────────────────────────────────────────
const Input = {
  isKeyDown: (key) => __input_is_key_down(key),
  get mouseX() { return __input_mouse_x() },
  get mouseY() { return __input_mouse_y() },
  get mouseLeft() { return __input_mouse_left() },
}

// ─── Audio API (stubbed) ─────────────────────────────────────────────────────
const Audio = {
  load:   (name, path) => __audio_load(name, path),
  play:   (name) => __audio_play(name),
  stop:   (name) => __audio_stop(name),
  volume: (name, vol) => __audio_volume(name, vol),
}

// ─── Store ───────────────────────────────────────────────────────────────────
function createStore(initialState = {}) {
  let state = { ...initialState }

  return {
    get(elf) {
      return state[elf] || {}
    },
    set(elf, knowledge, merge = (s, p) => ({ ...s, ...p })) {
      state[elf] = merge(state[elf] || {}, knowledge)
    }
  }
}

const store = createStore()

// ─── Elf registry ────────────────────────────────────────────────────────────
const _elves = {}          // elf → { view, events }
const _updateFns = []      // called every frame with dt
const _drawFns = []        // called every draw frame

// ─── MVCES core ──────────────────────────────────────────────────────────────
function model(elf) {
  return store.get(elf)
}

function controller(elf, knowledge, merge) {
  store.set(elf, knowledge, merge)
}

function view(elf, compositor) {
  // compositor(state) → array of draw commands
  // registered to run every draw frame
  _drawFns.push(() => {
    const state = model(elf)
    const commands = compositor(state)
    if (!commands) return
    for (const cmd of commands) {
      if (!cmd) continue
      switch (cmd.type) {
        case 'rect':
          Draw.rect(cmd.id || elf, cmd.x, cmd.y, cmd.w, cmd.h,
            cmd.r, cmd.g, cmd.b, cmd.a ?? 1)
          break
        case 'sprite':
          Draw.sprite(cmd.id || elf, cmd.x, cmd.y, cmd.w, cmd.h,
            cmd.r ?? 1, cmd.g ?? 1, cmd.b ?? 1, cmd.a ?? 1)
          break
        case 'text':
          Draw.text(cmd.id || elf, cmd.x, cmd.y, cmd.content,
            cmd.r ?? 1, cmd.g ?? 1, cmd.b ?? 1, cmd.a ?? 1)
          break
      }
    }
  })
}

function event(elf, type, handler) {
  // Game event types: 'update', 'keydown', 'keyup', 'click'
  if (!_elves[elf]) _elves[elf] = { events: {} }
  if (!_elves[elf].events[type]) _elves[elf].events[type] = []
  _elves[elf].events[type].push(handler)

  if (type === 'update') {
    _updateFns.push((dt) => handler(dt, model(elf)))
  }
}

function skin(elf, descriptor) {
  // Skin in game context = default visual properties stored in state
  controller(elf, { __skin: descriptor })
}

// ─── Self factory ─────────────────────────────────────────────────────────────
function MVCES(elf, initialState = {}) {
  controller(elf, initialState)

  return {
    elf,

    // MVCES canonical
    m: () => model(elf),
    v: (compositor) => view(elf, compositor),
    c: (knowledge, merge) => controller(elf, knowledge, merge),
    e: (type, handler) => event(elf, type, handler),
    s: (descriptor) => skin(elf, descriptor),
  }
}

// ─── Game loop hooks (called from Game.cs) ───────────────────────────────────
function __plant_update(dt) {
  for (const fn of _updateFns) {
    try { fn(dt) } catch(e) { console.error('update error:', e.message) }
  }
}

function __plant_draw() {
  for (const fn of _drawFns) {
    try { fn() } catch(e) { console.error('draw error:', e.message) }
  }
}

console.log('kernel.js loaded — PlanT MVCES ready')
