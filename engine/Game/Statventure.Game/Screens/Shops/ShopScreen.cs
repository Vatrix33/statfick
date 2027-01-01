using Statventure.Core;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Shops;

/// <summary>
/// The Blacksmith's, the Tailor's and the General Store's window (GM6 step B2; Docs/Game/Towns.md, "How it works"; the old
/// <c>shop.js</c>): Buy and Sell over <see cref="TownShops"/> in a <see cref="ShopFrame"/>, and Reforge at the first two's
/// anvils (<see cref="AnvilTab"/>, step B3), opened by
/// <c>open-shop &lt;blacksmith|tailor|general&gt;</c>, which the map's buttons run (GM4); without a map only Dev Mode can. A
/// purchase takes what was shown (GM6-P4), a sale asks when the rule says so (GM6-7), and goods that change while the
/// window is open are shown at once and said (GM6-3). The window shuts when the hero can't trade here any more.
/// </summary>
public sealed class ShopScreen(TownShops towns) : IGameScreen
{
    /// <summary>The command that opens a shop, by its kind.</summary>
    public const string OpenCommand = "open-shop";

    /// <summary>The shops' windows' sheet in <c>ui.pak</c>.</summary>
    public const string Stylesheet = "ui/styles/shop";

    const string BuyTab = "buy", SellTab = "sell", ReforgeTab = "reforge";

    static readonly IReadOnlyDictionary<string, ShopKind> Kinds = new Dictionary<string, ShopKind>
        { ["blacksmith"] = ShopKind.Blacksmith, ["tailor"] = ShopKind.Tailor, ["general"] = ShopKind.General };

    GameParts? _parts;
    ShopFrame? _frame;
    AnvilTab? _anvil;
    UiElement? _bulk;
    ShopKind _kind = ShopKind.General;
    ShopPlace? _place;

    public ShopScreen() : this(new TownShops())
    {
    }

    /// <summary>The shops behind the window: the game says there what keeps the hero from trading.</summary>
    internal TownShops Towns => towns;

    /// <summary>The window, once attached (for the tests).</summary>
    internal ShopFrame Frame => _frame ?? throw new InvalidOperationException("the screen isn't attached");

    /// <summary>The item pictures (GM3-P36): none until the live views; a test's own.</summary>
    internal IItemViews Views
    {
        get => Frame.Views;
        set => Frame.Views = value;
    }

    /// <summary>The anvil's pictures: none until the live views; a test's own.</summary>
    internal IFixtureViews Fixtures
    {
        get => Frame.Fixtures;
        set => Frame.Fixtures = value;
    }

    public bool IsOpen => _frame is { IsOpen: true };

    public void Attach(GameParts parts)
    {
        _parts = parts;
        towns.Attach(parts);
        // The details are the inventory's, their pictures' boxes too.
        parts.Ui.UseStylesheet(InventoryScreen.Stylesheet);
        parts.Ui.UseStylesheet(Stylesheet);
        var frame = _frame = new ShopFrame(parts.Ui, towns.Rooms, "shop", "Close shop", "Choose whether to buy or sell", [new(BuyTab, "Buy"), new(SellTab, "Sell"), new(ReforgeTab, "Reforge")]);
        _anvil = new AnvilTab(parts.Ui, frame, towns, (message, done) => Answer(message, done));
        _bulk = Markup.Element("""<button class="shop-bulk-sell" id="shop-sell-unfavorited" type="button" hidden></button>""");
        frame.Toolbar.Append(_bulk);
        _bulk.AddEventListener("click", _ => Sell(SaleScope.Unstarred));
        frame.TabChosen += _ =>
        {
            _anvil.Empty();
            Render();
        };
        frame.RowPointedAt += _ =>
        {
            if (frame.Mode != ReforgeTab)
                RenderDetail();
        };
        frame.List.AddEventListener("click", Press);
        parts.Ui.Commands.Register(OpenCommand, argument =>
        {
            if (Kinds.TryGetValue(argument ?? "", out var kind))
                Open(kind);
            else
                Log.Info("Shops", $"{OpenCommand} {argument}: no such shop ({string.Join(", ", Kinds.Keys)})");
        }, () => towns.MayTrade);
        towns.Changed += LookAgain;
        parts.Session.Saved += () =>
        {
            if (IsOpen && !towns.SavesGoods)
                Render();
        };
        parts.Session.Closed += frame.Close;
    }

