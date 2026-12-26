// What the captures of the old game's windows share (GM6 step B1, GM7 step C1): the draws, the questions and the anvils, what
// a player does, who they are, and taking a state: its picture, its markup, its boxes, its texts. The states are in
// town-capture.js and magic-capture.js; Tools/Scripts/capture-windows.sh puts this file and `CAPTURE = { name, states, whole }`
// before one of them: the captures' name, the states wanted (none: all), and whether the pictures as a player sees them are
// taken too. The game's files run unchanged. What is the script's, so that every run gives the same:
//   - the draws: Math.random is a seeded generator (mulberry32) begun anew for each state, which fills the shelves;
//   - the clock: 10:00 on day 1 (Tools/GameReference stops the world's clock);
//   - a question of the game's (window.confirm, a window of the system's, on no picture) is written down and answered;
//   - an anvil listens only in the state that opened it: in the old game every anvil opened since the start works in every
//     other's tab (fault T 3), so a state would show what ran before it;
//   - CSS animations and transitions are off (FREEZE below).
"use strict";

const FREEZE = "*, *::before, *::after { animation: none !important; transition: none !important; caret-color: transparent !important; }";
// For the second picture of a state, without what the port makes new: the room (its own dark ground stays), and with the
// drawings taken out of the page (`prune`) the anvil, the cauldron and the goods. The parchment's grain goes too, and the
// window stands on plain brown instead of the blurred page: other captures have both.
const FLAT = ":root, html.dark-mode { --grain: none !important; } .modal-layer { background: #1a120c !important; backdrop-filter: none !important; }";
// Drawings that are the picture's subject and stay in it (in the markup they are empty like all others): the rune circle with
// the signs on its slots, the small marks for slots, and the Tier 10 scenes.
const PICTURED = ".rune-circle-art, .rune-slot svg, .magic-tower-glyphs svg, .tower-popup svg, .tier10-cinematic svg";
const BOXES = "*, *::before, *::after { transform: none !important; translate: none !important; rotate: none !important; scale: none !important; }";

/* ---------------- The draws, the questions, the anvils ---------------- */
const mulberry32 = seed => () => {
  seed = (seed + 0x6d2b79f5) | 0;
  let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
  t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
};
let asked = [];
// Each kind of anvil is made once and its clicks are bound for good: they are kept here, to be bound only while a state uses it.
const anvils = new Map();
const bind = (kind, how) => { for (const [element, type, run] of anvils.get(kind) || []) element[how + "EventListener"](type, run); };
function takeOver() {
  window.confirm = question => { asked.push(question); return true; };
  const create = Reforge.create;
  Reforge.create = options => {
    const bound = [], elements = [options.list, options.stage];
    for (const element of elements) element.addEventListener = (type, run) => { bound.push([element, type, run]); EventTarget.prototype.addEventListener.call(element, type, run); };
    try { return create(options); } finally { for (const element of elements) delete element.addEventListener; anvils.set(options.anvil, bound); }
  };
}

/* ---------------- What a player does ---------------- */
const must = selector => { const found = document.querySelector(selector); if (!found) throw new Error("not on the screen: " + selector); return found; };
// A press with the pointer: the button takes the focus without the keyboard's ring.
function press(selector) {
  const button = must(selector);
  if (button.disabled || button.closest("[hidden]")) throw new Error("can't be pressed: " + selector);
  button.focus({ preventScroll: true, focusVisible: false });
  button.click();
}
// The pointer comes over a row (the window has no pointer of its own, so the page hears of it from here).
const point = selector => must(selector).dispatchEvent(new MouseEvent("mouseover", { bubbles: true }));
const says = (selector, text) => { const shown = must(selector).textContent; if (!shown.includes(text)) throw new Error(`${selector} says "${shown}", not "${text}"`); };
const asks = text => { if (!asked.some(question => question.includes(text))) throw new Error(`asked ${JSON.stringify(asked)}, not "${text}"`); };
const off = selector => { if (!must(selector).disabled) throw new Error("can be pressed: " + selector); };
const toEnd = selector => { const list = must(selector); list.scrollTop = list.scrollHeight; if (!list.scrollTop) throw new Error("doesn't scroll: " + selector); };
const rowsOf = list => document.querySelectorAll(list + " .shop-row");
const count = (list, rows) => { if (rowsOf(list).length !== rows) throw new Error(`${list} has ${rowsOf(list).length} rows, not ${rows}`); };

