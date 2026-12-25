using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Races;
using Statventure.Game.Screens.Sheet;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The paper doll's actions (GM3 step 16; Docs/Game/Arms.md, "How it works", step 16): a filled slot's click takes its item
/// off (<c>unequip-item</c>), an empty one's opens the inventory filtered to it (<c>open-inventory</c>, step 15's),
/// <c>equip-item=&lt;slot&gt; &lt;id&gt;</c> puts one on by the old rules; each message on the inventory's status line (Q101), a
/// done action saved and logged, a refused one neither; the sheet's numbers counting the gear; the figure asked for with
/// what it holds on every change (<see cref="WornGear"/>); the slots' pictures through the item views (step 15's). They read
/// the log, so they run apart from the tests beside them.
/// </summary>
[Collection("Game log")]
public class DollActionsTests
{
    /// <summary>The figures the sheet asks for, with the gear each wears ("sword@socket.hand.R"; "-" for none).</summary>
    sealed class GearViews : IHeroViews
    {
        public List<string> Shown { get; } = [];

        public void ShowFigure(UiElement surface, string race, LookHero? look) => Shown.Add("without gear");

        public void ShowFigure(UiElement surface, string race, LookHero? look, FigureGear gear) =>
            Shown.Add(gear.Items.Count == 0 ? "-" : string.Join(" ", gear.Items.Select(i => $"{i.Model.Split('/')[^1]}@{i.Socket}")));

        public bool ShowEmblem(UiElement surface, string race, string? emblem) => false;

        public void Hide(UiElement surface)
        {
        }
    }

    /// <summary>What the sheet asks of the slots' pictures ("still &lt;slot&gt; &lt;id&gt;", "hide &lt;slot&gt;"), and the surfaces showing.</summary>
    sealed class SlotPictures : IItemViews
    {
        public List<string> Calls { get; } = [];
        public List<UiElement> Showing { get; } = [];

        static string Key(UiElement surface) => surface.GetAttribute("id")!["equipment-picture-".Length..];

        public void ShowStill(UiElement surface, GameItem item)
        {
            Calls.Add($"still {Key(surface)} {item.Id}");
            Showing.Add(surface);
        }

        public void ShowLarge(UiElement surface, GameItem item, LookHero? wearer) => Calls.Add($"large {Key(surface)} {item.Id}");

        public void Hide(UiElement surface)
        {
            Calls.Add($"hide {Key(surface)}");
            Assert.True(Showing.Remove(surface), "a surface let go that wasn't showing: " + string.Join(", ", Calls));
        }
    }

    sealed class Doll : IDisposable
    {
        public Doll(ActorGear gear, bool status = true)
        {
            S = new ScreensHarness(1440, 960);
            S.H.Commands(S.Ran, SheetScreen.InventoryCommand);
            S.Sheet.Views = Views;
            S.Sheet.ItemViews = Pictures;
            if (status)
                S.Document.Body!.Append("p", "spellbook-status").SetAttribute("id", "inventory-status");
            DollScreenFixtures.OpenWearing(S, gear);
        }

        public ScreensHarness S { get; }
        public GearViews Views { get; } = new();
        public SlotPictures Pictures { get; } = new();

        /// <summary>The slots' picture boxes in the page now.</summary>
        public List<UiElement> Surfaces => [.. S.Document.QuerySelectorAll(".equipment-slot-picture")];
        public ActorSheet Hero => S.Session.Current!.Hero;
        public ActorEquipment Equipment => Hero.GearOrEmpty.Equipment;
        public UiElement Slot(string key) => S.Q($"[data-equipment-slot=\"{key}\"] .equipment-slot-content");

        /// <summary>What a slot shows: its content's element's classes and words ("equipment-slot-empty-button: Empty · Choose item").</summary>
        public string Shows(string key) => Slot(key).ElementChildren.Single() is var shown ? $"{shown.ClassName}: {shown.TextContent}" : "";
        public string Status => $"{S.Q("#inventory-status").ClassName}: {S.Q("#inventory-status").TextContent}";

