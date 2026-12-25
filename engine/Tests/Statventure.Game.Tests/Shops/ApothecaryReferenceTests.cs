using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Core;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Shops;
using Statventure.Game.Settings;
using Statventure.UI.Dom;
using static Statventure.Game.Tests.ShopReferenceTests;

namespace Statventure.Game.Tests;

/// <summary>
/// The Apothecary's window against the old one (GM6 step B4; Docs/Game/Towns.md, "How it works"), as
/// <see cref="ShopReferenceTests"/> holds the other shops': every state of hers that step B1 captured in Chromium is brought
/// about in the port's window with the same hero and goods; every element lies where the old one lay and every text says the
/// same. What the port changes is named: for all states in <see cref="ShopWindow.WithoutTheRoomsLayout"/> and <see cref="LikeTheOld"/>, for one in its <see cref="Scene"/>.
/// </summary>
public partial class ApothecaryReferenceTests
{
    /// <summary>How a state comes about: the hero, the place, what is pressed.</summary>
    sealed record Scene(string Tab)
    {
        public IReadOnlyList<string> Pack { get; init; } = [];
        public IReadOnlyList<string> Favourites { get; init; } = [];
        public (int Silver, int Gold, int Platinum)? Purse { get; init; }
        public ShopPlace? Place { get; init; }
        public bool EveryRecipe { get; init; }

        /// <summary>The state whose list the goods are read from, where this one's was changed or shows none.</summary>
        public string? Shelf { get; init; }

        public Action<ShopWindow>? Then { get; init; }

        /// <summary>The line about the tab where the port has its own.</summary>
        public string? Line { get; init; }

        /// <summary>The texts that are the port's own here, "old → new" in their order.</summary>
        public string[] Says { get; init; } = [];

        /// <summary>The details aren't compared; why is said at the state.</summary>
        public bool WithoutDetails { get; init; }

        /// <summary>The old pot had no room here and the port's has (GM6-36), so the old one's rules are put back.</summary>
        public bool OldPot { get; init; }
    }

    static string Herb(string name) => "ingredient-" + name;
    static string Flask(string name) => "consumable-" + name;
    static IEnumerable<string> Some(int count, string id) => Enumerable.Repeat(id, count);

    /// <summary>The captures' packs (<c>Reference/town-capture.js</c> 145–147).</summary>
    static readonly string[] Herbs = [.. Some(4, Herb("meadowmint")), .. Some(3, Herb("redcap-berry")), Herb("riverreed"), .. Some(2, Herb("clearwater-moss")), Herb("troll-blood"), Herb("cloudbreak-edelweiss")];
    static readonly string[] Flasks = [.. Some(3, Flask("potion-of-lesser-health")), Flask("elixir-of-the-unbroken"), .. Some(2, Flask("viper-flask"))];

    static readonly Scene Shelves = new("potions") { Line = "Health and Mana Potions are always in stock. 8 other potions and poisons, restocked every 12 hours." }, Offers = new("recipes"), Pots = new("brewing") { Pack = Herbs },
        Sells = new("sell") { Pack = [.. Flasks, .. Herbs], Favourites = [Flask("potion-of-lesser-health")] };

