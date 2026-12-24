using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Races;
using Statventure.Game.Screens.Sheet;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// The hero's sheet and inventory during a battle (GM5-11, GM5-15; step C2): only to be read, each control's tooltip saying
/// why, and as before when it is over.
/// </summary>
public class BattleLockTests
{
    const string Locked = "Locked during a battle";

    /// <summary>Every control of the sheet that changes the hero.</summary>
    const string Controls = "#race-select-button, #exp-input, #add-exp-button, #restore-button, #level-up-button, .resource-adjust-button, .resource-adjust-input, .resource-restore-button, "
        + ".defense-bonus-input, .currency-input, #respec-button, .stat-stepper, .stat-input, .stat-bonus-input";

    static List<(UiElement Element, bool Disabled, string? Title)> States(BattleScenes s) =>
        [.. s.H.Document.QuerySelectorAll(Controls).Select(e => (e, e.HasAttribute("disabled"), e.GetAttribute("title")))];

    static BattleScenes Paused(bool dev = true, IReadOnlyList<string>? pack = null)
    {
        var s = new BattleScenes(dev: dev);
        s.Open(s.Hero(pack) with { FreePoints = 3, Experience = 1e6 });
        s.Fight([Enemy(1, "Bandit"), Enemy(2, "Archer")]);
        s.Until("player");
        s.Press("#combat-sheet-button");
        return s;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EveryControlOfTheSheetIsLockedDuringABattleAndAsBeforeAfterIt(bool dev)
    {
        using var s = new BattleScenes(dev: dev);
        s.Open(s.Hero() with { FreePoints = 3, Experience = 1e6 });
        var before = States(s);
        Assert.True(before.Count > 50);
        Assert.Contains(before, state => !state.Disabled);
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        s.Press("#combat-sheet-button");
        Assert.All(States(s), state => Assert.Equal((true, Locked), (state.Disabled, state.Title)));
        Assert.Equal(Locked, s.Q("#race-select-button").GetAttribute("aria-label"));
        s.Session.LeaveBattle();
        s.H.Frame();
        Assert.Equal(before, States(s));
    }

    /// <summary>At the sheet; a wolf of the hero's strikes next, and its second blow decides the battle.</summary>
    static BattleScenes Deciding(IReadOnlyList<string>? pack = null)
    {
        var s = new BattleScenes();
        s.Open(s.Hero(pack) with { FreePoints = 3, Experience = 1e6 });
        var wolf = new Fighter("summon-1", "Grey Wolf", BattleSide.Party, Enemy(9, "").Sheet) { SummonedBy = "player" };
        var bandit = Enemy(1, "Bandit", speed: 1);
        s.Fight([wolf, bandit], draw: 0.01);
        s.Theirs();
        Assert.Equal("summon-1", s.Battle.Current!.Id);
        s.Press("#combat-sheet-button");
        return s;
    }

    static void Blow(BattleScenes s, bool last)
    {
        var bandit = s.Battle.Find("enemy-1")!;
        bandit.Sheet = bandit.Sheet with { Hp = last ? 1 : 200 };
        var hp = bandit.Sheet.Hp;
        s.Wait();
        s.H.Frame();
        Assert.True(bandit.Sheet.Hp < hp);
        Assert.Equal(last ? BattleOutcome.Victory : null, s.Battle.Outcome);
    }

    [Fact]
    public void TheSheetIsFreeAsSoonAsTheBattleIsDecidedBehindIt()
    {
        // GM5-51: nothing pressed, nothing left yet.
        using var s = Deciding();
        UiElement Slot() => s.Q("[data-unequip-slot=\"primaryHand\"]");
        Slot().Focus();
        var slot = Slot();
        Blow(s, last: false);
        Assert.Same(slot, Slot());
        Assert.All(States(s), state => Assert.Equal((true, Locked), (state.Disabled, state.Title)));
        Blow(s, last: true);
        Assert.DoesNotContain(States(s), state => state.Title == Locked);
        Assert.False(s.Q("#level-up-button").HasAttribute("disabled"));
        // The slot's words are written anew under the focus.
        Assert.False(Slot().HasAttribute("aria-disabled"));
        Assert.Same(Slot(), s.H.Document.FocusedElement);
        s.Press("#level-up-button");
        Assert.Equal(31, s.Saved.Level);
        Slot().Click();
        Assert.Null(s.Saved.GearOrEmpty.Equipment.PrimaryHand);

        // What the hero did meanwhile stays: nobody acts and saves any more, nor when the battle is left.
        s.H.Wait(2);
        s.Press("#combat-view-toggle");
        s.Press("#combat-loot-keep");
        Assert.Equal((31, null), (s.Saved.Level, s.Saved.GearOrEmpty.Equipment.PrimaryHand));
    }

    [Fact]
    public void TheInventoryAndTheCatalogueAreFreeAsSoonAsTheBattleIsDecidedBehindThem()
    {
        using var s = Deciding([Staff, Health]);
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        s.H.Ui.Commands.Run(InventoryScreen.DetailsCommand, Health);
        s.H.Frame();
        UiElement Name(string item) => s.Q($"[data-favorite-item=\"{item}\"]");
        List<UiElement> Equip() => [.. s.H.Document.QuerySelectorAll(".item-equip-button")];
        List<UiElement> Take() => [.. s.H.Document.QuerySelectorAll(".available-item .available-spell-add")];
        var details = s.Text("#item-detail-panel");
        s.H.Ui.Commands.Run(InventoryScreen.CatalogueCommand);
        s.H.Frame();
        var (staff, row) = (Name(Staff), Take()[1]);
        staff.Focus();
        Blow(s, last: false);
        // The lists stay as they are while nothing in them changes: what the pointer and the focus are on too.
        Assert.Same(staff, Name(Staff));
        Assert.Same(row, Take()[1]);
        Assert.Same(staff, s.H.Document.FocusedElement);

        Blow(s, last: true);
        Assert.NotEmpty(Equip());
        Assert.All(Equip().Concat(Take()), button => Assert.False(button.HasAttribute("title")));
        Assert.Contains(Equip(), button => !button.HasAttribute("disabled"));
        Assert.All(Take(), button => Assert.False(button.HasAttribute("disabled")));
        Assert.Same(Name(Staff), s.H.Document.FocusedElement);
        Assert.Equal(details, s.Text("#item-detail-panel"));
        Assert.Equal(2, s.H.Ui.Windows.Layers.Count);
        var pack = s.Saved.GearOrEmpty.Items.Count;
        Take()[0].Click();
        Assert.Equal(pack + 1, s.Saved.GearOrEmpty.Items.Count);
    }

    [Fact]
    public void TheSheetsTwoButtonsOfTheBattle()
    {
        using var s = new BattleScenes();
        s.Open(s.Hero());
        var (toggle, test) = (s.Q("#combat-view-toggle"), s.Q("#combat-open-button"));
        Assert.True(toggle.HasAttribute("disabled") && !toggle.HasClass("is-active") && !test.HasAttribute("disabled"));
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        s.Press("#combat-sheet-button");
        Assert.True(!toggle.HasAttribute("disabled") && toggle.HasClass("is-active") && test.HasAttribute("disabled"));
        s.Press(toggle);
        Assert.True(s.Screen.Showing);
        s.Session.LeaveBattle();
        s.H.Frame();
        Assert.True(toggle.HasAttribute("disabled") && !toggle.HasClass("is-active") && !test.HasAttribute("disabled"));
    }

    [Fact]
    public void ASlotPressedKeepsItsItemAndSaysWhy()
    {
        using var s = Paused();
        UiElement Slot() => s.Q("[data-unequip-slot=\"primaryHand\"]");
        Assert.Equal("true", Slot().GetAttribute("aria-disabled"));
        Assert.EndsWith(" · Locked", Slot().Descendants().Single(e => e.HasClass("equipment-slot-item-meta")).TextContent);
        // It can still be read: the tooltip of a forged weapon is there.
        Assert.NotNull(s.Q("#forged-tip-primaryHand"));
        s.H.Sounds.Clear();
        Slot().Click();
        s.H.Frame();
        Assert.Equal(Sword, s.Saved.GearOrEmpty.Equipment.PrimaryHand);
        Assert.Equal([SoundNames.Refused], s.H.Sounds);
        Assert.Equal(Locked, s.Text("#backup-status"));

        s.Session.LeaveBattle();
        s.H.Frame();
        Assert.False(Slot().HasAttribute("aria-disabled"));
        Assert.EndsWith(" · Remove", Slot().Descendants().Single(e => e.HasClass("equipment-slot-item-meta")).TextContent);
        Slot().Click();
        Assert.Null(s.Saved.GearOrEmpty.Equipment.PrimaryHand);
    }

    [Fact]
    public void TheInventoryCanBeReadAndFavouritesSetButNothingPutOn()
    {
        using var s = Paused(pack: [Staff, Health]);
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        s.H.Frame();
        var buttons = s.H.Document.QuerySelectorAll(".item-equip-button").ToList();
        Assert.NotEmpty(buttons);
        Assert.All(buttons, button => Assert.Equal((true, Locked), (button.HasAttribute("disabled"), button.GetAttribute("title"))));
        // The command itself, as a key or a mod would run it.
        s.H.Sounds.Clear();
        s.H.Ui.Commands.Run(SheetScreen.EquipCommand, $"primaryHand {Staff}");
        s.H.Frame();
        Assert.Equal(Sword, s.Saved.GearOrEmpty.Equipment.PrimaryHand);
        Assert.Equal((Locked, SoundNames.Refused), (s.Text($"#{InventoryMarkup.StatusId}"), s.H.Sounds.Single()));
        // What couldn't be put on anyway says the same, not its own reason.
        s.H.Ui.Commands.Run(SheetScreen.EquipCommand, $"armor {Staff}");
        Assert.Equal(Locked, s.Text($"#{InventoryMarkup.StatusId}"));

        // A favourite set now stays when the battle saves the hero.
        s.Q($"[data-favorite-item=\"{Staff}\"]").Click();
        Assert.Contains(Staff, s.Saved.GearOrEmpty.Favourites);
        s.H.Ui.Commands.Run(BattleScreen.OpenCommand);
        s.H.Frame();
        s.Press(s.Action("guard"));
        Assert.Contains(Staff, s.Saved.GearOrEmpty.Favourites);

        s.Session.LeaveBattle();
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        s.H.Frame();
        Assert.All(s.H.Document.QuerySelectorAll(".item-equip-button"), button => Assert.False(button.HasAttribute("title")));
        s.H.Ui.Commands.Run(SheetScreen.EquipCommand, $"primaryHand {Staff}");
        Assert.Equal(Staff, s.Saved.GearOrEmpty.Equipment.PrimaryHand);
        s.H.Ui.Commands.Run(SheetScreen.EquipCommand, $"armor {Staff}");
        Assert.DoesNotContain(s.Text($"#{InventoryMarkup.StatusId}"), new[] { "", Locked });
    }

    /// <summary>In a battle the battle's own menu hands potions out (GM6 step B5).</summary>
    [Fact]
    public void NothingIsDrunkFromThePackUntilTheBattleIsOver()
    {
        using var s = Paused(pack: [Health, Health]);
        s.Session.Change(save => save with { Hero = save.Hero with { Hp = 50 } });
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        s.H.Frame();
        UiElement Use() => s.Q($"[data-use-item=\"{Health}\"]");
        Assert.Equal((true, Locked), (Use().HasAttribute("disabled"), Use().GetAttribute("title")));
        var hero = s.Saved;
        s.H.Sounds.Clear();
        Use().RemoveAttribute("disabled");
        Use().Click();
        s.H.Frame();
        Assert.Same(hero, s.Saved);
        Assert.Equal((Locked, SoundNames.Refused), (s.Text($"#{InventoryMarkup.StatusId}"), s.H.Sounds.Single()));
        Assert.True(s.Q($"#{InventoryMarkup.StatusId}").HasClass("is-error"));

        s.Session.LeaveBattle();
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        s.H.Frame();
        Assert.Equal((false, "Use it now, outside battle"), (Use().HasAttribute("disabled"), Use().GetAttribute("title")));
        Use().Click();
        Assert.True(s.Saved.Hp > 50);
    }

    [Fact]
    public void NothingComesFromTheCatalogue()
    {
        using var s = Paused();
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        s.H.Ui.Commands.Run(InventoryScreen.CatalogueCommand);
        s.H.Frame();
        List<UiElement> Buttons() => [.. s.H.Document.QuerySelectorAll(".available-item .available-spell-add")];
        Assert.True(Buttons().Count > 20);
        Assert.All(Buttons(), button => Assert.Equal((true, Locked), (button.HasAttribute("disabled"), button.GetAttribute("title"))));
        var pack = s.Saved.GearOrEmpty.Items;
        foreach (var kind in new[] { "[data-item-id]", "[data-forge-type]", "[data-forge-masterwork]" })
        {
            var button = Buttons().First(e => e.Matches(kind));
            button.RemoveAttribute("disabled");
            button.Click();
        }
        Assert.Equal(pack, s.Saved.GearOrEmpty.Items);
        s.Session.LeaveBattle();
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        s.H.Ui.Commands.Run(InventoryScreen.CatalogueCommand);
        s.H.Frame();
        Assert.All(Buttons(), button => Assert.False(button.HasAttribute("title")));
        Buttons()[0].Click();
        Assert.Equal(pack.Count + 1, s.Saved.GearOrEmpty.Items.Count);
    }

    [Fact]
    public void WhateverAControlShowsTheHeroStaysAsTheBattleHasThem()
    {
        using var s = Paused();
        var hero = s.Saved;
        s.H.Sounds.Clear();
        foreach (var control in s.H.Document.QuerySelectorAll("#restore-button, #level-up-button, .resource-restore-button, .stat-stepper[data-action=\"increase\"]"))
        {
            control.RemoveAttribute("disabled");
            control.Click();
        }
        Assert.Same(hero, s.Saved);
        Assert.NotEmpty(s.H.Sounds);
        Assert.All(s.H.Sounds, sound => Assert.Equal(SoundNames.Refused, sound));
        // Nor the race: its screen doesn't open until the battle is left.
        var races = HeroData.Of(s.H.Document.Files);
        Assert.False(HeroFlow.CanOpen(s.S.Parts, races));
        s.Session.LeaveBattle();
        Assert.True(HeroFlow.CanOpen(s.S.Parts, races));
    }
}
