// Captures the old battle's stage view in the states a player meets (GM5 step C1; Docs/Game/Combat.md, "How it works",
// "Step C1"). The game's files run unchanged; this script plays them: it makes a hero, starts a battle and presses the
// screen's own buttons. Three things are the script's, so that every run gives the same:
//   - the clock: setTimeout, requestAnimationFrame, Date.now and Element.animate run on a clock that only moves when a
//     state asks for it (Chromium gives a window off the screen one frame a second besides), so beats, waits, toasts and the enemies' pauses take their course in their order, however slow the machine;
//   - the draws: Math.random is a seeded generator (mulberry32) begun anew for each state, with draws a state can name;
//   - CSS animations and transitions are off (FREEZE below). Transforms stay: bars, plates and figures are built on them.
// Run by Tools/Scripts/make-battle-references.sh, which puts `BATTLE_STATES = ["name", …]` before it to take only some.
"use strict";

const FREEZE = "*, *::before, *::after { animation: none !important; transition: none !important; caret-color: transparent !important; }";
// Shown only by its animation; this is what it looks like from 18 % to 75 % of it.
const BANNER = ".battle-banner.is-showing { opacity: 1 !important; }";
// The 3D part, left out for the second picture of a state: the scenery, the seasons' drift, the figures with their shadow
// and rings, the effects. What stays lies over the stage's own flat colour (#8fb4c9): plates, statuses, the marker over
// the target, the log, the turn list, the banner. The page's parchment with its grain goes too, and a window stands on
// plain brown instead of the blurred page: other captures have both, and they would make the pictures four times as large.
const FLAT = ":root, html.dark-mode { --grain: none !important; } body { background: var(--paper) !important; } .modal-layer { background: #1a120c !important; backdrop-filter: none !important; } .battle-scenery, .battle-season-fx, .battle-actor-body, .battle-actor-shadow, .battle-fx .fx { visibility: hidden !important; } .battle-actor-shadow::after { visibility: hidden !important; }";
const BOXES = "*, *::before, *::after { transform: none !important; translate: none !important; rotate: none !important; scale: none !important; }";

