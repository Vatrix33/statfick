using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Shops;

/// <summary>A place with a rune circle: a castle city's Magic Tower, or the Institute of Magic on Mirrormere's lake.</summary>
public enum MagicPlace { Tower, Institute }

/// <summary>
/// The runecarvers at work (GM7 step A18; Docs/Game/Magic.md, "How it works"; the old <c>magic-tower.js</c> 139–259): runes bought and
/// sold at the Magic Tower, fitted into a piece and taken out of it there and, a fifth cheaper, at the Institute, which sells no
/// runes and buys none (R9). Which rune goes beside which is <see cref="ForgeRules.RuneConflict"/>'s. Pure, as
/// <see cref="TradeRules"/>: a hero in, the hero after it out, the very same when nothing was done. What lies in the circle and which runes
/// are placed there is the window's. Runes are named by their items ("rune-cinder"). Whether anything may be done now (no battle, no
/// encounter waiting, not on the way) is the caller's.
/// </summary>
public sealed class RuneTrade(ItemRules items, MagicPlace place)
{
    /// <summary>What the Institute takes for fitting and for taking out, of the Tower's price (R9).</summary>
    public const double InstituteFactor = 0.8;

    readonly TradeRules _counter = new(items);

    ForgeRules Forge => items.Forge;

    // ---------- Buying and selling: the Magic Tower alone ----------

    /// <summary>
    /// The runes this place sells, in the runes' order: at the Tower every one a piece could keep (<see cref="ForgeRules.CanBeInAnId"/>:
    /// all of the game's), without end; at the Institute none.
    /// </summary>
    public IReadOnlyList<string> ForSale => place == MagicPlace.Tower ? [.. Forge.RuneIds.Where(Forge.CanBeInAnId).Select(rune => Forge.RuneItemId(rune)!)] : [];

    /// <summary>Buys one rune, which goes to the pack's end; or changes nothing and says why.</summary>
    public RunePurchase Buy(string id, ActorSheet hero, TradeBonuses bonuses)
    {
        var rune = items.GetOrUnavailable(id);
        if (!ForSale.Contains(id))
            return new(hero, $"{rune.Name} is no longer on the shelf.", PurchaseRefusal.NotThere);
        var price = TradeRules.PriceOf(rune, bonuses);
        if (ShopRules.Spend(hero.Purse, price) is not { } purse)
            return new(hero, $"{rune.Name} costs {ShopRules.FormatPrice(price)}.", PurchaseRefusal.TooFewCoins);
        return new(hero with { Purse = purse, Gear = hero.GearOrEmpty.With(id) },
            $"{rune.Name} bought for {ShopRules.FormatPrice(price)}. It waits in your pack until it is fitted.");
    }

    /// <summary>
    /// The runes the hero can sell here, each once in the pack's order with its copies, but those <paramref name="placed"/> in the circle:
    /// they are still in the pack and count as used, as before the cauldron (W 12). What each brings is
    /// <see cref="TradeRules.SalePriceOf"/>, as in every shop (GM6-5).
    /// </summary>
    public IReadOnlyList<ShopEntry> Sellable(ActorSheet hero, IReadOnlyCollection<string>? placed = null) =>
        place == MagicPlace.Tower ? _counter.Sellable(hero, item => item.Category == "rune", placed) : [];

    /// <summary>The same without the favourites: what "Sell all non-favorites" sells.</summary>
    public IReadOnlyList<ShopEntry> Unstarred(ActorSheet hero, IReadOnlyCollection<string>? placed = null) =>
        [.. Sellable(hero, placed).Where(entry => !hero.GearOrEmpty.Favourites.Contains(entry.Item))];

    /// <summary>Sells the runes asked for, no more of each than can be sold here, as <see cref="TradeRules.Sell"/> does.</summary>
    public Sale Sell(ActorSheet hero, IEnumerable<ShopEntry> wanted, TradeBonuses bonuses, IReadOnlyCollection<string>? placed = null) =>
        _counter.Sold(Sellable(hero, placed), hero, wanted, bonuses, "rune", "Those runes cannot be sold.");

