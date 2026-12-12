using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Settings;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The approval set's items (GM3 step 15): forged by the old forge itself with a seeded random (the step's scratch
/// <c>gen/items.cjs</c>), so the old game and the port show the same pieces; the rest the catalogue's.
/// </summary>
static class InventoryItems
{
    /// <summary>A rare longsword with two rune slots, one filled.</summary>
    public const string Weapon = "weapon-forged-longsword-30-hflum-rtiro-rtpin-s2emp";

    /// <summary>An epic staff.</summary>
    public const string Caster = "weapon-forged-staff-30-cttop1-ctegw-imcyn";

    /// <summary>A full plate with a rune.</summary>
    public const string Armour = "armor-forged-full-plate-30-dwbla-dwboi-hmsca-s1day";

    /// <summary>An uncommon buckler.</summary>
    public const string Shield = "armor-forged-buckler-30-rtbir-hmiro-ctboi-s0";

    /// <summary>Bloody Mary (a shop offer: "5 × Blood Crystal").</summary>
    public const string Masterwork = "weapon-masterwork-bloody-mary-30-bbmyt-bbmyt-dwlif-s0";

    /// <summary>Tidepiercer (fixed runes).</summary>
    public const string Fixed = "weapon-masterwork-tidepiercer-30-dwmyt-bbmyt-dwlif-s0";

    /// <summary>The Exotic Winged Hussar at Level 120 ("Level 120 required" while Limitless is off).</summary>
    public const string Exotic = "weapon-masterwork-winged-hussar-120-rtexi-bbque-hfman-s3";

    /// <summary>A longbow of one maker's parts (the matching bonus).</summary>
    public const string Matching = "weapon-forged-longbow-30-rtrei-rtste-rtwoo-s1";

    /// <summary>The longest name of three thousand forged pieces.</summary>
    public const string LongName = "weapon-forged-ballistabow-60-elgma-rtmoo-rtwoo-s2bey";

    public const string Artifact = "artifact-titans-band-artifact";
    public const string MasterworkArtifact = "artifact-titanfall-artifact-lv40";
    public const string KeyItem = "key-item-blood-crystal";
    public const string Rune = "rune-muscle";

    /// <summary>An id nothing loaded knows (Q11).</summary>
    public const string Unavailable = "artifact-moonlit-reliquary-v2";

    /// <summary>The pack: every family, three copies of the rune.</summary>
    public static readonly IReadOnlyList<string> Pack =
        [Weapon, Caster, Armour, Shield, Masterwork, Fixed, Exotic, Matching, LongName, Artifact, MasterworkArtifact, KeyItem, Rune, Rune, Rune, Unavailable];

    /// <summary>What is worn: the longsword, the plate and the band.</summary>
    public static readonly ActorEquipment Worn = new() { PrimaryHand = Weapon, Armor = Armour, Artifact1 = Artifact };

    /// <summary>The favourites: Bloody Mary and the rune.</summary>
    public static readonly IReadOnlyList<string> Favourites = [Masterwork, Rune];

    public static ActorGear Gear => new() { Items = Pack, Equipment = Worn, Favourites = Favourites };
}

/// <summary>
/// A state of the inventory (GM3 step 15's approval set): Dev Mode, the pack (none: empty), the filter, the slot it was
/// opened for, the item whose details show, and whether the list or the details are scrolled to their end.
/// </summary>
sealed record InventoryScene(string Name, bool Dev = false, bool Empty = false, string Filter = "all", string? Slot = null, string? Details = null,
    bool ListEnd = false, bool DetailsEnd = false);

/// <summary>
/// The inventory's fixtures (GM3 step 15; Docs/Game/Arms.md, "The screens", the first list of fixtures): the window over Ser
/// Alrik's sheet (the played human) in the game's first window (1440 × 960), the themes taking turns: the empty states (Dev
/// Mode off and on), each family's details at their top (the list's top beside them), the forged pieces' details at their
/// end, each filter, two slots, the list at its end. The pictures' surfaces are masked (GM2-P12), the sheet's seal under
/// the window (Q50, as every fixture showing the sheet) and, until step 24, the empty rune slot (<see cref="EmptyRuneSlotMask"/>).
/// </summary>
sealed class InventoryScreenFixtures : IGameScreenFixtures
{
    public const int Width = 1440, Height = 960;

    /// <summary>
    /// The empty rune slot's box (<c>.forged-rune.is-empty</c>: dashed, at opacity .78), masked in every inventory fixture
    /// until step 24 (the user's Q106, 2026-12-12), which must remove this mask and pass without it. Three engine gaps
    /// meet there (Q93, Q105): its icon's <c>stroke-dasharray</c>; its text, which Chromium draws grayscale in the .78
    /// group where the engine draws it LCD; its 1 px sides, which the engine dashes with the 4 px side's pattern where
    /// Chromium dashes each side by its own width (Docs/Game/Arms.md, "How it works", step 15).
    /// </summary>
    public const string EmptyRuneSlotMask = ".forged-rune.is-empty";

