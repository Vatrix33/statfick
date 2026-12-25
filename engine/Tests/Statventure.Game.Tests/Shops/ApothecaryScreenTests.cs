using System.Numerics;
using System.Text.Json.Nodes;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Shops;
using Statventure.Game.Settings;
using Statventure.Game.Sounds;
using Statventure.Packs;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The Apothecary's window's behaviour (GM6 step B4; Docs/Game/Towns.md, "How it works"): her five menus, buying, learning,
/// the cauldron with mouse and keyboard, selling, goods that change, and that everything can be reached and read. What every
/// shop's window does alike is held by <see cref="ShopScreenTests"/>; that hers looks like the old one is
/// <see cref="ApothecaryReferenceTests"/>'.
/// </summary>
public class ApothecaryScreenTests
{
    const string Mint = "ingredient-meadowmint", Berry = "ingredient-redcap-berry", Reed = "ingredient-riverreed", Moss = "ingredient-clearwater-moss", Edelweiss = "ingredient-cloudbreak-edelweiss";
    const string Health = "consumable-potion-of-lesser-health", Mana = "consumable-potion-of-lesser-mana", Vigor = "consumable-draught-of-vigor", Viper = "consumable-viper-flask";
    const string Tonic = "consumable-manaflow-tonic", Catseye = "consumable-catseye-potion", Trap = "consumable-spring-trap";

    static readonly string[] Menus = ["potions", "ingredients", "brewing", "recipes", "sell"];

    static string Row(string id) => $"#apothecary-stock-list [data-shop-entry=\"{id}\"]";
    static string Buy(string id) => $"[data-buy-item=\"{id}\"]";
    static string Learn(string id) => $"[data-learn-recipe=\"{id}\"]";
    static string Use(string id) => $"[data-use-recipe=\"{id}\"]";
    static string SellOne(string id) => $"[data-sell-item=\"{id}\"]";
    static string SellAll(string id) => $"[data-sell-all-item=\"{id}\"]";
    static string Herb(string id) => $"[data-cauldron-add=\"{id}\"]";
    static string Box(int number) => $"[data-cauldron-slot=\"{number - 1}\"]";
    const string Brew = "[data-cauldron-brew]", Clear = "[data-cauldron-clear]", Field = ".cauldron-result", Panel = "#apothecary-cauldron";

    static ShopEntry Of(string id, int count) => new() { Item = id, Quantity = count };

    static void Focuses(ShopWindow w, string selector) => Assert.Same(w.Q(selector), w.Document.FocusedElement);

    static void Enter(ShopWindow w, string selector)
    {
        w.Q(selector).Focus();
        w.H.Key("Enter", "Enter");
    }

    static string Line(ShopWindow w) => w.Q("#apothecary-description").TextContent;
    static string Refresh(ShopWindow w) => w.Q("#apothecary-refresh").TextContent;

    /// <summary>The boxes' words, then the field's on the pot.</summary>
    static List<string> Pot(ShopWindow w) => [.. Enumerable.Range(1, 3).Select(box => w.Q(Box(box)).TextContent), string.Join(" / ", w.Q(Field).Descendants().Where(e => e.Tag is "strong" or "small").Select(e => e.TextContent))];

    /// <summary>The pack's ingredients as they are offered, "(off)" where none is left.</summary>
    static List<string> Herbs(ShopWindow w) => [.. w.Q(".cauldron-pack").ElementChildren.Where(e => e.Tag == "button").Select(e => e.TextContent + (Off(e) ? " (off)" : ""))];

    static bool Off(UiElement button) => button.GetAttribute("aria-disabled") == "true";

    static IReadOnlyList<string> Pack(ShopWindow w) => w.Now.GearOrEmpty.Items.Skip(2).ToList();

    static ShopWindow Window(params string[] pack) => new(hero: ShopWindow.Hero(pack));

    // ---------- Who can open it, and its menus ----------

    [Fact]
    public void ItOpensOnlyWhereTheHeroMayTradeAndShutsWhenThatEnds()
    {
        using var w = new ShopWindow();
        w.Towns.Place = null;
        Assert.False(w.H.Ui.Commands.Run(ApothecaryScreen.OpenCommand));
        w.Apothecary.Open();
        Assert.False(w.Apothecary.IsOpen);
        w.Towns.Place = ShopWindow.Millhaven;
        w.Towns.Busy = () => true;
        Assert.False(w.H.Ui.Commands.Run(ApothecaryScreen.OpenCommand));
        w.Towns.Busy = () => false;
        w.OpenApothecary();
        Assert.Equal("MILLHAVEN · APOTHECARY", w.Q("#apothecary-eyebrow").TextContent);
        w.Towns.Busy = () => true;
        Assert.False(w.Apothecary.IsOpen);
        w.Towns.Busy = () => false;
        w.OpenApothecary();
        w.Towns.Place = ShopWindow.Ravenwatch;
        Assert.False(w.Apothecary.IsOpen);
        w.OpenApothecary();
        w.S.Session.Leave();
        w.H.Frame();
        Assert.False(w.Apothecary.IsOpen);
    }

    [Fact]
    public void WithoutAMapDevModeOpensItWhereNoRegionHasRarerIngredients()
    {
        using var w = new ShopWindow();
        w.Towns.Place = null;
        w.H.Settings.DevMode = true;
        w.OpenApothecary();
        Assert.Equal("NOWHERE · APOTHECARY", w.Q("#apothecary-eyebrow").TextContent);
        Assert.True(w.Rows.Count > w.Towns.AlwaysAtApothecary.Count);
        w.Click("#apothecary-ingredients-mode");
        Assert.Equal("Every common ingredient. This region has no rarer ones of its own.", Line(w));
        Assert.True(w.Rows.Count > 10);
        w.Click("#apothecary-recipes-mode");
        Assert.Equal(3, w.Rows.Count);
    }

