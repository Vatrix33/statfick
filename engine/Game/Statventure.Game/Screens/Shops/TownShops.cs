using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Game.Data.Magic;
using Statventure.Game.Data.Races;
using Statventure.Game.Data.Shops;
using Statventure.Game.Data.World;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Settings;
using Statventure.Packs;

namespace Statventure.Game.Screens.Shops;

/// <summary>A settlement the hero can shop in: what the shops' rules need of it, and its name.</summary>
public sealed record ShopPlace(ShopSettlement Settlement, string Name)
{
    /// <summary>
    /// What its shops' rooms are built of (GM6-111): the family of their pictures, which the settlement's region names (GM4 reads it from the
    /// region's record and gives it here). One that has no pictures shows the usual ones.
    /// </summary>
    public string RoomFamily { get; init; } = ShopRooms.Family;

    /// <summary>Its inn, as the rules of resting need it.</summary>
    public RestPlace Inn => new(Name, Settlement.CastleCity);

    /// <summary>
    /// The settlement the hero of <paramref name="world"/> stands in, or null: they stand in none, or in one that doesn't let them in. For
    /// <see cref="TownShops.Place"/>, which the map's steps set (GM4 step D1): until then the shops open in Dev Mode only.
    /// </summary>
    /// <param name="classes">The ids of the hero's classes; null: none.</param>
    public static ShopPlace? Of(Continent continent, WorldState world, IReadOnlySet<string>? classes = null) =>
        continent.GroundAt(world.Standing(), classes: classes) is { Zone.Kind: ContinentZoneKind.Town, Place: { } place } ground
            ? new(new(place.Id, ground.Region.Id, place.Kind == WorldNames.CastleCity, Vampiric: place.Access is { Class: "vampire" }), place.Name) : null;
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

    /// <summary>The hero's look; none before it is chosen.</summary>
    public LookHero? Look { get; init; }

    /// <summary>The Apothecary's own rules: recipes and brewing.</summary>
    public AlchemyRules Alchemy { get; } = new(Pack.Items);
}

