using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Game.Screens.Catalogue;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// Dev Mode's item catalogue (GM3 step 17; Docs/Game/Arms.md, "How it works", step 17): opened by the inventory's "+" for
/// its slot, the search emptied and focused; its filter back to All when the inventory opens; Escape and the close buttons;
/// refused without Dev Mode or a character; Forge and Add into the pack with the inventory's details, status line and log
/// (the list written again after an Add only); the rows' pictures (Q6) with the forge rows' fixed samples (Q137). The
/// texts and the forging's draws are <see cref="CatalogueTextsTests"/>'.
/// </summary>
public class CatalogueScreenTests
{
    /// <summary>What the screens asked of the pictures ("still id", "large id", "hide"), the surfaces shown.</summary>
    sealed class RecordingViews : IItemViews
    {
        public List<string> Calls { get; } = [];
        public List<UiElement> Shown { get; } = [];

        public void ShowStill(UiElement surface, GameItem item)
        {
            Calls.Add($"still {item.Id}");
            Shown.Add(surface);
        }

        public void ShowLarge(UiElement surface, GameItem item, LookHero? wearer)
        {
            Calls.Add($"large {item.Id}");
            Shown.Add(surface);
        }

        public void Hide(UiElement surface)
        {
            Calls.Add("hide");
            Assert.True(Shown.Remove(surface), "a surface hidden that wasn't shown");
        }
    }

    /// <summary>The screens with the inventory and the catalogue attached over Ser Alrik's sheet (Dev Mode on), the pictures recorded.</summary>
    sealed class Catalogue : IDisposable
    {
        public Catalogue(bool dev = true, bool hero = true)
        {
            S = new ScreensHarness(CatalogueScreenFixtures.Width, CatalogueScreenFixtures.Height);
            S.H.Settings.DevMode = dev;
            Screen.Views = Views;
            Inventory.Views = Views;
            var parts = S.Parts with { Random = Draws };
            Inventory.Attach(parts);
            Screen.Attach(parts);
            S.H.Frame();
            if (hero)
                SheetHeroes.Open(S, "Ser Alrik", InventoryScreenFixtures.Hero(S.H, empty: false), SheetHeroes.Look("human"));
        }

        public ScreensHarness S { get; }
        public InventoryScreen Inventory { get; } = new();
        public CatalogueScreen Screen { get; } = new();
        public RecordingViews Views { get; } = new();
        public DrawList Draws { get; } = new();
        public GameUiHarness H => S.H;

        public UiElement List => S.Q("#available-items-list");
        public UiElement Search => S.Q("#item-catalogue-search");
        public List<UiElement> Rows => [.. List.ElementChildren.Where(e => e.HasClass("available-item"))];
        public List<string> Titles => [.. Rows.Select(r => r.Descendants().Single(e => e.Tag == "strong").TextContent)];
        public UiElement Status => S.Q("#inventory-status");

        /// <summary>The inventory opened (for a slot) and its "+" clicked; the log said.</summary>
        public List<string> Open(string? slot = null)
        {
            H.Ui.Commands.Run(InventoryScreen.OpenCommand, slot);
            H.Frame();
            return GameTesting.CaptureLog(() => H.Click(S.Q("#item-add-button")));
        }

        public void Filter(string filter) => H.Click(S.Q($"#item-picker [data-item-picker-filter=\"{filter}\"]"));

        public string ActiveFilters => string.Join(" ", S.Document.QuerySelectorAll("#item-picker [data-item-picker-filter]")
            .Where(b => b.HasClass("is-active") && b.GetAttribute("aria-pressed") == "true").Select(b => b.GetAttribute("data-item-picker-filter")));

        public void Dispose() => S.Dispose();
    }

    static ItemRules Rules(Catalogue t) => ItemRules.Load(t.S.Document.Files!);