        /// <summary>The sheet's log lines while <paramref name="act"/> runs (then a frame).</summary>
        public string Said(Action act) =>
            string.Join(" | ", GameTesting.CaptureLog(() =>
            {
                act();
                S.H.Frame();
            }).Where(l => l.Contains("[Sheet]", StringComparison.Ordinal)));

        public string Numbers() => HeroLines.Numbers(Hero, ActorRules.Evaluate(Hero, Context, S.H.Settings.DevMode));

        SheetContext Context => S.Sheet.Items!.Context(SheetHeroes.Context(S.H));

        /// <summary>A click in the middle of <paramref name="element"/>, scrolled into the window's middle first.</summary>
        public void Click(UiElement element)
        {
            element.ScrollIntoView(ScrollAlign.Center, mode: ScrollMode.Instant);
            S.H.Frame();
            S.H.Click(element);
        }

        public void Run(string command, string argument)
        {
            S.H.Ui.Commands.Run(command, argument);
            S.H.Frame();
        }

        public void Dispose() => S.Dispose();
    }

    static string Name(string id) => ItemRulesTests.Rules.Get(id)!.Name;

    const string Empty = "equipment-slot-empty-button: Empty · Choose item";

    /// <summary>The HP a piece gives go when it is taken off, and don't come back with it (the old game's <c>updateDerivedValues</c> after both): the save has no more than the maximum.</summary>
    [Fact]
    public void WhatAPieceGaveOfHpGoesWithIt()
    {
        using var doll = new Doll(new() { Items = [BattleScenes.Plate], Equipment = new() { Armor = BattleScenes.Plate } });
        string Shown(string id) => doll.S.Q("#" + id).TextContent;
        doll.S.Session.Change(save => save with { Hero = save.Hero with { Hp = int.Parse(Shown("hp-max")) } });
        var (full, worn) = (doll.Hero.Hp, Shown("hp-max"));
        doll.Run("unequip-item", "armor");
        Assert.True(doll.Hero.Hp < full);
        Assert.Equal(Shown("hp-max"), $"{doll.Hero.Hp}");
        var left = doll.Hero.Hp;
        doll.Run("equip-item", $"armor {BattleScenes.Plate}");
        Assert.Equal((left, worn), (doll.Hero.Hp, Shown("hp-max")));
    }

    /// <summary>
    /// A filled slot's click takes the item off: saved, the old message on the status line, the hero's numbers logged, the
    /// slot empty again; the empty slot's button then asks the inventory for that slot; <c>equip-item</c> puts it back.
    /// </summary>
    [Fact]
    public void AClickTakesAnItemOffAndEquipItemPutsItBack()
    {
        using var d = new Doll(DollScreenFixtures.Full);
        var name = Name(DollScreenFixtures.Longsword);
        var said = d.Said(() => d.Click(d.S.Q("[data-unequip-slot=\"primaryHand\"] .equipment-slot-item-name")));
        Assert.Null(d.Equipment.PrimaryHand);
        Assert.Contains(DollScreenFixtures.Longsword, d.Hero.GearOrEmpty.Items);
        Assert.Equal($"Info [Sheet] {name} unequipped: {d.Numbers()}", said);
        Assert.Equal($"spellbook-status is-success: {name} unequipped", d.Status);
        Assert.Equal(Empty, d.Shows("primaryHand"));
        Assert.Empty(d.S.Ran);
        d.Click(d.S.Q("[data-equipment-slot=\"primaryHand\"] .equipment-slot-empty-button"));
        Assert.Equal(["open-inventory primaryHand"], d.S.Ran);
        said = d.Said(() => d.S.H.Ui.Commands.Run(SheetScreen.EquipCommand, $"primaryHand {DollScreenFixtures.Longsword}"));
        Assert.Equal(DollScreenFixtures.Longsword, d.Equipment.PrimaryHand);
        Assert.Equal($"Info [Sheet] {name} equipped in Primary hand: {d.Numbers()}", said);
        Assert.Equal($"spellbook-status is-success: {name} equipped in Primary hand", d.Status);
        Assert.Equal("equipment-slot-control is-compact item-rarity-rare is-forged", d.Slot("primaryHand").ElementChildren.Single().ClassName);
        // The off hand by command too; the space between the slot and the id may be more than one.
        d.Run(SheetScreen.UnequipCommand, "offHand");
        Assert.Null(d.Equipment.OffHand);
        d.Run(SheetScreen.EquipCommand, $"  offHand   {DollScreenFixtures.KiteShield} ");
        Assert.Equal(DollScreenFixtures.KiteShield, d.Equipment.OffHand);
    }

