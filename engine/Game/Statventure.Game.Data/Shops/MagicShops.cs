using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Shops;

/// <summary>What a Magic Tower or the Institute has now: staffs and wands, clothing (the Institute's alone), and the spells it teaches.</summary>
public sealed record MagicGoods(IReadOnlyList<ShopEntry> Casters, IReadOnlyList<ShopEntry> Clothing, IReadOnlyList<string> Spells)
{
    public static MagicGoods None { get; } = new([], [], []);
}

/// <summary>A piece bought: the hero and the towns' state after it (the very same when it was refused), and what is said.</summary>
public sealed record MagicPurchase(ActorSheet Hero, TownState State, string Message, PurchaseRefusal? Refusal = null);

/// <summary>
/// The Magic Tower's and the Institute of Magic's counters (GM7 step A19; Docs/Game/Magic.md, "How it works"; <c>old-game/scripts/magic-tower.js</c>
/// 32–40 and 90–146): staffs, wands and clothing, Doctor's Orders, and spells to learn. The Institute takes less for all but Doctor's Orders.
/// Runes and the circle they are fitted in are <see cref="RuneTrade"/>'s, ranks <see cref="Augmentation"/>'s. The goods are those of now
/// (<see cref="StockMaker.StockUp"/>, <see cref="StockMaker.StockUpInstitute"/> first). Pure, as <see cref="TradeRules"/>, and as there it is the caller who knows
/// whether anything may be bought now. Neither place buys such pieces: every shop's price for them is <see cref="TradeRules.SalePriceOf"/>.
/// </summary>
/// <param name="items">The item rules.</param>
/// <param name="spells">The game's spells.</param>
/// <param name="place">The Tower or the Institute.</param>
/// <param name="settlement">The settlement whose Tower it is; the Institute stands in none.</param>
public sealed class MagicShops(ItemRules items, SpellCatalogue spells, MagicPlace place, string settlement = "")
{
    /// <summary>The Institute's price for a spell, of the Tower's.</summary>
    public const double SpellFactor = 0.8;

    /// <summary>What Doctor's Orders costs, in silver, at every level (R11). The discount of the hero's classes is taken off as off every price.</summary>
    public const double DoctorsOrdersPrice = 30 * ShopRules.SilverPerPlatinum;

    readonly SpellLearning _learning = new(spells);

    // ---------- What there is ----------

    /// <summary>The goods as this hero can have them: Doctor's Orders at their level, and no spell the game doesn't know (its mod is gone).</summary>
    public MagicGoods Goods(TownState state, ActorSheet hero)
    {
        var goods = OnShelves(state);
        return goods with
        {
            Clothing = [.. goods.Clothing.Select(entry => entry with { Item = ForBuyer(entry.Item, hero) })],
            Spells = [.. goods.Spells.Where(spells.Spells.ContainsKey)],
        };
    }

    MagicGoods OnShelves(TownState state) => place == MagicPlace.Institute
        ? state.Institute is { } institute ? new(institute.Casters, institute.Clothing, institute.Spells) : MagicGoods.None
        : state.Stocks.Settlements.GetValueOrDefault(settlement) is { } tower ? new(tower.Tower, [], tower.Spells) : MagicGoods.None;

    /// <summary>
    /// Doctor's Orders is forged at the buyer's level as it is bought (R11): the one on the shelf, its parts and slots as they are, so that what is shown is
    /// what is sold. (The old one had the level the hero had as the shelves were filled.) Any other piece as it lies there.
    /// </summary>
    string ForBuyer(string id, ActorSheet hero) =>
        items.Get(id) is { } piece && InstituteStock.IsDoctorsOrders(piece) ? items.Forge.Encode(piece.ForgedSpec! with { Level = Math.Max(1, hero.Level) }) : id;

    // ---------- Prices ----------

    /// <summary>What a piece costs the party here, in silver.</summary>
    public double PriceOf(GameItem item, TradeBonuses bonuses) =>
        InstituteStock.IsDoctorsOrders(item) ? Math.Max(0, TradeRules.More(DoctorsOrdersPrice, -bonuses.DiscountPercent))
        : TradeRules.PriceOf(item, bonuses, place == MagicPlace.Institute ? TradeRules.InstituteFactor : 1);

    /// <summary>What a spell costs here, in silver, for one who learns it so many percent cheaper (<see cref="SpellLearning.PriceOf"/>).</summary>
    public double PriceOf(Spell spell, double discountPercent = 0) =>
        SpellLearning.PriceOf(spell, discountPercent) is var price && place == MagicPlace.Institute ? JsNumbers.Round(price * SpellFactor) : price;

    // ---------- Buying and learning ----------

    /// <summary>
    /// Buys a staff, a wand or clothing, named as <see cref="Goods"/> has it: one fewer on the shelf, one more at the pack's end. Or changes nothing and
    /// says why, in every shop's words (<see cref="TradeRules.Buy"/>).
    /// </summary>
    public MagicPurchase Buy(string id, ActorSheet hero, TownState state, TradeBonuses bonuses)
    {
        var (item, goods) = (items.GetOrUnavailable(id), OnShelves(state));
        bool Is(ShopEntry entry) => ForBuyer(entry.Item, hero) == ForBuyer(id, hero);
        if (item.Unavailable || goods.Casters.Concat(goods.Clothing).FirstOrDefault(Is) is not { } there)
            return Refused(PurchaseRefusal.NotThere, $"{item.Name} is no longer on the shelf.");
        if (there.Quantity <= 0)
            return Refused(PurchaseRefusal.SoldOut, $"{item.Name} is sold out.");
        var price = PriceOf(item, bonuses);
        if (ShopRules.Spend(hero.Purse, price) is not { } purse)
            return Refused(PurchaseRefusal.TooFewCoins, "You do not have enough coin for that purchase.");
        IReadOnlyList<ShopEntry> Sold(IReadOnlyList<ShopEntry> shelf) => [.. shelf.Select(entry => ReferenceEquals(entry, there) ? entry with { Quantity = entry.Quantity - 1 } : entry)];
        return new(hero with { Purse = purse, Gear = hero.GearOrEmpty.With(ForBuyer(id, hero)) }, place == MagicPlace.Institute
                ? state with { Institute = state.Institute! with { Casters = Sold(goods.Casters), Clothing = Sold(goods.Clothing) } }
                : state with { Stocks = state.Stocks.With(settlement, state.Stocks.Settlements[settlement] with { Tower = Sold(goods.Casters) }) },
            $"{item.Name} purchased for {ShopRules.FormatPrice(price)}.");

        MagicPurchase Refused(PurchaseRefusal why, string message) => new(hero, state, message, why);
    }

    /// <summary>Why this one can't learn a spell here now, or none.</summary>
    public (LearningRefusal Refusal, string Message)? WhyNotLearn(string id, Learner who, TownState state, double discountPercent = 0) =>
        spells.Spells.GetValueOrDefault(id) is { } spell && OnShelves(state).Spells.Contains(id) ? _learning.WhyNot(id, who, PriceOf(spell, discountPercent)) : SpellLearning.NotOnOffer;

    /// <summary>Learns a spell that is taught here now. It stays on its shelf, for the companions too.</summary>
    public SpellLesson Learn(string id, Learner who, TownState state, double discountPercent = 0) => WhyNotLearn(id, who, state, discountPercent) is { } refused
        ? new(who, refused.Message, refused.Refusal)
        : _learning.Learn(id, who, PriceOf(spells.Spells[id], discountPercent));
}