    static readonly Dictionary<string, Scene> Scenes = new()
    {
        ["potions"] = Shelves,
        ["potions-dark"] = Shelves with { Then = w => Point(w, w.Rows[0]) },
        ["potions-end"] = Shelves with { Then = AtTheEnd },
        ["potions-poor"] = Shelves with
        {
            Place = ShopWindow.Millhaven, Purse = (60, 8, 0), Then = w => Point(w, w.Rows[4]),
            Line = "Health and Mana Potions are always in stock. 5 other potions and poisons, restocked every 12 hours.",
        },
        ["potions-bought"] = Shelves with
        {
            Shelf = "potions", Purse = (0, 0, 9),
            Then = w =>
            {
                while (!Button(w, 4).IsDisabled)
                    Press(w, Button(w, 4));
                Point(w, w.Rows[4]);
            },
            // What is sold out has no price any more: its button says so too.
            Says = ["Price 3 Gold · 50 Silver → Sold out"],
        },
        ["ingredients"] = new("ingredients") { Place = ShopWindow.Ravenwatch, Pack = Herbs, Then = AtTheEnd },
        // What Alchemists read and Assimilators ate is GM8's, so the details say less here.
        ["ingredients-lore"] = new("ingredients") { Place = ShopWindow.Ravenwatch, Pack = Herbs, Then = w => Point(w, w.Q($"[data-shop-entry=\"{Herb("saltcrust")}\"]")), WithoutDetails = true },
        ["recipes"] = Offers with { Then = w => Point(w, w.Rows[0]) },
        // The line counts what she still offers (GM6-24), and so it does where there is nothing left to learn. What was bought or
        // sold goes from the details with its row (GM6-33); hers were the only old window that kept it there.
        ["recipes-learned"] = Offers with
        {
            Shelf = "recipes", Then = w => Press(w, Button(w, 0)), WithoutDetails = true,
            Line = "Two recipes you don't know yet. A recipe is yours for good once bought.",
        },
        ["recipes-none"] = Offers with { EveryRecipe = true, Line = "You know all 62 recipes." },
        ["apothecary-sell"] = Sells with { Then = w => Point(w, w.Q($"[data-shop-entry=\"{Flask("viper-flask")}\"]")) },
        // Several copies and a favourite are asked for first (GM6-7), which no picture shows.
        ["apothecary-sold"] = Sells with
        {
            WithoutDetails = true,
            Then = w =>
            {
                Point(w, w.Q($"[data-shop-entry=\"{Flask("viper-flask")}\"]"));
                w.Press($"[data-sell-all-item=\"{Flask("potion-of-lesser-health")}\"]");
                w.Press(".game-dialog-accept");
                for (var frame = 0; frame < 4; frame++)
                    w.H.Frame();
            },
        },
        ["apothecary-sell-empty"] = new("sell"),
        ["potions-small"] = Shelves with { Then = w => Point(w, w.Rows[0]) },
        ["brewing-empty"] = new("brewing"),
        ["brewing-one"] = Pots with { Then = w => Put(w, "meadowmint") },
        ["brewing-missing"] = Pots with { Then = w => w.Press($"[data-use-recipe=\"{Flask("potion-of-lesser-mana")}\"]") },
        ["brewing-known"] = Pots with { Then = w => Put(w, "redcap-berry", "riverreed", "meadowmint") },
        ["brewing-unknown"] = Pots with
        {
            Then = w =>
            {
                Put(w, "cloudbreak-edelweiss", "troll-blood", "meadowmint");
                w.Press("[data-cauldron-brew]");
            },
        },
        // The brew is in the pack at once (GM6-4), so the port has no "Ready to collect" (brewing-ready).
        ["brewing-collected"] = Pots with
        {
            Then = w =>
            {
                Put(w, "redcap-berry", "riverreed", "meadowmint");
                w.Press("[data-cauldron-brew]");
            },
            Says = ["Potion of Lesser Health goes into your pack. → The cauldron bubbles: Potion of Lesser Health goes into your pack."],
        },
        ["brewing-full-dark"] = new("brewing")
        {
            Pack = [.. ItemRulesTests.Rules.Catalogue.Ingredients.Keys], EveryRecipe = true,
            Then = w =>
            {
                w.Press($"[data-use-recipe=\"{Flask("panacea")}\"]");
                ToEnd(w, "#apothecary-stock-list");
            },
            OldPot = true,
        },
        ["brewing-small"] = Pots with { Then = w => Put(w, "meadowmint", "redcap-berry"), OldPot = true },
    };

    static void AtTheEnd(ShopWindow w)
    {
        ToEnd(w, "#apothecary-stock-list");
        Point(w, w.Rows[^1]);
    }

    static UiElement Button(ShopWindow w, int row) => w.Rows[row].Descendants().First(e => e.Tag == "button");

    static void Press(ShopWindow w, UiElement button)
    {
        button.Click();
        w.H.Frame();
    }

    static void Put(ShopWindow w, params string[] herbs)
    {
        foreach (var herb in herbs)
            w.Press($"[data-cauldron-add=\"{Herb(herb)}\"]");
    }

    public static TheoryData<float, string> States
    {
        get
        {
            var data = new TheoryData<float, string>();
            foreach (var scale in Captures.Keys)
                foreach (var name in Scenes.Keys)
                    data.Add(scale, name);
            return data;
        }
    }

    [Fact]
    public void EveryCapturedStateOfHersIsHere() => Assert.Equal(
        Captures[1].Value.GetProperty("states").EnumerateArray().Select(state => state.GetProperty("name").GetString()!)
            .Where(name => HerStates().IsMatch(name) && name != "brewing-ready"), Scenes.Keys);

    [GeneratedRegex("^(potions|ingredients|recipes|apothecary|brewing)")]
    private static partial Regex HerStates();

