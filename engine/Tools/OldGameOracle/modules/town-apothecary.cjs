/* What the Apothecary has (old-game/scripts/apothecary.js's standingPotions, generate and validStock over
   alchemy-engine.js's ingredientStock and recipeOffers; GM6 step A1): the Health and Mana Potions always there, by level; a
   region's own ingredients, in the order the draws pick from, and the shorter list the old game knows before its first
   battle has loaded the enemies; every settlement's shelves at three levels, with the draws they took (the potions two each,
   then their counts, the rarer ingredients one each, then their counts, the recipes two each); heroes who know none, most and
   all of the recipes; and which saved shelves are kept. The common ingredients are always all there. */
const goods = require("../shared/town/goods.cjs");
const sources = require("../shared/town/sources.cjs");
module.exports = {
  where: "node",
  sources: sources([...sources.enemies, "classes/Vampire.json"]),
  cases(old) {
    const kit = goods(old), { SETTLEMENTS, seedOf, recipes } = kit, list = [];
    for (const level of [1, 15, 16, 30, 31, 60, 61, 90, 91, 100, 200]) list.push({ always: level });
    for (const region of [...new Set(SETTLEMENTS.map(place => place.region)), "ancient-battlefield", "stoneveil-summit", "uncharted-delta"]) list.push({ region }, { region, beforeAnyBattle: true });
    const fill = (name, place, level, rest = {}) => list.push({ name, seed: seedOf("apothecary", name), place: [place.region, place.id], level, ...rest });
    SETTLEMENTS.forEach((place, at) => {
      for (const [round, level] of [1 + at * 4 % 15, 16 + at * 11 % 45, 61 + at * 7 % 40].entries()) fill(place.id + "-" + (round + 1), place, level);
    });
    const [castle, town] = [SETTLEMENTS.find(place => place.castle), SETTLEMENTS.find(place => !place.castle)], ids = recipes.map(recipe => recipe.id);
    for (const level of [1, 15, 16, 30, 31, 60, 61, 90, 91, 100, 200]) { fill("castle-at-" + level, castle, level); fill("town-at-" + level, town, level); }
    for (const left of [0, 1, 2, 3, 4]) fill("recipes-left-" + left, town, 40, { recipes: ids.slice(0, ids.length - left) });
    fill("no-legendary-left", castle, 95, { recipes: ids.filter(id => kit.consumables.find(item => item.id === id).rarity === "legendary") });
    // Saved shelves, looked at again.
    const keep = (name, change = {}, rest = {}) => {
      const { potions, ingredients, recipes } = kit.shelves("kept-apothecary", { level: 20 }), stock = { potions, ingredients, recipes };
      for (const [shelf, edit] of Object.entries(change)) stock[shelf] = edit(stock[shelf]);
      list.push({ kept: name, seed: seedOf("kept-apothecary", name), place: [town.region, town.id], level: 20, ...rest, stock });
    };
    const count = (index, amount) => shelf => shelf.map((entry, at) => at === index ? [entry[0], amount] : entry), swap = (index, id) => shelf => shelf.map((entry, at) => at === index ? [id, 1] : entry);
    keep("as it was"); keep("sold out", { potions: count(0, 0), ingredients: count(0, 0) }); keep("thirty levels later", {}, { level: 50 });
    keep("a minute before the window ends", {}, { later: 119 }); keep("as the window ends", {}, { later: 120 });
    keep("a hundred of one potion", { potions: count(0, 100) }); keep("half an ingredient", { ingredients: count(0, 0.5) }); keep("less than none", { potions: count(0, -1) });
    keep("one potion left on the shelf", { potions: shelf => shelf.slice(0, 1) }); keep("no potions", { potions: () => [] }); keep("no ingredients", { ingredients: () => [] }); keep("no recipes", { recipes: () => [] });
    keep("a Health Potion among them", { potions: swap(0, "consumable-potion-of-health") }); keep("a trap among them", { potions: swap(0, "consumable-tripwire") });
    keep("a potion among the ingredients", { ingredients: swap(0, "consumable-antidote") }); keep("a recipe nobody knows", { recipes: () => ["consumable-tripwire"] });
    keep("every recipe learned since", {}, { recipes: ids });
    return list;
  },
  async run(input) {
    const town = require("../shared/town/visit.cjs");
    await town.ready();
    if (input.always) { town.begin({ hero: { level: input.always }, place: ["alder-vale", "millhaven"] }); return town.json("Apothecary.standingPotions().map(item => item.id)"); }
    if (input.region) {
      const region = JSON.stringify(input.region), ingredients = `JSON.stringify(Alchemy.regionIngredients(${region}))`;
      return JSON.parse(input.beforeAnyBattle ? town.inside("combat", `(() => { const all = enemyDefinitions; enemyDefinitions = []; try { return ${ingredients}; } finally { enemyDefinitions = all; } })()`) : town.run(ingredients));
    }
    town.begin({ hero: { level: input.level, recipes: input.recipes, classes: input.place[1] === "nocturne-keep" ? { vampire: 1 } : {} }, place: input.place, seed: input.seed, ...(input.stock ? { stock: input.stock } : {}) });
    if (input.later) town.run(`advanceWorldTime(${input.later})`);
    town.run("Apothecary.open()");
    const draws = town.traced(), { potions, ingredients, recipes } = town.json(town.STATE + ".stock");
    return input.stock ? { kept: draws.length === 0 } : { potions, ingredients, recipes, draws };
  },
};
