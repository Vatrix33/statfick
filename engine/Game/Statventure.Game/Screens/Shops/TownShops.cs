using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Races;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Settings;
using Statventure.Packs;

namespace Statventure.Game.Screens.Shops;

/// <summary>A settlement the hero can shop in: what the shops' rules need of it, and its name.</summary>
public sealed record ShopPlace(ShopSettlement Settlement, string Name);

/// <summary>
/// The horse carriage as the General Store needs it (GM4 step B3 keeps whether the hero owns one, and gives this): bought
/// once, by <see cref="Own"/> when it is paid for.
/// </summary>
public interface ICarriage
{
    bool Owned { get; }

    void Own();
}

/// <summary>
/// The companions as the anvil needs them (GM11 makes them, and gives this): their names and gear, and
/// <see cref="Keep"/> for their gear as a reforge leaves it.
/// </summary>
public interface ICompanionGear
{
    IReadOnlyList<GearOwner> Now { get; }

    void Keep(IReadOnlyList<GearOwner> companions);
}

/// <summary>What one look at the shops goes by: the hero, the rules and the hero's own prices.</summary>
sealed record ShopState(InventoryState Pack, TradeRules Rules)
{
    public ItemRules Items => Pack.Items;
    public ActorSheet Hero => Pack.Hero;
    public TradeBonuses Bonuses => Pack.Bonuses;
}

/// <summary>
/// The shops of the settlement the hero is in, behind every shop's window (GM6 step B2; Docs/Game/Towns.md, "How it works"):
/// where the hero is, the hour, the goods on the shelves, and buying and selling for the open character by
/// <see cref="TradeRules"/> and <see cref="StockMaker"/>. One for all the windows, so that they share the goods.
/// <para>
/// What later milestones give: the place, the clock, the carriage and whether something keeps the hero from trading
/// (<see cref="Place"/>, <see cref="Minutes"/>, <see cref="Carriage"/>, <see cref="Busy"/>: GM4, GM5); the goods and the counts of
/// what was sold and reforged in the save (step A8: until then they last as long as the character is open). The classes' prices (GM8)
/// and the companions' Treasure Seekers (GM11) come in <see cref="InventoryState.Bonuses"/>, for the pack's details too; the
/// companions' gear on the anvil is <see cref="Companions"/>' (GM11).
/// </para>
/// </summary>
public sealed class TownShops
{
    /// <summary>Where Dev Mode shops while there is no map: a castle city that isn't in the world.</summary>
    public static ShopPlace MadeUp { get; } = new(new("made-up", "", CastleCity: true), "Nowhere");

    /// <summary>The hour a new hero sets out at: day 1, 08:00.</summary>
    public const double FirstMinute = 480;

    GameParts? _parts;
    ShopPlace? _place;
    double _minutes = FirstMinute;
    Func<bool> _busy = () => false;
    (VirtualFileSystem Data, ItemRules Items, SheetContext Context, TradeRules Trade, StockMaker Stock)? _rules;

    /// <summary>The settlement the hero is in, or null on the way; in Dev Mode <see cref="MadeUp"/> then.</summary>
    public ShopPlace? Place
    {
        get => _place ?? (_parts is { Settings.DevMode: true } ? MadeUp : null);
        set
        {
            _place = value;
            Changed?.Invoke();
        }
    }

    /// <summary>The game's clock, in minutes since day 1 began.</summary>
    public double Minutes
    {
        get => _minutes;
        set
        {
            _minutes = value;
            Changed?.Invoke();
        }
    }

    /// <summary>Whether a battle, a waiting encounter or a journey keeps the hero from trading.</summary>
    public Func<bool> Busy
    {
        get => _busy;
        set
        {
            _busy = value;
            Changed?.Invoke();
        }
    }

    /// <summary>The carriage's state; none: it can't be bought yet.</summary>
    public ICarriage? Carriage { get; set; }

    /// <summary>The companions, whose gear the anvil takes too; none: the hero goes alone.</summary>
    public ICompanionGear? Companions { get; set; }

    /// <summary>How often this character had something reforged (GM6-11).</summary>
    public ReforgeCounts Reforged { get; internal set; }

    /// <summary>The goods of the shops looked into since the character was opened.</summary>
    public ShopStocks Stocks { get; internal set; } = new();

    /// <summary>What changes prices, for a test that wants a class's before there are any (GM8); none: the hero's own.</summary>
    internal TradeBonuses? Bonuses { get; set; }

    /// <summary>The place, the clock or the lock changed: an open window looks again.</summary>
    public event Action? Changed;

    /// <summary>Whether the hero may trade now: one lock for buying and selling (fault T 11).</summary>
    public bool MayTrade => _parts?.Session.Current is not null && Place is not null && !Busy();

    /// <summary>Called by each window as it is attached.</summary>
    internal void Attach(GameParts parts)
    {
        if (_parts is not null)
            return;
        _parts = parts;
        parts.Session.Opened += () => (Stocks, Reforged) = (new(), default);
        parts.Settings.Changed += key =>
        {
            if (key == SettingKey.DevMode)
                Changed?.Invoke();
        };
    }

