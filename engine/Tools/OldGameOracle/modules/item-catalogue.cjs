/* Dev Mode's item catalogue (GM3 step 17; old-game/scripts/app.js 4295–4346, the "+" 5819–5826), in the old game's page,
   its markup written out as a canonical text (itemCatalogueCanon, the inventory module's inventoryCanon):
   - "list": for a sheet, a filter, the slot the inventory was opened for and a search typed: "old", the old
     renderAvailableItems' list as it is (its weapon forge rows, the catalogue's artifacts, consumables, key items and
     ingredients, or its empty state); "q5", the same old functions' texts in the list Q5 asks for with the user's
     Q133–Q137 (2026-12-13): the weapon types' forge rows, the armour types' in their form with the type's category
     (itemTypeLabel of an armour piece's type), the masterworks and Exotics as items (the masterwork's name, the rarity's
     class and tag, itemCategoryLabel, itemKindLabel and "Level N" of each forged at the hero's level, at most 100 with
     Limitless off, every draw 0.5), the catalogue's artifacts and key items as the old rows (no consumables or
     ingredients: GM5's and GM6's), then the runes as the inventory words them (itemKindLabel, "Not sold by shops"); a
     forge row and a masterwork by their kind for a slot (no race's or strength's check, the manager's ruling), the rest
     by itemEquipSlots; the old empty states;
   - "forge": a weapon type's Forge clicked in the old list (4323–4333) with Math.random giving the case's draws: the id,
     the status line (text and class) and the pack after; an armour type's and a masterwork's piece made by the old
     generators with the same draws and the options Q5 gives them (generateArmor as the weapons' generate: the hero's
     level, source "loot", a 0.3 rune fill; generateMasterwork at the masterwork's level), with the old handler's words;
   - "add": an item's Add (4334–4345; a rune's, not in the old list, by the same steps): the status line and the pack.
   The hero is the fixtures' Ser Alrik (InventoryScreenFixtures, a Level 30 human), and others of the playable races. */
let make = null;

const SLOTS = ["primaryHand", "offHand", "armor", "artifact1", "artifact2"];
const FILTERS = ["all", "weapon", "armor", "artifact", "consumable", "rune"];

// The fixtures' hero, Ser Alrik (SheetHeroes.Played: the played human at Level 30), with the approval set's pack.
const ALRIK = {
  race: "human", level: 30, experience: 1650, freePoints: 3, classPoints: 30,
  attributes: { strength: 79, vitality: 75, mind: 39, dexterity: 65, intelligence: 39, wisdom: 49, speed: 54, luck: 54 },
  spentPoints: { strength: 40, vitality: 36, mind: 0, dexterity: 26, intelligence: 0, wisdom: 10, speed: 15, luck: 15 },
  bonuses: { strength: 0, vitality: 0, mind: 0, dexterity: 0, intelligence: 0, wisdom: 0, speed: 0, luck: 0, armor: 0, evasion: 0 },
  hp: 166, mana: 66, purse: { silver: 340, gold: 27, platinum: 1 },
};
const PACK = { items: ["weapon-forged-longsword-30-hflum-rtiro-rtpin-s2emp", "rune-muscle"], equipment: { primaryHand: "weapon-forged-longsword-30-hflum-rtiro-rtpin-s2emp" }, favourites: [] };

const SEARCHES = ["sword", "  SWORD ", "rune", "of", "plate", "tough", "band", "zzz", "Moonlit \"reliquary\"", "<b>&", "   ", "staff", "bow"];

function listCases(old) {
  const g = make.generator(1717);
  const races = old.json("objects/races.json").filter(race => race.playable !== false).map(race => race.id);
  const cases = [];
  const add = (sheet, filter, slot, search) => cases.push({ part: "list", sheet, gear: PACK, filter, slot, search });
  for (const filter of FILTERS) add(ALRIK, filter, null, "");
  for (const slot of SLOTS) add(ALRIK, "all", slot, "");
  for (const search of SEARCHES) add(ALRIK, "all", null, search);
  for (const filter of FILTERS) for (const slot of SLOTS) add(ALRIK, filter, slot, "");
  add(ALRIK, "armor", null, "a");
  add(ALRIK, "weapon", "offHand", "s");
  add(ALRIK, "rune", null, "of");
  add(ALRIK, "artifact", "artifact2", "titan");
  // A hobbit (no heavy armour: the catalogue's armour rows stay, by kind), a new hero at Level 1, heroes at 100.
  add(g.sheet({ race: "hobbit", level: 12 }), "all", "armor", "");
  add(make.newHero(), "all", null, "");
  add(make.newHero(), "all", "primaryHand", "");
  for (let i = 0; i < 8; i++)
    add(g.sheet({ race: g.pick(races), level: g.pick([1, 7, 30, 64, 99, 100]) }), g.pick(FILTERS), g.chance(0.4) ? g.pick(SLOTS) : null,
      g.chance(0.4) ? g.pick(SEARCHES) : "");
  return cases;
}

