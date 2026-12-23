/* The Apothecary's counter and cauldron (old-game/scripts/apothecary.js, alchemy-engine.js; GM6 step A1): which of all the
   threes of the 56 ingredients make something (and that no two do), in whatever order they lie in the boxes; and visits
   (shared/town/visit.cjs): potions and ingredients bought and sold, recipes learned, the boxes filled, emptied and brewed, a
   potion waiting on the cauldron, every recipe brewed once, how each menu reads; then visits at random. There is no brewing
   of several at once: a finished potion must be taken off first. */
const goods = require("../shared/town/goods.cjs");
module.exports = {
  where: "node",
  sources: require("../shared/town/sources.cjs")(["classes/Salesman.json"]),
  cases(old) {
    const kit = goods(old), { visit, shelves, ingredients, recipes, consumables, SETTLEMENTS } = kit, list = [{ every: 2 }, { every: 3 }];
    for (const recipe of recipes) list.push({ orders: recipe.ingredients });
    const add = (name, hero, actions, rest = {}) => list.push(visit(name, { hero: { level: 20, ...hero }, place: ["alder-vale", "millhaven"], stock: shelves("brewing"), ...rest, actions }));
    const open = { do: "open", shop: "apothecary" }, look = { do: "look" }, brew = { do: "brew" }, collect = { do: "collect" }, clear = { do: "clear" }, close = { do: "close" }, load = { do: "load" };
    const menu = to => ({ do: "menu", to }), put = (...ids) => ids.map(id => ({ do: "put", id })), take = box => ({ do: "take", box }), choose = id => ({ do: "choose-recipe", id }), buy = id => ({ do: "buy", id }), sell = id => ({ do: "sell", id }), all = id => ({ do: "sell-all", id }), learn = id => ({ do: "buy-recipe", id });
    const kettle = [open, menu("brewing")], recipe = id => recipes.find(entry => entry.id === id);
    const HEALTH = "consumable-potion-of-lesser-health", MANA = "consumable-potion-of-lesser-mana", VIGOR = "consumable-draught-of-vigor", rich = [0, 0, 20];
    const [one, two, three] = recipe(HEALTH).ingredients, vigor = recipe(VIGOR).ingredients, unknown = recipes[20], none = ["ingredient-saltcrust", "ingredient-wolf-fang", "ingredient-bear-fat"];
    const double = recipes.find(entry => new Set(entry.ingredients).size < 3);

    // The boxes.
    add("a potion brewed", { items: [one, two, three] }, [...kettle, look, ...put(one), look, ...put(two, three), look, brew, look, collect, look]);
    add("in another order", { items: [three, one, two, one] }, [...kettle, ...put(three, one, two), brew, collect]);
    add("three that make nothing", { items: none }, [...kettle, ...put(...none), look, brew]);
    add("a recipe not known", { items: vigor }, [...kettle, ...put(...vigor), look, brew, choose(VIGOR)]);
    add("the same once it is known", { items: vigor, recipes: [VIGOR] }, [...kettle, ...put(...vigor), brew, collect]);
    add("two boxes filled", { items: [one, two, three] }, [...kettle, ...put(one, two), brew]);
    add("one herb for two boxes", { items: [one, two] }, [...kettle, ...put(one, one, two), look]);
    add("a fourth ingredient", { items: [one, two, three, three] }, [...kettle, ...put(one, two, three, three)]);
    add("what isn't an ingredient or isn't carried", { items: [HEALTH] }, [...kettle, ...put(HEALTH, one)]);
    add("taken out and put back", { items: [one, two, three, none[0]] }, [...kettle, ...put(one, none[0], three), take(1), look, take(1), ...put(two), take(0), take(2), ...put(three, one), brew]);
    add("the boxes emptied", { items: [one, two, three] }, [...kettle, clear, ...put(one, two), clear, look, brew]);
    add("by the recipe's button", { items: [one, two, three] }, [...kettle, choose(HEALTH), look, brew, collect]);
    add("by the recipe's button, something lacking", { items: [one], recipes: [VIGOR] }, [...kettle, choose(HEALTH), look, choose(MANA), choose(unknown.id)]);
    add("by the recipe's button, over what lies there", { items: [...none, one, two, three] }, [...kettle, ...put(...none), choose(HEALTH), brew]);
    if (double) add("a recipe that takes two of one", { items: double.ingredients.slice(1), recipes: [double.id] }, [...kettle, choose(double.id), look, buy(double.ingredients[0]), ...put(...double.ingredients)]);
    // The finished potion.
    const six = [one, two, three, one, two, three];
    add("a second before the first is taken", { items: six }, [...kettle, choose(HEALTH), brew, choose(HEALTH), ...put(one), take(0), clear, brew, collect, collect, choose(HEALTH), brew, collect]);
    add("the window shut on a finished potion", { items: six }, [...kettle, choose(HEALTH), brew, close, open, menu("brewing"), look]);
    add("another menu, then back", { items: six }, [...kettle, choose(HEALTH), brew, menu("potions"), menu("brewing"), look, collect]);
    add("the boxes when the window is shut", { items: six }, [...kettle, ...put(one, two), close, ...kettle, look]);
    add("the boxes in another menu", { items: six }, [...kettle, ...put(one, two), menu("sell"), menu("brewing"), look]);
    add("the game closed on a finished potion", { items: six }, [...kettle, choose(HEALTH), brew, load, ...kettle, look]);
    add("gone with a finished potion", { items: six }, [...kettle, choose(HEALTH), brew, { do: "go", region: "alder-vale", settlement: "willowford" }, collect, close]);
    add("an ingredient sold out of its box", { items: [one, two, three] }, [...kettle, choose(HEALTH), menu("sell"), sell(one), menu("brewing"), look, brew]);
    add("favourites brewed away", { items: [one, two, three, one], favourites: [one, two, HEALTH] }, [...kettle, choose(HEALTH), brew, collect]);

    // Recipes.
    const offers = { stock: { ...shelves("brewing"), recipes: [VIGOR, unknown.id, "consumable-plague-bomb"] } };
    add("recipes on offer", { purse: rich }, [open, menu("recipes"), look, learn(VIGOR), look, learn(VIGOR), learn(unknown.id), learn("consumable-plague-bomb"), look, menu("brewing"), look], offers);
    const price = 10 * consumables.find(item => item.id === VIGOR).priceSilver;
    add("a recipe, exactly enough", { purse: [price] }, [open, menu("recipes"), learn(VIGOR)], offers);
    add("a recipe, a silver short", { purse: [price - 1] }, [open, menu("recipes"), look, learn(VIGOR)], offers);
    add("a recipe that isn't on offer", { purse: rich }, [open, menu("recipes"), learn("consumable-antidote"), learn(HEALTH), menu("potions"), learn(VIGOR)], offers);
    add("a recipe learned, then brewed", { purse: rich, items: vigor }, [open, menu("recipes"), learn(VIGOR), menu("brewing"), choose(VIGOR), brew, collect], offers);
    add("learned recipes in the save", { purse: rich, items: vigor }, [open, menu("recipes"), learn(VIGOR), close, load, open, menu("recipes"), look, menu("brewing"), look], offers);
    add("every recipe known", { recipes: recipes.map(entry => entry.id), purse: rich }, [open, menu("recipes"), look, menu("brewing"), look], offers);
    add("the window ends with the Apothecary open", { purse: rich }, [open, look, { do: "wait", minutes: 360 }, look, buy(HEALTH), buy(VIGOR), look], offers);
    add("new offers at the next window", { purse: rich, recipes: [VIGOR] }, [open, menu("recipes"), look, close, { do: "wait", minutes: 360 }, open, menu("recipes"), look], offers);

    // Buying and selling.
    const some = { stock: { ...shelves("brewing"), potions: [[VIGOR, 2], ["consumable-toxic-vial", 1], ["consumable-antidote", 0]] } }, vigorPrice = consumables.find(item => item.id === VIGOR).priceSilver;
    add("potions bought", { purse: [0, 0, 2] }, [open, look, buy(HEALTH), buy(HEALTH), buy(MANA), buy("consumable-potion-of-greater-health"), buy(VIGOR), buy(VIGOR), buy(VIGOR), buy("consumable-toxic-vial"), buy("consumable-antidote"), look], some);
    add("a potion, a silver short", { purse: [vigorPrice - 1] }, [open, buy(VIGOR), { do: "spend", silver: vigorPrice }, buy(VIGOR)], some);
    add("ingredients bought", { purse: [0, 0, 2] }, [open, menu("ingredients"), look, buy(one), buy(one), ...shelves("brewing").ingredients.slice(15, 18).flatMap(([id]) => [buy(id), buy(id), buy(id)]), buy("ingredient-dragon-blood"), look]);
    add("the last of a common ingredient", { purse: [0, 0, 2] }, [open, menu("ingredients"), ...Array(11).fill(buy(one))]);
    add("what the Apothecary takes", { items: [HEALTH, HEALTH, VIGOR, "consumable-toxic-vial", one, one, one, "consumable-tripwire", "consumable-camping-supplies", kit.weapon("longsword", 20)], favourites: [one] }, [open, menu("sell"), look, sell(HEALTH), sell("consumable-tripwire"), all(one), all(VIGOR), sell("consumable-toxic-vial"), all(HEALTH), look]);
    add("the price of every potion, poison and ingredient", { items: [...consumables.filter(item => item.potion || item.poison), ...ingredients].map(item => item.id) }, [open, menu("sell"), look]);
    add("a Salesman's at the Apothecary's", { items: [HEALTH, VIGOR, one], classes: { salesman: 1 }, sold: 199 }, [open, menu("sell"), look, sell(HEALTH), sell(VIGOR), sell(one)]);
    add("a Treasure Seeker at the Apothecary's", { items: [HEALTH, VIGOR, one, "artifact-treasure-seeker-artifact"], equipment: { artifact1: "artifact-treasure-seeker-artifact" } }, [open, menu("sell"), look, sell(HEALTH), sell(VIGOR), sell(one)]);
    for (const level of [1, 16, 31, 61, 91]) add("the potions at level " + level, { level, purse: rich }, [open, look]);

    // Every recipe brewed, ten at a sitting, from bought ingredients.
    for (let from = 0; from < recipes.length; from += 10) {
      const sitting = recipes.slice(from, from + 10);
      add("recipes " + (from + 1) + " to " + (from + sitting.length), { items: sitting.flatMap(entry => entry.ingredients), recipes: sitting.map(entry => entry.id) }, [...kettle, ...sitting.flatMap(entry => [choose(entry.id), brew, collect])]);
    }

    for (let at = 1; at <= 40; at++) {
      const name = "random-" + at, { int, pick, chance } = kit.generator("brewing", name), spot = pick(SETTLEMENTS.filter(entry => entry.id !== "nocturne-keep")), level = int(1, 100);
      const known = recipes.filter(() => chance(0.2)), wanted = [recipes[0], recipes[5], ...known], items = Array.from({ length: int(1, 4) }, () => pick(chance(0.8) ? wanted : recipes).ingredients).flat();
      for (let extra = int(0, 4); extra > 0; extra--) items.push(chance(0.5) ? pick(ingredients).id : pick(consumables).id);
      const actions = [open];
      for (let round = int(2, 5); round > 0; round--) {
        const to = pick(["potions", "ingredients", "brewing", "brewing", "recipes", "sell"]);
        actions.push(menu(to));
        for (let turn = int(1, 3); turn > 0; turn--) {
          if (to === "sell") actions.push({ do: chance(0.7) ? "sell" : "sell-all", pick: int(0, 9) });
          else if (to === "recipes") actions.push({ do: "buy-recipe", pick: int(0, 2) });
          else if (to !== "brewing") actions.push({ do: "buy", pick: int(0, 20) });
          else {
            if (chance(0.6)) actions.push({ do: "choose-recipe", pick: int(0, 20) }); else for (let box = int(2, 4); box > 0; box--) actions.push({ do: "put", pick: int(0, 9) });
            if (chance(0.2)) actions.push(pick([take(int(0, 2)), clear]));
            actions.push(brew);
            if (chance(0.8)) actions.push(collect);
          }
        }
      }
      if (chance(0.5)) actions.push(close);
      add(name, { level, items, recipes: known.map(entry => entry.id), brewed: int(0, 40), purse: [int(0, 99), int(0, 99), int(0, 6)], favourites: items.filter((id, at) => items.indexOf(id) === at && chance(0.15)) }, actions,
        { place: [spot.region, spot.id], stock: shelves(name, { castle: spot.castle, level }) });
    }
    return list;
  },
  async run(input) {
    const town = require("../shared/town/visit.cjs");
    await town.ready();
    const matched = ids => town.context.AlchemyRules.matchRecipe(ids)?.id || null;
    if (input.orders) { const [a, b, c] = input.orders; return [[a, b, c], [a, c, b], [b, a, c], [b, c, a], [c, a, b], [c, b, a]].map(matched); }
    if (input.every) {
      const ids = town.json("AlchemyData.INGREDIENTS.map(entry => entry.id)"), found = [];
      let tried = 0;
      const next = (from, taken) => { if (taken.length === input.every) { tried++; const recipe = matched(taken); if (recipe) found.push([...taken, recipe]); return; } for (let at = from; at < ids.length; at++) next(at, [...taken, ids[at]]); };
      next(0, []);
      return { tried, found };
    }
    return town.play(input);
  },
};
