using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Saves;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Settings;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;
using Statventure.UI.Style;

namespace Statventure.Game.Tests;

/// <summary>
/// "Use" in the pack (GM6 step B5; Docs/Game/Towns.md, "How it works"): which potions have the button, what it says, a potion drunk
/// by a hero whose sheet shows behind the window, and where the focus and the details go. What a potion restores is
/// <see cref="PotionRulesTests"/>', the old pack beside this one <see cref="InventoryTextsTests"/>' and <see cref="PackReferenceTests"/>'.
/// </summary>
public class PackPotionTests
{
    const string Health = "consumable-potion-of-health", Mana = "consumable-potion-of-lesser-mana", Panacea = "consumable-panacea", Viper = "consumable-viper-flask";

    /// <summary>
    /// Ser Alrik's inventory open over his sheet: 166 of 227 HP and 66 of 80 Mana with <paramref name="pack"/> alone, or as
    /// <paramref name="hero"/> has it.
    /// </summary>
    sealed class Pack : IDisposable
    {
        public Pack(IReadOnlyList<string> pack, Func<ActorSheet, ActorSheet>? hero = null, string filter = "all", GameTheme? theme = null)
        {
            S = new ScreensHarness(InventoryScreenFixtures.Width, InventoryScreenFixtures.Height, theme: theme);
            Screen.Attach(S.Parts);
            H.Frame();
            var alrik = SheetHeroes.Played(SheetHeroes.Context(H), "human") with { Gear = new ActorGear { Items = pack } };
            Assert.Equal((166, 66), (alrik.Hp, alrik.Mana));
            SheetHeroes.Open(S, "Ser Alrik", hero?.Invoke(alrik) ?? alrik, SheetHeroes.Look("human"));
            H.Ui.Commands.Run(InventoryScreen.OpenCommand);
            H.Frame();
            if (filter != "all")
                H.Click(S.Q($"#inventory-modal [data-item-filter=\"{filter}\"]"));
        }

        public ScreensHarness S { get; }
        public InventoryScreen Screen { get; } = new();
        public GameUiHarness H => S.H;
        public ActorSheet Hero => S.Session.Current!.Hero;
        public IReadOnlyList<string> Items => Hero.GearOrEmpty.Items;
        public UiElement? Focused => S.Document.FocusedElement;

        public UiElement Row(string id) => S.Q($"#owned-items-list > [data-item-id=\"{id}\"]");
        public UiElement Use(string id) => Row(id).Descendants().Single(e => e.HasClass("item-use-button"));
        public UiElement Select(string id) => Row(id).Descendants().Single(e => e.HasClass("item-select-button"));

        /// <summary>Whether a potion's Use looks as if it can be drunk, and its tooltip. It can always be pressed and have the focus.</summary>
        public (bool, string?) Says(string id)
        {
            Assert.False(Use(id).IsDisabled);
            return (Use(id).GetAttribute("aria-disabled") != "true", Use(id).GetAttribute("title"));
        }

        /// <summary>The line under the list: its state and its words.</summary>
        public string Said => S.Q("#inventory-status") is var line ? line.ClassName.Replace("spellbook-status", "").Trim() + ": " + line.TextContent : "";

        /// <summary>Whose details are shown.</summary>
        public string? Shown => S.Find("#item-detail-panel h3")?.TextContent;

        /// <summary>The key pressed on what has the focus.</summary>
        public void Enter() => H.Key("Enter", "Enter");

        public void Dispose() => S.Dispose();
    }

    static readonly (bool, string?) Now = (true, "Use it now, outside battle"), Full = (false, "Already at full strength");

    [Fact]
    public void OnlyAPotionThatIsDrunkOutsideABattleHasUse()
    {
        var all = ItemRulesTests.Rules.Catalogue.Consumables.Keys.Order(StringComparer.Ordinal).ToList();
        using var t = new Pack(all, filter: "consumable");
        Assert.Equal(71, all.Count);
        var drunk = all.Where(id => t.Row(id).Descendants().Any(e => e.HasClass("item-use-button")));
        // The ten Health and Mana Potions and Panacea; not the three cures (GM6-12), and Camping Supplies are the map's.
        string[] potions = [Panacea, .. from size in new[] { "lesser-", "", "greater-", "superior-", "ultimate-" } from what in new[] { "health", "mana" } select $"consumable-potion-of-{size}{what}"];
        Assert.Equal(potions.Order(StringComparer.Ordinal), drunk.Order(StringComparer.Ordinal));
        // Beside the star, and nothing to put on.
        Assert.Equal(["Potion of Health×1UncommonConsumable· Potion", "☆", "Use"], t.Row(Health).Descendants().Where(e => e.Tag == "button").Select(e => e.TextContent));
        Assert.Equal(["Antidote×1CommonConsumable· Potion", "☆"], t.Row("consumable-antidote").Descendants().Where(e => e.Tag == "button").Select(e => e.TextContent));
    }

