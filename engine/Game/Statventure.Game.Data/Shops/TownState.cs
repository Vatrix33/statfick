using Statventure.Game.Data.Items;
using Statventure.Records;

namespace Statventure.Game.Data.Shops;

/// <summary>
/// What a save keeps of the towns (<c>town.state</c>; GM6 step A8; Docs/Game/Towns.md, "How it works"): the shops' goods, the
/// Institute of Magic's among them, the recipes the hero learned, and how often something was sold, brewed and reforged (GM6-P10, GM6-11; the old <c>shopState</c>,
/// <c>alchemy</c> and <c>itemsSold</c>), which GM8's classes ask for. What lies in the cauldron's boxes is in no save, as in the old
/// game. Foraging adds its count with GM10, Keen Harvest its own with GM8. The save's record takes it in with GM4's
/// version of it; a save without it is one that has seen no town: <c>new()</c>.
/// </summary>
[NotAPackKind]
[Help("What the hero left and did in the towns.")]
[Record("town.state", 1)]
public sealed record TownState
{
    [Field(1)] [Help("The goods of every shop that was looked into.")] public ShopStocks Stocks { get; init; } = new();

    /// <summary>The recipes learned, by their own ids, in the order they were bought (<see cref="AlchemyRules"/>); those known from the start aren't among them.</summary>
    [Field(2)] [Help("The recipes bought from an Apothecary, by the recipes' ids.")] public IReadOnlyList<string> Recipes { get; init; } = [];

    [Field(3)] [Help("How many items were sold to shops.")] public int ItemsSold { get; init; }
    [Field(4)] [Help("How many potions and poisons were brewed.")] public int PotionsBrewed { get; init; }
    [Field(5)] [Help("How often something was reforged for pay, companions' gear included.")] public int ItemsReforged { get; init; }
    [Field(6)] [Help("How often a bow or crossbow was reforged for pay.")] public int BowsReforged { get; init; }

    /// <summary>The Institute of Magic's shelves (GM7 step A19, GM7-P16): there is one, in no settlement.</summary>
    [Field(7)] [Help("The Institute of Magic's goods (not set: it wasn't looked into).")] public InstituteStock? Institute { get; init; }

    /// <summary>The two counts of an anvil.</summary>
    public ReforgeCounts Reforged => new(ItemsReforged, BowsReforged);

    /// <summary>These with an anvil's two counts.</summary>
    public TownState With(ReforgeCounts reforged) => this with { ItemsReforged = reforged.Items, BowsReforged = reforged.Bows };

    /// <summary>
    /// The state as the game opens it, silently, as <see cref="Saves.SaveGame.Corrected"/> does the hero's (the old
    /// <c>normalizeCharacter</c>): counts below 0 are 0, no more bows than items were reforged, each recipe is there once; one whose
    /// mod is gone stays, and is known again when the mod is back. The goods are <see cref="ShopStocks.Corrected"/>' and
    /// <see cref="InstituteStock.Corrected"/>'. The very same when nothing was wrong.
    /// </summary>
    public TownState Corrected(ItemRules? items = null)
    {
        var (stocks, reforged) = (Stocks.Corrected(items), Math.Max(0, ItemsReforged));
        var corrected = this with
        {
            Stocks = stocks,
            Recipes = [.. Recipes.Where(recipe => recipe.Length > 0).Distinct(StringComparer.Ordinal)],
            ItemsSold = Math.Max(0, ItemsSold), PotionsBrewed = Math.Max(0, PotionsBrewed),
            ItemsReforged = reforged, BowsReforged = Math.Clamp(BowsReforged, 0, reforged), Institute = Institute?.Corrected(items),
        };
        return corrected == this ? this : corrected;
    }

    public bool Equals(TownState? other) =>
        other is not null && Stocks.Equals(other.Stocks) && Recipes.SequenceEqual(other.Recipes, StringComparer.Ordinal)
            && (ItemsSold, PotionsBrewed, ItemsReforged, BowsReforged) == (other.ItemsSold, other.PotionsBrewed, other.ItemsReforged, other.BowsReforged)
            && Institute == other.Institute;

    public override int GetHashCode() => HashCode.Combine(Stocks, Recipes.Count, ItemsSold, PotionsBrewed, ItemsReforged, BowsReforged, Institute);
}
