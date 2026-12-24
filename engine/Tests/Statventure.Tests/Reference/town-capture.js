// Captures the old towns' windows in the states a player meets (GM6 step B1; Docs/Game/Towns.md, "How it works", "Step B1"):
// the shop window with its anvil, and the Apothecary; and the pack, where potions are drunk (step B5). The game's files run
// unchanged; this script plays them: it makes a hero, stands them in a settlement, opens a shop as the map's button does and
// presses the window's own buttons. What is the script's, so that every run gives the same:
//   - the draws: Math.random is a seeded generator (mulberry32) begun anew for each state, which fills the shelves;
//   - the clock: 10:00 on day 1 (Tools/GameReference stops the world's clock);
//   - the question before a sale (window.confirm, a window of the system's, on no picture) is written down and answered;
//   - an anvil listens only in the state that opened it: in the old game every anvil opened since the start works in every
//     other's tab (fault T 3), so a state would show what ran before it;
//   - the pack's line for messages begins empty (it holds what was said last, at first how many items were loaded);
//   - CSS animations and transitions are off (FREEZE below).
// Run by Tools/Scripts/make-town-references.sh, which puts `TOWN_STATES = ["name", …]` before it to take only some.
"use strict";

const FREEZE = "*, *::before, *::after { animation: none !important; transition: none !important; caret-color: transparent !important; }";
// For the second picture of a state, without what the port makes new: the room (its own dark ground stays), and with the
// drawings taken out of the page (`prune`) the anvil, the cauldron and the goods. The parchment's grain goes too, and the
// window stands on plain brown instead of the blurred page: other captures have both.
const FLAT = ":root, html.dark-mode { --grain: none !important; } .modal-layer { background: #1a120c !important; backdrop-filter: none !important; }";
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

const SHOP = "#shop-stock-list", SHELF = "#apothecary-list";
const entry = id => `[data-shop-entry="${id}"]`;
const tab = mode => press(`#shop-${mode}-mode`);
const menu = name => press(`[data-apothecary-menu="${name}"]`);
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

/* ---------------- Who trades ---------------- */
// A forged piece with every draw from its own seed.
const forged = (type, seed, level = 30) => ForgeRules.encode(ForgeRules[ForgeRules.WEAPONS[type] ? "generate" : "generateArmor"]({ type, level, source: "shop", random: mulberry32(seed) }));
const some = (count, id) => Array(count).fill(id);
const goods = name => "consumable-" + name, herb = name => "ingredient-" + name, artifact = name => `artifact-${name}-artifact`;
const STATS = { strength: 60, vitality: 84, mind: 52, dexterity: 48, intelligence: 50, wisdom: 40, speed: 40, luck: 26 };
const place = (regionId, id) => { const { x, y } = WorldRules.settlementsForRegion(regionId).find(settlement => settlement.id === id); return { regionId, position: { x, y } }; };
const ALDERKEEP = ["alder-vale", "alderkeep"], MILLHAVEN = ["alder-vale", "millhaven"], RAVENWATCH = ["duskpine-forest", "ravenwatch"];