    [Fact]
    public void APotionPressedIsDrunk()
    {
        using var t = new Pack([Health, Viper, Health, Mana, Health]);
        t.H.Click(t.Row(Health).Descendants().Single(e => e.HasClass("item-favorite-button")));
        t.H.Sounds.Clear();
        Assert.Equal(("166", "227"), (t.S.Q("#hp-current").TextContent, t.S.Q("#hp-max").TextContent));
        var meter = t.S.Q("#hp-meter").GetAttribute("style");
        Assert.Equal(Now, t.Says(Health));
        t.S.Session.Change(save => save with { Hero = save.Hero with { Hp = 20 } });
        var log = GameTesting.CaptureLog(() => t.H.Click(t.Use(Health)));
        // 50 and 15 % of 227. The first copy goes, the star stays with the others.
        Assert.Equal("is-success: You drink Potion of Health: +84 HP.", t.Said);
        Assert.Contains("Info [Inventory] You drink Potion of Health: +84 HP.", log);
        Assert.Equal((104, 66), (t.Hero.Hp, t.Hero.Mana));
        Assert.Equal([Viper, Health, Mana, Health], t.Items);
        Assert.Equal([Health], t.Hero.GearOrEmpty.Favourites);
        // Saved, and shown: the pack's count and the row's, the sheet's number and bar behind the window.
        Assert.Equal(t.Hero, t.H.Storage.Saves.Load<SaveGame>(t.S.Session.CurrentSlot!).Value.Hero);
        Assert.Equal("4", t.S.Q("#inventory-count").TextContent);
        Assert.Equal("×2", t.Row(Health).Descendants().Single(e => e.HasClass("item-quantity")).TextContent);
        Assert.Equal("104", t.S.Q("#hp-current").TextContent);
        Assert.NotEqual(meter, t.S.Q("#hp-meter").GetAttribute("style"));
        // The cork, not the press (GM6-63).
        t.H.Frame();
        Assert.Equal([SoundNames.PotionUncorked], t.H.Sounds);
        Assert.True(t.Screen.IsOpen);
    }

    [Fact]
    public void WhatTheHeroWearsCounts()
    {
        // The Triage Pouch heals 10 % more (GM6-13), Titan's Band gives more HP to fill: it is the sheet's maximum that counts.
        const string pouch = "artifact-triage-pouch-artifact", band = "artifact-titans-band-artifact";
        using var t = new Pack([pouch, band, Health, Health], hero => hero with { Hp = 227, Gear = hero.GearOrEmpty with { Equipment = new() { Artifact1 = pouch, Artifact2 = band } } });
        Assert.Equal(("227", "259"), (t.S.Q("#hp-current").TextContent, t.S.Q("#hp-max").TextContent));
        Assert.Equal(Now, t.Says(Health));
        t.H.Click(t.Use(Health));
        Assert.Equal("is-success: You drink Potion of Health: +32 HP.", t.Said);
        Assert.Equal(Full, t.Says(Health));
        t.S.Session.Change(save => save with { Hero = save.Hero with { Hp = 20 } });
        t.H.Click(t.Use(Health));
        // 50 and 15 % of 259, a tenth more, floored at each step.
        Assert.Equal("is-success: You drink Potion of Health: +96 HP.", t.Said);
    }

    [Fact]
    public void AButtonThatWouldDoNothingLooksOffAndItsTooltipSaysWhy()
    {
        using var t = new Pack([Health, Mana, Panacea], hero => hero with { Hp = 227 });
        Assert.Equal((Full, Now, Now), (t.Says(Health), t.Says(Mana), t.Says(Panacea)));
        // As the hero changes behind the window, so do the buttons.
        t.S.Session.Change(save => save with { Hero = save.Hero with { Mana = 80 } });
        Assert.Equal((Full, Full, Full), (t.Says(Health), t.Says(Mana), t.Says(Panacea)));
        t.S.Session.Change(save => save with { Hero = save.Hero with { Hp = 226 } });
        Assert.Equal((Now, Full, Now), (t.Says(Health), t.Says(Mana), t.Says(Panacea)));
        // Nothing heals an undead, who isn't at full strength (fault A 5); their Mana can be filled.
        t.S.Session.Change(save => save with { Hero = save.Hero with { Race = "undead", Hp = 40, Mana = 10 }, Look = SheetHeroes.Look("undead") });
        Assert.Equal(((false, "Potions can't heal you"), Now, Now), (t.Says(Health), t.Says(Mana), t.Says(Panacea)));
        t.S.Session.Change(save => save with { Hero = save.Hero with { Mana = 9999 } });
        Assert.Equal((false, "Potions can't heal you, and your Mana is full"), t.Says(Panacea));
    }