// The anvil's free slot is clicked and a piece from its list laid on it.
function lay(id, owner = "player") { press("[data-reforge-slot]"); press(`[data-reforge-piece="${owner}|${id}"]`); }
const part = index => press(`[data-reforge-part="${index}"]`);
// A part in the anvil's list, named as it reads: "Lumium", "Elven".
function choose(material, maker) {
  const row = [...document.querySelectorAll(".reforge-option")].find(option => option.querySelector("strong").textContent === material && option.querySelector("small").textContent.includes(maker));
  if (!row) throw new Error(`no ${material} by ${maker} on offer`);
  press(`[data-reforge-choose="${row.dataset.reforgeOption}"]`);
}
async function until(done, what) {
  for (let i = 0; i < 100; i++) { if (done()) return; await new Promise(resolve => setTimeout(resolve, 50)); }
  throw new Error("never " + what);
}

/* ---------------- Who they are, and what they have ---------------- */
// A forged piece with every draw from its own seed.
const forged = (type, seed, level = 30) => ForgeRules.encode(ForgeRules[ForgeRules.WEAPONS[type] ? "generate" : "generateArmor"]({ type, level, source: "shop", random: mulberry32(seed) }));
const some = (count, id) => Array(count).fill(id);
const goods = name => "consumable-" + name, herb = name => "ingredient-" + name, artifact = name => `artifact-${name}-artifact`;
const STATS = { strength: 60, vitality: 84, mind: 52, dexterity: 48, intelligence: 50, wisdom: 40, speed: 40, luck: 26 };
const place = (regionId, id) => { const { x, y } = [...WorldRules.settlementsForRegion(regionId), ...WorldRules.getRegion(regionId).sites || []].find(spot => spot.id === id); return { regionId, position: { x, y } }; };
const ALDERKEEP = ["alder-vale", "alderkeep"], MILLHAVEN = ["alder-vale", "millhaven"], RAVENWATCH = ["duskpine-forest", "ravenwatch"];

/** A hero in a settlement or at a site; `pack` beside what they wear, `purse` in silver, gold, platinum, `recipes` beyond the first two. */
function hero({ at = ALDERKEEP, pack = [], purse = [75, 40, 1], worn = {}, recipes = [], favorites = [], ...more } = {}) {
  const equipment = { ...defaultEquipment, primaryHand: forged("longsword", 11), armor: forged("full-plate", 11), ...worn };
  const [silver, gold, platinum] = purse, character = defaultCharacter();
  return { ...character, name: "Ser Alrik", raceId: "human", appearance: { gender: "male", variant: 0 }, level: 30, editingEnabled: false, stats: { ...STATS }, currentHp: 9999, currentMana: 9999,
    worldState: { ...character.worldState, ...place(...at), minutes: 600 }, inventory: [...Object.values(equipment).filter(Boolean), ...pack], equipment, currencies: { silver, gold, platinum }, favoriteItems: favorites,
    alchemy: { known: recipes, brewed: 0, foraged: 0 }, ...more };
}
const companion = (id, name, gender, raceId, gear) => ({ id, name, gender, character: { ...defaultCharacter(), raceId, level: 28, stats: { ...STATS }, inventory: Object.values(gear), equipment: { ...defaultEquipment, ...gear }, currentHp: 9999, currentMana: 9999, companions: [] } });
const party = () => [
  companion("companion-mira", "Mira Fenwick", "female", "elf", { primaryHand: forged("compoundbow", 4, 28), armor: forged("robe", 1, 28) }),
  companion("companion-torvald", "Torvald", "male", "dwarf", { primaryHand: forged("greataxe", 2, 28), armor: forged("full-plate", 3, 28) }),
];

