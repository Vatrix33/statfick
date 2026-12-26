"use strict";
/* Visits to the old Magic Tower and the Institute of Magic (GM7 step A2), over visit.cjs: the same plain data, the same
   results, with the window of magic-tower.js, the spell book and the companions' spells beside the shops. The Dev Mode is
   off unless a visit says "dev": true.

   A visit also has: the hero's and a companion's "spells" (known ones, by id); the "place" ["mirrormere-basin",
   "institute-of-magic"]; on the Institute's shelves "tower", "clothing" and "spells"; "early": [0.05, …], the draws right
   after the spells of the first stock that is made (is there one learned early, its tier, its place there, is a Tier 10 let
   through); "again": [1, …], which of the staffs, wands and clothes (counted from 0 as they are drawn) get the draws of the
   piece before them once more.

   The actions, "pick": n in place of an id as in visit.cjs:
     open shop: also tower, institute; what was open before is shut
     menu to: casters, spells, runes, fitting, sell; at the Institute casters, clothing, spells, fitting, reforge
     buy id (a staff, a wand, clothing), learn id, buy-rune id ("cinder"), sell id, sell-all id, sell-rest
     point id (at a row: what the panel, or the small window beside the circle's list, says of it, as "detail"; with
     at "book" at a row of the spell book, whose panel a look at the book then reads)
     choose id (the circle's middle clicked, this piece chosen where the list has it; without id the list stays open)
     slot index (an empty or a placed one clicked, counted without the fitted ones), place id slot (that slot clicked
     first, if given; this rune chosen where the list has it), fit, remove (all of the piece's runes)
     lay, part, reforge, lift (the Institute's anvil)
     unlearn id, use-spell id (in the spell book), teach id owner, unlearn id owner (on a companion's sheet)
     look, also at "map", "book" and "companion-1" (what is known and what is offered there)
     busy by: "encounter" (one waits on the map), "battle" (one is fought) or "journey" (the hero travels), which shut both
     places; without by it is over. Only that it is so counts: a battle's own draws aren't among the results

   What changed also has "spells" (known now), and among the stock the Institute's "clothing". */
const town = require("./visit.cjs");
const { element, texts, inside, run, json: read, click, shown, press, between, rows, ACTIONS, NOTHING, offered, further } = town;
const json = JSON.stringify;

/* What the page has beside the scripts: the pictures, which aren't results, the map button's own text, and the spell book's
   rows, whose buttons the old game binds one by one after writing them. */
if (!town.context.ForgeArt) town.context.ForgeArt = new Proxy({}, { get: () => () => "" });
element("map-institute").textContent = "Institute of Magic";
const book = town.context.document.querySelector("#known-spells-list");
let bound = {};
book.querySelectorAll = selector => {
  bound = {};
  return selector !== ".spell-entry" ? [] : [...String(book.innerHTML).matchAll(/<article[^>]* data-spell-id="([^"]*)"/g)].map(([, id]) => ({
    dataset: { spellId: id }, addEventListener: (type, handler) => { if (type === "mouseenter") bound[id + "point"] = handler; },
    querySelector: part => ({ addEventListener: (type, handler) => { if (type === "click") bound[id + part] = handler; } }),
  }));
};
const inBook = part => {
  run('spellbookModal.hidden = false; spellTypeFilter = "all"; renderKnownSpells();');
  try { return part(); } finally { run("spellbookModal.hidden = true;"); }
};
const fromBook = button => ({ id }) => inBook(() => { if (!bound[id + button]) return NOTHING; bound[id + button](); });
/** A companion's sheet, open while its part runs. */
const onSheet = (owner, part) => {
  inside("companions", `modal.hidden = false; selectedId = ${json(owner)}; render(true);`);
  try { return part(); } finally { inside("companions", "modal.hidden = true;"); }
};

/** What the hero is busy with (the action of that name), with an enemy the tests know. */
const ENEMY = ["forest-orc-level-8", "Forest Orc"];
function busy(by) {
  town.inBattle("if (battle) { battle.active = false; battle = null; }");
  inside("map", `travelling = ${by === "journey"}`);
  run(`worldState.pendingEncounter = ${by === "encounter" ? json({ zone: "Plains", enemies: [ENEMY[1]], objective: null, sparkling: [] }) : null}`);
  if (by === "battle" && !town.start([ENEMY[0]])) throw new Error("no battle");
  if (by && !its("Boolean(blocked())")) throw new Error("not busy with " + by);
}

const MODAL = "magic-tower-modal", LIST = "magic-tower-list", DETAIL = "magic-tower-detail", CIRCLE = "magic-tower-circle";
town.screen("magic-tower", [MODAL, LIST, DETAIL, "magic-tower-sell-unfavorited"],
  'modal.hidden = true; venue = "tower"; anvil = null; place = null; menu = "casters"; previewId = null; centerId = null; pending = []; choosing = null; spellDetailPanel.innerHTML = "";');
