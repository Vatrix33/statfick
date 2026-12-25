using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Data.Things;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Catalogue;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Shops;
using Statventure.UI;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The pictures of consumables, ingredients and the carriage in the game's windows (GM6 steps C4 to C6; GM6-80): which surface shows
/// what, from whose data, and what shows nothing. How they look is <see cref="ThingGoldenTests"/>'.
/// </summary>
[Collection("GPU")]
public class LiveItemViewsTests(GpuFixture gpu)
{
    static string Flask(string name) => "consumable-" + name;
    static string Herb(string name) => "ingredient-" + name;

    /// <summary>What each surface under an element shows: "still consumable-x", "live consumable-x", or "-" for a bare ground.</summary>
    static List<string> Shown(ScreenPictures pictures, UiElement within) => [.. within.Descendants().Where(e => e.Tag == "surface" && !e.HasClass("cauldron-pot")).Select(surface =>
        pictures.Items.StillIn(surface) is { } still ? "still " + still.Key : pictures.Items.LiveIn(surface) is { } live ? "live " + live.Key : "-")];

    /// <summary>Every row, the details, the boxes and the ingredients beside the cauldron show their item; one the pictures can't show yet, its ground.</summary>
    [Fact]
    public void TheShopsWindowsShowTheirWares()
    {
        using var data = new LiveViewData(shipped: true);
        string[] pack = [Flask("viper-flask"), Herb("meadowmint"), Herb("meadowmint"), Herb("redcap-berry")];
        using var shop = new LiveShop(gpu.Device, data.Data, hero: ShopWindow.Hero([.. pack, ShopWindow.Dagger], purse: (0, 0, 60)));
        var w = shop.W;
        List<string> Seen(string id) => Shown(shop.Pictures, w.Q(id));
        w.Towns.Carriage = new ShopWindow.Horse();
        w.Stock(ShopKind.General, (Flask("spring-trap"), 3), (Flask("camping-supplies"), 4));
        w.Stock(ShopKind.Blacksmith, (ShopWindow.Dagger, 1));
        w.Stock(new ApothecaryStock
        {
            Potions = [new ShopEntry { Item = Flask("storm-ward"), Quantity = 2 }], Ingredients = [new ShopEntry { Item = Herb("imp-horn"), Quantity = 1 }],
            Recipes = [Flask("potion-of-greater-health")],
        });
        w.Open("general");
        Assert.Equal(["still horse-carriage", "still " + Flask("spring-trap"), "still " + Flask("camping-supplies")], Seen("#shop-stock-list"));
        Assert.Equal(["live " + Flask("spring-trap")], Seen("#shop-detail"));
        w.H.Move(w.H.Middle(w.Rows[0]));
        w.H.Frame();
        Assert.Equal(["live horse-carriage"], Seen("#shop-detail"));
        // What GM3's step 20 brings keeps its ground until then.
        w.Open("blacksmith");
        Assert.Equal(["-"], Seen("#shop-stock-list"));
        Assert.Equal(["-"], Seen("#shop-detail"));

        w.OpenApothecary();
        Assert.Contains("still " + Flask("storm-ward"), Seen("#apothecary-stock-list"));
        Assert.DoesNotContain("-", Seen("#apothecary-stock-list"));
        Assert.StartsWith("live " + Flask(""), Assert.Single(Seen("#apothecary-detail")));
        w.Click("#apothecary-ingredients-mode");
        Assert.Equal(["still " + Herb("imp-horn")], Seen("#apothecary-stock-list"));
        w.Click("#apothecary-recipes-mode");
        Assert.Contains("still " + Flask("potion-of-greater-health"), Seen("#apothecary-stock-list"));
        w.Click("#apothecary-brewing-mode");
        w.Press($"[data-cauldron-add=\"{Herb("meadowmint")}\"]");
        Assert.Equal(["still " + Herb("meadowmint"), "still " + Herb("meadowmint"), "still " + Herb("redcap-berry")], Seen("#apothecary-cauldron"));
        w.Click("#apothecary-sell-mode");
        Assert.Equal(["still " + Flask("viper-flask"), "still " + Herb("meadowmint"), "still " + Herb("redcap-berry")], Seen("#apothecary-stock-list").Order(StringComparer.Ordinal));
        // Closed, no picture stays.
        w.H.Key("Escape", "Escape");
        shop.Play(0.1);
        Assert.Equal((0, 0, 0), (shop.Pictures.Items.Stills.Count, shop.Pictures.Items.Live.Count, shop.Pictures.Items.Pictures.Shelf.Rented));
    }

