/* The old battle's stage as numbers (GM5 step C4): old-game/scripts/battle-stage.js and battle-effects.js run in a page
   of stand-ins with a clock of their own, so nothing is drawn and nothing waits.
     places   where a side's figures stand, for every number from 1 to 50, in four sizes of the stage, with figures of
              other sizes among them: each one's box, feet, scale and depth
     beats    when a beat poses its actor, sends it to its foe, lets what it did be seen and is over, in milliseconds
              (at both paces, and with the animations skipped), and what then floats over whom
     delays   the pause before a fighter that isn't the player's acts */
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

const settle = async () => { for (let i = 0; i < 40; i++) await Promise.resolve(); };

/* A page with a stage of the given size; what happens on it is noted with its time. */
function page(old, { width, height, settings = {} }) {
  let now = 0, order = 0, timers = [], frames = [];
  const seen = [], byId = new Map();
  const note = (what, detail = {}) => seen.push({ at: Math.round(now * 1000) / 1000, what, ...detail });
  const later = (callback, ms = 0) => { timers.push({ at: now + Math.max(0, ms), order: order++, callback }); return order; };
  function element(owner = null) {
    const classes = new Set(), styles = {}, parts = new Map(), listeners = {};
    const node = {
      owner, children: [], dataset: {}, title: "", hidden: false, disabled: false, clientWidth: width, clientHeight: height, offsetWidth: 0, scrollHeight: 0, scrollTop: 0,
      styles, classes, attributes: {}, textContent: "", innerHTML: "",
      style: new Proxy({}, { get: (_, key) => key === "setProperty" ? (name, value) => { styles[name] = value; } : styles[key] ?? "", set: (_, key, value) => { styles[key] = value; return true; } }),
      classList: {
        add: (...names) => names.forEach(name => { classes.add(name); if (name.startsWith("anim-")) note("pose", { who: node.dataset.combatTarget, pose: name, ms: parseFloat(styles["--anim-ms"]) }); }),
        remove: (...names) => names.forEach(name => classes.delete(name)),
        toggle: (name, on) => { if (on ?? !classes.has(name)) classes.add(name); else classes.delete(name); },
        contains: name => classes.has(name),
      },
      get className() { return [...classes].join(" "); },
      set className(value) {
        classes.clear(); String(value).split(/\s+/).filter(Boolean).forEach(name => classes.add(name));
        if (node.id === "battle-banner" && classes.has("is-showing")) note("banner", { text: node.textContent, kind: [...classes].filter(name => !["battle-banner", "is-showing"].includes(name)).join(" ") });
      },
      setAttribute: (name, value) => { node.attributes[name] = value; },
      querySelector: selector => { if (!parts.has(selector)) parts.set(selector, element(node)); return parts.get(selector); },
      get parentElement() { return owner; },
      get firstElementChild() { return node.children[0]; },
      addEventListener: (name, callback) => { listeners[name] = callback; },
      appendChild(child) {
        node.children.push(child);
        if (child.classes.has("battle-float")) note("float", { text: child.textContent, kind: [...child.classes].find(name => name.startsWith("float-")).slice(6), left: parseFloat(child.styles.left), top: parseFloat(child.styles.top) });
        return child;
      },
      append: child => node.children.push(child), after() {}, remove() {}, contains: () => false,
      animate(steps, options) {
        const target = node.owner?.dataset.combatTarget;
        if (target) {
          const to = steps.map(step => /translate\((-?[\d.e-]+)px, (-?[\d.e-]+)px\)/.exec(step.transform || "")).find(match => match);
          note("moves", { who: target, ms: options.duration, ...(to ? { x: Number(to[1]), y: Number(to[2]) } : {}), hold: steps[1]?.offset ?? null });
        } else if (node.classes.has("fx")) note("flies", { ms: options.duration });
        return { finished: new Promise(done => later(done, options.duration + (options.delay || 0))) };
      },
    };
    return node;
  }
  const document = {
    getElementById: id => { if (!byId.has(id)) { byId.set(id, element()); byId.get(id).id = id; } return byId.get(id); },
    createElement: () => element(), querySelectorAll: () => [], createElementNS: () => element(), activeElement: null,
  };
  const state = { battleUi: "stage", battlePace: "fast", combatAnimations: true, battleSpeed: "normal", ...settings };
  const window = {
    matchMedia: () => ({ matches: false }), addEventListener() {},
    GameSettings: { state: () => state, enemyDelay: first => state.battlePace === "slow" ? (first ? 2400 : 1800) : 650 },
    Sprites: { forActor: look => ({ svg: "", rig: "humanoid", size: look.size, box: look.box, anchors: look.anchors }), portrait: () => "" },
  };
  const context = vm.createContext({
    window, document, console, queueMicrotask,
    setTimeout: later, clearTimeout() {}, requestAnimationFrame: callback => { frames.push(callback); return frames.length; }, cancelAnimationFrame() {}, CSS: { escape: text => text },
  });
  vm.runInContext("Math.random = () => 0.5", context);
  for (const file of ["scripts/battle-effects.js", "scripts/battle-stage.js"]) vm.runInContext(fs.readFileSync(path.join(old.folder, file), "utf8"), context, { filename: file });
  return {
    window, seen, stage: window.BattleStage,
    // The clock goes on until nothing waits any more, or the stage is idle.
    async run() {
      let idle = null;
      window.BattleStage.whenIdle(() => { idle = now; });
      await settle();
      while (idle === null && timers.length) {
        timers.sort((a, b) => a.at - b.at || a.order - b.order);
        const next = timers.shift();
        now = next.at;
        next.callback();
        await settle();
      }
      return Math.round(idle * 1000) / 1000;
    },
  };
}

