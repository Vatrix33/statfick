/* The numbers of the 388 old spells (GM7 step A1, for A7): what app.js's sheet makes of each for one hero (calculateSpellValue, …ManaCost,
   …ActionPoints, effectiveSpellElements) and what combat.js's cast makes of them in a battle (forecastSpellPower, …Cost, …Ap, …Elements).
     { "catalogue": true }                    the spells' ids, in the order of every list below
     { "name", "party": [hero], "active" }    without a battle: the hero's; "active": skills it has just used
     { "name", "party", "enemies", "who" }    in a battle, for that fighter, with its attributes as the battle has them
   Heroes: every race with a rule for spells, every artifact, forged piece and masterwork that changes a spell's cost or power (one piece for
   each thing such an effect can be bound to), the classes whose effects do (one for each form), forty made at random. Battles: what only a
   battle adds: timed effects, a streak, charges, a penalty, the companions' discounts, an enemy. No draws are taken. */
const fighters = require("../shared/battle/fighters.cjs"), spells = require("../shared/battle/spells.cjs"), classes = require("../shared/battle/classes.cjs"), sources = require("../shared/battle/sources.cjs");
const CLASSES = ["aeromancer", "archivist", "avatar", "cardinal-priest", "cultist", "great-mage", "mage", "reveler", "sharmat", "soldier", "spellcaster", "stormcaller", "wise-man"];

