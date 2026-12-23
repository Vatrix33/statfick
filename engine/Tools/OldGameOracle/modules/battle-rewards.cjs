/* What a won battle gives (combat.js's awardDefeatedEnemyExperience, addEnemyLoot, rollEnemyArtifact, rollSparkling
   Masterworks, checkOutcome, finish; GM5 step A1, for A9), with the draws: the experience and silver of enemies of each
   ten levels, their equipment and drop tables, the drops a race or a kind adds, the ingredients of real enemies by their
   id, artifacts, Empowered and Sparkling ones, the artifacts that raise gold, silver and experience, companions, one of
   them fallen; and a lost battle. The enemies have 1 HP. The guild's, the church's and Limitless' own rewards are later
   milestones'. */
const fighters = require("../shared/battle/fighters.cjs");
module.exports = {
  where: "node",
  sources: require("../shared/battle/sources.cjs")(),
  cases(old) {
    const kit = fighters(old), { scene, plain, weapon, armour, generator, FE } = kit, list = [];
    const sword = { primaryHand: weapon("longsword", 60) };
    const strikes = Array.from({ length: 12 }, () => [{ do: "attack", pick: 0 }, { do: "attack", pick: 0 }, { do: "end" }]).flat();
    const hero = rest => plain({ level: 60, attributes: { dexterity: 400, strength: 200, speed: 400, vitality: 300 }, equipment: sword, ...rest });
    const foe = rest => plain({ base: 10, hp: 1, ...rest });
    const won = (name, enemies, rest = {}) => list.push(scene(name, { party: rest.party || [hero()], enemies, actions: strikes, ...rest }));
    for (let level = 1; level <= 100; level += level < 10 ? 1 : 10) won("level-" + level, [foe({ level })]);
    // A race's own drops, and what each kind of enemy carries: ten times over, for the draws that hit.
    for (const race of kit.races) won("race-" + race.id, Array.from({ length: 6 }, () => foe({ race: race.id, level: 40 })));
    const carried = { equipment: { ...sword, offHand: armour("kite-shield", 40), armor: armour("full-plate", 40) }, items: ["consumable-potion-of-health"] };
    for (let at = 1; at <= 8; at++) won("carries-" + at, [foe({ level: 40, ...carried }), foe({ level: 40, ...carried, noDropItems: [carried.equipment.armor] })]);
    const drops = [{ itemId: "consumable-potion-of-mana", chance: 50, minimum: 1, maximum: 4 }, { itemId: "consumable-panacea", chance: 100 },
      { itemId: "consumable-tripwire", chance: 0 }, { itemId: "artifact-oakheart-locket-artifact", chance: 25 }, { itemId: "masterwork-" + FE.MASTERWORK_IDS[0], chance: 30 }];
    for (let at = 1; at <= 12; at++) won("drop-table-" + at, [foe({ level: 40, drops }), foe({ level: 41, drops, unique: at % 2 === 0 })]);
    for (let at = 1; at <= 4; at++) won("a-lucky-hero-" + at, [foe({ level: 40, drops })], { party: [hero({ attributes: { ...hero().attributes, luck: 900 } })] });
    const canopy = "canopy-stalker-level-45", jiruan = "great-imp-jiruan-unique-level-18";
    for (const id of [canopy, "lightning-elemental-level-25", jiruan]) for (let at = 1; at <= 4; at++) {
      won("ingredients-" + id + "-" + at, [foe({ id, level: 8 }), foe({ id, level: 8 })]);
      won("ingredients-elite-" + id + "-" + at, [foe({ id, level: 8 })], at % 2 ? { sparkling: [0] } : { objective: "hunt" });
    }
    for (let at = 1; at <= 6; at++) {
      won("sparkling-" + at, [foe({ level: 40, drops }), foe({ level: 40 })], { sparkling: [0] });
      won("empowered-" + at, [foe({ level: 40, drops }), foe({ level: 40 })], { objective: "hunt" });
      won("artifacts-" + at, Array.from({ length: 12 }, () => foe({ level: 10 * at })));
    }
    won("multipliers", [foe({ level: 40, experienceRewardMultiplier: 2.5, moneyRewardMultiplier: 0 }), foe({ level: 40, experienceRewardMultiplier: 0, moneyRewardMultiplier: 7.3 })]);
    for (const item of kit.artifacts.filter(item => item.effects.some(effect => /money|exp-percent|luck-per/.test(effect.kind))))
      won("wears-" + item.id, [foe({ level: 40 }), foe({ level: 73 })], { party: [hero({ equipment: { ...sword, artifact1: item.id } }), hero({ equipment: { ...sword, artifact1: item.id } })] });
    won("a-friend-fallen", [foe({ level: 40 })], { party: [hero(), hero(), hero({ hp: 0 })] });
    won("at-the-cap", [foe({ level: 90 })], { party: [hero({ level: 100 }), hero({ level: 99 })] });
    list.push(scene("lost", { party: [plain({ hp: 1, attributes: { speed: 9 } }), plain({ hp: 1, attributes: { speed: 9 } })], enemies: [hero({ level: 60 })], actions: strikes }));
    for (let at = 1; at <= 20; at++) {
      const name = "random-" + at, make = generator(name), level = make.int(1, 100);
      won(name, Array.from({ length: make.int(1, 5) }, () => ({ ...make.fighter({ level, race: make.pick(kit.races).id }), hp: 1 })), { party: [hero({ level })] });
    }
    return list;
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
