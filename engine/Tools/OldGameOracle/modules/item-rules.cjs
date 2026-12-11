/* The item rules (GM3 step 12; old-game/scripts/app.js, limitless-engine.js, forge-engine.js), in the old game's page:
   - "items": getItem per family (3712–3715: the 85 artifacts and 5 key items, masterwork artifacts at levels in and out of
     1–200, forged weapons, staves, wands, armour and the 37 masterworks generated at Levels 1–200, every rune item, every
     masterwork template, placeholders, unknown and malformed ids) with unavailableItem (3717–3733) for what resolves to
     nothing, and their labels: itemKindLabel, itemCategoryLabel, itemTypeLabel, itemRarityLabel, isMasterworkEquipment,
     isExoticEquipment, LimitlessRules.itemLevel and wearable, the "Level N required" note, itemPurchasePriceLabel, the sale
     price, forgedAvailability (with the settlement the world names for a shop offer), itemDescription, equipmentItemStats (the
     details' rows, on the items' sheet: a human at Level 40, 50 in each attribute, nothing worn), and the effects'
     labels of the forge's spell effects (the rest of artifactEffectLabel is step 8's artifact-rules);
   - "values": a sheet wearing real gear: what the sheet shows (shared/sheet-page.js's sheetValues, the old functions with
     no stubs), calculateEquipmentDefense, equippedDefenseCap, wieldsTurnAndSpeedLock, and for each worn item
     calculateItemPower, calculateWeaponHitChance, weaponCritRating, calculateWeaponCritChance, critChanceTitle,
     weaponCritDamageLabel, forgedArmorValue and equipmentItemStats (the details' rows);
   - "equip": the equip rules on a gear state: itemEquipSlots, candidateEquipment, canEquipItem for each slot,
     isTwoHandedEquipped, requiredEquipmentCounts, then one action (equipItem, unequipItem, toggleItemFavorite,
     enforceRaceEquipmentRestrictions) with its message and the gear after.
   The forged ids are made here in Node by the old forge's own generators with seeded draws, so the inputs name them. */
// The case lists' helpers, loaded in Node by cases() (the page runs this file too, where there is no require).
let make = null;

const SLOTS = ["primaryHand", "offHand", "armor", "artifact1", "artifact2"];

function forgedIds(F) {
  const random = make.mulberry32(1212);
  const id = spec => F.encode(spec);
  const weapons = [], armour = [], masterworks = [];
  for (const level of [1, 37, 100, 101, 200]) {
    for (const type of F.WEAPON_IDS) weapons.push(id(F.generate({ type, level, source: "loot", random, runeFillChance: 0.5, allowVampiric: true })));
    for (const type of F.ARMOR_IDS) armour.push(id(F.generateArmor({ type, level, source: "loot", random, runeFillChance: 0.5, allowVampiric: true })));
  }
  for (const key of [...F.MASTERWORK_IDS, ...F.EXOTIC_IDS])
    for (const level of [1, 50, 100, 101, 200]) masterworks.push(id(F.generateMasterwork({ key, level, random })));
  return { weapons, armour, masterworks };
}

function itemIds(old, F, forged) {
  const artifacts = old.json("objects/artifacts.json").map(item => item.id);
  const keyItems = old.json("objects/key-items.json").map(item => item.id);
  const levelled = old.json("objects/artifacts.json").filter(item => item.priceRamp || (item.effects || []).some(effect => effect.ramp)).map(item => item.id);
  const levelledIds = levelled.flatMap(base => [1, 37, 79, 80, 100, 101, 150, 200].map(level => base + "-lv" + level));
  levelledIds.push(levelled[0] + "-lv0", levelled[0] + "-lv201", levelled[0] + "-lv007", levelled[0] + "-lv1000", artifacts.find(id => !levelled.includes(id)) + "-lv5");
  const placeholders = [...new Set(Object.values(F.LEGACY_ITEMS))];
  placeholders.push("forge-weapon-2-greatsword~rare", "forge-weapon-1-wand@fire", "forge-armor-robe~epic", "forge-weapon-longsword", "forge-armor-1-robe", "forge-weapon-1-longsword~masterwork");
  const unknown = ["weapon-iron-sword-meele", "armor-leather-vest", "artifact-retired-in-a-mod-artifact", "consumable-potion-of-nothing-at-all", "ingredient-moonleaf",
    "key-item-unknown", "rune-nothing", "masterwork-nothing", "weapon-forged-nothing-1", "weapon-forged-longsword-1", "armor-forged-full-plate-0-hfbla-rtwoo-hmraw-s0",
    "weapon-masterwork-godforged-plate-50", "mystery", "x", "weapon-", "-lv5", "weapon-a-b-c-d"];
  return [...artifacts, ...keyItems, ...levelledIds, ...forged.weapons, ...forged.armour, ...forged.masterworks, ...F.RUNE_IDS.map(F.runeItemId),
    ...[...F.MASTERWORK_IDS, ...F.EXOTIC_IDS].map(F.masterworkTemplateId), ...placeholders, ...unknown];
}

