/* Casting in the old battle (combat.js's cast and applyEffects, app.js's useSpell; GM7 step A1, for A8 to A10): scenes of shared/battle/scene.cjs
   with "magic", so each step also says what each draw was for and with what power, elements and target the effects were applied.
     kind-…-by-the-hero, -by-an-enemy    one spell for every form an effect has in the old catalogue ("shows"), cast twice, a blow and a spell each
                                         way in between, until it has run out
     refused-…, cost-…, miss-…, damage-…, weather-…, lament-…, echo-bell-…, impshield-…, fork-…, gear-…, archived-…, mark-…, outside-…
     r-1-… to r-30-…                     the faults of the rules survey (Docs/Game/Survey/magic-rules.md, 17), each findable by its number: r-6, r-10,
                                         r-19, r-20, r-23 and r-28 are magic-casting-classes', r-14, r-25, r-26, r-29 and a second r-21
                                         magic-casting-summons', r-11 and r-14's numbers magic-numbers', r-27 magic-reliquary's, the rest here
   The spells one creature alone can cast are magic-casting-uniques', the summons' creatures magic-casting-summons', the classes' part
   magic-casting-classes', whole fights with spells magic-casting-fights'. */
const fighters = require("../shared/battle/fighters.cjs"), spells = require("../shared/battle/spells.cjs"), sources = require("../shared/battle/sources.cjs");

const JIRUAN = "great-imp-jiruan-unique-level-18", NYGHEIR = "nygheir-the-wounded-unique-level-23";
const CLASSES = ["avatar", "barbarian", "general", "great-mage", "pyromancer", "quartermaster", "strategist", "wizard"];

