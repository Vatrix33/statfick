/* What classes give without being asked, in the old battle (combat.js and app.js: addClassEffect, passiveEffectsOf, the auras in
   calculateValues, the passives of strike, hurt, startTurn and the falls; GM5 step A8): for each class a scene in which a hero
   and an enemy have it at its highest level, with the gear it is meant for, against a weak and a sturdy one; one with bare
   hands and the other kind of armour, nobody beside the hero, against a single enemy of a race and a class its effects name; and
   for those that have something for it one in which the hero is nearly beaten. Everybody's numbers before and after. */
const fighters = require("../shared/battle/fighters.cjs");
const classes = require("../shared/battle/classes.cjs");
const path = require("node:path");
module.exports = {
  where: "node",
  sources: require("../shared/battle/sources.cjs")(classes.files(path.join(__dirname, "../../../../old-game"))),
  cases(old) {
    const kit = fighters(old), { scene, plain } = kit, all = classes(old, kit), list = [];
    const end = { do: "end" }, look = ids => ids.map(target => ({ do: "values", target }));
    const turns = count => Array.from({ length: count }, (_, at) => [{ do: "attack", pick: 0 }, { do: "attack", pick: at % 2 }, end]).flat();
    const sturdy = { vitality: 450 }, rich = { purse: { silver: 0, gold: 60, platinum: 0 } };
    for (const one of all.catalogue) {
      const gear = all.gear(one), own = all.classed(one.id, one.id === "elder-monk" ? { monk: 1 } : {}), prey = all.prey(one);
      list.push(scene("class-" + one.id, {
        party: [plain({ level: 40, attributes: { ...sturdy, speed: 42 }, equipment: gear, bloodSupplies: 4, ...rich, ...own }), plain({ attributes: { vitality: 150 }, hp: 260 })],
        enemies: [plain({ attributes: { vitality: 60 }, race: prey.race }), plain({ attributes: { ...sturdy, speed: 41 }, equipment: gear, bloodSupplies: 2, ...rich, ...own })],
        actions: [...look(["player", "ally-1", "enemy-1", "enemy-2"]), ...turns(12), ...look(["player", "ally-1", "enemy-2"]), ...turns(4)] }));
      list.push(scene("alone-" + one.id, {
        party: [plain({ level: 30, attributes: sturdy, equipment: all.plainGear(one), ...own })],
        enemies: [plain({ level: 32, attributes: sturdy, ...prey })],
        actions: [...look(["player", "enemy-1"]), ...turns(6), ...look(["player", "enemy-1"])] }));
      if (all.has(one, /hp-below-percent|low-health|lich-mana-barrier|"threshold"/)) list.push(scene("beaten-" + one.id, {
        party: [plain({ attributes: { ...sturdy, speed: 30 }, hp: 95, ...own }), plain({ attributes: { ...sturdy, speed: 30 } })],
        enemies: [plain({ attributes: { ...sturdy, strength: 60 }, hp: 300 }), plain({ attributes: { ...sturdy, strength: 60 } })],
        actions: [...look(["player", "enemy-1"]), ...turns(8), ...look(["player"]), ...turns(6)] }));
    }
    // By night, and what a class's highest level of several brings together.
    list.push(scene("night-sunstrider", { party: [plain({ attributes: sturdy, ...all.classed("sunstrider") })], enemies: [plain({ attributes: sturdy })], minutes: 1300,
      actions: [...look(["player"]), ...turns(2)] }));
    for (let index = 1; index <= 60; index++) {
      const name = "fight-" + index, make = kit.generator(name), level = make.int(20, 60);
      const fighter = () => {
        const { equipment, ...rest } = make.fighter({ level, artifact: 0 });
        rest.attributes.vitality = rest.attributes.vitality * 2 + 60;
        const chosen = Object.fromEntries(Array.from({ length: make.int(1, 3) }, () => make.pick(all.catalogue)).map(one => [one.id, make.int(1, one.maxLevel)]));
        return { ...rest, equipment: make.chance(0.5) ? { armor: equipment.armor } : equipment, classes: chosen, bloodSupplies: 1, ...rich };
      };
      const side = count => Array.from({ length: count }, fighter), party = side(make.int(1, 3)), enemies = side(make.int(1, 3));
      list.push(scene(name, { party, enemies, actions: [...look(["player", "enemy-1"]), ...Array.from({ length: 30 }, (_, at) => at % 3 === 2 ? end : { do: "attack", pick: make.int(0, 2) }), ...look(["player", "enemy-1"])] }));
    }
    return list;
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
