using System.Numerics;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.Shops;
using Statventure.Game.Data.World;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Shops;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The shop window's behaviour (GM6 step B2; Docs/Game/Towns.md, "How it works"): who can open it, buying, selling and its
/// questions, goods that change under it, where the focus goes, the hero's own prices, the line for messages. That it looks like the
/// old one is <see cref="ShopReferenceTests"/>'.
/// </summary>
public class ShopScreenTests
{
    const string Trap = "consumable-spring-trap", Tripwire = "consumable-tripwire", Camp = "consumable-camping-supplies";

    static string SellOne(string id) => $"[data-sell-item=\"{id}\"]";
    static string SellAll(string id) => $"[data-sell-all-item=\"{id}\"]";
    static string Row(string id) => $"#shop-stock-list [data-shop-entry=\"{id}\"]";
    static string Buy(string id) => $"[data-buy-item=\"{id}\"]";
    const string Bulk = "#shop-sell-unfavorited";

    static void Focuses(ShopWindow w, string selector) => Assert.Same(w.Q(selector), w.Document.FocusedElement);

    // ---------- Who can open it ----------

    [Fact]
    public void ItOpensOnlyWhereTheHeroMayTrade()
    {
        using var w = new ShopWindow();
        w.Towns.Place = null;
        Assert.False(w.H.Ui.Commands.Run(ShopScreen.OpenCommand, "tailor"));
        w.Towns.Place = ShopWindow.Millhaven;
        w.Towns.Busy = () => true;
        Assert.False(w.H.Ui.Commands.Run(ShopScreen.OpenCommand, "tailor"));
        // Nor by the map's own button.
        w.Screen.Open(ShopKind.Tailor);
        Assert.False(w.Screen.IsOpen);
        w.Towns.Busy = () => false;
        Assert.True(w.H.Ui.Commands.Run(ShopScreen.OpenCommand, "tailor"));
        Assert.True(w.Screen.IsOpen);
        Assert.Equal("MILLHAVEN · TAILOR", w.Q("#shop-eyebrow").TextContent);
        w.S.Session.Leave();
        w.H.Frame();
        Assert.False(w.Screen.IsOpen);
        Assert.False(w.H.Ui.Commands.Run(ShopScreen.OpenCommand, "tailor"));
    }

    [Fact]
    public void DevModeOpensItInAMadeUpSettlementWhileThereIsNoMap()
    {
        using var w = new ShopWindow();
        w.Towns.Place = null;
        w.H.Settings.DevMode = true;
        w.Open("general");
        Assert.Equal("NOWHERE · GENERAL STORE", w.Q("#shop-eyebrow").TextContent);
        // The carriage before all that is on the shelf, the Camping Supplies last (GM6-8, GM6-18).
        Assert.Equal(1 + w.Towns.ShelfOf(ShopKind.General).Count, w.Rows.Count);
        Assert.Equal("Horse Carriage", ShopWindow.Name(w.Rows[0]));
        Assert.Equal("Camping Supplies", ShopWindow.Name(w.Rows[^1]));
        w.H.Settings.DevMode = false;
        Assert.False(w.Screen.IsOpen);
    }

    [Fact]
    public void AShopThatIsNoneIsSaidInTheLog()
    {
        using var w = new ShopWindow();
        Assert.Contains("Info [Shops] open-shop baker: no such shop (blacksmith, tailor, general)", GameTesting.CaptureLog(() => w.H.Ui.Commands.Run(ShopScreen.OpenCommand, "baker")));
        Assert.False(w.Screen.IsOpen);
    }

    [Fact]
    public void ItClosesByEscapeItsCrossAndItsBackdropAndGivesTheFocusBack()
    {
        using var w = new ShopWindow();
        var before = w.Q("#menu-button");
        foreach (var close in new Action[] { () => w.H.Key("Escape", "Escape"), () => w.Click("#shop-modal .modal-close"), () => w.H.Click(new Vector2(3, 3)) })
        {
            before.Focus();
            w.Open("blacksmith");
            Focuses(w, "#shop-modal .modal-close");
            Assert.NotEmpty(w.Views.Shown);
            var (list, detail) = (w.Q("#shop-stock-list"), w.Q("#shop-detail"));
            close();
            Assert.False(w.Screen.IsOpen);
            Assert.Empty(w.Views.Shown);
            Assert.Empty(list.Children);
            Assert.Empty(detail.Children);
            Assert.Same(before, w.Document.FocusedElement);
        }
    }

    [Fact]
    public void ItShutsWhenTheHeroCanTradeHereNoMore()
    {
        using var w = new ShopWindow();
        w.Open("blacksmith", "sell");
        w.Towns.Busy = () => true;
        Assert.False(w.Screen.IsOpen);
        w.Towns.Busy = () => false;
        w.Open("blacksmith");
        w.Towns.Place = ShopWindow.Ravenwatch;
        Assert.False(w.Screen.IsOpen);
    }

    // ---------- Buying ----------