    /// <summary>
    /// The question before a sale, or null when it is made at once: when it is asked is every shop's rule (GM6-7, GM6-27; the old Tower
    /// asked before "Sell all" only, always). The words are the Tower's own, and GM6-27's for one favourite; one rune is called one (W 26).
    /// </summary>
    public string? QuestionBefore(ActorSheet hero, IReadOnlyList<ShopEntry> wanted, SaleScope scope, TradeBonuses bonuses)
    {
        if (!_counter.AsksBefore(hero, wanted, scope, out var starred))
            return null;
        var (count, price) = (wanted.Sum(entry => entry.Quantity), ShopRules.FormatPrice(_counter.SilverFor(wanted, bonuses)));
        var name = items.GetOrUnavailable(wanted[0].Item).Name;
        return scope switch
        {
            SaleScope.One => $"This item is favorited. Sell {name} for {price}?",
            SaleScope.Row => $"{(starred ? "This rune is favorited. " : "")}Sell {(count == 1 ? name : $"all {count} copies of {name}")} for {price}?",
            _ => $"Sell {(count == 1 ? "1 non-favorited rune" : $"all {count} non-favorited runes")} for {price}? Favorites are kept.",
        };
    }

    // ---------- The rune circle ----------

    ForgeSpec? SpecOf(string id) => items.Get(id)?.ForgedSpec;

    /// <summary>
    /// What can lie in the circle: the pack's pieces with a rune slot, filled or not, in its order. Every worn copy is an entry of its own,
    /// before the spare ones, which share one (GM6-10, GM6-19), so that exactly the chosen one changes (W 3).
    /// </summary>
    public IReadOnlyList<RunePiece> Pieces(ActorSheet hero) =>
        [.. PieceCopies.InPack(items, hero.GearOrEmpty, id => SpecOf(id) is { Slots: > 0 }).Select(copy => new RunePiece(copy.Id, copy.Slot, copy.Count))];

    // The entry for this copy as it is now; none when it is gone.
    RunePiece? Find(ActorSheet hero, RunePiece piece) => Pieces(hero).FirstOrDefault(one => (one.Id, one.Slot) == (piece.Id, piece.Slot));

    /// <summary>
    /// The hero's runes for a piece beside those already <paramref name="placed"/> there, in the runes' order: how many are left, what
    /// fitting one costs here (W 7), and why it can't go in, or "". A masterwork's fixed rune counts too (W 13).
    /// </summary>
    public IReadOnlyList<RuneChoice> Choices(ActorSheet hero, string piece, IReadOnlyCollection<string> placed)
    {
        if (SpecOf(piece) is not { } spec)
            return [];
        var filled = spec with { Runes = [.. spec.Runes, .. placed.Select(Forge.RuneOfItem).OfType<string>()] };
        return [.. from rune in Forge.RuneIds
                   let id = Forge.RuneItemId(rune)!
                   let left = hero.GearOrEmpty.Count(id) - placed.Count(other => other == id)
                   where left > 0
                   select new RuneChoice(id, left, FitPrice([id]), Forge.RuneConflict(filled, rune))];
    }

    double Priced(double silver) => JsNumbers.Round(silver * (place == MagicPlace.Institute ? InstituteFactor : 1));

    /// <summary>What fitting these runes costs here, in silver: a quarter of each one's price.</summary>
    public double FitPrice(IEnumerable<string> runes) => Priced(runes.Select(Forge.RuneOfItem).OfType<string>().Sum(Forge.RuneFitPrice));

    /// <summary>What taking all runes out of a piece costs here, in silver: three times each one's price. A fixed rune isn't among them.</summary>
    public double RemovalPrice(string piece) => Priced(SpecOf(piece)?.Runes.Sum(Forge.RuneRemovalPrice) ?? 0);