    internal static ShopWindow Show(float scale, string name, bool likeTheOld = true)
    {
        var (scene, state) = (Scenes[name], Captured(scale, name));
        var viewport = state.GetProperty("viewport");
        var w = new ShopWindow(viewport[0].GetSingle(), viewport[1].GetSingle(), scale, name.EndsWith("-dark", StringComparison.Ordinal) ? GameTheme.Dark : GameTheme.Light,
            ShopWindow.Hero(scene.Pack, scene.Favourites, scene.Purse), scene.Place);
        w.Document.AddStylesheet(Captures[scale].Value.GetProperty("freeze").GetString()!, "freeze");
        w.Document.AddStylesheet(Captures[scale].Value.GetProperty("flat").GetString()!, "flat");
        if (likeTheOld)
        {
            w.WithoutTheRoomsLayout();
            if (viewport[0].GetSingle() <= 1240)
                w.Document.AddStylesheet(ShopReferenceTests.OldNarrowRows, "old narrow rows");
        }
        if (scene.EveryRecipe)
            w.Towns.Learned = [.. w.Towns.Look()!.Items.Catalogue.Recipes.Keys];
        var goods = GoodsOf(Captured(scale, scene.Shelf ?? name)).Select(good => new ShopEntry { Item = good.Item1, Quantity = good.Item2 }).ToList();
        w.Stock(scene.Tab switch
        {
            // The Health and Mana Potions at the top are always there.
            "potions" => new ApothecaryStock { Potions = goods[w.Towns.AlwaysAtApothecary.Count..] },
            "ingredients" => new() { Ingredients = goods },
            "recipes" => new() { Recipes = [.. goods.Select(good => good.Item)] },
            _ => new(),
        });
        w.OpenApothecary();
        if (scene.Tab != "potions")
            w.Press($"#apothecary-{scene.Tab}-mode");
        scene.Then?.Invoke(w);
        if (likeTheOld)
            LikeTheOld(w, scene, state);
        w.H.Frame();
        return w;
    }

    /// <summary>
    /// Puts what is the port's own back as it was, so that all around it can be compared: the line about the tab where the port says
    /// something else (GM6-3's 12 hours), the words about the next goods (GM6-26), the line for messages (fault A 22), the plain Brew and
    /// Clear, the words over the pot (beside it now, GM6-87), what the rows call a consumable (GM6-77), the picture above the details (in them
    /// now, GM6-85), and the rows and the pot of a cauldron that had no room (GM6-36; <see cref="ApothecaryScreenTests"/> has what the port
    /// does).
    /// </summary>
    static void LikeTheOld(ShopWindow w, Scene scene, JsonElement state)
    {
        var markup = state.GetProperty("markup").GetString()!;
        if (scene.Line is { } line)
        {
            Assert.Equal(line, w.Q("#apothecary-description").TextContent);
            w.Q("#apothecary-description").TextContent = Description().Match(markup).Groups[1].Value;
        }
        if (scene.Tab != "brewing")
        {
            Assert.Equal("New goods in 2 hours", w.Q("#apothecary-refresh").TextContent);
            w.Q("#apothecary-refresh").TextContent = Refresh().Match(markup).Groups[1].Value;
        }
        // Brew and Clear have the window's dress; without it they are the browser's plain buttons, as the old ones were.
        foreach (var button in w.Q("#apothecary-cauldron").Descendants().Where(e => e.HasClass("cauldron-action")))
            button.RemoveClass("cauldron-action");
        w.Document.AddStylesheet("""
            .cauldron-body { grid-template: none; width: min(100%, 360px); }
            .cauldron-pot { position: absolute; inset: 0; }
            .cauldron-result { position: absolute; justify-self: center; justify-items: center; max-height: none; text-align: center; overflow: visible; }
            """, "words over the pot");
        if (scene.OldPot)
            w.Document.AddStylesheet(":root .cauldron-panel { grid-template-rows: auto minmax(0, 1fr) auto auto; } .cauldron-pot { position: static; height: auto; aspect-ratio: 4 / 3; }", "old pot");
        OldRows(w.Q("#apothecary-modal"));
        PictureAbove(w.Q("#apothecary-detail"));
        if (w.Q("#apothecary-status").TextContent.Length == 0)
            w.Document.AddStylesheet(OldMessageLine, "old message line");
    }

    [GeneratedRegex("id=\"apothecary-description\">([^<]+)<")]
    private static partial Regex Description();

    [GeneratedRegex("id=\"apothecary-refresh\">([^<]+)<")]
    private static partial Regex Refresh();

    [Theory]
    [MemberData(nameof(States))]
    public void TheWindowIsTheOldOne(float scale, string name)
    {
        using var w = Show(scale, name);
        var (old, mine, says) = (new OldPage(Captured(scale, name)), w.Q("#apothecary-modal"), new List<string>());
        if (Scenes[name].WithoutDetails)
            foreach (var window in new[] { old.Window, mine })
                window.Descendants().Single(e => e.HasClass("shop-detail")).Remove();
        w.H.Frame();
        var problems = Compare(old, mine, says);
        Assert.True(problems.Count == 0, $"{name}: {problems.Count} differences\n" + string.Join("\n", problems.Take(20)) + "\nsays: " + string.Join("\n", says));
        Assert.Equal(Scenes[name].Says, says);
    }
}
