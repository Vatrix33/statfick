using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Shops;

/// <summary>A shop with shelves of its own; the Magic Tower and the Institute of Magic are <see cref="MagicShops"/>'.</summary>
public enum ShopKind { Blacksmith, Tailor, General, Apothecary }

/// <summary>What a click sells: one copy, every copy of a row ("Sell all"), or everything but the favourites ("Sell all non-favorites").</summary>
public enum SaleScope { One, Row, Unstarred }

/// <summary>Why a purchase wasn't made.</summary>
public enum PurchaseRefusal
{
    /// <summary>It isn't on the shelf: the goods changed under the click (GM6-P4).</summary>
    NotThere,
    SoldOut,
    TooFewCoins,
    /// <summary>A settlement's own offer costs items the pack hasn't (what is worn doesn't count).</summary>
    TooFewItems,
}

/// <summary>A purchase: the hero and the goods after it (the very same when it was refused), and what the shop says.</summary>
public sealed record Purchase(ActorSheet Hero, ShopStocks Stocks, string Message, PurchaseRefusal? Refusal = null);

/// <summary>A sale: the hero after it (the very same when nothing was sold), how many items went (for the save's count, GM6-P10), for how much, and what the shop says.</summary>
public sealed record Sale(ActorSheet Hero, int Count, double Silver, string Message);

/// <summary>
/// What changes prices for one party, each in percent: what its classes add to a sale (the Salesman's, GM8), what the best
/// Treasure Seeker worn adds, and what its classes take off a price (GM8).
/// </summary>
public sealed record TradeBonuses(double SalePercent = 0, double TreasurePercent = 0, double DiscountPercent = 0)
{
    public static TradeBonuses None { get; } = new();
}

/// <summary>
/// Buying and selling (GM6 step A4; Docs/Game/Towns.md, "How it works"; the old <c>buyItem</c>, <c>sellFromPack</c> and
/// <c>salePrice</c>, <c>old-game/scripts/shop.js</c> 269–310 and 440–500). Pure: a hero and the goods in, the hero and the
/// goods after it out. The Apothecary's counter is the same one (step A6; <c>apothecary.js</c> had its own); her recipes and
/// cauldron are <see cref="AlchemyRules"/>'. Whether the hero may trade now (in this settlement, no battle, no encounter waiting, not on the way: one
/// rule for both, fault T 11) is the caller's.
/// </summary>
public sealed class TradeRules(ItemRules items)
{
    /// <summary>Hearth Home's price for weapons, armour and shields, of the full one.</summary>
    public const double HearthHomeFactor = 0.9;

    /// <summary>The Institute of Magic's price for staffs, wands and clothing, of the full one.</summary>
    public const double InstituteFactor = 0.85;

    /// <summary>What the horse carriage costs, in silver (the General Store's; GM4 has it on the map, GM4-18).</summary>
    public const double CarriagePrice = 5 * ShopRules.SilverPerPlatinum;

    /// <summary>
    /// The bonuses of a party: the best Treasure Seeker anybody wears, copies don't add up (<c>treasureMoneyPercent</c>, app.js 487);
    /// the classes' are given (GM8).
    /// </summary>
    public TradeBonuses BonusesOf(IEnumerable<ActorSheet> party, double salePercent = 0, double discountPercent = 0) => new(Math.Max(0, salePercent),
        party.SelectMany(items.WornArtifacts).SelectMany(artifact => artifact.Effects.OfType<AllMoneyPercent>()).Select(seeker => seeker.Amount).Append(0).Max(),
        Math.Clamp(discountPercent, 0, 100));

    /// <summary>What a piece costs the party at a place that takes a part of the full price (1 but for Hearth Home and the Institute), in silver.</summary>
    public static double PriceOf(GameItem item, TradeBonuses bonuses, double factor = 1) =>
        Math.Max(0, More(JsNumbers.Round(item.PriceSilver * factor), -bonuses.DiscountPercent));

    /// <summary>
    /// The least a piece costs the party anywhere, by its kind (GM6-P8). No place sells a masterwork for coins but at its full price
    /// (GM6-30).
    /// </summary>
    public static double CheapestPriceOf(GameItem item, TradeBonuses bonuses) => PriceOf(item, bonuses,
        item.ForgedSpec?.Masterwork is { Length: > 0 } ? 1
        : IsClothing(item) || IsCaster(item) ? InstituteFactor
        : item.Category is "weapon" or "armor" ? HearthHomeFactor : 1);

