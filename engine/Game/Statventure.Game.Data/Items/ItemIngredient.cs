using Statventure.Records;

namespace Statventure.Game.Data.Items;

/// <summary>
/// A potion ingredient (record <c>item.ingredient</c>, the kind at <c>data/items/ingredients</c>; GM6 step A2, GM6-P6; an entry of
/// the old <c>alchemy-data.js</c>'s <c>INGREDIENTS</c>, by its id): foraged, dropped by enemies or bought at an Apothecary, and
/// brewed three at a time (<see cref="AlchemyRecipe"/>). Where it is found is the regions' and the enemies' to say (GM9, GM10;
/// until then <see cref="IngredientSources"/>). The old game didn't check its ingredients; the checks are the other items'.
/// </summary>
[Kind("Ingredient", ItemNames.IngredientsFolder, Rule = typeof(IngredientNameRule))]
[Help("A potion ingredient: three of them, brewed after a recipe, make a potion or a poison.")]
[Record("item.ingredient", 1)]
public sealed record ItemIngredient
{
    [Field(1)] [Help("name: the ingredient's name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("rarity: its rarity (the Apothecary always has the common ones, and a few of the region's others).")] [Choices("common", "uncommon", "rare", "epic", "legendary", "masterwork", "exotic")]
    public string Rarity { get; init; } = "common";
    [Field(3)] [Help("description: what its details say of it.")] public string Description { get; init; } = "";
    [Field(4)] [Help("priceSilver: its price in silver, a whole number.")] [Unit("silver")] public double PriceSilver { get; init; }
    [Field(5)] [Help("Where it comes in the catalogue (alchemy-data.js's order): lower first, the same number by id. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }

    /// <summary>The name has text and the price is a whole number of 0 or more, as every item's.</summary>
    [Check]
    static void NamedAndPriced(ItemIngredient item, CheckContext check) => ItemChecks.NamedAndPriced(item.Name, item.PriceSilver, "ingredient", check);
}
