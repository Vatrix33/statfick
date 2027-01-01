/* Vulcanic Charge once more (GM7 step A9): the seven scenes of magic-casting-uniques, their Ram without two things of its classes, so that every number of the port's can be held to
   them. The Soldier's Battle-Hardened makes its attributes rise, which the old game never counted for a natural weapon (GM5-5); the Great Beast's sixth level strengthens Beast Claws
   alone, which the classes the port's tests carry over count for every natural weapon. */
const uniques = require("./magic-casting-uniques.cjs"), sources = require("../shared/battle/sources.cjs");

const RAM = "vulcanic-ram-level-50", CLASSES = { ...sources.data("enemies", RAM).classLevels, soldier: 3, "great-beast": 5 };

module.exports = {
  where: "node",
  sources: sources(sources.creatures([RAM])),
  cases: old => uniques.cases(old).filter(one => one.name.startsWith("vulcanic-charge"))
    .map(one => ({ ...one, enemies: one.enemies.map(enemy => enemy.creature === RAM ? { ...enemy, classes: CLASSES } : enemy) })),
  run: input => require("../shared/battle/scene.cjs").play(input),
};
