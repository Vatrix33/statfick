using System.Numerics;
using Statventure.Game.Screens.Catalogue;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Settings;

namespace Statventure.Game.Tests;

/// <summary>
/// A state of the catalogue (GM3 step 17's approval set): the slot the inventory was opened for, the filter, the search
/// typed, whether the list is scrolled to its end, and a row's button clicked (its <c>data-forge-type</c>,
/// <c>data-forge-masterwork</c> or <c>data-item-id</c>, the run's randomness seeded).
/// </summary>
sealed record CatalogueScene(string Name, string? Slot = null, string Filter = "all", string Search = "", bool ListEnd = false, string? Click = null);

/// <summary>
/// The catalogue's fixtures (GM3 step 17; Docs/Game/Arms.md, "The screens", the first list of fixtures): the window over
/// the inventory (Dev Mode on, the approval set's pack) over Ser Alrik's sheet in the game's first window (1440 × 960),
/// the themes taking turns: plain at its top and its end, searched, a search that matches nothing, each filter (the
/// weapons' also at their end, the Exotics), the inventory's slots, and after a Forge (the forged piece in the inventory's details and status line behind it). The
/// sheet's seal under the windows is masked (Q50, as every fixture showing the sheet).
/// </summary>
sealed class CatalogueScreenFixtures : IGameScreenFixtures
{
    public const int Width = InventoryScreenFixtures.Width, Height = InventoryScreenFixtures.Height;

    /// <summary>The seed of the run's randomness a scene's click draws from.</summary>
    public const ulong Seed = 1717;

    /// <summary>The states, each in its theme.</summary>
    public static IReadOnlyList<(CatalogueScene Scene, GameTheme Theme)> Scenes { get; } = MakeScenes();

    public IEnumerable<GameScreenFixture> Fixtures => Scenes.Select(s => new GameScreenFixture(
        $"catalogue-{s.Scene.Name}-{s.Theme.ToString().ToLowerInvariant()}", Width, Height, s.Theme, Masks: [SheetScreenFixtures.SealMask],
        Setup: h => Open(h, s.Scene)));

    static List<(CatalogueScene, GameTheme)> MakeScenes()
    {
        var scenes = new List<CatalogueScene>
        {
            new("plain"),
            new("end", ListEnd: true),
            new("searched", Search: "sword"),
            new("no-match", Search: "Moonlit \"reliquary\""),
        };
        foreach (var filter in new[] { "weapon", "armor", "artifact", "consumable", "rune" })
            scenes.Add(new($"filter-{filter}", Filter: filter));
        // The weapons' end: the last masterworks and the Exotics (their wave held).
        scenes.Add(new("filter-weapon-end", Filter: "weapon", ListEnd: true));
        scenes.Add(new("slot-primary-hand", Slot: "primaryHand"));
        scenes.Add(new("slot-off-hand", Slot: "offHand"));
        scenes.Add(new("slot-armor", Slot: "armor"));
        scenes.Add(new("slot-artifact", Slot: "artifact1"));
        scenes.Add(new("forged", Filter: "armor", Click: "[data-forge-masterwork=\"tough-out\"]"));
        var theme = GameTheme.Dark;
        var list = new List<(CatalogueScene, GameTheme)>();
        foreach (var scene in scenes)
        {
            list.Add((scene, theme));
            theme = theme == GameTheme.Dark ? GameTheme.Light : GameTheme.Dark;
        }
        return list;
    }

    /// <summary>The screens, the inventory and the catalogue on <paramref name="h"/>'s document in <paramref name="scene"/>'s state.</summary>
    public static CatalogueScreen Open(GameUiHarness h, CatalogueScene scene)
    {
        h.Settings.DevMode = true;
        var s = new ScreensHarness(h);
        var inventory = new InventoryScreen();
        var catalogue = new CatalogueScreen();
        var parts = s.Parts with { Random = new Random.GameRandom(Seed) };
        inventory.Attach(parts);
        catalogue.Attach(parts);
        h.Frame();
        SheetHeroes.Open(s, "Ser Alrik", InventoryScreenFixtures.Hero(h, empty: false), SheetHeroes.Look("human"));
        h.Ui.Commands.Run(InventoryScreen.OpenCommand, scene.Slot);
        h.Frame();
        h.Click(h.Q("#item-add-button"));
        h.Frame();
        if (scene.Filter != "all")
            h.Click(h.Q($"#item-picker [data-item-picker-filter=\"{scene.Filter}\"]"));
        if (scene.Search.Length > 0)
        {
            h.Q("#item-catalogue-search").Focus();
            h.Type(scene.Search);
        }
        h.Frame();
        // The button's own click (it may be below the list's fold; a pointer's click is the screen tests' own).
        if (scene.Click is { } click)
            h.Q($"#available-items-list {click}").Click();
        h.Document.FocusedElement?.Blur();
        // The pointer rests where no hover look shows; the Exotic's wave held at its start (the old capture's animation: none).
        h.Move(new Vector2(2, 2));
        foreach (var element in h.Document.QuerySelectorAll(".item-rarity-exotic, .rarity-exotic"))
            element.SetAttribute("style", "animation: none");
        h.Frame();
        if (scene.ListEnd)
            h.Q("#available-items-list").ScrollTop = 100000;
        h.Frame();
        return catalogue;
    }
}
