/* The inventory's texts (GM3 step 15, GM3-P35; old-game/scripts/app.js), in the old game's page, each part's markup
   written out as a canonical text (inventoryCanon: every element with its attributes in order, every text with its white
   space runs made one space; a .forged-art box's contents, the old drawn art, left out):
   - "list": renderOwnedItems (4247–4292) for a sheet wearing a gear state, with a filter, the slot the window was opened
     for and Dev Mode: the count of items and the list (the rows with ownedItemActions' buttons, 4220–4231, or the empty
     state);
   - "details": itemDetailMarkup (4490–4537, forgedDetailMarkup 4440–4454, runeDetailMarkup 4540–4550) for each id, on a
     sheet wearing a gear state (the stat rows read the sheet), and the settlements' names a shop offer names;
   - "favourite": toggleItemFavorite (4237–4245) through a row's ★/☆ in the open window: the status line (its text and its
     class), the favourites and the list after;
   - "potions" (GM6 step B5): the list as in "list" with consumables in the pack, for ownedItemActions' other branch, Use
     (4222–4225); and usePotionOutsideBattle (4201–4219) through a row's Use: the status line, HP and Mana, the pack, the
     favourites and the list after.
   The forged ids are made here in Node by the old forge's own generators with seeded draws, so the inputs name them. */
let make = null;

const SLOTS = ["primaryHand", "offHand", "armor", "artifact1", "artifact2"];
const FILTERS = ["all", "weapon", "armor", "artifact", "consumable", "ingredient", "rune"];

// The approval set's pack (Tests/Statventure.Game.Tests/Screens/InventoryScreenFixtures.cs, InventoryItems) on its hero,
// Ser Alrik (SheetHeroes.Played: the played human at Level 30).
const APPROVAL = {
  sheet: {
    race: "human", level: 30, experience: 1650, freePoints: 3, classPoints: 30,
    attributes: { strength: 79, vitality: 75, mind: 39, dexterity: 65, intelligence: 39, wisdom: 49, speed: 54, luck: 54 },
    spentPoints: { strength: 40, vitality: 36, mind: 0, dexterity: 26, intelligence: 0, wisdom: 10, speed: 15, luck: 15 },
    bonuses: { strength: 0, vitality: 0, mind: 0, dexterity: 0, intelligence: 0, wisdom: 0, speed: 0, luck: 0, armor: 0, evasion: 0 },
    hp: 166, mana: 66, purse: { silver: 340, gold: 27, platinum: 1 },
  },
  items: ["weapon-forged-longsword-30-hflum-rtiro-rtpin-s2emp", "weapon-forged-staff-30-cttop1-ctegw-imcyn", "armor-forged-full-plate-30-dwbla-dwboi-hmsca-s1day",
    "armor-forged-buckler-30-rtbir-hmiro-ctboi-s0", "weapon-masterwork-bloody-mary-30-bbmyt-bbmyt-dwlif-s0", "weapon-masterwork-tidepiercer-30-dwmyt-bbmyt-dwlif-s0",
    "weapon-masterwork-winged-hussar-120-rtexi-bbque-hfman-s3", "weapon-forged-longbow-30-rtrei-rtste-rtwoo-s1", "weapon-forged-ballistabow-60-elgma-rtmoo-rtwoo-s2bey",
    "artifact-titans-band-artifact", "artifact-titanfall-artifact-lv40", "key-item-blood-crystal", "rune-muscle", "rune-muscle", "rune-muscle", "artifact-moonlit-reliquary-v2"],
  equipment: { primaryHand: "weapon-forged-longsword-30-hflum-rtiro-rtpin-s2emp", offHand: null, armor: "armor-forged-full-plate-30-dwbla-dwboi-hmsca-s1day",
    artifact1: "artifact-titans-band-artifact", artifact2: null },
  favourites: ["weapon-masterwork-bloody-mary-30-bbmyt-bbmyt-dwlif-s0", "rune-muscle"],
};

const UNKNOWN = ["artifact-moonlit-reliquary-v2", "weapon-forged-nothing-1", "rune-nothing", "key-item-unknown", "mystery", "armor-leather-vest"];