    [Fact]
    public void APurchaseTakesTheCoinsAndTheGoodAndIsSaved()
    {
        using var w = new ShopWindow();
        w.Stock(ShopKind.General, (Trap, 2), (Tripwire, 0));
        w.Open("general");
        var before = w.Now;
        Assert.Equal(["Horse Carriage: Not sold yet (off)", "Spring Trap: Buy", "Tripwire: Sold out (off)"], w.Lines);
        Assert.Equal("1 ware for the road is on the shelves.", w.Q("#shop-description").TextContent);
        Assert.Equal([Tripwire], w.Rows.Where(row => row.HasClass("is-sold-out")).Select(row => row.GetAttribute("data-shop-entry")));
        w.Click(Buy(Trap));
        Assert.Equal("is-success: Spring Trap purchased for 1 Gold · 50 Silver.", w.Said);
        Assert.Equal(ShopRules.WalletValue(before.Purse) - 150, ShopRules.WalletValue(w.Now.Purse));
        Assert.Equal([.. before.GearOrEmpty.Items, Trap], w.Now.GearOrEmpty.Items);
        Assert.Equal(ShopRules.FormatPrice(ShopRules.WalletValue(w.Now.Purse)), w.Q("#shop-purse").TextContent);
        Assert.Equal("Spring Trap: Price 1 Gold · 50 Silver · ×1 in stock", w.Shown);
        // The focus is on the new row's button; the last one bought, on its row, and Escape still closes (fault T 7).
        Focuses(w, Buy(Trap));
        w.H.Key("Enter", "Enter");
        Assert.Equal("Spring Trap: Sold out (off)", w.Lines[1]);
        Assert.Equal([Trap, Tripwire], w.Rows.Where(row => row.HasClass("is-sold-out")).Select(row => row.GetAttribute("data-shop-entry")));
        Assert.Equal("Spring Trap: Sold out", w.Shown);
        Assert.Equal("The shelves are empty.", w.Q("#shop-description").TextContent);
        Focuses(w, Row(Trap));
        w.H.Key("Escape", "Escape");
        Assert.False(w.Screen.IsOpen);
        // The shelf keeps what is left, for the next look as for the save.
        w.Open("general");
        Assert.Equal("Spring Trap: Sold out (off)", w.Lines[1]);
        Assert.Equal("", w.Said);
    }

