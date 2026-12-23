using Statventure.Records;

namespace Statventure.Game.Data.Items;

/// <summary>
/// A recipe (record <c>alchemy.recipe</c>, the kind at <c>data/alchemy/recipes</c>; GM6 step A2, GM6-P6; an entry of the old
/// <c>alchemy-data.js</c>'s <c>RECIPES</c>): the three ingredients of one potion or poison. The entry's name is the recipe's
/// id, by which a hero knows it; the game's are named by their product, as the old ones were, but a recipe of another name can
/// make a product too. <see cref="KnownFromStart"/> is the old <c>STARTING_RECIPES</c>. No two recipes take the same three
/// ingredients (GM6-38): a mod that changes a recipe replaces its entry. Of two mods that are each right alone the catalogue
/// leaves one's out (<see cref="ItemCatalogue.Recipes"/>).
/// </summary>
[Kind("Recipe", ItemNames.RecipesFolder)]
[Help("A recipe: the three ingredients that brew one potion or poison, in any order.")]
[Record("alchemy.recipe", 1)]
public sealed record AlchemyRecipe
{
    /// <summary>How many ingredients a brew takes.</summary>
    public const int Boxes = 3;

    [Field(1)] [Help("What it brews: a potion or a poison.")] [References(typeof(ItemConsumable))] public string Product { get; init; } = "";
    [Field(2)] [Help("ingredients: the three it takes; their order doesn't matter.")] [References(typeof(ItemIngredient))]
    public IReadOnlyList<string> Ingredients { get; init; } = [];
    [Field(3)] [Help("Every hero knows it from the start; any other is learnt at an Apothecary.")] public bool KnownFromStart { get; init; }
    [Field(4)] [Help("Where it comes among the recipes (alchemy-data.js's order): lower first, the same number by id. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }

    /// <summary>Three ingredients (one can be in it twice; none of the old recipes has that).</summary>
    [Check]
    static void ThreeIngredients(AlchemyRecipe recipe, CheckContext check)
    {
        if (recipe.Ingredients.Count != Boxes)
            check.Report(RecordPath.Root.Field("ingredients"), $"a recipe takes {Boxes} ingredients, not {recipe.Ingredients.Count}");
    }

    /// <summary>GM6-38: no other recipe takes them, in any order. As the forge's codes: two in the data, this one among them, are a problem.</summary>
    [Check]
    static void ThreeOfItsOwn(AlchemyRecipe recipe, CheckContext check)
    {
        if (recipe.Ingredients.Count != Boxes || check.Data is not { } data)
            return;
        var three = ItemCatalogue.Three(recipe.Ingredients);
        var same = ItemCatalogue.ReadRecipes(data).Where(e => ItemCatalogue.Three(e.Value.Ingredients) == three).Select(e => e.Key).ToList();
        if (same.Count > 1)
            check.Report(RecordPath.Root.Field("ingredients"),
                $"{same.Count} recipes take these three ingredients ({string.Join(", ", same)}): they brew one thing, so each recipe needs its own three");
    }
}
