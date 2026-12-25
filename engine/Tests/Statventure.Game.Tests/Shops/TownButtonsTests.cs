using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Shops;

namespace Statventure.Game.Tests;

/// <summary>The map's buttons for camping, resting and the shops, and what an arrival says (<see cref="TownButtons"/>, GM6 step A7), without the map.</summary>
public class TownButtonsTests
{
    static readonly SheetContext Context = ItemRulesTests.Rules.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces));

    static ActorSheet Hero(int silver = 100, int supplies = 0, string race = "human") => new()
    {
        Race = race, Hp = 1, Purse = new() { Silver = silver }, Gear = new() { Items = [.. Enumerable.Repeat(RestRules.CampingSupplies, supplies)] },
    };

    static IReadOnlyList<TownButton> Shown(ShopPlace? place, ActorSheet hero, IReadOnlyList<Drinker>? companions = null, bool busy = false) => TownButtons.Shown(place, hero, companions ?? [], Context, busy);

    /// <summary>
    /// The old map looked at 17 times (<c>town-rest</c>): the same buttons with the same words. Where the hero was too poor to rest the old
    /// button was gone (GM6-9).
    /// </summary>
    [Fact]
    public void TheButtonsAreTheOldMaps()
    {
        var (looks, poor, seen) = (0, 0, new HashSet<string>());
        foreach (var old in OldRests.Steps().Where(step => step.Action.GetProperty("do").GetString() == "look"))
        {
            looks++;
            var place = old.Place is { } at ? new ShopPlace(new("", "", at.CastleCity), at.Name) : null;
            var ours = Shown(place, old.Hero, old.Companions).ToDictionary(button => button.Id);
            foreach (var their in old.Step.GetProperty("map").EnumerateObject())
            {
                var button = ours.GetValueOrDefault("map-" + their.Name);
                if (button?.Reason is not null && their.Value.ValueKind == System.Text.Json.JsonValueKind.Null)
                {
                    poor++;
                    Assert.Equal("map-rest", button.Id);
                    continue;
                }
                Assert.Equal((old.Name, their.Value.ValueKind == System.Text.Json.JsonValueKind.Null), (old.Name, button is null));
                if (button is null)
                    continue;
                seen.Add(button.Id);
                Assert.Null(button.Reason);
                Assert.Equal(their.Value.GetProperty("title").GetString(), $"{button.Title} · Shortcut: {button.Key}");
                // The shops' words stand in the old page, not in its script.
                if (button.Id is "map-rest" or "map-camp")
                    Assert.Equal(their.Value.GetProperty("text").GetString(), button.Text);
            }
        }
        Assert.Equal((17, 4, 6), (looks, poor, seen.Count));
    }

    [Fact]
    public void WhatShowsStandsInTheOldOrderAndOpensItsShop()
    {
        Assert.Equal(
            ["map-camp C Camp · 8 hours · ×2 -> camp ", "map-rest R Rest · 10 hours · 25 Silver -> rest ", "map-blacksmith B Blacksmith -> open-shop blacksmith",
             "map-item-shop G General Store -> open-shop general", "map-apothecary O Apothecary -> open-apothecary ", "map-tailor U Tailor -> open-shop tailor"],
            Shown(ShopWindow.Alderkeep, Hero(supplies: 2)).Select(button => $"{button.Id} {button.Key} {button.Text} -> {button.Command} {button.Argument}"));
        Assert.Equal(["map-camp"], Shown(null, Hero(supplies: 1)).Select(button => button.Id));
        Assert.Empty(Shown(null, Hero()));
        Assert.Empty(Shown(ShopWindow.Alderkeep, Hero(supplies: 2), busy: true));
    }

    [Fact]
    public void WhoIsTooPoorToRestIsToldSo()
    {
        var off = Shown(ShopWindow.Alderkeep, Hero(silver: 24))[0];
        Assert.Equal(("Rest · 10 hours · 25 Silver", "You need 25 Silver to rest here."), (off.Text, off.Reason));
        Assert.Equal("<button class=\"backup-button\" id=\"map-rest\" type=\"button\" data-map-hotkey=\"R\" aria-keyshortcuts=\"R\" title=\"You need 25 Silver to rest here · Shortcut: R\" aria-disabled=\"true\">Rest · 10 hours · 25 Silver</button>", TownButtons.Html(off));
        var on = Shown(ShopWindow.Millhaven, Hero(silver: 24))[0];
        Assert.Equal("<button class=\"backup-button\" id=\"map-rest\" type=\"button\" data-map-hotkey=\"R\" aria-keyshortcuts=\"R\" title=\"Rest in Millhaven and fully restore HP and Mana · Shortcut: R\">Rest · 10 hours · 15 Silver</button>", TownButtons.Html(on));
        // A settlement's name is a mod's words, no markup.
        Assert.Contains("title=\"Rest in &lt;b&gt;&quot;Inn&quot; and", TownButtons.Html(Shown(new(new("a", "b", false), "<b>\"Inn\""), Hero())[0]), StringComparison.Ordinal);

        Assert.Equal("Arrived in Alderkeep. You can rest here.", TownButtons.Arrived(ShopWindow.Alderkeep, Hero(silver: 25)));
        Assert.Equal("Arrived in Alderkeep. You need 25 Silver to rest here.", TownButtons.Arrived(ShopWindow.Alderkeep, Hero(silver: 24)));
    }

    /// <summary>The tooltips promise HP only when somebody can be healed (fault T 16).</summary>
    [Fact]
    public void TheTooltipsPromiseNoHealingWhereNothingHeals()
    {
        static IEnumerable<string> Titles(params Drinker[] companions) => Shown(ShopWindow.Millhaven, Hero(supplies: 1, race: "undead"), companions).Take(2).Select(button => button.Title);
        Assert.Equal(["Consume Camping Supplies and fully restore Mana", "Rest in Millhaven and fully restore Mana"], Titles());
        Assert.Equal(["Consume Camping Supplies and fully restore HP and Mana", "Rest in Millhaven and fully restore HP and Mana"], Titles(new Drinker("alda", "Alda", Hero())));
    }
}