// Begins anew: the window scrolled back and shut (a shut one keeps its lists' places), no anvil made yet, the hero as
// saved, the draws from the state's own seed. How a window is shut is in `shut`, a function for each kind.
const shut = [];
function enter(character, seed) {
  document.activeElement?.blur();
  for (const scrolled of document.querySelectorAll(".modal-layer:not([hidden]) *")) if (scrolled.scrollTop) scrolled.scrollTop = 0;
  for (const close of shut) close();
  for (const kind of anvils.keys()) bind(kind, "remove");
  applyCharacter(normalizeCharacter(character));
  Math.random = mulberry32(seed);
  asked = [];
}
// A window that opens puts the focus on its "×". The browser shows the ring there, as after the map's key; after a press on
// the map's button it wouldn't, so it is taken off unless the state was opened with the key.
function opened(byKey) {
  if (byKey) return;
  const focused = document.activeElement;
  focused.blur();
  focused.focus({ preventScroll: true, focusVisible: false });
}

// The port's smallest window, where the panels lie one above the other, and one just wide enough for them side by side.
const SMALL = { width: 820, height: 600 }, NARROW = { width: 900, height: 700 };

/* ---------------- Taking one ---------------- */
const q = v => Math.round(v * 64) / 64;
const sheetOf = (id, css) => { const style = document.createElement("style"); style.id = id; style.textContent = css; return style; };
const inSvg = el => el.closest("svg") && el.tagName.toLowerCase() !== "svg";
const elementsOf = () => [document.documentElement, document.body, ...document.body.querySelectorAll("*")];

const boxOf = e => {
  if (inSvg(e)) return null;
  const r = e.getBoundingClientRect(), row = [e.tagName.toLowerCase(), q(r.x), q(r.y), q(r.width), q(r.height)];
  if (e.scrollTop || e.scrollLeft) row.push(e.scrollLeft, e.scrollTop);
  return row;
};
const same = (one, other) => JSON.stringify(one) === JSON.stringify(other);

// Leaves only the open window in the page (and what it stands in: the pack's is a part of the sheet's page): out go the page
// behind it, what it doesn't show itself (display: none) and the insides of its drawings, those of the PICTURED ones when
// `emptyPictured` is called. The window must lie exactly where it lay (`lies`). `putBack` puts it all in again.
function prune(layer) {
  const before = new Map([layer, ...layer.querySelectorAll("*")].map(e => [e, boxOf(e)])), taken = [], pictured = [];
  const lies = () => { for (const [e, was] of before) if (e.isConnected && !same(boxOf(e), was)) throw new Error(`alone, ${e.tagName}.${e.className} moved from ${was} to ${boxOf(e)}`); };
  const takeOut = node => { taken.push([node, node.parentNode, node.nextSibling]); node.remove(); };
  const visit = parent => {
    for (const child of [...parent.children]) {
      if (getComputedStyle(child).display === "none") takeOut(child);
      else if (child.matches(PICTURED)) pictured.push(child);
      else if (child.tagName.toLowerCase() === "svg") [...child.childNodes].forEach(takeOut);
      else visit(child);
    }
  };
  visit(layer);
  for (let kept = layer; kept !== document.body; kept = kept.parentNode) [...kept.parentNode.childNodes].filter(node => node !== kept).forEach(takeOut);
  return {
    lies,
    emptyPictured() { for (const drawing of pictured) [...drawing.childNodes].forEach(takeOut); lies(); },
    putBack() { for (const [node, parent, next] of taken.reverse()) parent.insertBefore(node, next); },
  };
}

