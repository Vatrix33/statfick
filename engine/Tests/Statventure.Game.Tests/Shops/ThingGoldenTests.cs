using Statventure.Core;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Game.Data.Shops;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Shops;
using Statventure.Game.Settings;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.UI;
using Statventure.UI.Dom;
using Statventure.UI.Paint;
using Statventure.UI.Style;

namespace Statventure.Game.Tests;

/// <summary>
/// How what a town sells and works with looks (GM6 steps C3 to C6), held to pictures that were looked at one by one: every thing's small
/// picture and a few large ones on sheets, the cauldron and the anvil in each state and at moments of their movements, and the windows with
/// all of it. The engine's own pictures are the references (its shading is held to Blender's elsewhere), so what they keep is that nothing
/// changes unseen. Compared box by box: a thing that is missing, another, or stands otherwise is one box, however large the sheet is.
/// </summary>
[Collection("GPU")]
public class ThingGoldenTests(GpuFixture gpu) : IDisposable
{
    static readonly Lazy<VirtualFileSystem> Ui = new(() => new([Mount.Pack(Path.Combine(TestPaths.Packs, "ui.pak"))]));
    readonly LiveViewData _data = new(shipped: true);

    public void Dispose() => _data.Dispose();

    static string Flask(string name) => "consumable-" + name;
    static string Herb(string name) => "ingredient-" + name;
    static readonly string[] Three = ["redcap-berry", "troll-blood", "old-growth-amber"];
    const string Health = "consumable-potion-of-greater-health";

    /// <summary>The side of the squares a box is looked at in.</summary>
    const int Cell = 32;

