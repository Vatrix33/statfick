using Statventure.Game.Data.Items;
using Statventure.Records;

namespace Statventure.Game.Data.Shops;

/// <summary>
/// What the Institute of Magic on Mirrormere's lake has (<c>shop.institute</c>; GM7 step A19, GM7-P16), all made in one go
/// (<see cref="StockMaker.StockUpInstitute"/>): a record of its own, since no settlement has such a shelf, nor sells Doctor's Orders. A sold-out good
/// stays on its shelf with 0 left.
/// </summary>
[NotAPackKind]
[Help("What the Institute of Magic has.")]
[Record("shop.institute", 1)]
public sealed record InstituteStock
{
    /// <summary>The masterwork the Institute alone sells, by its key (R11).</summary>
    public const string DoctorsOrders = "doctors-orders";

    /// <summary>The window these goods were made in, as <see cref="SettlementStock.Window"/>.</summary>
    [Field(1)] [Help("The window of the game's clock the goods were made in, counted from the start of day 1.")] public int Window { get; init; }
    [Field(2)] [Help("Its staffs and wands.")] public IReadOnlyList<ShopEntry> Casters { get; init; } = [];

    /// <summary>Doctor's Orders is the last; it is sold at the buyer's level, whatever its id says here (<see cref="MagicShops"/>).</summary>
    [Field(3)] [Help("Its robes and clothing, then Doctor's Orders, which is sold at the buyer's level.")] public IReadOnlyList<ShopEntry> Clothing { get; init; } = [];
    [Field(4)] [Help("The spells it teaches, by id.")] public IReadOnlyList<string> Spells { get; init; } = [];

    internal static bool IsDoctorsOrders(GameItem item) => item.ForgedSpec?.Masterwork == DoctorsOrders;

    /// <summary>
    /// The goods as the game opens them, as <see cref="ShopStocks.Corrected"/>'; no shop sells a masterwork but, here, Doctor's Orders. The old
    /// Institute asked of a saved shelf only how many pieces lay there, and that the game knew them (W 23). The very same when nothing was wrong.
    /// </summary>
    public InstituteStock Corrected(ItemRules? items = null)
    {
        var corrected = this with
        {
            Casters = ShopStocks.Cleaned(Casters, items, item => item.ShopAvailable && TradeRules.IsCaster(item)),
            Clothing = ShopStocks.Cleaned(Clothing, items, item => item.ShopAvailable && TradeRules.IsClothing(item) || IsDoctorsOrders(item)),
            Spells = ShopStocks.Once(Spells),
        };
        return corrected == this ? this : corrected;
    }

    public bool Equals(InstituteStock? other) =>
        other is not null && Window == other.Window && Casters.SequenceEqual(other.Casters) && Clothing.SequenceEqual(other.Clothing) && Spells.SequenceEqual(other.Spells, StringComparer.Ordinal);

    public override int GetHashCode() => HashCode.Combine(Window, Casters.Count, Clothing.Count, Spells.Count);
}
