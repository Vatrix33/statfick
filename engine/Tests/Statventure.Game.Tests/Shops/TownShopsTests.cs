using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// What the shops' windows leave behind for a save (<see cref="TownShops.State"/>, GM6 step A8), done with their own buttons: every item
/// sold, potion brewed and piece reforged counted once, and of the goods only those of now.
/// </summary>
public class TownShopsTests
{
    const string Mint = "ingredient-meadowmint", Berry = "ingredient-redcap-berry", Reed = "ingredient-riverreed", Health = "consumable-potion-of-lesser-health";
    const string Brew = "[data-cauldron-brew]";

    static (int, int, int, int) Counts(ShopWindow w) => (w.Towns.State.ItemsSold, w.Towns.State.PotionsBrewed, w.Towns.State.ItemsReforged, w.Towns.State.BowsReforged);

    [Fact]
    public void WhatIsSoldBrewedAndReforgedIsCounted()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([.. ShopWindow.Arms, .. Enumerable.Repeat(new[] { Mint, Berry, Reed }, 2).SelectMany(three => three)]));
        Assert.Equal((0, 0, 0, 0), Counts(w));
        // One dagger, then the other two at once.
        w.Open("blacksmith", "sell");
        w.Click($"[data-sell-item=\"{ShopWindow.Dagger}\"]");
        Assert.Equal((1, 0, 0, 0), Counts(w));
        w.Click($"[data-sell-all-item=\"{ShopWindow.Dagger}\"]");
        if (w.Asks)
            w.Answer();
        Assert.Equal((3, 0, 0, 0), Counts(w));
        // A bow on the anvil, once it is paid for.
        w.Click("#shop-reforge-mode");
        w.Click("[data-reforge-slot]");
        w.Click($"[data-reforge-piece=\"player|{ShopWindow.Bow}|spare\"]");
        w.Click(ShopWindow.Part(1));
        w.Option("Damascus Steel", "Dwarven").Descendants().First(e => e.Tag == "button").Click();
        Assert.Equal((3, 0, 0, 0), Counts(w));
        w.Click("#reforge-button");
        Assert.Equal((3, 0, 1, 1), Counts(w));

        // At the Apothecary's counter too.
        w.OpenApothecary("sell");
        w.Click($"[data-sell-item=\"{Mint}\"]");
        Assert.Equal((4, 0, 1, 1), Counts(w));

        // A potion a brew, none for one that can't be made.
        w.Click("#apothecary-brewing-mode");
        w.Click(Brew);
        Assert.Equal((4, 0, 1, 1), Counts(w));
        w.Click($"[data-use-recipe=\"{Health}\"]");
        w.Click(Brew);
        Assert.StartsWith("is-success", w.Said, StringComparison.Ordinal);
        Assert.Equal((4, 1, 1, 1), Counts(w));

        var before = w.Towns.State;
        SheetHeroes.OpenNew(w.S);
        Assert.Equal(new TownState(), w.Towns.State);
        Assert.NotEqual(new TownState(), before);
    }

    /// <summary>What is saved after a brew and after a sale has it counted already: a game closed right then forgets neither.</summary>
    [Fact]
    public void ABrewIsCountedBeforeItIsSaved()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Mint, Berry, Reed]));
        w.OpenApothecary("brewing");
        w.Click($"[data-use-recipe=\"{Health}\"]");
        var saved = new List<(int, int, int, int)>();
        w.S.Session.Saved += () => saved.Add(Counts(w));
        w.Click(Brew);
        w.Click("#apothecary-sell-mode");
        w.Click($"[data-sell-item=\"{Health}\"]");
        Assert.Equal([(0, 1, 0, 0), (1, 1, 0, 0)], saved);
    }

    [Fact]
    public void OnlyTheGoodsOfThisWindowAreKept()
    {
        using var w = new ShopWindow();
        w.Open("blacksmith");
        w.Towns.Place = ShopWindow.Millhaven;
        w.Open("tailor");
        w.OpenApothecary();
        Assert.Equal(["alderkeep", "millhaven"], w.Towns.Stocks.Settlements.Keys.Order());
        Assert.Equal(["millhaven"], w.Towns.Stocks.Apothecaries.Keys);
        var here = w.Towns.Stocks.Settlements["millhaven"];

        // Another look changes nothing; new goods anywhere, and the last window's are gone everywhere.
        Assert.False(w.Towns.StockUp());
        Assert.Same(here, w.Towns.Stocks.Settlements["millhaven"]);
        // The Apothecary's window is closed, the Tailor's behind it isn't: it has its new goods at once.
        w.H.Key("Escape", "Escape");
        w.Towns.Minutes = 720;
        Assert.Equal(["millhaven"], w.Towns.Stocks.Settlements.Keys);
        Assert.Empty(w.Towns.Stocks.Apothecaries);
        Assert.True(w.Towns.StockUpApothecary());
        Assert.Equal((1, 1), (w.Towns.Stocks.Settlements.Count, w.Towns.Stocks.Apothecaries.Count));
        // With no shop open, the Apothecary's new goods alone clear the others' old ones away.
        w.H.Key("Escape", "Escape");
        w.Towns.Minutes = 1440;
        Assert.Equal((1, 1), (w.Towns.Stocks.Settlements.Count, w.Towns.Stocks.Apothecaries.Count));
        Assert.True(w.Towns.StockUpApothecary());
        Assert.Equal((0, 1), (w.Towns.Stocks.Settlements.Count, w.Towns.Stocks.Apothecaries.Count));
    }
}
