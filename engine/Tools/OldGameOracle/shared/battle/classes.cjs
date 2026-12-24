"use strict";
/* The old classes for the battle modules (GM5 step A8), over fighters.cjs: what a class fights well with, whom it is made against,
   and which of its skills a battle without spells can show. The classes themselves aren't ported (GP-1): the scenes hold the
   port's kinds of effects to what the old game made of them. */
const fs = require("node:fs");
const path = require("node:path");

/** The class files, for a module's sources. */
const files = folder => fs.readdirSync(path.join(folder, "classes")).filter(name => name.endsWith(".json")).sort().map(name => "classes/" + name);

// Skills that wait for a spell, or do what only spells, the map or the bag know (GM7, GM8), and what no rule of a battle does.
const LATER = /^(attune-last-hit-element|cast-random-spell|copy-enemy-spell|mute-next-spell-percent|null-next-spell-percent|stormburst|devour-ready|keen-harvest|grant-camping-supplies|track-quarry|read-intent)$/;
const LISTS = ["effects", "onActivateEffects", "onHitEffects", "afterAttackEffects", "onExpireEffects"];

module.exports = (old, kit) => {
  const { weapon, armour } = kit;
  const catalogue = files(old.folder).map(file => {
    const { id, name, maxLevel, levels } = old.json(file), effects = levels.flatMap(level => level.effects), text = JSON.stringify(effects);
    const skills = effects.filter(effect => effect.type === "skill").map(skill => ({ ...skill, key: id + ":" + skill.id,
      kinds: LISTS.flatMap(list => (skill[list] || []).flatMap(effect => [effect.type, ...(effect.effects || []).map(inner => inner.type)])) }));
    return { id, name, maxLevel, text, skills };
  });
  const has = (one, pattern) => pattern.test(one.text);
  const inBothHands = id => ({ primaryHand: id, offHand: id });
  const at = 30, sword = weapon("longsword", at);

  /** What the class fights with as it is meant to: its weapon, its armour, a shield, two artifacts if it has a use for them. */
  function gear(one) {
    const worn = has(one, /"weaponType":"(bow|ranged)"|"requiredWeaponType":"bow"/) ? inBothHands(weapon("longbow", at))
      : has(one, /unarmed|"beast-claws"/) ? {} : { primaryHand: sword };
    if (has(one, /"armorType":"shield"/)) worn.offHand = armour("kite-shield", at);
    worn.armor = armour(has(one, /"condition":"heavy-armor"|"armorType":"heavy"/) ? "chainmail" : has(one, /"condition":"clothing"/) ? "coat" : "leather-armor", at);
    if (has(one, /artifact/)) Object.assign(worn, { artifact1: "artifact-ironbound-signet-artifact", artifact2: "artifact-titans-band-artifact" });
    return worn;
  }

  /** The other way round: bare hands, and the armour that ends what depends on armour. */
  const plainGear = one => ({ armor: armour(has(one, /"condition":"(no-heavy-armor|clothing|light-or-clothing)"/) ? "chainmail" : "coat", at) });

  /** Whom it is made against: a race and a class its effects name, a human without a class otherwise. */
  const prey = one => ({ race: /"(?:raceIds|requiredTargetRaceIds)":\["([a-z-]+)"/.exec(one.text)?.[1] || "human",
    ...(/"class(?:Ids":\[|Id":)"([a-z-]+)"/.exec(one.text) ? { classes: { [/"class(?:Ids":\[|Id":)"([a-z-]+)"/.exec(one.text)[1]]: 1 } } : {}) });

  const inBattle = skill => !skill.mapOnly && !skill.requiredSorceryPoints && !((skill.durationSpells || skill.durationSummonSpells) && !skill.durationAttacks)
    && !skill.kinds.some(kind => LATER.test(kind));
  const classed = (id, more = {}) => ({ classes: { [id]: catalogue.find(one => one.id === id).maxLevel, ...more } });
  return { catalogue, has, gear, plainGear, prey, inBattle, classed };
};
module.exports.files = files;
