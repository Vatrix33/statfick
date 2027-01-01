using Statventure.Core;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;
using static Statventure.Game.Screens.Shops.ApothecaryMarkup;

namespace Statventure.Game.Screens.Shops;

/// <summary>
/// The Apothecary's window (GM6 step B4; Docs/Game/Towns.md, "How it works"; the old <c>apothecary.js</c>): her potions and
/// poisons, her ingredients, the cauldron with the hero's recipes, the recipes she sells, and selling, over <see cref="TownShops"/>
/// in a <see cref="ShopFrame"/>. Opened by <c>open-apothecary</c>, which the map's button runs (GM4); without a map only Dev Mode
/// can. Buying, selling, learning and brewing have one lock, <see cref="TownShops.MayTrade"/>, and the window shuts when it falls.
/// What lies in the cauldron's boxes stays there through all the menus until the window closes.
/// </summary>
public sealed class ApothecaryScreen(TownShops towns) : IGameScreen
{
    /// <summary>The command that opens her window.</summary>
    public const string OpenCommand = "open-apothecary";

    /// <summary>The sheet of her own parts in <c>ui.pak</c>.</summary>
    public const string Stylesheet = "ui/styles/apothecary";

    const string PotionsTab = "potions", IngredientsTab = "ingredients", BrewingTab = "brewing", RecipesTab = "recipes", SellTab = "sell";

    GameParts? _parts;
    ShopFrame? _frame;
    CauldronPanel? _pot;
    ShopPlace? _place;
    Cauldron _cauldron = Cauldron.Empty;

    /// <summary>The window, once attached.</summary>
    internal ShopFrame Frame => _frame ?? throw new InvalidOperationException("the screen isn't attached");

    /// <summary>The item pictures (GM3-P36): none until the live views; a test's own.</summary>
    internal IItemViews Views
    {
        get => Frame.Views;
        set => Frame.Views = value;
    }

