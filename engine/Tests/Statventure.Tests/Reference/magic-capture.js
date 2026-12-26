// Captures the old game's windows of magic in the states a player meets (GM7 step C1; Docs/Game/Magic.md, "How it works",
// "Step C1"): the Magic Tower with its rune circle, the Institute of Magic with its anvil, the spell book with Dev Mode's
// catalogue, a companion's spells, and the twelve Tier 10 scenes. The game's files run unchanged; this script plays them:
// it makes a hero, stands them in a castle city or on the Institute's island, opens a window as its button does and presses
// the window's own buttons. What it shares with the other captures of windows, the seeded draws and the clock among it, is
// in window-capture.js. Its own:
//   - what the spell book keeps when it is shut, its filter, its message and the details last pointed at, begins as in a
//     game just started, and so do the open parts of a companion's sheet;
//   - a Tier 10 scene stands at 45 % of its 1.9 s, its animations on but held there, and doesn't end by itself.
// Run by Tools/Scripts/make-magic-references.sh.
"use strict";

const NOTHING_POINTED = spellDetailPanel.innerHTML;
shut.push(() => {
  TierTenCinematics.stop();
  if (!must("#magic-tower-modal").hidden) MagicTower.close();
  must('[data-spell-filter="all"]').click();
  setSpellbookStatus("");
  spellDetailPanel.innerHTML = NOTHING_POINTED;
  if (!spellPicker.hidden) press("#spell-picker .modal-close");
  if (!spellbookModal.hidden) press("#spellbook-modal .modal-close");
  delete must("#companion-sheet").dataset.companionId;
});

const LIST = "#magic-tower-list", DETAIL = "#magic-tower-detail", STATUS = "#magic-tower-status", KNOWN = "#known-spells-list";
const row = nth => `${LIST} .shop-row:nth-child(${nth})`;
const ISLAND = ["mirrormere-basin", "institute-of-magic"];

/* ---------------- The windows ---------------- */
function tower(character, { menu = "casters", seed = 4, byKey = false, venue = "tower" } = {}) {
  enter(character, seed);
  MagicTower.open(venue);
  if (must("#magic-tower-modal").hidden) throw new Error("the window stays shut");
  opened(byKey);
  if (menu === "reforge") bind("institute", "add");
  if (menu !== "casters") press(`[data-tower-menu="${menu}"]`);
}
const institute = (character, how) => tower({ ...character, worldState: { ...character.worldState, ...place(...ISLAND) } }, { ...how, venue: "institute" });
function book(character, { byKey = false } = {}) {
  enter(character, 3);
  press("#spellbook-open-button");
  opened(byKey);
}
const pointSpell = id => must(`${KNOWN} [data-spell-id="${id}"]`).dispatchEvent(new MouseEvent("mouseenter"));
// "Use" of a row. Whoever reaches it shows the row's spell on the right: the pointer comes over the row, the keyboard to its name first.
function useSpellOf(id) {
  pointSpell(id);
  press(`${KNOWN} .spell-use-button[data-spell-id="${id}"]`);
}
// Dev Mode's list of every spell, with a name typed into its search.
function catalogue(search, more) {
  book(hero({ editingEnabled: true, knownSpells: ["fire-bolt-fire-damage"], ...more }));
  press("#spell-add-button");
  if (!search) return;
  must("#spell-catalogue-search").value = search;
  must("#spell-catalogue-search").dispatchEvent(new Event("input", { bubbles: true }));
}
// A companion's sheet, its part "Training & abilities" unfolded and scrolled to its end, where its spells are.
function companionSpells() {
  // The game keeps the classes in the order their files arrived, which isn't the same in every run, and the sheet shows the first:
  // here they stand as the game lists the files.
  const listed = definition => CLASS_FILES.findIndex(file => file.id === definition.id);
  classCatalog.sort((a, b) => listed(a) - listed(b));
  enter(hero({ companions: mages(), purse: [0, 0, 9] }), 3);
  press("#companions-open-button");
  press('[data-companion-select="companion-mira"]');
  opened(false);
  must("#companion-section-training > summary").click();
  must("#companion-section-training").scrollIntoView({ block: "end" });
  const left = must("#companion-section-training").getBoundingClientRect().bottom - must("#companion-sheet").getBoundingClientRect().bottom;
  if (Math.abs(left) > 1) throw new Error(`the part's end is ${left} px below the sheet's`);
}
// The game's own play, with the timer that ends it left out, and every animation of the scene held at one moment. The page
// behind has no scrollbar here, as under an open window: the scene alone has none either, and would lie 5 px further right.
function vignette(id) {
  enter(hero(), 3);
  must("#statventure-freeze").textContent = FREEZE.replace("*, *::before, *::after", ":not(.tier10-cinematic, .tier10-cinematic *), :not(.tier10-cinematic, .tier10-cinematic *)::before, :not(.tier10-cinematic, .tier10-cinematic *)::after") + " body { overflow: hidden !important; }";
  const wait = window.setTimeout;
  window.setTimeout = () => 0;
  try { if (!TierTenCinematics.play(getSpell(id), "Ser Alrik")) throw new Error("no scene for " + id); } finally { window.setTimeout = wait; }
  const animations = document.getAnimations();
  if (animations.length !== 6) throw new Error(animations.length + " animations, not 6");
  for (const animation of animations) { animation.pause(); animation.currentTime = 855; }
}

