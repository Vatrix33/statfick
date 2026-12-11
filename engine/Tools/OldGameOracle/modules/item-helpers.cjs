/* The pure helpers the item rules need (GM3 step 12, GM3-P34): ShopRules' walletValue, walletFromValue, salePrice and
   formatPrice (old-game/scripts/shop-engine.js 7–39) and CombatRules' critChanceFromRating and criticalMultiplier
   (combat-engine.js 21, 52), over their edges: purses of every coin, fractions, negatives, missing coins and nulls; prices
   from 0 past a Platinum, halves and fractions; ratings 0–400 in steps of 0.5, below 0 and large; bonuses across the
   multiplier's two ends. Numbers only (a JSON case holds no NaN): the old functions' Number(x) || 0 reads null as 0. */
module.exports = {
  where: "node",
  sources: ["scripts/shop-engine.js", "scripts/combat-engine.js"],
  cases() {
    const cases = [];
    const coins = [0, 1, 7, 99, 100, 101, 2.75, -3, -0.5, 9999, 10000, 123456, null];
    for (const silver of coins) for (const gold of [0, 5, 1205, -2, 0.9, null]) for (const platinum of [0, 2, 3.5, -1, null])
      cases.push({ helper: "walletValue", wallet: { silver, gold, platinum } });
    cases.push({ helper: "walletValue", wallet: {} }, { helper: "walletValue", wallet: { gold: 3 } }, { helper: "walletValue", wallet: null });
    const prices = [0, 1, 2, 3, 99, 100, 101, 150, 199.99, 200, 999, 1000, 9999, 10000, 10001, 10099, 10100, 12345, 99999, 100000, 1234567, 0.5, 1.5, -1, -100, -0.25, 2.5e9, null];
    for (const value of prices) cases.push({ helper: "walletFromValue", value }, { helper: "salePrice", value }, { helper: "formatPrice", value });
    for (let rating = -10; rating <= 400; rating += 0.5) cases.push({ helper: "critChanceFromRating", rating });
    for (const rating of [-1000, 450, 459.5, 460, 500, 1000, 1e6, 0.1, 0.49, 0.5, 0.51, 1 / 3, null]) cases.push({ helper: "critChanceFromRating", rating });
    for (const critical of [true, false])
      for (const bonus of [0, -100, -26, -25, -24.5, -10, 0.5, 10, 25, 49.9, 50, 50.1, 75, 100, 1000, 1 / 3, null])
        cases.push({ helper: "criticalMultiplier", critical, bonus });
    return cases;
  },
  run(input, old) {
    const shop = old.require("scripts/shop-engine.js");
    const combat = old.require("scripts/combat-engine.js");
    switch (input.helper) {
      case "walletValue": return shop.walletValue(input.wallet);
      case "walletFromValue": return shop.walletFromValue(input.value);
      case "salePrice": return shop.salePrice(input.value);
      case "formatPrice": return shop.formatPrice(input.value);
      case "critChanceFromRating": return combat.critChanceFromRating(input.rating);
      case "criticalMultiplier": return combat.criticalMultiplier(input.critical, input.bonus);
    }
    throw new Error("no helper " + input.helper);
  },
};
