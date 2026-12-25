using System.IO.Compression;
using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;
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
using Statventure.Records;
using Statventure.Render3D;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.UI;
using Statventure.UI.Dom;
using Statventure.UI.Paint;
using Statventure.UI.Style;

namespace Statventure.Game.Tests;

/// <summary>
/// The samples of what a town sells (GM6 steps C4 to C6; Tools/Models/things/README.md) as the game would show them, for
/// looking at (not a check): the models a run of <c>make-things.sh</c> left in <c>STATVENTURE_THING_MODELS</c>, drawn by the
/// item pictures' own light, camera and ink in the rows', the details' and the pot's boxes and in the shops' real windows.
/// Nothing of the game shows them. With <c>STATVENTURE_THING_SAMPLES</c> set to a folder, PNGs there; <c>STATVENTURE_THING_ONLY</c>
/// is a pattern of the files' names, <c>STATVENTURE_THING_LOOK</c> names things to be seen in every box on one sheet (<c>look.png</c>).
/// </summary>
[Collection("GPU")]
public partial class ThingSamples(GpuFixture gpu)
{
    static string? Setting(string name) => Environment.GetEnvironmentVariable("STATVENTURE_THING_" + name) is { Length: > 0 } value ? value : null;

    /// <summary>A thing as the scripts made it.</summary>
    sealed record Thing(Model Model, Palette Palette, string Rarity, string Family, float Yaw, float Pitch, List<Vector3> Points);