// Every family's ids: forged weapons, staves and wands at three levels, armour and shields at two, the 37 masterworks and
// Exotics, the 85 artifacts, the 5 key items, masterwork artifacts at levels, the 24 rune items, the masterworks'
// templates and the old saves' placeholders (no forged spec: the details' plain weapon and armour), ids nothing loads.
function pool(old, F) {
  const random = make.mulberry32(1515);
  const id = spec => F.encode(spec);
  const weapons = [], armour = [], masterworks = [];
  for (const level of [5, 30, 101])
    for (const type of F.WEAPON_IDS) weapons.push(id(F.generate({ type, level, source: "loot", random, runeFillChance: 0.5, allowVampiric: true })));
  for (const level of [30, 101])
    for (const type of F.ARMOR_IDS) armour.push(id(F.generateArmor({ type, level, source: "loot", random, runeFillChance: 0.5, allowVampiric: true })));
  for (const key of [...F.MASTERWORK_IDS, ...F.EXOTIC_IDS]) masterworks.push(id(F.generateMasterwork({ key, level: F.EXOTIC_IDS.includes(key) ? 120 : 30, random })));
  const artifacts = old.json("objects/artifacts.json").map(item => item.id);
  const levelled = old.json("objects/artifacts.json").filter(item => item.priceRamp || (item.effects || []).some(effect => effect.ramp)).map(item => item.id);
  const keyItems = old.json("objects/key-items.json").map(item => item.id);
  const runes = F.RUNE_IDS.map(F.runeItemId);
  const levels = levelled.flatMap(base => [1, 40, 120].map(level => base + "-lv" + level));
  const templates = [...F.MASTERWORK_IDS, ...F.EXOTIC_IDS].map(F.masterworkTemplateId);
  const placeholders = [...new Set(Object.values(F.LEGACY_ITEMS))];
  return { weapons, armour, masterworks, artifacts, keyItems, runes, levels,
    all: [...weapons, ...armour, ...masterworks, ...artifacts, ...levels, ...keyItems, ...runes, ...templates, ...placeholders, ...UNKNOWN] };
}

// Where a piece is worn, from its id (the old forge's tables; artifacts in either artifact slot): none for the rest.
function slotOf(F, id, artifactSlot) {
  if (id.startsWith("artifact-") && !UNKNOWN.includes(id)) return artifactSlot;
  let spec = null;
  try { spec = F.decode(id); } catch { return null; }
  if (!spec) return null;
  if (F.WEAPONS[spec.type]) return F.buildItem(spec).handed === 2 ? "twoHanded" : "primaryHand";
  if (F.ARMORS[spec.type]) return F.ARMORS[spec.type].category === "shield" ? "offHand" : "armor";
  return null;
}

// A gear state over a pack: some of its pieces worn (a two-handed weapon in both hands), some favourites.
function gearOver(F, g, items) {
  const equipment = Object.fromEntries(SLOTS.map(key => [key, null]));
  for (const id of g.chance(0.8) ? [...new Set(items)] : []) {
    const slot = slotOf(F, id, equipment.artifact1 ? "artifact2" : "artifact1");
    if (!slot || !g.chance(0.5)) continue;
    if (slot === "twoHanded") {
      if (!equipment.primaryHand && !equipment.offHand) equipment.primaryHand = equipment.offHand = id;
    } else if (!equipment[slot] && !(slot === "artifact2" && equipment.artifact1 === id)) equipment[slot] = id;
  }
  const favourites = [...new Set(items)].filter(() => g.chance(0.25));
  return { items, equipment, favourites };
}

function listCases(old, F, ids) {
  const g = make.generator(1516);
  const races = old.json("objects/races.json").filter(race => race.playable !== false).map(race => race.id);
  const approval = { items: APPROVAL.items, equipment: APPROVAL.equipment, favourites: APPROVAL.favourites };
  const cases = [];
  for (const filter of FILTERS) cases.push({ part: "list", sheet: APPROVAL.sheet, gear: approval, filter, slot: null });
  for (const slot of SLOTS) cases.push({ part: "list", sheet: APPROVAL.sheet, gear: approval, filter: "all", slot });
  cases.push({ part: "list", sheet: APPROVAL.sheet, gear: approval, filter: "all", slot: null, devMode: true });
  for (const devMode of [false, true]) cases.push({ part: "list", sheet: APPROVAL.sheet, gear: { items: [], equipment: {}, favourites: [] }, filter: "all", slot: null, devMode });
  // Nothing owned under a filter: the first words, not the category's.
  cases.push({ part: "list", sheet: APPROVAL.sheet, gear: { items: [], equipment: {}, favourites: [] }, filter: "weapon", slot: null });
  // Owned, but none of a category or for a slot.
  const runesOnly = { items: ["rune-muscle", "rune-muscle", ids.runes[3]], equipment: {}, favourites: [] };
  cases.push({ part: "list", sheet: APPROVAL.sheet, gear: runesOnly, filter: "weapon", slot: null });
  cases.push({ part: "list", sheet: APPROVAL.sheet, gear: runesOnly, filter: "all", slot: "offHand" });
  cases.push({ part: "list", sheet: APPROVAL.sheet, gear: runesOnly, filter: "rune", slot: "armor", devMode: true });
  // Packs drawn from every family, on sheets of the playable races at any level.
  for (let i = 0; i < 16; i++) {
    const items = [];
    const count = g.int(4, 18);
    while (items.length < count) {
      const id = g.pick(ids.all);
      items.push(id);
      if (g.chance(0.15)) items.push(id);
    }
    const race = g.pick(races);
    cases.push({
      part: "list", sheet: g.sheet({ race, level: g.int(1, 100) }), gear: gearOver(F, g, items),
      filter: g.chance(0.5) ? "all" : g.pick(FILTERS), slot: g.chance(0.3) ? g.pick(SLOTS) : null, ...(g.chance(0.3) ? { devMode: true } : {}),
    });
  }
  return cases;
}

