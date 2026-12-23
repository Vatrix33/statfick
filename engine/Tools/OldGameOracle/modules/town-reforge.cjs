/* The reforge's rules (old-game/scripts/forge-engine.js, a pure module; GM6 step A1): why each of the four anvils takes a
   piece or not (every weapon, armour, masterwork and exotic, ids that are no piece); the parts that may take the place of
   part 1 and 2, as "maker/material" in the old order, for every shape under a main part of each rarity (a jewel's or gem's
   tier) and for every masterwork; and reforges, their new id and cost or why not: each part alone, both, the part it has
   already, parts of too high a rarity, of an outlaw, of another shape. town-anvil has the anvil itself. */
const { mulberry32 } = require("../shared/sheet-cases.cjs");
const { seedOf } = require("../shared/forge-cases.cjs");
const ANVILS = ["smith", "tailor", "institute", "hearth"];
const pair = part => part && part.maker + "/" + part.material;
module.exports = {
  where: "node",
  sources: ["scripts/forge-engine.js"],
  cases(old) {
    const FE = old.require("scripts/forge-engine.js"), list = [], { RARITIES } = FE, TYPES = [...FE.WEAPON_IDS, ...FE.ARMOR_IDS];
    const short = (...labels) => { const next = mulberry32(seedOf("reforge", ...labels)); return () => Math.floor(next() * 1000) / 1000; };
    const make = (type, level, random, options = {}) => FE.encode(FE.WEAPONS[type] ? FE.generate({ type, level, random, source: "loot", ...options }) : FE.generateArmor({ type, level, random, source: "loot", ...options }));
    const mastery = (key, random) => FE.encode(FE.generateMasterwork({ key, level: 60, random }));

    for (const type of TYPES) list.push({ anvils: make(type, 30, short("anvils", type)) });
    for (const key of [...FE.MASTERWORK_IDS, ...FE.EXOTIC_IDS]) list.push({ anvils: mastery(key, short("anvils", key)) });
    for (const id of ["weapon-forged-sword", "consumable-tripwire", FE.runeItemId(FE.RUNE_IDS[0]), "natural-weapon-beast-claws", ""]) list.push({ anvils: id });

    // One piece for each list of options there is: the part's shape, the kind (a lining's options are the armour's category's), the main part's rarity or tier.
    const seen = new Set(), rank = spec => { const main = spec.parts[0]; return main.tier ? "tier " + main.tier : (FE.isArmorSpec(spec) ? FE.ARMOR_MATERIALS : FE.MATERIALS)[main.material].rarity; };
    const listOptions = (id, about) => {
      const spec = FE.decode(id), kind = FE.isArmorSpec(spec) ? FE.ARMORS[spec.type].category : FE.WEAPONS[spec.type].caster ? "caster" : "weapon";
      for (const part of [1, 2]) {
        const key = [spec.masterwork || kind, spec.parts[part]?.shape, rank(spec)].join("|");
        if (seen.has(key)) continue;
        seen.add(key);
        list.push({ options: id, part, main: about || rank(spec) });
      }
    };
    for (const type of TYPES) {
      const random = short("options", type), left = new Set(FE.WEAPONS[type]?.caster ? ["tier 1", "tier 2", "tier 3"] : RARITIES.slice(0, 5));
      for (let tries = 0; left.size && tries < 4000; tries++) {
        const id = make(type, 1 + Math.floor(random() * 100), random);
        if (left.delete(rank(FE.decode(id)))) listOptions(id);
      }
    }
    for (const key of [...FE.MASTERWORK_IDS, ...FE.EXOTIC_IDS]) listOptions(mastery(key, short("options", key)), "masterwork");

    // Reforges: the parts asked for as [part 1, part 2], null where it stays.
    const reforge = (id, parts, anvil) => list.push({ reforge: id, parts, anvil });
    const pieces = [...TYPES.flatMap(type => [1, 2, 3].map(round => [type, round])), ...FE.MASTERWORK_IDS.flatMap(key => [1, 2].map(round => [key, round])), ...FE.EXOTIC_IDS.map(key => [key, 1])];
    for (const [key, round] of pieces) {
      const random = short("piece", key, round), pick = from => from[Math.floor(random() * from.length)], type = TYPES.includes(key) ? key : null;
      const id = type ? make(type, 1 + Math.floor(random() * 100), random) : mastery(key, random), spec = FE.decode(id), kind = FE.reforgeKind(spec);
      const anvil = type ? { weapon: "smith", armor: "smith", clothing: "tailor", caster: "institute" }[kind] : "hearth";
      const options = part => FE.reforgeOptions(spec, part).map(option => [option.maker, option.material]);
      const first = options(1), second = options(2);
      reforge(id, [pick(first) || null, null], anvil);
      reforge(id, [null, pick(second) || null], anvil);
      reforge(id, [pick(first) || null, pick(second) || null], round === 3 && anvil !== "institute" ? "hearth" : anvil);
    }
    const one = (type, level) => make(type, level, () => 0.5), sword = one("longsword", 30), plate = one("full-plate", 30), robe = one("robe", 30), staff = one("staff", 30), [, guard, handle] = FE.decode(sword).parts;
    const same = [guard.maker, guard.material];
    reforge(sword, [same, null], "smith"); reforge(sword, [same, [handle.maker, handle.material]], "smith");
    for (const anvil of [...ANVILS, "church"]) for (const id of [sword, plate, robe, staff]) reforge(id, [null, null], anvil);
    // Parts that may not go there: above the main part's rarity, an outlaw's or a vampire's, another shape's material, nobody's.
    for (const part of [[same[0], "mythilium"], ["outlaw", same[1]], ["vampiric", same[1]], ["hearthforge", "leather"], ["nobody", same[1]], [same[0], "nothing"]]) reforge(sword, [part, null], "smith");
    reforge(robe, [["olympus", "voidthread"], null], "tailor"); reforge(staff, [["elven", "mythilium"], null], "institute");
    return list;
  },
  run(input, old) {
    const FE = old.require("scripts/forge-engine.js");
    if (input.anvils !== undefined) { const spec = FE.decode(input.anvils); return { kind: FE.reforgeKind(spec), ...Object.fromEntries(ANVILS.map(anvil => [anvil, FE.reforgeReason(spec, anvil)])) }; }
    if (input.options) return FE.reforgeOptions(FE.decode(input.options), input.part).map(pair);
    const parts = [null, ...input.parts.map(part => part && { maker: part[0], material: part[1] })];
    return FE.reforge(input.reforge, parts, input.anvil);
  },
};
