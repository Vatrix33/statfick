using Statventure.Core;
using Statventure.Game.Data.Things;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Shops;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The looks and models of what a town sells and works with (GM6 steps C3 to C6; Tools/Models/things/): that there is one for every ware
/// and no other, that each says the colours its model asks for, and what colours the cauldron has.
/// </summary>
public class ThingLookTests
{
    static readonly Lazy<VirtualFileSystem> Packs = new(() => new([.. Application.GamePackFiles(TestPaths.Packs).Select(Mount.Pack)]));
    static VirtualFileSystem Data => Packs.Value;

    static readonly string[] Fixtures =
    [
        ThingLooks.Cauldron, ThingLooks.Brew, ThingLooks.Ladle, ThingLooks.Fire, ThingLooks.Bubble, ThingLooks.Ripple, ThingLooks.Steam, ThingLooks.Spark,
        ThingLooks.Anvil, ThingLooks.Hammer, ThingLooks.Table,
    ];

    /// <summary>What the pack has, by name.</summary>
    static List<string> Names => [.. Data.List(ThingLooks.Folder.TrimEnd('/')).Where(path => path.EndsWith("/look", StringComparison.Ordinal)).Select(path => path.Split('/')[^2])];

    /// <summary>Every consumable and every ingredient, the carriage and what a town works with has a look, and nothing else; each its own model beside it, which can be read.</summary>
    [Fact]
    public void EveryWareHasALookAndAModel()
    {
        var catalogue = ItemRulesTests.Rules.Catalogue;
        var wanted = catalogue.Consumables.Keys.Concat(catalogue.Ingredients.Keys).Append(ShopMarkup.Carriage.Id).Concat(Fixtures).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(wanted, Names.Order(StringComparer.Ordinal));
        Assert.Equal(ThingLooks.Carriage, ShopMarkup.Carriage.Id);
        Assert.All(Names, name =>
        {
            var look = ThingLooks.Of(Data, name)!;
            Assert.Equal($"{ThingLooks.Folder}{name}/model", look.Model);
            // The colours are those its model's materials ask for, each of them and no more.
            Assert.Equal(Data.Load<ModelData>(look.Model).Materials.Select(material => material.Slot).Distinct().Order(StringComparer.Ordinal), look.Tones.Keys.Order(StringComparer.Ordinal));
        });
    }

    /// <summary>Every ingredient tints the water, every recipe's potion has a colour, and nothing else has one.</summary>
    [Fact]
    public void WhatGoesIntoTheCauldronAndComesOutHasAColour()
    {
        var catalogue = ItemRulesTests.Rules.Catalogue;
        var coloured = catalogue.Ingredients.Keys.Concat(catalogue.Recipes.Keys).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(coloured.Order(StringComparer.Ordinal), Names.Where(name => ThingLooks.Of(Data, name)!.Brew is not null).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Water at first; the more ingredients, the further it goes to their own mixture, whatever their order; what is known to be made has
    /// its own colour (GM6-86).
    /// </summary>
    [Fact]
    public void TheBrewsColours()
    {
        Assert.Equal(BrewColours.Water, BrewColours.Of([], null));
        Assert.Equal("#d23030", BrewColours.Of(["#101010", "#ffffff", null], "#d23030"));
        // Of one colour alone, 62, 80 and 95 of a hundred of the way.
        Assert.Equal(["#c0726c", "#ca5851", "#d03c39"], new[] { 1, 2, 3 }.Select(count => BrewColours.Of([.. Enumerable.Repeat("#d23030", count)], null)));
        Assert.Equal(BrewColours.Of(["#d23030", "#30d230", "#3030d2"], null), BrewColours.Of(["#3030d2", "#d23030", "#30d230"], null));
        // One without a colour leaves the water as it is, and thins the others'.
        Assert.Equal(BrewColours.Water, BrewColours.Of([null], null));
        Assert.NotEqual(BrewColours.Of(["#d23030", "#d23030"], null), BrewColours.Of(["#d23030", null], null));
    }

    /// <summary>The layout guard's fixture of a look and of its colours (LibraryRecords).</summary>
    [Fact]
    public void TheLooksHaveTheirFixture()
    {
        LibraryRecords.Ensure("glowing-flask", new ThingLook
        {
            Model = "models/things/flask/model", Turn = -12, FromAbove = 8.5, Brew = "#c8324a",
            Tones = new Dictionary<string, ThingTone>
            {
                ["cork"] = new() { Lit = "#b98a56", Shadow = "#6d4a30" },
                ["glass"] = new() { Lit = "#dff2f4", Shadow = "#8fb6c4", Band = 0.1, Shine = "#ffffff", ShineRoughness = 0.15, ShineThreshold = 0.8, CastsNoShadow = true },
                ["liquid"] = new() { Lit = "#e0415c", Shadow = "#7c1a38", Glow = "#ff5a70", GlowStrength = 0.35 },
            },
        });
    }

    /// <summary>A mod's look with a colour that is none is none itself, said in the log; and an id that can be no path has none.</summary>
    [Fact]
    public void ALookThatCantBeUsedIsNone()
    {
        const string wrong = "consumable-of-a-mod";
        var look = new ThingLook { Model = "models/things/anvil/model" };
        foreach (var (named, broken) in new[]
        {
            ("red", look with { Brew = "red" }),
            ("green", look with { Tones = new Dictionary<string, ThingTone> { ["cork"] = new() { Lit = "green" } } }),
            ("#1122334455", look with { Tones = new Dictionary<string, ThingTone> { ["cork"] = new() { Shine = "#1122334455" } } }),
        })
        {
            using var data = new LiveViewData(shipped: true, extra: new Dictionary<string, object> { [ThingLooks.PathOf(wrong)] = broken });
            ThingLook? got = look;
            var log = GameTesting.CaptureLog(() => got = ThingLooks.Of(data.Data, wrong));
            Assert.Null(got);
            Assert.Contains(log, line => line.Contains(wrong, StringComparison.Ordinal) && line.Contains($"\"{named}\" isn't a colour", StringComparison.Ordinal));
        }
        Assert.All(new[] { "Big One", "", "a/../b" }, id => Assert.Null(ThingLooks.Of(Data, id)));
    }

    /// <summary>What a look can't say is said in words: a colour that is none, wherever it stands.</summary>
    [Theory]
    [InlineData("red", "#ffffff", "#ffffff", "red")]
    [InlineData("#ffffff", "#12345", "#ffffff", "#12345")]
    [InlineData("#ffffff", "#ffffff", "green", "green")]
    public void AColourThatIsNoneIsSaid(string brew, string lit, string glow, string named)
    {
        var look = new ThingLook { Model = "models/things/flask/model", Brew = brew, Tones = new Dictionary<string, ThingTone> { ["cork"] = new() { Lit = lit, Glow = glow } } };
        Assert.StartsWith($"\"{named}\" isn't a colour (#rrggbb) (at $.", Assert.Single(RecordChecks.Check(look)).ToString());
    }
}