    /// <summary>
    /// Fits these runes of the pack into the piece and pays for it, all or none; a favourite one without a question, its star gone with
    /// its last copy (W 11). The runes then stand in the runes' order, whatever slot they were placed in (W 14).
    /// </summary>
    public RuneWork Fit(ActorSheet hero, RunePiece piece, IReadOnlyList<string> runes)
    {
        if (Find(hero, piece) is null)
            return Gone(hero);
        if (runes.Count == 0)
            return Refused(hero, piece, "");
        var made = runes.Aggregate((string?)piece.Id, (id, rune) => id is null || Forge.RuneOfItem(rune) is not { } own ? null : Forge.WithRune(id, own));
        // No rune goes into a piece twice, so one of each is enough.
        if (made is null || !runes.All(hero.GearOrEmpty.Items.Contains))
            return Refused(hero, piece, "Those runes no longer fit.");
        var price = FitPrice(runes);
        if (ShopRules.Spend(hero.Purse, price) is not { } purse)
            return Refused(hero, piece, $"Fitting costs {ShopRules.FormatPrice(price)}.");
        var gear = PieceCopies.Replaced(items, runes.Aggregate(hero.GearOrEmpty, (left, rune) => left.Without(rune)), piece.Id, piece.Slot, made);
        return Done(hero with { Purse = purse, Gear = gear }, piece with { Id = made }, runes.Count,
            $"{runes.Count} {(runes.Count == 1 ? "rune" : "runes")} fitted for {ShopRules.FormatPrice(price)}. It is now the {items.GetOrUnavailable(made).Name}.");
    }

    /// <summary>The question before a piece's runes are taken out, which is always asked; one rune is called one (W 26).</summary>
    public string QuestionBeforeTakingOut(string piece)
    {
        var count = SpecOf(piece)?.Runes.Count ?? 0;
        return $"Remove {(count == 1 ? "1 rune" : $"all {count} runes")} from the {items.GetOrUnavailable(piece).Name} for {ShopRules.FormatPrice(RemovalPrice(piece))}? "
            + $"The {(count == 1 ? "rune returns" : "runes return")} to your pack.";
    }

    /// <summary>Takes all runes out of the piece at once and pays for it: they go to the pack's end. Fixed ones stay.</summary>
    public RuneWork TakeOut(ActorSheet hero, RunePiece piece)
    {
        if (Find(hero, piece) is null)
            return Gone(hero);
        var runes = SpecOf(piece.Id)!.Runes;
        if (runes.Count == 0)
            return Refused(hero, piece, "");
        var price = RemovalPrice(piece.Id);
        if (ShopRules.Spend(hero.Purse, price) is not { } purse)
            return Refused(hero, piece, $"Removing {(runes.Count == 1 ? "this rune" : "these runes")} costs {ShopRules.FormatPrice(price)}.");
        var made = runes.Aggregate(piece.Id, (id, rune) => Forge.WithoutRune(id, rune)!);
        var gear = runes.Aggregate(PieceCopies.Replaced(items, hero.GearOrEmpty, piece.Id, piece.Slot, made), (pack, rune) => pack.With(Forge.RuneItemId(rune)!));
        return Done(hero with { Purse = purse, Gear = gear }, piece with { Id = made }, runes.Count,
            $"{(runes.Count == 1 ? "1 rune was" : $"{runes.Count} runes were")} removed for {ShopRules.FormatPrice(price)} and returned to your pack.");
    }

    static RuneWork Gone(ActorSheet hero) => new(hero, null, 0, "That piece is no longer there.", false);

    RuneWork Refused(ActorSheet hero, RunePiece piece, string why) => new(hero, Find(hero, piece), 0, why, false);

    RuneWork Done(ActorSheet hero, RunePiece piece, int runes, string message) => new(hero, Find(hero, piece), runes, message, true);
}

/// <summary>
/// A piece that can lie in the rune circle: its id, the slot it is worn in (none for the spare copies, the primary hand for a two-handed
/// weapon), and how many copies the entry stands for.
/// </summary>
public sealed record RunePiece(string Id, EquipmentSlot? Slot, int Count);

/// <summary>A rune the hero has for a piece: how many are left to place, what fitting one costs, and why it can't go in, or "".</summary>
public sealed record RuneChoice(string Id, int Count, double Price, string Reason);

/// <summary>A rune bought: the hero after it (the very same when it was refused), and what the runecarvers say.</summary>
public sealed record RunePurchase(ActorSheet Hero, string Message, PurchaseRefusal? Refusal = null);

/// <summary>
/// Runes fitted or taken out: the hero after it (the very same when nothing was done), the piece as it is now (none when it was gone), how
/// many runes went in or out, what the runecarvers say ("" where there was nothing to do), and whether it was done.
/// </summary>
public sealed record RuneWork(ActorSheet Hero, RunePiece? Piece, int Runes, string Message, bool Success);
