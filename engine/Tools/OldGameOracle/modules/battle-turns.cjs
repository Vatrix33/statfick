/* The old battle's turns (combat.js's advance, expire, endTurn, predict; GM5 step A1, for A3): scenes in which every
   fighter only ends its turn, 14 turns long. The turn meters with random Speeds, effects that run out, stuns and what
   makes immune to them, haste and slowness coming and going, burns, poisons and what heals at a turn's start, AP gained
   and lost; before each turn the forecast of the next ten. */
const fighters = require("../shared/battle/fighters.cjs");
module.exports = {
  where: "node",
  sources: require("../shared/battle/sources.cjs")(),
  cases(old) {
    const kit = fighters(old), { scene, plain, generator } = kit, list = [];
    const turns = count => Array.from({ length: count }, () => [{ do: "forecast" }, { do: "end" }]).flat();
    const pair = (name, effects, foe = [], rest = {}) => list.push(scene(name, {
      party: [plain({ attributes: { speed: 50 }, effects, ...rest })], enemies: [plain({ attributes: { speed: 41 }, effects: foe })], actions: turns(7) }));
    const timed = (type, amount, expiresTurn, rest = {}) => ({ key: "scene:" + type + ":" + (rest.target || ""), name: "Scene", type, amount, expiresTurn, ...rest });
    // One thing at a time.
    pair("nothing", []);
    pair("same-speed", [], [], { attributes: { speed: 41 } });
    pair("haste-ends", [timed("stat-percent", 60, 3, { target: "speed" })]);
    pair("slow-ends", [], [timed("stat-percent", -50, 2, { target: "speed" })]);
    pair("stunned-one-turn", [], [timed("stun", 1, 1)]);
    pair("stunned-two-turns", [timed("stun", 1, 3)]);
    pair("stunned-but-immune", [timed("stun", 1, 3), timed("control-immune", 0, 9)]);
    pair("stunned-an-undead", [timed("stun", 1, 3)], [], { race: "undead" });
    pair("more-ap", [timed("turn-start-ap", 2, 3)]);
    pair("poison", [], [timed("class-poison", 9, 4)]);
    pair("poison-kills", [], [{ ...timed("class-poison", 9, 9), percentMaxHp: 0 }]);
    pair("restores", [timed("turn-start-restore-percent", 0, 4, { hp: 10, mana: 10 })], [], { hp: 40, mana: 5 });
    pair("loses", [timed("turn-start-max-hp-loss-percent", 8, 4)]);
    pair("delayed-loss", [timed("delayed-hp-loss-percent", 30, 2)]);
    pair("undying-ends", [timed("undying", 0, 2, { healPercent: 25 })], [], { hp: 20 });
    // What an artifact does when its wearer's turn starts.
    for (const item of kit.artifacts.filter(item => item.effects.some(effect => effect.kind.includes("turn-start") || effect.kind === "first-turn-ap")))
      pair("wears-" + item.id, [timed("stat-percent", -20, 9, { target: "luck" })], [], { hp: 20, mana: 5, equipment: { artifact1: item.id } });
    // Whole rosters.
    for (let index = 1; index <= 40; index++) {
      const name = "roster-" + index, make = generator(name), { int, pick, chance } = make, level = int(1, 100);
      const side = count => Array.from({ length: count }, () => {
        const fighter = { race: pick(kit.races).id, level, attributes: make.attributes(level), effects: [] };
        if (chance(0.3)) fighter.effects.push(timed("stat-percent", int(-60, 80), int(1, 4), { target: "speed" }));
        if (chance(0.2)) fighter.effects.push(timed("stun", 1, int(1, 2)));
        if (chance(0.2)) fighter.effects.push(timed("turn-start-ap", int(1, 2), int(1, 4)));
        return fighter;
      });
      list.push(scene(name, { party: side(int(1, 4)), enemies: side(int(1, 5)), actions: turns(14) }));
    }
    return list;
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