    /// <summary>
    /// What a shop pays for one: half the price, more by the party's bonuses, never above what the piece would cost the party at
    /// the cheapest place (GM6-5; the old game's sales could pay more).
    /// </summary>
    public static double SalePriceOf(GameItem item, TradeBonuses bonuses) => Math.Min(CheapestPriceOf(item, bonuses),
        More(More(ShopRules.SalePrice(item.PriceSilver), bonuses.SalePercent), bonuses.TreasurePercent));

    /// <summary>
    /// Silver raised by a percent (or lowered), rounded down where a real fraction is left (GM6-31): as doubles 100 and 15 % are a
    /// hair less than 115, for which the old game paid 114.
    /// </summary>
    internal static double More(double silver, double percent) => Math.Floor(Math.Round(silver * (1 + percent / 100), 6));

    /// <summary>What a piece costs the party, in words: its coins, or the items a settlement's own offer takes ("5 × Blood Crystal").</summary>
    public string PriceLabelOf(GameItem item, TradeBonuses bonuses) =>
        item.ShopOffer is not null ? items.PurchasePriceLabel(item) : ShopRules.FormatPrice(PriceOf(item, bonuses));

    /// <summary>Whether the hero can pay for a piece: its coins, or a settlement's own offer's items, those worn not counted.</summary>
    public bool CanPay(GameItem item, ActorSheet hero, TradeBonuses bonuses)
    {
        if (item.ShopOffer is not { } offer)
            return ShopRules.WalletValue(hero.Purse) >= PriceOf(item, bonuses);
        var worn = items.RequiredCounts(hero.GearOrEmpty.Equipment).Where(entry => entry.Id == offer.CostItemId).Sum(entry => entry.Count);
        return hero.GearOrEmpty.Count(offer.CostItemId) - worn >= (int)offer.CostQuantity;
    }

    internal static bool IsClothing(GameItem item) => item is { Category: "armor", Type: "clothing" };
    internal static bool IsCaster(GameItem item) => item is { Category: "weapon", Type: "magic-wand" or "spell-staff" };

    /// <summary>
    /// Whether a shop buys such a piece (<c>itemBelongsHere</c>, 322–327): the Blacksmith weapons (staffs and wands too), armour and
    /// shields, the Tailor clothing, the Apothecary potions, poisons and ingredients, the General Store all the rest. No shop
    /// buys runes (the Magic Tower does), key items, or what the game doesn't know.
    /// </summary>
    public static bool Takes(ShopKind shop, GameItem item)
    {
        if (!item.PlayerSellable || item.Category == "rune")
            return false;
        var takenBy = IsClothing(item) ? ShopKind.Tailor
            : item.Category is "weapon" or "armor" ? ShopKind.Blacksmith
            : item.Category == "ingredient" || item.Consumable?.Use is ItemConsumable.Potion or ItemConsumable.Poison ? ShopKind.Apothecary
            : ShopKind.General;
        return shop == takenBy;
    }

    /// <summary>
    /// What the hero can sell in a shop: each id once in the pack's order, with its copies but those the hero wears
    /// (<c>sellableEntries</c>) and those <paramref name="inUse"/> elsewhere: what lies before the cauldron
    /// (<see cref="Cauldron.Filled"/>, fault A 17).
    /// </summary>
    public IReadOnlyList<ShopEntry> SellableIn(ShopKind shop, ActorSheet hero, IReadOnlyCollection<string>? inUse = null) =>
        Sellable(hero, item => Takes(shop, item), inUse);

    /// <summary>The same for any buyer, by what they take (the runecarvers': <see cref="RuneTrade"/>).</summary>
    internal IReadOnlyList<ShopEntry> Sellable(ActorSheet hero, Func<GameItem, bool> takes, IReadOnlyCollection<string>? inUse)
    {
        var gear = hero.GearOrEmpty;
        var used = items.RequiredCounts(gear.Equipment).ToDictionary(needed => needed.Id, needed => needed.Count);
        foreach (var id in inUse ?? [])
            used[id] = used.GetValueOrDefault(id) + 1;
        return [.. gear.Items.GroupBy(id => id).Select(copies => new ShopEntry { Item = copies.Key, Quantity = copies.Count() - used.GetValueOrDefault(copies.Key) })
            .Where(entry => entry.Quantity > 0 && takes(items.GetOrUnavailable(entry.Item)))];
    }