/* ---------------- The clock and the draws ---------------- */
const real = { setTimeout: window.setTimeout.bind(window), clearTimeout: window.clearTimeout.bind(window), now: Date.now.bind(Date), animate: Element.prototype.animate, frame: window.requestAnimationFrame.bind(window) };
const clock = { now: 0, played: 0, start: Date.UTC(2026, 0, 1), timers: new Map(), next: 1e7 };
let seed = 0, named = [];
function takeOver() {
  channel.port1.onmessage = () => waiting.shift()();
  window.setTimeout = (run, ms = 0, ...args) => {
    const id = clock.next++;
    clock.timers.set(id, { id, at: clock.now + Math.max(0, Number(ms) || 0), run, args });
    return id;
  };
  window.clearTimeout = id => { if (!clock.timers.delete(id)) real.clearTimeout(id); };
  Date.now = () => clock.start + clock.now;
  Math.random = () => {
    if (named.length) return named.shift();
    seed = (seed + 0x6d2b79f5) | 0;
    let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
  window.requestAnimationFrame = run => window.setTimeout(() => run(clock.now), 16);
  Element.prototype.animate = function (...args) {
    const animation = real.animate.apply(this, args);
    animation.pause();
    const end = animation.effect.getComputedTiming().endTime;
    if (Number.isFinite(end)) window.setTimeout(() => { if (animation.playState !== "idle") animation.finish(); }, end);
    return animation;
  };
}
// The page's own asynchronous work between two timers: its promises.
// (Through a message channel: setTimeout waits at least 4 ms.)
const channel = new MessageChannel(), waiting = [];
const breathe = async () => { for (let i = 0; i < 2; i++) await new Promise(resolve => { waiting.push(resolve); channel.port2.postMessage(0); }); };
// Chromium has drawn the page (it tells the stage of its size then), and the page has answered.
async function drawn() {
  for (let i = 0; i < 2; i++) await new Promise(resolve => real.frame(resolve));
  await play(32);
}
const isEnemysPause = timer => timer.run.name === "enemyAction";
// Plays the timers in their order up to `ms` from now; an enemy's next action waits until `enemyActs` lets it.
async function play(ms) {
  const end = clock.now + ms;
  await breathe();
  for (;;) {
    const due = [...clock.timers.values()].filter(timer => timer.at <= end && !isEnemysPause(timer)).sort((a, b) => a.at - b.at || a.id - b.id)[0];
    if (!due) break;
    clock.timers.delete(due.id);
    clock.now = Math.max(clock.now, due.at);
    clock.played++;
    due.run(...due.args);
    await breathe();
  }
  clock.now = end;
}
// Until every beat has played and its numbers and poses are gone; the log's lines stay for their nine seconds.
async function rest() {
  await breathe();
  for (let i = 0; i < 4000; i++) {
    const next = Math.min(...[...clock.timers.values()].filter(timer => !isEnemysPause(timer)).map(timer => timer.at)) - clock.now;
    if (!BattleStage.busy() && !document.querySelector(".battle-float, .battle-banner.is-showing, .fx") && next >= 2600) return;
    if (next === Infinity) break;
    await play(Math.max(0, next));
  }
  throw new Error("the stage doesn't come to rest");
}
async function enemyActs() {
  const pause = [...clock.timers.values()].find(isEnemysPause);
  if (!pause) throw new Error("no enemy is about to act");
  clock.timers.delete(pause.id);
  clock.now = Math.max(clock.now, pause.at);
  pause.run();
  await breathe();
}

/* ---------------- What a player does ---------------- */
const must = selector => { const found = document.querySelector(selector); if (!found) throw new Error("not on the screen: " + selector); return found; };
// The pointer comes over a thing (the window has no focus of its own, so the page hears of it from here).
const point = target => target.dispatchEvent(new PointerEvent("pointerover", { bubbles: true, pointerType: "mouse" }));
// A press with the pointer: the button takes the focus without the keyboard's ring.
function press(selector) {
  const button = typeof selector === "string" ? must(selector) : selector;
  if (button.disabled || button.closest("[hidden]")) throw new Error("can't be pressed: " + (selector.outerHTML || selector));
  point(button);
  button.focus({ preventScroll: true, focusVisible: false });
  button.click();
}
const battle = () => Combat.serialize();
const acting = () => battle()?.current;
const foe = n => `#battle-field [data-combat-target="enemy-${n}"]`;
const act = name => press(`#combat-actions [data-action="${name}"]`);
const says = (selector, text) => { const shown = must(selector).textContent; if (!shown.includes(text)) throw new Error(`${selector} says "${shown}", not "${text}"`); };
// Turns pass (own ones ended, enemies acting) until it is `id`'s.
async function until(id) {
  for (let i = 0; i < 60; i++) {
    await rest();
    if (!Combat.active()) throw new Error("the battle ended: " + battle()?.result);
    if (acting() === id) return;
    if (must("#combat-actions [data-action=end]").disabled) await enemyActs(); else act("end");
  }
  throw new Error("never " + id + "'s turn");
}

/* ---------------- Who fights ---------------- */
const forged = (type, level, source = "shop") => ForgeRules.encode(ForgeRules.WEAPONS[type] ? ForgeRules.generate({ type, level, source, random: () => 0.5 }) : ForgeRules.generateArmor({ type, level, source, random: () => 0.5 }));
const masterwork = (key, level) => ForgeRules.encode(ForgeRules.generateMasterwork({ key, level, random: () => 0.5 }));
const STATS = { strength: 60, vitality: 84, mind: 52, dexterity: 48, intelligence: 50, wisdom: 40, speed: 40, luck: 26 };
function hero(more = {}) {
  const sword = forged("longsword", 30), plate = forged("full-plate", 30);
  return { ...defaultCharacter(), name: "Ser Alrik", raceId: "human", appearance: { gender: "male", variant: 0 }, level: 30, editingEnabled: false, stats: { ...STATS },
    inventory: [sword, plate, ...(more.pack || [])], equipment: { ...defaultEquipment, primaryHand: sword, armor: plate }, currentHp: 9999, currentMana: 9999, ...more };
}
function companion(id, name, gender, raceId, gear, more = {}) {
  const worn = Object.values(gear);
  return { id, name, gender, character: { ...defaultCharacter(), raceId, level: 28, stats: { ...STATS, ...(more.stats || {}) }, inventory: worn, equipment: { ...defaultEquipment, ...gear }, currentHp: 9999, currentMana: 9999, ...more, companions: [] } };
}
const party = () => [
  companion("companion-mira", "Mira Fenwick", "female", "elf", { primaryHand: forged("staff", 28) }, { stats: { strength: 24, intelligence: 78, mind: 80, speed: 36 }, knownSpells: ["lesser-heal-holy-support", "ice-bolt-ice-damage"] }),
  companion("companion-torvald", "Torvald", "male", "dwarf", { primaryHand: forged("battleaxe", 28), armor: forged("full-plate", 28) }, { stats: { strength: 82, vitality: 96, speed: 24 } }),
];
// Begins anew: the last state's battle and what it still had to play are over, the settings are a new player's.
async function enter(character, at = 1) {
  document.activeElement?.blur();
  if (must("#battle-log").classList.contains("is-pinned")) must("#battle-log-pin").click();
  must("#battle-log").dispatchEvent(new PointerEvent("pointerleave"));
  applyCharacter(normalizeCharacter(character));
  await play(60000);
  GameSettings.setBattleSpeed("normal");
  must("#combat-action-status").textContent = "";
  must(".combat-rules").open = false;
  seed = at; named = [];
}
async function fight(character, enemies, { note = "", at = 1, sparkling = [], objective = null } = {}) {
  await enter(character, at);
  if (!await Combat.startEncounter(enemies, note, objective, sparkling)) throw new Error("the battle didn't start");
  await drawn();
  await rest();
}


/* ---------------- The states ---------------- */
const VIPER = "consumable-viper-flask", CORROSIVE = "consumable-corrosive-flask", BLINDING = "consumable-blinding-powder", TOXIN = "consumable-paralytic-toxin";
const HEALTH = "consumable-potion-of-greater-health", MANA = "consumable-potion-of-greater-mana", BARKSKIN = "consumable-barkskin-tonic", HASTE = "consumable-draught-of-haste", TRAP = "consumable-spring-trap";
const SPELLS = ["spell-bolt-basic-damage", "ice-bolt-ice-damage", "lesser-heal-holy-support", "tailwind-wind-support", "arcane-lance-basic-damage", "chain-lightning-lightning-damage", "summon-call-of-the-dead-death-summon", "summon-water-spirit-water-summon"];
const SKILLED = { hunter: 7, bulwark: 7, warrior: 5, "ki-warrior": 5, aeromancer: 3, diviner: 4 };
const SELF = '#battle-field [data-combat-target="player"]';
const openPicker = kind => press(`#combat-${kind}-button`);
const pick = id => press(`#combat-ability-list [data-combat-ability="${id}"]`);
const use = async (id, target = null) => { if (target) press(target); openPicker("item"); pick(id); await rest(); };
const skill = async (key, target = null) => { if (target) press(target); press(`#combat-skills [data-skill="${key}"]`); await rest(); };
async function untilOver() {
  for (let i = 0; i < 400 && Combat.active(); i++) {
    await rest();
    if (!Combat.active()) break;
    if (must("#combat-actions [data-action=end]").disabled) await enemyActs(); else act("end");
  }
  await rest();
}
async function slay() {
  for (let i = 0; i < 200 && Combat.active(); i++) {
    await rest();
    if (!Combat.active()) break;
    if (must("#combat-actions [data-action=end]").disabled) { await enemyActs(); continue; }
    if (!must("#combat-actions [data-action=attack]").disabled) act("attack"); else act("end");
  }
  await rest();
}
// The party's hero strikes once a turn, whoever still stands.
async function rounds(count) {
  for (let i = 0; i < count; i++) {
    if (must("#combat-actions [data-action=attack]").disabled) press("#battle-field .battle-actor.team-enemy:not(.is-fallen)");
    act("attack"); await rest(); act("end"); await until("player");
  }
}
const twoBandits = { note: "Two bandits step out of the reeds." };
async function company(more = {}, enemies = ["Bandit Captain", "Highway Bandit Archer", "Highway Bandit", "Highway Bandit"], how = {}) {
  await fight(hero({ companions: party(), ...more }), enemies, { note: "A captain and three bandits block the road.", ...how });
  await until("player");
}
const STATES = {
  "turn": async () => { await fight(hero(), ["Bandit", "Bandit Archer"], twoBandits); await until("player"); },
  "turn-dark": async () => { await fight(hero({ darkMode: true }), ["Bandit", "Bandit Archer"], twoBandits); await until("player"); },
  "small-window": [async () => { await fight(hero(), ["Bandit", "Bandit Archer"], twoBandits); await until("player"); }, { width: 820, height: 600 }],
  "party": [async () => { await company({ classLevels: SKILLED, knownSpells: SPELLS }); }, { height: 1200 }],
  "low-ap": [async () => {
    await company({ classLevels: SKILLED, knownSpells: SPELLS });
    await skill("warrior:battle-cry"); act("guard"); await rest(); act("evade"); await rest();
  }, { height: 1200 }],
  "refused": [async () => {
    await company({ classLevels: { "mirror-mage": 4 } });
    press('#combat-skills [data-skill="mirror-mage:spell-mirror"]'); await rest();
    says("#combat-action-status", "This action is unavailable.");
  }, { height: 1200 }],
  "forbidden": async () => { await fight(hero({ classLevels: { barbarian: 7 } }), ["Bandit", "Bandit Archer"], twoBandits); await until("player"); await skill("barbarian:rage"); },
  "skill-tooltip": [async () => { await company({ classLevels: SKILLED, knownSpells: SPELLS }); const wrap = must('#combat-skills [data-skill="hunter:hunters-mark"]').parentElement; point(wrap); wrap.focus({ preventScroll: true, focusVisible: false }); }, { height: 1200 }],
  "target": async () => { await fight(hero(), ["Goblin Warrior", "Goblin Archer", "Goblin"], { note: "Goblins, and one of them glitters.", sparkling: [1] }); await until("player"); press(foe(2)); await rest(); },
  "target-ally": [async () => { await company({ classLevels: SKILLED, knownSpells: SPELLS }); press('#battle-field [data-combat-target="companion-mira"]'); await rest(); }, { height: 1200 }],
  "spells": async () => { await company({ knownSpells: SPELLS, currentMana: 30 }); openPicker("spell"); await rest(); },
  "spells-end": async () => { await STATES.spells(); const list = must("#combat-ability-list"); list.scrollTop = list.scrollHeight; },
  "spells-empty": async () => { await company(); openPicker("spell"); await rest(); },
  "items": async () => { await company({ pack: [HEALTH, HEALTH, HEALTH, MANA, BARKSKIN, VIPER, VIPER, TRAP, TRAP] }); await use(TRAP); openPicker("item"); await rest(); },
  "items-empty": async () => { await company(); openPicker("item"); await rest(); },
  "companion-turn": async () => { await company(); await until("companion-mira"); },
  "enemy-turn": async () => { await company(); for (let i = 0; i < 20 && !String(acting()).startsWith("enemy"); i++) { act("end"); await rest(); } },
  "reaction": async () => {
    const wand = masterwork("hellish-rebuke", 30);
    await fight(hero({ pack: [wand], equipment: { ...defaultEquipment, primaryHand: wand, armor: forged("full-plate", 30) }, inventory: [wand, forged("full-plate", 30)] }), ["Bandit Captain", "Highway Bandit"], { note: "A captain and a bandit block the road." });
    for (let i = 0; i < 60 && must("#combat-reaction-modal").hidden; i++) { if (must("#combat-actions [data-action=end]").disabled) await enemyActs(); else act("end"); await rest(); }
  },
  "statuses": async () => {
    await company({ classLevels: { hunter: 7 }, pack: [VIPER, CORROSIVE, BLINDING, TOXIN, BARKSKIN, HASTE, TRAP] });
    await skill("hunter:hunters-mark", foe(1));
    await use(VIPER, foe(1)); await use(CORROSIVE); await use(BLINDING); await use(TRAP);
    act("end"); await until("player"); await use(BARKSKIN, SELF); act("guard"); await rest(); named = [0, 0]; await use(TOXIN, foe(3)); named = [];
  },
  "boss": async () => { await fight(hero({ level: 40, companions: party() }), ["Juila the Grand Forest Matriarch"], { note: "The oldest tree in the wood opens its eyes." }); press("#boss-intro-skip"); await until("player"); },
  "field": async () => {
    await company({ companions: [...party(), companion("companion-ysolde", "Ysolde the Unforgiving", "female", "human", { primaryHand: forged("longbow", 28) })], knownSpells: SPELLS },
      ["Bandit Captain", "Highway Bandit", "Highway Bandit Archer", "Hill Troll", "Highland Wolf", "Harpy Skirmisher", "Earth Spirit", "Young Treant"]);
    openPicker("spell"); pick("summon-water-spirit-water-summon"); await rest();
  },
  "fallen": async () => {
    await company({ companions: party().map((member, i) => i ? member : { ...member, character: { ...member.character, currentHp: 1 } }) }, ["Goblin", "Bandit Captain", "Highway Bandit Archer"]);
    named = [0]; act("attack"); named = []; await rest();
    for (let i = 0; i < 12 && !(acting() === "player" && document.querySelectorAll(".battle-actor.is-fallen").length > 1); i++) { act("end"); await until("player"); }
    if (document.querySelectorAll(".battle-actor.is-fallen").length < 2) throw new Error("not two have fallen");
  },
  "crowd": async () => { await fight(hero({ level: 60 }), Array(50).fill("Goblin"), { note: "The whole warren comes out." }); await until("player"); },
  "log-open": async () => { await company({}, ["Bandit Captain", "Bandit"], { note: "A captain and a bandit block the road." }); await rounds(3); must("#battle-log").dispatchEvent(new PointerEvent("pointerenter")); await rest(); },
  "log-pinned": async () => { await company({}, ["Bandit Captain", "Bandit"], { note: "A captain and a bandit block the road." }); await rounds(3); press("#battle-log-pin"); await rest(); },
  "toasts": async () => { await company({ companions: [] }); act("attack"); await rest(); act("end"); await rest(); for (let i = 0; i < 2 && acting() !== "player"; i++) { await enemyActs(); await rest(); } },
  "banner": async () => { await fight(hero(), ["Bandit", "Bandit Archer"], twoBandits); await until("player"); act("end"); for (let i = 0; i < 400 && !document.querySelector(".battle-banner.is-showing"); i++) { if (!BattleStage.busy() && acting() !== "player") await enemyActs(); await play(20); } },
  "numbers": async () => {
    await company({ pack: [HEALTH], currentHp: 60 });
    press(SELF); openPicker("item"); pick(HEALTH); press(foe(2)); named = [0, 0]; act("attack"); named = [];
    for (let i = 0; i < 400 && document.querySelectorAll(".battle-float").length < 2; i++) await play(20);
  },
  "fast": async () => { await fight(hero(), ["Bandit", "Bandit Archer"], twoBandits); await until("player"); press("#battle-speed"); await rest(); },
  "rules": [async () => { await fight(hero(), ["Bandit", "Bandit Archer"], twoBandits); await until("player"); must(".combat-rules").open = true; }, { height: 1400 }],
  "victory": async () => { await fight(hero({ level: 24, stats: { ...STATS, strength: 90, speed: 60 } }), ["Dire Wolf", "Highway Bandit", "Highway Bandit", "Goblin Boss"], { note: "They wanted your purse." }); await slay(); },
  "victory-empty": async () => { await fight(hero({ stats: { ...STATS, strength: 90, speed: 60 } }), ["Juvenile Bear"], { note: "A bear cub, and no mother." }); await slay(); },
  "defeat": async () => { await fight(hero({ level: 6, stats: { ...STATS, vitality: 8, strength: 10, mind: 8 }, companions: party().slice(0, 1).map(c => ({ ...c, character: { ...c.character, stats: { ...STATS, vitality: 6, strength: 8, mind: 8 } } })) }), ["Mountain Wyrm", "Elder Troll"], { note: "You should not have come here." }); await untilOver(); },
  "escaped": async () => { await company(); named = Array(8).fill(0); act("run"); named = []; await rest(); if (Combat.active()) throw new Error("not escaped"); },
  "setup": async () => {
    await enter(hero({ editingEnabled: true })); press("#combat-open-button");
    for (let i = 0; i < 400 && must("#combat-start").disabled; i++) { await play(50); await new Promise(resolve => real.setTimeout(resolve, 50)); }
  },
  "setup-fallen": async () => {
    await enter(hero({ editingEnabled: true, currentHp: 0 })); press("#combat-open-button");
    for (let i = 0; i < 400 && must("#combat-setup-status").textContent.startsWith("Loading"); i++) { await play(50); await new Promise(resolve => real.setTimeout(resolve, 50)); }
  },
  "paused": async () => { await company(); press("#combat-sheet-button"); await rest(); },
  "weather": async () => { await company({ level: 90, stats: { ...STATS, mind: 240, wisdom: 120, intelligence: 150 }, knownSpells: ["control-weather-wind-support"] }); openPicker("spell"); pick("control-weather-wind-support"); await rest(); },
  "lament": async () => { const wand = masterwork("lament", 30), plate = forged("full-plate", 30); await company({ inventory: [wand, plate], equipment: { ...defaultEquipment, primaryHand: wand, armor: plate }, knownSpells: SPELLS }); openPicker("spell"); await rest(); },
  "lament-target": [async () => { await STATES.lament(); press('[data-combat-lament="ice-bolt-ice-damage"]'); await rest(); }, { height: 1200 }],
};

/* ---------------- Taking one ---------------- */
const q = v => Math.round(v * 64) / 64;
const sheetOf = (id, css) => { const style = document.createElement("style"); style.id = id; style.textContent = css; return style; };
const inSvg = el => el.closest("svg") && el.tagName.toLowerCase() !== "svg";
const elementsOf = () => [document.documentElement, document.body, ...document.body.querySelectorAll("*")];
function boxesOf(all) {
  return all.map(e => {
    if (inSvg(e)) return null;
    const r = e.getBoundingClientRect();
    const row = [e.tagName.toLowerCase(), q(r.x), q(r.y), q(r.width), q(r.height)];
    if (e.scrollTop || e.scrollLeft) row.push(e.scrollLeft, e.scrollTop);
    return row;
  });
}
// Takes out everything the page doesn't show (display: none: the sheet, the closed windows, the classic view) and gives
// back a function that puts it in again. What is left must lie exactly where it lay.
function prune() {
  const before = elementsOf(), were = new Map(before.map((e, i) => [e, i])), boxes = boxesOf(before);
  const taken = [];
  const visit = parent => {
    for (const child of [...parent.children]) {
      if (getComputedStyle(child).display === "none") {
        const mark = document.createComment("");
        child.replaceWith(mark);
        taken.push([mark, child]);
      } else if (child.tagName.toLowerCase() !== "svg") visit(child);
    }
  };
  visit(document.body);
  const marks = taken.map(([mark, child]) => [mark, child, mark.parentNode, mark.nextSibling]);
  for (const [mark] of marks) mark.remove();
  // (The drawings' insides too: the port has renders in their place.)
  const drawings = [...document.body.querySelectorAll("svg")].map(svg => [svg, [...svg.childNodes]]);
  for (const [svg] of drawings) svg.replaceChildren();
  const left = elementsOf();
  boxesOf(left).forEach((row, i) => { const was = boxes[were.get(left[i])]; if (JSON.stringify(row) !== JSON.stringify(was)) throw new Error(`without what is hidden, ${left[i].tagName}.${left[i].className} moved from ${was} to ${row}`); });
  return () => { for (const [svg, inside] of drawings) svg.replaceChildren(...inside); for (const [, child, parent, next] of marks.reverse()) parent.insertBefore(child, next && next.parentNode === parent ? next : null); };
}
// The page's picture into a file, the window as large as the state wants it (the client waits for frames by the page's own
// requestAnimationFrame: the real one, meanwhile).
async function shoot(file, state) {
  const held = window.requestAnimationFrame;
  window.requestAnimationFrame = real.frame;
  await window.statFickDesktop.captureTestScreen(file, state.width, state.height);
  window.requestAnimationFrame = held;
}
async function take(name, state) {
  await drawn();
  for (const el of document.querySelectorAll("input")) {
    if (el.type === "checkbox" || el.type === "radio") el.toggleAttribute("checked", el.checked);
    else if (el.type !== "file") el.setAttribute("value", el.value);
  }
  for (const el of document.querySelectorAll("option")) el.toggleAttribute("selected", el.selected);
  document.body.normalize();
  if (window.BATTLE_WHOLE) await shoot("battle-" + name, state);
  const putBack = prune();
  const flat = sheetOf("statventure-flat", FLAT);
  document.head.append(flat);
  await breathe();
  await shoot("battle-" + name + "-flat", state);
  flat.remove();
  const all = elementsOf(), index = new Map(all.map((e, i) => [e, i]));
  const shown = boxesOf(all);
  // What the pointer hits on a 10 px grid (from 5, 5): the element's index, -1 for nothing.
  const hits = [];
  for (let y = 5; y < innerHeight; y += 10)
    for (let x = 5; x < innerWidth; x += 10) {
      let hit = document.elementFromPoint(x, y);
      if (hit && inSvg(hit)) hit = hit.closest("svg");
      hits.push(hit ? (index.has(hit) ? index.get(hit) : -2) : -1);
    }
  const boxes = sheetOf("statventure-boxes", BOXES);
  document.head.append(boxes);
  const elements = boxesOf(all);
  const texts = [];
  const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
  for (let node = walker.nextNode(); node; node = walker.nextNode()) {
    if (node.parentElement && node.parentElement.closest("svg, script, style")) { texts.push(null); continue; }
    if (node.data.length === 0) continue;
    const range = document.createRange();
    range.selectNodeContents(node);
    const rects = [...range.getClientRects()].map(r => [q(r.x), q(r.y), q(r.width), q(r.height)]);
    // Texts that lie side by side since what was between them was taken out: one, when the markup is read.
    let before = node.previousSibling;
    while (before?.nodeType === Node.TEXT_NODE && before.data.length === 0) before = before.previousSibling;
    if (before?.nodeType === Node.TEXT_NODE) { const text = texts.at(-1); text[0] += node.data; text.push(...rects); }
    else texts.push([node.data, ...rects]);
  }
  for (const text of texts) if (text) text[0] = text[0].slice(0, 24);
  boxes.remove();
  const moved = {};
  shown.forEach((row, i) => { if (row && JSON.stringify(row) !== JSON.stringify(elements[i])) moved[i] = row.slice(1, 5); });
  const images = {};
  for (const img of document.querySelectorAll("img")) if (img.naturalWidth) images[img.getAttribute("src")] = [img.naturalWidth, img.naturalHeight];
  const attrs = el => Object.fromEntries([...el.attributes].map(a => [a.name, a.value]));
  // The viewport unrounded (CSS px): a frame's size in whole device pixels over the device scale.
  const probe = document.createElement("div");
  probe.style.cssText = "position:fixed;left:0;top:0;width:100vw;height:100vh;visibility:hidden;pointer-events:none";
  document.documentElement.append(probe);
  const box = probe.getBoundingClientRect(), viewport = [box.width, box.height];
  probe.remove();
  const focused = document.activeElement;
  // (The dark theme's state leaves an empty class behind: the others would depend on what ran before.)
  if (!document.documentElement.className) document.documentElement.removeAttribute("class");
  const result = { name, width: innerWidth, height: innerHeight, viewport, html: attrs(document.documentElement), body: attrs(document.body), markup: document.body.innerHTML, styles: [],
    focus: index.has(focused) && focused !== document.body ? [index.get(focused), focused.matches(":focus-visible")] : null, images, elements, moved, texts, hits, reducedMotion: matchMedia("(prefers-reduced-motion: reduce)").matches };
  putBack();
  return result;
}

// A state that waits for something that never comes fails by itself, and says what the page was doing.
const inTime = work => Promise.race([work, new Promise((_, fail) => real.setTimeout(() => fail(new Error("stuck: " + JSON.stringify({
  now: clock.now, played: clock.played, pending: [...clock.timers.values()].map(timer => [timer.at, String(timer.run).slice(0, 90)]).slice(0, 12), busy: BattleStage.busy(), current: battle()?.current, result: battle()?.result,
  log: battle()?.log.slice(-3) }))), 150000))]);

async function battleCapture() {
  try {
    await waitForSourceFiles();
    takeOver();
    document.head.append(sheetOf("statventure-freeze", FREEZE + BANNER));
    const wanted = window.BATTLE_STATES?.length ? window.BATTLE_STATES : Object.keys(STATES);
    const states = [], failed = [];
    for (const name of wanted) {
      if (!STATES[name]) throw new Error("no such state: " + name);
      const [run, size = {}] = [STATES[name]].flat();
      const state = { width: 1440, height: 950, ...size };
      try {
        if (innerWidth !== state.width || innerHeight !== state.height) await shoot("size", state);
        await inTime(run());
        states.push(await take(name, state));
      } catch (error) { failed.push(name + ": " + (error.stack || error)); }
    }
    throw new Error("OUT" + JSON.stringify({ userAgent: navigator.userAgent, devicePixelRatio, freeze: FREEZE + BANNER, flat: FLAT, failed, states }));
  } catch (error) {
    if (String(error.message).startsWith("OUT")) throw error;
    throw new Error((error.stack || String(error)).slice(0, 3000));
  }
}
