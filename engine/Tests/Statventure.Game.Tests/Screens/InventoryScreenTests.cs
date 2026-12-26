using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Game.Data.Saves;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Sheet;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;
using Statventure.UI.Paint;

namespace Statventure.Game.Tests;

/// <summary>
/// The inventory's window (GM3 step 15; Docs/Game/Arms.md, "How it works", step 15): opened by the rail's Inventory and
/// the <c>open-inventory</c> command (for a slot with its key), logged with what it shows; the filters and the slot; the
/// details following hover and focus; ★/☆; the equip buttons running <c>equip-item</c> (the sheet's, step 16); Dev Mode's "+"
/// asking for the catalogue (step 17's); the window following the session and Dev Mode; the status line (Q91; step 16
/// writes into it); the pictures through <see cref="IItemViews"/>; only the rows in view painted (step 10). The texts are
/// the old functions' (<see cref="InventoryTextsTests"/>).
/// </summary>
public class InventoryScreenTests
{
    /// <summary>What the screen asked of the pictures, in order ("still id", "large id wearer-race", "hide").</summary>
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
            Calls.Add($"large {item.Id} {wearer?.Race ?? "none"}");
            Shown.Add(surface);
        }

        public void Hide(UiElement surface)
        {
            Calls.Add("hide");
            Assert.True(Shown.Remove(surface), "a surface hidden that wasn't shown");
        }
    }

    /// <summary>The screens with the inventory attached (its pictures recorded), the stand-ins for the commands it asks for.</summary>
    sealed class Inventory : IDisposable
    {
        public Inventory(bool gear = true, bool dev = false, float width = InventoryScreenFixtures.Width, float height = InventoryScreenFixtures.Height, float scale = 1)
        {
            S = new ScreensHarness(width, height, scale);
            S.H.Settings.DevMode = dev;
            // The sheet (step 16) registers equip-item for real; the catalogue is step 17's, a stand-in.
            S.H.Commands(S.Ran, InventoryScreen.CatalogueCommand);
            Screen.Views = Views;
            Screen.Attach(S.Parts);
            S.H.Frame();
            if (gear)
                SheetHeroes.Open(S, "Ser Alrik", InventoryScreenFixtures.Hero(S.H, empty: false), SheetHeroes.Look("human"));
        }

        public ScreensHarness S { get; }
        public InventoryScreen Screen { get; } = new();
        public RecordingViews Views { get; } = new();
        public GameUiHarness H => S.H;

        public UiElement List => S.Q("#owned-items-list");
        public List<UiElement> Rows => [.. List.ElementChildren.Where(e => e.HasClass("inventory-entry"))];
        public List<string> RowIds => [.. Rows.Select(r => r.GetAttribute("data-item-id")!)];
        public UiElement Row(string id) => Rows.Single(r => r.GetAttribute("data-item-id") == id);
        public string Details => S.Q("#item-detail-panel").TextContent;
        public UiElement Status => S.Q("#inventory-status");

        public List<string> Open(string? slot = null) => GameTesting.CaptureLog(() =>
        {
            H.Ui.Commands.Run(InventoryScreen.OpenCommand, slot);
            H.Frame();
        });

        public void Filter(string filter) => H.Click(S.Q($"#inventory-modal [data-item-filter=\"{filter}\"]"));

        public string ActiveFilters => string.Join(" ", S.Document.QuerySelectorAll("#inventory-modal [data-item-filter]")
            .Where(b => b.HasClass("is-active") && b.GetAttribute("aria-pressed") == "true").Select(b => b.GetAttribute("data-item-filter")));

        public void Dispose() => S.Dispose();
    }

    static readonly string[] Unique = [.. InventoryItems.Pack.Distinct()];

    /// <summary>The list's row <paramref name="element"/> is in (none: outside the rows).</summary>
    static UiElement? Row(UiElement? element)
    {
        for (var e = element; e is not null; e = e.Parent)
            if (e.HasClass("inventory-entry"))
                return e;
        return null;
    }

    [Fact]
    public void TheRailsInventoryOpensTheWindowLoggedWithWhatItShows()
    {
        using var t = new Inventory(gear: false);
        // No character: nothing to open.
        Assert.False(t.H.Ui.Commands.IsEnabled(InventoryScreen.OpenCommand));
        SheetHeroes.Open(t.S, "Ser Alrik", InventoryScreenFixtures.Hero(t.H, empty: false), SheetHeroes.Look("human"));
        Assert.True(t.H.Ui.Commands.IsEnabled(InventoryScreen.OpenCommand));
        Assert.False(t.Screen.IsOpen);
        var log = GameTesting.CaptureLog(() => t.H.Click(t.S.Q("#inventory-open-button")));
        Assert.True(t.Screen.IsOpen);
        Assert.False(t.S.Q("#inventory-modal").Hidden);
        // (Other tests log beside this one: the line is looked for.)
        Assert.Contains("Info [Inventory] the inventory opened: 16 items, 14 rows (filter all)", log);
        Assert.Equal("16", t.S.Q("#inventory-count").TextContent);
        // Pack order, one row an item with its copies.
        Assert.Equal(Unique, t.RowIds);
        Assert.Equal("×3", t.Row(InventoryItems.Rune).Descendants().Single(e => e.HasClass("item-quantity")).TextContent);
        // The focus on the window's × (GameWindows), the details' first words.
        Assert.True(t.S.Document.FocusedElement?.HasClass("modal-close"));
        Assert.Equal("all", t.ActiveFilters);
        Assert.Equal("◫Select an item to reveal its details.", t.Details);
        // The sheet's rail asks for the command by its name.
        Assert.Equal(InventoryScreen.OpenCommand, SheetScreen.InventoryCommand);
    }

    /// <summary>
    /// A pack with consumables and ingredients (GM6 step A2): each under its filter with its name and details, none of them
    /// "unavailable" as before the data had them; no button but ★/☆ where nothing can be drunk (Use: <see cref="PackPotionTests"/>).
    /// </summary>
    [Fact]
    public void TheConsumablesAndIngredientsAreUnderTheirFilters()
    {
        using var t = new Inventory();
        t.S.Session.Change(save => save with
        {
            Hero = save.Hero with { Gear = save.Hero.GearOrEmpty with { Items = [.. save.Hero.GearOrEmpty.Items, "consumable-antidote", "ingredient-meadowmint", "consumable-antidote", "consumable-spring-trap"] } },
        });
        t.Open();
        t.Filter("consumable");
        Assert.Equal(["consumable-antidote", "consumable-spring-trap"], t.RowIds);
        Assert.Equal("×2", t.Row("consumable-antidote").Descendants().Single(e => e.HasClass("item-quantity")).TextContent);
        Assert.Contains("Antidote", t.Row("consumable-antidote").TextContent);
        Assert.Contains("still consumable-antidote", t.Views.Calls);
        Assert.Equal(["item-favorite-button"], t.Row("consumable-antidote").Descendants().Where(e => e.Tag == "button" && !e.HasClass("item-select-button")).Select(e => e.GetAttribute("class")));
        t.H.Click(t.Row("consumable-spring-trap").Descendants().First(e => e.HasClass("item-select-button")));
        Assert.StartsWith("TRAPSpring TrapCommonTrap", t.Details);
        Assert.Contains("Trap · 1 AP in battle", t.Details);
        t.Filter("ingredient");
        Assert.Equal(["ingredient-meadowmint"], t.RowIds);
        Assert.Equal("CommonIngredient", t.Row("ingredient-meadowmint").Descendants().Single(e => e.HasClass("item-entry-meta")).TextContent);
        t.H.Click(t.Row("ingredient-meadowmint").Descendants().First(e => e.HasClass("item-select-button")));
        Assert.Contains("Dropped by 5 kinds of enemy.", t.Details);
        Assert.DoesNotContain(InventoryMarkup.UnavailableText, t.Details);
    }

    [Fact]
    public void TheFiltersShowTheirCategoryAndASlotTakesTheFilterBackToAll()
    {
        using var t = new Inventory();
        t.Open();
        t.Filter("weapon");
        Assert.Equal("weapon", t.ActiveFilters);
        Assert.Equal([InventoryItems.Weapon, InventoryItems.Caster, InventoryItems.Masterwork, InventoryItems.Fixed, InventoryItems.Exotic, InventoryItems.Matching, InventoryItems.LongName], t.RowIds);
        t.Filter("consumable");
        Assert.Empty(t.Rows);
        Assert.Contains("No consumable items owned.", t.List.TextContent);
        // Closed and opened again without a slot, the filter stays (the old openInventory).
        t.H.Click(t.S.Q("#inventory-modal .modal-close"));
        Assert.False(t.Screen.IsOpen);
        Assert.Contains("Info [Inventory] the inventory opened: 16 items, empty (filter consumable): No consumable items owned.", t.Open());
        Assert.Equal("consumable", t.ActiveFilters);
        // For a slot: the filter back to All, only what goes in the slot. Opened so while open (step 16's slots ask), the
        // focus back on its ×.
        t.S.Q("#inventory-modal").Descendants().First(e => e.GetAttribute("data-item-filter") == "all").Focus();
        var log = t.Open("armor");
        Assert.True(t.S.Document.FocusedElement?.HasClass("modal-close"));
        Assert.Contains("Info [Inventory] the inventory opened for the Armor slot: 16 items, 1 rows (filter all)", log);
        Assert.Equal(("all", EquipmentSlot.Armor), (t.ActiveFilters, t.Screen.Slot));
        Assert.Equal([InventoryItems.Armour], t.RowIds);
        // Each row only the slot's button.
        Assert.Equal(["armor"], t.Row(InventoryItems.Armour).Descendants().Where(e => e.HasClass("item-equip-button")).Select(b => b.GetAttribute("data-equip-slot")));
        t.Filter("rune");
        Assert.Equal("◫No items owned for the armor slot.", t.List.TextContent);
        t.Open("artifact2");
        Assert.Equal([InventoryItems.Artifact, InventoryItems.MasterworkArtifact], t.RowIds);
        // Opened without one, the slot is forgotten.
        t.Open();
        Assert.Null(t.Screen.Slot);
        Assert.Equal(Unique, t.RowIds);
    }

    [Fact]
    public void HoverAndFocusShowTheDetailsWithTheirPicture()
    {
        using var t = new Inventory();
        t.Open();
        Assert.Equal(Unique.Select(id => $"still {id}"), t.Views.Calls);
        t.Views.Calls.Clear();
        // The pointer over a row.
        t.H.Move(t.H.Middle(t.Row(InventoryItems.Caster)));
        var caster = ItemRules.Load(t.S.Document.Files!).GetOrUnavailable(InventoryItems.Caster);
        Assert.Contains(caster.Name, t.Details);
        Assert.Equal([$"large {InventoryItems.Caster} human"], t.Views.Calls);
        // The keyboard's focus on another row's button: that row's details, the last picture let go first.
        t.Row(InventoryItems.KeyItem).Descendants().Single(e => e.HasClass("item-select-button")).Focus();
        t.H.Frame();
        Assert.Contains("Blood Crystal", t.Details);
        Assert.Equal([$"large {InventoryItems.Caster} human", "hide", $"large {InventoryItems.KeyItem} human"], t.Views.Calls);
        Assert.NotNull(t.S.Document.QuerySelector("#item-detail-panel .key-item-art > surface.item-art-view.is-goods"));
        // An item nothing loads: Q11's words, no picture.
        t.Row(InventoryItems.Unavailable).Descendants().Single(e => e.HasClass("item-select-button")).Focus();
        t.H.Frame();
        Assert.Contains(InventoryMarkup.UnavailableText, t.Details);
        Assert.Equal("hide", t.Views.Calls[^1]);
        Assert.Null(t.S.Document.QuerySelector("#item-detail-panel surface"));
        // The list written again: its stills shown and then the old ones let go (the last still gone, what was drawn would go too).
        t.Views.Calls.Clear();
        t.Filter("rune");
        Assert.Equal([$"still {InventoryItems.Rune}", .. Enumerable.Repeat("hide", Unique.Length)], t.Views.Calls);
        Assert.Single(t.Views.Shown);
    }

    [Fact]
    public void ClosedItLetsItsPicturesGoAndOpenedAgainShowsThem()
    {
        using var t = new Inventory();
        t.Open();
        t.H.Ui.Commands.Run(InventoryScreen.DetailsCommand, InventoryItems.Caster);
        t.Views.Calls.Clear();
        t.H.Ui.Windows.Close(t.Screen.Layer);
        Assert.Equal(Enumerable.Repeat("hide", Unique.Length + 1), t.Views.Calls);
        Assert.Empty(t.Views.Shown);
        // The details still stand there, with their picture again.
        t.Views.Calls.Clear();
        t.Open();
        Assert.Equal([.. Unique.Select(id => $"still {id}"), $"large {InventoryItems.Caster} human"], t.Views.Calls);
        // Opened for a slot while it is open: the details keep theirs.
        t.Views.Calls.Clear();
        t.Open("artifact2");
        Assert.DoesNotContain(t.Views.Calls, call => call.StartsWith("large", StringComparison.Ordinal));
        Assert.Equal(3, t.Views.Shown.Count);
        // Another character: nobody's details, and no picture.
        t.H.Ui.Windows.Close(t.Screen.Layer);
        SheetHeroes.Open(t.S, "Dame Isa", InventoryScreenFixtures.Hero(t.H, empty: false), SheetHeroes.Look("human"));
        t.Views.Calls.Clear();
        t.Open();
        Assert.Equal(Unique.Select(id => $"still {id}"), t.Views.Calls);
    }

    [Fact]
    public void TheStarProtectsEveryCopyAndSaysSo()
    {
        using var t = new Inventory();
        t.Open();
        var star = t.Row(InventoryItems.Caster).Descendants().Single(e => e.HasClass("item-favorite-button"));
        Assert.Equal(("☆", "false"), (star.TextContent, star.GetAttribute("aria-pressed")));
        var log = GameTesting.CaptureLog(() => t.H.Click(star));
        var name = ItemRules.Load(t.S.Document.Files!).GetOrUnavailable(InventoryItems.Caster).Name;
        var message = $"{name} favorited. All copies are protected from Sell all non-favorites.";
        Assert.Contains($"Info [Inventory] {message}", log);
        Assert.Equal((message, "spellbook-status is-success"), (t.Status.TextContent, t.Status.GetAttribute("class")));
        // Saved with the character; the new row's ★ has the focus.
        Assert.Equal([InventoryItems.Masterwork, InventoryItems.Rune, InventoryItems.Caster], t.S.Session.Current!.Hero.GearOrEmpty.Favourites);
        Assert.Equal([InventoryItems.Masterwork, InventoryItems.Rune, InventoryItems.Caster], t.H.Storage.Saves.Load<SaveGame>(t.S.Session.CurrentSlot!).Value.Hero.GearOrEmpty.Favourites);
        var again = t.Row(InventoryItems.Caster).Descendants().Single(e => e.HasClass("item-favorite-button"));
        Assert.Same(again, t.S.Document.FocusedElement);
        Assert.Equal(("★", "true"), (again.TextContent, again.GetAttribute("aria-pressed")));
        t.H.Click(again);
        Assert.Equal($"{name} removed from favorites.", t.Status.TextContent);
        Assert.Equal([InventoryItems.Masterwork, InventoryItems.Rune], t.S.Session.Current!.Hero.GearOrEmpty.Favourites);
    }

    /// <summary>The star sounds <c>ui-toggle</c> (GM3 step 17), either way; an equip button the equip's sound (the sheet's, step 17's), over the press.</summary>
    [Fact]
    public void TheStarTogglesAndAnEquipSoundsItsCategory()
    {
        using var t = new Inventory();
        t.Open();
        t.H.Sounds.Clear();
        t.H.Click(t.Row(InventoryItems.Caster).Descendants().Single(e => e.HasClass("item-favorite-button")));
        t.H.Frame();
        t.H.Click(t.Row(InventoryItems.Caster).Descendants().Single(e => e.HasClass("item-favorite-button")));
        t.H.Frame();
        Assert.Equal([SoundNames.Toggle, SoundNames.Toggle], t.H.Sounds);
        t.H.Sounds.Clear();
        t.H.Click(t.Row(InventoryItems.Weapon).Descendants().First(e => e.HasClass("item-equip-button")));
        t.H.Frame();
        Assert.Equal([SoundNames.WeaponEquipped], t.H.Sounds);
    }

    [Fact]
    public void TheEquipButtonsAskForTheSlotAndTheItem()
    {
        using var t = new Inventory();
        t.Open();
        var buttons = t.Row(InventoryItems.Weapon).Descendants().Where(e => e.HasClass("item-equip-button")).ToList();
        Assert.Equal([("primaryHand", false), ("offHand", true)], buttons.Select(b => (b.GetAttribute("data-equip-slot")!, b.IsDisabled)));
        var name = t.Row(InventoryItems.Weapon).Descendants().First(e => e.HasClass("spell-entry-name")).ElementChildren.First().TextContent;
        // The disabled one first: the equip writes the list again (the save changed), its buttons with it.
        t.H.Click(buttons[1]);
        t.H.Click(buttons[0]);
        // The sheet's equip-item (step 16) ran once, for the primary hand: the weapon there, its message on the line.
        Assert.Equal(InventoryItems.Weapon, t.S.Session.Current!.Hero.GearOrEmpty.Equipment[EquipmentSlot.PrimaryHand]);
        Assert.Equal(($"{name} equipped in Primary hand", "spellbook-status is-success"), (t.Status.TextContent, t.Status.GetAttribute("class")));
        Assert.Empty(t.S.Ran);
        Assert.True(t.Screen.IsOpen);
    }

    [Fact]
    public void DevModeShowsThePlusWhichAsksForTheCatalogue()
    {
        using var t = new Inventory(gear: false);
        SheetHeroes.Open(t.S, "Ser Alrik", InventoryScreenFixtures.Hero(t.H, empty: true), SheetHeroes.Look("human"));
        t.Open();
        var add = t.S.Q("#item-add-button");
        Assert.True(add.Hidden);
        Assert.Contains("Visit a Blacksmith or General Store", t.List.TextContent);
        t.H.Settings.DevMode = true;
        t.H.Frame();
        Assert.False(add.Hidden);
        Assert.Equal("No items owned yet.Use + to add one from the catalogue.", t.List.Descendants().Single(e => e.Tag == "p").TextContent);
        t.H.Click(add);
        // Opened for a slot, the catalogue is asked for it.
        t.Open("offHand");
        t.H.Click(add);
        Assert.Equal([InventoryScreen.CatalogueCommand, $"{InventoryScreen.CatalogueCommand} offHand"], t.S.Ran);
        t.H.Settings.DevMode = false;
        t.H.Frame();
        Assert.True(add.Hidden);
    }

    [Fact]
    public void TheWindowFollowsTheSession()
    {
        using var t = new Inventory();
        t.Open();
        t.H.Move(t.H.Middle(t.Row(InventoryItems.Weapon)));
        t.Screen.SetStatus("Equipped.", "success");
        // A change saved (here a copy more): the list written again.
        t.S.Session.Change(save => save with { Hero = save.Hero with { Gear = save.Hero.GearOrEmpty with { Items = [.. save.Hero.GearOrEmpty.Items, InventoryItems.Shield] } } });
        Assert.Equal("17", t.S.Q("#inventory-count").TextContent);
        Assert.Equal("×2", t.Row(InventoryItems.Shield).Descendants().Single(e => e.HasClass("item-quantity")).TextContent);
        // Another character opened: the window closed with the last one's; opened again, the new one's list, the details'
        // first words, the status line empty.
        SheetHeroes.OpenNew(t.S);
        Assert.False(t.Screen.IsOpen);
        t.Open();
        Assert.Equal("0", t.S.Q("#inventory-count").TextContent);
        Assert.Equal("◫Select an item to reveal its details.", t.Details);
        Assert.Equal(("", "spellbook-status"), (t.Status.TextContent, t.Status.GetAttribute("class")));
        // The character closed: the window with it.
        t.S.Session.Leave();
        t.H.Frame();
        Assert.False(t.Screen.IsOpen);
    }

    [Fact]
    public void TheCloseButtonsAndEscapeCloseTheWindow()
    {
        using var t = new Inventory();
        foreach (var close in new Action[]
        {
            () => t.H.Click(t.S.Q("#inventory-modal .modal-close")),
            () => t.H.Click(new Vector2(4, 4)),
            () => t.H.Key("Escape", "Escape"),
        })
        {
            t.Open();
            Assert.True(t.Screen.IsOpen);
            close();
            Assert.False(t.Screen.IsOpen);
            Assert.Null(t.S.Find("#inventory-modal"));
        }
    }

    [Fact]
    public void TheStatusLineIsEmptyAtFirstAndTakesAMessageWithItsState()
    {
        // Q91 (the user, 2026-12-12): empty until something is said. Step 16's equip writes into it (InventoryMarkup.SetStatus).
        using var t = new Inventory();
        t.Open();
        var status = t.Status;
        Assert.Equal(("", "spellbook-status", "polite"), (status.TextContent, status.GetAttribute("class"), status.GetAttribute("aria-live")));
        t.Screen.SetStatus("Cannot equip that.", "error");
        Assert.Equal(("Cannot equip that.", "spellbook-status is-error"), (status.TextContent, status.GetAttribute("class")));
        t.Screen.SetStatus("");
        Assert.Equal(("", "spellbook-status"), (status.TextContent, status.GetAttribute("class")));
    }

    [Fact]
    public void NoItemViewsDrawNothing()
    {
        using var t = new Inventory();
        t.Screen.Views = NoItemViews.Instance;
        t.Open();
        var surface = t.Row(InventoryItems.Weapon).ElementChildren.First();
        Assert.Equal(("surface", "item-row-view", "true"), (surface.Tag, surface.ClassName, surface.GetAttribute("aria-hidden")));
        NoItemViews.Instance.ShowStill(surface, ItemRules.Unavailable(InventoryItems.Weapon));
        NoItemViews.Instance.ShowLarge(surface, ItemRules.Unavailable(InventoryItems.Weapon), null);
        NoItemViews.Instance.Hide(surface);
        Assert.Empty(surface.Children);
    }

    /// <summary>
    /// In every window, with any UI scale, an item's name has room for its words beside the picture (its buttons go under it where it has
    /// none), the list shows a row's words, and the window or its box scrolls to what is below (GM6-142).
    /// </summary>
    [Theory]
    [InlineData(820, 600, 0, false)]
    [InlineData(820, 600, 1, false)]
    [InlineData(1000, 640, 0, false)]
    [InlineData(1000, 640, 2, true)]
    [InlineData(937, 600, 2, true)] // 650.7 px wide in the page
    [InlineData(1280, 720, 3, true)]
    [InlineData(820, 600, 3, true)]
    [InlineData(1120, 700, 0, false)]
    [InlineData(1121, 700, 0, false)]
    public void TheNamesHaveRoomInASmallWindow(int width, int height, double zoom, bool scrolls)
    {
        using var t = new Inventory(width: width, height: height);
        t.H.Settings.ZoomLevel = zoom;
        t.Open();
        Assert.True(t.List.ClientHeight >= 100, $"the list is {t.List.ClientHeight} px high");
        foreach (var row in t.Rows)
        {
            UiElement Part(string name) => row.Descendants().First(one => one.HasClass(name));
            var (picture, words, name, buttons) = (Part("item-row-view").GetBoundingClientRect(), Part("item-select-button").GetBoundingClientRect(), Part("spell-entry-name").ElementChildren.First(), Part("item-equip-actions").GetBoundingClientRect());
            Assert.True(name.OffsetWidth >= Math.Min(90, name.TextContent.Length * 6), $"{name.TextContent}: {name.OffsetWidth} px");
            Assert.True(words.X >= picture.Right && (buttons.X >= words.Right || buttons.Y >= words.Bottom) && buttons.Right <= row.GetBoundingClientRect().Right, $"{name.TextContent}: {picture} {words} {buttons}");
            Assert.True(words.Width >= Math.Min(165, row.OffsetWidth - 90), $"{name.TextContent}: its words have {words.Width} px");
            Assert.True(picture.Y > row.GetBoundingClientRect().Y + 6, $"{name.TextContent}: {picture}");
        }
        // The buttons stay beside a name that has room beside them, however long the words below it are.
        if (width == 1120)
            Assert.Equal((true, false), (Beside(InventoryItems.Caster), Beside(InventoryItems.LongName)));
        bool Beside(string id) => t.Row(id).Descendants().First(one => one.HasClass("item-equip-actions")).GetBoundingClientRect().Y < t.Row(id).Descendants().First(one => one.HasClass("item-select-button")).GetBoundingClientRect().Bottom;
        var box = t.List.Ancestors().FirstOrDefault(one => one.Style!.OverflowY is UI.Style.Overflow.Auto && one.ScrollHeight > one.ClientHeight);
        Assert.Equal(scrolls, box is not null);
        // The status line isn't covered, wherever it is.
        Assert.True(t.List.GetBoundingClientRect().Bottom <= t.Status.GetBoundingClientRect().Y);
        Assert.True(t.Status.GetBoundingClientRect().Bottom <= t.S.Q("#inventory-modal .owned-items-panel").GetBoundingClientRect().Bottom + 1);
    }

    /// <summary>
    /// Step 10's rule on the inventory's list (GM3 step 15, "Finished": rows in view only): a pack of 2,021 items, scrolled
    /// to its top, middle and end at 1 and 1.65: every row in the list's view is painted and no row past the view grown by
    /// Chromium's 4000 px (the cull rect, step 10); without the growth only the rows in view.
    /// </summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(1.65f)]
    public void OnlyTheRowsInViewArePainted(float scale)
    {
        using var t = new Inventory(gear: false, scale: scale);
        var items = Enumerable.Range(0, 2021).Select(i => i % 101 == 0 ? Unique[i / 101 % Unique.Length] : $"artifact-not-loaded-{i:D4}").ToList();
        var hero = InventoryScreenFixtures.Hero(t.H, empty: true) with { Gear = new ActorGear { Items = items } };
        SheetHeroes.Open(t.S, "Ser Alrik", hero, SheetHeroes.Look("human"));
        t.Open();
        var rows = t.Rows;
        Assert.Equal(items.Distinct().Count(), rows.Count);
        var list = t.List;
        foreach (var to in new[] { 0f, 0.5f, 1f })
        {
            list.ScrollTop = to * 1e6f;
            t.H.Frame();
            if (to == 0.5f)
                list.ScrollTop = list.ScrollTop / 2;
            t.H.Frame();
            var view = list.GetBoundingClientRect();
            var boxes = rows.Select(r => r.GetBoundingClientRect()).ToList();
            foreach (var expands in new[] { true, false })
            {
                using var painter = new UiPainter(t.S.Document) { ExpandsCullRects = expands };
                painter.RecordHitRegions();
                var index = rows.Select((r, i) => (r, i)).ToDictionary(p => p.r, p => p.i);
                var painted = painter.HitRegions.Select(r => Row(r.Box.Element)).OfType<UiElement>().Select(r => index[r]).Distinct().Order().ToList();
                var grow = expands ? 4000 : 0;
                // (At 1.65 edges fall within device pixels: a row touching an edge's pixel may be in.)
                var slack = scale == 1 ? 0 : 1;
                var inView = Enumerable.Range(0, rows.Count).Where(i => boxes[i].Y < view.Bottom - slack && boxes[i].Bottom > view.Y + slack).ToList();
                var possible = Enumerable.Range(0, rows.Count).Where(i => boxes[i].Y < view.Bottom + grow + slack && boxes[i].Bottom > view.Y - grow - slack).ToList();
                Assert.True(inView.Count >= 4 && inView.All(painted.Contains) && painted.All(possible.Contains),
                    $"at {scale}, scrolled {list.ScrollTop}, {(expands ? "expanded" : "not expanded")}: painted {painted.Count} ({painted.FirstOrDefault()}–{painted.LastOrDefault()}), in view {inView.Count} ({inView[0]}–{inView[^1]})");
                Assert.True(painted.Count < (expands ? 150 : 15), $"{painted.Count} rows painted");
            }
        }
    }
}
