"use strict";
/* Whole visits to the old towns (GM6 step A1), over kit.cjs. A visit is plain data, so the port's tests make the same one:

     { "hero": person, "companions": [person, …],      companions are "companion-1", "companion-2", …
       "place": [region, settlement],                  settlement null: out in the country
       "minutes": 600,                                 the clock, in minutes from the start of day 1
       "stock": { shelf: [[id, count], …], … },        what is on the shelves already (else drawn when first looked at)
       "dev": false,                                   the Dev Mode off (on where a visit doesn't say, as a new game has it)
       "draws": [0.5, …], "seed": 123,                 the first draws; then short ones (thousandths) from mulberry32
       "actions": [{ "do": …, … }, …] }

   A person: { race, level, attributes, classes, equipment: { primaryHand, offHand, armor, artifact1, artifact2 }, items:
   [id, …] (what is worn stands among them), hp, mana (full without them), used: { "class:skill": { lastUsedDay:
   "world-day-1", active, charges } } }; the hero also: favourites, purse [silver, gold, platinum], recipes (known beyond the
   first two), brewed, sold (items so far), carriage, walked (kilometres so far). Anything else in a visit or a person is
   refused, so no case says what the old game isn't told.

   The shelves: blacksmith, tailor, general, tower and spells (a castle city's, GM7's), potions, ingredients, recipes.

   The actions, each what a player's click does, also where the button would be off (then the old function's own refusal
   shows); "pick": n in place of an id is the n-th of what is offered there (counted round), its id then in the result:
     open shop, close, menu to (a shop's buy, sell, reforge; the Apothecary's potions, ingredients, brewing, recipes, sell)
     buy id, buy-carriage, buy-recipe id, sell id, sell-all id, sell-rest (all but favourites); "no": the question is refused
     put id (an ingredient into the next free box), take box, clear, choose-recipe id, brew, collect
     lay owner id (the anvil emptied, its slot clicked, this piece chosen where the list has it; without id the list stays),
       part index maker material (a part clicked, this one chosen where the list has it), reforge, lift (off the anvil)
     use id on (a potion outside battle, on "player" or a companion), favourite id
     rest, camp, wait minutes, go region settlement, level to (with the attributes it brings, if given), hurt hp mana,
     spend silver (what is left in the purse)
     load (the game shut and opened again: its last save read, the spells that spells.json doesn't have dropped)
     look (the open window as it reads; with "map" the map's buttons), at which nothing happens
   What the Magic Tower, the Institute of Magic and the spell book add stands in tower.cjs.

   play(visit) gives { start, steps }. start is what isn't 0, false or empty, "max" each person's full HP and Mana. Each step
   has what there is of: nothing (true where the window showed no such button), draws (by what took them, kit.cjs's traced),
   said (the status line), refused (true when it is an error), asked (the question), id, and the state's changes: purse,
   pack, favourites, worn, sold, recipes, brewed, minutes, hp, mana, carriage, restedAt (kilometres at the last rest), used,
   companions (each one's hp, mana, worn, pack, used), stock (each shelf's new counts by id, or the whole shelf when it holds
   other goods, null when there is none). A look gives the window's texts instead. */
const town = require("./kit.cjs");
const { mulberry32 } = require("../sheet-cases.cjs");
const { run, inside, json: read, click, element, texts, context } = town;

const json = JSON.stringify;
const SLOTS = ["primaryHand", "offHand", "armor", "artifact1", "artifact2"];
const SHELVES = ["blacksmith", "tailor", "general", "tower", "spells"], APOTHECARY = ["potions", "ingredients", "recipes"];
const PLAIN = Object.fromEntries(["strength", "vitality", "mind", "dexterity", "intelligence", "wisdom", "speed", "luck"].map(key => [key, 40]));
const slots = worn => Object.fromEntries(SLOTS.map(key => [key, worn?.[key] || null]));

const companion = (person, index) => ({ id: "companion-" + (index + 1), name: person.name || "Companion " + (index + 1), gender: "female", character: {
  raceId: person.race || "human", level: person.level || 1, stats: person.attributes || PLAIN, equipment: slots(person.equipment), inventory: person.items || [],
  knownSpells: person.spells || [], classLevels: person.classes || {}, activeSkills: person.used || {}, startingPerkPointGranted: true, currentHp: 1e9, currentMana: 1e9 } });

const entries = shelf => shelf.map(entry => Array.isArray(entry) ? { id: entry[0], quantity: entry[1] } : entry);