/* ---------------- Who comes, with what ---------------- */
const withRunes = (id, ...runes) => runes.reduce((fitted, rune) => { const next = ForgeRules.withRune(fitted, rune); if (!next) throw new Error(`no ${rune} into ${fitted}`); return next; }, id);
const rune = name => "rune-" + name;
// What has slots at level 85 and below: a sword with a rune in one of its three, armour with two empty ones, two bows alike,
// an axe with its only slot full, a robe with both full. A dagger and a staff have none.
const blade = () => withRunes(forged("longsword", 10, 85), "cinder"), plate = () => forged("full-plate", 9, 85);
const pieces = () => [...some(2, forged("compoundbow", 1, 60)), withRunes(forged("greataxe", 10, 45), "vital-hit"), withRunes(forged("robe", 4, 85), "day", "wit"), forged("dagger", 8), forged("staff", 1)];
const stones = () => [...some(2, rune("heft")), rune("precision"), rune("muscle"), rune("heart"), rune("humidity"), rune("day")];
const smith = ({ worn = {}, ...more } = {}) => hero({ level: 85, purse: [0, 0, 12], worn: { primaryHand: blade(), armor: plate(), ...worn }, pack: [...pieces(), ...stones()], ...more });
const seller = more => hero({ pack: [...some(3, rune("heft")), ...some(2, rune("cinder")), rune("day"), rune("muscle"), forged("dagger", 8)], favorites: [rune("cinder")], ...more });
// Spells of every element, several tiers and both kinds, a summon among them, in the order learnt.
const REPERTOIRE = ["fire-bolt-fire-damage", "lesser-heal-holy-support", "mana-needle-basic-damage", "summon-juvenile-wolf-nature-summon", "frost-shard-ice-damage", "chain-lightning-lightning-damage", "gale-step-wind-support",
  "stone-bastion-earth-support", "mending-current-water-support", "hemorrhage-lance-blood-damage", "spellstop-dark-support", "soul-rend-death-damage", "control-weather-wind-support", "the-first-flame-fire-damage"];
const mage = more => hero({ knownSpells: REPERTOIRE, currentMana: 40, ...more });
const mages = () => party().map((member, i) => ({ ...member, character: { ...member.character, currentHp: 233, knownSpells: i ? [] : ["fire-bolt-fire-damage", "lesser-heal-holy-support", "summon-juvenile-wolf-nature-summon"] } }));
const scholar = more => hero({ purse: [0, 0, 9], pack: [forged("staff", 1), ...some(2, forged("wand", 5)), forged("dagger", 8)], ...more });
const wandBearer = () => [companion("companion-mira", "Mira Fenwick", "female", "elf", { primaryHand: forged("wand", 6, 28), armor: forged("robe", 1, 28) })];

/* ---------------- What is done in the rune circle ---------------- */
const centre = () => press("[data-tower-center]"), slot = index => press(`[data-tower-slot-index="${index}"]`);
function fitting(character, id, options) {
  tower(character, { menu: "fitting", ...options });
  if (!id) return;
  centre();
  press(`[data-tower-choose="${id}"]`);
}
function placeRunes(...names) { names.forEach((name, i) => { slot(i); press(`[data-tower-place="${name}"]`); }); }

// The Tier 10 scenes, by the name each has in tier10-cinematics.js.
const SCENES = {
  axiom: "axiom-unbound-basic-damage", flame: "the-first-flame-fire-damage", ocean: "ocean-without-shores-water-support", bastion: "worldheart-bastion-earth-support",
  sky: "crown-of-the-open-sky-wind-damage", winter: "the-unending-winter-ice-damage", storm: "judgment-of-the-storm-king-lightning-damage", dawn: "genesis-dawn-holy-damage",
  eclipse: "eventide-absolute-dark-damage", worldseed: "worldseed-miracle-nature-support", bloodsun: "blood-sun-apotheosis-blood-damage", silence: "silence-at-the-end-death-damage",
};