function forgeCases(old, F) {
  const g = make.mulberry32(1718);
  const draws = () => Array.from({ length: 120 }, () => g());
  const cases = [];
  for (const type of F.WEAPON_IDS) cases.push({ part: "forge", sheet: ALRIK, gear: PACK, kind: "weapon", key: type, draws: draws() });
  for (const type of F.ARMOR_IDS) cases.push({ part: "forge", sheet: ALRIK, gear: PACK, kind: "armor", key: type, draws: draws() });
  for (const key of [...F.MASTERWORK_IDS, ...F.EXOTIC_IDS]) cases.push({ part: "forge", sheet: ALRIK, gear: PACK, kind: "masterwork", key, draws: draws() });
  // Other levels: a new hero's, and 100.
  const level100 = { ...ALRIK, level: 100 };
  for (const [kind, key] of [["weapon", "longbow"], ["armor", "tower-shield"], ["masterwork", "winged-hussar"], ["masterwork", "golden-apex"]]) {
    cases.push({ part: "forge", sheet: make.newHero(), gear: PACK, kind, key, draws: draws() });
    cases.push({ part: "forge", sheet: level100, gear: PACK, kind, key, draws: draws() });
  }
  return cases;
}

function addCases(old, F) {
  const artifacts = old.json("objects/artifacts.json").map(item => item.id);
  const keyItems = old.json("objects/key-items.json").map(item => item.id);
  const ids = [artifacts[0], artifacts[17], artifacts[artifacts.length - 1], "artifact-titanfall-artifact", keyItems[0], keyItems[4], F.runeItemId(F.RUNE_IDS[0]), F.runeItemId(F.RUNE_IDS[23])];
  return ids.map(id => ({ part: "add", sheet: ALRIK, gear: PACK, id }));
}

// The canonical text of a container's markup (the port's tests write the port's the same way, InventoryTextsTests.Canon).
function itemCatalogueCanon(root) {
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
        walk(child);
        out.push("</" + child.localName + ">");
      }
    }
  };
  walk(root);
  return out.join("\n");
}

// The list Q5 asks for, in the old functions' words (see the header).
function itemCatalogueQ5(filter, slot, search) {
  const F = ForgeRules;
  const term = search.trim().toLocaleLowerCase();
  const matches = name => !term || name.toLocaleLowerCase().includes(term);
  const inFilter = category => filter === "all" || filter === category;
  const fits = (category, handed, shield) => !slot || (slot === "primaryHand" ? category === "weapon"
    : slot === "offHand" ? (category === "weapon" ? handed === 1 : category === "armor" && shield)
    : slot === "armor" ? category === "armor" && !shield : false);
  const forgeRow = (title, kind, type) => '<article class="available-spell available-item forged-catalogue-entry"><div><strong>' + escapeHtml(title) +
    '</strong><span>Random parts and materials · Level ' + level + ' · ' + kind + '</span></div><button class="available-spell-add" type="button" data-forge-type="' + type + '">Forge</button></article>';
  let html = "";
  if (inFilter("weapon"))
    for (const type of F.WEAPON_IDS)
      if (matches(F.WEAPONS[type].name) && fits("weapon", F.WEAPONS[type].handed, false)) html += forgeRow("Forge: " + F.WEAPONS[type].name, F.WEAPONS[type].ranged ? "Ranged" : "Melee", type);
  if (inFilter("armor"))
    for (const type of F.ARMOR_IDS)
      if (matches(F.ARMORS[type].name) && fits("armor", 0, F.ARMORS[type].category === "shield")) html += forgeRow("Forge: " + F.ARMORS[type].name, itemTypeLabel(F.ARMORS[type].category), type);
  const masterworkLevel = limitless.active ? level : Math.min(level, 100);
  for (const key of [...F.MASTERWORK_IDS, ...F.EXOTIC_IDS]) {
    const item = getItem(F.encode(F.generateMasterwork({ key, level: masterworkLevel, random: () => 0.5 })));
    const name = F.MASTERWORKS[key].name;
    if (!item || !inFilter(item.category) || !matches(name) || !fits(item.category, item.handed, item.type === "shield")) continue;
    html += '<article class="available-spell available-item ' + itemRarityClass(item) + '"><div><strong>' + escapeHtml(name) + '</strong><span>' + itemRarityTag(item.rarity) + ' ' +
      escapeHtml(itemCategoryLabel(item.category)) + ' · ' + escapeHtml(itemKindLabel(item)) + ' · Level ' + F.decode(item.id).level + '</span></div>' +
      '<button class="available-spell-add" type="button" data-forge-masterwork="' + escapeHtml(key) + '">Forge</button></article>';
  }
  const goods = [...items.filter(item => ["artifact", "key-item"].includes(item.category) && item.catalogueAvailable !== false), ...F.RUNE_IDS.map(id => getItem(F.runeItemId(id)))];
  for (const item of goods) {
    if (!inFilter(item.category) || slot && !itemEquipSlots(item).includes(slot) || !matches(item.name)) continue;
    html += '<article class="available-spell available-item ' + itemRarityClass(item) + '"><div><strong>' + escapeHtml(item.name) + '</strong><span>' + itemRarityTag(item.rarity) + ' ' +
      escapeHtml(itemCategoryLabel(item.category)) + ' · ' + escapeHtml(itemKindLabel(item)) + ' · ' + escapeHtml(item.shopAvailable === false ? "Not sold by shops" : itemPurchasePriceLabel(item)) + '</span></div>' +
      '<button class="available-spell-add" type="button" data-item-id="' + escapeHtml(item.id) + '">Add</button></article>';
  }
  if (!html) {
    const message = term ? 'No available items match "' + escapeHtml(search.trim()) + '".' : items.length ? "No items match the selected slot or category." : "No items loaded from the item catalogue.";
    html = '<div class="spell-list-empty"><span aria-hidden="true">…</span><p>' + message + '</p></div>';
  }
  const box = document.createElement("div");
  box.innerHTML = html;
  return itemCatalogueCanon(box);
}