    [Fact]
    public void TheInventorysPlusOpensItForItsSlotWithTheSearchEmptyAndFocused()
    {
        using var t = new Catalogue();
        var log = t.Open("offHand");
        Assert.True(t.Screen.IsOpen);
        Assert.Equal(EquipmentSlot.OffHand, t.Screen.Slot);
        Assert.Equal([InventoryMarkup.LayerId, CatalogueMarkup.LayerId], t.H.Ui.Windows.Layers.Select(l => l.Id));
        Assert.Same(t.Search, t.S.Document.FocusedElement);
        Assert.Equal("", t.Search.Value);
        Assert.Contains("Info [Catalogue] the item catalogue opened for the Off-hand slot: 29 rows (filter all)", log);
        // The slot's rows only: one-handed weapon types, the shields, the masterworks that go in the off hand.
        Assert.Contains("Forge: Dagger", t.Titles);
        Assert.DoesNotContain("Forge: Greatsword", t.Titles);
        Assert.Contains("Forge: Kite Shield", t.Titles);
        Assert.DoesNotContain("Forge: Full Plate", t.Titles);
        Assert.Contains("Tough-Out", t.Titles);

        // Typed into, closed and opened again from the inventory without a slot: the search empty, every row.
        t.H.Type("dag");
        Assert.Equal(["Forge: Dagger"], t.Titles);
        t.H.Click(t.S.Q("#item-picker .modal-close"));
        Assert.False(t.Screen.IsOpen);
        t.Open();
        Assert.Null(t.Screen.Slot);
        Assert.Equal("", t.Search.Value);
        Assert.Equal(313, t.Rows.Count);
    }

    [Fact]
    public void ItsFilterStaysUntilTheInventoryOpensAgain()
    {
        // The old filter (itemPickerFilter) is set back to All only by openInventory (5726–5734), not by the "+".
        using var t = new Catalogue();
        t.Open();
        Assert.Equal("all", t.ActiveFilters);
        t.Filter("rune");
        Assert.Equal(("rune", "rune", 24), (t.Screen.Filter, t.ActiveFilters, t.Rows.Count));
        t.H.Key("Escape", "Escape");
        t.H.Click(t.S.Q("#item-add-button"));
        Assert.Equal(("rune", "rune", 24), (t.Screen.Filter, t.ActiveFilters, t.Rows.Count));
        t.H.Key("Escape", "Escape");
        t.H.Key("Escape", "Escape");
        Assert.Empty(t.H.Ui.Windows.Layers);
        t.Open();
        Assert.Equal(("all", "all", 313), (t.Screen.Filter, t.ActiveFilters, t.Rows.Count));
    }

    [Fact]
    public void EscapeTheCloseButtonsAndTheBackdropCloseItBeforeTheInventory()
    {
        using var t = new Catalogue();
        foreach (var close in new Action[]
        {
            () => t.H.Click(t.S.Q("#item-picker .modal-close")),
            () => t.H.Click(new Vector2(4, 4)),
            () => t.H.Key("Escape", "Escape"),
            () =>
            {
                // A search typed: Escape still closes the window (the old page's keydown before the field's own).
                t.Search.Focus();
                t.H.Type("plate");
                t.H.Key("Escape", "Escape");
            },
        })
        {
            t.Open();
            close();
            Assert.False(t.Screen.IsOpen);
            Assert.True(t.Inventory.IsOpen);
            Assert.Null(t.S.Find("#item-picker"));
        }
        t.H.Key("Escape", "Escape");
        Assert.False(t.Inventory.IsOpen);
    }

    [Fact]
    public void ItIsDevModesAndACharactersOnly()
    {
        using (var t = new Catalogue(dev: false))
        {
            Assert.False(t.H.Ui.Commands.IsEnabled(CatalogueScreen.OpenCommand));
            t.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
            t.H.Frame();
            Assert.True(t.S.Q("#item-add-button").Hidden);
            Assert.False(t.H.Ui.Commands.Run(CatalogueScreen.OpenCommand));
            Assert.False(t.Screen.IsOpen);
            t.H.Settings.DevMode = true;
            Assert.True(t.H.Ui.Commands.IsEnabled(CatalogueScreen.OpenCommand));
        }
        using (var t = new Catalogue(hero: false))
            Assert.False(t.H.Ui.Commands.IsEnabled(CatalogueScreen.OpenCommand));
        // The character left: the windows close with it.
        using (var t = new Catalogue())
        {
            t.Open();
            t.S.Session.Leave();
            t.H.Frame();
            Assert.False(t.Screen.IsOpen);
            Assert.False(t.Inventory.IsOpen);
        }
    }

