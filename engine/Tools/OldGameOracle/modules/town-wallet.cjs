/* The money and the shelves' odds of the old shops (old-game/scripts/shop-engine.js, a pure module; GM6 step A1): a purse's
   worth, a worth's coins, paying (what is left, or null), half the price, a price in words, the level band, the weights of
   a rarity and of a spell's tier, the refresh window; and itemStock, spellStock over lists of a few entries a rarity or
   tier, with the draws they took: two for each entry taken (which rarity, which of its entries). item-helpers has the first,
   second, fourth and fifth over more shapes of number (GM3 step 12). */
const { mulberry32 } = require("../shared/sheet-cases.cjs");
const { seedOf } = require("../shared/forge-cases.cjs");
module.exports = {
  where: "node",
  sources: ["scripts/shop-engine.js"],
  cases() {
    const list = [];
    const add = (rule, ...args) => list.push({ rule, args });
    const purse = (silver, gold = 0, platinum = 0) => ({ silver, gold, platinum });
    for (const coins of [purse(0), purse(99), purse(100), purse(0, 1), purse(250, 3), purse(0, 0, 1), purse(99, 99, 1), purse(12345, 678, 90), purse(-5, 2), purse(2.9, 1.9)]) add("walletValue", coins);
    for (const worth of [0, 1, 99, 100, 101, 9999, 10000, 10001, 10100, 19999, 123456, 50000, -3, 7.8]) { add("walletFromValue", worth); add("formatPrice", worth); }
    for (const price of [0, 1, 2, 3, 80, 249, 450, 451, 16000, 72000, -8, 5.5]) add("salePrice", price);
    // Paying: nothing, all of it, a coin too few, a coin that must be changed, a price no whole number.
    for (const [coins, price] of [[purse(0), 0], [purse(0), 1], [purse(25), 25], [purse(24), 25], [purse(0, 1), 25], [purse(0, 0, 1), 1], [purse(0, 0, 5), 50000], [purse(99, 99, 4), 50000],
      [purse(50, 1, 1), 10151], [purse(50, 1, 1), 10150], [purse(500), 80], [purse(500), 79.9], [purse(500), -20], [purse(30, 2, 1), 131]]) add("spend", coins, price);
    for (let at = 0; at < 60; at++) {
      const random = mulberry32(seedOf("spend", at)), below = end => Math.floor(random() * end);
      add("spend", purse(below(151), below(121), below(7)), below(45001));
    }
    for (let level = 0; level <= 102; level++) add("levelBand", level);
    add("levelBand", 15.9); add("levelBand", 200); add("levelBand", null);
    const rarities = ["common", "uncommon", "rare", "epic", "legendary", "masterwork", "exotic"], levels = [1, 15, 16, 30, 31, 60, 61, 90, 91, 100, 200];
    for (const level of levels) {
      for (const rarity of [...rarities, "Rare", "none"]) add("rarityWeight", rarity, level);
      for (let tier = 0; tier <= 11; tier++) add("tierWeight", tier, level);
    }
    for (const minutes of [0, 1, 359, 359.99, 360, 361, 719, 720, 1439, 1440, 525600, -5]) add("refreshWindow", minutes);
    // Taking from lists: entries named by group and number, short draws.
    const goods = (key, groups) => Object.entries(groups).flatMap(([group, count]) => Array.from({ length: count }, (_, at) => ({ id: group + "-" + (at + 1), [key]: key === "tier" ? Number(group) : group })));
    const take = (rule, entries, count, level, draws) => list.push({ rule, entries, count, level, ...(Array.isArray(draws) ? { draws } : { seed: draws }) });
    const nine = goods("rarity", { common: 4, uncommon: 2, rare: 1, epic: 1, legendary: 1 }), tiers = goods("tier", { 1: 3, 2: 3, 3: 3, 5: 2, 9: 1, 10: 2 });
    for (const level of levels) for (const count of [1, 5, 9, 12]) { take("itemStock", nine, count, level, level * 100 + count); take("spellStock", tiers, count, level, level * 100 + count + 50); }
    for (const draws of [[0, 0], [0.999, 0.999], [0, 0.999], [0.999, 0]]) for (const level of [1, 95]) take("itemStock", nine, 3, level, [...draws, ...draws, ...draws]);
    take("itemStock", [], 3, 10, 1); take("itemStock", nine, 0, 10, 1); take("itemStock", goods("rarity", { masterwork: 2, common: 1 }), 3, 40, 2);
    return list;
  },
  run(input, old) {
    const rules = old.require("scripts/shop-engine.js");
    if (input.args) return rules[input.rule](...input.args);
    const next = input.draws ? input.draws.values() : null, random = mulberry32(input.seed || 1), drawn = [];
    const draw = () => { const value = next ? next.next().value : Math.floor(random() * 1000) / 1000; drawn.push(value); return value; };
    return { taken: rules[input.rule](input.entries, input.count, input.level, draw).map(entry => entry.id), draws: drawn };
  },
};