    /// <summary>The same without the favourites: what "Sell all non-favorites" sells.</summary>
    public IReadOnlyList<ShopEntry> UnstarredIn(ShopKind shop, ActorSheet hero, IReadOnlyCollection<string>? inUse = null) =>
        [.. SellableIn(shop, hero, inUse).Where(entry => !hero.GearOrEmpty.Favourites.Contains(entry.Item))];

    /// <summary>
    /// Sells the entries asked for, no more of each than can be sold here: the first copies in the pack go, the purse is
    /// changed into the largest coins, and a favourite's star goes with its last copy (fault T 12).
    /// </summary>
    public Sale Sell(ShopKind shop, ActorSheet hero, IEnumerable<ShopEntry> wanted, TradeBonuses bonuses, IReadOnlyCollection<string>? inUse = null) =>
        Sold(SellableIn(shop, hero, inUse), hero, wanted, bonuses, "item", "Those items cannot be sold here.");

    /// <summary>The same of what any buyer takes, in their words.</summary>
    internal Sale Sold(IReadOnlyList<ShopEntry> sellable, ActorSheet hero, IEnumerable<ShopEntry> wanted, TradeBonuses bonuses, string noun, string nothing)
    {
        var there = sellable.ToDictionary(entry => entry.Item, entry => entry.Quantity);
        var sold = wanted.GroupBy(entry => entry.Item)
            .Select(entries => new ShopEntry { Item = entries.Key, Quantity = Math.Min(there.GetValueOrDefault(entries.Key), entries.Sum(entry => entry.Quantity)) })
            .Where(entry => entry.Quantity > 0).ToList();
        if (sold.Count == 0)
            return new(hero, 0, 0, nothing);
        var (count, silver) = (sold.Sum(entry => entry.Quantity), SilverFor(sold, bonuses));
        var gear = sold.Aggregate(hero.GearOrEmpty, (left, entry) => left.Without(entry.Item, entry.Quantity));
        return new(hero with { Gear = gear, Purse = ShopRules.Earn(hero.Purse, silver) }, count, silver,
            $"Sold {count} {noun}{(count == 1 ? "" : "s")} for {ShopRules.FormatPrice(silver)}.");
    }

    /// <summary>What these bring together, each at its <see cref="SalePriceOf"/>.</summary>
    internal double SilverFor(IEnumerable<ShopEntry> entries, TradeBonuses bonuses) =>
        entries.Sum(entry => entry.Quantity * SalePriceOf(items.GetOrUnavailable(entry.Item), bonuses));

    /// <summary>
    /// The question before a sale, or null when it is made at once: one rule for all shops (GM6-7). Asked before a favourite goes,
    /// one or many, and before many go with something rare or better among them.
    /// </summary>
    public string? QuestionBefore(ShopKind shop, ActorSheet hero, IReadOnlyList<ShopEntry> wanted, SaleScope scope, TradeBonuses bonuses)
    {
        if (!AsksBefore(hero, wanted, scope, out var starred))
            return null;
        var (count, price) = (wanted.Sum(entry => entry.Quantity), ShopRules.FormatPrice(SilverFor(wanted, bonuses)));
        var name = items.GetOrUnavailable(wanted[0].Item).Name;
        return (starred ? "This item is favorited. " : "") + scope switch
        {
            SaleScope.One => $"Sell {name} for {price}?",
            SaleScope.Row => $"Sell all {count} unequipped copies of {name} for {price}? Equipped copies will be kept.",
            _ => $"Sell all {count} non-favorited items to the {NameOf(shop)} for {price}? Favorites, equipped copies, and items this shop cannot buy will be kept.",
        };
    }

    /// <summary>Whether a sale is asked about (GM6-7), whoever buys, and whether a favourite is in it.</summary>
    internal bool AsksBefore(ActorSheet hero, IReadOnlyList<ShopEntry> wanted, SaleScope scope, out bool starred)
    {
        starred = wanted.Any(entry => hero.GearOrEmpty.Favourites.Contains(entry.Item));
        return starred || scope != SaleScope.One && wanted.Any(entry => IsRare(items.GetOrUnavailable(entry.Item)));
    }