town.MAP_BUTTONS.push("magic-tower", "institute");

const inTower = () => shown(MODAL), its = code => inside("magic-tower", code);
const menu = () => its("menu");
/** A click on a button that one of the window's elements shows; the window hears it as a whole. */
function pressIn(id, key, value = "") {
  const name = "data-" + key.replace(/[A-Z]/g, letter => "-" + letter.toLowerCase());
  if (!town.html(id).includes(value ? `${name}="${value}"` : name)) return NOTHING;
  click(MODAL, { [key]: value });
}

/* ---------- The actions: the window's own, or the shops' while it is shut ---------- */
const shops = { ...ACTIONS }, counted = { ...offered };
const own = (action, its) => given => inTower() ? its(given) : action(given);
const anvil = town.anvil(DETAIL, LIST);
Object.assign(ACTIONS, {
  open(given) {
    if (inTower()) run("MagicTower.close()");
    if (!["tower", "institute"].includes(given.shop)) return shops.open(given);
    if (shown("shop-modal")) run("Shop.close()");
    if (shown("apothecary-modal")) run("Apothecary.close()");
    run(`MagicTower.open(${json(given.shop)})`);
  },
  close: own(shops.close, () => run("MagicTower.close()")),
  menu: own(shops.menu, ({ to }) => { click(MODAL, { towerMenu: to }); if (menu() !== to) return NOTHING; }),
  buy: own(shops.buy, ({ id }) => click(MODAL, { towerBuyCaster: id })),
  learn: ({ id }) => click(MODAL, { towerLearn: id }),
  "buy-rune": ({ id }) => click(MODAL, { towerBuyRune: id }),
  sell: own(shops.sell, ({ id }) => click(MODAL, { sellItem: id })),
  "sell-all": own(shops["sell-all"], ({ id }) => click(MODAL, { sellAllItem: id })),
  "sell-rest": own(shops["sell-rest"], () => click("magic-tower-sell-unfavorited")),
  point({ id, at }) {
    if (at === "book") return fromBook("point")({ id });
    if (menu() === "fitting") its(`showPopup(${json(id)}, { getBoundingClientRect: () => ({ left: 0, top: 0, right: 0, bottom: 0 }) })`);
    else its(`preview(${json(id)})`);
  },
  choose({ id }) {
    if (its("choosing") !== "items") pressIn(CIRCLE, "towerCenter");
    if (id) return pressIn(LIST, "towerChoose", id);
  },
  slot: ({ index }) => pressIn(CIRCLE, "towerSlotIndex", String(index)),
  place({ id, slot }) {
    if (slot !== undefined && its("choosing?.slot") !== slot && pressIn(CIRCLE, "towerSlotIndex", String(slot)) === NOTHING) return NOTHING;
    return pressIn(LIST, "towerPlace", id);
  },
  fit: () => pressIn(CIRCLE, "towerFit"),
  remove: () => pressIn(CIRCLE, "towerRemoveAll"),
  ...Object.fromEntries(Object.entries(anvil).map(([name, its]) => [name, own(shops[name], its)])),
  unlearn: ({ id, owner }) => owner ? onSheet(owner, () => press("companion-sheet", "compUnlearn", id)) : fromBook(".spell-unlearn-button")({ id }),
  "use-spell": fromBook(".spell-use-button"),
  busy: ({ by }) => busy(by),
  teach: ({ id, owner }) => onSheet(owner, () => { element("companion-spell-choice").value = id; click("companion-sheet", { id: "companion-learn-spell" }); }),
});
const ids = code => its(`(${code}).map(id => ({ id }))`);
Object.assign(offered, {
  buy: () => inTower() ? its('(menu === "clothing" ? stock().clothing : stock().tower)') : counted.buy(),
  learn: () => ids("stock().spells"),
  "buy-rune": () => ids("F.RUNE_IDS"),
  sell: () => inTower() ? its("layout().sellableEntries(isRune)") : counted.sell(),
  "sell-all": () => offered.sell(),
  choose: () => its("slottedItems().map(({ item }) => item)"),
  place: () => ids("centerItem() ? applicableRunes(centerItem()) : []"),
  unlearn: ({ owner }) => run(owner ? `companions.find(entry => entry.id === ${json(owner)}).character.knownSpells.map(id => ({ id }))` : "knownSpells.map(id => ({ id }))"),
});
const BOOK = "q:#spellbook-status", ELSEWHERE = { unlearn: BOOK, "use-spell": BOOK, teach: "companion-status" };
further.status = action => action.owner && ["unlearn", "teach"].includes(action.do) ? "companion-status" : ELSEWHERE[action.do]
  || (["use", "favourite", "rest", "camp"].includes(action.do) ? null : action.shop === "tower" || action.shop === "institute" || inTower() && action.do !== "open" ? "magic-tower-status" : null);
