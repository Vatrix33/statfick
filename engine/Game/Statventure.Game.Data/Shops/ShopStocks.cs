using Statventure.Game.Data.Items;
using Statventure.Records;

namespace Statventure.Game.Data.Shops;

/// <summary>
/// The goods of every shop that was looked into (<c>shop.stocks</c>; GM6 step A3; the old <c>shopState</c>), for the save to
/// hold (GM6-P10): each settlement's by its id, the Apothecary's apart from the others', each with the window it was made
/// in (GM6-P5). Made and renewed by <see cref="StockMaker"/>.
/// </summary>
[NotAPackKind]
[Help("The goods of every shop that was looked into.")]
[Record("shop.stocks", 1)]
public sealed record ShopStocks
{
    [Field(1)] [Help("Each settlement's shelves but its Apothecary's, by the settlement's id.")]
    public IReadOnlyDictionary<string, SettlementStock> Settlements { get; init; } = new Dictionary<string, SettlementStock>();

    [Field(2)] [Help("Each settlement's Apothecary's shelves, by the settlement's id.")]
    public IReadOnlyDictionary<string, ApothecaryStock> Apothecaries { get; init; } = new Dictionary<string, ApothecaryStock>();

    /// <summary>These with a settlement's shelves in place of the ones it had.</summary>
    public ShopStocks With(string settlement, SettlementStock stock) => this with { Settlements = With(Settlements, settlement, stock) };

    /// <summary>These with an Apothecary's shelves in place of the ones it had.</summary>
    public ShopStocks With(string settlement, ApothecaryStock stock) => this with { Apothecaries = With(Apothecaries, settlement, stock) };

    /// <summary>
    /// The goods of the window <paramref name="minutes"/> lies in. New goods come everywhere at once, so all others are gone for good:
    /// left out, the save doesn't grow with every settlement seen. The very same when there are no others.
    /// </summary>
    public ShopStocks Current(double minutes, double windowMinutes = StockRules.WindowMinutes)
    {
        var window = StockRules.Window(minutes, windowMinutes);
        return Settlements.Values.All(stock => stock.Window == window) && Apothecaries.Values.All(stock => stock.Window == window) ? this : this with
        {
            Settlements = Settlements.Where(stock => stock.Value.Window == window).ToDictionary(),
            Apothecaries = Apothecaries.Where(stock => stock.Value.Window == window).ToDictionary(),
        };
    }

    /// <summary>
    /// The goods as the game opens them: no count below 0, and nothing twice on a shelf. With the item rules a shelf also loses what
    /// can't lie on it: what the game doesn't know (its mod is gone), another shop's goods, what no shop sells (a masterwork nobody
    /// offers any more), and an offer that is another settlement's or would give the piece away (the old game made the whole stock
    /// anew for any of these, and for a missing piece too; a short shelf stays, GM6-P5). A settlement the world doesn't have
    /// harms nothing. The very same when nothing was wrong.
    /// </summary>
    public ShopStocks Corrected(ItemRules? items = null)
    {
        var corrected = this with
        {
            Settlements = Settlements.ToDictionary(stock => stock.Key, stock => stock.Value with
            {
                Blacksmith = Shelf(stock.Value.Blacksmith, item => TradeRules.Takes(ShopKind.Blacksmith, item) && !TradeRules.IsCaster(item), offersOf: stock.Key),
                Tailor = Shelf(stock.Value.Tailor, item => TradeRules.Takes(ShopKind.Tailor, item)),
                General = Shelf(stock.Value.General, item => item.Consumable is not null && TradeRules.Takes(ShopKind.General, item)),
                Tower = Shelf(stock.Value.Tower, TradeRules.IsCaster),
                Spells = Once(stock.Value.Spells),
            }),
            Apothecaries = Apothecaries.ToDictionary(stock => stock.Key, stock => stock.Value with
            {
                Potions = Shelf(stock.Value.Potions, item => item.Consumable?.IsAlchemy == true),
                Ingredients = Shelf(stock.Value.Ingredients, item => item.Ingredient is not null),
                Recipes = Once(stock.Value.Recipes.Where(recipe => items?.Catalogue.Recipes.ContainsKey(recipe) != false)),
            }),
        };
        return corrected == this ? this : corrected;

        // A settlement's own offers lie on its Blacksmith's rack alone (GM6-17), whatever they are, for a whole number of their item (as
        // ShopOffers.In). Ingredients are marked as no shop's goods: the Apothecary has them all the same.
        IReadOnlyList<ShopEntry> Shelf(IReadOnlyList<ShopEntry> shelf, Func<GameItem, bool> belongs, string? offersOf = null) =>
            Cleaned(shelf, items, item => item.ShopOffer is { } offer ? offer.SettlementId == offersOf && ItemChecks.IsWholeAtLeast(offer.CostQuantity, 1)
                : (item.ShopAvailable || item.Ingredient is not null) && belongs(item));
    }

