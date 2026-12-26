// Captures the old towns' windows in the states a player meets (GM6 step B1; Docs/Game/Towns.md, "How it works", "Step B1"):
// the shop window with its anvil, and the Apothecary; and the pack, where potions are drunk (step B5). The game's files run
// unchanged; this script plays them: it makes a hero, stands them in a settlement, opens a shop as the map's button does and
// presses the window's own buttons. What it shares with the other captures of windows, the seeded draws and the clock among
// it, is in window-capture.js. Its own: the pack's line for messages begins empty (it holds what was said last, at first how
// many items were loaded).
// Run by Tools/Scripts/make-town-references.sh.
"use strict";

shut.push(() => {
  if (!must("#apothecary-modal").hidden) Apothecary.close();
  if (!inventoryModal.hidden) press("#inventory-modal .modal-close");
});

const SHOP = "#shop-stock-list", SHELF = "#apothecary-list";
const entry = id => `[data-shop-entry="${id}"]`;
const tab = mode => press(`#shop-${mode}-mode`);
const menu = name => press(`[data-apothecary-menu="${name}"]`);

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
const anvil = (character, how = {}) => shop(how.kind || "blacksmith", character, { ...how, mode: "reforge" });
const put = (...names) => { for (const name of names) press(`[data-cauldron-add="${herb(name)}"]`); };

/* ---------------- The states ---------------- */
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

const townCapture = () => windowCapture(STATES);