    /// <summary>
    /// A refused action (the rules' old message) shows on the status line as an error and changes, saves and logs nothing;
    /// a malformed argument is logged and does nothing; without the inventory's status line the actions work the same.
    /// </summary>
    [Fact]
    public void ARefusalSaysWhyAndChangesNothing()
    {
        using var d = new Doll(DollScreenFixtures.Gear(DollScreenFixtures.TwoHanded.Equipment) with
        {
            Items = [.. DollScreenFixtures.TwoHanded.Items, DollScreenFixtures.KiteShield],
        });
        var before = d.S.Session.Current;
        Assert.Equal("", d.Said(() => d.S.H.Ui.Commands.Run(SheetScreen.EquipCommand, $"offHand {DollScreenFixtures.KiteShield}")));
        Assert.Same(before, d.S.Session.Current);
        Assert.Equal("spellbook-status is-error: Off-hand is occupied by a two-handed weapon", d.Status);
        // The blocked off hand: nothing to click; nor its command (the rules' silent no).
        Assert.True(d.S.Q("[data-equipment-slot=\"offHand\"]").HasClass("is-blocked"));
        Assert.Equal("equipment-slot-empty-button: Occupied by two-handed weapon", d.Shows("offHand"));
        Assert.Equal("", d.Said(() => d.Click(d.Slot("offHand"))));
        Assert.Equal("", d.Said(() => d.S.H.Ui.Commands.Run(SheetScreen.UnequipCommand, "offHand")));
        Assert.Same(before, d.S.Session.Current);
        Assert.Empty(d.S.Ran);
        // Arguments that name no slot and item.
        foreach (var argument in new[] { "", "primaryHand", "nowhere " + DollScreenFixtures.KiteShield, DollScreenFixtures.KiteShield })
            Assert.Equal($"Warning [Sheet] equip-item: \"{argument}\" names no slot and item (<slot> <id>)", d.Said(() => d.S.H.Ui.Commands.Run(SheetScreen.EquipCommand, argument)));
        Assert.Equal("Warning [Sheet] unequip-item: \"nowhere\" names no slot", d.Said(() => d.S.H.Ui.Commands.Run(SheetScreen.UnequipCommand, "nowhere")));
        Assert.Same(before, d.S.Session.Current);
        // Taking the two-handed weapon off frees both hands; with no status line it is done all the same.
        using var quiet = new Doll(DollScreenFixtures.TwoHanded, status: false);
        quiet.Run(SheetScreen.UnequipCommand, "primaryHand");
        Assert.Equal((null, null), (quiet.Equipment.PrimaryHand, quiet.Equipment.OffHand));
        Assert.False(quiet.S.Q("[data-equipment-slot=\"offHand\"]").HasClass("is-blocked"));
        Assert.Equal(Empty, quiet.Shows("offHand"));
    }