    static bool IsRare(GameItem item) => StockRules.Rank(item.Rarity) >= StockRules.Rank("rare");

    /// <summary>
    /// Buys one of a shop's goods, named, not by its place (GM6-P4): one fewer on the shelf, one more at the pack's end; never put
    /// on. The goods given are those of now (<see cref="StockMaker.StockUp"/> first). A settlement's own offer takes its items, the
    /// first in the pack that aren't worn. What is <paramref name="always"/> there (the Apothecary's Health and Mana Potions,
    /// <see cref="StockMaker.AlwaysAtApothecary"/>) never gets fewer.
    /// </summary>
    public Purchase Buy(ShopKind shop, string settlement, string id, ActorSheet hero, ShopStocks stocks, TradeBonuses bonuses, IReadOnlyCollection<string>? always = null)
    {
        var item = items.GetOrUnavailable(id);
        var endless = always?.Contains(id) == true;
        var shelf = ShelfOf(stocks, settlement, shop);
        var place = shelf.ToList().FindIndex(entry => entry.Item == id);
        if (place < 0 && !endless || item.Unavailable)
            return Refused(PurchaseRefusal.NotThere, $"{item.Name} is no longer on the shelf.");
        if (!endless && shelf[place].Quantity <= 0)
            return Refused(PurchaseRefusal.SoldOut, $"{item.Name} is sold out.");
        var price = PriceLabelOf(item, bonuses);
        if (!CanPay(item, hero, bonuses))
            return item.ShopOffer is not null ? Refused(PurchaseRefusal.TooFewItems, $"This purchase requires {price}.")
                : Refused(PurchaseRefusal.TooFewCoins, $"You do not have enough coin for {(shop == ShopKind.Apothecary ? item.Name : "that purchase")}.");
        var paid = item.ShopOffer is { } offer
            ? hero with { Gear = hero.GearOrEmpty.Without(offer.CostItemId, (int)offer.CostQuantity) }
            : hero with { Purse = ShopRules.Spend(hero.Purse, PriceOf(item, bonuses))! };
        if (!endless)
            stocks = WithShelf(stocks, settlement, shop, [.. shelf.Select((entry, at) => at == place ? entry with { Quantity = entry.Quantity - 1 } : entry)]);
        return new(paid with { Gear = paid.GearOrEmpty.With(id) }, stocks, $"{item.Name} purchased for {price}.");

        Purchase Refused(PurchaseRefusal why, string message) => new(hero, stocks, message, why);
    }

    // The Apothecary's shelves are one here: her potions, then her ingredients.
    static IReadOnlyList<ShopEntry> ShelfOf(ShopStocks stocks, string settlement, ShopKind shop)
    {
        if (shop == ShopKind.Apothecary)
            return stocks.Apothecaries.GetValueOrDefault(settlement) is { } herbs ? [.. herbs.Potions, .. herbs.Ingredients] : [];
        var stock = stocks.Settlements.GetValueOrDefault(settlement);
        return shop switch
        {
            ShopKind.Blacksmith => stock?.Blacksmith,
            ShopKind.Tailor => stock?.Tailor,
            _ => stock?.General,
        } ?? [];
    }

    static ShopStocks WithShelf(ShopStocks stocks, string settlement, ShopKind shop, IReadOnlyList<ShopEntry> shelf)
    {
        if (shop == ShopKind.Apothecary)
        {
            var herbs = stocks.Apothecaries[settlement];
            return stocks.With(settlement, herbs with { Potions = [.. shelf.Take(herbs.Potions.Count)], Ingredients = [.. shelf.Skip(herbs.Potions.Count)] });
        }
        var stock = stocks.Settlements[settlement];
        return stocks.With(settlement, shop switch { ShopKind.Blacksmith => stock with { Blacksmith = shelf }, ShopKind.Tailor => stock with { Tailor = shelf }, _ => stock with { General = shelf } });
    }

    /// <summary>A shop's name as its texts have it.</summary>
    public static string NameOf(ShopKind shop) => shop switch
    {
        ShopKind.Blacksmith => "Blacksmith",
        ShopKind.Tailor => "Tailor",
        ShopKind.General => "General Store",
        _ => "Apothecary",
    };
}
