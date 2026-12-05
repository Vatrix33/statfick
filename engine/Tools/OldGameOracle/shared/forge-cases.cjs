"use strict";
/* The forge modules' shared helpers (GM3 step 7; Docs/Game/Arms.md, "How it works", step 7), made in Node over
   forge-engine.js (FE): the built items in the forms the port's tests read, the scripted draws, the default parts the
   case lists fill a piece with. Random spreads come from mulberry32 with fixed seeds (sheet-cases.cjs), so the lists are
   the same on every run. */
const { mulberry32 } = require("./sheet-cases.cjs");

// A draw source that hands out another's draws and keeps them: a case's scripted draws are the ones the old code took.
function recorder(source) {
  const draws = [];
  return { draws, random: () => { const draw = source(); draws.push(draw); return draw; } };
}

// The draws a case lists, handed out in order; running out is an error (the case list was made with exactly these).
function scripted(draws) {
  let next = 0;
  const random = () => {
    if (next >= draws.length) throw new Error("the scripted draws ran out");
    return draws[next++];
  };
  return { random, used: () => next };
}

// Runs a generator on a source, giving its result and the draws it took (the case's input).
function recorded(source, call) {
  const { draws, random } = recorder(source);
  const result = call(random);
  return { result, draws };
}

// A seeded source (mulberry32) or a constant one.
const seeded = seed => mulberry32(seed);
const constant = value => () => value;

// A seeded source of short draws (thousandths, 0–0.999), so the case lists that carry their draws stay small.
const short = seed => {
  const next = mulberry32(seed);
  return () => Math.floor(next() * 1000) / 1000;
};

// A seed from a case's labels (FNV-1a over their text), so a case's draws don't move when another case is added.
function seedOf(...labels) {
  let hash = 2166136261;
  for (const char of labels.join("|")) hash = Math.imul(hash ^ char.charCodeAt(0), 16777619) >>> 0;
  return hash;
}

/* A built item's own effects (GM3-P54): FE puts a masterwork's effect list first, unchanged (its MASTERWORKS entry's,
   GM3 step 8's records), then the item's own (a staff's or wand's spell effects, a weapon's or armour's spell cost).
   The head is checked here, on the old side, and only the tail goes to the port's tests. */
function ownEffects(FE, item) {
  const key = item.masterworkTemplate || item.masterwork || item.forged?.masterwork || null;
  const head = key ? FE.MASTERWORKS[key].effects : [];
  const effects = item.effects || [];
  if (JSON.stringify(effects.slice(0, head.length)) !== JSON.stringify(head))
    throw new Error(item.id + ": the effects don't start with its masterwork's (" + key + ")");
  return effects.slice(head.length);
}

// The whole built item as the port reads it: every field, its effects split (its own only), and the details' texts of
// its parts (describePart, matchingBonusText) when it is forged.
function full(FE, item) {
  if (item === null) return null;
  const { effects, ...rest } = item;
  const out = { ...rest, ownEffects: ownEffects(FE, item) };
  const spec = item.forged;
  if (spec && spec.parts) {
    out.parts = [0, 1, 2].map(index => FE.describePart(spec, index));
    out.matchingBonusText = FE.matchingBonusText(spec);
  }
  return out;
}

// An item, or what the old code threw building it.
function attempt(build) {
  try {
    return build();
  } catch (error) {
    return { throws: error.constructor.name, message: error.message };
  }
}

// A totals object with only what isn't nothing (0, null, an empty map): the bulk cases' short form.
const nonzero = totals => Object.fromEntries(Object.entries(totals).filter(([, value]) =>
  value !== 0 && value !== null && !(typeof value === "object" && !Object.keys(value).length)));

/* The bulk cases' short forms (the port's tests make the same from their whole form): the fields a part option, a rune or
   the level changes, the item's copies of its totals (hit, crit and pierce bonuses, final power, armour's percentages)
   left to the whole items. A weapon's: its name, rarity, price, shop, power, scalings' ratios and secondary stat, element
   (null for none), element share, own effects and its totals but what is nothing; armour's the same with its armour and
   scaling; a staff's or wand's: its texts, price and own effects. With "texts" (a weapon's or armour's first case of a
   shape, maker and material) its description and the part's details too; a staff's or wand's always has its part's. */