// A gear state wearing the given ids (each carried once, a second copy of an artifact worn twice), the pack's extra ids.
function gearOf(slots, extra = []) {
  const items = [];
  for (const key of SLOTS) {
    const value = slots[key];
    if (!value || key === "offHand" && value === slots.primaryHand && slots.twoHanded) continue;
    items.push(value);
  }
  const equipment = Object.fromEntries(SLOTS.map(key => [key, slots[key] || null]));
  return { items: [...items, ...extra], equipment, favourites: [] };
}

function valueCases(old, F, forged) {
  const g = make.generator(4242);
  const races = old.json("objects/races.json").map(race => race.id);
  const artifacts = old.json("objects/artifacts.json").map(item => item.id);
  const levelled = old.json("objects/artifacts.json").filter(item => item.priceRamp || (item.effects || []).some(effect => effect.ramp)).map(item => item.id);
  const wearables = [...artifacts, ...levelled.map(id => id + "-lv" + g.int(1, 200))];
  const shields = forged.armour.filter(id => F.ARMORS[F.decode(id).type].category === "shield");
  const bodies = forged.armour.filter(id => F.ARMORS[F.decode(id).type].category !== "shield");
  const oneHanded = [...forged.weapons, ...forged.masterworks].filter(id => { const spec = F.decode(id); return F.WEAPONS[spec.type] && F.buildItem(spec).handed === 1; });
  const cases = [];
  let index = 0;
  const wear = main => {
    const spec = F.decode(main), item = F.buildItem(spec);
    const slots = {};
    if (item.category === "armor") {
      if (F.ARMORS[spec.type].category === "shield") { slots.offHand = main; slots.primaryHand = g.chance(0.6) ? g.pick(oneHanded) : null; }
      else slots.armor = main;
    } else {
      slots.primaryHand = main;
      if (item.handed === 2) { slots.offHand = main; slots.twoHanded = true; }
      else slots.offHand = g.pick([null, null, g.pick(shields), g.pick(oneHanded)]);
    }
    if (!slots.armor && g.chance(0.8)) slots.armor = g.pick(bodies);
    if (!slots.offHand && !slots.twoHanded && g.chance(0.3)) slots.offHand = g.pick(shields);
    slots.artifact1 = g.chance(0.85) ? wearables[index % wearables.length] : null;
    slots.artifact2 = g.chance(0.6) ? g.pick(wearables) : null;
    index++;
    const race = races[index % races.length];
    const sheet = g.sheet({ race, level: Math.min(100, Math.max(1, spec.level)) });
    cases.push({ part: "values", sheet, gear: gearOf(slots), ...(g.chance(0.1) ? { limitless: true } : {}) });
  };
  forged.masterworks.forEach(wear);
  forged.weapons.filter((_, i) => i % 3 === 0).forEach(wear);
  forged.armour.filter((_, i) => i % 3 === 1).forEach(wear);
  // Every artifact worn at least once by the loop above; the purse's worth for Treasure Seeker's Luck per Platinum.
  return cases;
}