    /// <summary>GM6-62: by the pointer and by the key, as often as it is pressed; nothing is drunk.</summary>
    [Fact]
    public void AButtonThatWouldDoNothingSaysWhyWhenItIsPressed()
    {
        using var t = new Pack([Health, Mana, Panacea]);
        t.S.Session.Change(save => save with { Hero = save.Hero with { Race = "undead", Hp = 40, Mana = 9999 }, Look = SheetHeroes.Look("undead") });
        var hero = t.Hero;
        void Refused(string id, string why, Action press)
        {
            t.Screen.SetStatus("");
            t.H.Sounds.Clear();
            Assert.DoesNotContain(GameTesting.CaptureLog(press), line => line.Contains(why, StringComparison.Ordinal));
            t.H.Frame();
            Assert.Equal($"is-error: {why}.", t.Said);
            // The refusal's sound alone, not the press's too.
            Assert.Equal([SoundNames.Refused], t.H.Sounds);
            Assert.Same(t.Use(id), t.Focused);
            Assert.Equal((false, why), t.Says(id));
            Assert.Same(hero, t.Hero);
        }
        Refused(Health, "Potions can't heal you", () => t.H.Click(t.Use(Health)));
        Refused(Health, "Potions can't heal you", t.Enter);
        Refused(Health, "Potions can't heal you", t.Enter);
        Refused(Mana, "Already at full strength", () => t.H.Click(t.Use(Mana)));
        Refused(Panacea, "Potions can't heal you, and your Mana is full", () => t.H.Click(t.Use(Panacea)));
    }

    /// <summary>GM6-66: the last sip under a resting pointer brings no tooltip over the list; a move does.</summary>
    [Fact]
    public void TheTooltipOfAUseThatTurnedOffWaitsForAMove()
    {
        using var t = new Pack([Health, Health], hero => hero with { Hp = 200 });
        t.H.Click(t.Use(Health));
        Assert.Equal(Full, t.Says(Health));
        t.H.Wait(2);
        Assert.Null(t.S.Find("sv-tooltip"));
        t.H.Move(t.H.Middle(t.Use(Health)) + new Vector2(2, 0));
        t.H.Wait(1);
        Assert.Equal("Already at full strength", t.S.Q("sv-tooltip").TextContent);
    }

    /// <summary>Faint, and the pointer on it lights nothing up: it looks as it does without it, but for its cursor.</summary>
    [Theory]
    [InlineData(GameTheme.Light)]
    [InlineData(GameTheme.Dark)]
    public void AButtonThatWouldDoNothingIsFaintUnderThePointerToo(GameTheme theme)
    {
        using var t = new Pack([Health], hero => hero with { Hp = 227 }, theme: theme);
        string Look(float opacity)
        {
            // The buttons light up over 140 ms.
            t.H.Wait(0.3);
            var style = t.Use(Health).Style!;
            Assert.Equal(opacity, style.Opacity);
            Assert.Equal(opacity == 1 ? "pointer" : "not-allowed", style.Cursor);
            return $"{style.BorderTopColor}; {style.Color}; {style.BackgroundColor}; {string.Join(", ", style.BackgroundImages.Select(image => $"{image.Kind} {image.Angle} {string.Join(" ", image.Stops)}"))}; {string.Join<ShadowValue>(", ", style.BoxShadows)}";
        }
        t.H.Move(new(2, 2));
        var off = Look(0.45f);
        t.H.Move(t.H.Middle(t.Use(Health)));
        Assert.Equal(off, Look(0.45f));
        t.S.Session.Change(save => save with { Hero = save.Hero with { Hp = 20 } });
        Assert.NotEqual(off, Look(1));
        t.H.Move(new(2, 2));
        Assert.Equal(off, Look(1));
    }