    /// <summary>Opens a shop on Buy, the focus on its ×, with its door's sound; an open one becomes the shop asked for.</summary>
    public void Open(ShopKind kind)
    {
        if (!towns.MayTrade)
            return;
        (_kind, _place) = (kind, towns.Place);
        // Whose anvil it is; the General Store has none.
        Frame.TabOf(ReforgeTab).Hidden = kind == ShopKind.General;
        _anvil!.Kind = kind == ShopKind.Tailor ? ForgeAnvil.Tailor : ForgeAnvil.Smith;
        _anvil.Empty();
        Frame.Open(kind, Render);
        _parts!.Ui.Sound(SoundNames.ShopDoor);
        Log.Info("Shops", $"{TradeRules.NameOf(kind)} in {_place!.Name}: {Shown()}; {towns.PurseSaid}");
    }

    /// <summary>What the list shows, as the log says it.</summary>
    internal string Shown() => $"{Frame.Mode}, {Frame.List.ElementChildren.Count(row => row.HasClass("shop-row"))} rows";

    /// <summary>The place, the clock or the lock changed under the window.</summary>
    void LookAgain()
    {
        if (!IsOpen)
            return;
        if (!towns.MayTrade || towns.Place != _place)
        {
            Frame.Close();
            return;
        }
        // The clock alone moves nothing but the countdown.
        if (!towns.StockUp())
        {
            Frame.ShowNextGoods(ShopMarkup.NextGoods(towns.MinutesToNextGoods));
            return;
        }
        Render();
        Frame.Say(ShopMarkup.GoodsChanged);
    }

    IReadOnlyList<ShopEntry> Entries(ShopState state) => Frame.Mode == SellTab ? state.Rules.SellableIn(_kind, state.Hero) : towns.ShelfOf(_kind);

    /// <summary>Writes the whole window for how things stand (the old <c>render</c>, 340–381).</summary>
    void Render()
    {
        towns.StockUp();
        if (towns.Look() is not { } state || _place is not { } place)
            return;
        var selling = Frame.Mode == SellTab;
        var entries = Entries(state);
        Frame.ShowHead(ShopMarkup.Eyebrow(place, _kind), ShopMarkup.Title(_kind), ShopRules.FormatPrice(ShopRules.WalletValue(state.Hero.Purse)),
            ShopMarkup.Description(_kind, towns.ShelfOf(_kind), place.Settlement.CastleCity), ShopMarkup.NextGoods(towns.MinutesToNextGoods));
        var unstarred = selling ? state.Rules.UnstarredIn(_kind, state.Hero) : [];
        var (text, title) = ShopMarkup.BulkSale(unstarred, state);
        var hadFocus = _bulk!.IsFocused;
        (_bulk.Hidden, _bulk.TextContent) = (!selling, text);
        _bulk.ToggleAttribute("disabled", unstarred.Count == 0);
        _bulk.SetAttribute("title", title);
        if (hadFocus && unstarred.Count == 0)
            Frame.TabOf(Frame.Mode).Focus();
        if (Frame.Mode == ReforgeTab)
        {
            _anvil!.Render();
            return;
        }
        // The first ware's details at first, and again when the one previewed is gone; the carriage's when asked for, or there is no other.
        var carriage = _kind == ShopKind.General && !selling;
        if (entries.All(entry => entry.Item != Frame.Previewed) && !(carriage && Frame.Previewed == ShopMarkup.Carriage.Id))
            Frame.Previewed = entries.FirstOrDefault()?.Item ?? (carriage ? ShopMarkup.Carriage.Id : null);
        var rows = entries.Select(entry => selling ? ShopMarkup.SellRow(entry, state) : ShopMarkup.BuyRow(entry, state));
        Frame.ShowList(selling ? "Your pack" : ShopMarkup.ListTitle(_kind),
            (carriage ? ShopMarkup.CarriageRow(towns.CarriageNow()) : "")
                + (entries.Count > 0 ? string.Concat(rows) : ShopMarkup.Empty(selling ? "You have nothing this shop will buy." : "No stock is available.")),
            entry => entry == ShopMarkup.Carriage.Id ? ShopMarkup.Carriage : state.Items.GetOrUnavailable(entry));
        RenderDetail();
    }