function equipCases(old, F, forged) {
  const g = make.generator(777);
  const levelled = old.json("objects/artifacts.json").filter(item => item.priceRamp || (item.effects || []).some(effect => effect.ramp)).map(item => item.id);
  const artifacts = old.json("objects/artifacts.json").map(item => item.id);
  const kind = id => { const spec = F.decode(id); return spec ? F.buildItem(spec) : null; };
  const twoHanded = forged.weapons.filter(id => kind(id)?.handed === 2 && F.decode(id).level <= 100);
  const oneHanded = forged.weapons.filter(id => kind(id)?.handed === 1 && F.decode(id).level <= 100);
  const high = forged.weapons.filter(id => F.decode(id).level > 100);
  const heavy = forged.armour.filter(id => kind(id).type === "heavy" && F.decode(id).level <= 100);
  const light = forged.armour.filter(id => ["light", "clothing"].includes(kind(id).type) && F.decode(id).level <= 100);
  const shields = forged.armour.filter(id => kind(id).type === "shield" && F.decode(id).level <= 100);
  const spears = forged.weapons.filter(id => F.decode(id).type === "spear");
  const cases = [];
  const add = (race, slots, extra, action, limitless = false) =>
    cases.push({ part: "equip", sheet: { ...make.newHero(), race, level: 40 }, gear: gearOf(slots, extra), action, ...(limitless ? { limitless: true } : {}) });
  const two = twoHanded[0], one = oneHanded[0], one2 = oneHanded[1], shield = shields[0], plate = heavy[0], robe = light[0];
  const art = artifacts[3], art2 = artifacts[9], mwLow = levelled[0] + "-lv60", mwHigh = levelled[1] + "-lv150", mwPlain = levelled[2];
  for (const race of ["human", "hobbit"]) {
    // Into empty slots, each kind into each slot.
    for (const id of [two, one, shield, plate, robe, art, mwLow, mwHigh, mwPlain, high[0], spears[0], "key-item-phylactery-core", "rune-muscle", "masterwork-bloody-mary", "forge-weapon-1-dagger", "weapon-iron-sword-meele"])
      for (const slot of SLOTS) add(race, {}, [id], { kind: "equip", id, slot });
    // Over what is worn.
    add(race, { primaryHand: two, offHand: two, twoHanded: true }, [one], { kind: "equip", id: one, slot: "primaryHand" });
    add(race, { primaryHand: two, offHand: two, twoHanded: true }, [shield], { kind: "equip", id: shield, slot: "offHand" });
    add(race, { primaryHand: one, offHand: shield }, [two], { kind: "equip", id: two, slot: "primaryHand" });
    add(race, { primaryHand: one }, [], { kind: "equip", id: one, slot: "offHand" });
    add(race, { primaryHand: one }, [one], { kind: "equip", id: one, slot: "offHand" });
    add(race, { primaryHand: one, offHand: one2 }, [], { kind: "equip", id: one2, slot: "primaryHand" });
    add(race, { artifact1: art }, [], { kind: "equip", id: art, slot: "artifact2" });
    add(race, { artifact1: art }, [art], { kind: "equip", id: art, slot: "artifact2" });
    add(race, { artifact1: art, artifact2: art2 }, [mwLow], { kind: "equip", id: mwLow, slot: "artifact1" });
    add(race, { armor: robe }, [plate], { kind: "equip", id: plate, slot: "armor" });
    add(race, {}, [high[1]], { kind: "equip", id: high[1], slot: "primaryHand" }, true);
    add(race, {}, [mwHigh], { kind: "equip", id: mwHigh, slot: "artifact1" }, true);
    // Taking off.
    for (const slot of SLOTS) {
      add(race, { primaryHand: two, offHand: two, twoHanded: true, armor: plate, artifact1: art, artifact2: art }, [art], { kind: "unequip", slot });
      add(race, { primaryHand: one, offHand: shield, armor: robe, artifact1: mwLow }, [], { kind: "unequip", slot });
      add(race, { primaryHand: "weapon-iron-sword-meele", offHand: "mystery", armor: "armor-leather-vest", artifact1: "artifact-retired-in-a-mod-artifact" }, [], { kind: "unequip", slot });
    }
    // The favourites.
    for (const id of [art, "mystery", two])
      for (const starred of [false, true]) {
        const gear = gearOf({}, [id, art2]);
        cases.push({ part: "equip", sheet: { ...make.newHero(), race, level: 40 }, gear: { ...gear, favourites: starred ? [art2, id] : [art2] }, action: { kind: "favourite", id } });
      }
    cases.push({ part: "equip", sheet: { ...make.newHero(), race, level: 40 }, gear: gearOf({}, [art2]), action: { kind: "favourite", id: art } });
    // What a loaded hero's race can't wear leaves its slot (GM3-P31).
    add(race, { primaryHand: one, offHand: shield, armor: plate, artifact1: art }, [], { kind: "enforce" });
    add(race, { primaryHand: two, offHand: two, twoHanded: true, armor: heavy[1] || plate }, [], { kind: "enforce" });
    add(race, { armor: robe }, [], { kind: "enforce" });
  }
  // A spread of random states and actions.
  const pool = [...twoHanded.slice(0, 6), ...oneHanded.slice(0, 6), ...shields.slice(0, 3), ...heavy.slice(0, 3), ...light.slice(0, 3), ...artifacts.slice(0, 6), mwLow, mwHigh];
  for (let i = 0; i < 120; i++) {
    const race = g.pick(["human", "hobbit", "elf", "dwarf", null]);
    const slots = {};
    const primary = g.chance(0.6) ? g.pick([...twoHanded.slice(0, 6), ...oneHanded.slice(0, 6)]) : null;
    if (primary) { slots.primaryHand = primary; if (kind(primary).handed === 2) { slots.offHand = primary; slots.twoHanded = true; } }
    if (!slots.offHand && g.chance(0.5)) slots.offHand = g.pick([...shields.slice(0, 3), ...oneHanded.slice(0, 6)]);
    if (g.chance(0.6)) slots.armor = g.pick([...heavy.slice(0, 3), ...light.slice(0, 3)]);
    if (g.chance(0.5)) slots.artifact1 = g.pick(artifacts.slice(0, 6));
    if (g.chance(0.4)) slots.artifact2 = g.pick(artifacts.slice(0, 6));
    const extra = pool.filter(() => g.chance(0.25));
    const action = g.chance(0.7) ? { kind: "equip", id: g.pick(pool), slot: g.pick(SLOTS) } : g.chance(0.8) ? { kind: "unequip", slot: g.pick(SLOTS) } : { kind: "enforce" };
    cases.push({ part: "equip", sheet: { ...make.newHero(), race, level: 40 }, gear: gearOf(slots, extra), action, ...(g.chance(0.15) ? { limitless: true } : {}) });
  }
  return cases;
}