    /// <summary>A shelf as the game opens it: no empty id, nothing twice, no count below 0 and, with the item rules, only what <paramref name="lies"/> on it.</summary>
    internal static IReadOnlyList<ShopEntry> Cleaned(IReadOnlyList<ShopEntry> shelf, ItemRules? items, Func<GameItem, bool> lies) =>
        [.. shelf.Where(entry => entry.Item.Length > 0 && (items is null || lies(items.GetOrUnavailable(entry.Item))))
            .DistinctBy(entry => entry.Item, StringComparer.Ordinal).Select(entry => entry.Quantity < 0 ? entry with { Quantity = 0 } : entry)];

    /// <summary>What is taught there as the game opens it: no empty id, none twice.</summary>
    internal static IReadOnlyList<string> Once(IEnumerable<string> ids) => [.. ids.Where(id => id.Length > 0).Distinct(StringComparer.Ordinal)];

    static Dictionary<string, T> With<T>(IReadOnlyDictionary<string, T> stocks, string settlement, T stock) => new(stocks) { [settlement] = stock };

    public bool Equals(ShopStocks? other) => other is not null && Same(Settlements, other.Settlements) && Same(Apothecaries, other.Apothecaries);

    public override int GetHashCode() => HashCode.Combine(Settlements.Count, Apothecaries.Count);

    static bool Same<T>(IReadOnlyDictionary<string, T> a, IReadOnlyDictionary<string, T> b) where T : class =>
        a.Count == b.Count && a.All(pair => b.TryGetValue(pair.Key, out var value) && pair.Value.Equals(value));
}

/// <summary>
/// What the Blacksmith, the Tailor, the General Store and the Magic Tower of one settlement have (<c>shop.settlement</c>), all
/// made in one go. A sold-out good stays on its shelf with 0 left.
/// </summary>
[NotAPackKind]
[Help("What a settlement's shops have.")]
[Record("shop.settlement", 1)]
public sealed record SettlementStock
{
    /// <summary>The window these goods were made in (<see cref="StockRules.Window"/>): when it is over they are gone.</summary>
    [Field(1)] [Help("The window of the game's clock the goods were made in, counted from the start of day 1.")] public int Window { get; init; }
    [Field(2)] [Help("The Blacksmith's weapons and armour.")] public IReadOnlyList<ShopEntry> Blacksmith { get; init; } = [];
    [Field(3)] [Help("The Tailor's clothing.")] public IReadOnlyList<ShopEntry> Tailor { get; init; } = [];
    [Field(4)] [Help("The General Store's goods.")] public IReadOnlyList<ShopEntry> General { get; init; } = [];
    [Field(5)] [Help("The Magic Tower's staffs and wands (a castle city's).")] public IReadOnlyList<ShopEntry> Tower { get; init; } = [];
    [Field(6)] [Help("The spells the Magic Tower teaches, by id (a castle city's).")] public IReadOnlyList<string> Spells { get; init; } = [];

    public bool Equals(SettlementStock? other) =>
        other is not null && Window == other.Window && Blacksmith.SequenceEqual(other.Blacksmith) && Tailor.SequenceEqual(other.Tailor)
            && General.SequenceEqual(other.General) && Tower.SequenceEqual(other.Tower) && Spells.SequenceEqual(other.Spells, StringComparer.Ordinal);

    public override int GetHashCode() => HashCode.Combine(Window, Blacksmith.Count, Tailor.Count, General.Count, Tower.Count, Spells.Count);
}

/// <summary>
/// What a settlement's Apothecary has (<c>shop.apothecary</c>) besides the Health and Mana Potions, which are always there and
/// never run out (<see cref="StockMaker.AlwaysAtApothecary"/>).
/// </summary>
[NotAPackKind]
[Help("What a settlement's Apothecary has besides the Health and Mana Potions.")]
[Record("shop.apothecary", 1)]
public sealed record ApothecaryStock
{
    /// <summary>The window these goods were made in, as <see cref="SettlementStock.Window"/>.</summary>
    [Field(1)] [Help("The window of the game's clock the goods were made in, counted from the start of day 1.")] public int Window { get; init; }
    [Field(2)] [Help("Its potions and poisons.")] public IReadOnlyList<ShopEntry> Potions { get; init; } = [];
    [Field(3)] [Help("Its ingredients: every common one, then the region's rarer ones.")] public IReadOnlyList<ShopEntry> Ingredients { get; init; } = [];

    /// <summary>The recipes offered, by their own ids. One the hero has learned since stays in the list and isn't offered.</summary>
    [Field(4)] [Help("The recipes it offers, by the recipes' own ids.")] public IReadOnlyList<string> Recipes { get; init; } = [];

    public bool Equals(ApothecaryStock? other) =>
        other is not null && Window == other.Window && Potions.SequenceEqual(other.Potions) && Ingredients.SequenceEqual(other.Ingredients)
            && Recipes.SequenceEqual(other.Recipes, StringComparer.Ordinal);

    public override int GetHashCode() => HashCode.Combine(Window, Potions.Count, Ingredients.Count, Recipes.Count);
}

/// <summary>One good on a shelf (<c>shop.entry</c>): an item and how many are left.</summary>
[NotAPackKind]
[Help("One good on a shelf.")]
[Record("shop.entry", 1)]
public sealed record ShopEntry
{
    [Field(1)] [Help("The item, by its id.")] public string Item { get; init; } = "";
    [Field(2)] [Help("How many are left; 0: sold out.")] public int Quantity { get; init; }
}