/// <summary>
/// The shops of the settlement the hero is in, behind every shop's window (GM6 step B2; Docs/Game/Towns.md, "How it works"):
/// where the hero is, the hour, the goods on the shelves, and buying and selling for the open character by
/// <see cref="TradeRules"/> and <see cref="StockMaker"/>. One for all the windows, so that they share the goods.
/// <para>
/// The save has the goods and the rest of <see cref="State"/>, the hour a character is opened at and the carriage. What later milestones give:
/// the place, the running clock and whether something keeps the hero from trading (<see cref="Place"/>, <see cref="Minutes"/>,
/// <see cref="Busy"/>: GM4, GM5). The classes' prices (GM8) and the companions' Treasure Seekers (GM11) come in <see cref="InventoryState.Bonuses"/>,
/// for the pack's details too; the companions' gear on the anvil is <see cref="Companions"/>' (GM11).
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

    public TownShops() => Rooms = new(this);

    /// <summary>The painted rooms behind the shops' windows.</summary>
    internal TownRooms Rooms { get; }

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

    /// <summary>The companions, whose gear the anvil takes too; none: the hero goes alone.</summary>
    public ICompanionGear? Companions { get; set; }

    /// <summary>What the save keeps of the towns (<see cref="Data.Saves.SaveGame.Towns"/>): the goods, the recipes learned, and the counts of what was sold, brewed and reforged.</summary>
    public TownState State { get; internal set; } = new();

    /// <summary>Whether what is being saved is only goods the open window shows already: it needn't be drawn again.</summary>
    internal bool SavesGoods { get; private set; }

    /// <summary>How often this character had something reforged (GM6-11).</summary>
    public ReforgeCounts Reforged
    {
        get => State.Reforged;
        internal set => State = State.With(value);
    }

    /// <summary>The goods of the shops looked into.</summary>
    public ShopStocks Stocks
    {
        get => State.Stocks;
        internal set => State = State with { Stocks = value };
    }

    /// <summary>The recipes the hero learned, in the order they were bought (those known from the start aren't among them).</summary>
    public IReadOnlyList<string> Learned
    {
        get => State.Recipes;
        internal set => State = State with { Recipes = value };
    }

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
        parts.Session.Opened += () =>
        {
            var save = parts.Session.Current!;
            State = save.Towns ?? new();
            // (Not the last one's: who has no world sets out.)
            _minutes = save.World?.Minute ?? FirstMinute;
        };
        parts.Settings.Changed += key =>
        {
            if (key == SettingKey.DevMode)
                Changed?.Invoke();
        };
        Rooms.Attach(parts);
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
            _rules = rules = (data, items, items.Context(SheetContext.Plain.WithRaces(RaceCatalogue.Load(data))), new(items), new(items, ShopGoods.Of(items.Catalogue, SpellCatalogue.Read(data))));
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
            SettlementName = (_, id) => id == place.Settlement.Id ? place.Name : null,
        };
        return new(Bonuses is { } given ? pack with { Bonuses = given } : pack, rules.Trade) { Look = _parts.Session.Current.Look };
    }

    /// <summary>The hero's coins as the log names them when a shop opens: "the purse 98 Platinum · 39 Gold" (the end-to-end run reckons with them).</summary>
    internal string PurseSaid => $"the purse {ShopRules.FormatPrice(ShopRules.WalletValue(_parts!.Session.Current!.Hero.Purse))}";

    /// <summary>Puts the goods of now on the shelves here; whether they are new ones.</summary>
    internal bool StockUp()
    {
        if (Look() is not { } state || Rules() is not { } rules)
            return false;
        return Keep(rules.Stock.StockUp(Stocks, Place!.Settlement, state.Hero.Level, Minutes, _parts!.Random.Next), rules.Stock.Settings);
    }

    /// <summary>The same for the Apothecary here, whose goods are made apart from the other shops'; her recipes are ones the hero doesn't know.</summary>
    internal bool StockUpApothecary()
    {
        if (Look() is not { } state || Rules() is not { } rules)
            return false;
        return Keep(rules.Stock.StockUpApothecary(Stocks, Place!.Settlement, state.Hero.Level, state.Alchemy.Known(Learned), Minutes, _parts!.Random.Next), rules.Stock.Settings);
    }

    /// <summary>Keeps the goods as they are now; whether there are new ones, with which the last window's of every settlement go.</summary>
    bool Keep(ShopStocks stocks, StockSettings settings)
    {
        if (ReferenceEquals(stocks, Stocks))
            return false;
        Stocks = stocks.Current(Minutes, settings.WindowMinutes);
        // New goods are saved though nothing was bought, or the next start would draw others (fault T 1): after the window that wanted them is drawn.
        _parts!.Ui.Document.QueueMicrotask(SaveGoods);
        return true;
    }

    void SaveGoods()
    {
        if (_parts!.Session.Current is not { } save || State == (save.Towns ?? new()))
            return;
        SavesGoods = true;
        try
        {
            _parts.Session.Change(now => now with { Towns = State });
        }
        finally
        {
            SavesGoods = false;
        }
    }

    /// <summary>What the Apothecary here has besides <see cref="AlwaysAtApothecary"/>, as it was last stocked up.</summary>
    internal ApothecaryStock Herbs => Place is { } place && Stocks.Apothecaries.TryGetValue(place.Settlement.Id, out var stock) ? stock : new();

    /// <summary>The Health and Mana Potions she always has for this hero.</summary>
    internal IReadOnlyList<string> AlwaysAtApothecary => Look() is { } state && Rules() is { } rules ? rules.Stock.AlwaysAtApothecary(state.Hero.Level) : [];

    /// <summary>How many kinds of the region's rarer ingredients she has (GM6-14).</summary>
    internal int RarerIngredients => Rules()?.Stock.RarerIngredients(Herbs) ?? 0;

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
        var hers = shop == ShopKind.Apothecary;
        if (hers)
            StockUpApothecary();
        else
            StockUp();
        if (Look() is not { } state)
            return null;
        var purchase = state.Rules.Buy(shop, Place!.Settlement.Id, id, state.Hero, Stocks, state.Bonuses, hers ? AlwaysAtApothecary : null);
        if (purchase.Refusal is null)
        {
            Stocks = purchase.Stocks;
            Keep(purchase.Hero);
        }
        return purchase;
    }

    /// <summary>Sells what is asked for, as much of it as is there but for what is <paramref name="inUse"/> (it lies before the cauldron); null when the hero can't trade.</summary>
    internal Sale? Sell(ShopKind shop, IReadOnlyList<ShopEntry> wanted, IReadOnlyCollection<string>? inUse = null)
    {
        if (Look() is not { } state)
            return null;
        var sale = state.Rules.Sell(shop, state.Hero, wanted, state.Bonuses, inUse);
        if (sale.Count > 0)
        {
            State = State with { ItemsSold = State.ItemsSold + sale.Count };
            Keep(sale.Hero);
        }
        return sale;
    }

    /// <summary>Buys a recipe the Apothecary offers now; null when the hero can't trade.</summary>
    internal Lesson? Learn(string recipe)
    {
        StockUpApothecary();
        if (Look() is not { } state)
            return null;
        var lesson = state.Alchemy.Learn(Place!.Settlement.Id, recipe, state.Hero, Learned, Stocks, state.Bonuses);
        if (lesson.Refusal is null)
        {
            Learned = lesson.Learned;
            Keep(lesson.Hero);
        }
        return lesson;
    }

    /// <summary>Whether the carriage can be bought here and now, and whether the hero has the coins for it. Without a world there is none to drive it in.</summary>
    internal CarriageOffer CarriageNow() =>
        _parts?.Session.Current?.World is not { } world ? CarriageOffer.NotSoldYet
        : world.Carriage is not null ? CarriageOffer.Owned
        : Look() is not { } state || ShopRules.WalletValue(state.Hero.Purse) < TradeRules.CarriagePrice ? CarriageOffer.TooFewCoins
        : CarriageOffer.ForSale;

    /// <summary>Buys the horse carriage, not driven yet: what is paid and what is got are saved in one. False when it isn't for sale to this hero.</summary>
    internal bool BuyCarriage()
    {
        if (CarriageNow() != CarriageOffer.ForSale || Look() is not { } state)
            return false;
        Keep(state.Hero with { Purse = ShopRules.Spend(state.Hero.Purse, TradeRules.CarriagePrice)! }, world => world with { Carriage = new() });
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

    /// <summary>Keeps the hero as a brew left them, and counts the potion.</summary>
    internal void Keep(Brewing brewing)
    {
        State = State with { PotionsBrewed = State.PotionsBrewed + 1 };
        Keep(brewing.Hero);
    }

    /// <summary>The hero and the towns after a purchase, a sale, a brew or a reforge, saved in one; HP and Mana no higher than a worn piece's new parts let them be.</summary>
    /// <param name="change">What changes in the world with it.</param>
    internal void Keep(ActorSheet hero, Func<WorldState, WorldState>? change = null) => _parts!.Session.Change(save => save with
    {
        Hero = Look() is { } state ? ActorRules.Settle(hero, state.Pack.Context) : hero,
        World = change is not null && save.World is { } world ? change(world) : save.World,
        Towns = State,
    });
}

/// <summary>What the General Store's carriage row says.</summary>
enum CarriageOffer { ForSale, TooFewCoins, Owned, NotSoldYet }