// The window on top is taken (the catalogue over the spell book), or the Tier 10 scene.
async function take(name, state, flatStyle) {
  const layer = [...document.querySelectorAll(".modal-layer:not([hidden]), .tier10-cinematic:not([hidden])")].at(-1), focused = document.activeElement;
  if (!layer) throw new Error("no window is open");
  layer.normalize();
  const shoot = picture => window.statFickDesktop.captureTestScreen(`${CAPTURE.name}-${name}${picture}`, state.width, state.height);
  if (CAPTURE.whole) await shoot("");
  const alone = prune(layer), flat = sheetOf("statventure-flat", flatStyle);
  try {
    alone.lies();
    document.head.append(flat);
    await shoot("-flat");
    flat.remove();
    alone.emptyPictured();
    return measure(name, focused);
  } finally {
    flat.remove();
    alone.putBack();
  }
}

// What is written of the page as it is now, the window alone.
function measure(name, focused) {
  const all = elementsOf(), index = new Map(all.map((e, i) => [e, i])), shown = all.map(boxOf);
  // What the pointer hits on a 10 px grid (from 5, 5): the element's index, -1 for nothing.
  const hits = [];
  for (let y = 5; y < innerHeight; y += 10)
    for (let x = 5; x < innerWidth; x += 10) hits.push(index.get(document.elementFromPoint(x, y)) ?? -1);
  const boxes = sheetOf("statventure-boxes", BOXES);
  document.head.append(boxes);
  const elements = all.map(boxOf), texts = [];
  const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
  for (let node = walker.nextNode(); node; node = walker.nextNode()) {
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
  for (const text of texts) text[0] = text[0].slice(0, 24);
  boxes.remove();
  const moved = {};
  shown.forEach((row, i) => { if (row && !same(row, elements[i])) moved[i] = row.slice(1, 5); });
  // (The dark theme and a tab once chosen leave an empty class behind. It is left out here and in the markup: what is written
  // would depend on the states before.)
  const attrs = el => Object.fromEntries([...el.attributes].filter(a => a.value || a.name !== "class").map(a => [a.name, a.value]));
  // The viewport unrounded (CSS px): a frame's size in whole device pixels over the device scale.
  const probe = document.createElement("div");
  probe.style.cssText = "position:fixed;left:0;top:0;width:100vw;height:100vh;visibility:hidden;pointer-events:none";
  document.documentElement.append(probe);
  const box = probe.getBoundingClientRect(), viewport = [box.width, box.height];
  probe.remove();
  return { name, width: innerWidth, height: innerHeight, viewport, html: attrs(document.documentElement), body: attrs(document.body), markup: document.body.innerHTML.replaceAll(' class=""', ""), styles: [],
    focus: index.has(focused) && focused !== document.body ? [index.get(focused), focused.matches(":focus-visible")] : null, asked, images: Object.fromEntries([...document.images].filter(image => image.naturalWidth).map(image => [image.getAttribute("src"), [image.naturalWidth, image.naturalHeight]])), elements, moved, texts, hits,
    reducedMotion: matchMedia("(prefers-reduced-motion: reduce)").matches };
}

/** Takes the states wanted, each a function that brings it about, or `[function, { width, height }]`. */
async function windowCapture(all, flat = FLAT) {
  try {
    await waitForSourceFiles();
    takeOver();
    const frozen = sheetOf("statventure-freeze", FREEZE);
    document.head.append(frozen);
    const wanted = CAPTURE.states.length ? CAPTURE.states : Object.keys(all), states = [], failed = [];
    for (const name of wanted) {
      if (!all[name]) throw new Error("no such state: " + name);
      const [run, size = {}] = [all[name]].flat(), state = { width: 1440, height: 950, ...size };
      try {
        frozen.textContent = FREEZE;
        if (innerWidth !== state.width || innerHeight !== state.height) await window.statFickDesktop.captureTestScreen("size", state.width, state.height);
        await run();
        states.push(await take(name, state, flat));
      } catch (error) { failed.push(name + ": " + (error.stack || error)); }
    }
    throw new Error("OUT" + JSON.stringify({ userAgent: navigator.userAgent, devicePixelRatio, freeze: FREEZE, flat, failed, states }));
  } catch (error) {
    if (String(error.message).startsWith("OUT")) throw error;
    throw new Error((error.stack || String(error)).slice(0, 3000));
  }
}
