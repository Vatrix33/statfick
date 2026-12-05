/* The forged armour and shields as built items (GM3 step 7; Docs/Game/Arms.md, "How it works", step 7): forge-engine.js's
   item() for armour ids, in the forms the port's tests make (shared/forge-cases.cjs). Every material a role takes by every
   maker of the category once per type and slot, the other parts the type's plain ones (short form, the level cycling
   through the slot levels; the texts at a role, maker and material's first case; Mythilium and Outlaw's crude materials
   too, as decode takes them); every one-maker piece of each type; every rune on every type (short); rune slots 0–2 filled,
   two element runes ("Warded"); the Vampiric maker's pieces. */
const SOURCES = ["scripts/forge-engine.js"];
const { itemOutput, armorDefaults, armorMakers, armorMaterials, armorId, LEVELS } = require("../shared/forge-cases.cjs");

function cases(FE) {
  const list = [], seen = new Set();
  let count = 0;
  // Each material and maker once per type and slot.
  for (const type of FE.ARMOR_IDS) {
    const armor = FE.ARMORS[type], defaults = armorDefaults(FE, type);
    armor.parts.forEach((role, slot) => {
      for (const material of armorMaterials(FE, role)) for (const maker of armorMakers(FE, armor.category)) {
        const id = armorId(FE, type, LEVELS[count++ % LEVELS.length], defaults.map((part, index) => index === slot ? { shape: role, maker, material } : part));
        const key = [role, slot, maker, material].join("/");
        list.push(seen.has(key) ? { id, lean: "armor" } : { id, lean: "armor", slot, texts: true });
        seen.add(key);
      }
    });
  }
  // Every one-maker piece: each maker of the category, each role's first natural material no Outlaw needs.
  for (const type of FE.ARMOR_IDS) for (const maker of armorMakers(FE, FE.ARMORS[type].category))
    list.push({ id: armorId(FE, type, LEVELS[count++ % LEVELS.length], armorDefaults(FE, type).map(part => ({ ...part, maker }))) });
  // Every rune on every type.
  for (const type of FE.ARMOR_IDS) for (const rune of FE.RUNE_IDS) list.push({ id: armorId(FE, type, 60, armorDefaults(FE, type), 1, [rune]), lean: "armor" });
  // Rune slots 0–2, filled to each count up to them; two element runes; an element and a scaling rune.
  const fills = [[], ["empower"], ["tarot", "cinder"]];
  for (const type of ["full-plate", "leather-armor", "robe", "tower-shield"]) {
    for (let slots = 0; slots <= 2; slots++) for (let filled = 0; filled <= slots; filled++)
      list.push({ id: armorId(FE, type, 45, armorDefaults(FE, type), slots, fills[filled]) });
    list.push({ id: armorId(FE, type, 120, armorDefaults(FE, type), 2, ["day", "muscle"]) });
    list.push({ id: armorId(FE, type, 120, armorDefaults(FE, type), 2, ["vital-hit", "heft"]) });
  }
  // The Vampiric maker's pieces (light armour and clothing), main part and the others.
  for (const type of ["leather-armor", "garb"]) {
    const defaults = armorDefaults(FE, type);
    list.push({ id: armorId(FE, type, 80, defaults.map(part => ({ ...part, maker: "vampiric" }))) });
    list.push({ id: armorId(FE, type, 80, defaults.map((part, index) => index === 0 ? { ...part, maker: "vampiric" } : part)) });
    list.push({ id: armorId(FE, type, 80, defaults.map((part, index) => index === 2 ? { ...part, maker: "vampiric" } : part)) });
  }
  return list;
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases(old) {
    return cases(old.require("scripts/forge-engine.js"));
  },
  run(input, old) {
    return itemOutput(old.require("scripts/forge-engine.js"), input);
  },
};