module.exports = {
  where: "client",
  uses: ["sheet-page"],
  sources: ["scripts/app.js", "scripts/combat.js", "scripts/combat-engine.js", "scripts/limitless-engine.js", "scripts/forge-engine.js", "scripts/shop-engine.js",
    "scripts/world-engine.js", "objects/artifacts.json", "objects/key-items.json", "objects/races.json", "index.html"],
  cases(old) {
    make = require("../shared/sheet-cases.cjs");
    const F = old.require("scripts/forge-engine.js");
    const forged = forgedIds(F);
    const ids = itemIds(old, F, forged);
    const items = [];
    for (let i = 0; i < ids.length; i += 60) items.push({ part: "items", ids: ids.slice(i, i + 60) });
    return [...items, ...valueCases(old, F, forged), ...equipCases(old, F, forged)];
  },
  async run(input) {
    await waitForSourceFiles();
    if (!itemCatalog.keyItems?.length) await Combat.loadConsumables();
    if (itemCatalog.artifacts.length !== 85 || itemCatalog.keyItems.length !== 5) throw new Error("expected the 85 artifacts and 5 key items");
    const copy = value => JSON.parse(JSON.stringify(value === undefined ? null : value));
    const attempt = make => { try { return make(); } catch (error) { return { error: String(error && error.message) }; } };
    const statRows = item => equipmentItemStats(item).map(row => ({ label: row.label, value: row.value, ...(row.title ? { title: row.title } : {}) }));
    if (input.part === "items") {
      sheetSet({ sheet: { race: "human", level: 40, experience: 0, freePoints: 0, classPoints: 0, attributes: Object.fromEntries(SHEET_KEYS.map(k => [k, 50])),
        spentPoints: Object.fromEntries(SHEET_KEYS.map(k => [k, 0])), bonuses: { ...Object.fromEntries(SHEET_KEYS.map(k => [k, 0])), armor: 0, evasion: 0 },
        hp: 100, mana: 100, purse: { silver: 0, gold: 5, platinum: 0 } } });
      return input.ids.map(id => attempt(() => {
        const found = getItem(id);
        const item = found || unavailableItem(id);
        const offer = item.shopOffer;
        const place = offer ? WorldRules.settlementsForRegion?.(offer.regionId)?.find(settlement => settlement.id === offer.settlementId)?.name ?? null : null;
        return {
          id, found: Boolean(found),
          item: {
            id: item.id, category: item.category, name: item.name, type: item.type, rarity: item.rarity, description: item.description, priceSilver: item.priceSilver ?? null,
            effects: copy(item.effects || []), unavailable: item.unavailable === true, catalogueAvailable: item.catalogueAvailable ?? null, shopAvailable: item.shopAvailable ?? null,
            playerSellable: item.playerSellable ?? null, droppable: item.droppable ?? null, automaticDrop: item.automaticDrop ?? null, shopOffer: copy(offer ?? null),
            soldAt: item.soldAt ?? null, level: item.level ?? null, masterworkArtifactBaseId: item.masterworkArtifactBaseId ?? null, handed: item.handed ?? null,
            forgedLevel: item.forged?.level ?? null, masterwork: item.forged?.masterwork ?? item.masterworkTemplate ?? null,
          },
          labels: {
            kind: itemKindLabel(item), category: itemCategoryLabel(item.category), type: itemTypeLabel(item.type || ""), rarity: itemRarityLabel(item.rarity || "common"),
            masterwork: isMasterworkEquipment(item), exotic: isExoticEquipment(item), itemLevel: LimitlessRules.itemLevel(item),
            wearable: LimitlessRules.wearable(item, false), note: needsLimitless(item) ? "Level " + LimitlessRules.itemLevel(item) + " required" : null,
            purchasePrice: item.priceSilver != null || offer ? itemPurchasePriceLabel(item) : null, salePrice: ShopRules.formatPrice(ShopRules.salePrice(item.priceSilver)),
            availability: item.forged ? forgedAvailability(item) : null, place,
            description: attempt(() => itemDescription(item)),
            stats: attempt(() => statRows(item)),
            effects: (item.effects || []).map(effect => attempt(() => artifactEffectLabel(effect))),
          },
        };
      }));
    }
    sheetSet(input);
    if (input.part === "values") {
      const sheet = sheetValues();
      const values = currentStats();
      const worn = [...new Set(SLOTS.map(key => equipment[key]).filter(Boolean))];
      return {
        sheet,
        defense: calculateEquipmentDefense(values),
        caps: { armor: equippedDefenseCap("armor"), evasion: equippedDefenseCap("evasion") },
        speedLock: wieldsTurnAndSpeedLock(),
        items: worn.map(id => {
          const item = getItem(id);
          if (!item) return { id, missing: true };
          const weapon = item.category === "weapon";
          return {
            id, power: calculateItemPower(item),
            ...(weapon ? { hit: calculateWeaponHitChance(item), critRating: weaponCritRating(item).total, critChance: calculateWeaponCritChance(item), critTitle: critChanceTitle(item), critDamage: weaponCritDamageLabel(item) } : {}),
            ...(item.forged?.armor ? { armorValue: forgedArmorValue(item) } : {}),
            description: itemDescription(item),
            stats: attempt(() => statRows(item)),
          };
        }),
      };
    }
    if (input.part === "equip") {
      const action = input.action;
      const item = action.id ? getItem(action.id) : null;
      const before = {
        twoHanded: isTwoHandedEquipped(),
        counts: requiredEquipmentCounts(equipment),
        ...(action.id ? {
          found: Boolean(item),
          slots: itemEquipSlots(item),
          candidates: Object.fromEntries(SLOTS.map(slot => [slot, copy(candidateEquipment(item, slot))])),
          canEquip: Object.fromEntries(SLOTS.map(slot => [slot, canEquipItem(item, slot)])),
        } : {}),
      };
      inventoryStatus.textContent = "";
      inventoryStatus.className = "spellbook-status";
      let changed = null;
      if (action.kind === "equip") { if (item) equipItem(item, action.slot); }
      else if (action.kind === "unequip") unequipItem(action.slot);
      else if (action.kind === "favourite") toggleItemFavorite(action.id);
      else if (action.kind === "enforce") changed = enforceRaceEquipmentRestrictions();
      else throw new Error("no action " + action.kind);
      const message = inventoryStatus.textContent;
      return {
        before,
        message: message || null,
        success: message ? inventoryStatus.classList.contains("is-success") : null,
        changed,
        equipment: copy(equipment),
        favourites: copy(favoriteItems),
      };
    }
    throw new Error("no part " + input.part);
  },
};
