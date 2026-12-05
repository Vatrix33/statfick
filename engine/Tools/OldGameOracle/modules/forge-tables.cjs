/* The forge's tables (GM3 step 3; Docs/Game/Arms.md, "The records" and "How it works", step 3): forge-engine.js's tables
   as the old game holds them, one case per table, each the table itself (its entries in the old order, the order the
   ports' `order` fields keep, GM3-P45), so the converter writes the forge's records from them and the tests hold every
   record to them. The masterworks come whole, their effects keyed `kind` as the old table has them (step 8 compares
   those; GM3-P44), with the `placeholderArt` and `color` the records leave out. ARMOR_RUNE_EFFECTS isn't exported: its
   part is what armorTotals adds for each rune on a plain piece (one rune against none), measured through the old code.
   The exported constants and id lists come too, for the rules that stay code (Q9) and the orders. */
const SOURCES = ["scripts/forge-engine.js"];

// The tables as forge-engine.js exports them (the materials' tables and the derived lists included).
const TABLES = [
  "MAKERS", "ARMOR_MAKERS", "CASTER_MAKERS", "MATCHING_BONUS",
  "MATERIALS", "ARMOR_MATERIALS", "CASTER_HANDLES",
  "SHAPES", "ARMOR_PARTS", "WEAPONS", "CRIT", "ARMORS",
  "STONES", "INKS", "RUNES", "MASTERWORKS", "NATURAL_WEAPONS",
];
const CONSTANTS = [
  "RARITIES", "TIERS", "ALL_ELEMENTS", "ELEMENT_NAMES", "ELEMENT_PREFIX", "ARMOR_ELEMENT_PREFIX", "STAT_NAMES", "STAT_SHORT",
  "ELEMENT_SHARE", "RARITY_PRICE", "ARMOR_RUNE_RESIST", "MASTERWORK_PREFIXES", "MASTERWORK_MYTHILIUM_CHANCE",
  "RUNE_FIT_SHARE", "RUNE_REMOVAL_MULTIPLIER",
];
const LISTS = ["MAKER_IDS", "WEAPON_IDS", "REGULAR_IDS", "CASTER_IDS", "RUNE_IDS", "ARMOR_IDS", "MASTERWORK_IDS", "EXOTIC_IDS"];

// A plain piece with no rune of its own and room for one: Roundtable iron plates, linen lining, iron fittings.
const PLAIN_ARMOR = {
  type: "full-plate", level: 1, slots: 2, runes: [],
  parts: [{ shape: "plates", maker: "roundtable", material: "iron" }, { shape: "lining", maker: "roundtable", material: "linen" },
    { shape: "fittings", maker: "roundtable", material: "iron" }],
};

// What one rune adds to a piece's armour totals: the numbers that change, the resistances it adds, the scaling stat it sets.
function armorRuneEffect(FE, runeId) {
  const before = FE.armorTotals(PLAIN_ARMOR), after = FE.armorTotals({ ...PLAIN_ARMOR, runes: [runeId] });
  const effect = {}, resist = {};
  for (const [key, value] of Object.entries(after))
    if (typeof value === "number" && value !== before[key]) effect[key] = value - before[key];
  for (const [element, amount] of Object.entries(after.resist))
    if (amount !== (before.resist[element] || 0)) resist[element] = amount - (before.resist[element] || 0);
  return { effect, resist, scalingStat: after.scalingStat };
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases() {
    return [...TABLES.map(table => ({ table })), { table: "ARMOR_RUNE_EFFECTS" }, { constants: CONSTANTS }, { lists: LISTS }];
  },
  run(input, old) {
    const FE = old.require("scripts/forge-engine.js");
    if (input.table === "ARMOR_RUNE_EFFECTS") return Object.fromEntries(FE.RUNE_IDS.map(id => [id, armorRuneEffect(FE, id)]));
    if (input.table) {
      if (!FE[input.table]) throw new Error("forge-engine.js exports no " + input.table);
      return FE[input.table];
    }
    const names = input.constants || input.lists;
    return Object.fromEntries(names.map(name => {
      if (FE[name] === undefined) throw new Error("forge-engine.js exports no " + name);
      return [name, FE[name]];
    }));
  },
};
