/* The sheet's equipment slots (GM3 step 16; old-game/scripts/app.js 4135–4167, forge-art.js 1039–1043), in the old game's
   page:
   - "logos": the makers' marks as forgedLogo writes them (ForgeArt.logo, the 11 marks of LOGOS, forge-art.js 554–568), in
     the classes the slots and the tooltip give them, and for an id with no mark;
   - "slots": a sheet wearing real gear (a human at Level 40, 50 in each attribute): what renderEquipmentSlots writes into
     each slot's content (the markup string it gives innerHTML, as written, before the page parses it) and whether the slot
     is blocked (the off hand under a two-handed weapon). Every weapon type and armour type, the masterworks and Exotics,
     the artifacts and masterwork artifacts, items above Level 100 (needs-limitless), unknown ids, an empty sheet.
   The forged ids are made here in Node by the old forge's own generators with seeded draws, so the inputs name them. */
// The case lists' helpers, loaded in Node by cases() (the page runs this file too, where there is no require).
let make = null;

const SLOTS = ["primaryHand", "offHand", "armor", "artifact1", "artifact2"];

// A gear state wearing the given ids (each carried once, a second copy of an artifact worn twice).
function gearOf(slots) {
  const items = [];
  for (const key of SLOTS) {
    const value = slots[key];
    if (!value || key === "offHand" && value === slots.primaryHand && slots.twoHanded) continue;
    items.push(value);
  }
  return { items, equipment: Object.fromEntries(SLOTS.map(key => [key, slots[key] || null])), favourites: [] };
}

function slotCases(old, F) {
  const random = make.mulberry32(1612);
  const id = spec => F.encode(spec);
  const weapon = (type, level) => id(F.generate({ type, level, source: "loot", random, runeFillChance: 0.5, allowVampiric: true }));
  const armour = (type, level) => id(F.generateArmor({ type, level, source: "loot", random, runeFillChance: 0.5, allowVampiric: true }));
  const handed = weaponId => F.buildItem(F.decode(weaponId)).handed;
  const artifacts = old.json("objects/artifacts.json").map(item => item.id);
  const levelled = old.json("objects/artifacts.json").filter(item => item.priceRamp || (item.effects || []).some(effect => effect.ramp)).map(item => item.id);
  const shieldTypes = F.ARMOR_IDS.filter(type => F.ARMORS[type].category === "shield");
  const bodyTypes = F.ARMOR_IDS.filter(type => F.ARMORS[type].category !== "shield");
  const cases = [];
  const add = slots => cases.push({ part: "slots", gear: gearOf(slots) });
  add({});
  // Every weapon type in the primary hand (a one-handed one with another weapon or a shield in the off hand), every body
  // armour and every shield, the artifacts in turn.
  F.WEAPON_IDS.forEach((type, index) => {
    const main = weapon(type, 37);
    const slots = { primaryHand: main };
    if (handed(main) === 2) Object.assign(slots, { offHand: main, twoHanded: true });
    else slots.offHand = index % 2 ? weapon(F.WEAPON_IDS[(index * 5) % F.WEAPON_IDS.length], 12) : armour(shieldTypes[index % shieldTypes.length], 37);
    if (slots.offHand && !slots.twoHanded && slots.offHand !== main && F.decode(slots.offHand).type && F.WEAPONS[F.decode(slots.offHand).type] && handed(slots.offHand) === 2) delete slots.offHand;
    slots.armor = armour(bodyTypes[index % bodyTypes.length], 37);
    slots.artifact1 = artifacts[index % artifacts.length];
    slots.artifact2 = index % 3 ? levelled[index % levelled.length] + "-lv" + (20 + index * 7) : artifacts[(index * 7 + 3) % artifacts.length];
    add(slots);
  });
  shieldTypes.forEach((type, index) => add({ offHand: armour(type, 60 + index), armor: armour(bodyTypes[(index + 3) % bodyTypes.length], 5 + index * 9) }));
  // The masterworks and Exotics (their fixed runes, Flawless bonus and own texts), a weapon in the hands, armour worn.
  for (const key of [...F.MASTERWORK_IDS, ...F.EXOTIC_IDS]) {
    const piece = id(F.generateMasterwork({ key, level: 50, random }));
    const item = F.buildItem(F.decode(piece));
    if (item.category === "armor") add(F.ARMORS[F.decode(piece).type].category === "shield" ? { offHand: piece } : { armor: piece });
    else add(item.handed === 2 ? { primaryHand: piece, offHand: piece, twoHanded: true } : { primaryHand: piece });
  }
  // Above Level 100 (needs-limitless), every artifact once, two copies of one artifact, masterwork artifacts at their ends.
  add({ primaryHand: weapon("longsword", 150), armor: armour(bodyTypes[0], 120), artifact1: levelled[0] + "-lv150" });
  for (let i = 0; i < artifacts.length; i += 2) add({ artifact1: artifacts[i], artifact2: artifacts[i + 1] || artifacts[0] });
  add({ artifact1: artifacts[5], artifact2: artifacts[5] });
  add({ artifact1: levelled[1] + "-lv1", artifact2: levelled[2] + "-lv200" });
  // Ids the data doesn't know, and a weapon in the off hand alone.
  add({ primaryHand: "weapon-iron-sword-meele", offHand: "mystery", armor: "armor-leather-vest", artifact1: "artifact-retired-in-a-mod-artifact", artifact2: "x" });
  add({ offHand: weapon("dagger", 20) });
  return cases;
}

