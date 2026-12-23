/* The consumables outside battle (old-game/scripts/app.js's usePotionOutsideBattle; GM6 step A1), as visits
   (shared/town/visit.cjs) without a shop: every one of the 71 used by a hurt hero, a healthy one, an undead, a companion and
   an undead companion, with what it gave back or why not; then the edges: the last few points, a copy too many, a favourite's
   last copy, nobody by that name, an item not in the pack. In battle they are battle-items'. No draw is taken. */
const goods = require("../shared/town/goods.cjs");
module.exports = {
  where: "node",
  sources: require("../shared/town/sources.cjs")(["classes/Quartermaster.json"]),
  cases(old) {
    const kit = goods(old), { visit, consumables, races } = kit, list = [], add = (name, hero, actions, companions) => list.push(visit(name, { hero, place: ["alder-vale", "millhaven"], ...(companions ? { companions } : {}), actions }));
    const use = (id, on) => ({ do: "use", id, ...(on ? { on } : {}) });
    // Everybody has the same: 1 HP and 1 Mana left of what an attribute each of 40 gives.
    const hurt = { hp: 1, mana: 1 }, people = { "a hurt human": { race: "human", level: 30, ...hurt }, "a healthy human": { race: "human", level: 30 }, "an undead": { race: "undead", level: 30, ...hurt } };
    for (const item of consumables) {
      for (const [who, hero] of Object.entries(people)) add(item.id + ", " + who, { ...hero, items: [item.id, item.id] }, [use(item.id)]);
      add(item.id + ", companions", { level: 30, items: [item.id, item.id, item.id] }, [use(item.id, "companion-1"), use(item.id, "companion-2"), use(item.id, "companion-3")],
        [{ level: 60, ...hurt }, { race: "undead", level: 60, ...hurt }, { race: "elf", level: 60 }]);
    }
    const HEALTH = "consumable-potion-of-lesser-health", MANA = "consumable-potion-of-lesser-mana", outside = consumables.filter(item => item.outsideBattle).map(item => item.id);
    for (const missing of [1, 2, 50, 51]) add("short of " + missing, { level: 30, items: [HEALTH, MANA], hp: 138 - missing, mana: 77 - missing }, [use(HEALTH), use(MANA)]);
    add("one after another", { level: 80, items: [HEALTH, HEALTH, HEALTH, HEALTH, MANA], ...hurt }, [use(HEALTH), use(HEALTH), use(HEALTH), use(HEALTH), use(HEALTH), use(MANA), use(HEALTH)]);
    add("a favourite's last copy", { level: 30, items: [HEALTH, HEALTH], favourites: [HEALTH], ...hurt }, [use(HEALTH), { do: "wait", minutes: 60 }, use(HEALTH)]);
    add("nobody there", { level: 30, items: [HEALTH], ...hurt }, [use(HEALTH, "companion-1"), use(HEALTH, "nobody")]);
    add("not in the pack", { level: 30, items: [MANA], ...hurt }, [use(HEALTH), use("consumable-nothing"), use(kit.weapon("longsword", 20)), use("ingredient-meadowmint")]);
    add("the hero's pack, a companion's thirst", { level: 30, items: [] }, [use(HEALTH, "companion-1")], [{ level: 30, items: [HEALTH], ...hurt }]);
    // Every potion that works outside battle on a hero hurt again each time: by race, at the ends of the levels, with more HP and Mana to fill.
    const HEARTSTONE = "artifact-hearthstone-charm-artifact", CROWN = "artifact-crown-of-the-archmagus-artifact";
    const each = (name, hero) => add(name, { level: 40, ...hero, ...hurt, items: [...outside, ...(hero.items || [])] }, outside.flatMap(id => [use(id), { do: "hurt", ...hurt }]));
    for (const race of races) each("race: " + race.id, { race: race.id });
    for (const level of [1, 50, 100]) each("level " + level, { level });
    for (const amount of [10, 150, 400, 1000]) each("Vitality and Mind " + amount, { attributes: { ...kit.plain().attributes, vitality: amount, mind: amount } });
    each("with more HP and Mana from artifacts", { items: [HEARTSTONE, CROWN], equipment: { artifact1: HEARTSTONE, artifact2: CROWN } });
    each("a Quartermaster of level 2", { classes: { quartermaster: 2 } });
    return list;
  },
  run: input => require("../shared/town/visit.cjs").play(input),
};