    /// <summary>The cauldron's pictures: none until the live views; a test's own.</summary>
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
        // The details are the inventory's, the window is every shop's.
        parts.Ui.UseStylesheet(InventoryScreen.Stylesheet);
        parts.Ui.UseStylesheet(ShopScreen.Stylesheet);
        parts.Ui.UseStylesheet(Stylesheet);
        // The two panels lie as in a shop's Buy, in Sell as in its Sell.
        var frame = _frame = new ShopFrame(parts.Ui, towns.Rooms, "apothecary", "Close the Apothecary", "Apothecary menus",
            [new(PotionsTab, "Potions", "buy"), new(IngredientsTab, "Ingredients", "buy"), new(BrewingTab, "Brewing"), new(RecipesTab, "Recipes", "buy"), new(SellTab, "Sell")]);
        frame.Workspace.AddClass("apothecary-workspace");
        _pot = new CauldronPanel(frame);
        frame.Workspace.InsertBefore(_pot.Element, frame.Workspace.ElementChildren.Last());
        frame.TabChosen += _ => Render();
        frame.RowPointedAt += _ => RenderDetail();
        frame.List.AddEventListener("click", Press);
        _pot.IngredientPressed += id => Fill((state, learned) => state.Alchemy.Put(_cauldron, id, state.Hero.GearOrEmpty, learned), lays: true);
        _pot.BoxPressed += box => Fill((state, _) => state.Alchemy.Take(_cauldron, box));
        _pot.ClearPressed += () => Fill((_, _) => AlchemyRules.Clear());
        _pot.BrewPressed += Brew;
        parts.Ui.Commands.Register(OpenCommand, _ => Open(), () => towns.MayTrade);
        towns.Changed += LookAgain;
        parts.Session.Saved += () =>
        {
            if (IsOpen && !towns.SavesGoods)
                Render();
        };
        parts.Session.Closed += frame.Close;
        parts.Ui.Windows.Closed += closed =>
        {
            if (closed != frame.Layer)
                return;
            _cauldron = Cauldron.Empty;
            _pot.Close();
        };
    }

    /// <summary>Opens her window on Potions, the focus on its ×, with her door's sound.</summary>
    public void Open()
    {
        if (!towns.MayTrade)
            return;
        _place = towns.Place;
        Frame.Open(ShopKind.Apothecary, Render);
        _parts!.Ui.Sound(SoundNames.ShopDoor);
        Log.Info("Shops", $"{TradeRules.NameOf(ShopKind.Apothecary)} in {_place!.Name}: {Frame.List.ElementChildren.Count(row => row.HasClass("shop-row"))} potions and poisons; {towns.PurseSaid}");
    }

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
        if (!towns.StockUpApothecary())
        {
            Frame.ShowNextGoods(NextGoods());
            return;
        }
        Render();
        Frame.Say(ShopMarkup.GoodsChanged);
    }

    string NextGoods() => Frame.Mode == BrewingTab && towns.Look() is { } state
        ? KnownRecipes(state.Alchemy.Known(towns.Learned).Count, state.Items.Catalogue.Recipes.Count)
        : ShopMarkup.NextGoods(towns.MinutesToNextGoods);

    // ---------- What is shown ----------

    /// <summary>Her potions or ingredients, each with how many are left (none given: it never runs out).</summary>
    IEnumerable<(string Item, int? Left)> Shelf() => Frame.Mode == IngredientsTab
        ? towns.Herbs.Ingredients.Select(entry => (entry.Item, (int?)entry.Quantity))
        : [.. towns.AlwaysAtApothecary.Select(id => (id, (int?)null)), .. towns.Herbs.Potions.Select(entry => (entry.Item, (int?)entry.Quantity))];

    /// <summary>Writes the whole window for how things stand (the old <c>render</c>, 306–336).</summary>
    void Render()
    {
        towns.StockUpApothecary();
        if (towns.Look() is not { } state || _place is not { } place)
            return;
        var (alchemy, known, all) = (state.Alchemy, state.Alchemy.Known(towns.Learned), state.Items.Catalogue.Recipes.Count);
        var offered = alchemy.Offered(towns.Herbs, towns.Learned);
        var (title, line, rows, empty) = Frame.Mode switch
        {
            PotionsTab => ("On the shelves", PotionsLine(towns.Herbs.Potions.Count), Shelf().Select(good => GoodRow(good.Item, good.Left, state)), "Nothing on the shelves."),
            IngredientsTab => ("Ingredients", IngredientsLine(towns.RarerIngredients), Shelf().Select(good => GoodRow(good.Item, good.Left, state)), "No ingredients today."),
            BrewingTab => ("Your recipes", BrewingLine, known.Select(recipe => KnownRow(recipe, state)), "You know no recipes yet."),
            RecipesTab => ("Recipes for sale", RecipesLine(offered.Count, all - known.Count, all), offered.Select(recipe => OfferRow(recipe, state)), "You know every recipe on offer here."),
            _ => ("Your pack", SellLine, Sellable(state).Select(entry => ShopMarkup.SellRow(entry, state)), "You carry no potions, poisons or ingredients."),
        };
        Frame.ShowHead(ShopMarkup.Eyebrow(place, ShopKind.Apothecary), Title, ShopRules.FormatPrice(ShopRules.WalletValue(state.Hero.Purse)), line, NextGoods());
        var brewing = Frame.Mode == BrewingTab;
        (Frame.Detail.Parent!.Hidden, _pot!.Element.Hidden) = (brewing, !brewing);
        var list = string.Concat(rows);
        Frame.ShowList(title, list.Length > 0 ? list : ShopMarkup.Empty(empty), entry => ItemOf(entry, state));
        if (brewing)
            _pot.Show(_cauldron, towns.Learned, state);
        RenderDetail();
    }

    IReadOnlyList<ShopEntry> Sellable(ShopState state) => state.Rules.SellableIn(ShopKind.Apothecary, state.Hero, _cauldron.Filled);

    /// <summary>The item of an entry: itself, or what the recipe makes.</summary>
    GameItem ItemOf(string entry, ShopState state) => Frame.Mode is BrewingTab or RecipesTab ? ProductOf(entry, state) : state.Items.GetOrUnavailable(entry);

    void RenderDetail()
    {
        if (towns.Look() is not { } state)
            return;
        // In Brewing the cauldron stands in their place; the row pointed at is marked all the same.
        if (Frame.Mode == BrewingTab)
        {
            Frame.ShowDetail("");
            return;
        }
        if (Frame.Previewed is not { } entry)
        {
            Frame.ShowDetail(ShopMarkup.Empty(NothingPointedAt));
            return;
        }
        var item = ItemOf(entry, state);
        Frame.ShowDetail(ShopMarkup.Detail(item, Frame.Mode switch
        {
            RecipesTab => OfferNote(entry, state),
            SellTab => SellNote(entry, state),
            // One that left the shelf since the rows were written can't be had either.
            _ => GoodNote(entry, Shelf().Where(good => good.Item == entry).Select(good => good.Left).DefaultIfEmpty(0).First(), state),
        }, state), item);
    }

    // ---------- What is pressed ----------

    /// <summary>A click in the list: which button of which row.</summary>
    void Press(UiEvent e)
    {
        for (var element = e.Target; element is not null && element != Frame.List; element = element.Parent)
        {
            if (element.GetAttribute("data-buy-item") is { } wanted)
                Buy(wanted);
            else if (element.GetAttribute("data-learn-recipe") is { } lesson)
                Learn(lesson);
            else if (element.GetAttribute("data-use-recipe") is { } recipe)
                Fill((state, learned) => state.Alchemy.Fill(_cauldron, recipe, state.Hero.GearOrEmpty, learned), lays: true);
            else if (element.GetAttribute("data-sell-item") is { } one)
                Sell(SaleScope.One, one);
            else if (element.GetAttribute("data-sell-all-item") is { } copies)
                Sell(SaleScope.Row, copies);
            else
                continue;
            return;
        }
    }

    void Buy(string id)
    {
        if (towns.Buy(ShopKind.Apothecary, id) is not { } purchase)
            return;
        // Refused, nothing was saved, and the shelf may be another than the one shown.
        if (purchase.Refusal is not null)
            Render();
        Answer(purchase.Message, purchase.Refusal is null, SoundNames.Coins);
    }

    void Learn(string recipe)
    {
        if (towns.Learn(recipe) is not { } lesson)
            return;
        if (lesson.Refusal is not null)
            Render();
        Answer(lesson.Message, lesson.Refusal is null, SoundNames.RecipeLearnt);
    }

    /// <summary>Lays something into the boxes, which sounds, or takes it out, where the button's own sound will do; nothing leaves the pack by it.</summary>
    void Fill(Func<ShopState, IReadOnlyList<string>, CauldronStep> how, bool lays = false)
    {
        if (towns.Look() is not { } state)
            return;
        var step = how(state, towns.Learned);
        _cauldron = step.Cauldron;
        Render();
        if (lays && step.Refusal is null)
            _parts!.Ui.Sound(SoundNames.IngredientAdded);
        // Good news only when the three make something.
        if (step.Refusal is null && state.Alchemy.Makes(_cauldron, towns.Learned) is null)
            Frame.Say(step.Message);
        else
            Answer(step.Message, step.Refusal is null);
    }

    /// <summary>Brews what lies in the boxes: it goes straight into the pack (GM6-4), and the pot shows it being made (GM6-48).</summary>
    void Brew()
    {
        if (towns.Look() is not { } state)
            return;
        var (brewed, brewing) = (_cauldron, state.Alchemy.Brew(_cauldron, state.Hero, towns.Learned));
        _cauldron = brewing.Cauldron;
        if (brewing.Refusal is null)
        {
            towns.Keep(brewing);
            _pot!.Brew(brewed, state.Items.GetOrUnavailable(brewing.Product!));
        }
        Answer(brewing.Message, brewing.Refusal is null, SoundNames.PotionBrewed);
    }

    /// <summary>Sells a copy or a row's copies, after the question the rules want (GM6-7), but nothing that lies in a box (fault A 17).</summary>
    void Sell(SaleScope scope, string id)
    {
        if (towns.Look() is not { } state || Sellable(state).FirstOrDefault(entry => entry.Item == id) is not { } there)
            return;
        IReadOnlyList<ShopEntry> wanted = [scope == SaleScope.One ? there with { Quantity = 1 } : there];
        if (state.Rules.QuestionBefore(ShopKind.Apothecary, state.Hero, wanted, scope, state.Bonuses) is { } question)
            _parts!.Ui.Document.RunScript(() => _ = SellIfYes(question, wanted));
        else
            Sell(wanted);
    }

    async Task SellIfYes(string question, IReadOnlyList<ShopEntry> wanted)
    {
        if (await _parts!.Ui.Dialogs.Confirm(question, "Sell") && IsOpen && Frame.Mode == SellTab)
            Sell(wanted);
    }

    void Sell(IReadOnlyList<ShopEntry> wanted)
    {
        if (towns.Sell(ShopKind.Apothecary, wanted, _cauldron.Filled) is { } sale)
            Answer(sale.Message, sale.Count > 0, SoundNames.ItemSold);
    }

    /// <summary>What she says to a purchase, a lesson, a brew, a sale or what goes into the boxes, with the sound of what was done (none: it had one, or wants none) or the refusal's.</summary>
    void Answer(string message, bool done, string? sound = null)
    {
        Frame.Say(message, done ? "success" : "error");
        if ((done ? sound : SoundNames.Refused) is { } heard)
            _parts!.Ui.Sound(heard);
        Log.Info("Shops", message);
    }
}
