/* The forge's level curves (GM3 step 7; Docs/Game/Arms.md, "How it works", step 7): forge-engine.js's levelCurve,
   rarityOdds and tierOdds at every level 1–200 and at levels outside or between them (0, −5, 201, 250, 1.5, 99.9, NaN),
   with what the curve makes of one plain piece per type at each level 1–200 (a weapon's base power, scaling ratios and
   price; a staff's or wand's base power, primary ratio and price; armour's armour, scaling ratio and price) and of the
   natural weapons at every level given; a few pieces and the natural weapons whole (past Level 100 and below 1); each
   type's plain id, for the tests to build them. */
const SOURCES = ["scripts/forge-engine.js"];
const { full, weaponDefaults, weaponId, armorDefaults, armorId } = require("../shared/forge-cases.cjs");

// A type's plain piece at a level: the regular types' and armour's plain parts, a staff's or wand's first options.
function plainId(FE, type, level) {
  if (FE.ARMORS[type]) return armorId(FE, type, level, armorDefaults(FE, type));
  if (!FE.WEAPONS[type].caster) return weaponId(FE, type, level, weaponDefaults(FE, type));
  const role = FE.WEAPONS[type].caster, makes = part => Object.keys(FE.CASTER_MAKERS).find(id => FE.CASTER_MAKERS[id].parts.includes(part));
  return `weapon-forged-${type}-${level}-${FE.MAKERS[makes(role)].code}${Object.values(FE.STONES)[0].code}2-${FE.MAKERS[makes("handle")].code}`
    + `${Object.values(FE.CASTER_HANDLES)[0].code}-${FE.MAKERS[makes("inscription")].code}${Object.values(FE.INKS)[0].code}`;
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases() {
    const levels = Array.from({ length: 200 }, (_, index) => index + 1);
    return [
      ...levels.map(level => ({ level })), ...[0, -5, 201, 250, 1.5, 99.9, NaN].map(level => ({ level })),
      ...["longsword", "lance", "staff", "full-plate", "tower-shield"].flatMap(type => [101, 150, 200].map(level => ({ type, level }))),
      ...["beast-claws", "stardragon-claws", "vulcanic-ram-horns"].flatMap(natural => [1, 77, 200, 250, -5].map(level => ({ natural, level }))),
      { natural: "bogus", level: 5 }, { plainIds: true },
    ];
  },
  run(input, old) {
    const FE = old.require("scripts/forge-engine.js");
    // Each type's plain id at Level 1 as [what comes before the level, what comes after], for the tests to build at any level.
    if (input.plainIds) return Object.fromEntries([...FE.REGULAR_IDS, ...FE.CASTER_IDS, ...FE.ARMOR_IDS].map(type => {
      const id = plainId(FE, type, 1), at = id.indexOf("-1-", type.length);
      return [type, [id.slice(0, at + 1), id.slice(at + 3)]];
    }));
    const level = input.level === "NaN" ? NaN : input.level;
    if (input.natural) return full(FE, FE.naturalWeapon(input.natural, level));
    if (input.type) return full(FE, FE.item(plainId(FE, input.type, level)));
    const naturals = Object.keys(FE.NATURAL_WEAPONS).map(kind => {
      const item = FE.naturalWeapon(kind, level);
      return [item.level, item.basePower, item.primary.ratio, item.secondary.ratio];
    });
    const out = { levelCurve: FE.levelCurve(level), rarityOdds: FE.rarityOdds(level), tierOdds: FE.tierOdds(level), naturals };
    if (!Number.isInteger(level) || level < 1 || level > 200) return out;
    out.weapons = FE.REGULAR_IDS.map(type => {
      const item = FE.item(plainId(FE, type, level));
      return [item.basePower, item.primary.ratio, item.secondary.ratio, item.priceSilver];
    });
    out.casters = FE.CASTER_IDS.map(type => {
      const item = FE.item(plainId(FE, type, level));
      return [item.basePower, item.primary.ratio, item.priceSilver];
    });
    out.armor = FE.ARMOR_IDS.map(type => {
      const item = FE.item(plainId(FE, type, level));
      return [item.armorValue, item.scaling.ratio, item.priceSilver];
    });
    return out;
  },
};
