/* The old battle's blows (combat.js's attack, strike, hurt and what hangs on them; GM5 step A1, for A4), the damage, the
   misses, the criticals, the falls, with the draws each took: each kind of weapon from a common one up, one-handed ones in
   both hands, with a shield; the natural weapons, bare hands; each artifact and each masterwork worn by the one who
   strikes and by the one who is struck, a scene each, so a rule the port mends (Docs/Game/Combat.md, "Faults of the old
   game") moves only its own; barriers, stances, resistances, the Undead's save; and whole fights of random fighters. */
const fighters = require("../shared/battle/fighters.cjs");
module.exports = {
  where: "node",
  sources: require("../shared/battle/sources.cjs")(),
  cases(old) {
    const kit = fighters(old), { scene, plain, generator, weapon, armour, masterwork, FE } = kit, list = [];
    // Whoever's turn it is strikes twice, the first foe still standing and then the pick-th, and ends the turn.
    const end = { do: "end" }, turns = (count, pick = 0) => Array.from({ length: count }, () => [{ do: "attack", pick: 0 }, { do: "attack", pick }, end]).flat();
    const held = (type, off = null) => {
      const id = weapon(type, 30);
      return { primaryHand: id, ...(FE.WEAPONS[type].handed === 2 ? { offHand: id } : off ? { offHand: off } : {}) };
    };
    const duel = (name, one, other) => list.push(scene(name, { party: [one], enemies: [other], actions: turns(6) }));
    const hero = rest => plain({ attributes: { vitality: 450 }, ...rest }), tough = rest => plain({ attributes: { vitality: 450, speed: 39 }, ...rest });
    const sword = held("longsword");
    for (const type of FE.WEAPON_IDS) duel("weapon-" + type, hero({ equipment: held(type) }), tough({ equipment: held(type) }));
    for (const type of kit.ONE_HANDED) duel("two-of-" + type, hero({ equipment: held(type, weapon("dagger", 30)) }), tough({ equipment: held(type, armour("buckler", 30)) }));
    for (const type of FE.ARMOR_IDS.filter(id => !kit.SHIELDS.includes(id))) duel("armour-" + type, hero({ equipment: { ...sword, armor: armour(type, 30) } }), tough({ equipment: { ...sword, armor: armour(type, 30) } }));
    for (const type of kit.SHIELDS) duel("shield-" + type, hero({ equipment: { ...sword, offHand: armour(type, 30) } }), tough({ equipment: { ...sword, offHand: armour(type, 30) } }));
    duel("bare-hands", hero(), tough());
    for (const key of Object.keys(FE.NATURAL_WEAPONS)) duel("natural-" + key, hero({ equipment: sword }), tough({ naturalWeapon: key }));
    duel("strikes-with-fire", hero({ equipment: sword, race: "elemental" }), tough({ attackElement: "fire", resistances: { basic: 25 } }));
    // Races whose own passive answers a blow.
    for (const race of kit.races) duel("race-" + race.id, hero({ race: race.id, equipment: sword, hp: 500 }), tough({ race: race.id, equipment: sword }));
    for (const name of ["Guard", "Evade"]) for (const at of [0, 1]) {
      const stance = [{ type: "stance", name, expiresTurn: 99 }];
      duel(name.toLowerCase() + (at ? "-of-the-enemy" : "-of-the-hero"), hero({ equipment: sword, effects: at ? [] : stance }), tough({ equipment: sword, effects: at ? stance : [] }));
    }
    // Timed effects a blow reads.
    const timed = (type, amount, rest = {}) => ({ key: "scene:" + type, name: "Scene", type, amount, expiresTurn: 99, ...rest });
    for (const [name, effect] of Object.entries({
      "more-strength": timed("stat-percent", 40, { target: "strength" }), "more-luck": timed("stat-percent", 200, { target: "luck" }),
      "deals-more": timed("outgoing-attack-damage-percent", 30), "takes-more": timed("incoming-weapon-damage-percent", 30),
      "hits-surer": timed("weapon-hit-percent", 40), "crits-more": timed("crit-chance-percent", 40), "crits-harder": timed("crit-damage-percent", 40),
      "pierces": timed("armor-pierce-percent", 50), "less-armour": timed("defense-percent", -60, { target: "armor" }), "rises-again": timed("rise-again-percent", 40),
      "undying": timed("undying", 0, { healPercent: 10 }) }))
      duel("effect-" + name, hero({ equipment: { ...sword, armor: armour("chainmail", 30) }, hp: 70, effects: [effect] }), tough({ equipment: { ...sword, armor: armour("chainmail", 30) }, effects: [effect] }));
    // Artifacts and masterworks: both sides wear the piece, the hero has a friend and the enemy too.
    const four = (name, equipment) => list.push(scene(name, {
      party: [hero({ equipment, hp: 420 }), plain({ base: 34, attributes: { vitality: 150 }, equipment: sword, hp: 90 })],
      enemies: [tough({ equipment }), plain({ race: "undead", base: 30, attributes: { vitality: 150 } })],
actions: turns(16, 1) }));
    for (const item of kit.artifacts) four("artifact-" + item.id, { ...sword, artifact1: item.id });
    for (const key of FE.MASTERWORK_IDS) {
      const id = masterwork(key, 40), item = FE.item(id), worn = { ...sword };
      if (item.category === "armor") worn[item.type === "shield" ? "offHand" : "armor"] = id;
      else { worn.primaryHand = id; if (item.handed === 2) worn.offHand = id; }
      four("masterwork-" + key, worn);
    }
    // Fights as they come: random fighters, each striking whom it can, until one side is down or the actions run out.
    for (let index = 1; index <= 60; index++) {
      const name = "fight-" + index, make = generator(name), { int } = make, level = int(1, 100), sides = [int(1, 3), int(1, 3)];
      const side = count => Array.from({ length: count }, () => {
        const fighter = make.fighter({ level, artifact: 0.3 });
        fighter.attributes.vitality = fighter.attributes.vitality * 2 + 20;   // so a fight lasts
        return fighter;
      });
      const party = side(sides[0]), enemies = side(sides[1]);
      list.push(scene(name, { party, enemies, actions: Array.from({ length: 36 }, (_, at) => at % 3 === 2 ? end : { do: "attack", pick: int(0, 2) }) }));
    }
    return list;
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