module.exports = {
  where: "node",
  sources: sources([...new Set([...sources.creatures([JIRUAN, NYGHEIR, ...sources.called(["summon-lesser-imp-dark-summon", "summon-imp-retinue-dark-summon"])]), ...sources.of("classes", CLASSES)])]),
  cases(old) {
    const kit = fighters(old), magic = spells(old, kit), { caster, other, cast, until, strikes, effects, spell, lasting, worn } = magic, cases = [];
    const add = (name, rest, more = {}) => cases.push(kit.scene(name, { magic: true, ...more, ...rest }));
    const one = id => ({ do: "values", target: id }), blow = target => ({ do: "attack", target, next: strikes });
    const timed = (type, amount, more = {}) => ({ key: "made:" + (more.name || type), name: "Made", type, amount, expiresTurn: 99, ...more });
    const slowed = timed("stat-percent", -10, { name: "Slowed", target: "speed" }), weakened = timed("stat-percent", -20, { name: "Weakened", target: "strength" }), open = timed("defense-percent", -15, { name: "Open", target: "armor" });
    const bolt = "spell-bolt-basic-damage", fire = "fire-bolt-fire-damage", water = "water-bolt-water-damage", dark = "dark-bolt-dark-damage", heal = "greater-heal-holy-support", lightning = "lightning-bolt-lightning-damage";

    /* Every form of every kind, from both sides. The caster's side is hurt and weakened, so what heals and cures has something to do; everybody has
       a longsword, but for a caster whose spell is for bare hands and foes who shoot where a spell is against arrows; and the foes are of a race the
       spell names. */
    const common = magic.catalogue.filter(one => !magic.casterOf(one) && !effects(one).some(effect => effect.requiresDefeatedEnemy));
    for (const [{ id }, shows] of magic.samples(common)) {
      const own = spell(id), kinds = effects(own).map(effect => effect.type).join(" "), needsEnemy = magic.needsEnemy(own), needsFriend = magic.needsFriend(own), reaches = new Set(effects(own).map(effect => effect.recipient)), d = lasting(own);
      const race = effects(own).flatMap(effect => effect.raceIds || [])[0], bare = /unarmed/.test(kinds), stuns = effects(own).some(effect => effect.stunChance), sturdy = { ...other().attributes, vitality: 800 };
      const shoots = kit.weapon("longbow", 60), sword = kit.weapon("longsword", 60), foes = { attributes: sturdy, equipment: /ranged/.test(kinds) ? worn(shoots) : worn(sword), ...(race ? { race } : {}) };
      const hurt = { hp: 300, mana: Math.max(300, own.manaCost * 2 + 40), effects: [slowed, weakened, open], ...(bare ? {} : { equipment: worn(sword) }) };
      const me = caster([id, bolt, fire], { ...hurt, attributes: { ...caster().attributes, mind: own.manaCost > 200 ? 640 : 420 } }), friend = other({ ...hurt, mana: 60, attributes: sturdy });
      const looks = foe => [...new Set([reaches.has("self") && "me", (reaches.has("friendly-target") || reaches.has("all-allies") || reaches.has("random-ally")) && "friend", (reaches.has("target") || reaches.has("all-enemies") || reaches.has("all-combatants")) && "foe"].filter(Boolean))].map(who => one(foe[who]));
      // A blow that may stun does so for the hero and doesn't for the enemy.
      const course = (me, friend, foe, stun) => {
        const go = cast(id, needsEnemy ? foe : needsFriend ? friend : null), ends = d > 1 ? [until(me, d - 1), until(me)] : [until(me)];
        return [go, ...looks({ me, friend, foe }), stuns ? { ...blow(foe), next: [...strikes, stun] } : blow(foe), until(foe), blow(me), cast(fire, me), until(me), go, ...ends];
      };
      add("kind-" + id + "-by-the-hero", { shows, party: [me, friend], enemies: [other({ ...foes, spells: [fire] }), other(foes)], actions: course("player", "ally-1", "enemy-1", 0) });
      add("kind-" + id + "-by-an-enemy", { shows, party: [other({ ...foes, spells: [fire] }), other(foes)], enemies: [me, friend], actions: [until("enemy-1"), ...course("enemy-1", "enemy-2", "player", 0.99)] });
    }

    // Refusals: nothing is paid and nothing said, but a taunt is drawn first (R 12).
    const hero = (known, more) => caster(known, more), scene = (name, party, enemies, actions, rest = {}) => add(name, { party, enemies, actions, ...rest });
    scene("refused-without-mana", [hero([fire, bolt], { mana: 11 })], [other()], [{ do: "picker", marked: "enemy-1" }, cast(fire, "enemy-1"), cast(bolt, "enemy-1"), cast(bolt, "enemy-1")]);
    scene("refused-without-action-points", [hero([fire, "quick-gust-wind-damage"])], [other()], [cast(fire, "enemy-1"), cast(fire, "enemy-1"), { do: "picker", marked: "enemy-1" }, cast("quick-gust-wind-damage", "enemy-1"), cast("quick-gust-wind-damage", "enemy-1")]);
    scene("refused-not-known", [hero([bolt])], [other()], [cast(fire, "enemy-1"), cast("no-such-spell", "enemy-1")]);
    scene("refused-another-creatures-spell", [hero(["thunderbolt-of-talos-lightning-unique", bolt])], [other()], [{ do: "picker", marked: "enemy-1" }, cast("thunderbolt-of-talos-lightning-unique", "enemy-1"), cast(bolt, "enemy-1")]);
    scene("refused-the-wrong-target", [hero([bolt, heal]), other()], [other(), other()], [cast(bolt), cast(bolt, "ally-1"), cast(bolt, "player"), cast(heal), cast(heal, "enemy-1"), cast(heal, "player"), cast(bolt, "enemy-2", { target: "nobody" })]);
    scene("refused-the-fallen", [hero([bolt, heal]), other({ hp: 1 })], [other({ hp: 1 }), other()], [blow("enemy-1"), cast(bolt, "enemy-1"), until("enemy-2"), blow("ally-1"), until("player"), cast(heal, "ally-1"), cast(bolt, "enemy-2")]);
    scene("refused-to-the-undead", [hero([bolt], { race: "undead" })], [other({ race: "undead", spells: [bolt] })], [{ do: "picker", marked: "enemy-1" }, cast(bolt, "enemy-1"), until("enemy-1"), cast(bolt, "player")]);
    scene("undead-with-the-old-art", [hero([bolt], { race: "undead", state: { unlivingCaster: true } })], [other()], [cast(bolt, "enemy-1")]);
    scene("refused-in-a-rage", [hero([bolt], { classes: { barbarian: 2 }})], [other()], [{ do: "skill", key: "barbarian:rage" }, cast(bolt, "enemy-1")]);
    scene("refused-in-a-duel", [hero([bolt], { effects: [timed("duel-lock", 0, { partnerId: "enemy-1" })] })], [other({ effects: [timed("duel-lock", 0, { partnerId: "player" })] }), other()], [cast(bolt, "enemy-2"), cast(bolt, "enemy-1"), cast("minor-firewall-fire-damage")]);
    scene("refused-after-the-turn", [hero([bolt])], [other({ spells: [bolt] })], [until("enemy-1"), cast(bolt, "enemy-1"), cast(bolt, "player")]);
    const book = [
      { id: "made-empty-support", name: "Made Empty Support", element: "holy", tier: 1, type: "Support", manaCost: 5, priceSilver: 1, basePower: 10, primary: null, secondary: null, description: "", effects: [] },
      { id: "made-wrong-effect", name: "Made Wrong Effect", element: "fire", tier: 1, type: "Damage", manaCost: 5, priceSilver: 1, basePower: 10, primary: null, secondary: null, description: "",
        effects: [{ type: "damage", amount: "power", recipient: "target" }, { type: "no-such-effect", amount: 1, recipient: "self" }] },
      { id: "made-without-effects", name: "Made Without Effects", element: "dark", tier: 1, type: "Damage", manaCost: 5, priceSilver: 1, basePower: 10, primary: { stat: "wisdom", multiplier: 1 }, secondary: null, description: "" },
    ];
    scene("r-18-one-wrong-effect", [hero(["made-wrong-effect", "made-empty-support"])], [other()], [{ do: "picker", marked: "enemy-1" }, cast("made-wrong-effect", "enemy-1"), cast("made-empty-support")], { spellbook: book });
    scene("r-17-damage-without-a-recipient", [hero(["made-without-effects"])], [other({ equipment: worn(kit.masterwork("impshield", 50)) })], [cast("made-without-effects", "enemy-1", { next: [0.99] })], { spellbook: book });
    scene("refused-from-the-book-on-anothers-turn", [hero([bolt])], [other()], [until("enemy-1"), { do: "sheet-cast", key: bolt, target: "enemy-1" }, until("player"), { do: "sheet-cast", key: bolt, target: "enemy-1" }]);
    const taunting = timed("taunt-chance", 60, { name: "Taunting" });
    scene("r-12-a-refused-cast-draws-the-taunt", [hero([bolt, fire], { mana: 5 })], [other(), other({ effects: [taunting] })], [cast(bolt, "enemy-1", { next: [0.59] }), cast(bolt, "enemy-1", { next: [0.6] })]);
    scene("taunted", [hero([bolt, "minor-firewall-fire-damage"])], [other(), other({ effects: [taunting] })], [cast(bolt, "enemy-1", { next: [0.59, 0.5] }), until("player"), cast(bolt, "enemy-1", { next: [0.6, 0.5] }), until("player"), cast(bolt, "enemy-2")]);

    // What it costs.
    const cascade = "lesser-cascade-water-damage", again = [until("player"), cast(cascade, "enemy-1")];
    scene("cost-a-cascade", [hero([cascade, bolt])], [other({ attributes: { ...other().attributes, vitality: 600 } })], [cast(cascade, "enemy-1"), ...again, ...again, { do: "picker", marked: "enemy-1" }, ...again, until("player"), cast(bolt, "enemy-1"), ...again, ...again]);
    scene("cost-a-cascade-that-misses", [hero([cascade], { effects: [timed("spell-miss-chance", 50)] })], [other()], [cast(cascade, "enemy-1", { next: [0.4] }), until("player"), cast(cascade, "enemy-1", { next: [0.6] }), ...again]);
    for (const [name, list] of [["less", [timed("spell-cost-percent", 25)]], ["more", [timed("spell-cost-percent", -50)]], ["of-one-element", [timed("spell-cost-percent", 25, { element: "fire" })]], ["all-but-one", [timed("spell-cost-percent", 25, { excludedElements: ["fire"] })]], ["nothing", [timed("spell-cost-percent", 60), timed("spell-cost-percent", 60, { name: "More" })]]])
      scene("cost-" + name, [hero([fire, water], { effects: list })], [other()], [{ do: "picker" }, cast(fire, "enemy-1"), until("player"), cast(water, "enemy-1")]);
    // The Kugelblitz's mark lasts a turn and is gone when the marked one's begins, so nobody ever pays for it; the second enemy also has one that stands a turn longer.
    const kugelblitz = kit.masterwork("kugelblitz", 50), mark = timed("spell-cost-percent", -50, { name: "Another Kugelblitz's Mark", expiresTurn: 2 });
    scene("cost-the-kugelblitzs-mark-ends-too-early", [other({ equipment: worn(kugelblitz) })], [other({ spells: [fire] }), other({ spells: [fire], effects: [mark] })],
      [blow("enemy-1"), until("enemy-1"), cast(fire, "player"), until("enemy-2"), cast(fire, "player"), until("enemy-2"), cast(fire, "player")]);
    scene("r-15-the-picker-asks-the-sheet", [hero([bolt], { mana: 11, effects: [timed("spell-cost-percent", -50)] })], [other()], [{ do: "picker", marked: "enemy-1" }, cast(bolt, "enemy-1")]);
    scene("r-15-the-picker-greys-out-what-could-be-paid", [hero([bolt], { mana: 9, effects: [timed("spell-cost-percent", 50)] })], [other()], [{ do: "picker", marked: "enemy-1" }, cast(bolt, "enemy-1")]);

    // Misses.
    const veiled = percent => ({ effects: [timed("incoming-spell-miss-chance", percent)] }), blind = (percent, more) => ({ effects: [timed("spell-miss-chance", percent, more)] });
    for (const [percent, draw] of [[40, 0.399], [40, 0.4], [100, 0.999], [150, 0.999], [0, 0], [-20, 0]]) scene("miss-" + percent + "-percent-draw-" + draw, [hero([fire])], [other(veiled(percent))], [cast(fire, "enemy-1", { next: [draw] })]);
    scene("miss-both-chances-add", [hero([fire], blind(20))], [other({ ...veiled(30), race: "harpy" })], [cast(fire, "enemy-1", { next: [0.549] }), until("player"), cast(fire, "enemy-1", { next: [0.55] })]);
    scene("miss-a-harpy", [hero([fire, "minor-firewall-fire-damage"])], [other({ race: "harpy" }), other()], [cast(fire, "enemy-1", { next: [0.049] }), until("player"), cast("minor-firewall-fire-damage", null, { next: [0.049, 0.049] })]);
    scene("r-1-an-area-spell-forgets-its-element", [hero(["spark-lightning-damage", "storm-burst-lightning-damage"], blind(100, { excludedElements: ["lightning"] }))], [other(), other()], [cast("spark-lightning-damage", "enemy-1", { next: [0] }), until("player"), cast("storm-burst-lightning-damage", null, { next: [0, 0, 0.5, 0.5] })]);
    scene("r-1-and-misses-of-one-element-never-count", [hero(["spark-lightning-damage", "storm-burst-lightning-damage"], blind(100, { element: "lightning" }))], [other(), other()], [cast("spark-lightning-damage", "enemy-1", { next: [0] }), until("player"), cast("storm-burst-lightning-damage", null, { next: [0, 0, 0.5, 0.5] })]);
    scene("r-1-the-thunderstorm", [hero([lightning, "storm-burst-lightning-damage", "control-weather-wind-support"])], [other(), other()], [cast("control-weather-wind-support", null, { choice: "thunderstorm" }), until("player"), cast(lightning, "enemy-1", { next: [0.09] }), until("player"), cast("storm-burst-lightning-damage", null, { next: [0.09, 0.1, 0.9, 0.9] })]);
    scene("r-2-an-area-spell-that-misses-still-weakens", [hero(["chain-lightning-lightning-damage", "storm-burst-lightning-damage"], blind(50))], [other(), other()], [cast("chain-lightning-lightning-damage", null, { next: [0.1, 0.9] }), until("player"), cast("storm-burst-lightning-damage", null, { next: [0.1, 0.9, 0.05, 0.5] })]);
    scene("r-3-a-miss-takes-what-the-caster-gets", [hero(["sky-cutter-wind-damage", "dragonbreath-dawnfire-holy-damage"], { hp: 700, ...blind(50) })], [other(), other()], [cast("sky-cutter-wind-damage", "enemy-1", { next: [0.1] }), until("player"), cast("sky-cutter-wind-damage", "enemy-1", { next: [0.9] }), until("player"), cast("dragonbreath-dawnfire-holy-damage", null, { next: [0.1, 0.1] })]);

    // What a spell's damage meets.
    const met = (name, me, foe, ids = [fire, bolt], more = {}) => scene("damage-" + name, [hero(ids, me)], [other(foe)], [...ids.flatMap((id, index) => [...(index ? [until("player")] : []), cast(id, "enemy-1", more)])]);
    met("resisted", {}, { resistances: { fire: 40, basic: -30 } });
    met("resisted-whole", {}, { resistances: { fire: 100, basic: 120 } });
    met("armor-does-not-count", {}, { baseArmor: 500, equipment: { armor: kit.armour("full-plate", 60) } }, [fire]);
    met("the-element-it-resists-least", { classes: { avatar: 5 } }, { resistances: { fire: 60, water: 50, earth: 40, wind: 30, lightning: 20, ice: 10 } });
    met("one-element-taken-up", { state: { nextSpellElement: "ice" } }, { resistances: { fire: 60, ice: 10 } });
    const rays = [fire, "water-bolt-water-damage", "dark-bolt-dark-damage", "holy-bolt-holy-damage", "leaf-bolt-nature-damage"];
    for (const race of ["elemental", "dragon", "demon", "devil", "impid", "treant", "dryad", "merfolk"]) scene("damage-on-the-race-" + race, [hero(rays)], [other({ race, attributes: { ...other().attributes, speed: 30 } })], rays.flatMap(id => [until("player"), cast(id, "enemy-1")]));
    met("less-from-its-target", {}, { effects: [timed("incoming-spell-damage-percent", -25), timed("incoming-spell-damage-percent", 10, { name: "Fire", element: "fire" })] });
    met("a-shield-of-a-few-spells", {}, { effects: [timed("incoming-spell-damage-percent", -50, { remainingHits: 1 })] }, [fire, bolt]);
    met("a-barrier-first", {}, { state: { barrierHp: 60 } });
    met("guarded", {}, { effects: [{ type: "stance", name: "Guard", expiresTurn: 99 }] });
    met("siren", { race: "siren" }, { mana: 90 });
    for (const id of ["spellward-mirror", "aegis-medallion", "stormcatcher-coil", "first-light-pin", "bloodmoon-chalice"])
      scene("gear-" + id, [hero([fire], { hp: 700, mana: 300, equipment: { artifact1: "artifact-" + id + "-artifact" } })], [other({ mana: 100, spells: [fire, dark], equipment: { artifact1: "artifact-" + id + "-artifact" } })], [cast(fire, "enemy-1"), until("enemy-1"), cast(fire, "player"), until("player"), cast(fire, "enemy-1")]);
    for (const key of ["stormhide-cuirass", "hexbane-coat", "soulbound-barrier", "transformer", "seventh-cycle"]) {
      const equipment = worn(kit.masterwork(key, 50)), known = [fire, "spark-lightning-damage", bolt, "sky-cutter-wind-damage"];
      scene("gear-" + key, [hero(known, { equipment })], [other({ spells: known, hp: 700, mana: 300, equipment })], [...known.flatMap((id, index) => [...(index ? [until("player")] : []), cast(id, "enemy-1")]), until("enemy-1"), cast(fire, "player")]);
    }
    scene("gear-seventh-cycle-lets-go-in-a-spell", [hero([fire, "minor-firewall-fire-damage", heal], { equipment: worn(kit.masterwork("seventh-cycle", 50)), state: { equipmentCharges: { [kit.masterwork("seventh-cycle", 50)]: 7 } } })], [other(), other()], [{ do: "values", target: "player" }, cast(heal, "player"), until("player"), cast("minor-firewall-fire-damage"), until("player"), cast(fire, "enemy-1")]);
    for (const key of ["golden-apex", "plasma-blade", "hellish-rebuke", "staff-of-the-guild", "doctors-orders", "rootbark"])
      scene("gear-" + key, [hero([bolt, fire, heal, "drain-blood-damage"], { hp: 700, equipment: worn(kit.masterwork(key, 50)) }), other({ hp: 300 })], [other(), other()], [cast(bolt, "enemy-1"), until("player"), cast(fire, "enemy-1"), until("player"), cast(heal, "ally-1"), until("player"), cast("drain-blood-damage", "enemy-1")]);
    scene("r-9-ignoring-armor-does-nothing", [hero(["hemorrhage-lance-blood-damage", "drain-blood-damage"])], [other({ baseArmor: 0 }), other({ baseArmor: 400 })], [cast("hemorrhage-lance-blood-damage", "enemy-1"), until("player"), cast("hemorrhage-lance-blood-damage", "enemy-2"), one("enemy-1"), one("enemy-2")]);
    scene("r-13-what-comes-after-the-fall", [hero(["frost-shard-ice-damage", "glacial-spear-ice-damage"])], [other({ hp: 5 }), other({ hp: 5 }), other()], [cast("frost-shard-ice-damage", "enemy-1"), until("player"), cast("glacial-spear-ice-damage", "enemy-2", { next: [0.9, 0] })]);
    scene("r-30-the-caster-falls-and-is-healed", [hero(["drain-blood-damage"], { hp: 1 })], [other({ equipment: worn(kit.masterwork("hexbane-coat", 50)) })], [cast("drain-blood-damage", "enemy-1")]);
    const silence = "silence-at-the-end-death-damage", death = "sudden-heart-attack-death-damage";
    // Death drawn: Sudden Heart Attack has no damage of its own, Silence at the End strikes first; enemy-2 stands through that.
    const sturdier = other({ attributes: { ...other().attributes, vitality: 800 } }), twice = { attributes: { ...caster().attributes, mind: 640 } };
    scene("death-drawn", [hero([silence, death], twice)], [other(), sturdier, other()], [cast(death, "enemy-1", { next: [0.5, 0.999] }), until("player"), cast(death, "enemy-1", { next: [0.5, 0] }),
      until("player"), cast(silence, "enemy-2", { next: [0.5, 0.999] }), until("player"), cast(silence, "enemy-2", { next: [0.5, 0] })]);
    scene("r-8-an-instant-death-on-a-boss", [hero([death])], [{ creature: JIRUAN }, other()], [cast(death, "enemy-1", { next: [0.5, 0.999] }), until("player"), cast(death, "enemy-1", { next: [0.5, 0] })]);
    // The last phase of Nygheir begins at a quarter of his HP and can't be skipped: the first death stops there, the second is one.
    scene("r-8-an-instant-death-at-a-phases-floor", [hero([death])], [{ creature: NYGHEIR }, other()], [cast(death, "enemy-1", { next: [0.5, 0] }), one("enemy-1"), until("player"), cast(death, "enemy-1", { next: [0.5, 0] })]);
    scene("r-13-death-is-drawn-for-one-the-spell-has-killed", [hero([silence], twice)], [other(), other(), other()], [cast(silence, "enemy-1", { next: [0.5, 0.999] }), until("player"), cast(silence, "enemy-2", { next: [0.5, 0] })]);
    scene("r-16-a-short-stun-ends-a-long-one", [hero(["storm-burst-lightning-damage"])], [other({ effects: [timed("stun", 1, { name: "Stunned", expiresTurn: 3 })] }), other({ effects: [timed("control-immune", 1)] })], [cast("storm-burst-lightning-damage", null, { next: [0.9, 0.9, 0, 0] }), until("player"), until("player")]);
    // A charged blow's stun: it replaces the longer one, and is drawn on those it can't stun.
    const knocked = "knocked-earth-damage";
    scene("r-16-a-knock-ends-a-longer-stun-too", [hero([knocked], { equipment: worn(kit.weapon("longsword", 60)) })], [other({ effects: [timed("stun", 1, { name: "Stunned", expiresTurn: 4 })] }), other({ effects: [timed("debuff-immune", 1)] })],
      ["enemy-1", "enemy-2"].flatMap(foe => [cast(knocked), { ...blow(foe), next: [...strikes, 0] }, until("player")]).concat(until("player")));
    scene("a-stun-of-ones-own-resisted", [hero(["overcharge-cannon-basic-damage"], { effects: [timed("control-immune", 1)] })], [other()], [cast("overcharge-cannon-basic-damage", "enemy-1"), until("player")]);
    scene("r-22-gone-at-the-first-spell", [hero(["spellstop-dark-support", bolt])], [other({ spells: [bolt] })], [cast("spellstop-dark-support"), until("enemy-1"), cast(bolt, "player"), until("player"), until("enemy-1"), cast(bolt, "player")]);

    scene("death-an-undead-saves-itself", [hero([silence, death])], [other({ race: "undead" }), other({ race: "undead" })], [cast(death, "enemy-1", { next: [0.5, 0, 0] }), until("player"), cast(death, "enemy-1", { next: [0.5, 0, 0.9] }), until("player"), cast(silence, "enemy-2")]);

    // Healing, drains and cures.
    const hurt = more => other({ hp: 200, mana: 30, ...more }), received = (amount, name = "Received") => timed("healing-received-percent", amount, { name });
    scene("heal-more-and-less", [hero([heal], { mana: 542 }), hurt({ effects: [received(50), received(-20, "Less")] }), hurt({ effects: [received(-150)] }), hurt({ effects: [timed("class-poison", 1, { ownerId: "enemy-1", healingPenalty: 30 }), timed("class-poison", 1, { name: "Worse", ownerId: "enemy-1", healingPenalty: 40 })] })],
      [other()], ["ally-1", "ally-2", "ally-3"].flatMap(ally => [cast(heal, ally), until("player")]));
    scene("heal-whom-nothing-heals", [hero([heal, "ocean-without-shores-water-support"], { hp: 300 }), hurt({ race: "undead" }), hurt()], [other()], [cast(heal, "ally-1"), until("player"), cast("ocean-without-shores-water-support")]);
    for (const [name, giver, taker] of [["by-doctors-orders", worn(kit.masterwork("doctors-orders", 50)), {}], ["with-menders-thimble-and-triage-pouch", { artifact1: "artifact-menders-thimble-artifact" }, { artifact1: "artifact-triage-pouch-artifact" }]])
      scene("heal-" + name, [hero([heal, "drain-blood-damage"], { hp: 300, equipment: giver }), hurt({ equipment: taker })], [other()], [cast(heal, "ally-1"), until("player"), cast(heal, "player"), until("player"), cast("drain-blood-damage", "enemy-1")]);
    scene("drain-weakened-undead-and-an-enemys", [hero(["drain-blood-damage"], { hp: 200, effects: [received(-50)] })], [caster(["drain-blood-damage"], { hp: 200, attributes: { ...caster().attributes, speed: 50 } }), caster(["drain-blood-damage"], { hp: 200, race: "undead", state: { unlivingCaster: true }, attributes: { ...caster().attributes, speed: 45 } })],
      [cast("drain-blood-damage", "enemy-1"), until("enemy-1"), cast("drain-blood-damage", "player"), until("enemy-2"), cast("drain-blood-damage", "player")]);
    scene("siphon-more-than-there-is", [hero(["mana-needle-basic-damage"], { mana: 300 })], [other({ mana: 3 }), other({ mana: 0 })], [cast("mana-needle-basic-damage", "enemy-1"), until("player"), cast("mana-needle-basic-damage", "enemy-2")]);
    // What a cure may take away, one of everything that could be a hindrance, each cast the first of those left; and whom a random one finds.
    const ills = ["stun", "hunter-mark", "delayed-hp-loss-percent", "turn-start-max-hp-loss-percent", "incoming-weapon-hit-always", "all-stats-percent", "defense-flat", "weapon-hit-percent", "incoming-weapon-damage-percent", "incoming-spell-damage-percent", "incoming-attack-damage-percent",
      "class-poison", "healing-received-percent", "flee-disabled", "next-spell-penalty", "spell-cost-percent", "rooted", "taunt-chance"];
    const ill = type => timed(type, /^(all-stats|defense|weapon-hit|healing|spell-cost)/.test(type) ? -1 : 1, { name: type }), restore = "lesser-restoration-holy-support";
    scene("cure-what-it-can-take-away", [hero([restore]), other({ attributes: { ...other().attributes, speed: 1 }, effects: [...ills.map(ill), { ...ill("stun"), name: "unremovable", unremovable: true }] })], [other({ attributes: { ...other().attributes, speed: 1 } })],
      Array.from({ length: 14 }, (_, time) => [cast(restore, "ally-1", { next: time < 11 ? [0, 0] : [0] }), until("player")]).flat());
    scene("cure-drawn", [hero([restore, "soothing-rain-water-support", "divine-restoration-holy-support"], { effects: [slowed] }), hurt({ effects: [slowed, weakened, open] }), hurt()], [other()], [cast(restore, "ally-1", { next: [0, 0.99] }), until("player"), cast(restore, "ally-2"), until("player"), cast("soothing-rain-water-support", null, { next: [0.99, 0] }), until("player"), cast("soothing-rain-water-support", null, { next: [0, 0] }), until("player"),
      cast("soothing-rain-water-support", null, { next: [0.5, 0.5] }), until("player"), cast("soothing-rain-water-support")]);

    // The old weather: five to choose from; whoever comes later stands outside it, and the battle's own note of it never ends (R 24).
    const control = "control-weather-wind-support", choices = effects(spell(control))[0].choices.map(choice => choice.id);
    for (const choice of choices) scene("weather-" + choice, [hero([control, fire, "ice-bolt-ice-damage"]), other({ equipment: worn(kit.weapon("longbow", 60)) })], [other(), other({ equipment: worn(kit.weapon("longbow", 60)) })],
      [cast(control, null, { choice }), one("player"), one("enemy-1"), until("ally-1"), { do: "attack", target: "enemy-1" }, until("player"), { do: "picker", marked: "enemy-1" }, cast(fire, "enemy-1", { next: [0.0999] }), until("player"), cast("ice-bolt-ice-damage", "enemy-1", { next: [0.1] })]);
    scene("weather-the-window-that-asks", [hero([control])], [other()], [{ do: "picker", key: control }, cast(control, null, { choice: "blizzard" })]);
    scene("weather-one-after-another", [hero([control])], [caster([control], { attributes: { ...caster().attributes, speed: 50 } })], [cast(control, null, { choice: "blizzard" }), until("enemy-1"), cast(control, null, { choice: "drought" }), until("player"), cast(control, null, { choice: "drought" }), until("player")]);
    scene("r-24-the-weather-is-over-and-still-noted", [hero([control])], [other()], [cast(control, null, { choice: "blizzard" }), until("player", 14), until("player"), until("player")]);
    scene("weather-newcomers-stand-outside", [hero([control, "summon-lesser-imp-dark-summon"])], [other()], [cast(control, null, { choice: "blizzard" }), until("player"), cast("summon-lesser-imp-dark-summon")]);
    scene("r-5-nobody-is-asked", [hero([control], { items: ["consumable-archived-" + control] })], [other()], [{ do: "sheet-cast", key: control }, until("player"), { do: "item", key: "consumable-archived-" + control }, until("player"), cast(control, null, { choice: "no-such-weather" })]);

    // Lament: a second target for half again the Mana.
    const wand = worn(kit.masterwork("lament", 50)), three = [other(), other(), other()], both = (id, first, second, more = {}) => cast(id, first, { extra: second, ...more });
    scene("lament-two-enemies", [hero([water, "frost-shard-ice-damage"], { equipment: wand })], three, [{ do: "picker", marked: "enemy-1" }, both(water, "enemy-1", "enemy-2"), until("player"), both("frost-shard-ice-damage", "enemy-3", "enemy-1"), until("player"), cast(water, "enemy-1")]);
    scene("lament-two-allies", [hero([heal], { hp: 400, equipment: wand }), other({ hp: 200 })], [other()], [both(heal, "ally-1", "player"), until("player"), both(heal, "player", "ally-1")]);
    scene("lament-what-the-caster-gets-comes-once", [hero(["sky-cutter-wind-damage"], { equipment: wand })], three, [both("sky-cutter-wind-damage", "enemy-1", "enemy-2")]);
    scene("lament-each-can-be-missed", [hero(["sky-cutter-wind-damage"], { equipment: wand, ...blind(50) })], three, [[0.1, 0.9], [0.9, 0.1], [0.1, 0.1]].flatMap(next => [both("sky-cutter-wind-damage", "enemy-1", "enemy-2", { next }), until("player")]));
    scene("lament-refused", [hero([water, heal, "minor-firewall-fire-damage", "the-first-flame-fire-damage", "lightning-form-lightning-support"], { equipment: wand }), other(), other({ hp: 1 })], [other(), other({ hp: 1 }), other()],
      [both(water, "enemy-1", "enemy-1"), both(water, "enemy-1", "ally-1"), both("the-first-flame-fire-damage", null, "enemy-2"), both("lightning-form-lightning-support", null, "ally-1"), both(heal, "ally-1", "enemy-1"), blow("enemy-2"), both(water, "enemy-1", "enemy-2"), until("enemy-1"), blow("ally-2"), until("player"), both(heal, "ally-1", "ally-2"), both(water, "enemy-1", "nobody")]);
    scene("lament-not-without-the-wand", [hero([water])], three, [{ do: "picker", marked: "enemy-1" }, both(water, "enemy-1", "enemy-2"), cast(water, "enemy-1")]);
    scene("lament-not-enough-mana-for-two", [hero([water], { mana: 9, equipment: wand })], three, [{ do: "picker", marked: "enemy-1" }, both(water, "enemy-1", "enemy-2"), cast(water, "enemy-1")]);
    scene("lament-alone-with-one", [hero([water, heal], { equipment: wand })], [other()], [{ do: "picker", marked: "enemy-1" }]);
    scene("lament-the-second-one-falls-first", [hero([water], { equipment: { ...wand, artifact1: "artifact-forked-lightning-rod-artifact" } })], three.map((foe, index) => index === 1 ? { ...foe, hp: 1 } : foe), [both(water, "enemy-1", "enemy-2"), until("player"), both(water, "enemy-1", "enemy-3")]);
    scene("lament-rounds-twice", [hero(magic.catalogue.filter(one => magic.needsEnemy(one) && one.tier <= 3 && !magic.casterOf(one)).slice(0, 12).map(one => one.id), { equipment: wand, effects: [timed("spell-cost-percent", 13)] })], three, [{ do: "picker", marked: "enemy-1" }, both(water, "enemy-1", "enemy-2")]);
    scene("lament-an-enemy-holds-it", [other(), other()], [caster([water], { equipment: wand })], [until("enemy-1"), both(water, "player", "ally-1")]);
    scene("lament-taunted-to-the-same", [hero([water], { equipment: wand })], [other(), other(), other({ effects: [timed("taunt-chance", 100)] })], [both(water, "enemy-1", "enemy-2")]);

    // Echo Bell: one spell in ten for nothing. What reads the cost afterwards still finds it (R 7; R 6 is the classes').
    const bell = { equipment: { artifact1: "artifact-echo-bell-artifact" } }, shield = { equipment: worn(kit.masterwork("impshield", 50)) };
    scene("echo-bell-rings", [hero([fire, heal], bell)], [other()], [cast(fire, "enemy-1", { next: [0.099, 0.5] }), until("player"), cast(fire, "enemy-1", { next: [0.1, 0.5] }), until("player"), cast(heal, "player", { next: [0.05] })]);
    scene("echo-bell-asks-the-mana-first", [hero([fire], { mana: 5, ...bell })], [other()], [cast(fire, "enemy-1")]);
    scene("echo-bell-has-nothing-to-save", [hero([fire], { ...bell, effects: [timed("spell-cost-percent", 100)], items: ["consumable-archived-" + water] })], [other()], [cast(fire, "enemy-1"), until("player"), { do: "item", target: "enemy-1", key: "consumable-archived-" + water }]);
    // The Impshield: a Dark spell in twenty drunk whole, with the Mana it cost.
    const drinker = (more = {}) => other({ mana: 40, ...shield, ...more });
    scene("impshield-drinks", [hero([dark, fire])], [drinker()], [cast(dark, "enemy-1", { next: [0.049] }), until("player"), cast(dark, "enemy-1", { next: [0.05, 0.5] }), until("player"), cast(fire, "enemy-1")]);
    scene("impshield-from-an-area", [hero(["event-horizon-dark-damage"])], [drinker(), other(), drinker()], [cast("event-horizon-dark-damage", null, { next: [0, 0.9] })]);
    scene("impshield-full-of-mana", [hero([dark])], [other(shield)], [cast(dark, "enemy-1", { next: [0] })]);
    scene("impshield-on-the-second-of-two", [hero([dark], { equipment: wand })], [other(), drinker()], [both(dark, "enemy-1", "enemy-2", { next: [0.5, 0] })]);
    scene("impshield-a-dark-touch-is-enough", [hero([bolt], { state: { nextSpellElement: "dark" } })], [drinker()], [cast(bolt, "enemy-1", { next: [0] })]);
    scene("impshield-not-against-its-own", [hero(["spellstop-dark-support"], shield)], [other()], [cast("spellstop-dark-support")]);
    scene("impshield-not-an-archived-ones-mana", [hero([], { items: ["consumable-archived-" + dark] })], [drinker()], [{ do: "item", target: "enemy-1", key: "consumable-archived-" + dark, next: [0] }]);
    scene("r-7-mana-nobody-paid", [hero([dark], bell)], [drinker()], [cast(dark, "enemy-1", { next: [0, 0] })]);

    // The Forked Lightning Rod: once a cast, somebody the spell didn't hit.
    const rod = { equipment: { artifact1: "artifact-forked-lightning-rod-artifact" } };
    scene("fork-to-another", [hero([fire, bolt], rod)], [other({ resistances: { fire: 50 } }), other(), other()], [cast(fire, "enemy-1", { next: [0.5, 0] }), until("player"), cast(fire, "enemy-1", { next: [0.5, 0.99] })]);
    scene("fork-nobody-left", [hero(["the-first-flame-fire-damage", fire], rod)], [other(), other()], [cast("the-first-flame-fire-damage")]);
    scene("fork-after-an-area-spell-that-missed-one", [hero(["the-first-flame-fire-damage"], { ...rod, ...blind(50) })], [other(), other()], [cast("the-first-flame-fire-damage", null, { next: [0.1, 0.9, 0] })]);
    scene("fork-not-after-a-miss", [hero([fire], { ...rod, ...blind(100) })], [other(), other()], [cast(fire, "enemy-1")]);
    scene("fork-not-when-nothing-got-through", [hero([fire], rod)], [other({ resistances: { fire: 100 } }), other()], [cast(fire, "enemy-1")]);
    scene("fork-with-two-elements", [hero([fire], { ...rod, classes: { avatar: 5 } })], [other(), other({ resistances: { fire: 50, ice: -20 } })], [cast(fire, "enemy-1")]);

    // An archived spell: an item, one Action Point, no Mana.
    const archived = id => "consumable-archived-" + id;
    scene("archived-used-up", [hero([], { mana: 0, items: [archived(fire), archived(fire), archived(heal)] })], [other()], [{ do: "item", target: "enemy-1", key: archived(fire) }, { do: "item", target: "enemy-1", key: archived(fire) }, { do: "item", target: "enemy-1", key: archived(fire) }, { do: "item", key: archived(heal) }, { do: "item", target: "player", key: archived(heal) }]);
    // A Quartermaster keeps what they used 15 times in 100; a companion and an enemy use up their own bag's.
    const uses = (key, target, next) => ({ do: "item", target, key: archived(key), ...(next ? { next } : {}) });
    scene("archived-used-and-kept", [hero([], { classes: { quartermaster: 1 }, items: [archived(fire)] })], [other()], [uses(fire, "enemy-1", [0.5, 0.149]), uses(fire, "enemy-1", [0.5, 0.15]), uses(fire, "enemy-1")]);
    scene("archived-by-a-companion-and-an-enemy", [hero([], { items: [archived(fire)] }), other({ classes: { quartermaster: 1 }, items: [archived(water)] })], [other({ items: [archived(dark)] })],
      [uses(water, "enemy-1"), until("ally-1"), uses(water, "enemy-1", [0.5, 0.149]), uses(water, "enemy-1", [0.5, 0.15]), uses(water, "enemy-1"), uses(fire, "enemy-1"), until("enemy-1"), uses(dark, "ally-1", [0.5, 0]), uses(dark, "ally-1")]);
    scene("archived-counts-in-the-streak", [hero([cascade], { items: [archived(cascade)] })], [other()], [cast(cascade, "enemy-1"), { do: "item", target: "enemy-1", key: archived(cascade) }, until("player"), cast(cascade, "enemy-1")]);
    scene("archived-by-the-undead", [hero([], { race: "undead", items: [archived(fire)] })], [other()], [{ do: "item", target: "enemy-1", key: archived(fire) }]);
    scene("archived-another-creatures", [hero([], { items: [archived("war-horn-basic-unique")] })], [other()], [{ do: "item", key: archived("war-horn-basic-unique") }]);

    // A General's Focus Fire: whoever damages the marked one with a spell or a weapon sends the others of the side ahead.
    scene("mark-of-a-general", [hero([bolt, "minor-firewall-fire-damage"], { classes: { strategist: 7, general: 4 } }), other(), other({ hp: 1 })], [other({ attributes: { ...other().attributes, vitality: 900 } }), other()],
      [cast(bolt, "enemy-1"), until("player"), { do: "skill", key: "strategist:focus-fire", target: "enemy-1" }, cast(bolt, "enemy-1"), until("player"), cast(bolt, "enemy-2"), until("ally-1"), blow("enemy-1"), until("player"), cast("minor-firewall-fire-damage")]);

    // Undead enemies that know spells (R 21): they only strike.
    scene("r-21-undead-with-spells", [other(), other()], [caster([fire, bolt, heal], { race: "undead" }), caster([fire, bolt, heal])], [until("enemy-1"), { do: "ai" }, { do: "ai" }, until("enemy-2"), { do: "ai" }, { do: "ai" }]);

    // The spell book's "Use" where nobody fights (R 4): the Mana goes, nothing comes.
    add("outside-every-spell", { outside: true, party: [caster([], { hp: 700 })], actions: magic.catalogue.map(one => ({ do: "use", key: one.id })) });
    add("r-4-a-heal-that-heals-nobody", { outside: true, party: [caster([heal], { hp: 10 })], actions: [{ do: "use", key: heal }, { do: "use", key: "seraphic-shelter-holy-support" }] });
    const shelter = "seraphic-shelter-holy-support", cloak = "burning-cloak-fire-support", use = key => ({ do: "use", key });
    add("outside-without-the-mana", { outside: true, party: [caster([heal, shelter], { mana: 3 })], actions: [use(shelter), use(heal)] });
    // A skill that waits for a spell is over with one that fits it, and changes what it costs; a refused spell leaves it waiting.
    const ready = (name, classes, active, more) => add("outside-with-" + name, { outside: true, party: [caster([shelter, cloak], { classes, ...more })], active, actions: [use(shelter), use(cloak), use(heal)] });
    ready("a-skill-that-waits-for-any-spell", { "great-mage": 7 }, ["great-mage:magnum-opus"]);
    ready("a-skill-that-waits-for-a-fire-spell", { pyromancer: 9 }, ["pyromancer:kindle"]);
    ready("two-skills", { pyromancer: 9, wizard: 7 }, ["wizard:doubled-spell", "pyromancer:kindle"]);
    ready("a-skill-and-too-little-mana", { "great-mage": 7 }, ["great-mage:magnum-opus"], { mana: 3 });
    return cases;
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