    /// <summary>The inventory's and its catalogue's rows, and the details of a consumable and an ingredient (GM6-85).</summary>
    [Fact]
    public void ThePackShowsThemInItsRowsAndDetails()
    {
        using var data = new LiveViewData(shipped: true);
        using var s = new ScreensHarness(1440, 900);
        s.H.Commands(s.Ran, InventoryScreen.CatalogueCommand);
        var screen = new InventoryScreen();
        screen.Attach(s.Parts);
        using var pictures = new ScreenPictures(gpu.Device, new SurfaceViews(s.Document), s.Document, () => data.Data, [screen]);
        SheetHeroes.Open(s, "Ser Alrik", ShopWindow.Hero([Flask("storm-ward"), Herb("imp-horn")]), SheetHeroes.Look("human"));
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        s.H.Frame();
        foreach (var item in new[] { Flask("storm-ward"), Herb("imp-horn") })
        {
            var row = s.Q($"#owned-items-list [data-item-id=\"{item}\"]");
            Assert.Equal(["still " + item], Shown(pictures, row));
            s.H.Click(row.Descendants().First(e => e.HasClass("spell-select-button")));
            s.H.Frame();
            Assert.Equal(["live " + item], Shown(pictures, s.Q("#inventory-modal .item-detail")));
        }
        gpu.Device.WaitIdle();
    }

    /// <summary>What was drawn once isn't drawn again while its window is open: a list written anew shows its new pictures before it lets the old ones go.</summary>
    [Fact]
    public void AListWrittenAnewDrawsNothingAgain()
    {
        using var data = new LiveViewData(shipped: true);
        using var shop = new LiveShop(gpu.Device, data.Data, hero: ShopWindow.Hero([Flask("spell-rune-trap")], purse: (0, 0, 60)));
        var (w, stills) = (shop.W, shop.Pictures.Items.Pictures.Stills);
        w.Stock(ShopKind.General, (Flask("spring-trap"), 3), (Flask("gravity-well"), 3), (Flask("camping-supplies"), 4));
        w.Open("general");
        shop.Play(0.1);
        // The carriage and the three wares.
        Assert.Equal(4, stills.DrawCount);
        w.Press($"[data-buy-item=\"{Flask("spring-trap")}\"]");
        Assert.Contains("is-success", w.Said);
        shop.Play(0.1);
        Assert.Equal(4, stills.DrawCount);
        w.Click("#shop-sell-mode");
        shop.Play(0.1);
        // The Spell Rune Trap; the trap just bought has its picture.
        Assert.Equal(5, stills.DrawCount);
        w.Click("#shop-buy-mode");
        shop.Play(0.1);
        Assert.Equal(5, stills.DrawCount);
        w.H.Key("Escape", "Escape");
        shop.Play(0.1);
        Assert.Equal(0, stills.Count);
    }

