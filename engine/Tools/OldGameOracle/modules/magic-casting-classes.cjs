/* What the old classes do to a cast, before, while and after it (GM7 step A1, for A9 and A22): scenes as magic-casting's. A class stands at its highest level.
     repeat-…, r-10-…, r-28-…        Doubled Spell, Arcane Chorus, Sovereign Tide, Arcane Echo
     copy-…, r-19-…                  Open Ledger, Spell Mirror
     points-…, storm-…, sun-…, r-23-…     what a cast leaves behind and what lets it go
     hinder-…, countercast-…         Mute Sigil, Null Strike, a Guard that interrupts
     siphon-…, pure-spells-…, r-6-…  the element taken from a blow; Mana paid back
     random-…                        Wild Thesis: any spell up to the highest known tier
     next-spell-…                    skills that wait for a spell: which spell uses them up, what it costs and has then
     struck-…, heal-…, ward-…        classes on the other end of a spell, and healers
     notes-…, r-20-…                 the Archivist's Field Notes after a victory
   What classes do to a spell's numbers alone is magic-numbers', summoners are magic-casting-summons', a class's own blows and skills battle-classes'. */
const fighters = require("../shared/battle/fighters.cjs"), spells = require("../shared/battle/spells.cjs"), sources = require("../shared/battle/sources.cjs");

const CLASSES = ["wizard", "wise-man", "aquamancer", "hierophant", "archivist", "mirror-mage", "sorcerer", "stormcaller", "sunstrider", "spellbreaker", "nullblade", "element-siphon", "spellcaster", "scholar", "mage",
  "great-mage", "electromancer", "pyromancer", "hemomancer", "warlock", "joker", "demon-lord", "hero", "monk", "sanguine-medic", "lifewarden", "guardian", "bulwark", "chaos-cultist"];
const ZIK_LUN = "zik-lun-armored-hulk-unique-level-24", GORTHOK = "thunder-boar-gorthok-level-40", WOLF = "juvenile-wolf-beast-level-2";
// Those Wild Thesis finds in its sixteen scenes.
const DRAWN = ["ice-elemental-level-25", "fire-spirit-mage-level-8"];