    /// <summary>The rules on the game's data, read once (none without it).</summary>
    (ItemRules Items, SheetContext Context, TradeRules Trade, StockMaker Stock)? Rules()
    {
        if (_parts!.Ui.Document.Files is not { } data)
            return null;
        if (_rules is not { } rules || !ReferenceEquals(rules.Data, data))
        {
            if (ItemRules.Read(data) is not { } items)
            {
                Log.Info("Shops", "the game's items can't be read: the shops are shut");
                return null;
            }
            _rules = rules = (data, items, items.Context(SheetContext.Plain.WithRaces(RaceCatalogue.Load(data))), new(items), new(items, ShopGoods.Of(items.Catalogue)));
        }
        return (rules.Items, rules.Context, rules.Trade, rules.Stock);
    }

    /// <summary>What the windows write their lists from; null when the hero can't trade now.</summary>
    internal ShopState? Look()
    {
        if (!MayTrade || Rules() is not { } rules)
            return null;
        var hero = _parts!.Session.Current!.Hero;
        var place = Place!;
        var pack = new InventoryState(rules.Items, hero, rules.Context, _parts.Settings.DevMode)
        {
            ArtifactBadgeOnce = true,
            SettlementName = (_, id) => id == place.Settlement.Id ? place.Name : null,
        };
        return new(Bonuses is { } given ? pack with { Bonuses = given } : pack, rules.Trade);
    }

    /// <summary>Puts the goods of now on the shelves here; whether they are new ones.</summary>
    internal bool StockUp()
    {
        if (Look() is not { } state || Rules() is not { } rules)
            return false;
        var before = Stocks;
        Stocks = rules.Stock.StockUp(Stocks, Place!.Settlement, state.Hero.Level, Minutes, _parts!.Random.Next);
        return !ReferenceEquals(before, Stocks);
    }

    /// <summary>What lies on the shelf of a shop here, as it was last stocked up.</summary>
    internal IReadOnlyList<ShopEntry> ShelfOf(ShopKind shop)
    {
        var stock = Place is { } place ? Stocks.Settlements.GetValueOrDefault(place.Settlement.Id) : null;
        return shop switch
        {
            ShopKind.Blacksmith => stock?.Blacksmith,
            ShopKind.Tailor => stock?.Tailor,
            ShopKind.General => stock?.General,
            _ => null,
        } ?? [];
    }

    /// <summary>How long until the next goods come, in minutes of the game's clock.</summary>
    internal double MinutesToNextGoods => StockRules.NextGoodsAt(Minutes, Rules()?.Stock.Settings.WindowMinutes ?? StockRules.WindowMinutes) - Minutes;

    /// <summary>Buys one piece, of the goods of now (GM6-P4); null when the hero can't trade.</summary>
    internal Purchase? Buy(ShopKind shop, string id)
    {
        StockUp();
        if (Look() is not { } state)
            return null;
        var purchase = state.Rules.Buy(shop, Place!.Settlement.Id, id, state.Hero, Stocks, state.Bonuses);
        if (purchase.Refusal is null)
        {
            Stocks = purchase.Stocks;
            Keep(purchase.Hero);
        }
        return purchase;
    }

    /// <summary>Sells what is asked for, as much of it as is there; null when the hero can't trade.</summary>
    internal Sale? Sell(ShopKind shop, IReadOnlyList<ShopEntry> wanted)
    {
        if (Look() is not { } state)
            return null;
        var sale = state.Rules.Sell(shop, state.Hero, wanted, state.Bonuses);
        if (sale.Count > 0)
            Keep(sale.Hero);
        return sale;
    }

    /// <summary>Whether the carriage can be bought here and now, and whether the hero has the coins for it.</summary>
    internal CarriageOffer CarriageNow() =>
        Carriage is not { } carriage ? CarriageOffer.NotSoldYet
        : carriage.Owned ? CarriageOffer.Owned
        : Look() is not { } state || ShopRules.WalletValue(state.Hero.Purse) < TradeRules.CarriagePrice ? CarriageOffer.TooFewCoins
        : CarriageOffer.ForSale;

    /// <summary>Buys the horse carriage; false when it isn't for sale to this hero.</summary>
    internal bool BuyCarriage()
    {
        if (CarriageNow() != CarriageOffer.ForSale || Look() is not { } state)
            return false;
        Keep(state.Hero with { Purse = ShopRules.Spend(state.Hero.Purse, TradeRules.CarriagePrice)! });
        Carriage!.Own();
        return true;
    }

    /// <summary>Whom the anvil works for; null when the hero can't trade now.</summary>
    internal AnvilParty? Party() => Look() is { } state ? new(state.Hero.Purse, state.Hero.GearOrEmpty, Companions?.Now ?? [], Reforged) : null;

    /// <summary>Keeps everything as a reforge left it; the hero last, for that saves and an open window looks again.</summary>
    internal void Keep(AnvilParty party)
    {
        Reforged = party.Counts;
        Companions?.Keep(party.Companions);
        Keep(Look()!.Hero with { Purse = party.Purse, Gear = party.Gear });
    }

    void Keep(ActorSheet hero) => _parts!.Session.Change(save => save with { Hero = hero });
}

/// <summary>What the General Store's carriage row says.</summary>
enum CarriageOffer { ForSale, TooFewCoins, Owned, NotSoldYet }