module.exports = {
  where: "client",
  uses: ["sheet-page"],
  sources: ["scripts/app.js", "scripts/combat.js", "scripts/combat-engine.js", "scripts/limitless-engine.js", "scripts/forge-engine.js", "scripts/forge-art.js",
    "scripts/shop-engine.js", "objects/artifacts.json", "objects/key-items.json", "objects/races.json", "index.html"],
  cases(old) {
    make = require("../shared/sheet-cases.cjs");
    const F = old.require("scripts/forge-engine.js");
    return [{ part: "logos", makers: [...Object.keys(F.MAKERS), "no-such-maker"], classes: ["forged-slot-logo", "forged-part-logo"] }, ...slotCases(old, F)];
  },
  async run(input) {
    await waitForSourceFiles();
    if (!itemCatalog.keyItems?.length) await Combat.loadConsumables();
    if (itemCatalog.artifacts.length !== 85 || itemCatalog.keyItems.length !== 5) throw new Error("expected the 85 artifacts and 5 key items");
    if (input.part === "logos")
      return input.makers.map(maker => ({ maker, logos: Object.fromEntries(input.classes.map(cls => [cls, forgedLogo(maker, cls)])) }));
    if (input.part !== "slots") throw new Error("no part " + input.part);
    sheetSet({ sheet: { race: "human", level: 40, experience: 0, freePoints: 0, classPoints: 0, attributes: Object.fromEntries(SHEET_KEYS.map(k => [k, 50])),
      spentPoints: Object.fromEntries(SHEET_KEYS.map(k => [k, 0])), bonuses: { ...Object.fromEntries(SHEET_KEYS.map(k => [k, 0])), armor: 0, evasion: 0 },
      hp: 100, mana: 100, purse: { silver: 0, gold: 5, platinum: 0 } }, gear: input.gear });
    // What renderEquipmentSlots gives each slot's innerHTML, as written (the page then parses it).
    const written = {};
    const setter = Object.getOwnPropertyDescriptor(Element.prototype, "innerHTML").set;
    for (const key of SLOTS)
      Object.defineProperty(equipmentSlots[key], "innerHTML", { configurable: true, set(value) { written[key] = value; setter.call(this, value); } });
    try {
      renderEquipmentSlots();
    } finally {
      for (const key of SLOTS) delete equipmentSlots[key].innerHTML;
    }
    return SLOTS.map(key => ({ slot: key, blocked: equipmentSlots[key].closest(".equipment-slot").classList.contains("is-blocked"), markup: written[key] ?? null }));
  },
};