/** A hero in a settlement; `pack` beside what they wear, `purse` in silver, gold, platinum, `recipes` beyond the first two. */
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
// saved, the draws from the state's own seed.
function enter(character, seed) {
  document.activeElement?.blur();
  for (const scrolled of document.querySelectorAll(".modal-layer:not([hidden]) *")) if (scrolled.scrollTop) scrolled.scrollTop = 0;
  if (!must("#apothecary-modal").hidden) Apothecary.close();
  if (!inventoryModal.hidden) press("#inventory-modal .modal-close");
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
function shop(kind, character, { seed = 3, mode = "buy", byKey = false } = {}) {
  enter(character, seed);
  Shop.open(kind);
  opened(byKey);
  if (mode === "reforge") bind(kind === "tailor" ? "tailor" : "smith", "add");
  if (mode !== "buy") tab(mode);
}
function apothecary(character, { seed = 3, to = "potions" } = {}) {
  enter(character, seed);
  Apothecary.open();
  opened(false);
  if (to !== "potions") menu(to);
}
// The pack's consumables, the details those of the item pointed at.
function pack(character, item) {
  enter(character, 3);
  setInventoryStatus("");
  press("#inventory-open-button");
  opened(false);
  press('[data-item-filter="consumable"]');
  must(`#owned-items-list [data-item-id="${item}"]`).dispatchEvent(new MouseEvent("mouseenter"));
}
// The anvil's free slot is clicked and a piece from its list laid on it.
const anvil = (character, how = {}) => shop(how.kind || "blacksmith", character, { ...how, mode: "reforge" });
function lay(id, owner = "player") { press("[data-reforge-slot]"); press(`[data-reforge-piece="${owner}|${id}"]`); }
const put = (...names) => { for (const name of names) press(`[data-cauldron-add="${herb(name)}"]`); };

/* ---------------- The states ---------------- */
// The port's smallest window, where the panels lie one above the other, and one just wide enough for them side by side.
const SMALL = { width: 820, height: 600 }, NARROW = { width: 900, height: 700 };
const everyRecipe = () => AlchemyRules.RECIPES.map(recipe => recipe.id), everyHerb = () => AlchemyData.INGREDIENTS.map(ingredient => ingredient.id);
// Arms to sell and to reforge: one with a long name, three alike, a second of the sword that is worn, a caster's.
const bow = () => forged("compoundbow", 3), dagger = () => forged("dagger", 8), sword = () => forged("longsword", 11), shield = () => forged("kite-shield", 13);
const arms = () => [sword(), bow(), ...some(3, dagger()), forged("staff", 1), forged("greathammer", 4), shield(), forged("robe", 4)];
const robe = () => forged("robe", 4), clothes = () => [robe(), ...some(2, forged("coat", 1)), forged("garb", 2), forged("robe", 1)];
const wares = () => [...some(3, goods("camping-supplies")), ...some(2, goods("spring-trap")), goods("spell-rune-trap"), artifact("crown-of-the-archmagus"), artifact("copper-clover")];
const herbs = () => [...some(4, herb("meadowmint")), ...some(3, herb("redcap-berry")), herb("riverreed"), ...some(2, herb("clearwater-moss")), herb("troll-blood"), herb("cloudbreak-edelweiss")];
const flasks = () => [...some(3, goods("potion-of-lesser-health")), goods("elixir-of-the-unbroken"), ...some(2, goods("viper-flask"))];
// Things to drink, and what the pack only shows; the three cures aren't among them (the port has no Use for them, GM6-12).
const drinks = () => [...some(3, goods("potion-of-health")), goods("potion-of-lesser-mana"), goods("panacea"), goods("elixir-of-might"), ...some(2, goods("viper-flask")), goods("spring-trap"), goods("camping-supplies")];
const drinker = more => hero({ pack: drinks(), favorites: [goods("potion-of-health")], currentHp: 60, currentMana: 90, ...more });

const STATES = {
  // The Blacksmith: Buy and Sell.
  "smith-buy": () => { shop("blacksmith", hero()); count(SHOP, 9); },
  "smith-buy-dark": () => { shop("blacksmith", hero({ darkMode: true }), { byKey: true }); if (!document.activeElement.matches(".modal-close:focus-visible")) throw new Error("no ring on ×"); },
  "smith-buy-end": () => { shop("blacksmith", hero()); toEnd(SHOP); point(SHOP + " .shop-row:last-child"); toEnd("#shop-detail"); },
  "smith-poor": () => { shop("blacksmith", hero({ at: MILLHAVEN, purse: [0, 0, 0] })); count(SHOP, 6); off(SHOP + " button"); },
  "smith-bought": () => { shop("blacksmith", hero()); press(SHOP + " [data-buy-item]"); says(SHOP, "Sold out"); says("#shop-status", "purchased for"); },
  "smith-offer": () => { shop("blacksmith", hero({ at: RAVENWATCH })); says(SHOP, "5 × Blood Crystal"); off(SHOP + " button"); },
  "smith-offer-bought": () => { shop("blacksmith", hero({ at: RAVENWATCH, pack: some(6, "key-item-blood-crystal") })); press(SHOP + " [data-buy-item]"); says("#shop-status", "purchased for 5 × Blood Crystal"); },
  "smith-sell": () => { shop("blacksmith", hero({ pack: arms(), favorites: [dagger(), shield()] }), { mode: "sell" }); count(SHOP, 6); },
  "smith-sell-favorites": () => { shop("blacksmith", hero({ pack: [...some(3, dagger()), shield()], favorites: [dagger(), shield()] }), { mode: "sell" }); off("#shop-sell-unfavorited"); },
  "smith-sell-empty": () => { shop("blacksmith", hero({ pack: [robe()] }), { mode: "sell" }); says(SHOP, "nothing this shop will buy"); },
  "smith-sold": () => { STATES["smith-sell"](); press(`[data-sell-item="${dagger()}"]`); says("#shop-status", "Sold 1 item for"); },
  "smith-sold-copies": () => { STATES["smith-sell"](); press(`[data-sell-all-item="${dagger()}"]`); asks("This item is favorited. Sell all 3"); says("#shop-status", "Sold 3 items for"); },
  "smith-sold-rest": () => { STATES["smith-sell"](); press("#shop-sell-unfavorited"); asks("Sell all 4 non-favorited items to the Blacksmith"); count(SHOP, 2); },
  "smith-small": [() => shop("blacksmith", hero()), SMALL],
  "smith-sell-small": [() => STATES["smith-sell"](), SMALL],
  "smith-sell-narrow": [() => STATES["smith-sell"](), NARROW],

  // Its anvil.
  "anvil-empty": () => { anvil(hero({ pack: arms() })); says(SHOP, "Click the anvil's free slot"); },
  "anvil-pieces": () => { anvil(hero({ pack: arms(), companions: party() })); press("[data-reforge-slot]"); says(SHOP, "Mira Fenwick · worn"); },
  "anvil-nothing": () => { anvil(hero({ worn: { primaryHand: null, armor: null }, pack: [robe()] })); press("[data-reforge-slot]"); says(SHOP, "can be reforged here"); },
  "anvil-placed": () => { anvil(hero({ pack: arms() })); lay(bow()); off("#reforge-button"); },
  "anvil-card": () => { STATES["anvil-placed"](); must('[data-reforge-part="0"]').focus({ focusVisible: true }); if (!must(".reforge-part-card").offsetWidth) throw new Error("the part shows no card"); },
  "anvil-options": () => { STATES["anvil-placed"](); part(1); },
  "anvil-options-dark": () => { anvil(hero({ pack: arms(), darkMode: true })); lay(bow()); part(2); must(SHOP + " .is-previewed").scrollIntoView({ block: "center" }); },
  "anvil-chosen": () => { STATES["anvil-placed"](); part(1); choose("Damascus Steel", "Dwarven"); says("#shop-detail", "Becomes"); },
  "anvil-poor": () => { anvil(hero({ pack: arms(), purse: [59, 3, 0] })); lay(bow()); part(1); choose("Damascus Steel", "Dwarven"); part(2); choose("Golden Thread", "Elven"); says(".reforge-reason", "You can't afford it."); },
  "anvil-reforged": () => { anvil(hero({ pack: arms(), companions: party() })); lay(forged("greataxe", 2, 28), "companion-torvald"); part(1); choose("Reinforced Wood", "Abyss"); press("#reforge-button"); says("#shop-status", "was reforged into"); },
  "anvil-small": [() => { anvil(hero({ pack: arms() })); lay(bow()); }, SMALL],

  // The Tailor.
  "tailor-buy": () => { shop("tailor", hero()); count(SHOP, 6); },
  "tailor-sell-dark": () => shop("tailor", hero({ pack: [...clothes(), bow()], favorites: [robe()], darkMode: true }), { mode: "sell" }),
  "tailor-sold": () => { shop("tailor", hero({ pack: clothes() }), { mode: "sell" }); press(`[data-sell-all-item="${forged("coat", 1)}"]`); asks("Sell all 2 unequipped copies"); says("#shop-status", "Sold 2 items for"); },
  "tailor-anvil": () => { anvil(hero({ pack: clothes() }), { kind: "tailor" }); lay(robe()); part(2); },

  // The General Store.
  "general-buy": () => { shop("general", hero()); count(SHOP, 9); off("[data-buy-carriage]"); },
  "general-bought": () => {
    shop("general", hero({ purse: [0, 0, 7] }));
    while (!must(SHOP + " [data-shop-entry] button").disabled) press(SHOP + " [data-buy-item]");
    press("[data-buy-carriage]"); says("[data-buy-carriage]", "Owned"); says(SHOP, "×0 available");
  },
  "general-poor-dark": () => { shop("general", hero({ at: MILLHAVEN, purse: [0, 0, 0], darkMode: true })); count(SHOP, 6); point(SHOP + " .shop-row:last-child"); },
  "general-sell": () => { shop("general", hero({ pack: wares(), classLevels: { salesman: 1 } }), { mode: "sell" }); point(entry(artifact("crown-of-the-archmagus"))); },

  // The Apothecary: Potions, Ingredients, Recipes and Sell.
  "potions": () => { apothecary(hero()); count(SHELF, 12); says("#apothecary-detail", "Hover over an entry"); },
  "potions-dark": () => { apothecary(hero({ darkMode: true })); point(SHELF + " .shop-row"); },
  "potions-end": () => { apothecary(hero()); toEnd(SHELF); point(SHELF + " .shop-row:last-child"); },
  "potions-poor": () => { apothecary(hero({ at: MILLHAVEN, purse: [60, 8, 0] })); count(SHELF, 9); point(SHELF + " .shop-row:nth-child(5)"); },
  "potions-bought": () => {
    apothecary(hero({ purse: [0, 0, 9] }));
    for (const row = SHELF + " .shop-row:nth-child(5)"; !must(row + " button").disabled;) press(row + " button");
    point(SHELF + " .shop-row:nth-child(5)"); says(SHELF, "Sold out"); says("#apothecary-status", "purchased for");
  },
  "ingredients": () => { apothecary(hero({ at: RAVENWATCH, pack: herbs() }), { to: "ingredients" }); count(SHELF, 20); toEnd(SHELF); point(SHELF + " .shop-row:last-child"); },
  "ingredients-lore": () => { apothecary(hero({ at: RAVENWATCH, pack: herbs(), classLevels: { alchemist: 1, assimilator: 6 } }), { to: "ingredients" }); point(entry(herb("saltcrust"))); toEnd("#apothecary-detail"); },
  "recipes": () => { apothecary(hero(), { to: "recipes" }); count(SHELF, 3); point(SHELF + " .shop-row"); },
  "recipes-learned": () => { apothecary(hero(), { to: "recipes" }); press(SHELF + " button:not(:disabled)"); says("#apothecary-status", "You learn to brew"); count(SHELF, 2); },
  "recipes-none": () => { apothecary(hero({ recipes: everyRecipe() }), { to: "recipes" }); says(SHELF, "You know every recipe on offer here."); },
  "apothecary-sell": () => { apothecary(hero({ pack: [...flasks(), ...herbs()], favorites: [goods("potion-of-lesser-health")] }), { to: "sell" }); point(entry(goods("viper-flask"))); },
  "apothecary-sold": () => { STATES["apothecary-sell"](); press(`[data-apothecary-sell-all="${goods("potion-of-lesser-health")}"]`); says("#apothecary-status", "Sold 3 items for"); },
  "apothecary-sell-empty": () => { apothecary(hero(), { to: "sell" }); says(SHELF, "You carry no potions, poisons or ingredients."); },
  "potions-small": [() => { apothecary(hero()); point(SHELF + " .shop-row"); }, SMALL],

  // Its cauldron.
  "brewing-empty": () => { apothecary(hero(), { to: "brewing" }); says(".cauldron-pack", "You carry no ingredients."); },
  "brewing-one": () => { apothecary(hero({ pack: herbs() }), { to: "brewing" }); put("meadowmint"); says(".cauldron-result", "Add 2 more"); },
  "brewing-missing": () => { apothecary(hero({ pack: herbs() }), { to: "brewing" }); press(`[data-apothecary-pick="${goods("potion-of-lesser-mana")}"]`); says("#apothecary-status", "You lack Spirit Dew"); },
  "brewing-known": () => { apothecary(hero({ pack: herbs() }), { to: "brewing" }); put("redcap-berry", "riverreed", "meadowmint"); says(".cauldron-result", "These make"); },
  "brewing-unknown": () => { apothecary(hero({ pack: herbs() }), { to: "brewing" }); put("cloudbreak-edelweiss", "troll-blood", "meadowmint"); press("[data-cauldron-brew]"); says("#apothecary-status", "Nothing was used."); },
  "brewing-ready": async () => { STATES["brewing-known"](); press("[data-cauldron-brew]"); await until(() => !must("#apothecary-cauldron").classList.contains("is-brewing"), "the cauldron at rest"); says(".cauldron-result", "Ready to collect"); },
  "brewing-collected": async () => { await STATES["brewing-ready"](); press("[data-cauldron-collect]"); says("#apothecary-status", "goes into your pack."); },
  "brewing-full-dark": () => { apothecary(hero({ pack: everyHerb(), recipes: everyRecipe(), darkMode: true }), { to: "brewing" }); press(`[data-apothecary-pick="${goods("panacea")}"]`); toEnd(SHELF); },
  "brewing-small": [() => { apothecary(hero({ pack: herbs() }), { to: "brewing" }); put("meadowmint", "redcap-berry"); }, SMALL],

  // The pack: Use.
  "pack-use": () => { pack(drinker(), goods("potion-of-health")); if (document.querySelectorAll("[data-use-item]:not(:disabled)").length !== 3) throw new Error("not three to drink"); },
  "pack-use-full-dark": () => { pack(drinker({ currentHp: 9999, currentMana: 9999, darkMode: true }), goods("panacea")); off("[data-use-item]"); },
  "pack-used": () => { STATES["pack-use"](); press(`[data-use-item="${goods("potion-of-health")}"]`); says("#inventory-status", "You drink Potion of Health: +"); },
  "pack-use-small": [() => pack(drinker(), goods("potion-of-lesser-mana")), SMALL],
};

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

// Leaves only the open window in the page (and what it stands in: the pack's is a part of the sheet's page) and gives back a
// function that puts the rest in again: out go the page behind it,
// what it doesn't show itself (display: none) and the insides of its drawings. The window must lie exactly where it lay.
function prune(layer) {
  const before = new Map([layer, ...layer.querySelectorAll("*")].map(e => [e, boxOf(e)])), taken = [];
  const takeOut = node => { taken.push([node, node.parentNode, node.nextSibling]); node.remove(); };
  const visit = parent => {
    for (const child of [...parent.children]) {
      if (getComputedStyle(child).display === "none") takeOut(child);
      else if (child.tagName.toLowerCase() === "svg") [...child.childNodes].forEach(takeOut);
      else visit(child);
    }
  };
  visit(layer);
  for (let kept = layer; kept !== document.body; kept = kept.parentNode) [...kept.parentNode.childNodes].filter(node => node !== kept).forEach(takeOut);
  for (const [e, was] of before) if (e.isConnected && !same(boxOf(e), was)) throw new Error(`alone, ${e.tagName}.${e.className} moved from ${was} to ${boxOf(e)}`);
  return () => { for (const [node, parent, next] of taken.reverse()) parent.insertBefore(node, next); };
}

async function take(name, state) {
  const layer = must(".modal-layer:not([hidden])"), focused = document.activeElement;
  layer.normalize();
  const shoot = picture => window.statFickDesktop.captureTestScreen(`town-${name}${picture}`, state.width, state.height);
  if (window.TOWN_WHOLE) await shoot("");
  const putBack = prune(layer), flat = sheetOf("statventure-flat", FLAT);
  document.head.append(flat);
  await shoot("-flat");
  flat.remove();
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
  const result = { name, width: innerWidth, height: innerHeight, viewport, html: attrs(document.documentElement), body: attrs(document.body), markup: document.body.innerHTML.replaceAll(' class=""', ""), styles: [],
    focus: index.has(focused) && focused !== document.body ? [index.get(focused), focused.matches(":focus-visible")] : null, asked, images: {}, elements, moved, texts, hits,
    reducedMotion: matchMedia("(prefers-reduced-motion: reduce)").matches };
  putBack();
  return result;
}

async function townCapture() {
  try {
    await waitForSourceFiles();
    takeOver();
    document.head.append(sheetOf("statventure-freeze", FREEZE));
    const wanted = window.TOWN_STATES?.length ? window.TOWN_STATES : Object.keys(STATES), states = [], failed = [];
    for (const name of wanted) {
      if (!STATES[name]) throw new Error("no such state: " + name);
      const [run, size = {}] = [STATES[name]].flat(), state = { width: 1440, height: 950, ...size };
      try {
        if (innerWidth !== state.width || innerHeight !== state.height) await window.statFickDesktop.captureTestScreen("size", state.width, state.height);
        await run();
        states.push(await take(name, state));
      } catch (error) { failed.push(name + ": " + (error.stack || error)); }
    }
    throw new Error("OUT" + JSON.stringify({ userAgent: navigator.userAgent, devicePixelRatio, freeze: FREEZE, flat: FLAT, failed, states }));
  } catch (error) {
    if (String(error.message).startsWith("OUT")) throw error;
    throw new Error((error.stack || String(error)).slice(0, 3000));
  }
}