    [Fact]
    public void ForgePutsThePieceInThePackShowsItAndKeepsTheList()
    {
        using var t = new Catalogue();
        t.Open();
        var rows = t.Rows;
        t.Draws.Set(Enumerable.Range(0, 200).Select(i => (i * 0.37 + 0.05) % 1));
        var button = t.S.Q("#available-items-list [data-forge-type=\"longsword\"]");
        button.Focus();
        var log = GameTesting.CaptureLog(() => t.H.Click(button));
        var pack = t.S.Session.Current!.Hero.GearOrEmpty.Items;
        Assert.Equal(InventoryItems.Pack.Count + 1, pack.Count);
        var id = pack[^1];
        Assert.StartsWith("weapon-forged-longsword-30-", id);
        var item = Rules(t).Get(id)!;
        Assert.Equal($"{item.Name} forged and added to your inventory", t.Status.TextContent);
        Assert.Equal("spellbook-status is-success", t.Status.GetAttribute("class"));
        Assert.Contains($"Info [Catalogue] {item.Name} forged and added to your inventory ({id})", log);
        // The inventory shows it: counted, in its list, its details in the pane with its large picture.
        Assert.Equal((InventoryItems.Pack.Count + 1).ToString(), t.S.Q("#inventory-count").TextContent);
        Assert.Contains(t.S.Document.QuerySelectorAll("#owned-items-list .inventory-entry"), r => r.GetAttribute("data-item-id") == id);
        Assert.Equal(item.Name, t.S.Q("#item-detail-panel h3").TextContent);
        Assert.Contains($"large {id}", t.Views.Calls);
        // The catalogue's list as it was (the old Forge doesn't write it again), the focus where it was; saved.
        Assert.Equal(rows, t.Rows);
        Assert.Same(button, t.S.Document.FocusedElement);
        Assert.True(t.Screen.IsOpen);
    }

    /// <summary>A Forge sounds <c>item-forged</c> (Q155), weapon, armour or masterwork, over the press; an Add the press alone (GM3 step 17).</summary>
    [Fact]
    public void AForgeSoundsTheHammerAndAnAddThePress()
    {
        using var t = new Catalogue();
        t.Open();
        t.Draws.Set(Enumerable.Range(0, 600).Select(i => (i * 0.37 + 0.05) % 1));
        t.H.Sounds.Clear();
        foreach (var forge in new[] { "[data-forge-type=\"longsword\"]", "[data-forge-type=\"tower-shield\"]", "[data-forge-masterwork=\"winged-hussar\"]" })
        {
            var button = t.S.Q("#available-items-list " + forge);
            button.ScrollIntoView(ScrollAlign.Center, mode: ScrollMode.Instant);
            t.H.Frame();
            t.H.Click(button);
            t.H.Frame();
        }
        Assert.Equal([SoundNames.ItemForged, SoundNames.ItemForged, SoundNames.ItemForged], t.H.Sounds);
        t.Filter("rune");
        t.H.Frame();
        var add = t.S.Q("#available-items-list [data-item-id=\"rune-muscle\"]");
        add.ScrollIntoView(ScrollAlign.Center, mode: ScrollMode.Instant);
        t.H.Frame();
        t.H.Sounds.Clear();
        t.H.Click(add);
        t.H.Frame();
        Assert.Equal("rune-muscle", t.S.Session.Current!.Hero.GearOrEmpty.Items[^1]);
        Assert.Equal([SoundNames.Press], t.H.Sounds);
    }

