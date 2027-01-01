using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.Shops;
using Statventure.Game.Data.World;
using Statventure.Game.Screens.Shops;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// What the shops' windows leave behind for a save (<see cref="TownShops.State"/>, GM6 step A8), done with their own buttons: every item
/// sold, potion brewed and piece reforged counted once, and of the goods only those of now; and that the save has it (GM6-202), goods too
/// that were only looked at.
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

    // ---------- In the save (GM6-202) ----------

    static SaveGame InTheFile(ShopWindow w) => w.H.Storage.Saves.Load<SaveGame>(w.S.Session.CurrentSlot!).Value!;

    /// <summary>What is saved from now on, in order.</summary>
    static List<SaveGame> Saves(ShopWindow w)
    {
        var saves = new List<SaveGame>();
        w.S.Session.Saved += () => saves.Add(w.S.Session.Current!);
        return saves;
    }

    /// <summary>The character left, and opened from the file.</summary>
    static void Again(ShopWindow w, string? slot = null)
    {
        slot ??= w.S.Session.CurrentSlot!;
        w.S.Session.Leave();
        w.H.Frame();
        Assert.True(w.S.Session.Open(slot).Opened);
        w.H.Frame();
    }

    /// <summary>Goods that were only looked at are on the shelves at the next start too: they are drawn once in their twelve hours (fault T 1).</summary>
    [Fact]
    public void GoodsThatWereOnlyLookedAtAreKept()
    {
        using var w = new ShopWindow();
        var (before, saves) = (w.S.Session.Current!, Saves(w));
        w.Open("blacksmith");
        // Saved as they are laid out, in one save, and nothing else with them.
        Assert.Equal(before with { Towns = w.Towns.State }, Assert.Single(saves));
        Assert.Equal(saves[0], InTheFile(w));
        Assert.NotEmpty(w.Towns.Stocks.Settlements["alderkeep"].Blacksmith);
        var smiths = w.Lines;
        // The tailor's came with them; another look at goods that are there saves nothing.
        w.Open("tailor");
        w.Open("blacksmith");
        Assert.Single(saves);
        w.OpenApothecary();
        Assert.Equal(2, saves.Count);
        var (hers, towns) = (w.Lines, w.Towns.State);

        Again(w);
        Assert.Equal(towns, w.Towns.State);
        Assert.NotSame(towns, w.Towns.State);
        w.Open("blacksmith");
        Assert.Equal(smiths, w.Lines);
        w.OpenApothecary();
        Assert.Equal(hers, w.Lines);
        Assert.Equal(2, saves.Count);
        // Twelve hours on there are others.
        w.Towns.Minutes = 720;
        w.Open("blacksmith");
        Assert.NotEqual(smiths, w.Lines);
        Assert.Equal(w.Towns.State, InTheFile(w).Towns);
        // Two shops' drawn in one go are one save.
        w.H.Key("Escape", "Escape");
        w.Towns.Minutes = 1440;
        saves.Clear();
        w.Document.RunScript(() => Assert.Equal((true, true), (w.Towns.StockUp(), w.Towns.StockUpApothecary())));
        Assert.Equal(w.Towns.State, Assert.Single(saves).Towns);
    }

    /// <summary>Saving goods that are shown already doesn't write the window anew under the pointer.</summary>
    [Fact]
    public void TheWindowIsntWrittenTwiceForItsGoods()
    {
        using var w = new ShopWindow();
        UiElement Row(string shop) => w.Q($"#{shop}-stock-list").ElementChildren.First();
        UiElement row = null!;
        w.Document.RunScript(() =>
        {
            w.Screen.Open(ShopKind.Blacksmith);
            row = Row("shop");
            Assert.Null(w.S.Session.Current!.Towns);
        });
        Assert.NotNull(w.S.Session.Current!.Towns);
        Assert.Same(row, Row("shop"));
        // Any other change does, and the goods' own no more.
        w.S.Session.Change(save => save with { Hero = save.Hero with { Purse = new() } });
        Assert.NotSame(row, Row("shop"));
        w.H.Key("Escape", "Escape");
        w.Document.RunScript(() =>
        {
            w.Apothecary.Open();
            row = Row("apothecary");
            Assert.Empty(w.S.Session.Current!.Towns!.Stocks.Apothecaries);
        });
        Assert.NotEmpty(w.S.Session.Current!.Towns!.Stocks.Apothecaries);
        Assert.Same(row, Row("apothecary"));
        w.S.Session.Change(save => save with { Hero = save.Hero with { Purse = new() { Gold = 9 } } });
        Assert.NotSame(row, Row("apothecary"));
    }

    /// <summary>What is paid and what is got for it, on the shelf, in the pack, in the recipes and in the counts, is one save: each thing a shop does, and the file as it then is.</summary>
    [Fact]
    public void EverythingAShopDoesIsOneSaveOfTheHeroAndTheTowns()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([.. ShopWindow.Arms, Mint, Berry, Reed], purse: (0, 0, 90)));
        w.Open("blacksmith");
        var (hero, towns, saves) = (w.Now, w.Towns.State, Saves(w));
        void One(string what, Action act)
        {
            saves.Clear();
            act();
            var saved = Assert.Single(saves);
            Assert.True(saved == InTheFile(w) && saved.Towns == w.Towns.State, what);
            Assert.True(saved.Hero != hero && saved.Towns != towns, what);
            (hero, towns) = (saved.Hero, saved.Towns!);
        }

        One("a purchase", () => w.Press("[data-buy-item]"));
        w.Click("#shop-sell-mode");
        One("a sale", () => w.Click($"[data-sell-item=\"{ShopWindow.Dagger}\"]"));
        w.Click("#shop-reforge-mode");
        w.Lay(ShopWindow.Bow);
        w.Choose(1, "Damascus Steel", "Dwarven");
        One("a reforge", () => w.Click("#reforge-button"));
        w.OpenApothecary();
        (hero, towns) = (w.Now, w.Towns.State);
        w.Click("#apothecary-ingredients-mode");
        One("an ingredient", () => w.Press($"[data-buy-item=\"{w.Towns.Herbs.Ingredients[0].Item}\"]"));
        w.Click("#apothecary-recipes-mode");
        One("a recipe", () => w.Press("[data-learn-recipe]"));
        w.Click("#apothecary-brewing-mode");
        w.Click($"[data-use-recipe=\"{Health}\"]");
        One("a potion", () => w.Click(Brew));
        Assert.Equal((1, 1, 1, 1, 1), (towns.ItemsSold, towns.PotionsBrewed, towns.ItemsReforged, towns.BowsReforged, towns.Recipes.Count));
        Assert.Contains(towns.Stocks.Settlements["alderkeep"].Blacksmith, ware => ware.Quantity == 0);

        // All of it there again, and known: the recipe isn't taught twice.
        Again(w);
        Assert.Equal((hero, towns), (w.Now, w.Towns.State));
        w.OpenApothecary("recipes");
        Assert.DoesNotContain(w.Rows, row => row.GetAttribute("data-shop-entry") == towns.Recipes[0] && !row.HasClass("is-sold-out"));
        Assert.True(w.Towns.Look()!.Alchemy.Known(w.Towns.Learned).Contains(towns.Recipes[0]));
    }

    [Fact]
    public void EveryCharacterHasTownsOfTheirOwn()
    {
        using var w = new ShopWindow();
        w.Open("blacksmith");
        var (his, slot) = (w.Towns.State, w.S.Session.CurrentSlot!);
        SheetHeroes.OpenNew(w.S);
        Assert.Equal((new TownState(), null), (w.Towns.State, w.S.Session.Current!.Towns));
        w.Open("blacksmith");
        var hers = w.Towns.State;
        Assert.NotEqual(his, hers);
        Assert.Equal(hers, InTheFile(w).Towns);
        Again(w, slot);
        Assert.Equal(his, w.Towns.State);
        // Goods drawn for one who is left the same moment are nobody else's.
        w.Towns.Minutes = 720;
        w.Screen.Open(ShopKind.Tailor);
        Again(w, "mira-of-the-vale");
        Assert.Equal((hers, hers), (w.Towns.State, InTheFile(w).Towns));
    }

    /// <summary>The shops' hour is the one the character was saved at.</summary>
    [Fact]
    public void TheHourIsTheWorldsAsACharacterIsOpened()
    {
        using var w = new ShopWindow();
        w.S.Session.Change(save => save with { World = new() { Minute = 5_000.5 } });
        Assert.Equal(600, w.Towns.Minutes);
        Again(w);
        Assert.Equal(5_000.5, w.Towns.Minutes);
        w.Open("blacksmith");
        Assert.Equal(StockRules.Window(5_000.5), InTheFile(w).Towns!.Stocks.Settlements["alderkeep"].Window);
        // One without a world has a new hero's hour, not the last one's.
        SheetHeroes.OpenNew(w.S);
        Assert.Equal((null, TownShops.FirstMinute), (w.S.Session.Current!.World, w.Towns.Minutes));
    }

    /// <summary>The settlement the hero stands in, for the map's steps: a castle city or not, its region's; none on the road, nor in a keep that lets nobody in but Vampires.</summary>
    [Fact]
    public void ThePlaceIsTheSettlementTheHeroStandsIn()
    {
        var continent = WorldDataTests.Continent;
        var start = WorldState.New(continent, 1);
        ShopPlace? In(string region, string place, params string[] classes)
        {
            var at = continent.Region(region).Record.Places.Single(one => one.Id == place).At;
            return ShopPlace.Of(continent, start.At(continent, continent.Region(region).ToContinent(at)), classes.Length == 0 ? null : classes.ToHashSet());
        }
        Assert.Equal(ShopWindow.Alderkeep, ShopPlace.Of(continent, start));
        Assert.Equal(ShopWindow.Alderkeep, In("alder-vale", "alderkeep"));
        Assert.Equal(ShopWindow.Millhaven, In("alder-vale", "millhaven"));
        Assert.Equal(ShopWindow.Ravenwatch, In("duskpine-forest", "ravenwatch"));
        // A step out of the gate, on the road.
        Assert.Null(ShopPlace.Of(continent, start.At(continent, new(start.Standing().X + 60, start.Standing().Y))));
        Assert.Null(In("bloodstone-coast", "nocturne-keep"));
        Assert.Null(In("bloodstone-coast", "nocturne-keep", "paladin"));
        Assert.Equal(new ShopPlace(new("nocturne-keep", "bloodstone-coast", CastleCity: true, Vampiric: true), "Nocturne Keep"), In("bloodstone-coast", "nocturne-keep", "vampire"));
    }
}