    /// <summary>The things of a folder, each read when first shown, and their pictures.</summary>
    sealed class Things(GpuDevice device, VirtualFileSystem data, string folder) : IDisposable
    {
        readonly JsonElement _record = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "things.json"))).RootElement;
        readonly CelStyle _style = GameStyle.Load(data).Cel;
        readonly Dictionary<string, Thing> _read = [];

        public StillPictures Stills { get; } = new(device) { PerFrame = 400, Bound = 256 << 20 };

        public IEnumerable<string> Names => _record.EnumerateObject().Select(one => one.Name);
        public bool Has(string name) => _record.TryGetProperty(name, out _);
        public string Rarity(string name) => _record.GetProperty(name).GetProperty("rarity").GetString()!;

        public GpuDevice Device => device;
        public VirtualFileSystem Data => data;
        public CelStyle Style => _style;
        public string Family(string name) => _record.GetProperty(name).GetProperty("family").GetString()!;

        /// <summary>A slot's lit colour ("#rrggbb").</summary>
        public string Lit(string name, string slot) => _record.GetProperty(name).GetProperty("tones").GetProperty(slot).GetProperty("lit").GetString()!;

        public Thing Read(string name)
        {
            if (_read.TryGetValue(name, out var read))
                return read;
            var record = _record.GetProperty(name);
            var palette = new Palette { NewStyle = true };
            foreach (var slot in record.GetProperty("tones").EnumerateObject())
                palette.Set(slot.Name, Tone(slot.Value));
            var model = ModelData.Load(Path.Combine(folder, name + ".glb"));
            var pose = record.GetProperty("pose");
            return _read[name] = new(Model.Create(device, model), palette, record.GetProperty("rarity").GetString()!, record.GetProperty("family").GetString()!,
                pose.GetProperty("yaw").GetSingle(), pose.GetProperty("pitch").GetSingle(), [.. model.RestPoints(Matrix4x4.Identity)]);
        }

        static PaletteTone Tone(JsonElement tone)
        {
            static Vector4 Colour(JsonElement hex) => Colors.LinearFromHex(hex.GetString()!);
            var made = new PaletteTone(Colour(tone.GetProperty("lit")), Colour(tone.GetProperty("shadow")))
            {
                Band = tone.GetProperty("band").GetSingle(),
                CastsNoShadow = tone.TryGetProperty("castsNoShadow", out var glass) && glass.GetBoolean(),
            };
            if (tone.TryGetProperty("shine", out var shine))
                made = made with { Shine = new Shine(Colour(shine[0]), shine[1].GetSingle(), shine[2].GetSingle()) };
            if (tone.TryGetProperty("glow", out var glow))
            {
                var c = Colour(glow[0]) * glow[1].GetSingle();
                made = made with { Glow = new(c.X, c.Y, c.Z) };
            }
            return made;
        }

        /// <summary>It stands turned by its own pose, seen a little from above, and rocks about its own upright.</summary>
        static Matrix4x4 Placed(Thing thing, float rock)
        {
            var (low, high) = (thing.Points.Aggregate(Vector3.Min), thing.Points.Aggregate(Vector3.Max));
            return Matrix4x4.CreateTranslation(-(low + high) / 2) * Matrix4x4.CreateRotationY((thing.Yaw + rock) * MathF.PI / 180) * Matrix4x4.CreateRotationX(thing.Pitch * MathF.PI / 180);
        }

        public List<DrawItem> ItemsOf(string name, ItemPictureSize size, float turn)
        {
            var thing = Read(name);
            var items = new List<DrawItem>();
            thing.Model.Draw(items, Placed(thing, turn), thing.Palette, ItemPictureRules.StyleOf(_style, size), owner: thing, anchor: Vector3.Zero);
            return items;
        }

        /// <summary>A thing rocked by <paramref name="turn"/> degrees; the large one framed for the whole rocking, as the details' is.</summary>
        public View3D ViewOf(string name, ItemPictureSize size, float turn, int width, int height)
        {
            var thing = Read(name);
            List<Vector3> At(float rock)
            {
                var placed = Placed(thing, rock);
                return [.. thing.Points.Select(p => Vector3.Transform(p, placed))];
            }
            var points = size == ItemPictureSize.Small ? At(0) : [.. Enumerable.Range(-6, 13).SelectMany(step => At(ItemPictureRules.Sway * step / 6f))];
            return new View3D(device)
            {
                Items = ItemsOf(name, size, turn), Background = null, Sun = ItemPictureRules.Light, Style = ItemPictureRules.StyleOf(_style, size),
                Camera = ItemPictureRules.CameraFor(points, width, height, size == ItemPictureSize.Small ? ItemPictureRules.SmallMargin : ItemPictureRules.LargeMargin),
            };
        }

        public StillPicture Picture(string name, ItemPictureSize size, float turn = 0) => Stills.Show((name, size, turn), (width, height, _) => ViewOf(name, size, turn, width, height));

        /// <summary>Lets a thing's model go.</summary>
        public void Forget(string name)
        {
            device.WaitIdle();
            if (_read.Remove(name, out var thing))
                thing.Model.Dispose();
        }

        public void Dispose()
        {
            Stills.Dispose();
            device.WaitIdle();
            foreach (var thing in _read.Values)
                thing.Model.Dispose();
            device.Collect();
        }
    }

    /// <summary>What a window asks of the pictures, answered with the samples; what there is no sample of keeps its ground.</summary>
    sealed class SampleViews(Things things, SurfaceViews surfaces) : IItemViews
    {
        public float Turn { get; init; }

        static string NameOf(GameItem item) => item.Id[(item.Id.IndexOf('-') + 1)..];

        void Show(UiElement surface, GameItem item, ItemPictureSize size, float turn)
        {
            if (things.Has(NameOf(item)))
                surfaces.Show(surface, things.Picture(NameOf(item), size, turn));
        }

        public void ShowStill(UiElement surface, GameItem item) => Show(surface, item, ItemPictureSize.Small, 0);
        public void ShowLarge(UiElement surface, GameItem item, LookHero? wearer) => Show(surface, item, ItemPictureSize.Large, Turn);
        public void Hide(UiElement surface) => surfaces.Hide(surface);
    }

    RgbaImage Paint(UiDocument document, SurfaceViews views, int width, int height, Func<string, Statventure.Canvas.CanvasImage?>? image = null)
    {
        using var painter = new UiPainter(document) { SurfaceTexture = views.Texture, ImageTexture = image };
        using var canvas = new Statventure.Canvas.Canvas(gpu.Device);
        using var target = GpuImage.CreateRenderTarget(gpu.Device, width, height);
        // A still drawn in one frame shows in the next.
        for (var pass = 0; pass < 3; pass++)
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

    /// <summary>One box of a sheet: what is in it, its class, its size in CSS pixels, which picture.</summary>
    sealed record Box(string Name, string Class, int Width, int Height, ItemPictureSize Size, float Turn = 0, string? Label = null);

    /// <summary>A sheet of boxes on the game's dark page, <paramref name="columns"/> in a row.</summary>
    RgbaImage Sheet(Things things, VirtualFileSystem data, IReadOnlyList<Box> boxes, int columns, float scale, int gap = 6)
    {
        var body = string.Concat(boxes.Chunk(columns).Select((line, l) => "<div class=line>" + string.Concat(line.Select((box, i) =>
            $"<div class='box item-rarity-{things.Rarity(box.Name)}' style='width:{box.Width}px'><surface id=b{l * columns + i} class='{box.Class}' style='width:{box.Width}px;height:{box.Height}px'></surface>" +
            (box.Label is { } label ? $"<small>{label}</small>" : "") + "</div>")) + "</div>"));
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(4000 * scale, 8000 * scale);
        document.SetZoom(scale, 1);
        document.Root.ToggleClass("dark-mode", true);
        foreach (var sheet in new[] { "ui/styles/game", "ui/styles/inventory", "ui/styles/sheet", "ui/styles/shop", "ui/styles/apothecary" })
            document.AddStylesheet(Stylesheet.Load(data, sheet));
        document.AddStylesheet($$"""
            html { overflow: hidden; }
            body { margin: 0; background: #2a1f18; color: #d9cbb2; font: 11px/1.25 Lato, sans-serif; }
            #all { display: inline-block; padding: {{gap}}px 0 0 {{gap}}px; }
            .line { display: flex; }
            .box { margin: 0 {{gap}}px {{gap}}px 0; text-align: center; }
            .box > surface { max-width: none; margin: 0; box-sizing: border-box; }
            .box > small { display: block; font-size: 10px; height: 26px; }
            .shown { display: block; border: 1px solid var(--line); border-radius: 4px; background: radial-gradient(ellipse at 50% 55%, color-mix(in srgb, var(--rarity, #8a7a5a) 26%, transparent), transparent 70%), #17110d; }
            """, "samples");
        Markup.SetInnerHtml(document.Body, "<div id=all>" + body + "</div>");
        document.Update(0);
        var all = document.GetElementById("all")!.GetBoundingClientRect();
        var (width, height) = ((int)MathF.Ceiling(all.Width * scale), (int)MathF.Ceiling(all.Height * scale));
        document.SetViewport(width, height);
        document.Update(0);
        var views = new SurfaceViews(document);
        var pictures = new List<StillPicture>();
        for (var i = 0; i < boxes.Count; i++)
        {
            pictures.Add(things.Picture(boxes[i].Name, boxes[i].Size, boxes[i].Turn));
            views.Show(document.GetElementById($"b{i}")!, pictures[^1]);
        }
        var painted = Paint(document, views, width, height);
        foreach (var picture in pictures)
            picture.Dispose();
        return painted;
    }

    static Box Row(string name, string? label = null) => new(name, "shop-row-view", 66, 42, ItemPictureSize.Small, Label: label);
    static Box Pack(string name) => new(name, "shown", 64, 64, ItemPictureSize.Small);
    static Box Pot(string name) => new(name, "cauldron-view", 42, 42, ItemPictureSize.Small);
    static Box Large(string name, int width = 260, int height = 220, float turn = 0) => new(name, "shown", width, height, ItemPictureSize.Large, turn);

    [Fact]
    public void Drawn()
    {
        if (Setting("SAMPLES") is not { } folder || Setting("MODELS") is not { } models)
            return;
        Directory.CreateDirectory(folder);
        using var data = new VirtualFileSystem([.. Statventure.Core.Application.GamePackFiles(TestPaths.Packs).Select(Mount.Pack)]);
        using var things = new Things(gpu.Device, data, models);
        void Save(string name, Func<RgbaImage> made)
        {
            if (Setting("ONLY") is not { } only || Regex.IsMatch(name, only))
                ImageFile.SavePng(Path.Combine(folder, name + ".png"), made());
        }
        if (Setting("LOOK") is { } look)
        {
            var names = look == "all" ? [.. things.Names] : look.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
            Save("look-large", () => Sheet(things, data, [.. names.Select(name => Large(name))], 4, 1.65f));
            Save("look-turned", () => Sheet(things, data, [.. names.SelectMany(name => new[] { Large(name, 220, 128, -30), Large(name, 220, 128), Large(name, 220, 128, 30) })], 6, 1f));
            Save("look-rows", () => Sheet(things, data, [.. names.Select(name => Row(name))], 11, 1.65f));
            Save("look-rows-1", () => Sheet(things, data, [.. names.Select(name => Row(name))], 11, 1f));
            Save("look-pack", () => Sheet(things, data, [.. names.Select(Pack)], 11, 1.65f));
            Save("look-pot", () => Sheet(things, data, [.. names.Select(Pot)], 16, 1.65f));
            return;
        }
        // Each thing in a row's box, all of them on one sheet in the order of names.txt, ten in a line without a gap; then the
        // other small boxes; then each sample large, and at every second degree of its rocking as in the details.
        var all = things.Names.Where(name => things.Family(name) is not ("fixtures" or "vehicles")).ToList();
        File.WriteAllLines(Path.Combine(folder, "names.txt"), all);
        if (Setting("ONLY") == "sizes")
            File.WriteAllLines(Path.Combine(folder, "sizes.txt"), all.Select(name =>
            {
                // As the packs keep them: the record's binary form, by Brotli.
                var record = RecordSerializer.ToBinary(ModelData.Load(Path.Combine(models, name + ".glb")));
                var packed = new byte[BrotliEncoder.GetMaxCompressedLength(record.Length)];
                Assert.True(BrotliEncoder.TryCompress(record, packed, out var written, PackFormat.BrotliQuality, PackFormat.BrotliWindow));
                return $"{name} {record.Length} {written}";
            }));
        Save("rows", () => Sheet(things, data, [.. all.Select(name => Row(name))], 10, 2, gap: 0));
        Save("rows-1", () => Sheet(things, data, [.. all.Select(name => Row(name))], 10, 1, gap: 0));
        // As the item pictures' rule has every other thing, turned to the left; the flasks from the front.
        Save("turned", () => Sheet(things, data, [.. new[] { "storm-ward", "potion-of-health", "viper-flask", "draught-of-haste", "tidal-ward" }.SelectMany(name => new[] { Row(name), Row(name) with { Turn = -30 } })], 2, 2, gap: 0));
        foreach (var name in Samples)
        {
            Save($"large-{name}", () => Sheet(things, data, [Large(name, 320, 260)], 1, 2, gap: 0));
            Save($"small-{name}", () => Sheet(things, data, [Row(name), Pack(name), Pot(name)], 3, 2, gap: 0));
            Save($"turn-{name}", () => Sheet(things, data, [.. Enumerable.Range(0, 31).Select(step => Large(name, 220, 128, 2 * step - 30))], 1, 1.5f, gap: 0));
        }
        Windows(things, Save);
    }

    /// <summary>The samples the page shows large.</summary>
    static readonly string[] Samples =
    [
        "potion-of-lesser-health", "storm-ward", "potion-of-ultimate-mana", "viper-flask", "meadowmint", "redcap-berry", "old-growth-amber", "imp-horn",
        "spring-trap", "gravity-well", "camping-supplies", "draught-of-haste", "plague-bomb", "troll-blood",
    ];

    static string Flask(string name) => "consumable-" + name;
    static string Herb(string name) => "ingredient-" + name;

    /// <summary>The game's own windows with the samples in them.</summary>
    void Windows(Things things, Action<string, Func<RgbaImage>> save)
    {
        const float scale = 1.25f;
        const int width = 1500, height = 1125;
        RgbaImage Shop(Action<ShopWindow> act, float seconds = 1)
        {
            var hero = ShopWindow.Hero(
            [
                .. Enumerable.Repeat(Flask("potion-of-lesser-health"), 3), Flask("viper-flask"), Flask("storm-ward"), Flask("camping-supplies"), Flask("spring-trap"),
                .. Enumerable.Repeat(Herb("meadowmint"), 4), .. Enumerable.Repeat(Herb("redcap-berry"), 3), Herb("troll-blood"), Herb("troll-blood"), Herb("old-growth-amber"), Herb("imp-horn"),
            ], purse: (75, 40, 60));
            using var w = new ShopWindow(width / scale, height / scale, scale, GameTheme.Dark, hero);
            var surfaces = new SurfaceViews(w.Document);
            var shown = new SampleViews(things, surfaces);
            w.Screen.Views = shown;
            w.Apothecary.Views = shown;
            act(w);
            w.H.Wait(seconds);
            return Paint(w.Document, surfaces, width, height, w.H.Image);
        }
        void Point(ShopWindow w, string id) => w.H.Move(w.H.Middle(w.Q($"[data-shop-entry=\"{id}\"]")));
        save("window-general", () => Shop(w =>
        {
            w.Stock(ShopKind.General, (Flask("spring-trap"), 3), (Flask("gravity-well"), 1), (Flask("camping-supplies"), 4));
            w.Open("general");
            Point(w, Flask("gravity-well"));
        }));
        save("window-potions", () => Shop(w =>
        {
            w.Stock(new ApothecaryStock
            {
                Potions = [.. new[] { "storm-ward", "viper-flask", "draught-of-haste", "bulwark-potion", "arcane-draught", "toxic-vial", "elixir-of-ascendance", "mending-draught" }.Select(name => new ShopEntry { Item = Flask(name), Quantity = 2 })],
            });
            w.OpenApothecary();
            Point(w, Flask("storm-ward"));
        }));
        save("window-ingredients", () => Shop(w =>
        {
            w.Stock(new ApothecaryStock { Ingredients = [.. new[] { "meadowmint", "redcap-berry", "imp-horn", "troll-blood", "old-growth-amber" }.Select(name => new ShopEntry { Item = Herb(name), Quantity = 3 })] });
            w.OpenApothecary("ingredients");
            Point(w, Herb("old-growth-amber"));
        }));
        RgbaImage Pot(float seconds, bool brew) => Shop(w =>
        {
            w.Towns.Learned = [Flask("potion-of-greater-health"), Flask("potion-of-lesser-health")];
            w.OpenApothecary("brewing");
            foreach (var herb in new[] { "redcap-berry", "troll-blood", "old-growth-amber" })
                w.Press($"[data-cauldron-add=\"{Herb(herb)}\"]");
            if (brew)
                w.Press("[data-cauldron-brew]");
        }, seconds);
        save("window-pot", () => Pot(1, brew: false));
        save("window-brewed", () => Pot(0.7f, brew: true));
        save("window-pack", () =>
        {
            using var s = new ScreensHarness(width / scale, height / scale, scale, GameTheme.Dark);
            s.H.Commands(s.Ran, InventoryScreen.CatalogueCommand);
            var screen = new InventoryScreen();
            var surfaces = new SurfaceViews(s.Document);
            screen.Views = new SampleViews(things, surfaces);
            screen.Attach(s.Parts);
            SheetHeroes.Open(s, "Ser Alrik", ShopWindow.Hero([Flask("potion-of-lesser-health"), Flask("potion-of-ultimate-mana"), Flask("viper-flask"), Flask("storm-ward"), Flask("camping-supplies"),
                Flask("spring-trap"), Flask("gravity-well"), Herb("meadowmint"), Herb("redcap-berry"), Herb("old-growth-amber"), Herb("imp-horn")]), SheetHeroes.Look("human"));
            s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
            s.H.Frame();
            s.H.Click(s.Q("#inventory-modal [data-item-filter=\"consumable\"]"));
            s.H.Click(s.Q($"#owned-items-list [data-item-id=\"{Flask("potion-of-ultimate-mana")}\"] .spell-select-button"));
            s.H.Wait(1);
            return Paint(s.Document, surfaces, width, height, s.H.Image);
        });
    }
}