    /// <summary>
    /// Each <paramref name="box"/>-sized part of the picture against the reference's: at most one pixel in twenty may differ by more than a
    /// sixth of the range, and one in eight in any <see cref="Cell"/> of it: room for another graphics card's edges, but not for another
    /// thing, nor for a spark that flies elsewhere.
    /// </summary>
    static void Match(string name, RgbaImage actual, (int Width, int Height) box)
    {
        var (path, render) = (Golden.GoldenPath(name), Golden.ActualPath(name));
        void Keep() => ImageFile.SavePng(render, actual);
        if (!File.Exists(path))
        {
            Keep();
            Assert.Fail($"no reference image for {name}; the render is in {render} for review");
        }
        var golden = ImageFile.Load(path);
        if ((golden.Width, golden.Height) != (actual.Width, actual.Height))
        {
            Keep();
            Assert.Fail($"{name}: size {actual.Width}x{actual.Height}, reference {golden.Width}x{golden.Height}; render in {render}");
        }
        var wrong = new List<string>();
        for (var top = 0; top < actual.Height; top += box.Height)
            for (var left = 0; left < actual.Width; left += box.Width)
            {
                // The whole box, and each cell of it, for what is small in a large picture.
                var (different, all, worst) = (0, 0, 0.0);
                for (var y = top; y < Math.Min(top + box.Height, actual.Height); y += Cell)
                    for (var x = left; x < Math.Min(left + box.Width, actual.Width); x += Cell)
                    {
                        var (off, of) = Off(x, y, Math.Min(Math.Min(x + Cell, left + box.Width), actual.Width), Math.Min(Math.Min(y + Cell, top + box.Height), actual.Height));
                        (different, all, worst) = (different + off, all + of, Math.Max(worst, (double)off / of));
                    }
                if (different > 0.05 * all || worst > 0.125)
                    wrong.Add($"{left / box.Width},{top / box.Height}: {100.0 * different / all:F0}%, a cell {100 * worst:F0}%");
            }
        if (wrong.Count > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
            Keep();
        else if (File.Exists(render))
            File.Delete(render);
        Assert.True(wrong.Count == 0, $"{name}: boxes differ: {string.Join("; ", wrong.Take(20))}; render in {render}");

        // How many pixels of a part differ, and how many it has.
        (int Off, int Of) Off(int left, int top, int right, int bottom)
        {
            var off = 0;
            for (var y = top; y < bottom; y++)
                for (var x = left; x < right; x++)
                {
                    var at = 4 * (y * actual.Width + x);
                    if (Enumerable.Range(at, 3).Any(i => Math.Abs(actual.Pixels[i] - golden.Pixels[i]) > 42))
                        off++;
                }
            return (off, (right - left) * (bottom - top));
        }
    }

    /// <summary>A sheet of boxes of one size on the pictures' ground, <paramref name="columns"/> in a row; <paramref name="show"/> gives each surface its picture.</summary>
    RgbaImage Sheet(int count, int columns, int width, int height, float scale, Action<SurfaceViews, UiDocument, IReadOnlyList<UiElement>> show, Func<int, string>? rarity = null)
    {
        var document = new UiDocument(TestFonts.Library);
        var (wide, high) = (columns * width, (count + columns - 1) / columns * height);
        document.SetViewport(wide * scale, high * scale);
        document.SetZoom(scale, 1);
        document.Root.ToggleClass("dark-mode", true);
        foreach (var sheet in new[] { "ui/styles/game", "ui/styles/inventory", "ui/styles/shop" })
            document.AddStylesheet(Stylesheet.Load(Ui.Value, sheet));
        document.AddStylesheet($$"""
            html { overflow: hidden; } body { margin: 0; padding: 0; min-width: 0; display: grid; grid-template-columns: repeat({{columns}}, {{width}}px); background: #17110d; }
            surface.shop-row-view { width: {{width}}px; height: {{height}}px; }
            """, "sheet");
        Markup.SetInnerHtml(document.Body, string.Concat(Enumerable.Range(0, count).Select(i => $"<div class='{(rarity is null ? "" : "item-rarity-" + rarity(i))}'><surface class=shop-row-view></surface></div>")));
        document.Update(0);
        var views = new SurfaceViews(document);
        show(views, document, [.. document.Body.Descendants().Where(e => e.Tag == "surface")]);
        document.Update(0);
        return Paint(document, views, (int)(wide * scale), (int)(high * scale));
    }

    RgbaImage Paint(UiDocument document, SurfaceViews views, int width, int height)
    {
        using var painter = new UiPainter(document) { SurfaceTexture = views.Texture };
        using var canvas = new Statventure.Canvas.Canvas(gpu.Device);
        using var target = GpuImage.CreateRenderTarget(gpu.Device, width, height);
        for (var pass = 0; pass < 2; pass++)
        {
            var frame = gpu.Device.BeginFrame();
            views.Update(frame);
            canvas.Begin(width, height);
            painter.Paint(canvas);
            canvas.Render(frame, target);
            gpu.Device.EndFrame(frame);
            gpu.Device.WaitIdle();
        }
        return new RgbaImage(width, height, target.ReadPixels());
    }

    static string RarityOf(string id) => id == ThingLooks.Carriage ? "common" : ItemRulesTests.Rules.GetOrUnavailable(id).Rarity;

    /// <summary>Every ware's picture as a shop's row has it, in the order of their ids.</summary>
    [Fact]
    public void EveryWareInARow()
    {
        var catalogue = ItemRulesTests.Rules.Catalogue;
        var ids = catalogue.Consumables.Keys.Concat(catalogue.Ingredients.Keys).Order(StringComparer.Ordinal).Append(ThingLooks.Carriage).ToList();
        using var pictures = new ItemPictures(gpu.Device, () => _data.Data, new StillPictures(gpu.Device) { PerFrame = 400, Bound = 64 << 20 });
        Match("things-rows@2", Sheet(ids.Count, 12, 66, 42, 2, (views, document, surfaces) =>
        {
            foreach (var (surface, id) in surfaces.Zip(ids))
                views.Show(surface, pictures.Still(id, ThingLooks.PictureOf(ThingLooks.Of(_data.Data, id)!)));
        }, i => RarityOf(ids[i])), (132, 84));
    }

    /// <summary>A few of each kind as the details have them, at rest and rocked to both sides.</summary>
    [Fact]
    public void WaresInTheDetails()
    {
        string[] ids =
        [
            Flask("potion-of-lesser-health"), Flask("potion-of-ultimate-mana"), Flask("viper-flask"), Flask("storm-ward"), Flask("draught-of-haste"), Herb("meadowmint"), Herb("redcap-berry"), Herb("troll-blood"),
            Herb("old-growth-amber"), Flask("spring-trap"), Flask("camping-supplies"), ThingLooks.Carriage,
        ];
        using var pictures = new ItemPictures(gpu.Device, () => _data.Data);
        ItemPictureViews? shown = null;
        Match("things-large", Sheet(3 * ids.Length, 6, 220, 128, 1, (views, document, surfaces) =>
        {
            shown = new ItemPictureViews(pictures, views, document, () => _data.Data);
            for (var i = 0; i < surfaces.Count; i++)
            {
                shown.ShowLarge(surfaces[i], i, ThingLooks.PictureOf(ThingLooks.Of(_data.Data, ids[i / 3])!));
                shown.LiveIn(surfaces[i])!.Seek(ItemPictureRules.SwaySeconds / 4 * (i % 3 - 1));
            }
        }, i => RarityOf(ids[i / 3])), (220, 128));
        shown!.Dispose();
    }

    /// <summary>Views in a sheet, each made ready by <paramref name="ready"/> and gone on to its moment.</summary>
    RgbaImage Fixtures<TView>(int count, int columns, int width, int height, Func<ItemPictures, UiDocument, TView> make, Func<TView, int, double?> ready) where TView : FixtureView
    {
        using var pictures = new ItemPictures(gpu.Device, () => _data.Data);
        var made = new List<TView>();
        var painted = Sheet(count, columns, width, height, 1, (views, document, surfaces) =>
        {
            for (var i = 0; i < count; i++)
            {
                var view = make(pictures, document);
                made.Add(view);
                if (ready(view, i) is { } at)
                {
                    ((IUiFrameClient)view).AdvanceFrame(at);
                }
                views.Show(surfaces[i], (ISurfacePicture)view);
            }
        });
        gpu.Device.WaitIdle();
        foreach (var view in made)
            view.Dispose();
        return painted;
    }

    /// <summary>The cauldron: empty, with one, two and three in it that make nothing known, three that do, and the moments of a brew.</summary>
    [Fact]
    public void TheCauldron()
    {
        double?[] moments = [0.06, 0.16, 0.3, 0.42, 0.55, 0.7, 0.85, 1, 1.12];
        Match("things-pot", Fixtures(5 + moments.Length, 5, 220, 170, (pictures, document) => new PotView(pictures, _data.Data, document), (pot, i) =>
        {
            pot.Show(new PotContents([.. Three.Take(i).Select(Herb)], i == 4 ? Health : null));
            if (i < 5)
                return null;
            pot.Brew(new PotContents([.. Three.Select(Herb)], Health));
            return moments[i - 5];
        }), (220, 170));
    }

    /// <summary>The anvil: empty, with a sword, a greataxe, a shield, a bow, and the moments of a reforge; the small one of a low window; the Tailor's table.</summary>
    [Fact]
    public void TheAnvil()
    {
        var rules = ItemRulesTests.Rules;
        string?[] pieces = [null, ShopWindow.Forged("longsword", 11), ShopWindow.Forged("greataxe", 2), ShopWindow.Forged("kite-shield", 2), ShopWindow.Bow];
        double[] moments = [0.12, 0.23, 0.32, 0.42, 0.55, 0.62, 0.8];
        double? Ready(AnvilView anvil, int i)
        {
            anvil.Show(i < pieces.Length ? pieces[i] is { } piece ? rules.GetOrUnavailable(piece) : null : rules.GetOrUnavailable(pieces[1]!), rules.Forge.Tables);
            if (i < pieces.Length)
                return null;
            anvil.Strike();
            return moments[i - pieces.Length];
        }
        Assert.Multiple(
            () => Match("things-anvil", Fixtures(pieces.Length + moments.Length, 3, 420, 150, (pictures, document) => new AnvilView(pictures, _data.Data, document, table: false), Ready), (420, 150)),
            () => Match("things-anvil-low", Fixtures(pieces.Length, 5, 260, 88, (pictures, document) => new AnvilView(pictures, _data.Data, document, table: false), Ready), (260, 88)),
            () => Match("things-table", Fixtures(1, 1, 420, 150, (pictures, document) => new AnvilView(pictures, _data.Data, document, table: true), (_, _) => null), (420, 150)));
    }

    /// <summary>Armour beside the anvil (GM6-125): the three kinds on men and women, a tall helmet whole, and the hammer's blow; the small one of a low window.</summary>
    [Fact]
    public void ArmourBesideTheAnvil()
    {
        var rules = ItemRulesTests.Rules;
        (string Type, int Seed, string Sex, string Build)[] worn =
        [
            ("full-plate", 11, "male", "average"), ("full-plate", 3, "female", "average"), ("chainmail", 2, "male", "strong"), ("splint-mail", 5, "female", "slender"), ("full-plate", 7, "male", "strong"), ("splint-mail", 8, "male", "average"),
        ];
        double? Ready(AnvilView anvil, int i)
        {
            var (type, seed, sex, build) = worn[i];
            anvil.Show(rules.GetOrUnavailable(ShopWindow.Forged(type, seed)), rules.Forge.Tables, new LookHero { Race = "human", Sex = sex, Body = $"human-{sex}-{build}" });
            Assert.NotEmpty(anvil.Laid);
            if (i < worn.Length - 1)
                return null;
            anvil.Strike();
            return 0.23;
        }
        Assert.Multiple(
            () => Match("things-stand", Fixtures(worn.Length, 3, 420, 150, (pictures, document) => new AnvilView(pictures, _data.Data, document, table: false), Ready), (420, 150)),
            () => Match("things-stand-low", Fixtures(worn.Length - 1, 5, 260, 88, (pictures, document) => new AnvilView(pictures, _data.Data, document, table: false), Ready), (260, 88)));
    }

    // ---------- The windows ----------

    RgbaImage Window(int width, int height, GameTheme theme, Action<LiveShop> act)
    {
        string[] pack =
        [
            .. ShopWindow.Arms, ShopWindow.Robe, .. Three.SelectMany(name => Enumerable.Repeat(Herb(name), 3)), .. Enumerable.Repeat(Herb("meadowmint"), 4),
            Flask("potion-of-lesser-health"), Flask("viper-flask"), Flask("camping-supplies"),
        ];
        using var shop = new LiveShop(gpu.Device, _data.Data, width, height, theme: theme, hero: ShopWindow.Hero(pack, purse: (75, 40, 60)));
        // No picture turns, and none is caught in the middle of the windows' own fading in.
        shop.Unmoved = true;
        act(shop);
        shop.W.H.Wait(1);
        foreach (var live in shop.Pictures.Items.Live)
            shop.Pictures.Items.LiveIn(live)!.Seek(0);
        return shop.Paint();
    }

    static void Point(LiveShop shop, string entry)
    {
        var row = shop.W.Q($"[data-shop-entry=\"{entry}\"]");
        shop.W.Document.ScrollIntoView(row, ScrollAlign.Nearest);
        shop.W.H.Move(shop.W.H.Middle(row));
        shop.W.H.Frame();
    }

    void Store(LiveShop shop)
    {
        shop.W.Towns.Carriage = new ShopWindow.Horse();
        shop.W.Stock(ShopKind.General, (Flask("spring-trap"), 3), (Flask("gravity-well"), 1), (Flask("camping-supplies"), 4));
        shop.W.Open("general");
        Point(shop, ThingLooks.Carriage);
    }

    /// <summary>The General Store on the carriage's details (GM6-93), in both themes and in the smallest window.</summary>
    [Fact]
    public void TheGeneralStore()
    {
        Assert.Multiple(
            () => Match("window-general-store", Window(1200, 800, GameTheme.Dark, Store), (100, 100)),
            () => Match("window-general-store-light", Window(1200, 800, GameTheme.Light, Store), (100, 100)),
            () => Match("window-general-store-820", Window(820, 600, GameTheme.Dark, Store), (82, 100)));
    }

    /// <summary>The Apothecary's potions with the details of one, and her cauldron with a known recipe in it, in both sizes and themes.</summary>
    [Fact]
    public void TheApothecary()
    {
        void Potions(LiveShop shop)
        {
            shop.W.Stock(new ApothecaryStock { Potions = [.. new[] { "storm-ward", "viper-flask", "draught-of-haste", "elixir-of-ascendance" }.Select(name => new ShopEntry { Item = Flask(name), Quantity = 2 })] });
            shop.W.OpenApothecary();
            Point(shop, Flask("storm-ward"));
        }
        void Cauldron(LiveShop shop)
        {
            shop.W.Towns.Learned = [Health, Flask("potion-of-lesser-health")];
            shop.W.OpenApothecary("brewing");
            shop.Put(Three);
        }
        Assert.Multiple(
            () => Match("window-potions", Window(1200, 800, GameTheme.Dark, Potions), (100, 100)),
            () => Match("window-cauldron", Window(1200, 800, GameTheme.Dark, Cauldron), (100, 100)),
            () => Match("window-cauldron-light", Window(1200, 800, GameTheme.Light, Cauldron), (100, 100)),
            () => Match("window-cauldron-820", Window(820, 600, GameTheme.Dark, Cauldron), (82, 100)),
            () => Match("window-cauldron-unknown", Window(1200, 800, GameTheme.Dark, shop =>
            {
                shop.W.OpenApothecary("brewing");
                shop.Put(Three);
            }), (100, 100)));
    }

    /// <summary>The smith's anvil with a sword on it and the parts that can take a place, in both sizes, and the Tailor's table.</summary>
    [Fact]
    public void TheReforging()
    {
        void Anvil(LiveShop shop)
        {
            shop.W.Open("blacksmith", "reforge");
            shop.W.Lay(ShopWindow.Forged("longsword", 11), slot: "PrimaryHand");
            shop.W.Press(ShopWindow.Part(1));
        }
        Assert.Multiple(
            () => Match("window-anvil", Window(1200, 800, GameTheme.Dark, Anvil), (100, 100)),
            () => Match("window-anvil-820", Window(820, 600, GameTheme.Dark, Anvil), (82, 100)),
            () => Match("window-table", Window(1200, 800, GameTheme.Light, shop => shop.W.Open("tailor", "reforge")), (100, 100)));
    }

    /// <summary>The pack on a potion's details, with its picture (GM6-85).</summary>
    [Fact]
    public void ThePack()
    {
        using var s = new ScreensHarness(1200, 800, 1, GameTheme.Dark);
        s.H.Commands(s.Ran, InventoryScreen.CatalogueCommand);
        var (screen, surfaces) = (new InventoryScreen(), new SurfaceViews(s.Document));
        screen.Attach(s.Parts);
        using var pictures = new ScreenPictures(gpu.Device, surfaces, s.Document, () => _data.Data, [screen]);
        SheetHeroes.Open(s, "Ser Alrik", ShopWindow.Hero([Flask("potion-of-ultimate-mana"), Flask("viper-flask"), Flask("camping-supplies"), Herb("meadowmint"), Herb("imp-horn")]), SheetHeroes.Look("human"));
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        s.H.Frame();
        s.H.Click(s.Q($"#owned-items-list [data-item-id=\"{Flask("potion-of-ultimate-mana")}\"] .spell-select-button"));
        s.H.Wait(1);
        foreach (var live in pictures.Items.Live)
            pictures.Items.LiveIn(live)!.Seek(0);
        Match("window-pack", Paint(s.Document, surfaces, 1200, 800), (100, 100));
        gpu.Device.WaitIdle();
    }
}