const pickKeys = (object, keys) => Object.fromEntries(keys.map(key => [key, object[key]]));
function lean(FE, item, { lean: kind, slot, texts }) {
  const whole = full(FE, item);
  if (kind === "caster") return { ...pickKeys(whole, ["name", "rarity", "description", "priceSilver", "ownEffects"]), part: whole.parts[slot] };
  const out = kind === "armor"
    ? { ...pickKeys(whole, ["name", "rarity", "priceSilver", "shopAvailable", "armorValue", "ownEffects"]), scaling: whole.scaling.ratio, scalingStat: whole.scaling.key,
      resistances: whole.resistances, totals: nonzero(whole.forged.totals) }
    : { ...pickKeys(whole, ["name", "rarity", "priceSilver", "shopAvailable", "basePower", "elementShare", "ownEffects"]), primary: whole.primary.ratio,
      secondary: whole.secondary.ratio, secondaryStat: whole.secondary.key, element: whole.element ?? null, totals: nonzero(whole.forged.totals) };
  if (texts) Object.assign(out, { description: whole.description, part: whole.parts[slot] });
  return out;
}

// The items modules' run: the item an id names (FE.item), whole or in a short form, or what building it threw.
const itemOutput = (FE, input) => attempt(() => input.lean ? lean(FE, FE.item(input.id), input) : full(FE, FE.item(input.id)));

// The levels the cases cycle through (the slot levels, the odds' anchors, Limitless's range).
const LEVELS = [1, 20, 40, 60, 85, 100, 150, 200];

// Part tokens of the ids.
const weaponToken = (FE, part) => part ? FE.MAKERS[part.maker].code + FE.MATERIALS[part.material].code : "x";
const armorToken = (FE, part) => FE.MAKERS[part.maker].code + FE.ARMOR_MATERIALS[part.material].code;
const runeCodes = (FE, runes) => runes.map(id => FE.RUNES[id].code).join("");

// A weapon type's plain parts: the first common option of each shape no Outlaw makes (the shop's).
function weaponDefaults(FE, type) {
  return FE.WEAPONS[type].parts.map(shape => {
    if (!shape) return null;
    const option = FE.partOptions(shape, 0, { allowOutlaw: false })[0] || FE.partOptions(shape, 0)[0];
    return { shape, ...option };
  });
}

// The armour makers of a category, in ARMOR_MAKERS' order, and the armour materials a role takes, in ARMOR_MATERIALS'.
const armorMakers = (FE, category) => Object.keys(FE.ARMOR_MAKERS).filter(id => FE.ARMOR_MAKERS[id].categories.includes(category));
const armorMaterials = (FE, role) => Object.values(FE.ARMOR_MATERIALS).filter(material => FE.ARMOR_PARTS[role].kinds.includes(material.kind)).map(material => material.id);

// An armour type's plain parts: its category's first maker who isn't Outlaw, the role's first natural material no Outlaw needs.
function armorDefaults(FE, type) {
  const armor = FE.ARMORS[type], maker = armorMakers(FE, armor.category).find(id => id !== "outlaw" && !FE.ARMOR_MAKERS[id].restricted);
  return armor.parts.map(role => ({ shape: role, maker,
    material: armorMaterials(FE, role).find(id => FE.ARMOR_MATERIALS[id].natural && !FE.ARMOR_MATERIALS[id].onlyOutlaw) }));
}

const weaponId = (FE, type, level, parts, slots = 0, runes = []) =>
  `weapon-forged-${type}-${level}-${parts.map(part => weaponToken(FE, part)).join("-")}-s${slots}${runeCodes(FE, runes)}`;
const armorId = (FE, type, level, parts, slots = 0, runes = []) =>
  `armor-forged-${type}-${level}-${parts.map(part => armorToken(FE, part)).join("-")}-s${slots}${runeCodes(FE, runes)}`;

module.exports = {
  mulberry32, recorder, scripted, recorded, seeded, constant, short, seedOf, ownEffects, full, attempt, nonzero, lean, itemOutput, LEVELS,
  weaponToken, armorToken, runeCodes, weaponDefaults, armorMakers, armorMaterials, armorDefaults, weaponId, armorId,
};
