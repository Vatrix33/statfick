"use strict";
/* What the town modules' case lists are made of (GM6 step A1), in Node: the old game's goods by id, a settlement's shelves
   filled without a draw, and a visit's frame. Seeds come from a case's own name, so adding a case moves no other's draws. */
const { json } = require("./kit.cjs");
const { seedOf } = require("../forge-cases.cjs");

const SETTLEMENTS = json("Object.values(WorldRules.regions).flatMap(region => WorldRules.settlementsForRegion(region.id).map(place => ({ region: region.id, id: place.id, castle: place.kind === 'Castle city' })))");
const ALCHEMY = json("({ ingredients: AlchemyData.INGREDIENTS, recipes: AlchemyData.RECIPES })");

module.exports = old => {
  const kit = require("../battle/fighters.cjs")(old), { FE, generator } = kit;
  const spells = old.json("objects/spells.json");
  const traps = kit.consumables.filter(item => !item.potion && !item.poison);
  const clothing = type => FE.ARMORS[type].category === "clothing";
  const HEAVY = FE.ARMOR_IDS.filter(type => !clothing(type)), CLOTHES = FE.ARMOR_IDS.filter(clothing), WEAPONS = FE.WEAPON_IDS.filter(type => !FE.CASTER_IDS.includes(type) && !FE.WEAPONS[type].onlyMaker);
  const forged = (types, level, random) => { const type = types[Math.floor(random() * types.length)]; return FE.encode(FE.WEAPONS[type] ? FE.generate({ type, level, random, source: "shop" }) : FE.generateArmor({ type, level, random, source: "shop" })); };

  /** A settlement's shelves as the old game would accept them, from a name: a Bloody Mary first where it is offered. */
  function shelves(name, { castle = false, level = 20, offer = null, ...given } = {}) {
    const { random, pick, int } = generator("shelves", name), some = (count, make) => { const ids = new Set(); while (ids.size < count) ids.add(make()); return [...ids]; };
    const one = id => [id, 1], several = id => [id, castle ? int(3, 6) : int(2, 4)], rarer = ALCHEMY.ingredients.filter(entry => entry.rarity !== "common");
    return {
      blacksmith: [...(offer ? [kit.masterwork(offer, level, random)] : []), ...some(castle ? 5 : 3, () => forged(WEAPONS, level, random)), ...some((castle ? 4 : 3) - (offer ? 1 : 0), () => forged(HEAVY, level, random))].map(one),
      tailor: some(castle ? 6 : 4, () => forged(CLOTHES, level, random)).map(one),
      general: some(castle ? 8 : 5, () => pick(traps).id).map(several),
      tower: castle ? some(6, () => forged(FE.CASTER_IDS, level, random)).map(one) : [],
      spells: castle ? spells.filter(spell => spell.tier === 1 && spell.shopAvailable !== false).slice(0, 12).map(spell => spell.id) : [],
      potions: some(castle ? 8 : 5, () => pick(kit.consumables.filter(item => item.alchemy)).id).map(several),
      ingredients: [...ALCHEMY.ingredients.filter(entry => entry.rarity === "common").map(entry => [entry.id, 10]), ...some(castle ? 5 : 3, () => pick(rarer).id).map(id => [id, 2])],
      recipes: some(3, () => pick(ALCHEMY.recipes.slice(2)).id),
      ...given,
    };
  }
  /** The Institute of Magic's shelves (GM7) from a name, all of its own make, with twelve spells the hero's level may learn. */
  const taught = (level, count, pick) => { const ids = new Set(), pool = spells.filter(spell => spell.shopAvailable !== false && Math.max(1, (spell.tier - 1) * 10) <= level); while (ids.size < count) ids.add(pick(pool).id); return [...ids]; };
  function institute(name, { level = 20, ...given } = {}) {
    const { random, pick } = generator("institute", name), some = (count, make) => { const ids = new Set(); while (ids.size < count) ids.add(FE.encode(make())); return [...ids].map(id => [id, 1]); }, maker = "institute-of-magic";
    return {
      tower: some(6, () => FE.generate({ level, random, source: "shop", casterShare: 1, maker })),
      clothing: [...some(6, () => FE.generateArmor({ level, random, source: "shop", maker, types: CLOTHES })), [kit.masterwork("doctors-orders", level, random), 1]],
      spells: taught(level, 12, pick), ...given,
    };
  }
  const visit = (name, rest) => ({ name, seed: seedOf("visit", name), ...rest });
  return { ...kit, ...ALCHEMY, SETTLEMENTS, HEAVY, CLOTHES, WEAPONS, forged, traps, spells, shelves, institute, taught, visit, seedOf };
};