function detailCases(old, F, ids) {
  const g = make.generator(1517);
  const races = old.json("objects/races.json").filter(race => race.playable !== false).map(race => race.id);
  const cases = [];
  // The approval set's on its hero, wearing its gear.
  cases.push({ part: "details", sheet: APPROVAL.sheet, gear: { items: APPROVAL.items, equipment: APPROVAL.equipment, favourites: APPROVAL.favourites },
    ids: [...new Set(APPROVAL.items)] });
  for (let i = 0; i < ids.all.length; i += 40) {
    const chunk = ids.all.slice(i, i + 40);
    // Each chunk on a sheet of its own, wearing a few of the pool's pieces (their totals in the stat rows).
    const worn = gearOver(F, g, Array.from({ length: 6 }, () => g.pick([...ids.weapons, ...ids.armour, ...ids.artifacts])));
    cases.push({ part: "details", sheet: g.sheet({ race: g.pick(races), level: g.int(1, 100) }), gear: worn, ids: chunk });
  }
  return cases;
}

function favouriteCases() {
  const gear = { items: APPROVAL.items, equipment: APPROVAL.equipment, favourites: APPROVAL.favourites };
  return [
    { part: "favourite", sheet: APPROVAL.sheet, gear, filter: "all", slot: null, id: "weapon-forged-longsword-30-hflum-rtiro-rtpin-s2emp" },
    { part: "favourite", sheet: APPROVAL.sheet, gear, filter: "all", slot: null, id: "weapon-masterwork-bloody-mary-30-bbmyt-bbmyt-dwlif-s0" },
    { part: "favourite", sheet: APPROVAL.sheet, gear, filter: "rune", slot: null, id: "rune-muscle" },
    { part: "favourite", sheet: APPROVAL.sheet, gear, filter: "artifact", slot: null, id: "artifact-moonlit-reliquary-v2" },
    { part: "favourite", sheet: APPROVAL.sheet, gear, filter: "all", slot: "artifact2", id: "artifact-titanfall-artifact-lv40" },
    { part: "favourite", sheet: APPROVAL.sheet, gear, filter: "all", slot: null, id: "key-item-blood-crystal" },
  ];
}

// Every consumable in the pack of a hero with all to gain; the ones that have Use in those of a hero with nothing, with only
// Mana, and of one whom nothing heals, with and without Mana to gain.
function potionCases(old) {
  const consumables = old.json("objects/consumables.json"), all = consumables.map(item => item.id);
  const drunk = consumables.filter(item => item.outsideBattle).map(item => item.id);
  const hero = more => ({ ...APPROVAL.sheet, ...more });
  const gear = (items, favourites = []) => ({ items, equipment: {}, favourites });
  const [health, mana, panacea] = ["potion-of-health", "potion-of-lesser-mana", "panacea"].map(name => "consumable-" + name);
  const list = (sheet, items = drunk, filter = "consumable") => ({ part: "potions", sheet, gear: gear(items, [health]), filter, slot: null });
  const use = (id, items, sheet = {}, filter = "consumable") => ({ part: "potions", sheet: hero(sheet), gear: gear(items, [mana, health]), filter, slot: null, use: id });
  return [
    list(hero(), [...all, health, health]), list(hero({ hp: 227, mana: 80 })), list(hero({ hp: 227 })), list(hero({ race: "undead", hp: 40 })), list(hero({ race: "undead", hp: 40, mana: 9999 })),
    list(hero(), [...APPROVAL.items, health, health, panacea], "all"),
    // One of three; the last of a favourite, between others; both at once; held to the maximum; the only one under the filter; to
    // the full, so that no other can be drunk.
    use(health, [health, mana, health, panacea, health], { hp: 20 }), use(mana, [health, mana, panacea], { hp: 20, mana: 5 }), use(panacea, [health, panacea], { hp: 20, mana: 5 }, "all"),
    use(health, [health, health, mana], { hp: 200 }), use(health, [health, "rune-muscle"], { hp: 20 }), use(panacea, [mana, panacea, panacea], { hp: 200, mana: 60 }),
  ];
}