/* ---------------- The states ---------------- */
const STATES = {
  // The Magic Tower: Staffs & Wands, Spells, Runes. (A spell of tier 10 is on one shelf in seventy; seed 163 has one.)
  "tower-casters": () => { tower(hero()); count(LIST, 6); says("#magic-tower-eyebrow", "ALDERKEEP · MAGIC TOWER"); },
  "tower-casters-dark": () => { tower(hero({ darkMode: true }), { byKey: true }); point(row(3)); if (!document.activeElement.matches(".modal-close:focus-visible")) throw new Error("no ring on ×"); },
  "tower-casters-poor": () => { tower(hero({ purse: [5, 0, 0] })); if (document.querySelector(LIST + " button:not(:disabled)")) throw new Error("something can be paid"); says(LIST, "Cannot afford"); },
  "tower-casters-bought": () => { tower(hero()); press(LIST + " [data-tower-buy-caster]:not(:disabled)"); says(LIST, "Sold out"); says(STATUS, "purchased for"); },
  "tower-casters-small": [() => { tower(hero()); }, SMALL],
  "tower-spells": () => { tower(hero(), { menu: "spells" }); count(LIST, 12); says(DETAIL, "Price"); },
  "tower-spells-end": () => { tower(hero(), { menu: "spells" }); toEnd(LIST); point(row(12)); },
  "tower-spells-poor": () => { tower(hero({ purse: [5, 0, 0] }), { menu: "spells" }); if (document.querySelector(LIST + " button:not(:disabled)")) throw new Error("something can be paid"); },
  "tower-spells-learned": () => { tower(hero(), { menu: "spells" }); press(row(2) + " [data-tower-learn]"); says(STATUS, "learned for"); says(row(2), "Known"); says(DETAIL, "Already known"); },
  "tower-spells-mythical-dark": () => { tower(hero({ level: 90, purse: [0, 0, 9], darkMode: true }), { menu: "spells", seed: 163 }); says(row(5), "Tier 10 · Mythical"); point(row(5)); says(DETAIL, "Worldheart Bastion"); },
  "tower-spells-narrow": [() => { tower(hero(), { menu: "spells" }); }, NARROW],
  "tower-runes": () => { tower(hero({ pack: [rune("muscle"), ...some(2, rune("brain"))] }), { menu: "runes" }); count(LIST, 24); says(row(1), "×1 owned"); says(row(3), "×2 owned"); },
  "tower-runes-details": () => { tower(hero(), { menu: "runes" }); must(row(20)).scrollIntoView({ block: "center" }); point(row(20)); says(row(20), "Cannot afford"); toEnd(DETAIL); },
  "tower-runes-bought": () => { tower(hero({ purse: [0, 0, 9] }), { menu: "runes" }); press(row(2) + " [data-tower-buy-rune]"); says(STATUS, "bought for"); says(row(2), "×1 owned"); says(DETAIL, "×1 in your pack"); },

  // Its rune circle.
  "fitting-empty": () => { fitting(smith()); says(LIST, "Click the field in the middle of the circle"); },
  "fitting-pieces": () => { fitting(smith()); centre(); count(LIST, 5); says(LIST, "×2"); point(row(1)); says("#magic-tower-popup", "Empty rune slot"); says("#magic-tower-popup", "Equipped"); },
  "fitting-pieces-dark": () => { fitting(smith({ darkMode: true })); centre(); point(row(5)); },
  "fitting-none": () => { fitting(hero()); centre(); says(LIST, "None of your forged weapons or armor has a rune slot."); },
  "fitting-piece": () => { fitting(smith(), blade()); says("#magic-tower-circle", "1 of 3 rune slots fitted"); says("#magic-tower-circle", "Remove all runes"); },
  "fitting-runes": () => { fitting(smith(), blade()); slot(0); says("#magic-tower-list-title", "Runes for this slot"); count(LIST, 4); point(row(1)); },
  "fitting-runes-armor-dark": () => { fitting(smith({ darkMode: true }), plate()); slot(1); count(LIST, 6); },
  "fitting-norune": () => { fitting(smith({ pack: [...pieces(), rune("humidity"), rune("day")] }), blade()); slot(1); says(LIST, "You own no rune that fits this slot."); },
  "fitting-placed": () => { fitting(smith(), blade()); placeRunes("heft", "muscle"); says(".rune-circle-action.is-fit", "Fit 2 runes"); says(STATUS, "Rune of Muscle placed."); },
  "fitting-placed-one": () => { fitting(smith(), blade()); placeRunes("heft"); slot(1); says(".rune-circle-action.is-fit", "Fit rune"); says(LIST, "×1 owned"); },
  "fitting-poor": () => { fitting(smith({ purse: [10, 0, 0] }), blade()); placeRunes("heft", "muscle"); off(".rune-circle-action.is-fit"); off(".rune-circle-action.is-remove"); },
  "fitting-fitted": () => { fitting(smith(), blade()); placeRunes("heft", "muscle"); press("[data-tower-fit]"); says(STATUS, "2 runes fitted for 60 Gold. It is now the"); says("#magic-tower-circle", "Choose a piece"); },
  "fitting-removed": () => { fitting(smith({ worn: { primaryHand: withRunes(blade(), "heft") } }), withRunes(blade(), "heft")); press("[data-tower-remove-all]"); asks("Remove all 2 runes from the"); says(STATUS, "2 runes were removed for"); says("#magic-tower-circle", "0 of 3 rune slots fitted"); },
  "fitting-small": [() => { fitting(smith(), blade()); placeRunes("heft"); }, SMALL],
  "fitting-narrow": [() => { fitting(smith(), blade()); placeRunes("heft"); }, NARROW],

  // Sell Runes.
  "tower-sell": () => { tower(seller(), { menu: "sell" }); count(LIST, 4); says(LIST, "Sell all (3)"); says("#magic-tower-sell-unfavorited", "Sell all non-favorites ·"); },
  "tower-sell-empty": () => { tower(hero(), { menu: "sell" }); says(LIST, "You carry no runes."); off("#magic-tower-sell-unfavorited"); },
  "tower-sold": () => { STATES["tower-sell"](); press(`[data-sell-item="${rune("heft")}"]`); says(STATUS, "Sold 1 rune for"); if (asked.length) throw new Error("asked"); },
  "tower-sold-copies": () => { STATES["tower-sell"](); press(`[data-sell-all-item="${rune("cinder")}"]`); asks("This rune is favorited. Sell all 2 copies of Rune of Cinder"); says(STATUS, "Sold 2 runes for"); },
  "tower-sold-rest": () => { STATES["tower-sell"](); press("#magic-tower-sell-unfavorited"); asks("Sell all 5 non-favorited runes for"); count(LIST, 1); },
  "tower-sell-small": [() => STATES["tower-sell"](), SMALL],

  // The Institute of Magic: Staffs & Wands, Robes & Clothing, Spells, Rune Fitting.
  "institute-casters": () => { institute(hero()); count(LIST, 6); says("#magic-tower-eyebrow", "MIRRORMERE LAKE · INSTITUTE OF MAGIC"); if (!must('[data-tower-menu="runes"]').hidden) throw new Error("a tab for runes"); },
  "institute-clothing": () => { institute(hero(), { menu: "clothing" }); count(LIST, 7); },
  "institute-clothing-end-dark": () => { institute(hero({ darkMode: true }), { menu: "clothing" }); toEnd(LIST); point(row(7)); says(row(7), "30 Platinum"); says(DETAIL, "Doctor's Orders"); },
  "institute-spells": () => { institute(hero(), { menu: "spells" }); count(LIST, 12); },
  "institute-fitting": () => { institute(smith(), { menu: "fitting" }); centre(); press(`[data-tower-choose="${blade()}"]`); placeRunes("heft"); slot(1); says(LIST, "Fit 30 Gold"); says(".rune-circle-action.is-fit", "24 Gold"); says(".rune-circle-action.is-remove", "2 Platinum · 88 Gold"); },

  // Its anvil.
  "institute-anvil": () => { institute(scholar(), { menu: "reforge" }); says(LIST, "Click the anvil's free slot"); },
  "institute-anvil-pieces": () => { institute(scholar({ companions: wandBearer() }), { menu: "reforge" }); press("[data-reforge-slot]"); count(LIST, 3); says(LIST, "Mira Fenwick · worn"); },
  "institute-anvil-options": () => { institute(scholar(), { menu: "reforge" }); lay(forged("staff", 1)); part(1); if (document.querySelectorAll(LIST + " .reforge-option").length !== 26) throw new Error("not 26 handles"); },
  "institute-anvil-chosen": () => { institute(scholar(), { menu: "reforge" }); lay(forged("staff", 1)); part(1); choose("Elven Birch", "Elven"); part(2); choose("Red Ink", "Institute of Magic"); says(DETAIL, "Becomes"); },
  "institute-reforged": () => { institute(scholar(), { menu: "reforge" }); lay(forged("staff", 1)); part(1); choose("Elven Birch", "Elven"); part(2); choose("Red Ink", "Institute of Magic"); press("#reforge-button"); says(STATUS, "Darkening Diamond Staff was reforged into Igniting Diamond Staff for 36 Gold."); },

  // The spell book.
  "book-empty": () => { book(hero()); says(KNOWN, "No spells learned yet. Visit the Magic Tower of a castle city to learn one."); },
  "book-one": () => { book(hero({ knownSpells: ["fire-bolt-fire-damage"] })); pointSpell("fire-bolt-fire-damage"); says("#spell-detail-panel", "Fire Bolt"); },
  "book-list": () => { book(mage()); if (document.querySelectorAll(KNOWN + " .spell-entry").length !== 14) throw new Error("not 14 spells"); says("#spell-detail-panel", "Hover over a spell"); },
  "book-details": () => { book(mage()); pointSpell("chain-lightning-lightning-damage"); says("#spell-detail-panel", "Chain Lightning"); },
  "book-end": () => { book(mage()); toEnd(KNOWN); pointSpell("the-first-flame-fire-damage"); says("#spell-detail-panel", "Tier 10 · Mythical"); off(`${KNOWN} .spell-use-button[data-spell-id="the-first-flame-fire-damage"]`); },
  "book-dark": () => { book(mage({ darkMode: true }), { byKey: true }); pointSpell("spellstop-dark-support"); },
  "book-damage": () => { book(mage()); press('[data-spell-filter="damage"]'); if (document.querySelectorAll(KNOWN + " .spell-entry").length !== 7) throw new Error("not 7 spells"); },
  "book-none": () => { book(hero({ knownSpells: ["lesser-heal-holy-support"] })); press('[data-spell-filter="damage"]'); says(KNOWN, "No damage spells known."); },
  "book-used": () => { book(mage()); useSpellOf("fire-bolt-fire-damage"); says("#spellbook-status", "Fire Bolt used · "); says("#spell-detail-panel", "Fire Bolt"); },
  "book-refused": () => { book(mage()); useSpellOf("lesser-heal-holy-support"); says("#spellbook-status", "Lesser Heal can only be cast during combat"); says("#spell-detail-panel", "Lesser Heal"); },
  "book-unlearned": () => { book(mage()); pointSpell("fire-bolt-fire-damage"); press('[data-unlearn-spell="fire-bolt-fire-damage"]'); asks("Unlearn Fire Bolt? You will need to learn or purchase it again."); says("#spellbook-status", "Fire Bolt unlearned"); says("#spell-detail-panel", "Hover over a spell"); },
  "book-small": [() => { book(mage()); pointSpell("fire-bolt-fire-damage"); }, SMALL],
  "book-narrow": [() => { book(mage()); pointSpell("fire-bolt-fire-damage"); }, NARROW],
  "book-dev": () => { book(hero({ editingEnabled: true })); says(KNOWN, "Use + to add one from the catalogue."); },
  "book-catalogue": () => { catalogue(); if (document.querySelectorAll("#available-spells-list .available-spell").length !== 380) throw new Error("not 380 spells"); },
  "book-catalogue-search-dark": () => { catalogue("bolt", { darkMode: true }); if (document.querySelectorAll("#available-spells-list .available-spell").length !== 13) throw new Error("not 13 bolts"); },

  // A companion's spells.
  "companion-spells": () => { companionSpells(); says("#companion-sheet", "3 known"); },
  "companion-learn": () => { companionSpells(); press('[data-comp-browse="learn"]'); says("#companion-picker-title", "Learn a spell"); if (document.querySelectorAll("#companion-picker-list button").length !== 12) throw new Error("not 12 spells"); },
  "companion-book": () => { companionSpells(); press('[data-comp-browse="spells"]'); says("#companion-picker-title", "Spell book"); },

  // vignette-axiom to vignette-silence.
  ...Object.fromEntries(Object.entries(SCENES).map(([scene, id]) => ["vignette-" + scene, () => { vignette(id); if (must("#tier10-cinematic").dataset.scene !== scene) throw new Error("another scene"); }])),
};

// The page behind a Tier 10 scene is out of the flat picture, so its own darkness over the page (65 %) is all of it.
const magicCapture = () => windowCapture(STATES, FLAT + " .tier10-cinematic { background: #080b17 !important; }");
