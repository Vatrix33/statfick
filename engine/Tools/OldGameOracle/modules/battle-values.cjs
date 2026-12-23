/* The numbers a fighter fights with (combat.js's values, resistance, weaponAttackValues, attackLoadout and
   actionPointMaximum, over app.js's sheet; GM5 step A1, for A2): 400 battles of one to four fighters a side with random
   races, attributes, forged weapons, shields, armour and artifacts, no class; timed effects, permanent bonuses and
   stances on some. Written for every fighter once the battle stands: the eight attributes, Armor, Evasion, maximum HP and
   Mana, AP and an attack's cost, what isn't 0 of the resistances (to a weapon, to a spell), each held weapon's numbers. */
const fighters = require("../shared/battle/fighters.cjs");
const TIMED = [["stat-percent", ["strength", "vitality", "dexterity", "speed", "luck"], [-25, 40]], ["all-stats-percent", [null], [-15, 20]],
  ["defense-percent", ["armor", "evasion"], [-30, 40]], ["defense-flat", ["armor", "evasion"], [-20, 30]], ["weapon-hit-flat", [null], [-20, 20]],
  ["stat-permanent-percent", ["strength", "wisdom"], [-10, 15]], ["defense-permanent-percent", ["armor", "evasion"], [-10, 15]], ["turn-start-ap", [null], [1, 2]]];
module.exports = {
  where: "node",
  sources: require("../shared/battle/sources.cjs")(),
  cases(old) {
    const kit = fighters(old), { scene, generator } = kit;
    return Array.from({ length: 400 }, (_, index) => {
      const name = "values-" + (index + 1), make = generator(name), { int, pick, chance } = make;
      const level = int(1, 100), sides = [int(1, index % 4 === 0 ? 4 : 2), int(1, 3)];
      const side = count => Array.from({ length: count }, () => {
        const fighter = make.fighter({ level: Math.max(1, Math.min(100, level + int(-4, 4))), masterworks: index % 2 });
        if (chance(0.15)) fighter.equipment.primaryHand = kit.masterwork(pick(kit.FE.MASTERWORK_IDS), fighter.level, make.random);
        if (chance(0.3)) fighter.bonuses = { attributes: { [pick(kit.ATTRIBUTES)]: int(-10, 25) }, defense: { armor: int(0, 12), evasion: int(0, 12) } };
        fighter.effects = [];
        while (chance(0.45)) {
          const [type, targets, [low, high]] = pick(TIMED), target = pick(targets);
          fighter.effects.push({ type, ...(target ? { target } : {}), amount: int(low, high), expiresTurn: 99 });
        }
        if (chance(0.25)) fighter.effects.push({ type: "stance", name: pick(["Guard", "Evade"]), expiresTurn: 99 });
        return fighter;
      });
      const party = side(sides[0]), enemies = side(sides[1]);
      for (const enemy of enemies) {
        if (chance(0.3)) enemy.resistances = { [pick(kit.ELEMENTS)]: int(-40, 60) };
        if (chance(0.2)) enemy.baseArmor = int(0, 90);
        if (chance(0.2)) enemy.maxHpPercent = int(5, 200);
        if (chance(0.2)) { enemy.naturalWeapon = "beast-claws"; delete enemy.equipment.primaryHand; delete enemy.equipment.offHand; }
      }
      const ids = party.map((_, at) => at ? "ally-" + at : "player").concat(enemies.map((_, at) => "enemy-" + (at + 1)));
      return scene(name, { party, enemies, actions: ids.map(id => ({ do: "values", target: id })) });
    });
  },
  run: async input => {
    const output = await require("../shared/battle/scene.cjs").play(input);
    return Object.fromEntries(output.steps.map((step, index) => [input.actions[index].target, step.numbers]));
  },
};