    /// <summary>
    /// Each gear action's one sound (GM3 step 17; Q151–Q155): an equip by the item's category, a shield's as armour's; an
    /// unequip <c>item-unequipped</c>, by command or by a click on the slot (over the press); a refusal <c>ui-refused</c>;
    /// a silent no (the blocked off hand) nothing.
    /// </summary>
    [Fact]
    public void EachGearActionSoundsItsOwn()
    {
        using var d = new Doll(DollScreenFixtures.Full);
        var worn = d.Equipment;
        var keys = new[] { "primaryHand", "offHand", "armor", "artifact1", "artifact2" };
        d.S.H.Sounds.Clear();
        foreach (var key in keys)
            d.Run(SheetScreen.UnequipCommand, key);
        Assert.Equal(Enumerable.Repeat(SoundNames.ItemUnequipped, 5), d.S.H.Sounds);
        d.S.H.Sounds.Clear();
        foreach (var key in keys)
            d.Run(SheetScreen.EquipCommand, $"{key} {worn[EquipmentSlots.OfKey(key)!.Value]}");
        Assert.Equal(worn, d.Equipment);
        Assert.Equal([SoundNames.WeaponEquipped, SoundNames.ArmorEquipped, SoundNames.ArmorEquipped, SoundNames.ArtifactEquipped, SoundNames.ArtifactEquipped], d.S.H.Sounds);
        // A click on a filled slot: the unequip's sound, not the press GM1's listener asks for first.
        d.S.H.Sounds.Clear();
        d.Click(d.S.Q("[data-unequip-slot=\"primaryHand\"] .equipment-slot-item-name"));
        Assert.Equal([SoundNames.ItemUnequipped], d.S.H.Sounds);
        // Refused: the rules' message and ui-refused; the silent no of the blocked off hand sounds nothing of its own.
        using var two = new Doll(DollScreenFixtures.Gear(DollScreenFixtures.TwoHanded.Equipment) with
        {
            Items = [.. DollScreenFixtures.TwoHanded.Items, DollScreenFixtures.KiteShield],
        });
        two.S.H.Sounds.Clear();
        two.Run(SheetScreen.EquipCommand, $"offHand {DollScreenFixtures.KiteShield}");
        Assert.Equal([SoundNames.Refused], two.S.H.Sounds);
        two.Run(SheetScreen.UnequipCommand, "offHand");
        two.Run(SheetScreen.EquipCommand, "nowhere " + DollScreenFixtures.KiteShield);
        Assert.Equal([SoundNames.Refused], two.S.H.Sounds);
    }

    /// <summary>
    /// An id the data doesn't know stays in its slot (Q72): nothing to click, and the commands leave it; under the pointer it
    /// stays still, neither hovered nor lifted (the user's Q109).
    /// </summary>
    [Fact]
    public void AnUnavailableItemStaysPut()
    {
        using var d = new Doll(DollScreenFixtures.Unknown);
        var before = d.S.Session.Current;
        var slot = d.Slot("offHand");
        var control = slot.ElementChildren.Single();
        Assert.Equal("equipment-slot-control is-compact is-unavailable item-rarity-common", control.ClassName);
        Assert.Equal("", d.Said(() => d.Click(slot.Descendants().First(e => e.HasClass("equipment-slot-item-name")))));
        float Lift() => slot.GetBoundingClientRect().Top - control.GetBoundingClientRect().Top;
        d.S.H.Move(d.S.H.Middle(control));
        d.S.H.Wait(0.3);
        var (hovered, lifted) = (control.IsHovered, Lift());
        d.S.H.Move(new System.Numerics.Vector2(2, 2));
        d.S.H.Wait(0.3);
        Assert.Equal((false, Lift()), (hovered, lifted));
        Assert.Equal("", d.Said(() => d.S.H.Ui.Commands.Run(SheetScreen.UnequipCommand, "offHand")));
        Assert.Same(before, d.S.Session.Current);
        Assert.Empty(d.S.Ran);
        Assert.Equal("spellbook-status", d.S.Q("#inventory-status").ClassName);
    }

