namespace Statventure.Game.Data.Shops;

// The Apothecary's goods (old-game/scripts/apothecary.js, its stock, and alchemy-engine.js's ingredientStock and recipeOffers).
public sealed partial class StockMaker
{
    const int CommonIngredients = 10;
    const int RecipesOffered = 3;

    /// <summary>The Health and Mana Potions an Apothecary always has, without a number: those of the level's band and every lower one, the weakest first, Health before Mana (P3). They follow the hero's level at once.</summary>
    public IReadOnlyList<string> AlwaysAtApothecary(double level)
    {
        var band = StockRules.Rank(StockRules.Band(level).Rarity);
        return [.. goods.ResourcePotions.Where(potion => StockRules.Rank(potion.Rarity) <= band)
            .OrderBy(potion => StockRules.Rank(potion.Rarity)).ThenBy(potion => potion.Mana).Select(potion => potion.Id)];
    }

    /// <summary><see cref="StockUp(ShopStocks, ShopSettlement, double, double, Func{double})"/> for a settlement's Apothecary, who offers recipes the hero doesn't know (<paramref name="known"/>: those known).</summary>
    public ShopStocks StockUpApothecary(ShopStocks stocks, ShopSettlement settlement, double level, IReadOnlyCollection<string> known, double minutes, Func<double> random) =>
        stocks.Apothecaries.TryGetValue(settlement.Id, out var kept) && !StockRules.GoodsChanged(kept.Window, minutes, Settings.WindowMinutes)
            ? stocks
            : stocks.With(settlement.Id, MakeApothecary(settlement, level, known, random) with { Window = StockRules.Window(minutes, Settings.WindowMinutes) });

    /// <summary>
    /// How many kinds of the region's rarer ingredients an Apothecary has, sold-out ones among them: the number its window
    /// names (GM6-14), which is less than five or three where the region has fewer.
    /// </summary>
    public int RarerIngredients(ApothecaryStock stock)
    {
        var rarer = goods.Ingredients.Where(IsRarer).Select(ingredient => ingredient.Id).ToHashSet(StringComparer.Ordinal);
        return stock.Ingredients.Count(entry => rarer.Contains(entry.Item));
    }

    /// <summary>An Apothecary's goods, in the old order of draws: the potions and poisons, how many of each, the region's rarer ingredients, how many of each, the recipes.</summary>
    ApothecaryStock MakeApothecary(ShopSettlement settlement, double level, IReadOnlyCollection<string> known, Func<double> random)
    {
        var sizes = SizesOf(settlement);
        return new()
        {
            Potions = [.. StockRules.Goods(goods.Potions, sizes.Potions, level, random)
                .OrderBy(potion => StockRules.Rank(potion.Rarity)).ThenBy(potion => potion.Poison).Select(potion => Several(potion, sizes, random))],
            Ingredients = [.. goods.Ingredients.Where(ingredient => !IsRarer(ingredient)).Select(ingredient => new ShopEntry { Item = ingredient.Id, Quantity = CommonIngredients }),
                .. DrawRarer(settlement, sizes.RarerIngredients, random)],
            Recipes = [.. StockRules.Goods(goods.Recipes.Where(recipe => !known.Contains(recipe.Id)), RecipesOffered, level, random).Select(recipe => recipe.Id)],
        };
    }

    /// <summary>
    /// Some of the region's own rarer ingredients (GM6-P9), each as likely as the next, one draw each; then, by rarity and name
    /// (letter by letter; the old order followed the computer's language), how many of each: 2 to 5, of an epic one 1 or 2, of
    /// a legendary one 1.
    /// </summary>
    List<ShopEntry> DrawRarer(ShopSettlement settlement, int count, Func<double> random)
    {
        var found = goods.RegionIngredients.GetValueOrDefault(settlement.RegionId) ?? [];
        var here = found.Select(id => goods.Ingredients.FirstOrDefault(ingredient => ingredient.Id == id)).OfType<ShopIngredient>().Where(IsRarer).ToList();
        var taken = new List<ShopIngredient>();
        while (taken.Count < count && here.Count > 0)
        {
            var index = StockRules.Between(0, here.Count - 1, random);
            taken.Add(here[index]);
            here.RemoveAt(index);
        }
        return [.. taken.OrderBy(ingredient => StockRules.Rank(ingredient.Rarity)).ThenBy(ingredient => ingredient.Name, StringComparer.Ordinal)
            .Select(ingredient => new ShopEntry { Item = ingredient.Id, Quantity = Drawn(StockRules.Rank(ingredient.Rarity)) })];

        int Drawn(int rank) => rank <= StockRules.Rank("rare") ? StockRules.Between(2, 5, random) : StockRules.Between(1, rank == StockRules.Rank("epic") ? 2 : 1, random);
    }

    static bool IsRarer(ShopIngredient ingredient) => StockRules.Rank(ingredient.Rarity) > 0;
}