    /// <summary>Ravenwatch's Bloody Mary: five Blood Crystals, never coins, and one until the next goods come.</summary>
    [Fact]
    public void ACitysOwnOfferIsPaidInCrystalsAlone()
    {
        const string crystal = "key-item-blood-crystal";
        using var w = new ShopWindow(hero: ShopWindow.Hero(Enumerable.Repeat(crystal, 4), purse: (0, 0, 99)), place: ShopWindow.Ravenwatch);
        w.Stock(ShopKind.Blacksmith, (ShopWindow.Offer, 1));
        w.Open("blacksmith");
        var name = ShopWindow.NameOf(ShopWindow.Offer);
        Assert.EndsWith("Bloody Mary", name, StringComparison.Ordinal);
        Assert.Equal((name + ": Cannot afford (off)", "5 × Blood Crystal"), (Assert.Single(w.Lines), w.Q(Row(ShopWindow.Offer) + " .shop-row-price").TextContent));
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero(Enumerable.Repeat(crystal, 6), purse: (0, 0, 0)) });
        w.H.Frame();
        Assert.Equal(name + ": Buy", Assert.Single(w.Lines));
        w.Click(Buy(ShopWindow.Offer));
        Assert.Equal($"is-success: {name} purchased for 5 × Blood Crystal.", w.Said);
        Assert.Equal([crystal, ShopWindow.Offer], w.Now.GearOrEmpty.Items.Skip(2));
        Assert.Equal((0, name + ": Sold out (off)"), (ShopRules.WalletValue(w.Now.Purse), Assert.Single(w.Lines)));
        // It is there again with the next goods, for crystals as before, and one sold brings coins alone.
        w.Towns.Minutes = 720;
        var again = Assert.Single(w.Lines, line => line.Contains("Bloody Mary"));
        Assert.EndsWith("Bloody Mary: Cannot afford (off)", again, StringComparison.Ordinal);
        w.Click("#shop-sell-mode");
        w.Click(SellOne(ShopWindow.Offer));
        Assert.False(w.Asks);
        Assert.Equal([crystal], w.Now.GearOrEmpty.Items.Skip(2));
        Assert.Equal(Math.Floor(ItemRulesTests.Rules.Get(ShopWindow.Offer)!.PriceSilver / 2), ShopRules.WalletValue(w.Now.Purse));
    }

    [Fact]
    public void AClickOnAGoodThatIsGoneBuysNothing()
    {
        // The shelf changed and the window hasn't been told (GM6-P4).
        using var w = new ShopWindow();
        w.Stock(ShopKind.General, (Trap, 2));
        w.Open("general");
        var before = w.Now;
        w.Stock(ShopKind.General, (Tripwire, 1));
        w.H.Sounds.Clear();
        w.Click(Buy(Trap));
        Assert.Equal("is-error: Spring Trap is no longer on the shelf.", w.Said);
        Assert.Same(before, w.Now);
        Assert.Equal(["Horse Carriage: Not sold yet (off)", "Tripwire: Buy"], w.Lines);
        Assert.Contains(SoundNames.Refused, w.H.Sounds);
        Focuses(w, Row(Tripwire));
    }

    [Fact]
    public void TheCarriageIsBoughtOnce()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero(purse: (0, 0, 6))).InAWorld();
        w.Open("general");
        Assert.Equal("Horse Carriage: Buy", w.Lines[0]);
        var saves = new List<SaveGame>();
        w.S.Session.Saved += () => saves.Add(w.S.Session.Current!);
        w.Click("[data-buy-carriage]");
        // What is paid and what is got, in one save (GM4 step B3): with its owner, not driven, waiting nowhere. And so it is in the file.
        var bought = Assert.Single(saves);
        Assert.Equal((new Purse { Platinum = 1 }, new WorldCarriage()), (bought.Hero.Purse, bought.World!.Carriage));
        Assert.Equal(new WorldState(), bought.World with { Carriage = null });
        Assert.Equal(bought, w.S.H.Storage.Saves.Load<SaveGame>(w.S.Session.CurrentSlot!).Value);
        Assert.Equal("is-success: Horse Carriage purchased for 5 Platinum. Its switch is at the top right of the map.", w.Said);
        Assert.Equal(new Purse { Platinum = 1 }, w.Now.Purse);
        Assert.Equal("Horse Carriage: Owned (off)", w.Lines[0]);
        Assert.True(w.Rows[0].HasClass("is-sold-out"));
        // One more isn't for sale, however it is asked for; nor is one that the purse can't pay.
        Assert.False(w.Towns.BuyCarriage());
        Assert.Same(bought, w.S.Session.Current);
        w.InAWorld();
        Assert.False(w.Towns.BuyCarriage());
        Assert.Equal((new Purse { Platinum = 1 }, null), (w.Now.Purse, w.S.Session.Current!.World!.Carriage));
        w.Click("#shop-buy-mode");
        Assert.Equal("Horse Carriage: Cannot afford (off)", w.Lines[0]);
        w.Click("#shop-sell-mode");
        Assert.Empty(w.Rows);
    }

    /// <summary>
    /// The carriage's row shows its details as a ware's does (GM6-93), though the first ware's are shown at first; where there is no
    /// ware, the carriage's are.
    /// </summary>
    [Fact]
    public void TheCarriageHasDetailsOfItsOwn()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero(purse: (0, 0, 6))).InAWorld();
        w.Stock(ShopKind.General, (Trap, 3), (Tripwire, 1));
        w.Open("general");
        string Heading() => w.Q("#shop-detail h3").TextContent;
        Assert.Equal("Spring Trap", Heading());
        w.H.Move(w.H.Middle(w.Rows[0]));
        w.H.Frame();
        string[] what = ["TRANSPORT", "Horse Carriage", "Transport", "Bought once", "Twice as fast on roads, half again as fast on open land", "Shop price", "5 Platinum",
            "A covered wagon and the horse that draws it. You switch to it on the map."];
        Assert.Equal(["Price 5 Platinum", .. what], Words());
        Assert.Equal("large horse-carriage on ", w.Views.Shown[w.Q("#shop-detail surface")]);
        Assert.Equal("still horse-carriage", w.Views.Shown[w.Rows[0].Descendants().First(e => e.Tag == "surface")]);
        // Bought, they stay, and say so, though the pointer is elsewhere.
        w.H.Move(w.H.Middle(w.Q("#shop-detail h3")));
        w.H.Frame();
        w.Press("[data-buy-carriage]");
        Assert.Equal(["Owned", .. what], Words());
        // They are gone with the row: in the pack's list, and in another shop.
        w.Click("#shop-sell-mode");
        Assert.Equal("Nothing to sell here.", w.Q("#shop-detail").TextContent);
        w.Click("#shop-buy-mode");
        w.H.Move(w.H.Middle(w.Q(Row(Tripwire))));
        w.H.Frame();
        Assert.Equal("Tripwire", Heading());

        // Without a world, with nothing else to sell: its own, and why it isn't for sale.
        w.S.Session.Change(save => save with { World = null });
        w.Stock(ShopKind.General);
        w.Click("#shop-buy-mode");
        Assert.Equal(["Not sold yet", .. what], Words());

        List<string> Words() => [.. w.Q("#shop-detail").Descendants().Where(e => !e.ElementChildren.Any() && e.TextContent.Trim().Length > 0).Select(e => e.TextContent)];
    }

    // ---------- Selling ----------

    [Fact]
    public void SellingStaysOnTheRowAndNeverPassesToAnothersButton()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Trap, Trap, Tripwire, Camp]));
        w.Open("general", "sell");
        Assert.Equal(["Spring Trap: Sell one, Sell all (2)", "Tripwire: Sell one, Sell all (1)", "Camping Supplies: Sell one, Sell all (1)"], w.Lines);
        w.Q(SellOne(Trap)).Focus();
        w.H.Key("Enter", "Enter");
        Assert.Equal("is-success: Sold 1 item for 75 Silver.", w.Said);
        Focuses(w, SellOne(Trap));
        w.H.Key("Enter", "Enter");
        // Its row is gone: the focus is on the row now there, not on its button.
        Focuses(w, Row(Tripwire));
        Assert.StartsWith("Tripwire: ", w.Shown, StringComparison.Ordinal);
        Assert.Equal(2, w.Rows.Count);
        w.Q(SellAll(Camp)).Focus();
        w.H.Key("Enter", "Enter");
        Focuses(w, Row(Tripwire));
        w.Q(SellAll(Tripwire)).Focus();
        w.H.Key("Enter", "Enter");
        Focuses(w, "#shop-sell-mode");
        Assert.Equal("You have nothing this shop will buy.", w.Q("#shop-stock-list").TextContent);
        Assert.Equal("Nothing to sell here.", w.Q("#shop-detail").TextContent);
        Assert.Equal(2, w.Now.GearOrEmpty.Items.Count);
    }

    [Fact]
    public void WhenAPieceIsGoneTheDetailsAreTheFirstEntrys()
    {
        // GM6-33, as in the old window; the focus is on the row now in its place, and its button shows that one's again.
        using var w = new ShopWindow(hero: ShopWindow.Hero([Trap, Tripwire, Camp]));
        w.Open("general", "sell");
        w.Q(SellOne(Tripwire)).Focus();
        Assert.StartsWith("Tripwire: ", w.Shown, StringComparison.Ordinal);
        w.H.Key("Enter", "Enter");
        Focuses(w, Row(Camp));
        Assert.StartsWith("Spring Trap: ", w.Shown, StringComparison.Ordinal);
        Assert.Equal([Trap], w.Rows.Where(row => row.HasClass("is-previewed")).Select(row => row.GetAttribute("data-shop-entry")));
        w.Q(SellOne(Camp)).Focus();
        Assert.StartsWith("Camping Supplies: ", w.Shown, StringComparison.Ordinal);
    }

    [Fact]
    public void AFavouriteIsAskedForAndKeptOnCancel()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Trap, Trap, Tripwire], [Trap]));
        w.Open("general", "sell");
        var before = w.Now;
        w.Click(SellOne(Trap));
        Assert.Equal("This item is favorited. Sell Spring Trap for 75 Silver?", w.Answer(yes: false));
        Assert.Same(before, w.Now);
        Assert.Equal("", w.Said);
        Focuses(w, SellOne(Trap));
        w.Click(SellAll(Trap));
        Assert.Equal("Sell", w.Q(".game-dialog-accept").TextContent);
        Assert.Equal("This item is favorited. Sell all 2 unequipped copies of Spring Trap for 1 Gold · 50 Silver? Equipped copies will be kept.", w.Answer());
        Assert.Equal("is-success: Sold 2 items for 1 Gold · 50 Silver.", w.Said);
        Assert.Empty(w.Now.GearOrEmpty.Favourites);
        // What isn't a favourite goes at once.
        w.Click(SellOne(Tripwire));
        Assert.False(w.Asks);
        Assert.StartsWith("is-success: Sold 1 item", w.Said, StringComparison.Ordinal);
    }

    [Fact]
    public void AYesAfterTheShopHasShutSellsNothing()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Trap], [Trap]));
        w.Open("general", "sell");
        var before = w.Now;
        w.Click(SellOne(Trap));
        w.Towns.Place = ShopWindow.Ravenwatch;
        Assert.False(w.Screen.IsOpen);
        w.Answer();
        Assert.Same(before, w.Now);
    }

    [Fact]
    public void SellAllNonFavoritesLeavesTheFavouritesAndWhatIsWorn()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([ShopWindow.Dagger, ShopWindow.Shield, ShopWindow.Forged("longsword", 11), ShopWindow.Robe], [ShopWindow.Dagger]));
        w.Open("blacksmith");
        Assert.True(w.Q(Bulk).Hidden);
        w.Click("#shop-sell-mode");
        Assert.False(w.Q(Bulk).Hidden);
        var gain = TradeRules.SalePriceOf(ItemRulesTests.Rules.Get(ShopWindow.Shield)!, TradeBonuses.None) + TradeRules.SalePriceOf(ItemRulesTests.Rules.Get(ShopWindow.Forged("longsword", 11))!, TradeBonuses.None);
        var price = ShopRules.FormatPrice(gain);
        Assert.Equal($"Sell all non-favorites · {price}", w.Q(Bulk).TextContent);
        Assert.Equal($"Sell 2 non-favorited items for {price}. Equipped copies and items this shop cannot buy are kept.", w.Q(Bulk).GetAttribute("title"));
        var worth = ShopRules.WalletValue(w.Now.Purse);
        w.Click(Bulk);
        // Neither is rare or better: they go without a question (GM6-7).
        Assert.False(w.Asks);
        Assert.Equal($"is-success: Sold 2 items for {price}.", w.Said);
        Assert.Equal(worth + gain, ShopRules.WalletValue(w.Now.Purse));
        Assert.Equal([ShopWindow.Forged("longsword", 11), ShopWindow.Forged("full-plate", 11), ShopWindow.Dagger, ShopWindow.Robe], w.Now.GearOrEmpty.Items.Order(Comparer<string>.Create((a, b) => Place(a) - Place(b))));
        // The button is off now, with its reason; the focus it had is on the tab.
        Assert.True(w.Q(Bulk).IsDisabled);
        Assert.Equal(("No non-favorites to sell", "No eligible non-favorited items to sell here."), (w.Q(Bulk).TextContent, w.Q(Bulk).GetAttribute("title")));
        Focuses(w, "#shop-sell-mode");

        static int Place(string id) => id == ShopWindow.Forged("longsword", 11) ? 0 : id == ShopWindow.Forged("full-plate", 11) ? 1 : id == ShopWindow.Dagger ? 2 : 3;
    }

    // ---------- Goods that change ----------

    /// <summary>GM6-67: in all four shops the countdown reads as it is written; the old game's style gives it capitals.</summary>
    [Fact]
    public void TheCountdownHasNoCapitals()
    {
        foreach (var shop in new[] { "blacksmith", "tailor", "general", "apothecary" })
        {
            using var w = new ShopWindow();
            var countdown = (shop == "apothecary" ? w.OpenApothecary() : w.Open(shop)).Q($"#{w.Prefix}-refresh");
            Assert.Equal(("New goods in 2 hours", Statventure.Text.TextTransform.None), (countdown.TextContent, countdown.Style!.TextTransform));
        }
    }

    [Theory]
    [InlineData("buy")]
    [InlineData("sell")]
    public void NewGoodsAreShownAtOnceAndSaid(string tab)
    {
        using var w = new ShopWindow();
        // Something that isn't among the new goods, so its details give way to the first of them (GM6-33).
        w.Stock(ShopKind.General, (ShopWindow.Crown, 2));
        w.Open("general", tab);
        Assert.Equal("New goods in 2 hours", w.Q("#shop-refresh").TextContent);
        var rows = w.Rows;
        w.Towns.Minutes = 719;
        // The clock moves the countdown and nothing else (GM6-26).
        Assert.Equal("New goods in less than an hour", w.Q("#shop-refresh").TextContent);
        Assert.Equal(rows, w.Rows);
        Assert.Equal("", w.Said);
        w.Towns.Minutes = 720;
        Assert.Equal("New goods have arrived.", w.Said);
        Assert.Equal("New goods in 12 hours", w.Q("#shop-refresh").TextContent);
        var now = w.Towns.ShelfOf(ShopKind.General).Count;
        Assert.True(now > 2);
        Assert.Equal($"{now} wares for the road are on the shelves.", w.Q("#shop-description").TextContent);
        if (tab == "buy")
        {
            Assert.Equal(1 + now, w.Rows.Count);
            Assert.StartsWith(ShopWindow.Name(w.Rows[1]) + ": Price ", w.Shown, StringComparison.Ordinal);
        }
        // The message goes with the next tab, and the same goods aren't said twice.
        w.Click("#shop-sell-mode");
        Assert.Equal("", w.Said);
        w.Towns.Minutes = 800;
        Assert.Equal("", w.Said);
    }

    [Fact]
    public void APurchaseIsOfTheGoodsOfNow()
    {
        // The hour passed while no window was open: what was on the shelf then can't be bought (GM6-P4).
        using var w = new ShopWindow();
        w.Stock(ShopKind.Blacksmith, (ShopWindow.Dagger, 1));
        w.Towns.Minutes = 720;
        Assert.Equal(PurchaseRefusal.NotThere, w.Towns.Buy(ShopKind.Blacksmith, ShopWindow.Dagger)?.Refusal);
        w.Towns.Busy = () => true;
        Assert.Null(w.Towns.Buy(ShopKind.General, Trap));
        Assert.Null(w.Towns.Sell(ShopKind.General, [new() { Item = Trap }]));
    }

    [Fact]
    public void AllShopsOfAPlaceShareTheirGoodsUntilAnotherCharacterComes()
    {
        using var w = new ShopWindow();
        w.Open("blacksmith");
        var racks = Goods();
        w.Open("tailor");
        Assert.Equal(6, w.Rows.Count);
        w.Open("blacksmith");
        Assert.Equal(racks, Goods());
        SheetHeroes.OpenNew(w.S);
        w.Open("blacksmith");
        Assert.NotEqual(racks, Goods());

        List<string?> Goods() => [.. w.Rows.Select(row => row.GetAttribute("data-shop-entry"))];
    }

    [Fact]
    public void ItOpensOnBuyAndMarksTheTabShown()
    {
        using var w = new ShopWindow();
        w.Open("general");
        Marks("buy");
        w.Click("#shop-sell-mode");
        Marks("sell");
        w.Open("blacksmith");
        Marks("buy");

        void Marks(string tab)
        {
            Assert.Equal(tab, w.Q("#shop-workspace").GetAttribute("data-mode"));
            var tabs = w.Document.Root.Descendants().Where(e => e.HasAttribute("data-shop-tab")).ToList();
            Assert.Equal(["buy", "sell", "reforge"], tabs.Select(e => e.GetAttribute("data-shop-tab")));
            Assert.Equal([tab], tabs.Where(e => e.HasClass("is-active")).Select(e => e.GetAttribute("data-shop-tab")));
            Assert.Equal([tab], tabs.Where(e => e.GetAttribute("aria-pressed") == "true").Select(e => e.GetAttribute("data-shop-tab")));
        }
    }

    // ---------- What is shown ----------

    [Fact]
    public void ARowPointedAtOrFocusedShowsItsDetailsAndItsPicture()
    {
        using var w = new ShopWindow();
        w.Stock(ShopKind.Blacksmith, (ShopWindow.Dagger, 1), (ShopWindow.Shield, 1), (ShopWindow.Bow, 1));
        w.Open("blacksmith");
        Shows(ShopWindow.Dagger);
        w.Q("#shop-detail").ScrollTop = 50;
        Assert.Equal(50, w.Q("#shop-detail").ScrollTop);
        w.H.Move(w.H.Middle(w.Rows[1]));
        Shows(ShopWindow.Shield);
        // Moving on within the row writes nothing again: the picture turns on.
        var heading = w.Q("#shop-detail h3");
        w.H.Move(w.H.Middle(w.Rows[1].Descendants().First(e => e.Tag == "button")));
        Assert.Same(heading, w.Q("#shop-detail h3"));
        Assert.Equal(0, w.Q("#shop-detail").ScrollTop);
        w.Rows[2].Focus();
        w.H.Frame();
        Shows(ShopWindow.Bow);
        // Off the list, the last one stays.
        w.H.Move(w.H.Middle(w.Q("#shop-title")));
        Shows(ShopWindow.Bow);
        // Rows written again let the old ones' pictures go.
        w.Click("#shop-sell-mode");
        w.Click("#shop-buy-mode");
        Assert.Equal(4, w.Views.Shown.Count);

        void Shows(string id)
        {
            Assert.StartsWith(ShopWindow.NameOf(id) + ": Price ", w.Shown, StringComparison.Ordinal);
            Assert.Equal([id], w.Rows.Where(row => row.HasClass("is-previewed")).Select(row => row.GetAttribute("data-shop-entry")));
            Assert.Equal(["still " + ShopWindow.Dagger, "still " + ShopWindow.Shield, "still " + ShopWindow.Bow, $"large {id} on human-male-average"], w.Views.Shown.Values);
        }
    }

    [Fact]
    public void AnItemHasOnePictureInItsDetails()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Trap, ShopWindow.Crown]));
        w.Open("general", "sell");
        foreach (var row in w.Rows)
        {
            row.Focus();
            Assert.Single(w.Q("#shop-detail").Descendants(), e => e.Tag == "surface");
        }
        // And an artifact is called one once.
        Assert.Equal(["Legendary", "Artifact"], w.Q("#shop-detail .spell-badges").ElementChildren.Select(e => e.TextContent));
    }

    /// <summary>GM6-77: the rows of every shop, to buy and to sell, call an item what the pack's do, with a forged piece's level after it.</summary>
    [Theory]
    [InlineData("general", "buy", "Consumable · Trap", "Consumable · Supplies")]
    [InlineData("general", "sell", "Consumable · Trap", "Consumable · Supplies", "Artifact")]
    [InlineData("apothecary", "sell", "Consumable · Potion", "Consumable · Poison", "Ingredient")]
    [InlineData("blacksmith", "sell", "Weapon · Dagger")]
    public void TheRowsSayWhatThePackSays(string kind, string mode, params string[] among)
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Trap, ShopWindow.Crown, "consumable-antidote", "consumable-viper-flask", "consumable-camping-supplies", "ingredient-meadowmint", ShopWindow.Dagger, ShopWindow.Shield]));
        _ = kind == "apothecary" ? w.OpenApothecary(mode) : w.Open(kind, mode);
        var said = new List<string>();
        foreach (var row in w.Rows.Where(row => row.GetAttribute("data-shop-entry") is { } entry && entry != ShopMarkup.Carriage.Id))
        {
            var item = ItemRulesTests.Rules.GetOrUnavailable(row.GetAttribute("data-shop-entry")!);
            var words = string.Join(" · ", ItemRules.ItemWords(item));
            said.Add(words);
            Assert.StartsWith($"{ItemRules.ItemRarityLabel(item.Rarity)} {words} · {(item.ForgedSpec is { } spec ? $"Lv {spec.Level} · " : "")}", row.Descendants().First(e => e.Tag == "small").TextContent, StringComparison.Ordinal);
        }
        Assert.Empty(among.Except(said));
    }

    [Fact]
    public void TheDetailsNameTheHerosOwnPrices()
    {
        // Fault T 8: the row, the line above the details and the details say one price, by the rules' own sums.
        TradeBonuses bonuses = new(SalePercent: 20, TreasurePercent: 15, DiscountPercent: 10);
        using var w = new ShopWindow(hero: ShopWindow.Hero([ShopWindow.Crown, Trap]));
        w.Towns.Bonuses = bonuses;
        w.Open("general", "sell");
        w.Q(Row(ShopWindow.Crown)).Focus();
        var own = Sale(ShopWindow.Crown);
        Assert.NotEqual(own, ShopRules.FormatPrice(TradeRules.SalePriceOf(ItemRulesTests.Rules.Get(ShopWindow.Crown)!, TradeBonuses.None)));
        Assert.Equal(own + " each", w.Q(Row(ShopWindow.Crown) + " .shop-row-price").TextContent);
        Assert.Equal($"Crown of the Archmagus: Sells for {own} each · ×1 in your pack", w.Shown);
        Assert.Equal(["Shop price 3 Platinum · 42 Gold", "Sell price " + own], Costs(w));
        w.Stock(ShopKind.General, (Trap, 1));
        w.Click("#shop-buy-mode");
        Assert.Equal("1 Gold · 35 Silver", w.Q(Row(Trap) + " .shop-row-price").TextContent);
        Assert.Equal("Spring Trap: Price 1 Gold · 35 Silver · ×1 in stock", w.Shown);
        Assert.Equal(["Shop price 1 Gold · 35 Silver", "Sell price " + Sale(Trap)], Costs(w));
        w.Click(Buy(Trap));
        Assert.Equal("is-success: Spring Trap purchased for 1 Gold · 35 Silver.", w.Said);

        string Sale(string id) => ShopRules.FormatPrice(TradeRules.SalePriceOf(ItemRulesTests.Rules.Get(id)!, bonuses));
    }

    static List<string> Costs(ShopWindow w) =>
        [.. w.Q("#shop-detail").Descendants().Where(e => e.HasClass("spell-detail-cost")).Select(e => string.Join(" ", e.ElementChildren.Select(c => c.TextContent)))];

    [Fact]
    public void ForgedPiecesNameTheHerosOwnPricesAndTheirSmithToo()
    {
        using var w = new ShopWindow(place: ShopWindow.Ravenwatch);
        w.Towns.Bonuses = new(DiscountPercent: 10);
        w.Stock(ShopKind.Blacksmith, (ShopWindow.Dagger, 1), (ShopWindow.Offer, 1));
        w.Open("blacksmith");
        var dagger = ItemRulesTests.Rules.Get(ShopWindow.Dagger)!;
        var price = ShopRules.FormatPrice(TradeRules.PriceOf(dagger, new(DiscountPercent: 10)));
        Assert.NotEqual(price, ShopRules.FormatPrice(dagger.PriceSilver));
        Assert.Equal("Shop price " + price, Costs(w)[0]);
        Assert.Equal(price, w.Q(Row(ShopWindow.Dagger) + " .shop-row-price").TextContent);
        w.Rows[1].Focus();
        Assert.Equal("Shop price 5 × Blood Crystal · Ravenwatch blacksmith", Costs(w)[0]);

        // In another place its smith isn't the one who has it.
        using var elsewhere = new ShopWindow(hero: ShopWindow.Hero([ShopWindow.Offer]));
        elsewhere.Open("blacksmith", "sell");
        Assert.Equal("Shop price 5 × Blood Crystal", Costs(elsewhere)[0]);
    }

    [Fact]
    public void ATreasureSeekerCountsInTheShopAndInThePacksDetails()
    {
        // GM6-29: one number everywhere, for a hero who wears one.
        const string Seeker = "artifact-treasure-seeker-artifact-lv1";
        var hero = ShopWindow.Hero([Seeker, Trap]);
        hero = hero with { Gear = hero.GearOrEmpty with { Equipment = hero.GearOrEmpty.Equipment with { Artifact1 = Seeker } } };
        using var w = new ShopWindow(hero: hero);
        w.Open("general", "sell");
        var sale = ShopRules.FormatPrice(TradeRules.SalePriceOf(ItemRulesTests.Rules.Get(Trap)!, new(TreasurePercent: 15)));
        Assert.Equal("86 Silver", sale);
        Assert.Equal($"Spring Trap: Sells for {sale} each · ×1 in your pack", w.Shown);
        Assert.Equal(["Shop price 1 Gold · 50 Silver", "Sell price " + sale], Costs(w));
        var rules = ItemRulesTests.Rules;
        InventoryState pack = new(rules, hero, rules.Context(SheetContext.Plain), DevMode: false);
        Assert.Contains($"<span>Sell price</span><strong>{sale}</strong>", InventoryMarkup.Details(rules.Get(Trap)!, pack), StringComparison.Ordinal);
        Assert.Contains("<span>Sell price</span><strong>75 Silver</strong>", InventoryMarkup.Details(rules.Get(Trap)!, new(rules, ShopWindow.Hero(), pack.Context, DevMode: false)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1440, 950)]
    [InlineData(820, 600)]
    public void AMessageMovesNothing(int width, int height)
    {
        using var w = new ShopWindow(width, height, hero: ShopWindow.Hero([Trap, Trap, Tripwire]));
        w.Open("general", "sell");
        List<Vector4> Places() => [.. new[] { "#shop-workspace", "#shop-detail", "#shop-stock-list", "#shop-status", ".shop-toolbar" }.Select(selector => w.Q(selector).GetBoundingClientRect()).Select(r => new Vector4(r.X, r.Y, r.Width, r.Height))];
        var before = Places();
        w.Press(SellOne(Trap));
        Assert.NotEqual("", w.Said);
        Assert.Equal(before, Places());
        // The longest thing it says stays on the one line too.
        w.Screen.Frame.Say(ShopMarkup.CarriageBought, "success");
        w.H.Frame();
        Assert.Equal(before, Places());
    }

    /// <summary>The smallest window with a larger UI scale: the goods keep a height in which one can be seen, and the window scrolls to what is below.</summary>
    [Theory]
    [InlineData("blacksmith", 0, false)]
    [InlineData("blacksmith", 1, true)]
    [InlineData("apothecary", 1, true)]
    [InlineData("apothecary", 2, true)]
    public void TheGoodsKeepTheirRoomInTheSmallestWindow(string shop, double zoom, bool scrolls)
    {
        using var w = new ShopWindow(820, 600);
        w.H.Settings.ZoomLevel = zoom;
        w.H.Frame();
        _ = shop == "apothecary" ? w.OpenApothecary() : w.Open(shop);
        var list = w.Q($"#{w.Prefix}-stock-list");
        Assert.True(list.ClientHeight >= 60, $"{list.ClientHeight}");
        Assert.True(list.GetBoundingClientRect().Bottom <= w.Q($"#{w.Prefix}-status").GetBoundingClientRect().Y);
        var hall = list.Ancestors().First(one => one.HasClass("shop-hall"));
        Assert.Equal(scrolls, hall.ScrollHeight > hall.ClientHeight);
    }

    /// <summary>In every window a row's words stay in their column beside its picture, whatever the price beside them is.</summary>
    [Theory]
    [InlineData("blacksmith", 560)]
    [InlineData("blacksmith", 610)]
    [InlineData("blacksmith", 700)]
    [InlineData("blacksmith", 820)]
    [InlineData("blacksmith", 821)]
    [InlineData("blacksmith", 900)]
    [InlineData("blacksmith", 1240)]
    [InlineData("blacksmith", 1241)]
    [InlineData("apothecary", 820)]
    [InlineData("apothecary", 821)]
    [InlineData("apothecary", 1240)]
    [InlineData("apothecary", 1241)]
    [InlineData("blacksmith", 985, 1)] // 820.8 px in the page with a UI scale of 120 %
    [InlineData("blacksmith", 1181, 2)] // 820.1 with 144 %
    [InlineData("apothecary", 985, 1)]
    public void ARowsWordsHaveRoomBesideItsPrice(string shop, int width, double zoom = 0)
    {
        using var w = new ShopWindow(width, 900);
        w.H.Settings.ZoomLevel = zoom;
        w.H.Frame();
        _ = shop == "apothecary" ? w.OpenApothecary() : w.Open(shop);
        // The longest price there is, as a dear piece at a high Level has it, and what its button says then.
        foreach (var price in w.Q($"#{w.Prefix}-stock-list").Descendants().Where(one => one.HasClass("shop-row-price")))
            price.TextContent = "12 Platinum · 88 Gold · 88 Silver";
        foreach (var button in w.Q($"#{w.Prefix}-stock-list").Descendants().Where(one => one.Tag == "button"))
            button.TextContent = "Cannot afford";
        w.H.Frame();
        var rows = w.Rows.ToList();
        Assert.NotEmpty(rows);
        foreach (var row in rows)
        {
            UiElement Part(string name) => row.Descendants().First(one => one.HasClass(name));
            var (main, price, actions) = (Part("shop-row-main"), Part("shop-row-price").GetBoundingClientRect(), Part("shop-row-actions").GetBoundingClientRect());
            var words = main.Descendants().First(one => one.Tag == "small");
            Assert.True(words.ScrollWidth <= words.ClientWidth, $"{row.TextContent}: {words.ScrollWidth} in {words.ClientWidth}");
            Assert.True(main.ClientWidth >= 100, $"{row.TextContent}: {main.ClientWidth}");
            Assert.Equal(Part("shop-row-art").GetBoundingClientRect().Right + 10, main.GetBoundingClientRect().X, 0.1);
            Assert.True(price.Height < 30, $"{row.TextContent}: a price {price.Height} px high");
            // Not in the picture's column; where two narrow lists stand beside each other the longest price is wider than the words' and begins under the picture.
            Assert.True(price.X >= main.GetBoundingClientRect().X || width < 820 && price.Y >= Part("shop-row-art").GetBoundingClientRect().Bottom, $"{row.TextContent}: {price} beside the picture");
            Assert.True((price.Right <= actions.X || price.Bottom <= actions.Y) && actions.Right <= row.GetBoundingClientRect().Right, $"{row.TextContent}: {price} {actions}");
        }
    }

    /// <summary>There price and buttons stand beside the name while the whole name fits, and else under it, always together; the same for a row without a price (GM6-140).</summary>
    [Theory]
    [InlineData(1240, "10 Gold", true)]
    [InlineData(1240, "12 Platinum · 88 Gold · 88 Silver", false)]
    [InlineData(960, "10 Gold", false)]
    [InlineData(820, "10 Gold", false)]
    [InlineData(1240, null, true)]
    public void ARowsPriceGoesUnderTheNameOnlyWhereItMust(int width, string? price, bool beside)
    {
        using var w = new ShopWindow(width, 900);
        w.Open("blacksmith");
        foreach (var shown in w.Rows.Select(row => row.Descendants().First(one => one.HasClass("shop-row-price"))).ToList())
            if (price is null)
                shown.Remove();
            else
                shown.TextContent = price;
        w.H.Frame();
        Assert.NotEmpty(w.Rows);
        foreach (var row in w.Rows)
        {
            UiElement Part(string name) => row.Descendants().First(one => one.HasClass(name));
            var (main, actions) = (Part("shop-row-main"), Part("shop-row-actions").GetBoundingClientRect());
            var (name, words) = (main.ElementChildren.First(), main.GetBoundingClientRect());
            Assert.True(name.ScrollWidth <= name.ClientWidth, $"{name.TextContent}: {name.ScrollWidth} in {name.ClientWidth}");
            Assert.Equal(beside, actions.X >= words.Right);
            Assert.Equal(beside, actions.Y < words.Bottom);
            if (price is null)
                continue;
            var coins = Part("shop-row-price").GetBoundingClientRect();
            Assert.True(coins.Right <= actions.X && MathF.Abs(coins.Center.Y - actions.Center.Y) < 2, $"{name.TextContent}: {coins} {actions}");
        }
    }

    [Fact]
    public void TheNextGoodsCanBeReadOnTheDarkRoom()
    {
        // Fault T 15: brown on near black; now in the ink of the line beside it.
        using var w = new ShopWindow();
        w.Open("general");
        Assert.Equal(w.Q("#shop-description").Style!.Color, w.Q("#shop-refresh").Style!.Color);
    }

    [Fact]
    public void TheListStaysWhereItWasScrolled()
    {
        using var w = new ShopWindow();
        w.Open("blacksmith");
        w.Q("#shop-stock-list").ScrollTop = 90;
        w.H.Frame();
        w.Press("#shop-stock-list [data-buy-item]");
        Assert.StartsWith("is-success", w.Said, StringComparison.Ordinal);
        Assert.Equal(90, w.Q("#shop-stock-list").ScrollTop);
    }

    [Theory]
    [InlineData(720, "New goods in 12 hours")]
    [InlineData(719.5, "New goods in 11 hours")]
    [InlineData(120, "New goods in 2 hours")]
    [InlineData(119, "New goods in 1 hour")]
    [InlineData(60, "New goods in 1 hour")]
    [InlineData(59, "New goods in less than an hour")]
    [InlineData(0.5, "New goods in less than an hour")]
    public void TheCountdownCountsWholeHours(double minutes, string says) => Assert.Equal(says, ShopMarkup.NextGoods(minutes));

    [Theory]
    [InlineData(ShopKind.Blacksmith, true, 0, "The racks are empty. Staffs and wands are sold at the Magic Tower. Clothing is the Tailor's.")]
    [InlineData(ShopKind.Blacksmith, false, 1, "1 weapon or armor piece is on the racks. Clothing is the Tailor's.")]
    [InlineData(ShopKind.Blacksmith, false, 6, "6 weapons and armor pieces are on the racks. Clothing is the Tailor's.")]
    [InlineData(ShopKind.Tailor, true, 0, "The rails are empty.")]
    [InlineData(ShopKind.Tailor, true, 1, "1 piece of clothing hangs on the rails.")]
    [InlineData(ShopKind.Tailor, true, 2, "2 pieces of clothing hang on the rails.")]
    [InlineData(ShopKind.General, true, 0, "The shelves are empty.")]
    [InlineData(ShopKind.General, true, 1, "1 ware for the road is on the shelves.")]
    [InlineData(ShopKind.General, true, 3, "3 wares for the road are on the shelves.")]
    public void ItSaysWhatIsLeft(ShopKind shop, bool castleCity, int left, string says) => Assert.Equal(says,
        ShopMarkup.Description(shop, [new() { Item = Trap }, .. Enumerable.Repeat(new ShopEntry { Item = Trap, Quantity = 2 }, left)], castleCity));
}
