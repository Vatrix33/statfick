/* The old skills (combat.js's useSkill, skillReady and what runs of them; GM5 step A8), with the draws each took: every skill that a
   battle without spells can show, used by a hero and then by an enemy of its class, tried again each turn, blows after it;
   duels, guards, taunts and marks among several; foretellings right and wrong; and whole fights in which everybody uses
   whatever skill it has. The first case isn't a scene: the beasts a skill can call, as the old game arms them. */
const fighters = require("../shared/battle/fighters.cjs");
const classes = require("../shared/battle/classes.cjs");
const path = require("node:path");
module.exports = {
  where: "node",
  sources: require("../shared/battle/sources.cjs")(classes.files(path.join(__dirname, "../../../../old-game"))),
  cases(old) {
    const kit = fighters(old), { scene, plain, weapon } = kit, all = classes(old, kit), list = [{ name: "beasts", class: "beast" }];
    const end = { do: "end" }, look = ids => ids.map(target => ({ do: "values", target }));
    const sturdy = { vitality: 450, mind: 200 }, rich = { purse: { silver: 0, gold: 60, platinum: 0 } };
    const sword = { primaryHand: weapon("longsword", 30) };
    for (const one of all.catalogue) for (const skill of one.skills.filter(all.inBattle)) {
      // One who strengthens those it called has a Standard, or for its animals a beast from the start: the old game failed on a
      // Standard, which is of no race, where it asked for one.
      const needsSummon = skill.kinds.some(kind => /^(restore-summons|buff-summons)/.test(kind)), beasts = one.id === "wildwarden";
      const own = all.classed(one.id, beasts ? { beastmaster: 10 } : needsSummon ? { flagbearer: 10 } : {}), prey = all.prey(one), items = skill.requiredItemId ? [skill.requiredItemId] : [];
      const race = skill.requiredTargetRaceIds?.[0] || prey.race;
      const use = { do: "skill", key: skill.key, ...(skill.target === "ally" ? { friend: 0 } : { pick: 0 }), ...(skill.kinds.includes("predict-action") ? { option: "attack" } : {}) };
      const first = needsSummon && !beasts ? [{ do: "skill", key: "flagbearer:raise-standard" }] : [];
      const rounds = (count, ids) => [...first, use, ...look(ids), { do: "attack", pick: 0 }, { do: "attack", pick: 1 }, end,
        ...Array.from({ length: count }, (_, at) => [use, { do: "attack", pick: at % 2 }, { do: "attack", pick: 0 }, end]).flat()];
      const user = { attributes: { ...sturdy, speed: 60 }, equipment: all.gear(one), items, bloodSupplies: 3, hp: 700, mana: 150, ...rich, ...own };
      list.push(scene("hero-" + skill.key, { party: [plain(user), plain({ attributes: { ...sturdy, speed: 38 }, hp: 300, mana: 40 })],
        enemies: [plain({ attributes: sturdy, equipment: sword, ...prey, race }), plain({ attributes: { ...sturdy, speed: 39 }, race })],
        actions: rounds(13, ["player", "ally-1", "enemy-1"]) }));
      list.push(scene("enemy-" + skill.key, { party: [plain({ attributes: sturdy, equipment: sword, ...prey, race }), plain({ attributes: { ...sturdy, speed: 38 }, race })],
        enemies: [plain(user), plain({ attributes: { ...sturdy, speed: 39 }, hp: 300 })],
        actions: rounds(8, ["enemy-1", "player"]) }));
    }
    // Several who stand between, taunt, duel and mark at once, each with its own.
    const three = (name, party, enemies, actions) => list.push(scene(name, { actions,
      party: party.map((own, at) => plain({ attributes: { ...sturdy, speed: 60 - at }, bloodSupplies: 2, ...own })),
      enemies: enemies.map((own, at) => plain({ attributes: { ...sturdy, speed: 50 - at }, ...own })) }));
    const skill = (key, rest = { pick: 0 }) => ({ do: "skill", key, ...rest }), blow = pick => ({ do: "attack", pick });
    const rounds = (count, more = []) => Array.from({ length: count }, (_, at) => [...more, blow(at % 3), blow((at + 1) % 3), end]).flat();
    three("guards", [{}, all.classed("bulwark"), all.classed("guardian")], [{}, {}, {}],
      [end, skill("bulwark:interpose", { friend: 0 }), end, skill("guardian:aegis-bond", { friend: 0 }), end, ...rounds(16)]);
    three("two-taunts", [{}, all.classed("heavy-knight"), all.classed("heavy-knight")], [{}, {}, {}], rounds(18, [skill("heavy-knight:taunt")]));
    three("duel-among-many", [all.classed("gladiator"), {}, {}], [{}, all.classed("champion"), {}],
      [skill("gladiator:duel", { pick: 1 }), blow(0), blow(1), end, ...rounds(15, [skill("champion:champions-challenge", { pick: 1 })])]);
    three("two-marks", [all.classed("strategist", { general: 1 }), all.classed("hunter", { "blood-hunter": 5 }), all.classed("bounty-broker")], [{ hp: 200 }, {}, {}],
      [skill("strategist:focus-fire"), blow(0), end, skill("hunter:hunters-mark"), blow(0), end, skill("bounty-broker:bounty-mark", { pick: 1 }), blow(0), end,
        ...rounds(16, [skill("hunter:hunters-mark", { pick: 1 })])]);
    three("improved-smite", [all.classed("paladin", { "death-paladin": 10 }), {}], [{ classes: { monster: 1 }, race: "demon" }, {}], rounds(8, [skill("paladin:divine-smite")]));
    for (const option of ["attack", "defend", "skill", "item", "nothing"]) three("foretell-" + option, [all.classed("diviner")], [all.classed("heavy-knight")],
      [skill("diviner:foretell", { pick: 0, option }), end, option === "defend" ? { do: "guard" } : skill("heavy-knight:taunt"), { do: "values", target: "player" }, blow(0), end, ...rounds(3)]);
    three("behind-a-standard", [all.classed("summoner", { flagbearer: 10 }), {}], [{}, {}], [skill("flagbearer:raise-standard"), end, ...rounds(12)]);
    three("a-master-of-the-dead", [all.classed("lich", { "soul-shepherd": 10 }), {}], [{ attributes: { ...sturdy, strength: 150 } }, {}], rounds(10, [skill("soul-shepherd:spirit-shelter")]));
    three("nothing-left", [{ ...all.classed("psykic"), mana: 10 }, { ...all.classed("salesman") }, { ...all.classed("vampire-lord"), bloodSupplies: 0 }], [{}],
      [skill("psykic:telekinetic-burst"), skill("psykic:mindstorm"), skill("nobody:nothing"), end, skill("salesman:paid-advantage"), end, skill("vampire-lord:blood-frenzy"), end]);
    three("rage-forbids", [{ ...all.classed("barbarian"), items: ["consumable-potion-of-health"] }], [{}],
      [skill("barbarian:rage"), { do: "guard" }, { do: "evade" }, { do: "meditate" }, { do: "item", key: "consumable-potion-of-health", target: "player" }, skill("barbarian:rage"), blow(0), end, ...rounds(12, [{ do: "guard" }])]);
    // Fights in which everybody does what it can.
    const able = all.catalogue.filter(one => one.skills.length && one.skills.every(all.inBattle) && !["necromancer", "lich", "wildwarden"].includes(one.id));
    for (let index = 1; index <= 60; index++) {
      const name = "fight-" + index, make = kit.generator("skills", name), level = make.int(30, 60);
      const fighter = () => {
        const { equipment, ...rest } = make.fighter({ level, artifact: 0 });
        rest.attributes.vitality = rest.attributes.vitality * 2 + 60;
        const chosen = Object.fromEntries(Array.from({ length: make.int(1, 3) }, () => make.pick(able)).map(one => [one.id, one.maxLevel]));
        return { ...rest, equipment: make.chance(0.5) ? {} : equipment, classes: chosen, bloodSupplies: 1, ...rich };
      };
      const side = count => Array.from({ length: count }, fighter), party = side(make.int(1, 3)), enemies = side(make.int(1, 3));
      list.push(scene(name, { party, enemies, actions: Array.from({ length: 36 }, (_, at) => at % 3 === 2 ? end : at % 3 === 0 ? { do: "skill", any: make.int(0, 11), pick: make.int(0, 2), friend: 0 } : { do: "attack", pick: make.int(0, 2) }) }));
    }
    return list;
  },
  run: input => input.class ? require("../shared/battle/scene.cjs").creatures(input.class) : require("../shared/battle/scene.cjs").play(input),
};