module.exports = {
  where: "client",
  uses: ["sheet-page"],
  sources: ["scripts/app.js", "scripts/combat.js", "scripts/forge-engine.js", "scripts/shop-engine.js", "scripts/limitless-engine.js", "objects/artifacts.json",
    "objects/key-items.json", "objects/races.json", "index.html"],
  cases(old) {
    make = require("../shared/sheet-cases.cjs");
    const F = old.require("scripts/forge-engine.js");
    return [...listCases(old), ...forgeCases(old, F), ...addCases(old, F)];
  },
  async run(input) {
    await waitForSourceFiles();
    if (!itemCatalog.keyItems?.length) await Combat.loadConsumables();
    if (itemCatalog.artifacts.length !== 85 || itemCatalog.keyItems.length !== 5) throw new Error("expected the 85 artifacts and 5 key items");
    sheetSet({ ...input, devMode: true, gear: input.gear });
    const status = () => ({ status: inventoryStatus.textContent, statusClass: inventoryStatus.className, pack: [...inventory] });
    // The catalogue as the "+" leaves it over the open inventory (5819–5826), its filter then chosen.
    inventoryModal.hidden = false;
    inventoryEquipSlot = input.slot || null;
    itemPickerSlot = input.slot || null;
    itemPickerFilter = input.filter || "all";
    itemCatalogueSearchInput.value = input.search || "";
    itemPicker.hidden = false;
    inventoryStatus.textContent = "";
    inventoryStatus.className = "spellbook-status";
    if (input.part === "list") {
      renderAvailableItems();
      return { old: itemCatalogueCanon(availableItemsList), q5: itemCatalogueQ5(input.filter || "all", input.slot || null, input.search || "") };
    }
    const draws = [...(input.draws || [])];
    const random = () => {
      if (!draws.length) throw new Error("out of draws");
      return draws.shift();
    };
    if (input.part === "forge") {
      if (input.kind === "weapon") {
        itemPickerFilter = "weapon";
        renderAvailableItems();
        const saved = Math.random;
        Math.random = random;
        try {
          availableItemsList.querySelector(`[data-forge-type="${input.key}"]`).click();
        } finally {
          Math.random = saved;
        }
        return { ...status(), used: input.draws.length - draws.length };
      }
      const spec = input.kind === "armor"
        ? ForgeRules.generateArmor({ type: input.key, level, source: "loot", runeFillChance: 0.3, random })
        : ForgeRules.generateMasterwork({ key: input.key, level: limitless.active ? level : Math.min(level, 100), random });
      const item = getItem(ForgeRules.encode(spec));
      inventory.push(item.id);
      setInventoryStatus(`${item.name} forged and added to your inventory`, "success");
      return { ...status(), used: input.draws.length - draws.length };
    }
    if (input.part === "add") {
      renderAvailableItems();
      const button = availableItemsList.querySelector(`[data-item-id="${input.id}"]`);
      if (button) {
        button.click();
        return { ...status(), inOldList: true };
      }
      const item = getItem(input.id);
      inventory.push(item.id);
      setInventoryStatus(`${item.name} added to your inventory`, "success");
      return { ...status(), inOldList: false };
    }
    throw new Error("no part " + input.part);
  },
};