function travel(region, settlement) {
  const point = settlement ? `[...WorldRules.settlementsForRegion(${json(region)}), ...WorldRules.getRegion(${json(region)}).sites || []].find(place => place.id === ${json(settlement)})` : "{ x: 700, y: 700 }";
  run(`WorldRules.setActiveRegion(${json(region)}); { const point = ${point}; worldState.regionId = ${json(region)}; worldState.position = { x: point.x, y: point.y }; }`);
  if (read("(WorldRules.landmarkAt(worldState.position) || WorldRules.siteAt(worldState.position))?.id || null") !== settlement) throw new Error("not in " + settlement);
}

// What a visit and a person may say (tower.cjs's among them).
const VISIT = ["name", "seed", "draws", "dev", "hero", "companions", "place", "minutes", "stock", "actions", "early", "again", "prices", "used"];
const PERSON = ["name", "race", "level", "attributes", "classes", "equipment", "items", "hp", "mana", "used", "spells"], HERO = [...PERSON.slice(1), "favourites", "purse", "recipes", "brewed", "sold", "carriage", "walked"];
function only(said, known, what) {
  const other = Object.keys(said).filter(key => !known.includes(key));
  if (other.length) throw new Error(what + " can't say " + other.join(", "));
}

function begin(visit) {
  only(visit, VISIT, "a visit"); only(visit.hero, HERO, "the hero"); (visit.companions || []).forEach(person => only(person, PERSON, "a companion"));
  const { hero, companions = [], place: [region, settlement], minutes = 600, stock } = visit;
  town.restart();
  town.hero({ level: hero.level || 1, race: hero.race || "human", stats: hero.attributes || PLAIN, classes: hero.classes || {}, equipment: slots(hero.equipment), inventory: hero.items || [] });
  const [silver, gold, platinum] = hero.purse || [0, 0, 0];
  run(`knownSpells = ${json(hero.spells || [])}; permanentBonuses = defaultCharacter().permanentBonuses; permanentDefenseBonuses = defaultCharacter().permanentDefenseBonuses; limitless = LimitlessRules.normalize(null);`
    + `activeSkills = ${json(hero.used || {})}; favoriteItems = ${json(hero.favourites || [])}; currencies = ${json({ silver, gold, platinum })}; itemsSold = ${hero.sold || 0};`
    + `alchemy = normalizeAlchemy(${json({ known: hero.recipes || [], brewed: hero.brewed || 0 })});`
    + `worldState = { ...defaultCharacter().worldState, minutes: ${minutes}, distanceTraveledKm: ${hero.walked || 0}, carriage: ${json({ owned: Boolean(hero.carriage), active: false, parkedAt: null })} };`
    + `shopState = {}; companions = ${json(companions.map(companion))}.map(entry => ({ ...entry, character: normalizeCharacter(entry.character) }));`);
  travel(region, settlement);
  inside("shop", "normalizeState()");
  if (stock) {
    const shelf = key => key === "spells" ? stock[key] || [] : entries(stock[key] || []);
    run(`shopState.locations[${json(settlement)}] = ${json(Object.fromEntries((stock.clothing ? ["tower", "clothing", "spells"] : SHELVES).map(key => [key, shelf(key)])))};`);
    if (stock.potions) run(`shopState.locations["apothecary:" + ${json(settlement)}] = { apothecary: ${json({ potions: shelf("potions"), ingredients: shelf("ingredients"), recipes: stock.recipes || [] })} };`);
  }
  if (visit.dev !== undefined) run(`editingEnabled = ${visit.dev}`);
  run("currentHp = calculateMaxHpWithArtifacts(currentStats()); currentMana = calculateMaxManaWithEffects(currentStats());"
    + "for (const entry of companions) { const full = Companions.preview(entry); entry.character.currentHp = full.maxHp; entry.character.currentMana = full.maxMana; }");
  const max = read("({ hero: [currentHp, currentMana], companions: companions.map(entry => [entry.character.currentHp, entry.character.currentMana]) })");
  if (hero.hp !== undefined) run(`currentHp = ${hero.hp}`);
  if (hero.mana !== undefined) run(`currentMana = ${hero.mana}`);
  companions.forEach((person, index) => {
    if (person.hp !== undefined) run(`companions[${index}].character.currentHp = ${person.hp}`);
    if (person.mana !== undefined) run(`companions[${index}].character.currentMana = ${person.mana}`);
  });
  run("saveCharacter()");
  const next = mulberry32(visit.seed || 1);
  town.source(() => Math.floor(next() * 1000) / 1000);
  town.traced(); town.asked(); town.answer(true);
  town.next(...visit.draws || []);
  return max;
}