    /// <summary>
    /// Each filled slot's picture box shows its item through the item views (step 15's <see cref="IItemViews"/>, GM3-P36),
    /// an unavailable one as the inventory's rows show it; a slot written again lets its picture go first, an emptied one
    /// shows none; the sheet hidden (its character closed) lets them all go, and they show again with it.
    /// </summary>
    [Fact]
    public void TheSlotsPicturesAreTheItemViews()
    {
        using var d = new Doll(DollScreenFixtures.Full);
        string[] full =
        [
            $"still primaryHand {DollScreenFixtures.Longsword}", $"still offHand {DollScreenFixtures.KiteShield}", $"still armor {DollScreenFixtures.FullPlate}",
            $"still artifact1 {DollScreenFixtures.Bell}", $"still artifact2 {DollScreenFixtures.Plume}",
        ];
        Assert.Equal(full, d.Pictures.Calls);
        Assert.Equal(d.Surfaces, d.Pictures.Showing);
        d.Pictures.Calls.Clear();
        d.Run(SheetScreen.UnequipCommand, "primaryHand");
        Assert.Equal(["hide primaryHand"], d.Pictures.Calls);
        d.Run(SheetScreen.EquipCommand, $"primaryHand {DollScreenFixtures.Longsword}");
        Assert.Equal(["hide primaryHand", $"still primaryHand {DollScreenFixtures.Longsword}"], d.Pictures.Calls);
        Assert.Equal([.. d.Surfaces.OrderBy(e => e.GetAttribute("id"))], [.. d.Pictures.Showing.OrderBy(e => e.GetAttribute("id"))]);
        // The character closed: every picture let go; opened again, shown again.
        d.Pictures.Calls.Clear();
        d.S.Session.Leave();
        d.S.H.Frame();
        Assert.Equal(5, d.Pictures.Calls.Count(c => c.StartsWith("hide ", StringComparison.Ordinal)));
        Assert.Empty(d.Pictures.Showing);
        d.Pictures.Calls.Clear();
        DollScreenFixtures.OpenWearing(d.S, DollScreenFixtures.Unknown);
        Assert.Equal(
        [
            $"still primaryHand {DollScreenFixtures.Longsword}", "still offHand armor-tower-of-dawn-shield", "still armor armor-starweave-robe-armor",
            "still artifact1 artifact-lantern-of-ages-artifact", $"still artifact2 {DollScreenFixtures.Plume}",
        ], d.Pictures.Calls);
        Assert.Equal(d.Surfaces, d.Pictures.Showing);
    }

    /// <summary>
    /// The sheet's numbers count what the hero wears (<see cref="Data.Items.ItemRules.Context"/>: the armour's Armor and
    /// Evasion), and the figure is asked for with its weapons and shield on every change.
    /// </summary>
    [Fact]
    public void TheNumbersAndTheFigureFollowTheGear()
    {
        using var d = new Doll(DollScreenFixtures.Full);
        var rules = d.S.Sheet.Items!;
        string Armor(ActorSheet hero, bool gear) =>
            SheetTexts.Number(ActorRules.Evaluate(hero, gear ? rules.Context(SheetHeroes.Context(d.S.H)) : SheetHeroes.Context(d.S.H), false).Defenses.Armor.Current);
        Assert.Equal(Armor(d.Hero, true), d.S.Q("#armor-value").TextContent);
        Assert.NotEqual(Armor(d.Hero, false), Armor(d.Hero, true));
        Assert.Equal("sword@socket.hand.R shield@socket.shield.L", d.Views.Shown[^1]);
        d.Run(SheetScreen.UnequipCommand, "armor");
        Assert.Equal(Armor(d.Hero, true), d.S.Q("#armor-value").TextContent);
        Assert.Equal("sword@socket.hand.R shield@socket.shield.L", d.Views.Shown[^1]);
        d.Run(SheetScreen.UnequipCommand, "offHand");
        Assert.Equal(Armor(d.Hero, false), d.S.Q("#armor-value").TextContent);
        Assert.Equal("sword@socket.hand.R", d.Views.Shown[^1]);
        d.Run(SheetScreen.UnequipCommand, "primaryHand");
        Assert.Equal("-", d.Views.Shown[^1]);
        Assert.DoesNotContain("without gear", d.Views.Shown);
    }
}
