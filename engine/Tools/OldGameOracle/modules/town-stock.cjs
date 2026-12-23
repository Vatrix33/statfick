/* What the Blacksmith, the Tailor and the General Store have (old-game/scripts/shop.js's generateStock and validStock;
   GM6 step A1), with the draws it took: every settlement at three levels, a castle city and a town at every level band's
   ends, forges that repeat a piece and are asked again. All of a settlement's shelves are filled at once, so a castle
   city's have its Magic Tower's staffs, wands and spells among them (GM7's), and the counts of the General Store's goods are
   drawn last. Which saved shelves are kept, and which are filled anew. And the spells a Magic Tower's are drawn from, each
   with its tier, in the order the draws pick by. */
const goods = require("../shared/town/goods.cjs");
module.exports = {
  where: "node",
  sources: require("../shared/town/sources.cjs")(["classes/Vampire.json"]),
  cases(old) {
    const kit = goods(old), { SETTLEMENTS, visit, seedOf } = kit, list = [];
    const fill = (name, place, level, rest = {}) => list.push({ name, seed: seedOf("stock", name), place: [place.region, place.id], level, ...rest });
    SETTLEMENTS.forEach((place, at) => {
      for (const [round, level] of [1 + at * 3 % 15, 16 + at * 7 % 45, 61 + at * 5 % 40].entries()) fill(place.id + "-" + (round + 1), place, level);
    });
    const [castle, town] = [SETTLEMENTS.find(place => place.castle), SETTLEMENTS.find(place => !place.castle)];
    for (const level of [1, 15, 16, 30, 31, 60, 61, 90, 91, 100, 101, 200]) { fill("castle-at-" + level, castle, level); fill("town-at-" + level, town, level); }
    // The n-th forged piece gets the draws of the one before it again: the same piece, so it is thrown away and one more is made.
    fill("town-repeats", town, 25, { again: [1, 2, 6, 10] });
    fill("castle-repeats", castle, 45, { again: [3, 7, 8, 14, 20] });
    // Saved shelves, looked at again.
    const keep = (name, change = {}, rest = {}) => {
      const castle = Boolean(rest.castle), stock = kit.shelves("kept-" + (castle ? "castle" : "town"), { castle, level: 20 });
      for (const [shelf, edit] of Object.entries(change)) stock[shelf] = edit(stock[shelf]);
      const place = castle ? ["alder-vale", "alderkeep"] : ["alder-vale", "millhaven"];
      list.push({ kept: name, seed: seedOf("kept", name), place, level: rest.level || 20, ...(rest.later ? { later: rest.later } : {}), stock });
    };
    const count = (index, amount) => shelf => shelf.map((entry, at) => at === index ? [entry[0], amount] : entry);
    const swap = (index, id) => shelf => shelf.map((entry, at) => at === index ? [id, 1] : entry);
    const plate = kit.armour("full-plate", 20), robe = kit.armour("robe", 20), staff = kit.weapon("staff", 20), mary = kit.masterwork("bloody-mary", 20), sword = kit.weapon("longsword", 20);
    keep("as it was"); keep("a castle city's as it was", {}, { castle: true });
    keep("sold out", { blacksmith: count(0, 0), general: count(0, 0) });
    keep("twenty levels later", {}, { level: 40 }); keep("a castle city's twenty levels later", {}, { castle: true, level: 40 });
    keep("a minute before the window ends", {}, { later: 119 }); keep("as the window ends", {}, { later: 120 });
    keep("two of one weapon", { blacksmith: count(0, 2) }); keep("more goods than a town has", { general: count(0, 5) }); keep("as many goods as a town has", { general: count(0, 4) });
    keep("as many goods as a castle city has", { general: count(0, 6) }, { castle: true }); keep("more goods than a castle city has", { general: count(0, 7) }, { castle: true });
    keep("half an item", { general: count(0, 1.5) }); keep("less than none", { general: count(0, -1) });
    keep("a piece short", { blacksmith: shelf => shelf.slice(1) }); keep("the same piece twice", { blacksmith: shelf => [shelf[0], shelf[0], ...shelf.slice(2)] });
    keep("armour in a weapon's place", { blacksmith: swap(0, plate) }); keep("a robe at the Blacksmith's", { blacksmith: swap(5, robe) }); keep("a staff at the Blacksmith's", { blacksmith: swap(0, staff) });
    keep("another region's offer", { blacksmith: swap(5, mary) }); keep("a sword at the Tailor's", { tailor: swap(0, sword) }); keep("no Tailor's shelf", { tailor: () => null });
    keep("a potion at the General Store", { general: swap(0, "consumable-antidote") }); keep("an item nobody knows", { general: swap(0, "consumable-nothing") });
    keep("no spells", { spells: () => [] }, { castle: true });
    list.push({ list: "spells" });
    return list;
  },
  async run(input) {
    const town = require("../shared/town/visit.cjs");
    await town.ready();
    if (input.list) return town.json("spells.filter(spell => spell.shopAvailable !== false && Number.isFinite(spell.priceSilver)).map(spell => [spell.id, spell.tier])");
    const vampire = input.place[1] === "nocturne-keep" ? { vampire: 1 } : {};
    const stock = input.stock && Object.fromEntries(Object.entries(input.stock).filter(([, shelf]) => shelf));
    town.begin({ hero: { level: input.level, classes: vampire }, place: input.place, seed: input.seed, ...(stock ? { stock } : {}) });
    if (stock && !input.stock.tailor) town.run(`delete shopState.locations[${JSON.stringify(input.place[1])}].tailor`);
    if (input.later) town.run(`advanceWorldTime(${input.later})`);
    let forged = 0;
    town.beforeEach((name, trace) => {
      if (["weapon", "armour", "clothing", "caster"].includes(name) && input.again?.includes(forged++)) town.next(...trace.at(-1)[1]);
    });
    town.run(`Shop.stockFor(WorldRules.settlementAt(worldState.position))`);
    town.beforeEach(null);
    const draws = town.traced();
    if (stock) return { kept: draws.length === 0 };
    const { blacksmith, tailor, general, tower, spells } = town.json(town.STATE + ".stock");
    const ids = shelf => shelf.map(([id]) => id);
    return { blacksmith: ids(blacksmith), tailor: ids(tailor), general, ...(tower.length ? { tower: ids(tower), spells } : {}), draws };
  },
};
