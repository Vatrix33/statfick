/* The seven spells GM7 takes over unchanged (SP4) as their own creatures cast them in the old battle (GM7 step A1, for A8 to A10 and A24): scenes as
   magic-casting's, the creature with the sheet, the phases and the rules of its own old file ("creature"), against two sturdy fighters.
     vulcanic-charge-…, thunderbolt-…, wheel-…, stonecrust-…, war-horn-…, call-the-storm-…, imp-retinue-…    each spell's own cases
     refused-…                            what somebody else can't cast, and what is refused to the creature itself
     whole-…                              the creature's fight by the old AI on both sides, a few rounds of it: each creature chooses its own spell in
                                          one. The Ram charges against four and not against two; Gorthok strikes, unless Armor stops his blows ("against-armor") */
const fighters = require("../shared/battle/fighters.cjs"), spells = require("../shared/battle/spells.cjs"), sources = require("../shared/battle/sources.cjs");

const RAM = "vulcanic-ram-level-50", GORTHOK = "thunder-boar-gorthok-level-40", TANKINA = "tankina-disciple-of-talos-level-44", JUILA = "juila-grand-forest-matriach-unique-level-22";
const NYGHEIR = "nygheir-the-wounded-unique-level-23", ZIK_LUN = "zik-lun-armored-hulk-unique-level-24", APOSTLE = "apostle-of-talos-level-38";
const TROLL = "hill-troll-level-14", IMP = "void-imp-monster-level-12", SPIRITS = ["blossom-sprite-level-20", "sunhorn-stag-level-20", "harvest-wisp-level-20", "rime-wolf-level-20"];
const CREATURES = [RAM, GORTHOK, TANKINA, JUILA, NYGHEIR, ZIK_LUN, APOSTLE, TROLL, IMP, ...SPIRITS];