module.exports = {
  where: "node",
  sources: sources(sources.of("classes", CLASSES)),
  cases(old) {
    const kit = fighters(old), magic = spells(old, kit), { classed } = classes(old, kit), { plain, scene, FE } = kit;
    const cases = [{ catalogue: true }], add = (name, hero, rest = {}) => cases.push(scene(name, { magic: true, outside: true, party: [hero], ...rest }));
    // Eight different attributes, so a wrong one shows.
    const attributes = { strength: 31, vitality: 47, mind: 59, dexterity: 37, intelligence: 83, wisdom: 71, speed: 43, luck: 23 };
    const one = (more = {}) => plain({ attributes, ...more });
    add("human", one());
    add("nothing", plain({ base: 0, level: 1 }));
    add("bonuses", one({ bonuses: { attributes: { intelligence: 12, wisdom: -7, strength: 20 }, defense: {} } }));
    for (const race of old.json("objects/races.json").filter(race => /"spell-(cost|power)/.test(JSON.stringify(race)))) add("race-" + race.id, one({ race: race.id }));
    const artifacts = kit.artifacts.filter(item => (item.effects || []).some(effect => /^spell-(cost|power)/.test(effect.kind))).map(item => item.id);
    for (const id of artifacts) add(id, one({ equipment: { artifact1: id } }));
    add("artifacts-both", one({ equipment: { artifact1: "artifact-crown-of-the-archmagus-artifact", artifact2: "artifact-arcane-engine-artifact" } }));

    const pieces = magic.pieces();
    for (const id of new Set(pieces.values())) add("forged-" + [...pieces].filter(([, own]) => own === id).map(([form]) => form.replaceAll(" ", "-")).join("+"), one({ equipment: magic.worn(id) }));
    const wand = kit.weapon("wand", 30), staff = kit.weapon("staff", 30);
    add("a-wand-in-each-hand", one({ equipment: { primaryHand: wand, offHand: kit.weapon("wand", 60) } }));
    add("the-same-wand-in-both-hands", one({ equipment: { primaryHand: wand, offHand: wand } }));
    add("a-staff-counts-once", one({ equipment: { primaryHand: staff, offHand: staff } }));
    for (const key of magic.masterworks(/^spell-(cost|power|add)/).filter(key => /wand|staff/.test(FE.item(kit.masterwork(key, 50)).type) || ["bloody-mary", "giantslayer", "seventh-cycle"].includes(key)))
      add("masterwork-" + key, one({ equipment: magic.worn(kit.masterwork(key, 50)) }));

    const all = id => one(classed(id));
    for (const id of CLASSES.filter(id => !["reveler", "soldier"].includes(id))) add("class-" + id, all(id));
    for (const [id, skill] of [["mage", "mana-overload"], ["great-mage", "magnum-opus"], ["sharmat", "lucid-change"], ["aeromancer", "eye-of-the-storm"], ["avatar", "avatar-state"], ["cultist", "summon-ritual"], ["spellcaster", "quickened-spell"]])
      add("skill-" + skill, all(id), { active: [id + ":" + skill] });
    // R 14: a Cultist's summon spell is paid as a Dark one, but its own element's gear gives it power; the wand strengthens Fire and cheapens it.
    const fire = kit.masterwork("hellish-rebuke", 50);
    add("r-14-cultist-with-a-wand-of-another-element", one({ ...classed("cultist"), equipment: magic.worn(fire) }));
    add("r-14-the-class-without-the-wand", one(classed("cultist")));
    add("r-14-the-wand-without-the-class", one({ equipment: magic.worn(fire) }));
    add("cultist-with-a-staff-of-the-guild", one({ ...classed("cultist"), equipment: magic.worn(kit.masterwork("staff-of-the-guild", 50)) }));
    add("wands-hundred-percent", one({ race: "dragon", ...classed("great-mage"), equipment: { ...magic.worn(kit.masterwork("hellish-rebuke", 100)), artifact1: "artifact-crown-of-the-archmagus-artifact", artifact2: "artifact-arcane-engine-artifact" } }));

    for (let index = 1; index <= 40; index++) {
      const name = "random-" + index, make = kit.generator("magic", name), hero = make.fighter({ masterworks: true }), level = hero.level;
      hero.equipment.primaryHand = kit.weapon(make.pick(FE.CASTER_IDS), level, make.random);
      if (FE.item(hero.equipment.primaryHand).handed === 2) hero.equipment.offHand = hero.equipment.primaryHand;
      else if (make.chance(0.5)) hero.equipment.offHand = kit.weapon(make.pick(FE.CASTER_IDS.filter(id => FE.WEAPONS[id].handed === 1)), level, make.random);
      else if (hero.equipment.offHand && FE.item(hero.equipment.offHand).handed === 2) delete hero.equipment.offHand;
      if (make.chance(0.5)) hero.equipment.artifact1 = make.pick(artifacts.filter(id => id !== hero.equipment.artifact2));
      if (make.chance(0.4)) hero.bonuses = { attributes: { [make.pick(kit.ATTRIBUTES)]: make.int(-10, 25) }, defense: {} };
      if (make.chance(0.25)) Object.assign(hero, classed(make.pick(CLASSES)));
      add(name, hero);
    }

    // In a battle.
    const fight = (name, hero, { allies = [], foe = {}, who = "player", actions = [], ...rest } = {}) =>
      cases.push(scene("battle-" + name, { magic: true, party: [hero, ...allies], enemies: [plain({ attributes: { speed: 5 }, ...foe })], who, actions, ...rest }));
    const timed = (type, amount, more = {}) => ({ key: "made:" + type + (more.element || more.elements || ""), name: "Made", type, amount, expiresTurn: 99, ...more });
    fight("nothing-added", one());
    fight("cost-less", one({ effects: [timed("spell-cost-percent", 25)] }));
    fight("cost-more", one({ effects: [timed("spell-cost-percent", -50)] }));
    fight("cost-more-than-all-of-it-less", one({ effects: [timed("spell-cost-percent", 130)] }));
    fight("power-of-one-element", one({ effects: [timed("spell-power-percent", 30, { element: "fire" })] }));
    fight("power-of-two-elements", one({ effects: [timed("spell-power-percent", 30, { elements: ["water", "wind"] }), timed("spell-cost-percent", 20, { elements: ["water", "wind"] })] }));
    fight("all-but-ice", one({ effects: [timed("spell-power-percent", -40, { excludedElements: ["ice"] }), timed("spell-cost-percent", -40, { excludedElements: ["ice"] })] }));
    fight("a-streak-of-three", one({ state: { lastSpellId: "lesser-cascade-water-damage", spellCastStreak: 3 } }));
    fight("a-streak-of-another", one({ state: { lastSpellId: "spell-bolt-basic-damage", spellCastStreak: 3 } }));
    fight("a-penalty", one({ effects: [timed("next-spell-penalty", 40)] }));
    fight("an-element-taken-up", one({ state: { nextSpellElement: "ice" }, effects: [timed("spell-power-percent", 30, { element: "ice" })] }));
    fight("storm-charges", one({ ...classed("stormcaller"), state: { stormCharges: 7 } }));
    fight("attributes-of-an-effect", one({ effects: [timed("stat-percent", 50, { target: "intelligence" }), timed("all-stats-percent", -10)] }));
    fight("cardinal-priest-alone", all("cardinal-priest"));
    fight("wise-man-and-cardinal-priest", one(), { allies: [all("wise-man"), all("cardinal-priest")] });
    fight("the-companion-pays-less-too", one(), { allies: [all("wise-man")], who: "ally-1" });
    fight("the-enemy-does-not", one(), { allies: [all("wise-man")], foe: { attributes }, who: "enemy-1" });
    fight("an-enemy-with-gear", one(), { foe: { race: "elf", attributes, equipment: { ...magic.worn(staff), artifact1: "artifact-arcane-engine-artifact" }, effects: [timed("spell-cost-percent", 20)] }, who: "enemy-1" });
    // R 11: the Soldier's attributes grow with the battle, a Reveler's company raises Speed, the spells' power stays; an effect on the caster itself counts.
    const turns = count => Array.from({ length: count }, () => ({ do: "until", who: "player" }));
    fight("r-11-soldier-first-turn", all("soldier"));
    fight("r-11-soldier-fifth-turn", all("soldier"), { actions: turns(4) });
    fight("r-11-an-ally-who-makes-it-faster", one(), { allies: [one(classed("reveler"))] });
    return cases;
  },
  run: async input => {
    const scene = require("../shared/battle/scene.cjs");
    await scene.prepare();
    if (input.catalogue) return scene.run("spells.map(spell => spell.id)");
    if (!input.outside) {
      const { steps } = await scene.play(input);
      if (steps.some(step => !step.ok)) throw new Error(input.name + ": a turn did not come");
      return { ...scene.spellNumbers(input.who), attributes: Object.fromEntries(scene.ATTRIBUTES.map(key => [key, scene.numbers(input.who)[key]])) };
    }
    scene.start(input);
    scene.run(`activeSkills = ${JSON.stringify(Object.fromEntries((input.active || []).map(key => [key, { active: true }])))}`);
    const output = scene.spellNumbers();
    scene.run("activeSkills = {}");
    return output;
  },
};