const STATE = `(() => {
  const worn = gear => Object.fromEntries(Object.entries(gear).filter(([, id]) => id));
  const place = (WorldRules.settlementAt(worldState.position) || WorldRules.siteAt(worldState.position))?.id, here = shopState.locations?.[place] || {}, shelves = shopState.locations?.["apothecary:" + place]?.apothecary || {};
  const used = states => Object.keys(states || {}).length ? { used: states } : {}, known = spells => spells?.length ? { spells } : {};
  const list = shelf => shelf.map(entry => typeof entry === "string" ? entry : [entry.id, entry.quantity]);
  return {
    purse: [currencies.silver, currencies.gold, currencies.platinum], pack: inventory, favourites: favoriteItems, worn: worn(equipment), sold: itemsSold,
    recipes: alchemy.known, brewed: alchemy.brewed, minutes: worldState.minutes, hp: currentHp, mana: currentMana, carriage: worldState.carriage?.owned === true,
    restedAt: worldState.lastRestKm, ...used(activeSkills), ...known(knownSpells),
    companions: Object.fromEntries(companions.map(({ id, character }) => [id, { hp: character.currentHp, mana: character.currentMana, worn: worn(character.equipment), pack: character.inventory, ...used(character.activeSkills), ...known(character.knownSpells) }])),
    stock: Object.fromEntries([...${json([...SHELVES, "clothing"])}.map(key => [key, here[key]]), ...${json(APOTHECARY)}.map(key => [key, shelves[key]])].filter(([, shelf]) => shelf).map(([key, shelf]) => [key, list(shelf)])),
  };
})()`;

// What changed; a shelf with the same goods as before shows only the counts that moved.
const same = (one, other) => json(one) === json(other);
function changes(before, now) {
  const changed = {};
  for (const key of new Set([...Object.keys(before), ...Object.keys(now)])) {
    if (same(before[key], now[key])) continue;
    if (key === "used") changed[key] = now[key] || {};
    else if (key === "spells") changed[key] = now[key] || [];
    else if (key === "companions") changed[key] = Object.fromEntries(Object.entries(now[key]).map(([id, state]) => [id, before[key][id] ? changes(before[key][id], state) : state]).filter(([, change]) => Object.keys(change).length));
    else if (key === "stock") changed[key] = shelves(before[key], now[key]);
    else changed[key] = now[key];
  }
  return changed;
}
function shelves(before, now) {
  const changed = {};
  for (const key of new Set([...Object.keys(before), ...Object.keys(now)])) {
    const old = before[key], shelf = now[key];
    if (same(old, shelf)) continue;
    const goods = list => list.map(entry => entry[0]);
    changed[key] = !shelf ? null : old && Array.isArray(shelf[0]) && same(goods(old), goods(shelf)) ? Object.fromEntries(shelf.filter((entry, at) => entry[1] !== old[at][1])) : shelf;
  }
  return changed;
}

