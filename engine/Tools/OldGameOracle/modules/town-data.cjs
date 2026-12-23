/* The towns' data as the old game has it after its own loading (GM6 step A1): each of the 71 consumables and 56 ingredients
   as an item, its effects in the old words (apothecary.js's describeEffects) and its details' texts (app.js's
   itemDetailMarkup), an ingredient's also as an Alchemist reads them (Ingredient Lore, two recipes known); each of the 62
   recipes with its ingredients and what the Apothecary asks for it; the settlements and their kinds; the Apothecary's
   numbers; and the lists stock is drawn from, in the order the draws pick by. */
const goods = require("../shared/town/goods.cjs");
const sources = require("../shared/town/sources.cjs");
module.exports = {
  where: "node",
  sources: sources(["classes/Alchemist.json"]),
  cases(old) {
    const kit = goods(old);
    return [
      ...kit.consumables.map(item => ({ item: item.id })), ...kit.ingredients.map(item => ({ item: item.id })),
      ...kit.ingredients.map(item => ({ item: item.id, alchemist: [kit.recipes[2].id, kit.recipes[30].id] })),
      ...kit.recipes.map(recipe => ({ recipe: recipe.id })),
      ...["settlements", "numbers", "starting recipes", "General Store", "Apothecary's potions", "Apothecary's ingredients", "always at the Apothecary's"].map(list => ({ list })),
    ];
  },
  async run(input) {
    const town = require("../shared/town/visit.cjs"), { json, texts, run } = town, quote = JSON.stringify;
    await town.ready();
    const classes = input.alchemist ? { alchemist: 5 } : {}, recipes = input.alchemist || [];
    town.begin({ hero: { level: 100, classes, recipes }, place: ["alder-vale", "millhaven"] });
    if (input.item) {
      const item = `getItem(${quote(input.item)})`, details = texts(run(`itemDetailMarkup(${item})`));
      return input.alchemist ? { details } : { ...json(item), ...(json(item).effects ? { inWords: run(`Alchemy.describeEffects(${item}.effects)`) } : {}), details };
    }
    const rules = town.context.AlchemyRules, plain = value => JSON.parse(quote(value)), ids = items => Array.from(items, item => item.id);
    if (input.recipe) {
      const { name, rarity, priceSilver } = json(`getItem(${quote(input.recipe)})`);
      return { ...plain(rules.recipeFor(input.recipe)), name, rarity, price: rules.recipePrice(priceSilver) };
    }
    return {
      settlements: () => json("Object.values(WorldRules.regions).flatMap(region => WorldRules.settlementsForRegion(region.id).map(({ id, name, kind, requiresClass }) => ({ region: region.id, id, name, kind, requiresClass })))"),
      numbers: () => plain(rules.APOTHECARY),
      "starting recipes": () => json("AlchemyData.STARTING_RECIPES"),
      "General Store": () => ids(run('items.filter(item => Shop.purchasableItem(item, WorldRules.settlementAt(worldState.position)) && item.category !== "weapon" && item.category !== "armor")')),
      "Apothecary's potions": () => ids(town.inside("apothecary", "alchemyPool()")),
      "Apothecary's ingredients": () => ids(rules.ingredientStock({ castle: false, regional: [], random: () => 0 })),
      "always at the Apothecary's": () => ids(run("Apothecary.standingPotions()")),
    }[input.list]();
  },
};
