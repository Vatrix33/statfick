/* The forge's generators (GM3 step 7; Docs/Game/Arms.md, "How it works", step 7): forge-engine.js's generate (regular
   weapons, staffs and wands), generateArmor, generateMasterwork and armCharacter, each case with the draws it takes: the
   case list runs the generator on a seeded source of short draws (or a constant one) and keeps what it drew; run replays
   exactly those draws and gives the spec, its id and how many draws were taken (the port must take the same, in the same
   order). Every weapon and armour type and every masterwork at the slot levels, from shops and as loot; the options
   (a random type, the caster share, the rarity cap and a fixed rarity, a staff's element, a fixed maker, Vampiric parts,
   a list of armour types, levels outside 1–200); armCharacter over the placeholders' cases (one hand, both, a shield,
   two-handed, armour, a vampire, the inventory and the items it won't drop). */
const SOURCES = ["scripts/forge-engine.js"];
const { recorder, scripted, short, constant, seedOf, attempt, LEVELS } = require("../shared/forge-cases.cjs");

const copy = value => JSON.parse(JSON.stringify(value));
const level = value => value === "NaN" ? NaN : value;

// One generator call on a draw source: the spec, or the armed character.
function call(FE, input, random) {
  switch (input.generator) {
    case "generate": return FE.generate({ ...input.options, level: level(input.options.level), random });
    case "generateArmor": return FE.generateArmor({ ...input.options, level: level(input.options.level), random });
    case "generateMasterwork": return FE.generateMasterwork({ key: input.key, level: level(input.level), random });
    case "armCharacter": return FE.armCharacter(copy(input.character), level(input.enemyLevel), FE.item, random, ...(input.runeFillChance === undefined ? [] : [input.runeFillChance]));
    default: throw new Error("no generator " + input.generator);
  }
}

