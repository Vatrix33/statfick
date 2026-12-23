/* What isn't a blow in the old battle (combat.js's useItem, throwPoison, applyEffects, applyTimedEffects, cureEffects,
   the traps, stance, meditate, run; GM5 step A1, for A5), with the draws each took: every consumable used once by a hero
   who is hurt, short of Mana and carries four debuffs, then five rounds of blows in which its effect works and runs out;
   the traps against each kind of attack, two at once; the stances; Meditate; Run, from slow and from fast enemies; and
   what is refused. An eaten ingredient (the Assimilator's) is step A8's. */
const fighters = require("../shared/battle/fighters.cjs");
module.exports = {
  where: "node",
  sources: require("../shared/battle/sources.cjs")(),
  cases(old) {
    const kit = fighters(old), { scene, plain, weapon, armour } = kit, list = [];
    const end = { do: "end" }, turns = count => Array.from({ length: count }, () => [{ do: "attack", pick: 0 }, end]).flat();
    const sword = { primaryHand: weapon("longsword", 30) }, bow = { primaryHand: weapon("longbow", 30), offHand: weapon("longbow", 30) };
    const debuff = (type, amount, rest = {}) => ({ key: "scene:" + type, name: "Scene " + type, type, amount, expiresTurn: 99, ...rest });
    const ailing = () => [debuff("stat-percent", -20, { target: "strength" }), debuff("defense-percent", -30, { target: "armor" }), debuff("class-poison", 4), debuff("weapon-hit-flat", -5)];
    // The hero and a friend against two, everyone sturdy.
    const four = (name, items, actions, change = {}) => list.push(scene(name, {
      party: [plain({ attributes: { vitality: 450, speed: 50 }, equipment: { ...sword, armor: armour("chainmail", 30) }, items, hp: 400, mana: 12, effects: ailing(), ...change.hero }),
        plain({ attributes: { vitality: 250, speed: 48 }, hp: 200, effects: [debuff("all-stats-percent", -10)] })],
      enemies: [plain({ attributes: { vitality: 450, speed: 46 }, equipment: sword, ...change.enemy }), plain({ attributes: { vitality: 250, speed: 44 }, equipment: bow, ...change.other })],
      actions }));
    const target = item => item.poison ? "enemy-1" : "player", friend = item => item.poison ? "enemy-2" : "ally-1";
    for (const item of kit.consumables) {
      const use = { do: "item", key: item.id, target: target(item) };
      four("uses-" + item.id, [item.id, item.id], [use, { do: "values", target: "player" }, { do: "values", target: "enemy-1" }, ...turns(20)]);
      if (item.poison) four("on-a-boss-" + item.id, [item.id], [use, ...turns(8)], { enemy: { unique: true } });
      // On another, twice at once: does the second one add, replace or get refused?
      const again = { ...use, target: friend(item) };
      four("twice-" + item.id, [item.id, item.id], [again, again, { do: "values", target: friend(item) }, ...turns(4)]);
    }
    const trap = name => "consumable-" + name, traps = ["spring-trap", "sentry-trap", "tripwire", "smoke-trap", "weighted-net", "gravity-well", "frost-glyph", "spell-rune-trap"].map(trap);
    for (const first of traps) for (const second of traps) if (first < second)
      four("both-" + first.slice(11) + "-" + second.slice(11), [first, second], [{ do: "item", key: first, target: "player" }, { do: "item", key: second, target: "player" }, ...turns(8)]);
    four("undead-drinks", [trap("potion-of-health")], [{ do: "item", key: trap("potion-of-health"), target: "player" }], { hero: { race: "undead" } });
    four("poison-on-an-undead", [trap("toxic-vial")], [{ do: "item", key: trap("toxic-vial"), target: "enemy-1" }, ...turns(8)], { enemy: { race: "undead" } });
    // Stances, Meditate.
    four("guard", [], [{ do: "guard" }, { do: "values", target: "player" }, end, ...turns(8)]);
    four("evade", [], [{ do: "evade" }, { do: "values", target: "player" }, end, ...turns(8)]);
    four("guard-then-evade", [], [{ do: "guard" }, { do: "evade" }, { do: "values", target: "player" }, end, ...turns(4)]);
    four("guard-twice", [], [{ do: "guard" }, { do: "guard" }, end, ...turns(4)]);
    for (const mana of [0, 40, 1e9]) four("meditate-from-" + (mana > 100 ? "full" : mana), [], [{ do: "meditate" }, end], { hero: { mana } });
    // Run: the chance is the formulas'; here its draw, the end and the AP of a failed try.
    for (const speed of [10, 46, 120]) for (let at = 1; at <= 8; at++) four("run-from-" + speed + "-" + at, [],
      [...(speed > 100 ? [end, end, end] : []), { do: "run" }, { do: "run" }, { do: "run" }, end], { enemy: { attributes: { ...plain().attributes, speed } } });
    // Refused: nothing may change.
    four("refused", [trap("potion-of-health"), trap("tripwire"), trap("tripwire")], [
      { do: "attack", target: "ally-1" }, { do: "attack", target: "player" }, { do: "attack", target: "nobody" }, { do: "item", key: trap("panacea"), target: "player" },
      { do: "item", key: trap("tripwire"), target: "player" }, { do: "item", key: trap("tripwire"), target: "player" }, { do: "attack", pick: 0 }, { do: "attack", pick: 0 },
      { do: "guard" }, { do: "meditate" }, { do: "attack", pick: 0 }, end]);
    return list;
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
