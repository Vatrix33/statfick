/* The old battle's turns (combat.js's advance, expire, endTurn, predict; GM5 step A1, for A3): scenes in which every
   fighter only ends its turn, 14 turns long. The turn meters with random Speeds, effects that run out, stuns and what
   makes immune to them, haste and slowness coming and going, burns, poisons and what heals at a turn's start, AP gained
   and lost; before each turn the forecast of the next ten. Then eighty battles with all of that at once ("mixed"), where the
   port's mended rules don't come into it (Docs/Game/Combat.md: nobody healed after falling, no barrier beside a potion's
   when something hurts, nothing on a bearer of the Cleansing Bead that the old one
   didn't wash away). */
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
    // Everything a turn's start knows, at once.
    const useful = kit.artifacts.filter(item => item.effects.every(effect => ["turn-start-heal-percent", "turn-start-mana-percent", "turn-start-cleanse-chance",
      "first-turn-ap", "low-hp-turn-start-heal-percent", "battle-start-weapon-power-percent", "battle-start-barrier-percent", "battle-start-party-stats-percent",
      "party-damage-armor-percent", "healing-received-percent", "healing-given-percent", "stat-permanent-percent",
      "damage-percent-vs-race", "damage-percent-vs-low-hp", "damage-percent-vs-larger-max-hp", "low-hp-fury"].includes(effect.kind))).map(item => item.id);
    const BEAD = "artifact-cleansing-bead-artifact";
    for (let index = 1; index <= 80; index++) {
      const name = "mixed-" + index, make = generator(name), { int, pick, chance } = make, level = int(1, 100);
      const count = [int(1, 4), int(1, 5)];
      const anyone = () => { const n = int(1, count[0] + count[1]); return n === 1 ? "player" : n <= count[0] ? "ally-" + (n - 1) : "enemy-" + (n - count[0]); };
      const fighter = enemy => {
        const race = chance(0.2) ? pick(["troll", "satyr"]) : pick(kit.races.filter(entry => entry.id !== "undead")).id, equipment = {}, effects = [], state = {};
        const result = { race, level, attributes: make.attributes(level), equipment, effects, hp: chance(0.4) ? int(1, 30) : int(30, 3000), mana: int(0, 200) };
        if (chance(0.8)) equipment.artifact1 = pick(useful);
        if (chance(0.5)) { const second = pick(useful); if (second !== equipment.artifact1) equipment.artifact2 = second; }
        if (chance(0.25)) equipment.armor = kit.masterwork("doctors-orders", Math.max(40, level), make.random);
        if (chance(0.15)) equipment.primaryHand = equipment.offHand = kit.masterwork("peace-and-balance", Math.max(40, level), make.random);
        const add = (type, amount, turns, rest) => effects.push(timed(type, amount, turns, { ...rest, key: "scene:" + type + ":" + effects.length, name: "Scene " + (effects.length + 1) }));
        const washed = [equipment.artifact1, equipment.artifact2].includes(BEAD), hurt = chance(0.5);
        if (chance(0.3)) add("stat-percent", int(-60, 80), int(1, 5), { target: pick(["speed", "speed", "vitality", "mind", "luck"]) });
        if (chance(0.2)) add("all-stats-percent", int(-30, 40), int(1, 4));
        if (chance(0.2)) add("defense-percent", int(-40, 40), int(1, 4), { target: pick(["armor", "evasion"]) });
        if (chance(0.15)) add("defense-flat", int(5, 40), 99, { target: "evasion", smokeOwnerId: anyone() });
        if (chance(0.2)) add("stun", 1, int(1, 3));
        if (chance(0.1)) add("control-immune", 1, int(1, 4));
        if (chance(0.1)) add("debuff-immune", 1, int(1, 4));
        if (chance(0.2)) add("turn-start-ap", washed ? int(1, 2) : int(-2, 2), int(1, 4));
        if (hurt) {
          if (chance(0.5)) add("turn-start-max-hp-loss-percent", int(1, 20), int(2, 5), chance(0.3) ? { startsTurn: int(1, 4) } : {});
          if (!washed && chance(0.5)) add("class-poison", chance(0.7) ? int(1, 60) : 0, int(2, 5), { percentMaxHp: chance(0.5) ? int(1, 10) : 0, itemPoison: chance(0.6), ownerId: anyone() });
          if (chance(0.3)) add("delayed-hp-loss-percent", int(10, 100), int(1, 4));
        } else if (chance(0.5)) add("turn-start-restore-percent", 0, int(2, 5), { hp: chance(0.7) ? int(1, 15) : 0, mana: chance(0.7) ? int(1, 15) : 0, ...(chance(0.6) ? { healerId: anyone() } : {}) });
        if (chance(0.15)) add("undying", 1, int(1, 4), { healPercent: int(0, 30) });
        if (chance(0.15)) add("all-stats-percent", int(5, 25), int(1, 3), { aftermath: [{ type: "all-stats-percent", amount: -15, durationTurns: 2 }] });
        const barrier = chance(0.25) ? int(1, 80) : 0, potion = chance(0.2) && !(hurt && (barrier || Object.values(equipment).includes("artifact-ironskin-phial-artifact"))) ? int(1, 80) : 0;
        if (potion) add("potion-barrier", potion, int(1, 4));
        if (barrier + potion) state.barrierHp = barrier + potion;
        if (chance(0.15)) state.rootedAp = int(1, 3);
        if (chance(0.15)) state.staggerAp = int(1, 3);
        if (chance(0.15)) state.trapApLoss = int(1, 4);
        if (Object.keys(state).length) result.state = state;
        if (enemy) {
          if (chance(0.3)) result.turnStartManaPercent = int(1, 20);
          if (chance(0.4)) result.resistances = { nature: int(-150, 150) };
          if (chance(0.1)) result.inert = true;
          else if (chance(0.15)) result.state = { ...result.state, summonDurationTurns: int(1, 4) };
        }
        return result;
      };
      list.push(scene(name, { party: Array.from({ length: count[0] }, () => fighter(false)), enemies: Array.from({ length: count[1] }, () => fighter(true)), actions: turns(14) }));
    }
    return list;
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