// The cases before their draws: each with the source its draws come from (a seed's short draws, or a constant).
function plans(FE) {
  const list = [];
  const add = (input, source) => list.push({ input, source });
  const seeded = (...labels) => ({ seed: seedOf("generate", ...labels) });
  FE.WEAPON_IDS.forEach((type, t) => LEVELS.forEach(at => {
    add({ generator: "generate", options: { type, level: at, source: "shop" } }, seeded(type, at, "shop"));
    add({ generator: "generate", options: { type, level: at, source: "loot", runeFillChance: 0.5, allowVampiric: t % 2 === 1 } }, seeded(type, at, "loot"));
  }));
  for (const at of LEVELS) for (const casterShare of [undefined, 0, 1])
    add({ generator: "generate", options: { level: at, source: at % 2 ? "shop" : "loot", ...(casterShare === undefined ? {} : { casterShare }) } }, seeded("any", at, casterShare));
  for (const maxRarity of ["common", "uncommon", "rare", "epic", "legendary", "masterwork", "bogus"]) for (const type of ["longsword", "staff"])
    add({ generator: "generate", options: { type, level: 100, source: "loot", maxRarity } }, seeded(type, "max", maxRarity));
  for (const rarity of [...FE.RARITIES, "bogus"]) for (const type of ["longsword", "crossbow", "staff", "wand"])
    add({ generator: "generate", options: { type, level: 40, source: "loot", rarity } }, seeded(type, "rarity", rarity));
  for (const element of [...new Set(Object.values(FE.STONES).map(stone => stone.element)), "bogus"]) for (const type of FE.CASTER_IDS)
    add({ generator: "generate", options: { type, level: 60, source: "loot", element } }, seeded(type, "element", element));
  for (const maker of [...FE.MAKER_IDS, "bogus"]) for (const type of ["longsword", "club", "staff", "wand"])
    add({ generator: "generate", options: { type, level: 70, source: "loot", maker, allowVampiric: maker === "vampiric" } }, seeded(type, "maker", maker));
  for (const at of [0, -5, 201, 250, 1.5, "NaN"]) add({ generator: "generate", options: { type: "greatsword", level: at, source: "loot" } }, seeded("greatsword", at));
  FE.ARMOR_IDS.forEach((type, t) => LEVELS.forEach(at => {
    add({ generator: "generateArmor", options: { type, level: at, source: "shop" } }, seeded(type, at, "shop"));
    add({ generator: "generateArmor", options: { type, level: at, source: "loot", runeFillChance: 0.6, allowVampiric: t % 2 === 1 } }, seeded(type, at, "loot"));
  }));
  for (const at of LEVELS) add({ generator: "generateArmor", options: { level: at, source: "loot", runeFillChance: 1 } }, seeded("any-armor", at));
  for (const types of [["robe", "coat"], ["kite-shield"], ["bogus"], []]) add({ generator: "generateArmor", options: { level: 30, source: "loot", types } }, seeded("types", ...types));
  for (const maker of [...Object.keys(FE.ARMOR_MAKERS), "bogus"]) for (const types of [null, ["full-plate", "robe", "buckler"]])
    add({ generator: "generateArmor", options: { level: 90, source: "loot", maker, ...(types ? { types } : {}) } }, seeded("armor-maker", maker, Boolean(types)));
  for (const rarity of [...FE.RARITIES, "bogus"]) add({ generator: "generateArmor", options: { type: "brigandine", level: 40, source: "loot", rarity } }, seeded("armor-rarity", rarity));
  for (const maxRarity of ["common", "rare", "legendary", "bogus"]) add({ generator: "generateArmor", options: { type: "garb", level: 100, source: "loot", maxRarity } }, seeded("armor-max", maxRarity));
  for (const at of [0, 250, 1.5, "NaN"]) add({ generator: "generateArmor", options: { type: "chainmail", level: at, source: "loot" } }, seeded("chainmail", at));
  for (const key of [...FE.MASTERWORK_IDS, "bogus"]) for (const at of LEVELS) add({ generator: "generateMasterwork", key, level: at }, seeded(key, at));
  for (const draw of [0, 0.999]) {
    for (const type of FE.WEAPON_IDS) add({ generator: "generate", options: { type, level: 100, source: "loot", runeFillChance: 1, allowVampiric: true } }, { constant: draw });
    for (const type of FE.ARMOR_IDS) add({ generator: "generateArmor", options: { type, level: 100, source: "loot", runeFillChance: 1, allowVampiric: true } }, { constant: draw });
    for (const key of FE.MASTERWORK_IDS) add({ generator: "generateMasterwork", key, level: 100 }, { constant: draw });
    add({ generator: "generate", options: { level: 100, source: "loot" } }, { constant: draw });
  }
  // Draws equal to a chance, on each side of the old comparisons: 0 against a caster share of 0, 0.5 against a rune fill
  // chance of 0.5, 0.2 against the epic rune's 20 %.
  add({ generator: "generate", options: { level: 100, source: "loot", casterShare: 0 } }, { constant: 0 });
  for (const draw of [0.5, 0.2]) {
    const runeFillChance = draw === 0.5 ? 0.5 : 1;
    add({ generator: "generate", options: { type: "longsword", level: 100, source: "loot", runeFillChance } }, { constant: draw });
    add({ generator: "generateArmor", options: { type: "full-plate", level: 100, source: "loot", runeFillChance } }, { constant: draw });
  }
  const character = (primaryHand, offHand, armor, extra = {}) => ({ equipment: { primaryHand, offHand, armor }, inventory: [primaryHand, offHand, armor].filter(Boolean), ...extra });
  const forged = "weapon-forged-longsword-50-rtste-rtiro-rtoak-s0";
  const bearers = [
    { classLevels: {} }, character(null, null, null), character(forged, null, null),
    character("forge-weapon-1-longsword+rapier", null, "forge-armor-chainmail"), character("forge-weapon-2-greatsword+zweihander", "forge-weapon-2-greatsword+zweihander", null),
    character("forge-weapon-1-longsword+rapier", "forge-weapon-1-longsword+rapier", null), character("forge-weapon-2-longsword", "forge-weapon-2-longsword", null),
    character("forge-weapon-2-dagger+greatsword", "forge-weapon-2-dagger+greatsword", null),
    character("forge-weapon-1-mace", "forge-armor-kite-shield", "forge-armor-full-plate+splint-mail~epic"), character("forge-weapon-1-axe", forged, null),
    character("forge-weapon-2-greataxe", forged, null), character(forged, "forge-weapon-1-dagger", null), character("forge-weapon-1-staff", "forge-armor-buckler", null),
    character("forge-weapon-2-staff@fire", null, "forge-armor-robe+coat"), character("forge-weapon-2-staff+wand~rare@ice", null, null),
    character("forge-weapon-1-longsword", "forge-weapon-1-dagger~legendary", "forge-armor-leather-armor", { classLevels: { vampire: 3 } }),
    character("forge-weapon-2-warbow", null, "forge-armor-garb", { classLevels: { vampire: "2" }, noDropItems: ["forge-weapon-2-warbow", "potion", "forge-armor-garb"] }),
    character("forge-weapon-1-longsword", null, null, { inventory: ["forge-weapon-1-longsword", "potion", "forge-armor-robe", "forge-weapon-1-longsword", forged], noDropItems: [] }),
    character("forge-armor-chainmail", "forge-weapon-1-dagger", "forge-weapon-1-dagger"), character("weapon-iron-sword-meele", null, "armor-old-plate"),
    { equipment: { primaryHand: "forge-weapon-1-rapier", offHand: null, armor: null } },
  ];
  bearers.forEach((bearer, b) => [1, 30, 100, 199].forEach((enemyLevel, e) =>
    add({ generator: "armCharacter", character: bearer, enemyLevel, ...(e === 1 ? { runeFillChance: 0 } : e === 2 ? { runeFillChance: 1 } : {}) }, seeded("arm", b, enemyLevel))));
  for (const enemyLevel of [0, "NaN", 250]) add({ generator: "armCharacter", character: bearers[3], enemyLevel }, seeded("arm-level", enemyLevel));
  return list;
}

// What a case gives: the spec and its id, or the armed character's slots, inventory and the items it won't drop.
function output(FE, input, result) {
  if (input.generator !== "armCharacter") return { spec: result, id: result ? FE.encode(result) : null };
  return {
    equipment: result.equipment ? { primaryHand: result.equipment.primaryHand ?? null, offHand: result.equipment.offHand ?? null, armor: result.equipment.armor ?? null } : null,
    inventory: result.inventory ?? null, noDropItems: result.noDropItems ?? null,
  };
}

// A case's draws: what the generator took before it returned, or before it threw (a few options the game never gives
// leave the old code reading a part that isn't there; encode throws on a part with no maker).
function draws(FE, input, source) {
  const { draws, random } = recorder(source.seed !== undefined ? short(source.seed) : constant(source.constant));
  try {
    output(FE, input, call(FE, input, random));
  } catch {
    // the case's output says what it threw
  }
  return draws;
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases(old) {
    const FE = old.require("scripts/forge-engine.js");
    return plans(FE).map(({ input, source }) => ({ ...input, draws: draws(FE, input, source) }));
  },
  run(input, old) {
    const FE = old.require("scripts/forge-engine.js");
    const { random, used } = scripted(input.draws);
    return { ...attempt(() => output(FE, input, call(FE, input, random))), used: used() };
  },
};