// The canonical text of a container's markup (the port's tests write the port's the same way, InventoryTextsTests).
function inventoryCanon(root) {
  const out = [];
  const quote = text => '"' + text.replace(/\\/g, "\\\\").replace(/"/g, '\\"') + '"';
  const walk = node => {
    for (const child of node.childNodes) {
      if (child.nodeType === 3) {
        const text = child.data.replace(/\s+/g, " ");
        if (text.trim()) out.push(quote(text));
      } else if (child.nodeType === 1) {
        const attributes = [...child.attributes].map(a => a.name.toLowerCase() + "=" + quote(a.value)).sort();
        out.push("<" + child.localName + (attributes.length ? " " + attributes.join(" ") : "") + ">");
        if (!child.classList.contains("forged-art")) walk(child);
        out.push("</" + child.localName + ">");
      }
    }
  };
  walk(root);
  return out.join("\n");
}

module.exports = {
  where: "client",
  uses: ["sheet-page"],
  sources: ["scripts/app.js", "scripts/combat.js", "scripts/combat-engine.js", "scripts/limitless-engine.js", "scripts/forge-engine.js", "scripts/forge-art.js",
    "scripts/shop-engine.js", "scripts/world-engine.js", "objects/artifacts.json", "objects/key-items.json", "objects/consumables.json", "objects/races.json", "index.html"],
  cases(old) {
    make = require("../shared/sheet-cases.cjs");
    const F = old.require("scripts/forge-engine.js");
    const ids = pool(old, F);
    return [...listCases(old, F, ids), ...detailCases(old, F, ids), ...favouriteCases(), ...potionCases(old)];
  },
  async run(input) {
    await waitForSourceFiles();
    if (!itemCatalog.keyItems?.length) await Combat.loadConsumables();
    if (itemCatalog.artifacts.length !== 85 || itemCatalog.keyItems.length !== 5) throw new Error("expected the 85 artifacts and 5 key items");
    sheetSet({ ...input, gear: { items: input.gear.items, equipment: input.gear.equipment, favourites: input.gear.favourites } });
    // The window as openInventory leaves it, the filter then chosen (its button's click: itemFilter, renderOwnedItems).
    const open = () => {
      inventoryModal.hidden = false;
      inventoryEquipSlot = input.slot || null;
      itemFilter = input.filter || "all";
      renderOwnedItems();
    };
    if (input.part === "list") {
      open();
      return { count: inventoryCount.textContent, list: inventoryCanon(ownedItemsList) };
    }
    if (input.part === "details") {
      const box = document.createElement("div");
      const places = {};
      const details = input.ids.map(id => {
        const item = getItem(id) || unavailableItem(id);
        const offer = item.shopOffer;
        if (offer) places[offer.regionId + "/" + offer.settlementId] = WorldRules.settlementsForRegion?.(offer.regionId)?.find(s => s.id === offer.settlementId)?.name ?? null;
        box.innerHTML = itemDetailMarkup(item);
        return inventoryCanon(box);
      });
      return { details, places };
    }
    if (input.part === "favourite") {
      open();
      inventoryStatus.textContent = "";
      inventoryStatus.className = "spellbook-status";
      [...ownedItemsList.querySelectorAll("[data-favorite-item]")].find(button => button.dataset.favoriteItem === input.id).click();
      return {
        status: inventoryStatus.textContent, statusClass: inventoryStatus.className, favourites: [...favoriteItems],
        focused: document.activeElement?.dataset?.favoriteItem ?? null, list: inventoryCanon(ownedItemsList),
      };
    }
    if (input.part === "potions") {
      open();
      const shown = () => ({ count: inventoryCount.textContent, list: inventoryCanon(ownedItemsList) });
      if (!input.use) return shown();
      [...ownedItemsList.querySelectorAll("[data-use-item]")].find(button => button.dataset.useItem === input.use).click();
      return { status: inventoryStatus.textContent, statusClass: inventoryStatus.className, hp: currentHp, mana: currentMana, items: [...inventory], favourites: [...favoriteItems], ...shown() };
    }
    throw new Error("no part " + input.part);
  },
};