    [Fact]
    public void AMasterworkAndAnArmourTypeAreForgedAtTheHerosLevel()
    {
        using var t = new Catalogue();
        t.Open();
        t.Draws.Set(Enumerable.Range(0, 200).Select(i => (i * 0.61 + 0.11) % 1));
        t.S.Q("#available-items-list [data-forge-masterwork=\"winged-hussar\"]").Click();
        t.Draws.Set(Enumerable.Range(0, 200).Select(i => (i * 0.29 + 0.13) % 1));
        t.S.Q("#available-items-list [data-forge-type=\"tower-shield\"]").Click();
        t.H.Frame();
        var pack = t.S.Session.Current!.Hero.GearOrEmpty.Items;
        Assert.StartsWith("weapon-masterwork-winged-hussar-30-", pack[^2]);
        Assert.StartsWith("armor-forged-tower-shield-30-", pack[^1]);
    }

    [Fact]
    public void AMasterworkIsForgedAtLevel100AtMostWithLimitlessOff()
    {
        // Q5 (Arms.md, decision 8): Dev Mode makes the masterworks and Exotics at the hero's level, at most 100 with Limitless
        // off (GM15's). A loaded hero is never above 100 then (SheetCorrection); one above it in play still gets 100. The
        // weapon and armour types at the hero's level, as the old forge rows.
        using var t = new Catalogue();
        t.S.Session.Change(save => save with { Hero = save.Hero with { Level = 120 } });
        t.Open();
        Assert.Equal("Random parts and materials · Level 120 · Melee", t.Rows[0].Descendants().First(e => e.Tag == "span").TextContent);
        var hussar = t.Rows.Single(r => r.Descendants().Any(e => e.GetAttribute("data-forge-masterwork") == "winged-hussar"));
        Assert.EndsWith(" · Level 100", hussar.Descendants().First(e => e.Tag == "span").TextContent);
        t.Draws.Set(Enumerable.Range(0, 200).Select(i => (i * 0.61 + 0.11) % 1));
        t.S.Q("#available-items-list [data-forge-masterwork=\"winged-hussar\"]").Click();
        Assert.StartsWith("weapon-masterwork-winged-hussar-100-", t.S.Session.Current!.Hero.GearOrEmpty.Items[^1]);
        // With Limitless on (GM15's) the cap is lifted: a masterwork too at the hero's level.
        var hero = t.S.Session.Current!.Hero;
        foreach (var (limitless, masterwork, level) in new[] { (false, true, 100), (false, false, 120), (true, true, 120), (true, false, 120) })
            Assert.Equal(level, CatalogueMarkup.ForgeLevel(new InventoryState(Rules(t), hero, SheetContext.Plain with { Limitless = limitless }, true), masterwork));
    }

    [Fact]
    public void AddPutsTheItemInThePackAndWritesTheListAgain()
    {
        using var t = new Catalogue();
        t.Open();
        t.Filter("rune");
        var rows = t.Rows;
        var log = GameTesting.CaptureLog(() => t.H.Click(t.S.Q("#available-items-list [data-item-id=\"rune-muscle\"]")));
        var pack = t.S.Session.Current!.Hero.GearOrEmpty.Items;
        Assert.Equal([.. InventoryItems.Pack, "rune-muscle"], pack);
        Assert.Equal("Rune of Muscle added to your inventory", t.Status.TextContent);
        Assert.Equal("spellbook-status is-success", t.Status.GetAttribute("class"));
        Assert.Contains("Info [Catalogue] Rune of Muscle added to your inventory (rune-muscle)", log);
        Assert.Equal("Rune of Muscle", t.S.Q("#item-detail-panel h3").TextContent);
        Assert.Equal(0, t.Draws.Used);
        // The list written again (the old renderAvailableItems after an Add), the same rows in new elements.
        Assert.Equal(rows.Count, t.Rows.Count);
        Assert.DoesNotContain(t.Rows, rows.Contains);
        Assert.Equal(rows.Select(r => r.TextContent), t.Rows.Select(r => r.TextContent));
    }

