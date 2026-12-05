/* The forged weapons as built items (GM3 step 7; Docs/Game/Arms.md, "How it works", step 7): forge-engine.js's item() for
   regular weapon ids, in the forms the port's tests make (shared/forge-cases.cjs: the whole item with its own effects
   (GM3-P54), its parts' details and its matching bonus; or a short form). Every (maker, material) option of every shape
   once per type and slot, the other parts the type's plain ones (short form, the level cycling through the slot levels;
   the texts at a shape, maker and material's first case); every one-maker piece of each type; every rune on every type
   (short); rune slots 0–3 filled; Mythilium where a type takes it; the makers who make no weapon parts on each part (the
   main part builds, the others throw in the old code). */
const SOURCES = ["scripts/forge-engine.js"];
const { itemOutput, weaponDefaults, weaponId, LEVELS } = require("../shared/forge-cases.cjs");

function cases(FE) {
  const list = [], seen = new Set();
  let count = 0;
  // Each option once per type and slot.
  for (const type of FE.REGULAR_IDS) {
    const defaults = weaponDefaults(FE, type);
    FE.WEAPONS[type].parts.forEach((shape, slot) => {
      if (!shape) return;
      for (let rarity = 0; rarity < 5; rarity++) for (const option of FE.partOptions(shape, rarity)) {
        const parts = defaults.map((part, index) => index === slot ? { shape, ...option } : part);
        const key = [shape, slot, option.maker, option.material].join("/");
        const id = weaponId(FE, type, LEVELS[count++ % LEVELS.length], parts);
        list.push(seen.has(key) ? { id, lean: "weapon" } : { id, lean: "weapon", slot, texts: true });
        seen.add(key);
      }
    });
  }
  // Every one-maker piece: each maker's first option of each shape, from the lowest rarity it has one.
  for (const type of FE.REGULAR_IDS) for (const maker of FE.MAKER_IDS) {
    const parts = FE.WEAPONS[type].parts.map(shape => {
      if (!shape) return null;
      for (let rarity = 0; rarity < 5; rarity++) {
        const option = FE.partOptions(shape, rarity, { onlyMaker: maker })[0];
        if (option) return { shape, ...option };
      }
      return undefined;
    });
    if (!parts.includes(undefined)) list.push({ id: weaponId(FE, type, LEVELS[count++ % LEVELS.length], parts) });
  }
  // Every rune on every type.
  for (const type of FE.REGULAR_IDS) for (const rune of FE.RUNE_IDS)
    list.push({ id: weaponId(FE, type, 60, weaponDefaults(FE, type), 1, [rune]), lean: "weapon" });
  // Rune slots 0–3, filled to each count up to them (runes of different groups).
  const fills = [[], ["muscle"], ["muscle", "tarot"], ["empower", "precision", "day"]];
  for (const type of ["longsword", "greatsword", "quarterstaff", "crossbow", "warbow"]) for (let slots = 0; slots <= 3; slots++)
    for (let filled = 0; filled <= slots; filled++) list.push({ id: weaponId(FE, type, 45, weaponDefaults(FE, type), slots, fills[filled]) });
  // Mythilium on each part where it fits (decode refuses the others), on its own and with a matching maker.
  for (const type of FE.REGULAR_IDS) FE.WEAPONS[type].parts.forEach((shape, slot) => {
    if (!shape) return;
    const defaults = weaponDefaults(FE, type);
    for (const maker of ["roundtable", "outlaw"]) {
      const id = weaponId(FE, type, 100, defaults.map((part, index) => index === slot ? { shape, maker, material: "mythilium" } : part));
      if (FE.decode(id)) list.push({ id });
    }
  });
  // The makers who make no weapon parts (no bonus) on each part: they decode; on the main part the piece builds.
  for (const type of ["longsword", "spear", "crossbow"]) {
    const defaults = weaponDefaults(FE, type);
    for (const maker of ["institute-of-magic", "church-of-talos", "vampiric"]) for (let slot = 0; slot < 3; slot++)
      list.push({ id: weaponId(FE, type, 30, defaults.map((part, index) => index === slot ? { ...part, maker } : part)) });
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
