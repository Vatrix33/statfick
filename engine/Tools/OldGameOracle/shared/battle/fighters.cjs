"use strict";
/* The battle modules' fighters (GM5 step A1), made in Node for their case lists: the old game's races and items by id,
   random fighters from a seed, scenes built from them. No class anywhere: the classes' part of a battle is step A8's. */
const { mulberry32 } = require("../sheet-cases.cjs");
const { seedOf } = require("../forge-cases.cjs");
const ATTRIBUTES = ["strength", "vitality", "mind", "dexterity", "intelligence", "wisdom", "speed", "luck"];
const ELEMENTS = ["basic", "fire", "water", "holy", "lightning", "blood", "dark", "ice", "earth", "wind", "nature", "death"];

module.exports = old => {
  const FE = old.require("scripts/forge-engine.js");
  const races = old.json("objects/races.json");
  const artifacts = old.json("objects/artifacts.json");
  const consumables = old.json("objects/consumables.json");
  const playable = races.filter(race => race.playable !== false).map(race => race.id);
  const half = () => 0.5;
  // Items by id, every draw at a half unless a source is given.
  const weapon = (type, level, random = half) => FE.encode(FE.generate({ type, level, random, source: "loot" }));
  const armour = (type, level, random = half) => FE.encode(FE.generateArmor({ type, level, random, source: "loot" }));
  const masterwork = (key, level, random = half) => FE.encode(FE.generateMasterwork({ key, level, random }));
  const SHIELDS = ["buckler", "kite-shield", "tower-shield"], SUITS = FE.ARMOR_IDS.filter(id => !SHIELDS.includes(id));
  const ONE_HANDED = FE.WEAPON_IDS.filter(id => FE.WEAPONS[id].handed === 1 && !FE.CASTER_IDS.includes(id));

  // A fighter with the same number in each attribute but those named: easy to follow by hand.
  const plain = ({ level = 30, base = 40, attributes = {}, ...rest } = {}) =>
    ({ race: "human", level, attributes: { ...Object.fromEntries(ATTRIBUTES.map(key => [key, base])), ...attributes }, ...rest });

  function generator(...labels) {
    const random = mulberry32(seedOf("battle", ...labels));
    const int = (low, high) => low + Math.floor(random() * (high - low + 1));
    const pick = list => list[Math.floor(random() * list.length)];
    const chance = p => random() < p;
    // Attributes as a level gives them: 10 and about four points a level, spread unevenly.
    const attributes = level => {
      const weights = ATTRIBUTES.map(() => 0.2 + random()), total = weights.reduce((sum, weight) => sum + weight, 0);
      return Object.fromEntries(ATTRIBUTES.map((key, index) => [key, Math.round(10 + weights[index] / total * 8 * level * (0.8 + 0.4 * random()))]));
    };
    // What it holds and wears; a two-handed weapon sits in both hands, as the old game keeps it.
    function equipment(level, { artifact = 0.5, masterworks = 0 } = {}) {
      const worn = {}, at = Math.max(1, Math.min(100, level + int(-3, 3)));
      if (chance(0.9)) {
        const type = pick(FE.WEAPON_IDS), id = weapon(type, at, random);
        worn.primaryHand = id;
        if (FE.WEAPONS[type].handed === 2) worn.offHand = id;
        else if (chance(0.7)) worn.offHand = chance(0.5) ? armour(pick(SHIELDS), at, random) : weapon(pick(ONE_HANDED), at, random);
      }
      if (chance(0.8)) worn.armor = armour(pick(SUITS), at, random);
      const plainArtifacts = artifacts.filter(item => item.rarity !== "masterwork" || masterworks);
      if (chance(artifact)) worn.artifact1 = pick(plainArtifacts).id;
      if (chance(artifact)) { const second = pick(plainArtifacts).id; if (second !== worn.artifact1) worn.artifact2 = second; }
      return worn;
    }
    function fighter(options = {}) {
      const level = options.level || int(1, 100);
      return { race: options.race || pick(races).id, level, attributes: attributes(level), equipment: equipment(level, options) };
    }
    return { random, int, pick, chance, attributes, equipment, fighter };
  }

  // A case's draws come from its own name, so they don't move when another case is added.
  const scene = (name, rest) => ({ name, seed: seedOf("scene", name), ...rest });
  return { FE, races, artifacts, consumables, playable, weapon, armour, masterwork, plain, generator, scene, SHIELDS, SUITS, ONE_HANDED, ATTRIBUTES, ELEMENTS };
};