    [Fact]
    public void TheFocusStaysOnUseWhileThereIsACopy()
    {
        using var t = new Pack([Health, Panacea, Health, Health], hero => hero with { Hp = 60 });
        t.Select(Health).Focus();
        t.Use(Health).Focus();
        t.Enter();
        Assert.Same(t.Use(Health), t.Focused);
        t.Enter();
        Assert.Equal([Panacea, Health], t.Items);
        Assert.Equal(227, t.Hero.Hp);
        // Full now: the key drinks nothing more, and nothing of the row below, but says why.
        Assert.Equal(Full, t.Says(Health));
        Assert.Same(t.Use(Health), t.Focused);
        t.Enter();
        Assert.Equal("is-error: Already at full strength.", t.Said);
        Assert.Same(t.Use(Health), t.Focused);
        Assert.Equal([Panacea, Health], t.Items);
        Assert.Equal("Potion of Health", t.Shown);
    }

    [Fact]
    public void AfterTheLastCopyTheRowInItsPlaceHasTheFocusAndTheDetails()
    {
        using var t = new Pack([Mana, Panacea, Health], hero => hero with { Hp = 20, Mana = 5, Gear = hero.GearOrEmpty with { Favourites = [Panacea, Mana] } });
        t.Select(Panacea).Focus();
        t.Use(Panacea).Focus();
        Assert.Equal("Panacea", t.Shown);
        t.Enter();
        Assert.Equal([Mana, Health], t.Items);
        // The star goes with the last copy (T 12).
        Assert.Equal([Mana], t.Hero.GearOrEmpty.Favourites);
        Assert.Same(t.Select(Health), t.Focused);
        Assert.Equal("Potion of Health", t.Shown);
        // The key held down or pressed once more: the row's own button only shows it.
        t.Enter();
        Assert.Equal([Mana, Health], t.Items);
        // The list's last row gone: the one above it.
        t.Use(Health).Focus();
        t.Enter();
        Assert.Equal([Mana], t.Items);
        Assert.Same(t.Select(Mana), t.Focused);
        Assert.Equal("Potion of Lesser Mana", t.Shown);
        // The very last: on the category's button, the details as they were at first.
        t.Use(Mana).Focus();
        t.Enter();
        Assert.Empty(t.Items);
        Assert.Same(t.S.Q("#inventory-modal [data-item-filter=\"all\"]"), t.Focused);
        Assert.Equal("Select an item to reveal its details.", t.S.Q("#item-detail-panel p").TextContent);
        Assert.StartsWith("is-success: You drink Potion of Lesser Mana: +", t.Said);
        t.H.Key("Escape", "Escape");
        Assert.False(t.Screen.IsOpen);
    }

    [Fact]
    public void TheLastOfACategoryLeavesTheFocusOnItsButton()
    {
        using var t = new Pack([Health, InventoryItems.Rune], filter: "consumable");
        t.H.Click(t.Use(Health));
        Assert.Equal("◫No consumable items owned.", t.S.Q("#owned-items-list").TextContent);
        Assert.Same(t.S.Q("#inventory-modal [data-item-filter=\"consumable\"]"), t.Focused);
        // The pointer is where the button was.
        Assert.Null(t.Shown);
    }

    [Fact]
    public void AListScrolledDownStaysWhereItWas()
    {
        var others = ItemRulesTests.Rules.Catalogue.Ingredients.Keys.ToList();
        using var t = new Pack([.. others[..30], Health, Health, .. others[30..]]);
        t.H.Move(new(2, 2));
        var list = t.S.Q("#owned-items-list");
        t.Row(others[28]).ScrollIntoView();
        t.H.Frame();
        var (top, at) = (list.ScrollTop, t.Row(Health).GetBoundingClientRect().Y);
        Assert.True(top > 1000);
        foreach (var left in new[] { 1, 0 })
        {
            // (Full after the first one.)
            t.S.Session.Change(save => save with { Hero = save.Hero with { Hp = 20 } });
            t.H.Click(t.Use(Health));
            t.H.Frame();
            Assert.Equal(top, list.ScrollTop);
            Assert.Equal(at, t.Row(left == 1 ? Health : others[30]).GetBoundingClientRect().Y);
        }
        Assert.Same(t.Select(others[30]), t.Focused);
    }

    /// <summary>The row that comes under the pointer when one is drunk up is the one whose details are shown.</summary>
    [Fact]
    public void ThePointerOverTheRowInItsPlaceAgreesWithTheDetails()
    {
        using var t = new Pack([Mana, Health, Viper, Panacea]);
        t.H.Click(t.Use(Health));
        t.H.Frame();
        t.H.Frame();
        Assert.Equal("Viper Flask", t.Shown);
        t.H.Move(t.H.Middle(t.Row(Panacea)));
        Assert.Equal("Panacea", t.Shown);
    }
}
