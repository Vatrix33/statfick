using Statventure.Game.Data.Items;

namespace Statventure.Game.Tests;

/// <summary>
/// What the game's potions, poisons, ingredients and recipes keep to, whatever their numbers (the old <c>checkAlchemyContent</c>;
/// Docs/Game/Survey/towns-alchemy.md, part 12). Today they are the old game's entry for entry (<see cref="ItemDataTests"/>), and a change
/// made on purpose there ends that; these rules are to outlive it. Where each ingredient is found is GM9's and GM10's.
/// </summary>
public class AlchemyContentTests
{
    static readonly string[] Rarities = ["common", "uncommon", "rare", "epic", "legendary"];

    static ItemCatalogue Items => ItemRulesTests.Rules.Catalogue;
    static List<ItemConsumable> Of(string use) => [.. Items.Consumables.Values.Where(item => item.Use == use)];

    static string Tally(IEnumerable<string> rarities) => string.Join(" ", Rarities.Select(rarity => rarities.Count(one => one == rarity)));

    [Fact]
    public void EveryRarityHasItsShareAndEveryEntryItsOwnNameTextAndPrice()
    {
        var (potions, poisons) = (Of(ItemConsumable.Potion), Of(ItemConsumable.Poison));
        // The ten Health and Mana Potions beside the forty others.
        Assert.Equal(("8 12 10 6 4", "2 4 4 2 0", 10), (Tally(potions.Where(item => item.Resource == ItemConsumable.NoResource).Select(item => item.Rarity)), Tally(poisons.Select(item => item.Rarity)), potions.Count(item => item.Resource != ItemConsumable.NoResource)));
        Assert.All(potions.Where(item => item.Resource != ItemConsumable.NoResource), item => Assert.True(item.OutsideBattle));
        Assert.Equal(62, potions.Concat(poisons).Select(item => item.Name).Distinct().Count());
        Assert.All(potions.Concat(poisons), item => Assert.True(item.Description.Length > 0 && item.PriceSilver > 0 && item.Effects.Count > 0, item.Name));
        Assert.Equal((56, 56), (Items.Ingredients.Count, Items.Ingredients.Values.Select(item => item.Name).Distinct().Count()));
        Assert.All(Items.Ingredients.Values, item => Assert.True(item.Description.Length > 0 && item.PriceSilver > 0, item.Name));
    }

    [Fact]
    public void EverythingCanBeBrewedAndNoIngredientIsForNothing()
    {
        var recipes = Items.Recipes.Values;
        Assert.Equal(Of(ItemConsumable.Potion).Concat(Of(ItemConsumable.Poison)).Select(item => item.Name).Order(), recipes.Select(recipe => Items.Consumables[recipe.Product].Name).Order());
        Assert.All(recipes, recipe => Assert.Equal(3, recipe.Ingredients.Distinct().Count(Items.Ingredients.ContainsKey)));
        Assert.Equal(recipes.Count(), recipes.Select(recipe => string.Join("|", recipe.Ingredients.Order(StringComparer.Ordinal))).Distinct().Count());
        Assert.Equal(Items.Ingredients.Keys.Order(), recipes.SelectMany(recipe => recipe.Ingredients).Distinct().Order());
    }

    /// <summary>The rarer, the dearer on the average, and what is brewed costs less than what is bought.</summary>
    [Fact]
    public void BrewingPays()
    {
        double[] Average(IEnumerable<(string Rarity, double Price)> of) =>
            [.. Rarities.Select(rarity => of.Where(one => one.Rarity == rarity)).Where(some => some.Any()).Select(some => some.Average(one => one.Price))];
        foreach (var averages in new[]
                 {
                     Average(Of(ItemConsumable.Potion).Where(item => item.Resource == ItemConsumable.NoResource).Select(item => (item.Rarity, item.PriceSilver))),
                     Average(Items.Ingredients.Values.Select(item => (item.Rarity, item.PriceSilver))),
                 })
        {
            Assert.True(averages.Length > 3);
            Assert.Equal(averages.Order(), averages);
            Assert.Equal(averages.Length, averages.Distinct().Count());
        }
        Assert.All(Items.Recipes.Values, recipe =>
        {
            var (parts, bought) = (recipe.Ingredients.Sum(id => Items.Ingredients[id].PriceSilver), Items.Consumables[recipe.Product].PriceSilver);
            Assert.True(parts < bought, $"{recipe.Product}: its ingredients cost {parts}, the potion {bought}");
        });
    }
}