module.exports = {
  where: "node",
  sources: sources([...new Set([...sources.creatures([ZIK_LUN, GORTHOK, WOLF, ...DRAWN, ...sources.called(["summon-juvenile-bear-nature-summon", "war-horn-basic-unique"])]), ...sources.of("classes", CLASSES)])]),
  cases(old) {
    const kit = fighters(old), magic = spells(old, kit), { caster, other, cast, until, strikes, worn } = magic, cases = [];
    const scene = (name, party, enemies, actions, rest = {}) => cases.push(kit.scene(name, { magic: true, party, enemies, actions, ...rest }));
    const timed = (type, amount, more = {}) => ({ key: "made:" + (more.name || type), name: "Made", type, amount, expiresTurn: 99, ...more });
    const one = id => ({ do: "values", target: id }), blow = (target, next = strikes) => ({ do: "attack", target, next }), picker = { do: "picker", marked: "enemy-1" };
    const skill = (key, target) => ({ do: "skill", key, ...(target ? { target } : {}) });
    const classed = (id, known, more = {}) => caster(known, { classes: { [id]: sources.data("classes", id).maxLevel }, ...more });
    const sword = kit.weapon("longsword", 60), wall = (more = {}) => other({ attributes: { ...other().attributes, vitality: 900 }, ...more }), slow = { ...caster().attributes, speed: 50 };
    const bolt = "spell-bolt-basic-damage", fire = "fire-bolt-fire-damage", water = "water-bolt-water-damage", ice = "frost-shard-ice-damage", spark = "spark-lightning-damage", gust = "quick-gust-wind-damage", holy = "greater-heal-holy-support";
    const area = "minor-firewall-fire-damage", haste = "lightning-form-lightning-support", bear = "summon-juvenile-bear-nature-summon", cascade = "lesser-cascade-water-damage", silence = "silence-at-the-end-death-damage";
    const me = "player", foe = "enemy-1", blind = percent => ({ effects: [timed("spell-miss-chance", percent)] });

    // The repeated spell: paid once, two Action Points dearer, each time with its own miss.
    const doubled = skill("wizard:doubled-spell");
    scene("repeat-doubled", [classed("wizard", [bolt, area])], [wall(), wall()], [doubled, picker, cast(bolt, foe), until(me), picker, cast(bolt, foe), doubled]);
    scene("repeat-over-everybody", [classed("wizard", [area])], [wall(), wall()], [doubled, cast(area)]);
    scene("repeat-each-can-miss", [classed("wizard", [ice], blind(50))], [wall()], [doubled, cast(ice, foe, { next: [0.1, 0.9] })]);
    scene("repeat-misses-the-second-time", [classed("wizard", [ice], blind(50))], [wall()], [doubled, cast(ice, foe, { next: [0.9, 0.1] })]);
    scene("repeat-counts-once-in-the-streak", [classed("wizard", [cascade])], [wall()], [doubled, cast(cascade, foe), until(me), picker, cast(cascade, foe)]);
    scene("repeat-a-summon-has-its-limit", [classed("wizard", [bear])], [wall()], [doubled, cast(bear)]);
    scene("repeat-a-heal", [classed("wizard", [holy], { hp: 100 })], [wall()], [doubled, cast(holy, me)]);
    scene("repeat-with-lament", [classed("wizard", [water], { equipment: worn(kit.masterwork("lament", 50)) })], [wall(), wall()], [doubled, picker, cast(water, foe, { extra: "enemy-2" })]);
    scene("repeat-against-the-impshield", [classed("wizard", ["dark-bolt-dark-damage"])], [wall({ mana: 40, equipment: worn(kit.masterwork("impshield", 50)) })], [doubled, cast("dark-bolt-dark-damage", foe, { next: [0.04] })]);
    scene("repeat-with-the-forked-rod", [classed("wizard", [fire], { equipment: { artifact1: "artifact-forked-lightning-rod-artifact" } })], [wall(), wall()], [doubled, cast(fire, foe)]);
    scene("repeat-death-is-drawn-twice", [classed("wizard", [silence], { attributes: { ...caster().attributes, mind: 640 } })], [wall()], [doubled, cast(silence, foe, { next: [0.5, 0.9, 0.5, 0] })]);
    scene("repeat-an-archived-one-too", [classed("wizard", [bolt], { items: ["consumable-archived-" + fire] })], [wall()], [doubled, { do: "item", target: foe, key: "consumable-archived-" + fire }, picker, cast(bolt, foe)]);
    scene("repeat-three-times-weaker", [classed("wise-man", [bolt])], [wall()], [picker, skill("wise-man:arcane-chorus"), picker, cast(bolt, foe)]);
    scene("repeat-only-a-water-spell", [classed("aquamancer", [fire, water])], [wall()], [skill("aquamancer:sovereign-tide"), picker, cast(fire, foe), until(me), cast(water, foe), until(me), cast(water, foe)]);
    scene("repeat-an-echo-of-the-arcane", [classed("hierophant", [bolt, fire])], [wall()], [skill("hierophant:arcane-echo"), picker, cast(bolt, foe), picker, cast(bolt, foe)]);
    scene("repeat-of-an-enemy", [wall()], [classed("wizard", [bolt], { attributes: slow })], [until(foe), skill("wizard:doubled-spell"), cast(bolt, me)]);
    scene("r-10-a-repeat-strikes-the-fallen", [classed("wizard", [bolt])], [other({ hp: 5 }), other()], [doubled, cast(bolt, foe)]);
    scene("r-10-and-the-last-of-them", [classed("wise-man", [bolt])], [other({ hp: 5 })], [skill("wise-man:arcane-chorus"), cast(bolt, foe)]);
    const onFriend = id => magic.needsFriend(magic.spell(id)) ? me : null;
    for (const id of [haste, "icebound-aegis-ice-support", "tide-ward-water-support"]) {
      scene("r-28-repeated-" + id + "-adds-to-itself", [classed("wizard", [id])], [wall()], [one(me), doubled, cast(id, onFriend(id)), one(me)]);
      scene("r-28-cast-twice-" + id + "-only-renews-it", [classed("wizard", [id])], [wall()], [one(me), cast(id, onFriend(id)), one(me), until(me), cast(id, onFriend(id)), one(me)]);
    }

    // The copied spell: an enemy's last one, at 70 or 75 % of the copier's own power with it, in its own element.
    const ledger = target => skill("archivist:open-ledger", target), mirror = target => skill("mirror-mage:spell-mirror", target);
    const known = [ice, area, holy, haste, bear, silence, "thunderbolt-of-talos-lightning-unique"];
    for (const [name, id, target] of [["a-strike", ice, me], ["an-area-spell", area, null], ["a-heal", holy, foe], ["what-the-caster-gets", haste, null], ["a-summon", bear, null]])
      scene("copy-" + name, [classed("archivist", [bolt], { hp: 500 }), wall()], [caster(known, { hp: 500, attributes: slow }), wall()], [until(foe), cast(id, target), until(me), ledger("enemy-2"), ledger(foe), ledger(foe)]);
    scene("copy-by-the-mirror", [classed("mirror-mage", [bolt]), wall()], [caster(known, { attributes: slow }), wall()], [mirror(foe), until(foe), cast(ice, me), until(me), mirror(foe)]);
    scene("copy-a-creatures-own-spell", [classed("archivist", [bolt]), wall()], [{ creature: GORTHOK }], [until(foe), cast("thunderbolt-of-talos-lightning-unique", me), until(me), ledger(foe)]);
    scene("copy-the-war-horn", [classed("mirror-mage", [bolt]), wall()], [{ creature: ZIK_LUN }], [until(foe), cast("war-horn-basic-unique"), until(me), mirror(foe)]);
    scene("copy-an-interrupted-one", [classed("spellbreaker", [], { classes: { spellbreaker: 6, archivist: 5 } }), wall()], [caster(known, { attributes: slow })], [{ do: "guard" }, until(foe), cast(ice, me, { next: [0.1] }), until(me), ledger(foe)]);
    scene("copy-by-an-enemy", [caster([ice]), wall()], [classed("archivist", [], { attributes: slow })], [cast(ice, foe), until(foe), ledger(me)]);
    scene("r-19-a-copy-never-misses", [classed("archivist", [bolt], blind(100)), wall()], [caster(known, { attributes: slow })], [until(foe), cast(ice, "ally-1"), until(me), cast(bolt, foe), ledger(foe)]);

    // Points and charges.
    const blast = target => skill("sorcerer:sorcery-blast", target);
    scene("points-one-for-each-spell", [classed("sorcerer", [bolt, area], { items: ["consumable-archived-" + fire] })], [wall({ spells: [bolt] })], [blast(foe), cast(bolt, foe), { do: "item", target: foe, key: "consumable-archived-" + fire }, until(me), cast(area), blast(foe), blast(foe), until(foe), cast(bolt, me)]);
    scene("points-lower-what-spells-do", [classed("sorcerer", [bolt], { state: { sorceryPoints: 9 } })], [wall({ spells: [bolt] })], [until(foe), cast(bolt, me), until(me), blast(foe), until(foe), cast(bolt, me)]);
    scene("points-a-missed-one-counts-an-interrupted-one-not", [classed("sorcerer", [bolt], blind(50))], [classed("spellbreaker", [], { attributes: { ...slow, speed: 61 } })], [until(me), cast(bolt, foe, { next: [0.1] }), until(foe), { do: "guard" }, until(me), cast(bolt, foe, { next: [0.1] })]);
    scene("points-with-every-repeat", [classed("sorcerer", [bolt], { classes: { sorcerer: 5, wizard: 7 } })], [wall()], [doubled, cast(bolt, foe)]);
    const burst = skill("stormcaller:stormburst"), wind = "wind-slash-wind-damage", gale = magic.catalogue.some(spell => spell.id === wind) ? wind : gust;
    scene("storm-wind-and-lightning-in-turn", [classed("stormcaller", [spark, gust, bolt])], [wall()], [cast(spark, foe), until(me), cast(gust, foe), until(me), picker, one(me), cast(spark, foe), until(me), cast(bolt, foe), until(me), cast(gust, foe), until(me), cast(gust, foe)]);
    scene("r-23-stormburst-says-nothing", [classed("stormcaller", [spark, gust], { state: { stormCharges: 3 } }), wall()], [wall(), wall({ race: "harpy" })], [one(me), { do: "forecast" }, burst, { do: "forecast" }, one(me)]);
    scene("storm-burst-without-a-charge", [classed("stormcaller", [spark, gale])], [wall()], [burst, cast(spark, foe)]);
    for (const [name, minutes] of [["day", 720], ["night", 60], ["dawn", 360], ["dusk", 1080]]) scene((name === "day" ? "r-23-sunflare-says-nothing-by-" : "sun-") + name, [classed("sunstrider", ["holy-bolt-holy-damage", fire].filter(id => magic.catalogue.some(spell => spell.id === id)))], [wall(), wall({ race: "demon" })], [picker, one(me), skill("sunstrider:sunflare")], { minutes });

    // Hindering somebody's next spell.
    const mute = target => skill("spellbreaker:mute-sigil", target), nothing = skill("nullblade:null-strike");
    scene("r-23-mute-sigil-says-nothing", [classed("spellbreaker", []), wall()], [caster([bolt, area], { attributes: slow })], [mute(foe), until(foe), cast(bolt, me), cast(bolt, me), until(foe), cast(bolt, me)]);
    scene("hinder-a-heal-and-a-spell-without-power", [classed("spellbreaker", []), wall()], [caster([holy, "sudden-heart-attack-death-damage", bolt], { hp: 100, attributes: slow })], [mute(foe), until(foe), cast(holy, foe), until(foe), cast(bolt, me)]);
    scene("hinder-by-a-blow", [classed("nullblade", [], { equipment: worn(sword) }), wall()], [caster([bolt], { attributes: slow })], [nothing, blow(foe), until(foe), cast(bolt, me), until(foe), cast(bolt, me)]);
    scene("hinder-both-at-once", [classed("nullblade", [], { equipment: worn(sword), classes: { nullblade: 6, spellbreaker: 6 } }), wall()], [caster([area], { attributes: slow })], [nothing, mute(foe), blow(foe), until(foe), cast(area), until(foe), cast(area)]);
    scene("hinder-an-archived-spell", [caster([], { items: ["consumable-archived-" + fire], effects: [timed("next-spell-penalty", 40)] })], [wall()], [{ do: "item", target: foe, key: "consumable-archived-" + fire }]);
    scene("countercast-while-on-guard", [classed("spellbreaker", []), wall()], [caster([bolt, area, ice], { attributes: slow })], [{ do: "guard" }, until(foe), cast(bolt, me, { next: [0.249] }), until(me), { do: "guard" }, until(foe), cast(bolt, me, { next: [0.25, 0.5] }), until(me), until(foe), cast(bolt, me), until(me), { do: "guard" }, until(foe), cast(area)]);
    scene("countercast-once-a-turn", [classed("spellbreaker", []), wall()], [caster([gust], { attributes: slow }), caster([gust], { attributes: { ...slow, speed: 49 } })], [{ do: "guard" }, until(foe), cast(gust, me, { next: [0.9] }), until("enemy-2"), cast(gust, me)]);
    scene("countercast-takes-the-waiting-skill-too", [classed("spellbreaker", []), wall()], [classed("wizard", [bolt], { attributes: slow })], [{ do: "guard" }, until(foe), skill("wizard:doubled-spell"), cast(bolt, me, { next: [0] }), until(foe), cast(bolt, me)]);

    // Elements taken and Mana paid back.
    const attune = skill("element-siphon:siphon-charge");
    scene("siphon-the-last-element", [classed("element-siphon", [bolt, water], { mana: 300 }), wall()], [caster([fire, area], { attributes: slow })], [attune, until(foe), cast(fire, me), until(me), attune, picker, cast(bolt, foe), until(me), cast(bolt, foe), until(foe), cast(area)]);
    scene("siphon-a-weapons-blow", [classed("element-siphon", [water], { mana: 300 })], [wall({ attackElement: "dark" })], [until(foe), blow(me), until(me), attune, picker, cast(water, foe)]);
    scene("pure-spells-one-in-a-turn", [classed("spellcaster", [bolt, gust, fire], { equipment: worn(sword) })], [wall()], [cast(fire, foe), until(me), cast(gust, foe), cast(gust, foe), until(me), cast(gust, foe), blow(foe), until(me), blow(foe), until(me), cast(gust, foe), { do: "guard" }, until(me)]);
    scene("pure-spells-not-for-an-archived-one", [classed("spellcaster", [bolt], { mana: 100, items: ["consumable-archived-" + fire] })], [wall()], [{ do: "item", target: foe, key: "consumable-archived-" + fire }, until(me)]);
    scene("pure-spells-with-a-ready-skill", [classed("spellcaster", [bolt])], [wall()], [skill("spellcaster:quickened-spell"), picker, cast(bolt, foe), picker, until(me)]);
    scene("r-6-pure-spells-pays-back-what-the-bell-saved", [classed("spellcaster", [fire], { mana: 300, equipment: { artifact1: "artifact-echo-bell-artifact" } })], [wall()], [cast(fire, foe, { next: [0, 0.5] }), until(me), cast(fire, foe, { next: [0.5, 0.5] }), until(me)]);

    // Wild Thesis: which spell is drawn, whom it goes for, what it leaves; its own miss, nothing paid.
    const wild = target => skill("scholar:wild-thesis", target), tiers = { 2: "ember-brand-fire-damage", 9: silence };
    for (let at = 0; at < 16; at++) scene("random-" + (at + 1), [classed("scholar", [bolt, tiers[at % 2 ? 2 : 9]].filter(id => magic.catalogue.some(spell => spell.id === id)), { hp: 500 }), wall({ hp: 900 })], [wall({ race: at % 5 === 0 ? "harpy" : "human" }), wall()], [wild("enemy-2"), until(me)]);
    for (const [name, draw] of [["the-first-of-them", 0], ["the-last-of-them", 0.999]]) scene("random-" + name, [classed("scholar", [bolt])], [wall()], [wild(foe)].map(action => ({ ...action, next: [draw, 0.5] })));
    // Those it can draw, in the catalogue's order; the draw that finds one of them.
    const drawable = magic.catalogue.filter(spell => !magic.casterOf(spell) && !magic.effects(spell).some(effect => effect.requiresDefeatedEnemy)), drawn = (id, among = drawable) => Math.round((among.findIndex(spell => spell.id === id) + 0.5) / among.length * 10000) / 10000;
    for (const [name, id, more] of [["the-weather-is-torrential-rain", "control-weather-wind-support", []], ["a-friends-spell-goes-to-oneself", "mending-spring-water-support", []], ["everybodys-weakness", "world-s-weight-earth-damage", [0.5, 0]], ["a-miss", ice, [0.01]], ["the-first-flame", "the-first-flame-fire-damage", []]])
      scene("random-" + name, [classed("scholar", [bolt, silence], { hp: 500, effects: [timed("spell-miss-chance", 5)] }), wall({ hp: 900 })], [wall(), wall()], [{ ...wild("enemy-2"), next: [drawn(id), ...more] }]);
    // The same draw without a bear and beside one: at its limit the summon isn't among those drawn from, so the next in the list comes.
    scene("random-a-summon", [classed("scholar", [bear, silence]), wall()], [wall()], [{ ...wild(foe), next: [drawn(bear)] }]);
    scene("random-a-summon-at-its-limit-is-left-out", [classed("scholar", [bear, silence]), wall()], [wall()], [cast(bear), { ...wild(foe), next: [drawn(bear)] }]);
    // What other classes add: a Sorcerer's point, missed or not; a Chaos Cultist's second creature where the spell sets no limit (it stands last in the catalogue).
    const scholarAnd = (id, known, more = {}) => classed("scholar", known, { classes: { scholar: 5, [id]: sources.data("classes", id).maxLevel }, ...more });
    for (const [name, draw] of [["", 0.99], ["-though-it-misses", 0.49]]) scene("random-gives-a-sorcery-point" + name, [scholarAnd("sorcerer", [ice], blind(50)), wall()], [wall()], [{ ...wild(foe), next: [drawn(ice, drawable.filter(spell => spell.tier === 1)), draw] }, blast(foe)]);
    const guest = { id: "made-guest-nature-summon", name: "Made Guest", element: "nature", tier: 1, type: "Summon", manaCost: 5, priceSilver: 1, basePower: 0, primary: null, secondary: null, description: "", effects: [{ type: "summon-friendly", enemyId: WOLF, recipient: "self" }] };
    const grand = { do: "skill", key: "chaos-cultist:grand-demon-summoning" };
    scene("random-brings-one-creature-more", [scholarAnd("chaos-cultist", [bolt]), wall()], [wall()], [grand, until(me, 2), { ...wild(foe), next: [0.9999] }, picker], { spellbook: [guest] });
    scene("random-without-a-spell", [classed("scholar", [])], [wall()], [wild(foe)]);
    scene("random-by-an-enemy", [wall(), wall()], [classed("scholar", [bolt, silence], { attributes: slow })], [until(foe), wild(me)]);

    // Skills that wait for a spell.
    const waits = (name, id, key, list, more = {}) => scene("next-spell-" + name, [classed(id, list, more), wall({ hp: 900 })], [wall(), wall()], [picker, skill(id + ":" + key), picker, ...list.flatMap(known => [cast(known, magic.needsEnemy(magic.spell(known)) ? foe : null), until(me)]), picker]);
    waits("mana-overload", "mage", "mana-overload", [bolt, fire]);
    scene("next-spell-mana-overload-is-too-dear", [classed("mage", [fire], { mana: 20 })], [wall()], [skill("mage:mana-overload"), picker, cast(fire, foe)]);
    waits("quickened", "spellcaster", "quickened-spell", [area, bolt]);
    waits("magnum-opus", "great-mage", "magnum-opus", [fire, ice, bolt, water]);
    waits("kindle", "pyromancer", "kindle", [bolt, fire, area]);
    waits("living-inferno", "pyromancer", "living-inferno", [fire, bolt]);
    waits("voltaic-overcharge", "electromancer", "voltaic-overcharge", [fire, spark, spark]);
    waits("arcane-compression", "hierophant", "arcane-compression", [fire, bolt, bolt]);
    waits("crimson-apotheosis", "hemomancer", "crimson-apotheosis", ["blood-bolt-blood-damage", bolt], { mana: 200 });
    waits("dark-ascendance", "warlock", "dark-ascendance", ["dark-bolt-dark-damage", bolt]);
    waits("the-world-revolving", "joker", "the-world-revolving", [fire, bolt, fire, bolt, fire]);
    waits("world-ender", "demon-lord", "world-ender", [bolt, bolt]);
    waits("world-ender-on-an-area", "demon-lord", "world-ender", [area, bolt]);
    waits("world-saver", "hero", "world-saver", [bolt, bolt]);
    scene("next-spell-world-saver-through-everything", [classed("hero", [fire])], [wall({ race: "dragon", resistances: { fire: 80 }, state: { barrierHp: 40 }, effects: [timed("incoming-spell-damage-percent", -50)] })], [until(me), skill("hero:world-saver"), cast(fire, foe), until(me), cast(fire, foe)]);
    scene("next-spell-a-summons-doubled-turns-are-the-summoners", [classed("wizard", [bear, bolt])], [wall()], [doubled, cast(bolt, foe), until(me), cast(bear)]);

    // On the other end of a spell.
    scene("struck-the-mirror-mages-veil", [caster([bolt, area, "drain-blood-damage"], { hp: 700 }), wall()], [classed("mirror-mage", [], { attributes: slow }), wall()], [cast(bolt, foe), until(me), cast(area), until(me), cast("drain-blood-damage", foe)]);
    scene("struck-the-monks-discipline", [caster([bolt, area])], [classed("monk", [], { attributes: slow })], [cast(bolt, foe, { next: [0.5, 0.099] }), until(me), cast(bolt, foe, { next: [0.5, 0.1] }), until(me), cast(area, null, { next: [0.5, 0] })]);
    scene("ward-the-guardian-steps-in", [caster([bolt, area])], [wall(), classed("guardian", [], { attributes: slow })], [cast(bolt, foe, { next: [0.349, 0.5] }), until(me), cast(bolt, foe, { next: [0.35, 0.5] }), until(me), cast(area), until(me), cast(bolt, "enemy-2")]);
    scene("ward-the-bulwarks-interpose", [caster([bolt, area])], [classed("bulwark", [], { attributes: { ...slow, speed: 61 } }), wall()], [until(foe), skill("bulwark:interpose", "enemy-2"), until(me), cast(bolt, "enemy-2"), until(me), cast(area)]);
    scene("ward-the-guardians-bond", [caster([bolt])], [classed("guardian", [], { attributes: { ...slow, speed: 61 } }), wall()], [until(foe), skill("guardian:aegis-bond", "enemy-2"), until(me), cast(bolt, "enemy-2")]);
    scene("ward-lament-asks-for-each", [caster([water], { equipment: worn(kit.masterwork("lament", 50)) })], [classed("bulwark", [], { attributes: { ...slow, speed: 61 } }), wall(), wall()], [until(foe), skill("bulwark:interpose", "enemy-2"), until(me), cast(water, "enemy-3", { extra: "enemy-2" })]);
    scene("heal-more-than-there-is-room-for", [classed("lifewarden", [holy, "sanctuary-hymn-holy-support"], { mana: 542 }), wall({ hp: 1700 })], [wall({ equipment: worn(sword) })], [cast(holy, "ally-1"), until(foe), blow("ally-1"), until(me), cast("sanctuary-hymn-holy-support", "ally-1")]);
    scene("heal-by-a-medic-below-half", [classed("sanguine-medic", [holy], { hp: 300 }), wall({ hp: 100 })], [wall()], [cast(holy, "ally-1"), until(me), cast(holy, me), until(me), cast(holy, "ally-1")]);

    // Field Notes: one spell an enemy was seen to cast, up to the highest known tier, as an item; asked after a victory only.
    const falls = { hp: 1 }, archivist = (known, more = {}) => classed("archivist", known, { equipment: worn(sword), ...more });
    scene("notes-what-was-seen", [archivist([bolt, area]), wall()], [caster([ice, holy, area], { ...falls, attributes: { ...slow, speed: 61 } })], [until(foe), cast(ice, me), until(foe), cast(holy, foe), until(foe), cast(ice, me), until(me), cast(bolt, foe, { next: [0.5] }), { do: "notes" }]);
    scene("notes-nothing-of-a-higher-tier", [archivist([bolt]), wall()], [caster([ice, silence, bolt], { ...falls, attributes: { ...slow, speed: 61 } })], [until(foe), cast(bolt, me), until(foe), cast(silence, me, { next: [0.5, 0.9] }), until(me), blow(foe), { do: "notes" }]);
    scene("notes-not-without-the-class", [caster([bolt], { equipment: worn(sword) }), wall()], [caster([ice], { ...falls, attributes: { ...slow, speed: 61 } })], [until(foe), cast(ice, me), until(me), blow(foe), { do: "notes" }]);
    scene("r-20-notes-of-the-war-horn", [archivist([bolt, magic.catalogue.find(spell => spell.tier === 3 && !magic.casterOf(spell)).id], { attributes: { ...caster().attributes, strength: 500 } }), wall()], [{ creature: ZIK_LUN, hp: 1 }], [until(foe), cast("war-horn-basic-unique"), until(me), blow(foe), blow("summon-1"), { do: "notes" }]);
    return cases;
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