further.tell = action => action.do !== "point" || action.at === "book" ? {} : { detail: texts(menu() === "fitting" ? element("magic-tower-popup").innerHTML : town.html(DETAIL)) };

/* ---------- How it reads ---------- */
// A row's own line under its name: a rune's effects, how many of a piece's slots are filled.
const extras = html => [...html.matchAll(/<article[\s\S]*?<\/article>/g)].map(([row]) => between(row, /tower-rune-effects">([\s\S]*?)<\/span>/) || row.match(/magic-tower-glyphs" aria-label="([^"]*)"/)?.[1]);
const label = (tag, attribute) => texts(tag.match(new RegExp(attribute + '="([^"]*)"'))?.[1] || "").join(" ");
const act = (html, attribute) => {
  const found = html.match(new RegExp(`<button[^>]*${attribute}([^>]*)>([\\s\\S]*?)</button>`));
  return found && { text: texts(found[2]).join(" "), ...(/ disabled/.test(found[1]) ? { off: true } : {}) };
};
function circle(html) {
  const slots = [...html.matchAll(/<(?:div|button)[^>]*class="rune-slot([^"]*)"[^>]*>/g)], choosing = slots.findIndex(([, kind]) => /is-choosing/.test(kind));
  return { middle: label(html.match(/<button[^>]*data-tower-center[^>]*>/)[0], "aria-label"), caption: texts(html.match(/<p class="rune-circle-caption[\s\S]*?<\/p>/)[0]),
    slots: slots.map(([tag]) => label(tag, "title")), ...(choosing >= 0 ? { choosing } : {}), remove: act(html, "data-tower-remove-all"), fit: act(html, "data-tower-fit") };
}
function look(action) {
  if (action.at === "book") return inBook(() => ({ book: /<article/.test(book.innerHTML) ? [...book.innerHTML.matchAll(/<article[\s\S]*?<\/article>/g)].map(([row]) => ({
    name: between(row, /spell-entry-name">([\s\S]*?)<\/span>/), about: between(row, /spell-entry-meta">([\s\S]*?)<\/span>/), use: !/ disabled/.test(row) })) : texts(book.innerHTML).join(" "),
    ...(run("spellDetailPanel.innerHTML") ? { detail: texts(run("spellDetailPanel.innerHTML")) } : {}) }));
  if (action.at) return onSheet(action.at, () => {
    const html = town.html("companion-sheet"), known = html.match(/Known repertoire[\s\S]*?companion-transfer/)[0], learn = html.match(/<button[^>]*id="companion-learn-spell"([^>]*)>/)[1];
    return { known: [...known.matchAll(/<article[\s\S]*?<\/article>/g)].map(([row]) => texts(row).slice(0, 3)), offered: [...html.match(/<select id="companion-spell-choice">([\s\S]*?)<\/select>/)[1].matchAll(/<option value="([^"]+)">([^<]*)</g)].map(([, id, text]) => [id, texts(text).join(" ")]),
      ...(/disabled/.test(learn) ? { off: true, title: label(learn, "title") } : {}) };
  });
  if (!inTower()) return shown("shop-modal") || shown("apothecary-modal") ? null : { shut: true };
  const read = { title: texts(town.html("magic-tower-title")).join(" "), eyebrow: town.text("magic-tower-eyebrow"), menus: its("VENUES[venue].menus"), description: town.text("magic-tower-description"),
    refresh: town.text("magic-tower-refresh"), purse: town.text("magic-tower-purse"), list: town.text("magic-tower-list-title") };
  const html = town.html(LIST), more = extras(html), shelf = /<article/.test(html) ? { rows: rows(html).map((row, at) => more[at] ? { ...row, extra: more[at] } : row) } : { empty: texts(html).join(" ") };
  if (menu() === "reforge") return { ...read, anvil: texts(town.html(DETAIL)), ...shelf };
  if (menu() === "fitting") return { ...read, ...shelf, circle: circle(town.html(CIRCLE)) };
  return { ...read, ...shelf, note: town.note(town.html(DETAIL)), ...(menu() === "sell" ? { sellRest: town.button("magic-tower-sell-unfavorited") } : {}) };
}
further.look = look;

/** Plays a visit (above). */
async function play(visit) {
  await town.ready();
  busy();
  let early = visit.early, forged = 0;
  if (visit.again) town.beforeEach((name, trace) => { if (["caster", "clothing"].includes(name) && visit.again.includes(forged++)) town.next(...trace.at(-1)[1]); });
  town.afterEach(name => { if (name === "spells" && early) { town.next(...early); early = null; } });
  try { return await town.play({ dev: false, ...visit }); } finally { town.beforeEach(null); town.afterEach(null); }
}

const INSTITUTE = ["mirrormere-basin", "institute-of-magic"], CASTLE = ["mirrormere-basin", "lakespire"];
module.exports = { ...town, play, begin: visit => { busy(); return town.begin({ dev: false, ...visit }); }, INSTITUTE, CASTLE };