// The old drawn human: its box about its feet, and what the numbers float over.
const HUMAN = { x: -31.5, y: -110.6, w: 91, h: 114.6 };
const human = (id, ally, size = 1, box = HUMAN) => ({
  id, name: id, label: id, ally, team: ally ? "player" : "enemy", alive: true, hp: 100, maxHp: 100, mana: 50, maxMana: 50, statuses: [], current: false, targeted: false, targetable: true,
  look: { size, box, anchors: { chest: [0, -70], top: [2, box.y + 6], hand: [20, -60] } },
});
const snap = actors => ({ active: true, actors, log: [], turnOrder: [], current: null });

const PLACES = [[1416, 532], [796, 340], [1416, 620], [700, 340]];
const BEATS = {
  turn: { type: "turn", detail: { actorId: "player", controlled: true } },
  "turn-friend": { type: "turn", detail: { actorId: "friend", controlled: true } },
  "turn-foe": { type: "turn", detail: { actorId: "foe" } },
  strike: { type: "strike", detail: { actorId: "player", targetId: "foe" }, impacts: [{ type: "hp", detail: { actorId: "foe", before: 100, after: 80 } }] },
  "strike-critical": { type: "strike", detail: { actorId: "foe", targetId: "player" }, impacts: [{ type: "hp", detail: { actorId: "player", before: 100, after: 60, critical: true } }] },
  "strike-missed": { type: "strike", detail: { actorId: "player", targetId: "far" }, impacts: [{ type: "miss", detail: { actorId: "far" } }] },
  "strike-off-hand": { type: "strike", detail: { actorId: "player", targetId: "foe", offHand: true }, impacts: [] },
  "strike-kills": { type: "strike", detail: { actorId: "player", targetId: "foe" }, impacts: [{ type: "hp", detail: { actorId: "foe", before: 100, after: 0 } }] },
  shot: { type: "strike", detail: { actorId: "player", targetId: "foe", ranged: true }, impacts: [{ type: "hp", detail: { actorId: "foe", before: 100, after: 80 } }] },
  "shot-far": { type: "strike", detail: { actorId: "far", targetId: "friend", ranged: true }, impacts: [] },
  potion: { type: "item", detail: { actorId: "player", potion: true }, impacts: [{ type: "hp", detail: { actorId: "player", before: 50, after: 80 } }, { type: "mana", detail: { actorId: "player", before: 10, after: 40 } }] },
  item: { type: "item", detail: { actorId: "player", targetId: "foe" }, impacts: [] },
  guard: { type: "stance", detail: { actorId: "player", stance: "Guard" } },
  evade: { type: "stance", detail: { actorId: "player", stance: "Evade" } },
  meditate: { type: "meditate", detail: { actorId: "player" }, impacts: [{ type: "mana", detail: { actorId: "player", before: 10, after: 40 } }, { type: "mana", detail: { actorId: "foe", before: 10, after: 40, visible: false } }] },
  skill: { type: "skill", detail: { actorId: "player" } },
  "run-fails": { type: "run", detail: { actorId: "player", success: false } },
  run: { type: "run", detail: { actorId: "player", success: true } },
  stunned: { impacts: [{ type: "stunned", detail: { actorId: "foe" } }] },
  risen: { impacts: [{ type: "status", detail: { actorId: "friend", label: "Risen", debuff: false } }] },
  victory: { type: "finish", detail: { result: "Victory!" } },
  defeat: { type: "finish", detail: { result: "Defeat." } },
  escaped: { type: "finish", detail: { result: "Escaped." } },
};