module.exports = {
  where: "node",
  sources: sources(sources.creatures(CREATURES)),
  cases(old) {
    const kit = fighters(old), magic = spells(old, kit), { caster, other, cast, until, strikes, worn } = magic, cases = [];
    const scene = (name, party, enemies, actions, rest = {}) => cases.push(kit.scene(name, { magic: true, party, enemies, actions, ...rest }));
    const timed = (type, amount, more = {}) => ({ key: "made:" + (more.name || type), name: "Made", type, amount, expiresTurn: 99, ...more });
    const boss = (creature, more = {}) => ({ creature, ...more }), one = id => ({ do: "values", target: id }), blow = (target, next = strikes) => ({ do: "attack", target, next });
    const sword = kit.weapon("longsword", 60), wall = (more = {}) => other({ attributes: { ...other().attributes, vitality: 900 }, equipment: worn(sword), ...more }), two = [wall(), wall()];
    const guard = { do: "guard" }, me = "enemy-1";
    // A hero's critical hits: a blow that hits and is one.
    const critical = target => blow(target, [0, 0]);

    // Vulcanic Charge: half of a weapon's blow in Fire on everybody, each with its own dice; five Action Points, its whole turn.
    const charge = "vulcanic-charge-fire-unique";
    scene("vulcanic-charge", two, [boss(RAM)], [until(me), cast(charge, null, { next: [0, 0.99, 0, 0.99] }), cast(charge), until(me), cast(charge, null, { next: [0.999, 0, 0] }), until(me), cast(charge)]);
    scene("vulcanic-charge-on-guards-and-resistances", [wall({ equipment: { ...worn(sword), offHand: kit.armour("kite-shield", 60), armor: kit.armour("chainmail", 60) } }), wall({ race: "dragon" })], [boss(RAM)], [guard, until("ally-1"), { do: "evade" }, until(me), one("player"), one("ally-1"), cast(charge), until(me), cast(charge, null, { next: [0, 0, 0, 0] })]);
    // The Ram itself falls by the first one's thorns: nobody further is struck. One who steps before another takes that blow and their own, and nothing when fallen.
    const sturdy = { attributes: { ...other().attributes, vitality: 1800 } }, thorns = { effects: [timed("melee-retaliation", 100, { name: "Thorns", element: "water" })] }, before = (more = {}) => [wall({ effects: [timed("guardian-ward", 0, { name: "Interpose", guardianId: "ally-1" })] }), wall(more)];
    scene("vulcanic-charge-the-ram-falls-on-the-way", [wall(thorns), wall()], [boss(RAM, { hp: 50 }), wall()], [until(me), cast(charge, null, { next: [0, 0.99] })]);
    scene("vulcanic-charge-one-takes-both-blows", before(sturdy), [boss(RAM)], [until(me), cast(charge, null, { next: [0, 0.99, 0, 0.99] })]);
    scene("vulcanic-charge-and-falls-at-the-first", before({ hp: 100 }), [boss(RAM)], [until(me), cast(charge, null, { next: [0, 0.99] })]);
    scene("vulcanic-charge-drawn-by-a-taunt", [wall(), wall({ ...sturdy, effects: [timed("taunt-chance", 60, { name: "Taunting" })] })], [boss(RAM)], [until(me), cast(charge, null, { next: [0.59, 0, 0.99, 0, 0.99] }), until(me), cast(charge, null, { next: [0.6, 0, 0.99, 0, 0.99] })]);
    scene("vulcanic-charge-without-enough", two, [boss(RAM, { mana: 49 }), boss(RAM)], [until("enemy-2"), blow("player"), cast(charge), until(me), cast(charge)]);

    // Thunderbolt of Talos: four Action Points, one enemy.
    const bolt = "thunderbolt-of-talos-lightning-unique";
    for (const [name, creature] of [["gorthok", GORTHOK], ["tankina", TANKINA]])
      scene("thunderbolt-by-" + name, [wall(), wall({ resistances: undefined, equipment: { ...worn(sword), artifact1: "artifact-stormcatcher-coil-artifact" } })], [boss(creature)], [until(me), one(me), cast(bolt, "player"), cast(bolt, "ally-1"), until(me), cast(bolt, "ally-1"), until(me), cast(bolt, "player")]);
    scene("thunderbolt-missed", [wall({ race: "harpy", effects: [timed("incoming-spell-miss-chance", 50)] })], [boss(GORTHOK)], [until(me), cast(bolt, "player", { next: [0.5] }), until(me), cast(bolt, "player", { next: [0.999] })]);

    // Wheel of the Year: another spell in each of her seasons, which turn by themselves with every second of her turns; the same words to pay for it.
    const wheel = "wheel-of-the-year-nature-unique", drained = { hp: 200, effects: [timed("stat-percent", -10, { name: "Slowed", target: "speed" })] };
    scene("wheel-through-the-year", two, [boss(JUILA, { hp: 1500 }), other(drained)], Array.from({ length: 9 }, () => [until(me), one("player"), cast(wheel, null)]).flat());
    scene("wheel-twice-in-each-season", two, [boss(JUILA)], Array.from({ length: 8 }, (_, turn) => [until(me), ...(turn % 2 ? [] : [cast(wheel), cast(wheel)])]).flat());
    // The seasons are the first one's; a second of her always gets the first of them.
    scene("wheel-of-one-whose-seasons-they-are-not", two, [boss(JUILA, { hp: 1500 }), boss(JUILA, { hp: 1500 })], [until(me), cast(wheel), until("enemy-2"), cast(wheel), until(me, 2), cast(wheel), until("enemy-2"), cast(wheel)]);
    scene("wheel-blaze-misses", [wall(), wall({ race: "harpy" })], [boss(JUILA)], [until(me, 3), cast(wheel, null, { next: [0.049, 0.049] }), until("player"), until(me), cast(wheel, null, { next: [0.5, 0.05] })]);

    // Stonecrust: one of his old wounds shut, which critical hits had torn open; none left to shut, or all of them burst, is a cast for nothing.
    const crust = "stonecrust-earth-unique";
    scene("stonecrust", two, [boss(NYGHEIR)], [until("player"), critical(me), until("ally-1"), critical(me), until(me), one(me), cast(crust), one(me), until(me), cast(crust), until(me), cast(crust), one(me)]);
    scene("stonecrust-when-all-three-are-open", two, [boss(NYGHEIR)], [until("player"), critical(me), critical(me), until("ally-1"), critical(me), critical(me), until(me), cast(crust), until(me), cast(crust)]);
    scene("stonecrust-after-they-burst", two, [boss(NYGHEIR, { hp: 700 })], [until("player"), critical(me), critical(me), until("ally-1"), critical(me), critical(me), until(me), one(me), cast(crust)]);

    // War Horn: a Hill Troll for two Action Points, two at most on his side, which take up the order he gave.
    const horn = "war-horn-basic-unique", troll = "summon-1";
    scene("war-horn", two, [boss(ZIK_LUN)], [until(me), cast(horn), one(troll), cast(horn), cast(horn), until(me), cast(horn), until("summon-1"), { do: "ai" }]);
    scene("war-horn-again-when-one-has-fallen", [wall({ classes: undefined, attributes: { ...other().attributes, vitality: 900, strength: 500 } }), wall()], [boss(ZIK_LUN)], [until(me), cast(horn), cast(horn), until("player"), blow("summon-1"), until(me), cast(horn), cast(horn)]);
    scene("war-horn-beside-trolls-who-came-with-him", two, [boss(ZIK_LUN), boss(TROLL), boss(TROLL)], [until(me), cast(horn), cast(horn), cast(horn)]);

    // Call the Storm: the sky over Tankina darkens by two; where she isn't, it is a cast for nothing.
    const storm = "call-the-storm-lightning-unique";
    scene("call-the-storm", two, [boss(APOSTLE), boss(TANKINA)], Array.from({ length: 6 }, (_, turn) => [until(me), one("enemy-2"), cast(storm), ...(turn % 2 ? [cast(storm)] : [])]).flat());
    scene("call-the-storm-without-her", two, [boss(APOSTLE)], [until(me), cast(storm)]);
    scene("call-the-storm-after-her-fall", [wall({ attributes: { ...other().attributes, vitality: 900, strength: 500 } }), wall()], [boss(APOSTLE), boss(TANKINA, { hp: 1 })], [until(me), cast(storm), until("player"), blow("enemy-2"), until(me), cast(storm)]);
    scene("call-the-storm-with-every-lightning-spell", [caster(["lightning-bolt-lightning-damage", "storm-burst-lightning-damage"]), wall()], [boss(TANKINA)], [until("player"), cast("lightning-bolt-lightning-damage", me, { next: [0.5] }), until("player"), cast("storm-burst-lightning-damage", null, { next: [0.5, 0.99] }), until(me), cast("spark-lightning-damage", "player"), cast(bolt, "player")]);

    // Imp Retinue is no one creature's: three Void Imps with twice the HP and 30 % stronger blows, four at most.
    const imps = "summon-imp-retinue-dark-summon";
    scene("imp-retinue", [caster([imps]), wall()], [wall()], [cast(imps), one("summon-1"), until("summon-1"), blow(me), until("player"), cast(imps), until("player"), cast(imps), until("player", 2), { do: "picker", marked: me }]);
    scene("imp-retinue-of-an-enemy", two, [caster([imps])], [until(me), cast(imps), one("summon-1"), until("summon-1"), blow("player")]);
    scene("imp-retinue-one-of-four-has-fallen", [caster([imps]), wall()], [wall({ attributes: { ...other().attributes, vitality: 900, strength: 500 } })], [cast(imps), until("player"), cast(imps), until(me), blow("summon-2"), until("player"), cast(imps)]);

    // Not theirs: a spell that names its creature is refused to everybody else, on either side; a hero never has one.
    const theirs = magic.catalogue.filter(magic.casterOf);
    for (const spell of theirs) scene("refused-" + spell.id + "-to-the-hero-and-an-enemy", [caster([spell.id])], [caster([spell.id], { attributes: { ...caster().attributes, speed: 50 } })], [{ do: "picker", marked: me }, cast(spell.id, magic.needsEnemy(spell) ? me : null), until(me), cast(spell.id, magic.needsEnemy(spell) ? "player" : null)]);
    scene("refused-the-wrong-creature", two, [boss(GORTHOK, { spells: [bolt, charge, storm] }), boss(TANKINA, { spells: [storm, bolt, wheel] })], [until(me), cast(charge), cast(storm), cast(bolt, "player"), until("enemy-2"), cast(wheel), cast(storm), until("enemy-2"), cast(bolt, "ally-1")]);

    // Their fights by the old game's own choices.
    const ai = Array.from({ length: 70 }, () => ({ do: "ai" })), plate = { ...worn(sword), offHand: kit.armour("kite-shield", 60), armor: kit.armour("chainmail", 60) };
    const mage = (more = {}) => caster(["fire-bolt-fire-damage", "greater-heal-holy-support", "frost-shard-ice-damage"], { equipment: plate, attributes: { ...caster().attributes, strength: 160, vitality: 700 }, ...more });
    const mate = (more = {}) => wall({ equipment: plate, attributes: { ...other().attributes, strength: 160, vitality: 900 }, ...more });
    scene("whole-vulcanic-ram", [mage(), mate(), mate(), mate()], [boss(RAM)], ai);
    const clad = { equipment: { ...worn(sword), offHand: kit.armour("tower-shield", 100), armor: kit.armour("full-plate", 100) }, bonuses: { attributes: {}, defense: { armor: 200 } } };
    scene("whole-thunder-boar-gorthok-against-armor", [mage({ ...clad, attributes: { ...caster().attributes, vitality: 700 } }), wall(clad)], [boss(GORTHOK)], ai);
    for (const [name, enemies] of [["thunder-boar-gorthok", [GORTHOK]], ["juila", [JUILA]], ["nygheir", [NYGHEIR]], ["zik-lun", [ZIK_LUN]], ["tankina-and-an-apostle", [TANKINA, APOSTLE]]])
      scene("whole-" + name, [mage(), mate()], enemies.map(id => boss(id)), ai);
    return cases;
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