    /// <summary>A mod's names without a space in them, longer than a row or a box of the cauldron: both stay as wide as they are, and Brew can be pressed.</summary>
    [Theory]
    [InlineData(1440, 950)]
    [InlineData(820, 600)]
    public void AWordLongerThanItsLineWidensNoRowAndNoBox(int width, int height)
    {
        using var w = new ShopWindow(width, height);
        w.OpenApothecary();
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero([Mint, Mint, Mint, Berry, Reed]) });
        // The game's longest name isn't cut off in the pot.
        var recipes = w.Towns.Look()!.Items.Catalogue.Recipes.Keys;
        var longest = recipes.MaxBy(recipe => w.Towns.Look()!.Items.GetOrUnavailable(recipe).Name.Length)!;
        w.Towns.Learned = [longest];
        w.Click("#apothecary-brewing-mode");
        w.Click(Use(longest));
        Assert.All(w.Q(Field).Descendants().Where(one => one.Tag is "strong" or "small"), text => Assert.True(text.ScrollWidth <= text.ClientWidth, $"{text.TextContent}: {text.ScrollWidth} in {text.ClientWidth}"));
        w.Click(Use(Health));
        var (row, box, herb, field) = (w.Rows[0], w.Q(Box(1)), w.Q(Herb(Mint)), w.Q(Field));
        var before = new[] { row, box }.Select(one => one.GetBoundingClientRect().Width).ToList();
        foreach (var text in row.Descendants().Where(one => one.Tag is "strong" or "small").Append(box).Append(herb).Concat(field.Descendants().Where(one => one.Tag is "strong" or "small")))
            text.TextContent = new string('W', 90);
        w.H.Frame();
        Assert.Equal(before, new[] { row, box }.Select(one => one.GetBoundingClientRect().Width));
        foreach (var scroller in new[] { w.Q("#apothecary-stock-list"), w.Q(Panel), row, box, herb })
            Assert.True(scroller.ScrollWidth <= scroller.ClientWidth, $"{w.H.Document.ViewportSize}: {scroller.ClassName} {scroller.ScrollWidth} in {scroller.ClientWidth}");
        Assert.True(field.GetBoundingClientRect().Bottom <= w.Q(Brew).GetBoundingClientRect().Top, "the pot's field covers Brew");

        // The same in the details beside the list, or under it.
        w.Click("#apothecary-sell-mode");
        w.Q("#apothecary-detail").Append("p", null, new string('W', 90));
        w.H.Frame();
        Assert.True(w.Rows[0].GetBoundingClientRect().Right <= width, $"{w.Rows[0].GetBoundingClientRect()}");
    }

    [Fact]
    public void EachMenuShowsItsOwnAndSheOpensOnPotions()
    {
        using var w = new ShopWindow();
        w.OpenApothecary();
        foreach (var (menu, layout, title) in new[] { ("potions", "buy", "On the shelves"), ("ingredients", "buy", "Ingredients"), ("brewing", "brewing", "Your recipes"), ("recipes", "buy", "Recipes for sale"), ("sell", "sell", "Your pack") })
        {
            w.Click($"#apothecary-{menu}-mode");
            var tabs = w.Q("#apothecary-mode-tabs").ElementChildren.ToList();
            Assert.Equal(Menus, tabs.Select(tab => tab.GetAttribute("data-shop-tab")));
            Assert.Equal([menu], tabs.Where(tab => tab.HasClass("is-active") && tab.GetAttribute("aria-pressed") == "true").Select(tab => tab.GetAttribute("data-shop-tab")));
            Assert.Equal((layout, title), (w.Q("#apothecary-workspace").GetAttribute("data-mode"), w.Q("#apothecary-list-title").TextContent));
            // In Brewing the cauldron stands where the details are.
            Assert.Equal((menu == "brewing", menu != "brewing"), (w.Q("#apothecary-detail").Parent!.Hidden, w.Q(Panel).Hidden));
            Assert.Equal(menu == "brewing" ? "Known recipes: 2 of 62" : "New goods in 2 hours", Refresh(w));
        }
        Assert.Equal("You carry no potions, poisons or ingredients.", w.Q("#apothecary-stock-list").TextContent);
        w.H.Key("Escape", "Escape");
        w.OpenApothecary();
        Assert.Equal("potions", w.Apothecary.Frame.Mode);
        Assert.False(w.Q("#apothecary-detail").Parent!.Hidden);
    }

    [Fact]
    public void NothingIsShownInFullUntilItIsPointedAt()
    {
        using var w = new ShopWindow();
        w.OpenApothecary();
        Assert.Equal("Hover over an entry to see it in full.", w.Shown);
        Assert.DoesNotContain(w.Rows, row => row.HasClass("is-previewed"));
        w.H.Move(w.H.Middle(w.Rows[1]));
        Assert.Equal("Potion of Lesser Mana: Price 4 Gold", w.Shown);
        Assert.Equal($"large {Mana} on ", w.Views.Shown.Values.Last());
        // Another menu begins anew.
        w.Click("#apothecary-recipes-mode");
        Assert.Equal("Hover over an entry to see it in full.", w.Shown);
    }

    // ---------- Buying ----------

    [Fact]
    public void WhatSheAlwaysHasNeverRunsOutAndTheRestDoes()
    {
        using var w = new ShopWindow();
        w.Stock(new ApothecaryStock { Potions = [Of(Vigor, 2), Of(Viper, 0)] });
        w.OpenApothecary();
        Assert.Equal(["Potion of Lesser Health: Buy", "Potion of Lesser Mana: Buy", "Potion of Health: Buy", "Potion of Mana: Buy", "Draught of Vigor: Buy", "Viper Flask: Sold out (off)"], w.Lines);
        Assert.Equal([Viper], w.Rows.Where(row => row.HasClass("is-sold-out")).Select(row => row.GetAttribute("data-shop-entry")));
        Assert.Equal("Health and Mana Potions are always in stock. 2 other potions and poisons, restocked every 12 hours.", Line(w));
        var before = w.Now;
        foreach (var owned in new[] { 1, 2, 3 })
        {
            Enter(w, Buy(Health));
            Assert.Equal("is-success: Potion of Lesser Health purchased for 4 Gold · 50 Silver.", w.Said);
            Assert.Contains($"Potion · always in stock · ×{owned} owned", w.Q(Row(Health)).TextContent, StringComparison.Ordinal);
            Focuses(w, Buy(Health));
        }
        Assert.Equal(ShopRules.WalletValue(before.Purse) - 3 * 450, ShopRules.WalletValue(w.Now.Purse));
        Assert.Equal(ShopRules.FormatPrice(ShopRules.WalletValue(w.Now.Purse)), w.Q("#apothecary-purse").TextContent);
        Enter(w, Buy(Vigor));
        Assert.Contains("Potion · ×1 available · ×1 owned", w.Q(Row(Vigor)).TextContent, StringComparison.Ordinal);
        Assert.Equal("Draught of Vigor: Price 3 Gold · 50 Silver", w.Shown);
        Enter(w, Buy(Vigor));
        // The last one: the focus is on its row, and Escape still closes (fault T 7).
        Assert.Equal(("Draught of Vigor: Sold out (off)", "Draught of Vigor: Sold out"), (w.Lines[4], w.Shown));
        Focuses(w, Row(Vigor));
        Assert.Equal([Health, Health, Health, Vigor, Vigor], Pack(w));
        w.H.Key("Escape", "Escape");
        Assert.False(w.Apothecary.IsOpen);
    }

    [Fact]
    public void IngredientsAreCountedAsTheyGo()
    {
        using var w = new ShopWindow(place: ShopWindow.Ravenwatch);
        w.OpenApothecary("ingredients");
        var rarer = w.Towns.RarerIngredients;
        Assert.InRange(rarer, 2, 20);
        Assert.Equal($"Every common ingredient, and {rarer} of this region's rarer ones.", Line(w));
        Assert.Contains("Ingredient · ×10 available · ×0 owned", w.Q(Row(Mint)).TextContent, StringComparison.Ordinal);
        w.Click(Buy(Mint));
        Assert.Contains("Ingredient · ×9 available · ×1 owned", w.Q(Row(Mint)).TextContent, StringComparison.Ordinal);
        Assert.Equal([Mint], Pack(w));
    }

    [Fact]
    public void WhatIsGoneOrTooDearIsntSold()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero(purse: (40, 4, 0)));
        w.Stock(new ApothecaryStock { Potions = [Of(Vigor, 2), Of(Viper, 0)], Recipes = [Tonic] });
        w.OpenApothecary();
        Assert.Equal(["Potion of Lesser Health: Cannot afford (off)", "Potion of Lesser Mana: Buy"], w.Lines[..2]);
        // Gone comes before too dear.
        Assert.Equal("Viper Flask: Sold out (off)", w.Lines[^1]);
        // The shelf changed and the window hasn't been told (GM6-P4).
        var before = w.Now;
        w.Stock(new ApothecaryStock { Potions = [Of(Viper, 1)], Recipes = [Catseye] });
        w.H.Move(w.H.Middle(w.Q(Row(Vigor))));
        Assert.Equal("Draught of Vigor: Sold out", w.Shown);
        w.Click(Buy(Vigor));
        Assert.Equal("is-error: Draught of Vigor is no longer on the shelf.", w.Said);
        Assert.Equal("Viper Flask: Cannot afford (off)", w.Lines[^1]);
        Assert.Equal(SoundNames.Refused, w.H.Sounds[^1]);
        Assert.Same(before, w.Now);
        // It is bought from the goods of now, if the hour passed while no window was open.
        w.H.Key("Escape", "Escape");
        w.Towns.Minutes = 1440;
        Assert.NotNull(w.Towns.Buy(ShopKind.Apothecary, Viper));
        Assert.Equal(StockRules.Window(1440), w.Towns.Herbs.Window);
    }

    // ---------- Recipes ----------

    [Fact]
    public void ARecipeBoughtIsTheHerosForGood()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero(purse: (0, 0, 3)));
        w.Stock(new ApothecaryStock { Recipes = [Tonic, Catseye, Vigor] });
        w.OpenApothecary("recipes");
        Assert.Equal("Three recipes you don't know yet. A recipe is yours for good once bought.", Line(w));
        w.Rows[0].Focus();
        Assert.Equal("Manaflow Tonic: Recipe price 1 Platinum · 10 Gold · teaches you to brew it from Clearwater Moss, Elemental Essence, Jungle Orchid", w.Shown);
        Enter(w, Learn(Tonic));
        Assert.Equal("is-success: You learn to brew Manaflow Tonic. It is in your recipe list.", w.Said);
        Assert.Equal((90 + 100, "1 Platinum · 90 Gold"), ((int)ShopRules.WalletValue(w.Now.Purse) / 100, w.Q("#apothecary-purse").TextContent));
        Assert.Equal(["Recipe: Catseye Potion: Buy", "Recipe: Draught of Vigor: Buy"], w.Lines);
        Assert.Equal("Two recipes you don't know yet. A recipe is yours for good once bought.", Line(w));
        // The details go on to the first entry (GM6-33), the focus to the row now in its place.
        Assert.StartsWith("Catseye Potion: Recipe price 1 Platinum ·", w.Shown, StringComparison.Ordinal);
        Focuses(w, Row(Catseye));
        w.Click(Learn(Catseye));
        Assert.Equal("One recipe you don't know yet. A recipe is yours for good once bought.", Line(w));
        w.Click(Learn(Vigor));
        Assert.Equal("You have learned every recipe here. New goods bring others.", Line(w));
        Assert.Equal("You know every recipe on offer here.", w.Q("#apothecary-stock-list").TextContent);
        Focuses(w, "#apothecary-recipes-mode");
        Assert.Equal([Tonic, Catseye, Vigor], w.Towns.Learned);
        Assert.Empty(Pack(w));
        w.Click("#apothecary-brewing-mode");
        Assert.Equal(["Draught of Vigor: View", "Potion of Lesser Health: View", "Potion of Lesser Mana: View", "Catseye Potion: View", "Manaflow Tonic: View"], w.Lines);
        Assert.Equal("Known recipes: 5 of 62", Refresh(w));
        // And it can be brewed.
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero(w.Towns.Look()!.Items.Catalogue.Recipes[Tonic].Ingredients) });
        w.H.Frame();
        w.Click(Use(Tonic));
        w.Click(Brew);
        Assert.Equal([Tonic], Pack(w));

        // Another character hasn't learned them.
        SheetHeroes.OpenNew(w.S);
        Assert.Empty(w.Towns.Learned);
    }

    [Fact]
    public void ARecipeThatIsGoneOrTooDearIsntTaught()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero(purse: (0, 100, 0)));
        w.Stock(new ApothecaryStock { Recipes = [Tonic, Catseye] });
        w.OpenApothecary("recipes");
        Assert.Equal(["Recipe: Manaflow Tonic: Cannot afford (off)", "Recipe: Catseye Potion: Buy"], w.Lines);
        w.Stock(new ApothecaryStock { Recipes = [Vigor] });
        var before = w.Now;
        w.Click(Learn(Catseye));
        Assert.Equal("is-error: That recipe is no longer on offer.", w.Said);
        Assert.Equal(["Recipe: Draught of Vigor: Buy"], w.Lines);
        Assert.Equal(SoundNames.Refused, w.H.Sounds[^1]);
        Assert.Same(before, w.Now);
        w.Towns.Busy = () => true;
        Assert.Null(w.Towns.Learn(Vigor));
        w.Towns.Busy = () => false;
        // And it is of the goods of now, if the hour passed while no window was open.
        w.H.Key("Escape", "Escape");
        w.Stock(new ApothecaryStock { Recipes = [Tonic] });
        w.Towns.Learned = [.. w.Towns.Look()!.Items.Catalogue.Recipes.Keys.Except([Vigor])];
        w.Towns.Minutes = 1440;
        Assert.Null(w.Towns.Learn(Vigor)?.Refusal);
    }

    [Fact]
    public void ADiscountCountsForRecipesToo()
    {
        // GM6-37: ten times what the potion costs this hero. The purse is enough for both only at the lower prices.
        using var w = new ShopWindow(hero: ShopWindow.Hero(purse: (65, 34, 0)));
        w.Towns.Bonuses = new(DiscountPercent: 10);
        w.Stock(new ApothecaryStock { Potions = [Of(Vigor, 1)], Recipes = [Vigor] });
        w.OpenApothecary();
        Assert.Equal("3 Gold · 15 Silver", w.Q(Row(Vigor) + " .shop-row-price").TextContent);
        w.Click("#apothecary-recipes-mode");
        Assert.Equal("31 Gold · 50 Silver", w.Q(Row(Vigor) + " .shop-row-price").TextContent);
        w.Rows[0].Focus();
        Assert.StartsWith("Draught of Vigor: Recipe price 31 Gold · 50 Silver · ", w.Shown, StringComparison.Ordinal);
        var before = ShopRules.WalletValue(w.Now.Purse);
        w.Click(Learn(Vigor));
        Assert.Equal(before - 3150, ShopRules.WalletValue(w.Now.Purse));
        w.Click("#apothecary-potions-mode");
        Assert.Equal("Draught of Vigor: Buy", w.Lines[^1]);
        w.Click(Buy(Vigor));
        Assert.Equal(0, ShopRules.WalletValue(w.Now.Purse));
    }

    [Fact]
    public void AModsRecipeOfAnotherNameShowsWhatItMakes()
    {
        const string Cheaper = "a-cheaper-vigor", folder = "data/alchemy/recipes";
        using var scratch = new ScratchFolder();
        var assets = Path.Combine(RaceOracle.Engine, "Assets", "Data");
        Directory.CreateDirectory(scratch["overlay/" + folder]);
        var recipe = JsonNode.Parse(File.ReadAllText(Path.Combine(assets, folder, Vigor + ".json")))!.AsObject();
        recipe["ingredients"] = new JsonArray(Reed, Mint, Reed);
        File.WriteAllText(Path.Combine(scratch["overlay/" + folder], Cheaper + ".json"), recipe.ToJsonString());
        using var data = new VirtualFileSystem([Mount.Folder(assets), Mount.Folder(scratch["overlay"])]);
        var rules = ItemRules.Load(data);
        ShopState Of(params string[] pack) => new(new(rules, ShopWindow.Hero(pack), rules.Context(SheetContext.Plain), DevMode: false), new TradeRules(rules));

        Assert.Equal(Vigor, ApothecaryMarkup.ProductOf(Cheaper, Of()).Id);
        var offer = Markup.Element(ApothecaryMarkup.OfferRow(Cheaper, Of()));
        Assert.Equal((Cheaper, "Recipe: Draught of Vigor"), (offer.GetAttribute("data-shop-entry"), ShopWindow.Name(offer)));
        Assert.Equal(Cheaper, offer.Descendants().Single(e => e.Tag == "button").GetAttribute("data-learn-recipe"));
        // Two of one ingredient: one isn't enough for "Use".
        Assert.Equal((Cheaper, "Draught of Vigor", "View"), Known(Of(Reed, Mint)));
        Assert.Equal((Cheaper, "Draught of Vigor", "Use"), Known(Of(Reed, Mint, Reed)));

        static (string?, string, string) Known(ShopState state)
        {
            var row = Markup.Element(ApothecaryMarkup.KnownRow(Cheaper, state));
            var button = row.Descendants().Single(e => e.Tag == "button");
            return (button.GetAttribute("data-use-recipe"), ShopWindow.Name(row), button.TextContent);
        }
    }

    // ---------- The cauldron ----------

    [Fact]
    public void ThreeIngredientsAreLaidInTakenOutAndBrewed()
    {
        using var w = Window(Mint, Mint, Berry, Reed, Edelweiss);
        w.OpenApothecary("brewing");
        Assert.Equal(["Box 1", "Box 2", "Box 3", "Three ingredients"], Pot(w));
        Assert.Equal(["Meadowmint ×2", "Redcap Berry ×1", "Riverreed ×1", "Cloudbreak Edelweiss ×1"], Herbs(w));
        Assert.Equal((true, true, "Fill all three boxes first.", "The boxes are empty."), (Off(w.Q(Brew)), Off(w.Q(Clear)), w.Q(Brew).GetAttribute("title"), w.Q(Clear).GetAttribute("title")));
        Assert.Equal(("Box 1: empty", "cauldron-slot"), (w.Q(Box(1)).GetAttribute("aria-label"), w.Q(Box(1)).ClassName));
        w.Click(Herb(Mint));
        Assert.Equal("Meadowmint placed in box 1.", w.Said);
        Assert.Equal(["Meadowmint", "Box 2", "Box 3", "Add 2 more"], Pot(w));
        Assert.Equal(("Remove Meadowmint from box 1", "cauldron-slot is-filled item-rarity-common"), (w.Q(Box(1)).GetAttribute("aria-label"), w.Q(Box(1)).ClassName));
        Assert.Equal(["Meadowmint ×1", "Redcap Berry ×1", "Riverreed ×1", "Cloudbreak Edelweiss ×1"], Herbs(w));
        Assert.Equal((true, false, null), (Off(w.Q(Brew)), Off(w.Q(Clear)), w.Q(Clear).GetAttribute("title")));
        w.Click(Herb(Edelweiss));
        w.Click(Herb(Berry));
        Assert.Equal("Redcap Berry placed in box 3.", w.Said);
        Assert.Equal(["Meadowmint", "Cloudbreak Edelweiss", "Redcap Berry", "No known recipe / These three make nothing you know"], Pot(w));
        Assert.True(w.Q(Field).HasClass("is-unknown"));
        Assert.Equal((false, null), (Off(w.Q(Brew)), w.Q(Brew).GetAttribute("title")));
        var before = w.Now;
        w.Click(Brew);
        Assert.Equal("is-error: These ingredients don't match a recipe you know. Nothing was used.", w.Said);
        Assert.Same(before, w.Now);
        Assert.False(w.Q(Panel).HasClass("is-brewing"));
        w.Click(Box(2));
        Assert.Equal("Cloudbreak Edelweiss taken out of box 2.", w.Said);
        Assert.Equal(["Meadowmint", "Box 2", "Redcap Berry", "Add 1 more"], Pot(w));
        Assert.True(Off(w.Q(Brew)));
        w.Click(Herb(Reed));
        Assert.Equal("is-success: Riverreed placed. These make Potion of Lesser Health.", w.Said);
        Assert.Equal(["Meadowmint", "Riverreed", "Redcap Berry", "Potion of Lesser Health / These make Potion of Lesser Health"], Pot(w));
        Assert.Equal("cauldron-result is-recognized item-rarity-common", w.Q(Field).ClassName);
        w.Click(Brew);
        // Straight into the pack (GM6-4), and the boxes are empty again.
        Assert.Equal("is-success: The cauldron bubbles: Potion of Lesser Health goes into your pack.", w.Said);
        Assert.Equal([Mint, Edelweiss, Health], Pack(w));
        Assert.Equal(["Box 1", "Box 2", "Box 3", "Three ingredients"], Pot(w));
        Assert.Equal(["Meadowmint ×1", "Cloudbreak Edelweiss ×1"], Herbs(w));
        Assert.Equal(["Potion of Lesser Health: View", "Potion of Lesser Mana: View"], w.Lines);
        w.Click(Herb(Mint));
        w.Click(Clear);
        Assert.Equal(("The boxes are empty.", "Box 1"), (w.Said, Pot(w)[0]));
    }

    [Fact]
    public void ARecipeLaysItsIngredientsInWhateverLayThere()
    {
        using var w = Window(Mint, Berry, Reed, Edelweiss);
        w.OpenApothecary("brewing");
        Assert.Equal(["Potion of Lesser Health: Use", "Potion of Lesser Mana: View"], w.Lines);
        Assert.Equal(["shop-row item-rarity-common is-ready", "shop-row item-rarity-common"], w.Rows.Select(row => row.ClassName));
        Assert.Equal(["×1", "×1", "×1", "×0", "×0", "×1"], w.Q("#apothecary-stock-list").Descendants().Where(e => e.HasClass("recipe-have") || e.HasClass("recipe-missing")).Select(e => e.TextContent));
        Assert.Equal(["×0", "×0"], w.Q("#apothecary-stock-list").Descendants().Where(e => e.HasClass("recipe-missing")).Select(e => e.TextContent));
        Assert.DoesNotContain(w.Rows, row => row.Descendants().Any(e => e.HasClass("shop-row-price")));
        w.Click(Herb(Edelweiss));
        Enter(w, Use(Health));
        Assert.Equal("is-success: The boxes hold the ingredients for Potion of Lesser Health.", w.Said);
        Assert.Equal(["Meadowmint", "Redcap Berry", "Riverreed"], Pot(w)[..3]);
        Assert.Equal([Health], w.Rows.Where(row => row.HasClass("is-previewed")).Select(row => row.GetAttribute("data-shop-entry")));
        Focuses(w, Use(Health));
        // What is missing is said, and the boxes stay as they are.
        w.Click(Use(Mana));
        Assert.Equal("is-error: You lack Spirit Dew, Clearwater Moss for Potion of Lesser Mana.", w.Said);
        Assert.Equal("Meadowmint", Pot(w)[0]);
        Assert.Equal([Mana], w.Rows.Where(row => row.HasClass("is-previewed")).Select(row => row.GetAttribute("data-shop-entry")));
    }

    [Fact]
    public void WhatIsOffKeepsTheFocusAndSaysWhy()
    {
        // Faults A 19 and A 21, by the keyboard alone.
        using var w = Window(Mint, Mint, Berry, Reed);
        w.OpenApothecary("brewing");
        w.H.Sounds.Clear();
        Enter(w, Brew);
        Refuses("Fill all three boxes first.", Brew);
        Enter(w, Box(2));
        Refuses("Box 2 is empty.", Box(2));
        Enter(w, Herb(Berry));
        Focuses(w, Herb(Berry));
        Assert.Equal("Redcap Berry ×0 (off)", Herbs(w)[1]);
        Assert.Equal("You have no more Redcap Berry.", w.Q(Herb(Berry)).GetAttribute("title"));
        Assert.Null(w.Q(Herb(Mint)).GetAttribute("title"));
        w.H.Key("Enter", "Enter");
        Refuses("You have no more Redcap Berry.", Herb(Berry));
        Enter(w, Herb(Reed));
        Enter(w, Herb(Mint));
        w.H.Key("Enter", "Enter");
        Refuses("All three boxes are full.", Herb(Mint));
        Enter(w, Brew);
        Focuses(w, Brew);
        Assert.Equal([Mint, Health], Pack(w));
        w.H.Key("Enter", "Enter");
        Refuses("Fill all three boxes first.", Brew);
        Enter(w, Herb(Mint));
        Enter(w, Box(1));
        Focuses(w, Box(1));
        Assert.Equal("Meadowmint taken out of box 1.", w.Said);
        Enter(w, Clear);
        Focuses(w, Clear);
        w.H.Key("Escape", "Escape");
        Assert.False(w.Apothecary.IsOpen);

        void Refuses(string why, string focused)
        {
            Assert.Equal("is-error: " + why, w.Said);
            Assert.Equal(SoundNames.Refused, w.H.Sounds[^1]);
            w.H.Sounds.Clear();
            Focuses(w, focused);
        }
    }

    [Fact]
    public void TheFocusOfAnIngredientThatIsGoneGoesToTheMenu()
    {
        using var w = Window(Mint, Berry);
        w.OpenApothecary("brewing");
        w.Q(Herb(Berry)).Focus();
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero([Mint]) });
        w.H.Frame();
        Assert.Equal(["Meadowmint ×1"], Herbs(w));
        Focuses(w, "#apothecary-brewing-mode");
        w.Q(Herb(Mint)).Focus();
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero() });
        w.H.Frame();
        Assert.Equal("Your ingredientsYou carry no ingredients.", w.Q(".cauldron-pack").TextContent);
        Focuses(w, "#apothecary-brewing-mode");
    }

    [Fact]
    public void ThePotBubblesForAMomentAndNothingWaitsForIt()
    {
        using var w = Window(Mint, Berry, Reed, Mint, Berry, Reed);
        w.OpenApothecary("brewing");
        w.Click(Use(Health));
        var pot = w.Q(".cauldron-pot");
        w.Click(Brew);
        Assert.True(Bubbles());
        w.H.Wait(1);
        Assert.True(Bubbles());
        // The next brew at once; the moment begins anew.
        w.Click(Use(Health));
        w.Click(Brew);
        Assert.Equal([Health, Health], Pack(w));
        w.H.Wait(1);
        Assert.True(Bubbles());
        w.H.Wait(0.3);
        Assert.False(Bubbles());
        Assert.Same(pot, w.Q(".cauldron-pot"));
        Assert.Equal("is-success: The cauldron bubbles: Potion of Lesser Health goes into your pack.", w.Said);

        // It is still again when the window opens the next time.
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero([Mint, Berry, Reed]) });
        w.Click(Use(Health));
        w.Click(Brew);
        w.H.Key("Escape", "Escape");
        w.OpenApothecary("brewing");
        Assert.False(Bubbles());

        bool Bubbles() => w.Q(Panel).HasClass("is-brewing");
    }

    /// <summary>
    /// GM6-48: the brewed potion comes up over the pot while it bubbles, fades, and is gone with that. Where it stands it covers no
    /// word, no button and no box; while it comes up, it does so behind the field's line, and from no lower than that.
    /// </summary>
    [Theory]
    [InlineData(1440, 950, 1f)]
    [InlineData(1280, 720, 1f)]
    [InlineData(1280, 720, 1.65f)]
    [InlineData(820, 600, 1f)]
    [InlineData(820, 600, 1.65f)]
    public void WhatWasBrewedComesUpOverThePot(float width, float height, float scale)
    {
        using var w = new ShopWindow(width, height, scale, hero: ShopWindow.Hero([Mint, Berry, Reed, Mint, Berry, Reed]));
        w.OpenApothecary("brewing");
        w.Press(Use(Health));
        Assert.Null(Brewed(w));
        w.Press(Brew);
        Assert.Equal("still " + Health, w.Views.Shown[Brewed(w)!]);
        Assert.True(w.Q(".cauldron-brewed").HasClass("item-rarity-common"));
        // For the eye alone: the message names it. And the pointer goes through it.
        Assert.Equal("true", w.Q(".cauldron-brewed").GetAttribute("aria-hidden"));
        var zoom = w.Document.Zoom;
        var words = LaidOut.TextFragments(w.Document).Where(text => text.Key.Parent!.IsDescendantOf(w.Q("#apothecary-modal")))
            .SelectMany(text => text.Value.Select(line => (text.Key.Text, Line: new RectF(line.X / zoom, line.Y / zoom, line.Width / zoom, line.Height / zoom)))).ToList();
        Assert.Contains(words, word => word.Text == "Three ingredients");
        var field = w.Q(Field).GetBoundingClientRect();
        var (opacities, top) = (new List<float>(), float.MaxValue);
        while (Brewed(w) is { } potion && opacities.Count < 100)
        {
            var place = potion.GetBoundingClientRect();
            opacities.Add(potion.Style!.Opacity);
            Assert.True(place.Bottom <= field.Bottom + 1 && place.Top <= top + 0.01f, $"{opacities.Count}: {place} over {field}");
            top = place.Top;
            Assert.Equal(field.Center.X, place.Center.X, 0.6f);
            Assert.False(w.Document.HitTest(place.Center * zoom)?.Element.IsDescendantOf(w.Q(".cauldron-brewed")));
            if (potion.Style.Opacity == 1)
            {
                Assert.True(MathF.Abs(place.Width - 42) + MathF.Abs(place.Height - 42) < 0.1f, $"{place}");
                foreach (var other in w.Q(Panel).Descendants().Where(e => e.Tag == "button"))
                    Assert.True(place.Intersect(other.GetBoundingClientRect()).IsEmpty, $"{place} lies over \"{other.TextContent}\" {other.GetBoundingClientRect()}");
                Assert.All(words, word => Assert.True(place.Intersect(word.Line).IsEmpty, $"{place} lies over \"{word.Text}\" {word.Line}"));
            }
            w.H.Frame();
        }
        // 1.2 s: it comes up, stands, fades, and nothing flashes up at the end.
        Assert.InRange(opacities.Count, 70, 74);
        Assert.InRange(opacities.Count(opacity => opacity == 1), 20, 40);
        Assert.InRange(opacities[0], 0, 0.1f);
        Assert.InRange(opacities[^1], 0, 0.1f);
        Assert.DoesNotContain(w.Views.Shown.Keys, surface => surface.Document is null);
        Assert.False(w.Q(Panel).HasClass("is-brewing"));
    }

    /// <summary>GM6-66: what turns off under the resting pointer says why only when the pointer has moved; its reason covered the message.</summary>
    [Fact]
    public void WhatTurnsOffUnderTheRestingPointerSaysWhyAfterAMove()
    {
        using var w = Window(Mint, Berry, Reed);
        w.OpenApothecary("brewing");
        w.Click(Herb(Mint));
        w.Click(Herb(Berry));
        w.Click(Herb(Reed));
        w.H.Wait(2);
        Assert.Equal("You have no more Riverreed.", w.Q(Herb(Reed)).GetAttribute("title"));
        Assert.Null(w.S.Find("sv-tooltip"));
        w.Click(Brew);
        w.H.Wait(2);
        Assert.Equal("Fill all three boxes first.", w.Q(Brew).GetAttribute("title"));
        Assert.Null(w.S.Find("sv-tooltip"));
        w.H.Move(w.H.Middle(w.Q(Brew)) + new Vector2(3, 0));
        w.H.Wait(1);
        Assert.Equal("Fill all three boxes first.", w.Q("sv-tooltip").TextContent);
    }

    [Fact]
    public void WithoutMotionTheBrewedPotionStandsOverThePot()
    {
        using var w = Window(Mint, Berry, Reed);
        w.Document.SetViewport(1440, 950, reducedMotion: true);
        w.OpenApothecary("brewing");
        w.Press(Use(Health));
        w.Press(Brew);
        var place = Brewed(w)!.GetBoundingClientRect();
        Assert.Equal(42, place.Width, 0.1f);
        var frames = 0;
        for (; Brewed(w) is { } potion && frames < 100; frames++)
        {
            Assert.Equal((place, 1f), (potion.GetBoundingClientRect(), potion.Style!.Opacity));
            w.H.Frame();
        }
        Assert.InRange(frames, 70, 74);
    }

    [Fact]
    public void TheBrewedPotionMakesRoomForTheNextOne()
    {
        using var w = Window(Mint, Berry, Reed, Mint, Berry, Reed, Mint);
        w.OpenApothecary("brewing");
        w.Press(Use(Health));
        w.Press(Brew);
        w.H.Wait(0.6);
        var first = Brewed(w)!;
        Assert.Equal(1, first.Style!.Opacity);
        // A box or two filled leaves it; all three show what they make in its place, and the pot goes on.
        w.Press(Herb(Mint));
        w.Press(Herb(Berry));
        Assert.Same(first, Brewed(w));
        w.Press(Herb(Reed));
        Assert.Null(Brewed(w));
        Assert.True(w.Q(Panel).HasClass("is-brewing"));
        // The second one comes up anew, and has its own moment.
        w.Press(Brew);
        Assert.InRange(Brewed(w)!.Style!.Opacity, 0, 0.2f);
        w.H.Wait(1);
        Assert.NotNull(Brewed(w));
        // Gone with the window, and its picture let go.
        w.H.Key("Escape", "Escape");
        Assert.Empty(w.Views.Shown);
        w.OpenApothecary("brewing");
        Assert.Null(Brewed(w));
    }

    /// <summary>The picture over the pot.</summary>
    static UiElement? Brewed(ShopWindow w) => w.S.Find(".cauldron-brewed surface");

    [Fact]
    public void TheBoxesKeepWhatLiesInThemUntilTheWindowCloses()
    {
        using var w = Window(Mint, Mint, Berry, Trap);
        w.OpenApothecary("brewing");
        w.Click(Herb(Mint));
        w.Click(Herb(Berry));
        foreach (var menu in Menus.Except(["brewing"]))
            w.Click($"#apothecary-{menu}-mode");
        // Nothing that lies in a box is for sale (fault A 17), nor what isn't hers to buy.
        Assert.Equal(["Meadowmint: Sell one, Sell all (1)"], w.Lines);
        w.Click(SellAll(Mint));
        Assert.Equal([Mint, Berry, Trap], Pack(w));
        Assert.Empty(w.Rows);
        Focuses(w, "#apothecary-sell-mode");
        w.Click("#apothecary-brewing-mode");
        // Another window over it (the settings) empties nothing when it closes.
        w.H.Ui.Windows.Open(Markup.Element("<div class=\"modal-layer\"><button type=\"button\">Close</button></div>"));
        w.H.Key("Escape", "Escape");
        Assert.True(w.Apothecary.IsOpen);
        Assert.Equal(["Meadowmint", "Redcap Berry", "Box 3"], Pot(w)[..3]);
        w.H.Key("Escape", "Escape");
        w.OpenApothecary("brewing");
        Assert.Equal(["Box 1", "Box 2", "Box 3"], Pot(w)[..3]);
        Assert.Equal(["Meadowmint ×1", "Redcap Berry ×1"], Herbs(w));
    }

    [Fact]
    public void WhatLeftThePackMeanwhileIsntBrewed()
    {
        using var w = Window(Mint, Berry, Reed);
        w.OpenApothecary("brewing");
        w.Click(Use(Health));
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero([Mint, Berry]) });
        w.H.Frame();
        w.Click(Brew);
        Assert.Equal("is-error: You don't have enough Riverreed.", w.Said);
        Assert.Equal([Mint, Berry], Pack(w));
    }

    [Fact]
    public void BoxesPotAndIngredientsShowTheirPictures()
    {
        using var w = Window(Mint, Berry, Reed);
        w.OpenApothecary("brewing");
        Shows([Health, Mana, Mint, Berry, Reed]);
        w.Click(Use(Health));
        // In the list, in the boxes, on the pot, among the ingredients.
        Shows([Health, Mana, Mint, Berry, Reed, Health, Mint, Berry, Reed]);
        w.H.Key("Escape", "Escape");
        Assert.Empty(w.Views.Shown);

        void Shows(string[] items) => Assert.Equal(items.Select(id => "still " + id).Order(), w.Views.Shown.Values.Order());
    }

    // ---------- Selling ----------

    [Fact]
    public void AFavouriteAndSeveralAreAskedForAndABoxedOneNeverSold()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Health, Health, Mint, Viper], [Health]));
        w.OpenApothecary("sell");
        Assert.Equal("The apothecary buys potions, poisons and ingredients at half price.", Line(w));
        Assert.Null(w.S.Find("#apothecary-modal .shop-bulk-sell"));
        var before = w.Now;
        w.Click(SellOne(Health));
        Assert.Equal("This item is favorited. Sell Potion of Lesser Health for 2 Gold · 25 Silver?", w.Answer(yes: false));
        Assert.Same(before, w.Now);
        Focuses(w, SellOne(Health));
        w.Click(SellAll(Health));
        Assert.Equal("Sell", w.Q(".game-dialog-accept").TextContent);
        w.Answer();
        Assert.Equal("is-success: Sold 2 items for 4 Gold · 50 Silver.", w.Said);
        Assert.Equal([Mint, Viper], Pack(w));
        // The details go on to the first entry (GM6-33); the pointer is over nothing's button.
        Assert.Equal([Mint], w.Rows.Where(row => row.HasClass("is-previewed")).Select(row => row.GetAttribute("data-shop-entry")));
        Assert.StartsWith("Meadowmint: Sells for 20 Silver each", w.Shown, StringComparison.Ordinal);
        w.Click(SellOne(Viper));
        Assert.False(w.Asks);
        Assert.Equal([Mint], Pack(w));
        Assert.Equal("is-success: Sold 1 item for 6 Gold · 50 Silver.", w.Said);
        // Nor when the list was written before it went into the box.
        Assert.Equal(0, w.Towns.Sell(ShopKind.Apothecary, [Of(Mint, 1)], [Mint])!.Count);
        Assert.Equal([Mint], Pack(w));
    }

    [Fact]
    public void AYesSellsNoCopyThatIsOnlyLeftInABox()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Mint, Mint], [Mint]));
        w.OpenApothecary("brewing");
        w.Click(Herb(Mint));
        w.Click("#apothecary-sell-mode");
        w.Click(SellOne(Mint));
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero([Mint], [Mint]) });
        w.Answer();
        Assert.Equal([Mint], Pack(w));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AYesThatComesTooLateSellsNothing(bool shut)
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Health], [Health]));
        w.OpenApothecary("sell");
        var before = w.Now;
        w.Click(SellOne(Health));
        if (shut)
            w.Towns.Place = ShopWindow.Ravenwatch;
        else
            w.Press("#apothecary-potions-mode");
        w.Answer();
        Assert.Same(before, w.Now);
    }

    // ---------- Goods that change ----------

    [Theory]
    [InlineData("potions")]
    [InlineData("ingredients")]
    [InlineData("recipes")]
    [InlineData("brewing")]
    public void NewGoodsAreShownAtOnceAndSaid(string menu)
    {
        using var w = Window(Mint);
        w.Stock(new ApothecaryStock { Potions = [Of(Trap, 2)], Ingredients = [Of(Trap, 2)], Recipes = [Tonic] });
        w.OpenApothecary(menu);
        if (menu == "brewing")
            w.Click(Herb(Mint));
        var rows = w.Rows;
        w.Towns.Minutes = 719;
        // The clock moves the countdown and nothing else (GM6-26); in Brewing there is none.
        Assert.Equal(menu == "brewing" ? "Known recipes: 2 of 62" : "New goods in less than an hour", Refresh(w));
        Assert.Equal(rows, w.Rows);
        w.Towns.Minutes = 720;
        Assert.Equal("New goods have arrived.", w.Said);
        Assert.Equal(menu == "brewing" ? "Known recipes: 2 of 62" : "New goods in 12 hours", Refresh(w));
        Assert.Null(w.S.Find(Row(Trap)));
        if (menu == "brewing")
            Assert.Equal("Meadowmint", Pot(w)[0]);
        else
            Assert.True(w.Rows.Count >= 3);
        w.Towns.Minutes = 800;
        w.Click("#apothecary-sell-mode");
        Assert.Equal("", w.Said);
    }

    [Fact]
    public void AllHerGoodsLastUntilTheHourOrAnotherCharacterComes()
    {
        using var w = new ShopWindow();
        w.OpenApothecary();
        var (shelf, hers) = (Goods(), w.Towns.Herbs);
        w.H.Key("Escape", "Escape");
        w.OpenApothecary();
        Assert.Equal(shelf, Goods());
        SheetHeroes.OpenNew(w.S);
        w.OpenApothecary();
        // Not only those that follow the hero's level.
        Assert.NotSame(hers, w.Towns.Herbs);
        Assert.NotEqual(shelf, Goods());

        List<string?> Goods() => [.. w.Rows.Select(row => row.GetAttribute("data-shop-entry"))];
    }

    [Fact]
    public void HerPotionsFollowTheHerosLevel()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero() with { Level = 60 });
        var drawn = new List<string>();
        for (var half = 1; half <= 10; half++)
        {
            w.Towns.Minutes = half * 720;
            w.OpenApothecary();
            drawn.AddRange(w.Towns.Herbs.Potions.Select(potion => ItemRulesTests.Rules.Get(potion.Item)!.Rarity));
            w.H.Key("Escape", "Escape");
        }
        // At level 60 a rare one is seven times as likely as a common one, at level 1 the other way round and more.
        Assert.True(drawn.Count(rarity => rarity == "rare") > drawn.Count(rarity => rarity == "common"), string.Join(", ", drawn));
    }

    // ---------- What can be reached and read ----------

    static IReadOnlyCollection<string> EveryHerb => [.. ItemRulesTests.Rules.Catalogue.Ingredients.Keys];

    /// <summary>GM6-36: in the old window the pot shrank to nothing with many ingredients or in a small window, and its field lay over Brew and the boxes (fault A 1).</summary>
    [Theory]
    [InlineData(1440, 950, false)]
    [InlineData(1440, 950, true)]
    [InlineData(820, 600, false)]
    [InlineData(820, 600, true)]
    public void EverythingAtTheCauldronCanBePressed(int width, int height, bool everyHerb)
    {
        using var w = new ShopWindow(width, height, hero: ShopWindow.Hero(everyHerb ? EveryHerb : [Mint, Berry, Reed]));
        w.OpenApothecary("brewing");
        w.Press(Use(Health));
        var panel = w.Q(Panel).GetBoundingClientRect();
        var parts = new[] { Box(1), Box(2), Box(3), Field, Brew, Clear }.Select(selector => (Selector: selector, Place: w.Q(selector).GetBoundingClientRect())).ToList();
        // All of it lies in the panel without scrolling, and nothing over another.
        foreach (var (selector, place) in parts)
        {
            Assert.True(place.Top >= panel.Top && place.Bottom <= panel.Bottom, $"{selector}: {place} in {panel}");
            Assert.All(parts.Where(other => other.Selector != selector), other => Assert.False(
                place.Left < other.Place.Right && other.Place.Left < place.Right && place.Top < other.Place.Bottom && other.Place.Top < place.Bottom, $"{selector} {place} and {other}"));
            if (selector != Field)
                Assert.True(On(selector), selector);
        }
        var pot = w.Q(".cauldron-pot").GetBoundingClientRect();
        Assert.InRange(pot.Height, 108, 210);
        Assert.True(pot.Top >= parts[0].Place.Bottom && pot.Bottom <= parts[4].Place.Top, $"{pot}");
        // The last of the ingredients too, once scrolled to.
        w.Q(Panel).ScrollTop = 100000;
        w.H.Frame();
        Assert.True(On(Herb(w.Q(".cauldron-pack").ElementChildren.Last().GetAttribute("data-cauldron-add")!)));

        bool On(string selector) => w.Document.HitTest(w.H.Middle(w.Q(selector)))?.Element is { } hit && (hit == w.Q(selector) || hit.IsDescendantOf(w.Q(selector)));
    }

    /// <summary>Texts of the cauldron and of the recipes that the old window drew in inks that can't be read on their ground.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ItsTextsCanBeRead(bool dark)
    {
        using var w = new ShopWindow(theme: dark ? GameTheme.Dark : GameTheme.Light, hero: ShopWindow.Hero([Mint]));
        w.OpenApothecary("brewing");
        var paper = w.Rows[0].Style!.BackgroundColor;
        Reads(".recipe-have", paper);
        Reads(".recipe-missing", paper);
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero() });
        w.H.Frame();
        var panel = new Color(0x0e / 255f, 0x1a / 255f, 0x12 / 255f, 1);
        Reads(".cauldron-pack .shop-empty", panel);
        // The name on the pot, of every rarity.
        w.Towns.Learned = [.. w.Towns.Look()!.Items.Catalogue.Recipes.Keys];
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero(EveryHerb) });
        w.H.Frame();
        var rarities = new HashSet<string>();
        foreach (var recipe in w.Rows.Select(row => row.GetAttribute("data-shop-entry")!).ToList())
            if (rarities.Add(ItemRulesTests.Rules.Get(recipe)!.Rarity))
            {
                w.Press(Use(recipe));
                Reads(".cauldron-result strong", panel);
            }
        Assert.Equal(5, rarities.Count);

        void Reads(string selector, Color ground) => Assert.True(Contrast(w.Q(selector).Style!.Color, ground) >= 4.5, $"{selector}: {w.Q(selector).Style!.Color} on {ground}");
    }

    /// <summary>Brew and Clear were the browser's plain buttons in the old window; and what is off looks so, though it can be pressed.</summary>
    [Fact]
    public void BrewAndClearWearTheWindowsDressAndWhatIsOffIsFaint()
    {
        using var w = Window(Mint, Berry, Reed);
        w.OpenApothecary("brewing");
        Assert.Equal((0.45f, 0.45f, 1f), (Shows(Brew), Shows(Clear), Shows(Herb(Reed))));
        w.Click(Use(Health));
        Assert.Equal((1f, 1f, 0.45f), (Shows(Brew), Shows(Clear), Shows(Herb(Reed))));
        // The pointer has left the menus, and their colours change in a moment.
        w.H.Wait(1);
        Assert.Equal(Dress("#apothecary-brewing-mode"), Dress(Brew));
        Assert.Equal(Dress("#apothecary-sell-mode"), Dress(Clear));

        (Color, Color) Dress(string selector) => (w.Q(selector).Style!.Color, w.Q(selector).Style!.BackgroundColor);
        float Shows(string selector) => w.Q(selector).Style!.Opacity;
    }

    static double Contrast(Color a, Color b)
    {
        var (one, other) = (Luminance(a), Luminance(b));
        return (Math.Max(one, other) + 0.05) / (Math.Min(one, other) + 0.05);

        static double Luminance(Color c) => 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
        static double Linear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    [Theory]
    [InlineData(1440, 950)]
    [InlineData(820, 600)]
    public void NoMessageOfHersMovesAnything(int width, int height)
    {
        using var w = new ShopWindow(width, height);
        w.Towns.Learned = [.. w.Towns.Look()!.Items.Catalogue.Recipes.Keys];
        w.OpenApothecary("brewing");
        var before = Places();
        // The longest: what is lacking for each recipe when nothing is there.
        foreach (var recipe in w.Rows.Select(row => row.GetAttribute("data-shop-entry")!).ToList())
        {
            w.Press(Use(recipe));
            Assert.StartsWith("is-error: You lack ", w.Said, StringComparison.Ordinal);
            Assert.Equal(before, Places());
        }

        List<Vector4> Places() => [.. new[] { "#apothecary-workspace", "#apothecary-status", ".cauldron-pot" }.Select(selector => w.Q(selector).GetBoundingClientRect()).Select(r => new Vector4(r.X, r.Y, r.Width, r.Height))];
    }

    [Fact]
    public void TheCauldronStaysWhereItWasScrolled()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero(EveryHerb));
        w.OpenApothecary("brewing");
        w.Q(Panel).ScrollTop = 120;
        w.H.Frame();
        w.Press(Herb(Edelweiss));
        Assert.Equal(120, w.Q(Panel).ScrollTop);
    }

    // ---------- Words ----------

    [Theory]
    [InlineData(0, "Health and Mana Potions are always in stock.")]
    [InlineData(1, "Health and Mana Potions are always in stock. 1 other potion or poison, restocked every 12 hours.")]
    [InlineData(7, "Health and Mana Potions are always in stock. 7 other potions and poisons, restocked every 12 hours.")]
    public void ItSaysHowManyPotions(int others, string says) => Assert.Equal(says, ApothecaryMarkup.PotionsLine(others));

    [Theory]
    [InlineData(4, 60, "4 recipes you don't know yet. A recipe is yours for good once bought.")]
    [InlineData(0, 12, "You have learned every recipe here. New goods bring others.")]
    [InlineData(0, 0, "You know all 62 recipes.")]
    public void ItSaysHowManyRecipes(int offered, int unknown, string says) => Assert.Equal(says, ApothecaryMarkup.RecipesLine(offered, unknown, 62));
}
