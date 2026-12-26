"use strict";
/* The old towns in plain Node (GM6 step A1), over ../battle/kit.cjs: adds the map, the shops, the anvil, the Apothecary
   and the companions to the scripts it loads, in the page's order.

     const town = require("./kit.cjs");
     await town.ready();                                    // the data files read, Math.random replaced
     town.run("Shop.open('blacksmith')");                   // the page's global scope
     town.inside("shop", "buyItem('…')");                   // a script's closure: map, shop, reforge, apothecary, companions
     town.click("shop-stock-list", { buyItem: "…" });       // the page's own click handler of that element, given a button
                                                            // with these data attributes (or an id: { id: "reforge-button" })
     town.text("shop-status");                              // an element's text
     town.restart();                                        // the game shut and opened again: the scripts' own state is new
     town.asked();                                          // what the page asked to confirm since the last look
     town.answer(false);                                    // … and what it is answered (yes until told otherwise)
     town.traced();                                         // the draws since the last look, by what took them */
const battle = require("../battle/kit.cjs");
const { context, run, add, inside } = battle;

// The elements whose clicks the modules give; their handlers are kept as the scripts add them.
const CLICKED = ["shop-stock-list", "shop-detail", "shop-buy-mode", "shop-sell-mode", "shop-reforge-mode", "shop-sell-unfavorited", "apothecary-list", "apothecary-cauldron", "companion-sheet"];
const handlers = new Map();
const element = id => context.document.getElementById(id);
const keepClicks = id => { element(id).addEventListener = (type, handler) => {
  if (type === "click") handlers.set(id, [...(handlers.get(id) || []), handler]);
}; };
CLICKED.forEach(keepClicks);
for (const name of ["map-ink", "map-terrain", "map-regions", "map-continent"]) add(name, false);   // the map's drawing, which map.js names
for (const name of ["map", "shop", "reforge", "apothecary", "companions"]) add(name);

/** What a script's closure keeps while the game runs, as after a start: windows shut, the anvils (which each add their own
    clicks) not made yet, the cauldron empty. */
const own = new Map(handlers);
function restart() {
  for (const id of CLICKED) handlers.set(id, own.get(id) || []);
  inside("shop", 'modal.hidden = true; mode = "buy"; previewId = null; for (const key of Object.keys(anvils)) delete anvils[key];');
  inside("apothecary", 'modal.hidden = true; menu = "potions"; previewId = null; slots = [null, null, null]; result = null;');
  for (const [name, code] of more) inside(name, code);
}
/** One more of the page's screens (tower.cjs), asked for before ready: its script loaded, the clicks of these elements kept,
    and the code that makes what its closure keeps as after a start. */
const more = [];
function screen(name, clicked, code) {
  clicked.forEach(keepClicks);
  add(name);
  CLICKED.push(...clicked);
  for (const id of clicked) own.set(id, handlers.get(id));
  more.push([name, code]);
}

const attribute = key => "data-" + key.replace(/[A-Z]/g, letter => "-" + letter.toLowerCase());
function click(id, { id: own, ...dataset } = {}) {
  const target = {
    id: own, dataset, disabled: false, hasAttribute: name => Object.keys(dataset).some(key => attribute(key) === name),
    closest: selector => selector === "button" || own && selector === "#" + own || Object.keys(dataset).some(key => selector === "[" + attribute(key) + "]") ? target : null,
  };
  for (const handler of handlers.get(id) || []) handler({ target, preventDefault() {} });
}

let questions = [], reply = true;
context.confirm = question => { questions.push(question); return reply; };

/* Which draws were whose: each call of these functions that drew, under its name here with its draws, in order; what was
   drawn between them stands under null. Only looked at: the functions are the old game's. */
const clothing = types => (types || []).some(type => context.ForgeRules.ARMORS[type].category === "clothing");
const TRACED = {
  ForgeRules: { generate: ({ casterShare }) => casterShare ? "caster" : "weapon", generateArmor: ({ types }) => clothing(types) ? "clothing" : "armour", generateMasterwork: () => "masterwork" },
  ShopRules: { itemStock: ([first]) => !first?.category ? "recipes" : first.alchemy ? "potions" : "goods", spellStock: () => "spells" },
};
let trace = [], within = false;
const note = name => { const draws = battle.draws(); if (draws.length) trace.push([name, draws]); };
function watch() {
  for (const [rules, names] of Object.entries(TRACED)) for (const [name, label] of Object.entries(names)) {
    const original = context[rules][name];
    context[rules][name] = (...args) => {
      if (within) return original(...args);
      note(null);
      before?.(label(args[0]), trace);
      within = true;
      try { return original(...args); } finally { within = false; note(label(args[0])); after?.(label(args[0])); }
    };
  }
}
let before = null, after = null;
let watching = null;
const ready = () => watching ||= battle.ready().then(watch);

const unescape = text => text.replace(/&lt;/g, "<").replace(/&gt;/g, ">").replace(/&quot;/g, '"').replace(/&#39;/g, "'").replace(/&amp;/g, "&");
/** A markup's texts, one for each element that has one, drawings left out. */
const texts = html => String(html).replace(/<svg[\s\S]*?<\/svg>/g, "").split(/<[^>]*>/).map(text => unescape(text).replace(/\s+/g, " ").trim()).filter(Boolean);

module.exports = {
  ...battle, ready, restart, screen, click, element, texts,
  text: id => element(id).textContent, html: id => element(id).innerHTML,
  json: code => JSON.parse(run("JSON.stringify(" + code + ")") ?? "null"),
  asked: () => questions.splice(0), answer: value => { reply = value; },
  traced: () => { note(null); return trace.splice(0); },
  /** Called before each of those calls with its name and what was traced so far (a case that repeats draws). */
  beforeEach: hook => { before = hook; },
  /** Called after each of them with its name (a case that says what is drawn next). */
  afterEach: hook => { after = hook; },
};