    void RenderDetail()
    {
        if (towns.Look() is not { } state)
            return;
        var selling = Frame.Mode == SellTab;
        if (Frame.Previewed == ShopMarkup.Carriage.Id)
        {
            Frame.ShowDetail(ShopMarkup.CarriageDetail(towns.CarriageNow()), ShopMarkup.Carriage);
            return;
        }
        if (Entries(state).FirstOrDefault(entry => entry.Item == Frame.Previewed) is not { } shown)
        {
            Frame.ShowDetail(ShopMarkup.Empty(selling ? "Nothing to sell here." : "Nothing on offer."));
            return;
        }
        var item = state.Items.GetOrUnavailable(shown.Item);
        Frame.ShowDetail(ShopMarkup.Detail(item, selling ? ShopMarkup.SellNote(shown, state) : ShopMarkup.BuyNote(shown, state), state), item, _parts!.Session.Current?.Look);
    }

    /// <summary>A click in the list: which button of which row.</summary>
    void Press(UiEvent e)
    {
        for (var element = e.Target; element is not null && element != Frame.List; element = element.Parent)
        {
            if (element.GetAttribute("data-buy-item") is { } wanted)
                Buy(wanted);
            else if (element.GetAttribute("data-sell-item") is { } one)
                Sell(SaleScope.One, one);
            else if (element.GetAttribute("data-sell-all-item") is { } copies)
                Sell(SaleScope.Row, copies);
            else if (element.HasAttribute("data-buy-carriage"))
                BuyCarriage();
            else
                continue;
            return;
        }
    }

    void Buy(string id)
    {
        if (towns.Buy(_kind, id) is not { } purchase)
            return;
        // Refused, nothing was saved, and the shelf may be another than the one shown.
        if (purchase.Refusal is not null)
            Render();
        Answer(purchase.Message, purchase.Refusal is null, SoundNames.Coins);
    }

    void BuyCarriage()
    {
        var bought = towns.BuyCarriage();
        Render();
        Answer(bought ? ShopMarkup.CarriageBought : ShopMarkup.CarriageTooDear, bought, SoundNames.Coins);
    }

    /// <summary>Sells a copy, a row's copies or all but the favourites, after the question the rules want (GM6-7).</summary>
    void Sell(SaleScope scope, string? id = null)
    {
        if (towns.Look() is not { } state)
            return;
        var there = scope == SaleScope.Unstarred ? state.Rules.UnstarredIn(_kind, state.Hero) : [.. state.Rules.SellableIn(_kind, state.Hero).Where(entry => entry.Item == id)];
        IReadOnlyList<ShopEntry> wanted = scope == SaleScope.One ? [.. there.Select(entry => entry with { Quantity = 1 })] : there;
        if (wanted.Count == 0)
            return;
        if (state.Rules.QuestionBefore(_kind, state.Hero, wanted, scope, state.Bonuses) is { } question)
            _parts!.Ui.Document.RunScript(() => _ = SellIfYes(question, wanted));
        else
            Sell(wanted);
    }

    async Task SellIfYes(string question, IReadOnlyList<ShopEntry> wanted)
    {
        var kind = _kind;
        if (await _parts!.Ui.Dialogs.Confirm(question, "Sell") && IsOpen && kind == _kind && Frame.Mode == SellTab)
            Sell(wanted);
    }

    void Sell(IReadOnlyList<ShopEntry> wanted)
    {
        if (towns.Sell(_kind, wanted) is { } sale)
            Answer(sale.Message, sale.Count > 0, SoundNames.ItemSold);
    }

    /// <summary>What the shop says to a purchase, a sale or a reforge, with the sound of what was done (none: the anvil's tab asks for its own) or the refusal's.</summary>
    void Answer(string message, bool done, string? sound = null)
    {
        Frame.Say(message, done ? "success" : "error");
        if ((done ? sound : SoundNames.Refused) is { } heard)
            _parts!.Ui.Sound(heard);
        Log.Info("Shops", message);
    }
}
