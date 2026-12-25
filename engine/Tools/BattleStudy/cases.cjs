"use strict";
/* The balance study's candidate fights (Tools/Scripts/battle-study.sh; Docs/Game/Combat.md, "The balance study"):
     node cases.cjs <the old game's folder> <the file to write>
   Parties as the levelling rules make them (10 in each attribute, 1 more in each and 5 free points a level) with forged gear
   of their level and two potions, against the old game's own encounter groups with their real enemies, armed as it arms
   them (OldGameOracle/shared/battle/fighters.cjs). Then the same parties with a caster among their enemies. The same on
   every run. The study plays them all a few times and keeps those that can go either way. */
const fs = require("fs"), path = require("path");
const [root, out] = process.argv.slice(2).map(p => path.resolve(p));
const old = { require: p => require(path.join(root, p)), json: p => JSON.parse(fs.readFileSync(path.join(root, p), "utf8")) };
const kit = require("../OldGameOracle/shared/battle/fighters.cjs")(old), { FE, ATTRIBUTES } = kit;

const bestiary = {};
for (const file of fs.readdirSync(path.join(root, "enemies")).sort())
  if (file.endsWith(".json") && file !== "index.json") { const enemy = old.json("enemies/" + file); bestiary[enemy.name] = enemy; }
const lookup = id => (typeof id === "string" && (FE.buildTemplateItem?.(id) || FE.templateItem?.(id) || FE.item?.(id))) || null;

// Every group of the regions' tables with at most six enemies, all of them armed and none unique.
const encounters = old.require("scripts/encounter-engine.js"), groups = [];
const plain = enemy => enemy && !enemy.unique && (enemy.equipment?.primaryHand || enemy.naturalWeapon);
for (const tables of Object.entries(encounters).filter(([key]) => /^tables$|Tables$/.test(key)).map(([, tables]) => tables))
  for (const zone in tables) for (const entry of tables[zone])
    for (const draw of [0, 0.5, 0.999]) {
      const names = entry.create(() => draw);
      if (names.every(name => plain(bestiary[name])) && names.length <= 6 && !groups.some(group => group.names.join() === names.join()))
        groups.push({ level: entry.level, names });
    }

const OWN = ["naturalWeapon", "baseArmor", "maxHpPercent", "maxManaPercent", "turnStartManaPercent", "attackElement"];
function foe(name, random) {
  const enemy = bestiary[name], armed = { equipment: { ...enemy.equipment }, classLevels: enemy.classLevels, inventory: [] };
  FE.armCharacter(armed, enemy.level, lookup, random, 0.3);
  const equipment = Object.fromEntries(Object.entries(armed.equipment).filter(([, id]) => id));
  if (Object.values(equipment).some(id => /^forge-/.test(id))) throw new Error(name + " still has a placeholder: " + JSON.stringify(equipment));
  return { name, race: enemy.raceId, level: enemy.level, attributes: enemy.stats, equipment, resistances: enemy.resistances,
    ...Object.fromEntries(OWN.filter(key => enemy[key] !== undefined && enemy[key] !== null).map(key => [key, enemy[key]])) };
}

const pick = (list, random) => list[Math.floor(random() * list.length)];
const both = item => ({ primaryHand: item, offHand: item });
const BUILDS = {
  blade: { points: { strength: 0.40, vitality: 0.30, dexterity: 0.20, speed: 0.10 }, armor: "full-plate",
    hands: (level, random) => ({ primaryHand: kit.weapon(pick(["longsword", "axe", "mace"], random), level, random), offHand: kit.armour("kite-shield", level, random) }) },
  great: { points: { strength: 0.45, vitality: 0.25, dexterity: 0.20, speed: 0.10 }, armor: "chainmail",
    hands: (level, random) => both(kit.weapon(pick(["greatsword", "greataxe", "spear"], random), level, random)) },
  bow: { points: { dexterity: 0.50, vitality: 0.25, speed: 0.15, luck: 0.10 }, armor: "leather-armor",
    hands: (level, random) => both(kit.weapon(pick(["longbow", "shortbow", "compoundbow"], random), level, random)) },
  // A sturdy one, with a shield and mail: enemies go for one in a robe first, who falls after a turn or two and shows nothing.
  mage: { points: { intelligence: 0.35, vitality: 0.40, wisdom: 0.15, mind: 0.10 }, armor: "splint-mail",
    hands: (level, random) => ({ primaryHand: kit.weapon("wand", level, random), offHand: kit.armour("kite-shield", level, random) }) },
};
const POTIONS = [[1, "lesser-health"], [10, "health"], [25, "greater-health"], [40, "superior-health"], [60, "ultimate-health"]];
const RACES = ["human", "elf", "dwarf", "dark-elf", "goliath", "half-beast"].filter(id => kit.playable.includes(id));
function hero(build, level, random) {
  const { points, hands, armor } = BUILDS[build], free = 5 * (level - 1);
  const attributes = Object.fromEntries(ATTRIBUTES.map(key => [key, 10 + (level - 1) + Math.round(free * (points[key] || 0))]));
  const potion = "consumable-potion-of-" + POTIONS.filter(([from]) => level >= from).at(-1)[1];
  const equipment = { ...hands(level, random), armor: kit.armour(armor, level, random) };
  return { race: pick(RACES, random), level, attributes, equipment, items: [potion, potion], casts: build === "mage" };
}

const LEVELS = [3, 8, 13, 18, 25, 33, 42, 52, 62, 72, 88];
// The set a party belongs to, its name, who is in it.
const PARTIES = [
  ["fighters", "blade", "blade"], ["fighters", "bow", "bow"], ["fighters", "great", "great"], ["fighters", "two bows", "bow", "bow"], ["fighters", "blade+bow+great", "blade", "bow", "great"],
  ["caster", "blade+mage", "blade", "mage"], ["caster", "blade+bow+mage", "blade", "bow", "mage"], ["casters", "blade+mage+mage", "blade", "mage", "mage"],
];
const cases = [], casters = {};
for (const level of LEVELS)
  for (const [set, party, ...builds] of PARTIES) {
    const random = kit.generator("e1", party, level).random;
    const heroes = builds.map(build => hero(build, level, random));
    if (set === "casters") casters[level] = heroes.find(one => one.casts);
    let near = groups.filter(group => group.level >= level - 3 && group.level <= level + 6 + 6 * builds.length);
    if (near.length < 6) near = [...groups].sort((a, b) => Math.abs(a.level - level - 5) - Math.abs(b.level - level - 5)).slice(0, 10);
    // Fourteen or so, spread evenly over the levels in reach; for the larger parties also half of them doubled.
    near.sort((a, b) => a.level - b.level);
    const step = Math.max(1, near.length / 14), chosen = [];
    for (let i = random() * step; i < near.length; i += step) chosen.push(near[Math.floor(i)].names);
    if (builds.length > 1) chosen.push(...chosen.filter((_, i) => i % 2 === 0).map(names => [...names, ...names].slice(0, 6)));
    for (const names of chosen) cases.push({ set, party, level, heroes, foes: names.map(name => foe(name, random)) });
  }
// The same with a caster of the party's level among the enemies: what one puts on the heroes.
for (const one of cases.filter(one => one.set === "fighters"))
  cases.push({ ...one, set: "against", foes: [...one.foes, { ...casters[one.level], name: "Caster", items: undefined }] });
fs.writeFileSync(out, JSON.stringify(cases));
console.error(`${groups.length} groups of enemies, ${cases.length} candidate fights`);