module.exports = {
  where: "node",
  sources: ["scripts/battle-stage.js", "scripts/battle-effects.js"],
  cases() {
    const list = [];
    for (const [width, height] of PLACES) for (let count = 1; count <= 50; count++) if (count <= 10 || width === 1416 && height === 532 || count % 10 === 0) list.push({ rule: "places", width, height, party: Array(Math.min(count, 8)).fill(1), enemies: Array(count).fill(1) });
    // Others in size, in no order: the enemies stand by it, the party by its own order.
    list.push({ rule: "places", width: 1416, height: 532, party: [1, 0.62, 1.2], enemies: [1.3, 0.7, 1, 1, 0.7] });
    list.push({ rule: "places", width: 796, height: 340, party: [1.4], enemies: [2.4, 0.5] });
    list.push({ rule: "places", width: 1416, height: 532, party: [1], enemies: [3.1, 1, 0.8, 1, 1.05, 0.62, 1, 1.3, 0.7] });
    for (const beat of Object.keys(BEATS)) for (const settings of [{}, { battlePace: "slow" }, { battleSpeed: "instant" }]) list.push({ rule: "beats", beats: [beat], settings });
    list.push({ rule: "beats", beats: ["turn-foe", "strike-critical", "stunned", "turn"], settings: {} });
    for (const settings of [{}, { battlePace: "slow" }, { combatAnimations: false }, { combatAnimations: false, battlePace: "slow" }, { battleSpeed: "instant" }]) for (const first of [true, false]) list.push({ rule: "delays", settings, first });
    return list;
  },
  async run(input, old) {
    if (input.rule === "delays") return page(old, { width: 1416, height: 532, settings: input.settings }).stage.enemyDelay(input.first);
    if (input.rule === "places") {
      const { stage } = page(old, input);
      stage.sync(snap([...input.party.map((size, index) => human("ally-" + index, true, size)), ...input.enemies.map((size, index) => human("enemy-" + index, false, size))]));
      const place = id => { const { el } = stage.api.sprites.get(id), of = name => Number.parseFloat(el.styles[name]); return ["left", "top", "width", "height", "--feet-x", "--feet-y", "--sprite-scale", "--depth"].map(of); };
      return { party: input.party.map((_, index) => place("ally-" + index)), enemies: input.enemies.map((_, index) => place("enemy-" + index)) };
    }
    const { stage, seen, run } = page(old, { width: 1416, height: 532, settings: input.settings });
    stage.sync(snap([human("player", true), human("friend", true), human("foe", false), human("far", false)]));
    for (const name of input.beats) {
      const beat = BEATS[name];
      if (beat.type) stage.event(beat.type, beat.detail);
      for (const { type, detail } of beat.impacts || []) stage.event(type, detail);
      await settle();
    }
    const idle = await run();
    return { idle, seen };
  },
};