    [Fact]
    public void EachRowShowsItsPictureAForgeRowAFixedSample()
    {
        // Q6: a picture box in each row; Q137 (the user, 2026-12-13): a forge row shows a sample of its type made as the old
        // masterwork templates are (every draw 0.5) at the hero's level, the same every time; a masterwork row itself so made.
        using var t = new Catalogue();
        t.Open();
        var forge = Rules(t).Forge;
        var surfaces = t.Rows.Select(r => r.ElementChildren.First()).ToList();
        Assert.All(surfaces, s => Assert.Equal(("surface", "item-catalogue-view", "true"), (s.Tag, s.ClassName, s.GetAttribute("aria-hidden"))));
        double Half() => 0.5;
        var expected = new List<string>();
        expected.AddRange(forge.WeaponIds.Select(type => forge.Encode(forge.Generate(new ForgeWeaponOptions { Type = type, Level = 30, Source = "loot", RuneFillChance = 0.3 }, Half))));
        expected.AddRange(forge.ArmorIds.Select(type => forge.Encode(forge.GenerateArmor(new ForgeArmorOptions { Type = type, Level = 30, Source = "loot", RuneFillChance = 0.3 }, Half))));
        expected.AddRange(forge.Tables.Masterworks.Keys.Select(key => forge.Encode(forge.GenerateMasterwork(key, 30, Half)!)));
        expected.AddRange(CatalogueMarkup.CatalogueItems(Rules(t)).Select(item => item.Id));
        var stills = t.Views.Calls.Where(c => c.StartsWith("still ", StringComparison.Ordinal)).Select(c => c[6..]).ToList();
        Assert.Equal(expected, stills.TakeLast(313));
        Assert.Equal(surfaces, t.Views.Shown.TakeLast(313));
        Assert.All(expected.Take(72), id => Assert.True(Rules(t).Get(id) is not null, id));

        // A filter writes the list again: every row's picture let go, the new rows' shown, the samples the same.
        var shown = t.Views.Shown.Count;
        t.Views.Calls.Clear();
        t.Filter("weapon");
        Assert.Equal(313, t.Views.Calls.Count(c => c == "hide"));
        Assert.Equal(expected.Take(23).Concat(expected.Skip(35).Take(37).Where(id => id.StartsWith("weapon-", StringComparison.Ordinal))),
            t.Views.Calls.Where(c => c.StartsWith("still ", StringComparison.Ordinal)).Select(c => c[6..]));
        Assert.Equal(shown - 313 + 48, t.Views.Shown.Count);
        // The new ones first (the last still gone, what was drawn would go too).
        Assert.StartsWith("still ", t.Views.Calls[0]);

        // At another level the forge rows' samples are made at it (kept by level as well as by type). At Level 60 a piece has
        // two rune slots, which the draws of 0.5 leave empty with the old forge rows' fill chance of 0.3.
        t.S.Session.Change(save => save with { Hero = save.Hero with { Level = 60 } });
        t.Views.Calls.Clear();
        t.Filter("weapon");
        Assert.Equal(forge.WeaponIds.Select(type => forge.Encode(forge.Generate(new ForgeWeaponOptions { Type = type, Level = 60, Source = "loot", RuneFillChance = 0.3 }, Half))),
            t.Views.Calls.Where(c => c.StartsWith("still ", StringComparison.Ordinal)).Select(c => c[6..]).Take(23));

        // Closed, it keeps none.
        var pack = t.Views.Shown.Count - 48;
        t.H.Ui.Windows.Close(t.Screen.Layer);
        Assert.Equal(pack, t.Views.Shown.Count);
    }

    [Fact]
    public void TheSearchIsTheOldOnesAsTyped()
    {
        using var t = new Catalogue();
        t.Open();
        t.H.Type("  BOW");
        Assert.Equal(["Forge: Shortbow", "Forge: Longbow", "Forge: Warbow", "Forge: Ballista Bow", "Forge: Crossbow", "Forge: Compound Bow"], t.Titles.Take(6));
        foreach (var _ in "  BOW")
            t.H.Key("Backspace", "Backspace");
        t.H.Type("zz<");
        Assert.Empty(t.Rows);
        Assert.Equal("No available items match \"zz<\".", t.List.TextContent.Trim('…'));
    }
}
