/* The old summon spells in battle (GM7 step A1, for A14 and A9): scenes as magic-casting's. The called creature is the one of its own old file, with the
   gear the forge gives it when every draw is a half (shared/battle/asked.cjs).
     called-…                    each of the 28 creatures the spells call, once by the hero: its numbers and HP as it arrives, its first turn by the old AI
     limit-…, r-26-…             "one may be active": who counts for it
     dead-…                      Call of the Dead, which needs a fallen enemy's body
     staff-…, class-…, r-29-…    what makes the called stronger, and the Chaos Cultist's second one
     after-…                     what becomes of them: their fall, the caller's, the end of the battle
     r-14-…, r-21-…, r-25-…      further faults of the rules survey that a summon shows */
const fighters = require("../shared/battle/fighters.cjs"), spells = require("../shared/battle/spells.cjs"), sources = require("../shared/battle/sources.cjs");

const CREATURES = sources.called(), CLASSES = ["summoner", "cultist", "chaos-cultist", "pactkeeper", "necromancer"];

module.exports = {
  where: "node",
  sources: sources([...new Set([...sources.creatures(CREATURES), ...sources.of("classes", CLASSES)])]),
  cases(old) {
    const kit = fighters(old), magic = spells(old, kit), { caster, other, cast, until, strikes, worn } = magic, cases = [];
    const scene = (name, party, enemies, actions, rest = {}) => cases.push(kit.scene(name, { magic: true, party, enemies, actions, ...rest }));
    const one = id => ({ do: "values", target: id }), blow = (target, next = strikes) => ({ do: "attack", target, next }), ai = { do: "ai" };
    const sword = kit.weapon("longsword", 60), wall = (more = {}) => other({ attributes: { ...other().attributes, vitality: 900 }, equipment: worn(sword), ...more }), strong = (more = {}) => wall({ attributes: { ...other().attributes, vitality: 900, strength: 500 }, ...more });
    const wolf = "summon-juvenile-wolf-nature-summon", bear = "summon-juvenile-bear-nature-summon", imp = "summon-lesser-imp-dark-summon", fire = "summon-fire-spirit-fire-summon", dead = "summon-call-of-the-dead-death-summon", bolt = "spell-bolt-basic-damage";
    const first = "summon-1", hero = (known, more) => caster(known, { equipment: worn(sword), ...more });

    // Each creature, called by the first spell that calls it: how it stands there, and what it does by itself on its first turn.
    const callers = CREATURES.map(id => [id, magic.catalogue.find(spell => !magic.casterOf(spell) && magic.summons(spell).some(effect => effect.enemyId === id))]).filter(([, spell]) => spell);
    for (const [id, spell] of callers) {
      const body = magic.summons(spell).some(effect => effect.requiresDefeatedEnemy);
      scene("called-" + id, [hero([spell.id]), wall()], [wall(), ...(body ? [other({ hp: 1 })] : [])], [...(body ? [blow("enemy-2"), until("player")] : []), cast(spell.id), one(first), until(first), ai, ai, ai]);
    }
    // An enemy's has natural armour besides.
    for (const id of [wolf, "summon-greater-earth-spirit-earth-summon", "summon-golden-dragon-holy-summon"]) scene("called-by-an-enemy-" + id, [wall(), wall()], [caster([id])], [until("enemy-1"), cast(id), one(first), until(first), ai, ai]);

    // The limit counts the side's living ones of that creature that a spell called.
    scene("limit-one-at-a-time", [hero([wolf, bear])], [strong()], [cast(wolf), until("player"), cast(wolf), { do: "picker", marked: "enemy-1" }, cast(bear), until("enemy-1"), blow(first), until("player"), { do: "picker", marked: "enemy-1" }, cast(wolf)]);
    scene("r-26-the-side-has-one-not-each-caller", [hero([bear]), hero([bear])], [wall()], [cast(bear), until("ally-1"), cast(bear)]);
    scene("limit-not-the-other-side", [hero([bear])], [caster([bear], { attributes: { ...caster().attributes, speed: 50 } })], [cast(bear), until("enemy-1"), cast(bear)]);
    scene("limit-two-spells-with-one-creature", [hero([fire, "summon-greater-fire-spirit-fire-summon"])], [wall()], [cast(fire), until("player"), cast("summon-greater-fire-spirit-fire-summon")]);
    scene("limit-not-those-who-came-by-themselves", [wall()], [caster([wolf], { attributes: { ...caster().attributes, speed: 50 } }), { creature: "juvenile-wolf-beast-level-2" }], [until("enemy-1"), cast(wolf), until("enemy-1"), cast(wolf)]);
    scene("limit-an-archived-one", [hero([bear], { items: ["consumable-archived-" + bear, "consumable-archived-" + wolf] })], [wall()], [cast(bear), { do: "item", target: "player", key: "consumable-archived-" + bear }, { do: "item", target: "player", key: "consumable-archived-" + wolf }]);

    // Call of the Dead: an enemy's body, which is used up.
    scene("dead-nobody", [hero([dead])], [other(), other()], [{ do: "picker", marked: "enemy-1" }, cast(dead)]);
    scene("dead-one-body-one-thrall", [hero([dead], { attributes: { ...caster().attributes, strength: 500 } })], [other({ hp: 1 }), other({ hp: 1 }), strong()], [blow("enemy-1"), until("player"), { do: "picker", marked: "enemy-3" }, cast(dead), blow("enemy-2"), until("player"), cast(dead), until("enemy-3"), blow(first, [...strikes, 0.99]), until("player"), cast(dead)]);
    scene("dead-not-his-own-companions", [hero([dead]), other({ hp: 1 })], [strong()], [until("enemy-1"), blow("ally-1"), until("player"), cast(dead)]);
    scene("dead-an-enemy-raises-no-hero", [wall(), other({ hp: 1 })], [caster([dead], { equipment: worn(sword) })], [until("enemy-1"), blow("ally-1"), until("enemy-1"), cast(dead)]);
    scene("dead-an-enemy-raises-the-heros-called-one", [hero([wolf]), wall()], [caster([dead], { equipment: worn(sword), attributes: { ...caster().attributes, speed: 50, strength: 500 } })], [cast(wolf), until("enemy-1"), blow(first), until("enemy-1"), cast(dead)]);

    // What makes them stronger: the Staff of the Guild, classes; and what the caller pays.
    const staff = worn(kit.masterwork("staff-of-the-guild", 50));
    scene("staff-of-the-guild", [caster([wolf, "summon-golden-dragon-holy-summon"], { equipment: staff }), wall()], [wall()], [{ do: "picker", marked: "enemy-1" }, cast(wolf), one(first), until(first), blow("enemy-1"), until("player"), cast("summon-golden-dragon-holy-summon"), one("summon-2")]);
    for (const [name, classes] of [["class-summoner", { summoner: 7 }], ["class-pactkeeper", { pactkeeper: 2 }], ["class-necromancer", { necromancer: 5 }], ["class-summoner-and-staff", { summoner: 7, pactkeeper: 2 }]])
      scene(name, [caster([bear], { classes, ...(/staff/.test(name) ? { equipment: staff } : {}) }), wall()], [wall()], [{ do: "picker", marked: "enemy-1" }, cast(bear), one(first), until(first), blow("enemy-1")]);
    scene("class-summoner-nobody-reaches-him", [caster([bear], { classes: { summoner: 7 } }), wall()], [wall({ spells: [bolt] }), strong()], [until("enemy-1"), blow("player"), until("player"), cast(bear), until("enemy-1"), { do: "attack", target: "player" }, cast(bolt, "player"), until("enemy-2"), blow(first), until("enemy-1"), blow("player")]);
    scene("class-summoner-double-summon", [hero([bear, wolf, bolt], { classes: { summoner: 7 } }), wall()], [wall()], [{ do: "skill", key: "summoner:double-summon" }, { do: "picker", marked: "enemy-1" }, cast(bolt, "enemy-1"), until("player"), { do: "picker", marked: "enemy-1" }, cast(bear), cast(wolf), until("player"), cast(wolf)]);
    scene("class-cultist-summon-ritual", [hero([bear, wolf], { classes: { cultist: 6 } }), wall()], [wall()], [{ do: "skill", key: "cultist:summon-ritual" }, until("player"), { do: "picker", marked: "enemy-1" }, cast(bear), one(first), until("player"), cast(wolf), one("summon-2")]);
    scene("class-pactkeeper-familiar", [caster([bear, wolf], { classes: { pactkeeper: 4 }, summonCasts: { [bear]: 3, [wolf]: 1 } }), wall()], [wall()], [one(first), cast(bear), cast(wolf), until("enemy-1"), blow(first), until("player"), { do: "skill", key: "pactkeeper:pact-renewal" }]);
    scene("class-chaos-cultist-void-tear", [caster([imp, bear, "summon-imp-retinue-dark-summon"], { classes: { "chaos-cultist": 1 } }), wall()], [wall()], [{ do: "picker", marked: "enemy-1" }, one(first)]);
    scene("class-chaos-cultist-void-tear-of-an-enemy", [wall()], [caster([imp], { classes: { "chaos-cultist": 1 } })], [until("enemy-1")]);
    const guest = { id: "made-guest-nature-summon", name: "Made Guest", element: "nature", tier: 1, type: "Summon", manaCost: 5, priceSilver: 1, basePower: 0, primary: null, secondary: null, description: "", effects: [{ type: "summon-friendly", enemyId: "juvenile-wolf-beast-level-2", durationTurns: 2, recipient: "self" }] };
    // R 29: "one additional creature" where only one may be; a made-up spell without a limit gets its second.
    const grand = { do: "skill", key: "chaos-cultist:grand-demon-summoning" };
    scene("r-29-the-second-demon-never-comes", [caster([bear], { classes: { "chaos-cultist": 3 } }), wall()], [wall()], [grand, until("player"), until("player"), { do: "picker", marked: "enemy-1" }, cast(bear)]);
    scene("class-chaos-cultist-two-where-nothing-limits-them", [caster([guest.id], { classes: { "chaos-cultist": 3 } }), wall()], [wall()], [grand, until("player", 2), cast(guest.id), until("player"), cast(guest.id)], { spellbook: [guest] });

    // R 14: a Cultist's Fire summon is paid as a Dark one; the elements it is cast with say it too, the numbers' module what gear does to it.
    scene("r-14-a-cultists-fire-spirit-is-dark", [hero([fire, imp], { classes: { cultist: 6 } })], [wall()], [{ do: "picker", marked: "enemy-1" }, cast(fire), until("player"), cast(imp)]);
    // R 21: the Pale Monarch is Undead: with all his spells he only strikes.
    scene("r-21-the-pale-monarch-only-strikes", [caster(["summon-pale-monarch-death-summon"]), wall()], [wall()], [cast("summon-pale-monarch-death-summon"), { do: "picker", marked: "enemy-1" }, ...[1, 2].flatMap(() => [until(first), ai, ai, ai])]);
    // R 25: a summon for some turns: no spell of the catalogue is one, the code knows it.
    scene("r-25-a-summon-for-two-turns", [hero([guest.id])], [wall()], [cast(guest.id), until(first), until(first), until("player", 2), cast(guest.id), cast(guest.id)], { spellbook: [guest] });

    // Afterwards.
    scene("after-one-falls-nothing-is-earned", [strong()], [caster([wolf], { attributes: { ...caster().attributes, speed: 50 } })], [until("enemy-1"), cast(wolf), until("player"), blow(first), until("enemy-1"), cast(wolf)]);
    scene("after-the-callers-fall-they-fight-on", [hero([wolf], { hp: 1 }), wall()], [strong()], [cast(wolf), until("enemy-1"), blow("player"), until(first), ai, until("enemy-1"), ai]);
    scene("after-only-the-called-one-is-left", [hero([wolf], { hp: 1 })], [strong()], [cast(wolf), until("enemy-1"), blow("player")]);
    scene("after-the-last-caller-of-the-enemies", [strong()], [caster([wolf], { hp: 1, attributes: { ...caster().attributes, speed: 50 } })], [until("enemy-1"), cast(wolf), until("player"), blow("enemy-1"), blow(first)]);
    scene("after-the-battle-is-won", [hero([wolf, bolt], { equipment: worn(sword) })], [other({ hp: 1 })], [cast(wolf), until(first), blow("enemy-1")]);
    // Healed, aimed at and forecast like anybody.
    const giant = "summon-stone-giant-earth-summon", area = "minor-firewall-fire-damage", erode = "dragonbreath-erode-earth-damage", heals = ["greater-heal-holy-support", "sanctuary-hymn-holy-support"];
    scene("after-they-are-healed-and-struck-by-spells", [hero([giant, ...heals])], [caster([area, erode], { attributes: { ...caster().attributes, speed: 50 } })],
      [cast(giant), { do: "forecast" }, until("enemy-1"), cast(area), until("player"), cast(heals[0], first), until("enemy-1"), cast(erode, first), until("player"), cast(heals[1], first)]);
    return cases;
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