    /// <summary>The states, each in its theme.</summary>
    public static IReadOnlyList<(InventoryScene Scene, GameTheme Theme)> Scenes { get; } = MakeScenes();

    public IEnumerable<GameScreenFixture> Fixtures => Scenes.Select(s => new GameScreenFixture(
        $"inventory-{s.Scene.Name}-{s.Theme.ToString().ToLowerInvariant()}", Width, Height, s.Theme, Masks: [SheetScreenFixtures.SealMask, EmptyRuneSlotMask],
        Setup: h => Open(h, s.Scene)));

    static List<(InventoryScene, GameTheme)> MakeScenes()
    {
        var list = new List<(InventoryScene, GameTheme)>
        {
            (new("empty", Empty: true), GameTheme.Dark),
            (new("empty-dev", Dev: true, Empty: true), GameTheme.Light),
        };
        var theme = GameTheme.Light;
        GameTheme Next() => theme = theme == GameTheme.Dark ? GameTheme.Light : GameTheme.Dark;
        foreach (var (family, id) in new[]
        {
            ("weapon", InventoryItems.Weapon), ("caster", InventoryItems.Caster), ("armour", InventoryItems.Armour), ("shield", InventoryItems.Shield),
            ("masterwork", InventoryItems.Masterwork), ("fixed", InventoryItems.Fixed), ("exotic", InventoryItems.Exotic), ("matching", InventoryItems.Matching),
            ("long-name", InventoryItems.LongName), ("artifact", InventoryItems.Artifact), ("masterwork-artifact", InventoryItems.MasterworkArtifact),
            ("key-item", InventoryItems.KeyItem), ("rune", InventoryItems.Rune), ("unavailable", InventoryItems.Unavailable),
        })
        {
            // The rune's in Dev Mode (the "+" in the list's heading); the long name's end with the list's end.
            list.Add((new($"{family}", Details: id, Dev: family == "rune"), Next()));
            if (id.StartsWith("weapon-", StringComparison.Ordinal) || id.StartsWith("armor-", StringComparison.Ordinal))
                list.Add((new($"{family}-end", Details: id, DetailsEnd: true, ListEnd: family == "long-name"), theme == GameTheme.Dark ? GameTheme.Light : GameTheme.Dark));
        }
        foreach (var filter in new[] { "weapon", "armor", "artifact", "consumable", "ingredient", "rune" })
            list.Add((new($"filter-{filter}", Filter: filter), Next()));
        list.Add((new("slot-primary-hand", Slot: "primaryHand"), Next()));
        list.Add((new("slot-artifact", Slot: "artifact2", Details: InventoryItems.MasterworkArtifact), Next()));
        return list;
    }

    /// <summary>Ser Alrik with the approval set's gear (or none), his sheet open.</summary>
    public static ActorSheet Hero(GameUiHarness h, bool empty)
    {
        var hero = SheetHeroes.Played(SheetHeroes.Context(h), "human");
        return empty ? hero : hero with { Gear = InventoryItems.Gear };
    }

    /// <summary>The screens and the inventory on <paramref name="h"/>'s document in <paramref name="scene"/>'s state.</summary>
    public static InventoryScreen Open(GameUiHarness h, InventoryScene scene)
    {
        h.Settings.DevMode = scene.Dev;
        var s = new ScreensHarness(h);
        var inventory = new InventoryScreen();
        inventory.Attach(s.Parts);
        h.Frame();
        SheetHeroes.Open(s, "Ser Alrik", Hero(h, scene.Empty), SheetHeroes.Look("human"));
        h.Ui.Commands.Run(InventoryScreen.OpenCommand, scene.Slot);
        h.Frame();
        if (scene.Filter != "all")
            h.Click(h.Q($"#inventory-modal [data-item-filter=\"{scene.Filter}\"]"));
        if (scene.Details is { } id)
            inventory.ShowDetails(ItemRules.Load(h.Document.Files!).GetOrUnavailable(id));
        h.Document.FocusedElement?.Blur();
        // The pointer rests where no hover look shows; the Exotic's wave held at its start (the old capture's animation: none).
        h.Move(new Vector2(2, 2));
        foreach (var element in h.Document.QuerySelectorAll(".item-rarity-exotic, .rarity-exotic"))
            element.SetAttribute("style", "animation: none");
        h.Frame();
        if (scene.ListEnd)
            h.Q("#owned-items-list").ScrollTop = 100000;
        if (scene.DetailsEnd)
            h.Q("#item-detail-panel").ScrollTop = 100000;
        h.Frame();
        return inventory;
    }
}