/* ---------- The windows as they read ---------- */
const shown = id => !element(id).hidden;
const between = (html, pattern) => texts(html.match(pattern)?.[1] || "").join(" ");
function rows(html) {
  return [...html.matchAll(/<article[\s\S]*?<\/article>/g)].map(([row]) => {
    const buttons = [...row.matchAll(/<button([^>]*)>([\s\S]*?)<\/button>/g)], ids = row.match(/data-(?:shop-entry|reforge-option)="([^"]*)"/);
    return { ...(ids ? { id: texts(ids[1]).join("") } : {}), name: between(row, /<strong>([\s\S]*?)<\/strong>/), about: between(row, /<small>([\s\S]*?)<\/small>/), price: between(row, /shop-row-price">([\s\S]*?)<\/b>/),
      buttons: buttons.map(([, , label]) => texts(label).join(" ")), ...(buttons.some(([, attributes]) => / disabled/.test(attributes)) ? { off: true } : {}) };
  });
}
const list = html => /<article/.test(html) ? { rows: rows(html) } : { empty: texts(html).join(" ") };
const note = html => between(html, /shop-detail-note">([\s\S]*?)<\/p>/) || texts(html.match(/^<div class="shop-empty">[\s\S]*$/)?.[0] || "").join(" ");
const head = window => ({ eyebrow: town.text(window + "-eyebrow"), description: town.text(window + "-description"), refresh: town.text(window + "-refresh"), purse: town.text(window + "-purse"), list: town.text(window + "-list-title") });
const button = id => shown(id) ? { text: town.text(id), title: element(id).title, ...(element(id).disabled ? { off: true } : {}) } : null;

function lookAtShop() {
  const mode = inside("shop", "mode");
  if (mode === "reforge") return { ...head("shop"), anvil: texts(town.html("shop-detail")), ...list(town.html("shop-stock-list")) };
  return { title: texts(town.html("shop-title")).join(" "), ...head("shop"), ...list(town.html("shop-stock-list")), note: note(town.html("shop-detail")), ...(mode === "sell" ? { sellRest: button("shop-sell-unfavorited") } : {}) };
}
function lookAtApothecary() {
  const seen = { ...head("apothecary"), ...list(town.html("apothecary-list")) };
  if (inside("apothecary", "menu") !== "brewing") return { ...seen, note: note(town.html("apothecary-detail")) };
  const html = town.html("apothecary-cauldron"), off = (_, attribute) => new RegExp(attribute + "[^>]* (?:disabled|hidden)").test(html);
  return { ...seen, cauldron: { boxes: [...html.matchAll(/cauldron-slot[ "][\s\S]*?<\/button>/g)].map(([box]) => between(box, /<small>([\s\S]*?)<\/small>/)),
    field: texts(html.match(/<div class="cauldron-result[\s\S]*?<\/div>/)[0]),
    pack: [...html.matchAll(/<button type="button" class="cauldron-chip[^>]*>[\s\S]*?<\/button>/g)].map(([chip]) => texts(chip).join(" ") + (/ disabled/.test(chip.slice(0, chip.indexOf(">"))) ? " (off)" : "")),
    buttons: ["brew", "collect", "clear"].filter(name => !off`data-cauldron-${name}`) } };
}
const MAP_BUTTONS = ["rest", "camp", "blacksmith", "item-shop", "tailor", "apothecary"];
function lookAtMap() {
  inside("map", "modal.hidden = false; try { render(); } finally { modal.hidden = true; }");
  return { map: Object.fromEntries(MAP_BUTTONS.map(name => [name, button("map-" + name)])) };
}

/* ---------- The actions ---------- */
// What a further window adds (tower.cjs), beside its actions: the status line an action writes to, how it reads when open,
// what else an action's result says.
const further = { status: () => null, look: () => null, tell: () => ({}) };
const inApothecary = () => shown("apothecary-modal");
const offered = {
  buy: () => inApothecary() ? inside("apothecary", 'menu === "potions" ? [...standingPotions(), ...stock().potions] : stock().ingredients') : inside("shop", "stockFor(place)[kind]"),
  "buy-recipe": () => inside("apothecary", "offeredRecipes().map(id => ({ id }))"),
  sell: () => inApothecary() ? inside("apothecary", "layout().sellableEntries(sellable)") : inside("shop", "sellableInventory()"),
  "choose-recipe": () => run("alchemy.known.map(id => ({ id }))"),
  put: () => run("[...new Set(inventory)].filter(AlchemyRules.isIngredientId).map(id => ({ id }))"),
};
offered["sell-all"] = offered.sell;
// A click on a button only if the window shows it, else NOTHING.
const NOTHING = { nothing: true };
function press(id, key, value) {
  const name = "data-" + key.replace(/[A-Z]/g, letter => "-" + letter.toLowerCase());
  if (!town.html(id).includes(value ? `${name}="${value}"` : name)) return NOTHING;
  click(id, { [key]: value });
}
/** The four actions of an anvil that lies in this element, its lists in that one. */
const anvil = (stage, list) => ({
  lay({ owner = "player", id }) {
    if (/data-reforge-clear/.test(town.html(stage))) click(stage, { reforgeClear: "" });
    if (!/aria-pressed="true"/.test(town.html(stage))) press(stage, "reforgeSlot", "");
    if (id) return press(list, "reforgePiece", owner + "|" + id);
  },
  part({ index, maker, material }) {
    press(stage, "reforgePart", String(index));
    if (maker) return press(list, "reforgeChoose", [index, maker, material].join("|"));
  },
  reforge: () => click(stage, { id: "reforge-button" }),
  lift: () => click(stage, { reforgeClear: "" }),
});
const ACTIONS = {
  open: ({ shop }) => run(shop === "apothecary" ? "Apothecary.open()" : `Shop.open(${json(shop)})`),
  close: () => run(inApothecary() ? "Apothecary.close()" : "Shop.close()"),
  menu: ({ to }) => inApothecary() ? run(`Apothecary.setMenu(${json(to)})`) : click(`shop-${to}-mode`),
  buy: ({ id }) => inApothecary() ? click("apothecary-list", { apothecaryBuy: id }) : click("shop-stock-list", { buyItem: id }),
  "buy-carriage": () => click("shop-stock-list", { buyCarriage: "" }),
  "buy-recipe": ({ id }) => click("apothecary-list", { apothecaryRecipe: id }),
  sell: ({ id }) => inApothecary() ? click("apothecary-list", { apothecarySell: id }) : click("shop-stock-list", { sellItem: id }),
  "sell-all": ({ id }) => inApothecary() ? click("apothecary-list", { apothecarySellAll: id }) : click("shop-stock-list", { sellAllItem: id }),
  "sell-rest": () => click("shop-sell-unfavorited"),
  put: ({ id }) => click("apothecary-cauldron", { cauldronAdd: id }),
  take: ({ box }) => click("apothecary-cauldron", { cauldronSlot: String(box) }),
  clear: () => click("apothecary-cauldron", { cauldronClear: "" }),
  "choose-recipe": ({ id }) => click("apothecary-list", { apothecaryPick: id }),
  brew: () => click("apothecary-cauldron", { cauldronBrew: "" }),
  collect: () => click("apothecary-cauldron", { cauldronCollect: "" }),
  ...anvil("shop-detail", "shop-stock-list"),
  use: ({ id, on = "player" }) => run(`usePotionOutsideBattle(${json(id)}, ${json(on)})`),
  favourite: ({ id }) => run(`toggleItemFavorite(${json(id)})`),
  rest: () => inside("map", "rest()"),
  camp: () => inside("map", "camp()"),
  wait: ({ minutes }) => run(`advanceWorldTime(${minutes})`),
  go: ({ region, settlement }) => { travel(region, settlement); run("saveCharacter()"); },
  level: ({ to, attributes }) => run(`level = ${to};${attributes ? ` stats = ${json(attributes)};` : ""} saveCharacter();`),
  hurt: ({ hp, mana }) => run(`currentHp = ${hp}; currentMana = ${mana}; saveCharacter();`),
  spend: ({ silver }) => run(`currencies = ShopRules.walletFromValue(${silver}); saveCharacter();`),
  // The start reads the spells' file after the save (applySpellsText), which drops the known ones it doesn't have.
  load: () => { town.restart(); run("applyCharacter(normalizeCharacter(JSON.parse(localStorage.getItem(STORAGE_KEY)))); { const text = loadedSpellText; loadedSpellText = null; applySpellsText(text, 'automatic'); }"); },
};
const PACK = "q:#inventory-status";   // app.js finds it by a selector, which the stand-in page keeps apart
const STATUS = { use: PACK, favourite: PACK, rest: "map-status", camp: "map-status" };

function act(action) {
  if (!ACTIONS[action.do]) throw new Error("no action " + action.do);
  if (action.pick !== undefined) {
    const list = offered[action.do](action);
    if (!list.length) return NOTHING;
    action = { ...action, id: list[action.pick % list.length].id };
  }
  const status = element(further.status(action) || STATUS[action.do] || (inApothecary() || action.shop === "apothecary" ? "apothecary-status" : "shop-status"));
  status.textContent = ""; status.className = "";
  town.answer(!action.no);
  if (ACTIONS[action.do](action) === NOTHING) return NOTHING;
  const asked = town.asked(), said = status.textContent;
  return { ...(action.pick !== undefined ? { id: action.id } : {}), ...(asked.length ? { asked: asked.join("\n") } : {}), ...(said ? { said } : {}), ...(/is-error/.test(status.className) ? { refused: true } : {}), ...further.tell(action) };
}

/** Plays a visit (above). */
async function play(visit) {
  await town.ready();
  const max = begin(visit);
  let known = read(STATE);
  const output = { start: { max, ...Object.fromEntries(Object.entries(known).filter(([, value]) => value && Object.keys(value).length !== 0 || value > 0)) }, steps: [] };
  for (const action of visit.actions || []) {
    const result = action.do !== "look" ? act(action) : action.at === "map" ? lookAtMap() : further.look(action) || (inApothecary() ? lookAtApothecary() : lookAtShop()), draws = town.traced(), now = read(STATE);
    output.steps.push({ ...(draws.length ? { draws } : {}), ...result, ...changes(known, now) });
    known = now;
  }
  return output;
}

module.exports = { ...town, play, begin, travel, STATE, SHELVES, ACTIONS, MAP_BUTTONS, NOTHING, offered, further, anvil, press, rows, list, note, between, button, shown };