    /// <summary>The pack and its catalogue: a star draws nothing again; closed, neither holds a picture or a model; opened again, the pack shows its rows' and the details' as they stood.</summary>
    [Fact]
    public void AClosedPackHoldsNoPicture()
    {
        using var data = new LiveViewData(shipped: true);
        using var s = new ScreensHarness(1440, 900);
        s.H.Commands(s.Ran, "nothing");
        s.Parts.Settings.DevMode = true;
        var (screen, catalogue, surfaces) = (new InventoryScreen(), new CatalogueScreen(), new SurfaceViews(s.Document));
        screen.Attach(s.Parts);
        catalogue.Attach(s.Parts);
        using var pictures = new ScreenPictures(gpu.Device, surfaces, s.Document, () => data.Data, [screen, catalogue]);
        var (stills, shelf) = (pictures.Items.Pictures.Stills, pictures.Items.Pictures.Shelf);
        void Play()
        {
            for (var i = 0; i < 6; i++)
            {
                s.H.Frame();
                var frame = gpu.Device.BeginFrame();
                surfaces.Update(frame);
                gpu.Device.EndFrame(frame);
                gpu.Device.WaitIdle();
            }
        }
        (int, int, int, int) Held() => (pictures.Items.Stills.Count, pictures.Items.Live.Count, stills.Count, shelf.Rented);
        string[] pack = [Flask("storm-ward"), Herb("imp-horn"), Flask("viper-flask")];
        SheetHeroes.Open(s, "Ser Alrik", ShopWindow.Hero(pack), SheetHeroes.Look("human"));
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        Play();
        s.H.Click(s.Q($"#owned-items-list [data-item-id=\"{pack[0]}\"] .spell-select-button"));
        Play();
        // Those in view.
        var drawn = stills.DrawCount;
        Assert.InRange(drawn, 1, pack.Length);
        Assert.Equal((pack.Length, 1, drawn, 1), Held());
        s.H.Click(s.Q($"#owned-items-list [data-favorite-item=\"{pack[0]}\"]"));
        Play();
        Assert.Equal(drawn, stills.DrawCount);

        s.H.Key("Escape", "Escape");
        Play();
        Assert.False(screen.IsOpen);
        Assert.Equal((0, 0, 0, 0), Held());
        // The catalogue's details stand in the pack's window: closed, it takes them without a picture. (The pointer on no row.)
        s.H.Move(new(2, 2));
        s.H.Ui.Commands.Run(InventoryScreen.DetailsCommand, pack[1]);
        Assert.Equal((0, 0, 0, 0), Held());
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        Play();
        Assert.Equal(["live " + pack[1]], Shown(pictures, s.Q("#inventory-modal .item-detail")));
        Assert.Equal(pack.Select(id => "still " + id), Shown(pictures, s.Q("#owned-items-list")).Where(shown => shown != "-"));
        s.H.Key("Escape", "Escape");

        s.H.Ui.Commands.Run(InventoryScreen.CatalogueCommand);
        Play();
        Assert.True(catalogue.IsOpen);
        Assert.True(pictures.Items.Stills.Count > 100);
        s.H.Key("Escape", "Escape");
        Play();
        Assert.False(catalogue.IsOpen);
        Assert.Equal((0, 0, 0, 0), Held());
    }

    /// <summary>
    /// A mod's item without a look keeps its box's ground, and one whose model isn't there too, said in the log; with a look at its path it
    /// is shown, whatever kind of item it is.
    /// </summary>
    [Fact]
    public void AModsItemIsShownByALookOfItsOwn()
    {
        const string crown = ShopWindow.Crown, broken = "consumable-of-a-mod", bare = "consumable-without-a-look";
        var look = new ThingLook { Model = "models/things/anvil/model" };
        using var data = new LiveViewData(shipped: true, extra: new Dictionary<string, object> { [ThingLooks.PathOf(crown)] = look, [ThingLooks.PathOf(broken)] = look with { Model = "models/things/nothing/model" } });
        using var changed = new LiveViewData(shipped: true, extra: new Dictionary<string, object> { [ThingLooks.PathOf(bare)] = look });
        var files = data.Data;
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(500, 400);
        Markup.SetInnerHtml(document.Body, "<surface id=s style='display: block; width: 64px; height: 64px'></surface>");
        document.Update(0);
        var (surface, surfaces) = (document.GetElementById("s")!, new SurfaceViews(document));
        using var pictures = new ItemPictures(gpu.Device, () => files);
        using var shown = new ItemPictureViews(pictures, surfaces, document, () => files);
        var views = new LiveItemViews(shown, () => files);
        GameItem Item(string id) => new() { Id = id, Category = "consumable", Name = "A mod's" };
        void Frame()
        {
            var frame = gpu.Device.BeginFrame();
            surfaces.Update(frame);
            gpu.Device.EndFrame(frame);
            gpu.Device.WaitIdle();
        }
        views.ShowStill(surface, Item(crown));
        Assert.Equal(crown, shown.StillIn(surface)?.Key);
        // Another item in the same box, without a look: nothing of the one before.
        views.ShowStill(surface, Item(bare));
        Assert.Empty(shown.Stills);
        views.ShowLarge(surface, Item(crown), null);
        Assert.Equal(crown, shown.LiveIn(surface)?.Key);
        views.ShowLarge(surface, Item(bare), null);
        Assert.Empty(shown.Live);
        views.ShowStill(surface, ItemRulesTests.Rules.GetOrUnavailable("consumable-gone"));
        Assert.Empty(shown.Stills);
        var log = GameTesting.CaptureLog(() =>
        {
            views.ShowStill(surface, Item(broken));
            Frame();
        });
        Assert.Contains(log, line => line.Contains("nothing/model", StringComparison.Ordinal));
        Assert.True(shown.StillIn(surface)!.Refused);
        // Other mods, other data: the looks are read anew.
        files = changed.Data;
        views.ShowStill(surface, Item(bare));
        Assert.Equal(bare, shown.StillIn(surface)?.Key);
        views.ShowStill(surface, Item(crown));
        Assert.Empty(shown.Stills);
    }
}
