/* CombatRules' formulas (old-game/scripts/combat-engine.js, a pure module; GM5 step A1, for A2): the hit chance, the Crit
   Rating's curve and its momentum, damage against Armor and resistance, the trap's cap, the rune's reduction, what a
   potion restores, the trap limit, Meditate, the escape chance. Each over a grid with its corners, and random numbers
   besides. The turn meter (nextTurn) with whole rosters: the order, every counter after each turn. */
const { mulberry32 } = require("../shared/sheet-cases.cjs");
module.exports = {
  where: "node",
  sources: ["scripts/combat-engine.js"],
  cases() {
    const list = [], random = mulberry32(5101);
    const int = (low, high) => low + Math.floor(random() * (high - low + 1));
    const real = (low, high) => Math.round((low + random() * (high - low)) * 100) / 100;
    const add = (rule, ...args) => list.push({ rule, args });
    for (const accuracy of [-5, 0, 1, 40, 70, 139.5, 400]) for (const evasion of [-5, 0, 1, 47, 139, 2000, 50000]) add("weaponHitChance", accuracy, evasion);
    for (let i = 0; i < 60; i++) add("weaponHitChance", real(0, 400), int(0, 400));
    for (const rating of [-10, 0, 0.4, 5, 10, 13.15, 25, 50, 100, 150, 200, 460, 1e6]) add("critChanceFromRating", rating);
    for (let i = 0; i < 40; i++) add("weaponCritChance", int(0, 300), real(-20, 80), int(0, 10));
    // Every chance's first steps of momentum: the step itself is found by halving, forty times.
    for (let chance = -1; chance <= 101; chance++) for (const misses of [0, 1, 2, 5, 12]) add("critChanceAfterMisses", chance, misses);
    for (const critical of [false, true]) for (const bonus of [-60, -25, 0, 15, 50, 80]) add("criticalMultiplier", critical, bonus);
    for (const power of [-3, 0, 0.4, 1, 102, 5000]) for (const armor of [-20, 0, 5, 260]) for (const resistance of [-150, -100, -20, 0, 33.3, 99.5, 100, 130]) add("damage", power, armor, resistance);
    for (let i = 0; i < 120; i++) add("damage", real(0, 900), int(0, 400), real(-80, 95), random() < 0.5, real(-30, 60));
    for (const maximum of [0, 5, 60, 182, 4000]) for (const cap of [0, 25, 400]) for (const percent of [0, 5, 10]) add("trapDamage", maximum, cap, percent);
    for (const amount of [-4, 0, 1, 9, 10, 137.9]) for (const percent of [-10, 0, 10, 25, 100, 140]) add("runeReduction", amount, percent);
    for (const flat of [0, 15, 32.5]) for (const maximum of [0, 72, 1890]) for (const percent of [0, 7.5, 20, -5]) add("resourceRestore", flat, maximum, percent);
    for (const modifiers of [[], [1], [1, 2], [-3], [0.5, 0.6]]) add("trapLimit", 1, ...modifiers);
    for (let i = 0; i < 30; i++) add("meditate", int(0, 900), int(0, 300), int(0, 300));
    for (const speed of [0, 10, 50, 220]) for (const luck of [0, 20, 300]) for (const enemy of [0, 45, 130, 900]) add("escape", speed, luck, enemy);
    // Rosters: a tie, one that can't act, one already past the line, one fallen; then random ones.
    const meter = (speeds, counters = speeds.map(() => 0), fallen = []) => list.push({ rule: "nextTurn", speeds, counters, fallen, turns: 12 });
    meter([50, 50, 50]); meter([0, 40]); meter([0, 0]); meter([10, 300], [1000, 0]); meter([33, 47, 61], [999.99999995, 12.5, 0], [1]); meter([1e-3, 7]);
    for (let i = 0; i < 40; i++) {
      const speeds = Array.from({ length: int(2, 8) }, () => random() < 0.2 ? real(5, 250) : int(5, 250));
      meter(speeds, speeds.map(() => random() < 0.5 ? 0 : real(0, 999)), speeds.flatMap((_, index) => random() < 0.12 ? [index] : []));
    }
    return list;
  },
  run(input, old) {
    const rules = old.require("scripts/combat-engine.js");
    if (input.rule !== "nextTurn") return rules[input.rule](...input.args);
    const actors = input.speeds.map((speed, id) => ({ id, speed, counter: input.counters[id], alive: !input.fallen.includes(id) }));
    return Array.from({ length: input.turns }, () => {
      const next = rules.nextTurn(actors, actor => actor.speed);
      return { next: next ? next.id : null, counters: actors.map(actor => actor.counter) };
    });
  },
};
