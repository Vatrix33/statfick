/* Resting at an inn, camping, and what the hours do (old-game/scripts/map.js's rest and camp, app.js's advanceWorldTime,
   companions.js's restoreAll; GM6 step A1), as visits (shared/town/visit.cjs): the price by the kind of settlement, ten
   hours and eight; HP and Mana for the hero, an undead hero, companions; the supplies kept by chance, always one draw; the
   5% an hour that time itself gives back; skills back at midnight; shelves emptied when their window ends; the map's two
   buttons. Left to GM4: refusals on a journey or before an encounter, and the route a rest drops. */
const goods = require("../shared/town/goods.cjs");
module.exports = {
  where: "node",
  sources: require("../shared/town/sources.cjs")(["Traveler", "Pilgrim", "Cartographer", "Cleric", "Vampire Lord", "Sharmat"].map(name => "classes/" + name + ".json")),
  cases(old) {
    const kit = goods(old), { visit, shelves } = kit, list = [], TOWN = ["alder-vale", "millhaven"], CASTLE = ["alder-vale", "alderkeep"], COUNTRY = ["alder-vale", null];
    const add = (name, hero, actions, rest = {}) => list.push(visit(name, { hero: { level: 30, ...hero }, place: TOWN, ...rest, actions }));
    const rest = { do: "rest" }, camp = { do: "camp" }, map = { do: "look", at: "map" }, wait = minutes => ({ do: "wait", minutes }), low = { hp: 1, mana: 1 }, SUPPLIES = "consumable-camping-supplies";

    // The price: 25 Silver in a castle city, 15 in a town.
    for (const [name, place, price] of [["a town", TOWN, 15], ["a castle city", CASTLE, 25]]) {
      add("rest in " + name, { ...low, purse: [0, 1], walked: 12.5 }, [map, rest, map, rest], { place });
      add("rest in " + name + ", exactly enough", { ...low, purse: [price] }, [map, rest, map, rest], { place });
      add("rest in " + name + ", a silver short", { ...low, purse: [price - 1] }, [map, rest], { place });
    }
    add("no rest in the country", { ...low, purse: [0, 1] }, [map, rest], { place: COUNTRY });
    add("rest at full strength", { purse: [0, 1] }, [rest]);
    add("rest with nothing left", { hp: 0, mana: 0, purse: [0, 1] }, [rest]);
    // Camping: supplies gone, or kept by chance; anywhere.
    add("camp", { ...low, items: [SUPPLIES, SUPPLIES], walked: 80 }, [map, camp, map, camp, map, camp], { place: COUNTRY });
    add("camp in a town", { ...low, items: [SUPPLIES], purse: [0, 1] }, [map, camp]);
    add("camp with no supplies", { ...low }, [map, camp], { place: COUNTRY });
    add("camp with a favourite's last", { ...low, items: ["consumable-tripwire", SUPPLIES], favourites: [SUPPLIES] }, [camp], { place: COUNTRY });
    for (const [name, classes] of [["a Traveler", { traveler: 2 }], ["a Pilgrim", { pilgrim: 2 }], ["a Cartographer", { cartographer: 4 }], ["a Traveler and Pilgrim", { traveler: 2, pilgrim: 2 }], ["all three", { traveler: 2, pilgrim: 2, cartographer: 4 }], ["a new Traveler", { traveler: 1 }]])
      add("camp as " + name, { ...low, classes, items: [SUPPLIES, SUPPLIES, SUPPLIES] }, Array(8).fill(camp), { place: COUNTRY });
    for (const [name, classes, chance] of [["50", { traveler: 2 }, 0.5], ["25", { pilgrim: 2 }, 0.25], ["95", { traveler: 2, pilgrim: 2, cartographer: 4 }, 0.95], ["0", {}, 0]])
      add("the draw that keeps supplies at " + name + "%", { classes, items: Array(4).fill(SUPPLIES) }, Array(3).fill(camp), { place: COUNTRY, draws: [Math.max(0, chance - 0.001), chance, 0.999] });

    // Who is restored.
    const party = [{ level: 10, ...low }, { race: "undead", level: 60, ...low }, { level: 30, hp: 0, mana: 0 }, { race: "goliath", level: 90 }];
    for (const race of ["human", "undead", "merfolk"]) {
      add("rest: " + race, { race, ...low, purse: [0, 1] }, [rest], { companions: party });
      add("camp: " + race, { race, ...low, items: [SUPPLIES] }, [camp], { companions: party, place: COUNTRY });
      add("the hours: " + race, { race, ...low }, [wait(59), wait(1), wait(60), wait(180), wait(1200)], { companions: party, place: COUNTRY });
    }
    // The hours alone: 5% of the most for each full hour the clock passes, at least 1.
    add("the clock's hours", { ...low }, [wait(29), wait(1), wait(30), wait(29.5), wait(0.5), wait(1), wait(121)], { minutes: 630, place: COUNTRY });
    add("no time", { ...low }, [wait(0), wait(-60)], { place: COUNTRY });
    add("the hours, nearly full", { level: 30, hp: 130, mana: 70 }, [wait(60), wait(60), wait(60)], { place: COUNTRY });
    for (const amount of [1, 5, 400]) add("the hours, Vitality and Mind " + amount, { level: 1, attributes: { ...kit.plain().attributes, vitality: amount, mind: amount }, ...low }, [wait(60), wait(600)], { place: COUNTRY });

    // Midnight: skills used once a day come back, one of seven days doesn't, a charge stays.
    const skills = { classes: { cleric: 5, "vampire-lord": 3, sharmat: 3 }, used: { "cleric:combat-prayer": { active: true, lastUsedDay: "world-day-1" }, "vampire-lord:blood-frenzy": { active: true, lastUsedDay: "world-day-1" }, "sharmat:lucid-change": { active: false, lastUsedDay: "", charges: 2 } } };
    const cleric = [{ level: 40, classes: { cleric: 5 }, used: { "cleric:combat-prayer": { active: false, lastUsedDay: "world-day-1" } } }];
    add("rest until before midnight", { ...skills, purse: [0, 1] }, [rest], { minutes: 839, companions: cleric });
    add("rest until midnight", { ...skills, purse: [0, 1] }, [rest], { minutes: 840, companions: cleric });
    add("camp over midnight", { ...skills, items: [SUPPLIES] }, [camp], { minutes: 1000, companions: cleric });
    add("eight days", { ...skills }, Array(8).fill(wait(1440)), { place: COUNTRY });
    // The shelves: every window's end empties them, a rest always passes one.
    add("a rest and the shelves", { purse: [0, 5] }, [{ do: "open", shop: "general" }, { do: "close" }, rest, { do: "open", shop: "general" }], { stock: shelves("rest"), minutes: 0 });
    add("a camp and the shelves", { items: [SUPPLIES] }, [camp, { do: "open", shop: "apothecary" }], { stock: shelves("rest"), minutes: 359 });
    add("a rest in the save", { ...low, purse: [0, 1] }, [rest, { do: "load" }, map]);

    for (let at = 1; at <= 40; at++) {
      const name = "random-" + at, { int, pick, chance, fighter } = kit.generator("rest", name), settled = chance(0.6), spot = settled ? pick(kit.SETTLEMENTS.filter(entry => entry.id !== "nocturne-keep")) : null;
      const person = () => { const { race, level, attributes, equipment } = fighter(); return { race, level, attributes, equipment, items: [...new Set(Object.values(equipment))], hp: int(0, 60), mana: int(0, 30) }; };
      const hero = person(), actions = Array.from({ length: int(2, 5) }, () => chance(0.4) ? wait(int(1, 900)) : settled && chance(0.6) ? rest : camp);
      add(name, { ...hero, items: [...hero.items, ...Array(int(0, 3)).fill(SUPPLIES)], purse: [int(0, 60)], walked: int(0, 900), classes: pick([{}, {}, { traveler: 2 }, { pilgrim: 2 }]) }, actions,
        { place: spot ? [spot.region, spot.id] : COUNTRY, minutes: int(0, 5000), companions: Array.from({ length: int(0, 3) }, person) });
    }
    return list;
  },
  run: input => require("../shared/town/visit.cjs").play(input),
};
