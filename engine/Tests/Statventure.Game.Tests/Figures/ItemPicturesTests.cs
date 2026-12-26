using System.Collections.Concurrent;
using System.Numerics;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Looks;
using Statventure.Game.Figures;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Render3D;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.UI;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The item pictures' test data (GM3 step 14): the game's packs, with the engine's stand-in item models at
/// <c>models/test/&lt;name&gt;</c> as records over them. The six fit bodies are the packs' own at
/// <see cref="ItemPictures.MannequinFolder"/> (<c>models-mannequins.pak</c> since step 18's batch 2a, GM3-P50; records over
/// the packs from <c>Assets/Models/anime/mannequins</c> before).
/// </summary>
sealed class ItemPictureData : IDisposable
{
    static readonly string Models = Path.Combine(RaceOracle.Engine, "Tests", "Statventure.Tests", "Data", "Models");
    static readonly ConcurrentDictionary<string, byte[]> Binary = new();

    /// <summary>The stand-ins the samples are made of.</summary>
    public static readonly IReadOnlyList<string> StandIns =
    [
        "composite-blade", "composite-guard", "composite-handle", "composite-glyph", "composite-limbs", "composite-grip", "composite-string",
        "composite-arrow", "composite-shield", "composite-breastplate", "new-style-item",
    ];

    /// <summary>Model files as records, each read once for the whole run.</summary>
    sealed class Records(IReadOnlyDictionary<string, string> files) : IMountEntries
    {
        public IEnumerable<string> Paths => files.Keys;

        public bool IsRecord(string path) => true;

        public byte[] Read(string path) => (byte[])Binary.GetOrAdd(files[path], file => RecordSerializer.ToBinary(ModelData.Load(file))).Clone();
    }

    public ItemPictureData()
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in StandIns)
            files[$"models/test/{name}"] = Path.Combine(Models, name + ".glb");
        Data = new VirtualFileSystem([.. Statventure.Core.Application.GamePackFiles(TestPaths.Packs).Select(Mount.Pack),
            Mount.Custom("the item pictures' test models", new Records(files))]);
    }

    public VirtualFileSystem Data { get; }

    public void Dispose() => Data.Dispose();
}

/// <summary>The item pictures' samples: a stand-in of each kind, in the stand-in tones (<see cref="StandInTones"/>).</summary>
static class ItemPictureSamples
{
    static ForgeTables Tables => StandInTones.Tables;

    /// <summary>The stand-in table: the sword's and the bow's parts by their roles' stand-ins (a part's name's shape, since
    /// GM3 step 18 the families' names), the arrow's.</summary>
    static readonly ItemModels StandIns = new(name => name.Split('/') switch
    {
        [_, "arrow", _] => "models/test/composite-arrow",
        [_, _, var shape, ..] => shape switch
        {
            "long-blade" => "models/test/composite-blade", "crossguard" => "models/test/composite-guard", "short-handle" => "models/test/composite-handle",
            "long-limb" => "models/test/composite-limbs", "reinforcement" => "models/test/composite-grip", "light-string" => "models/test/composite-string",
            _ => null,
        },
        _ => null,
    }, _ => "models/test/composite-glyph");

    static FigureItem Weapon(ForgeSpec spec, string socket) =>
        ItemFigures.Weapon(Tables, Assert.IsType<ForgeWeaponItem>(ItemFigureTests.Rules.BuildItem(spec)), socket, StandIns);

    /// <summary>Step 11's sword: three parts by three makers and two runes' glyphs (rare).</summary>
    public static ItemPicture Sword => new(ItemPictureKind.Weapon) { Item = Weapon(ItemFigureTests.Sword, "socket.hand.R") };

    /// <summary>Step 11's longbow: its limbs, grip and string (the arrow, drawn only on the string, left out).</summary>
    public static ItemPicture Bow => new(ItemPictureKind.Bow) { Item = Weapon(ItemFigureTests.Bow, "socket.hand.L") };

    /// <summary>The stand-in shield: an oak board with Roundtable's trim, a cinder rune's glyph above its boss.</summary>
    public static ItemPicture Shield => new(ItemPictureKind.Shield)
    {
        Item = new FigureItem("models/test/composite-shield", "socket.shield.L")
        {
            Palette = ItemPalettes.Part(Tables.Materials["oakwood"], Tables.Makers["roundtable"], Tables.Materials["iron"], "rare"),
            Parts = [new FigureItemPart("models/test/composite-glyph", "rune.1") { Palette = ItemPalettes.Glyph(Tables.Runes["cinder"]) }],
        },
    };

    /// <summary>Step 6's sceptre in its own colours as an artifact (made standing on glTF's +Y: turned into the item's frame).</summary>
    public static ItemPicture Sceptre => new(ItemPictureKind.Goods)
    {
        Item = new FigureItem("models/test/new-style-item", "socket.hand.R") { Palette = new Palette { NewStyle = true } },
        Frame = Matrix4x4.CreateRotationX(-MathF.PI / 2),
    };

    /// <summary>The stand-in breastplate made on the fit woman, in Dwarven steel (epic), on her mannequin.</summary>
    public static ItemPicture Breastplate => new(ItemPictureKind.Armour)
    {
        Garments = [("models/test/composite-breastplate", ItemPalettes.Part(Tables.Materials["steel"], Tables.Makers["dwarven"], Tables.Materials["iron"], "epic"))],
        Mannequin = $"{ItemPictures.MannequinFolder}/human-female-average",
    };

    public static IReadOnlyList<(string Name, ItemPicture Picture, string Rarity)> All =>
        [("sword", Sword, "rare"), ("bow", Bow, "uncommon"), ("shield", Shield, "rare"), ("sceptre", Sceptre, "legendary"), ("breastplate", Breastplate, "epic")];

    /// <summary>The details' box of each kind (inventory.css: a weapon lying 420 × 112, a bow 150 tall, armour and shields 156, goods 220 × 128).</summary>
    public static (int Width, int Height) LargeBox(ItemPictureKind kind) => kind switch
    {
        ItemPictureKind.Weapon => (420, 112),
        ItemPictureKind.Bow => (420, 150),
        ItemPictureKind.Shield or ItemPictureKind.Armour => (420, 156),
        _ => (220, 128),
    };
}

/// <summary>
/// The item pictures (GM3 step 14; Q6–Q8, GM3-P19, GM3-P20; Docs/Game/Arms.md, "The item pictures"): each kind's pose,
/// its framing in the boxes the screens give it, the stills the very pictures of their scenes in a view, the details' live
/// view rocking and pausing, the mannequin, the models' shelf, what can't be made, and the memory given back.
/// </summary>
[Collection("GPU")]
public class ItemPicturesTests(GpuFixture gpu)
{
    static Vector3 Picture(ItemPictureKind kind, ItemPictureSize size, Vector3 v) => Vector3.Normalize(Vector3.TransformNormal(v, ItemPictureRules.PoseOf(kind, size).Placement));

    static float Degrees(float radians) => radians * 180 / MathF.PI;

    /// <summary>
    /// Each kind's pose (GM3-P20; the user's Q140–Q144): in a still a weapon's and a bow's length (its frame's −Z) rises at
    /// 45° to the right, its flat (+X) toward the viewer turned 30° about the length; a shield and goods upright, their face
    /// turned 30° toward the picture's left; armour from the front. In the details a weapon and a bow lie to the right, the
    /// flat tilted 15° up, rocking about the length; the others upright from the front, rocking about the upright; ±30° each
    /// way over 8 s, a sine.
    /// </summary>
    [Fact]
    public void EachKindHasItsPose()
    {
        foreach (var kind in new[] { ItemPictureKind.Weapon, ItemPictureKind.Bow })
        {
            var along = Picture(kind, ItemPictureSize.Small, -Vector3.UnitZ);
            Assert.Equal(45, Degrees(MathF.Atan2(along.Y, along.X)), 3);
            Assert.Equal(0, along.Z, 4);
            Assert.Equal(30, Degrees(MathF.Acos(Picture(kind, ItemPictureSize.Small, Vector3.UnitX).Z)), 3);
        }
        foreach (var kind in new[] { ItemPictureKind.Shield, ItemPictureKind.Goods })
        {
            Assert.True(Vector3.Distance(Vector3.UnitY, Picture(kind, ItemPictureSize.Small, -Vector3.UnitZ)) < 1e-5f);
            var face = Picture(kind, ItemPictureSize.Small, Vector3.UnitX);
            Assert.True(Vector3.Distance(face, new Vector3(-0.5f, 0, MathF.Sqrt(3) / 2)) < 1e-5f, $"{kind}: {face}");
            Assert.True(Vector3.Distance(Vector3.UnitY, Picture(kind, ItemPictureSize.Large, -Vector3.UnitZ)) < 1e-5f);
            Assert.True(Vector3.Distance(Vector3.UnitZ, Picture(kind, ItemPictureSize.Large, Vector3.UnitX)) < 1e-5f);
        }
        // Armour: the body's front (glTF's +Z) toward the viewer, its up up.
        foreach (var size in Enum.GetValues<ItemPictureSize>())
            Assert.Equal(Matrix4x4.Identity, ItemPictureRules.PoseOf(ItemPictureKind.Armour, size).Placement);
        foreach (var kind in new[] { ItemPictureKind.Weapon, ItemPictureKind.Bow })
        {
            var lying = Picture(kind, ItemPictureSize.Large, -Vector3.UnitZ);
            Assert.True(Vector3.Distance(lying, Vector3.UnitX) < 1e-5f, $"{kind}: {lying}");
            Assert.Equal(15, Degrees(MathF.Asin(Picture(kind, ItemPictureSize.Large, Vector3.UnitX).Y)), 3);
            // The edge (or the bow's back, its arrow's way) downward: the bow's string up.
            Assert.True(Picture(kind, ItemPictureSize.Large, Vector3.UnitY).Y < -0.96f);
        }
        foreach (var kind in Enum.GetValues<ItemPictureKind>())
        {
            var (small, large) = (ItemPictureRules.PoseOf(kind, ItemPictureSize.Small), ItemPictureRules.PoseOf(kind, ItemPictureSize.Large));
            Assert.Equal((0f, 0.0, false), (small.Sway, small.AngleAt(3), small.Moves));
            var lies = kind is ItemPictureKind.Weapon or ItemPictureKind.Bow;
            Assert.Equal((lies ? Vector3.UnitX : Vector3.UnitY, 30f, 8f, true), (large.Axis, large.Sway, large.Seconds, large.Moves));
            foreach (var (seconds, angle) in new[] { (0.0, 0.0), (2, 30), (4, 0), (6, -30), (8, 0), (1, 30 * Math.Sqrt(0.5)) })
                Assert.Equal(angle, large.AngleAt(seconds), 9);
        }
    }

    /// <summary>
    /// The framing: every point of the item (the whole sway's in the details) inside its box with the margin clear, and the
    /// item as large as that allows (touching the margin), at the rows' and slots' sizes and each kind's details box, at 1
    /// and 1.65; an armour piece in the details framed on itself, the mannequin round it cut by the box.
    /// </summary>
    [Fact]
    public void EachPictureFillsItsBoxWithItsMarginClear()
    {
        using var data = new ItemPictureData();
        using var pictures = new ItemPictures(gpu.Device, () => data.Data);
        foreach (var (name, picture, _) in ItemPictureSamples.All)
            foreach (var size in Enum.GetValues<ItemPictureSize>())
            {
                using var scene = pictures.LiveScene(data.Data, picture, size);
                var boxes = size == ItemPictureSize.Small ? [(64, 64), (48, 48), (44, 44)] : new[] { ItemPictureSamples.LargeBox(picture.Kind) };
                var margin = size == ItemPictureSize.Small ? ItemPictureRules.SmallMargin : ItemPictureRules.LargeMargin;
                foreach (var scale in new[] { 1f, 1.65f })
                    foreach (var (bw, bh) in boxes)
                    {
                        var (w, h) = ((int)MathF.Round(bw * scale), (int)MathF.Round(bh * scale));
                        var camera = scene.CameraFor(w, h);
                        var transform = camera.ViewProjection(w / (float)h);
                        float reach = 0;
                        foreach (var point in scene.Points)
                        {
                            var clip = Vector4.Transform(new Vector4(point, 1), transform);
                            var (x, y) = (clip.X / clip.W, clip.Y / clip.W);
                            Assert.True(MathF.Abs(x) <= 1 - 2 * margin + 1e-4f && MathF.Abs(y) <= 1 - 2 * margin + 1e-4f, $"{name} {size} at {w} × {h}: {point} at ({x}, {y})");
                            Assert.True(clip.W > camera.Near && clip.W < camera.Far);
                            reach = MathF.Max(reach, MathF.Max(MathF.Abs(x), MathF.Abs(y)));
                        }
                        Assert.True(reach > (1 - 2 * margin) * 0.97f, $"{name} {size} at {w} × {h}: reaches {reach} of {1 - 2 * margin}");
                        foreach (var point in scene.Drawn)
                        {
                            var depth = Vector3.Transform(point, camera.View).Z;
                            Assert.True(-depth > camera.Near && -depth < camera.Far, $"{name} {size}: {point} cut by the near or far plane");
                        }
                    }
                if (picture.Kind == ItemPictureKind.Armour && size == ItemPictureSize.Large)
                    Assert.True(scene.Drawn.Count > scene.Points.Count, "the mannequin drawn round the piece");
                else
                    Assert.Same(scene.Points, scene.Drawn);
            }
    }

    /// <summary>One frame: <paramref name="update"/> run in it, then waited for.</summary>
    void Frame(Action<Frame> update)
    {
        var frame = gpu.Device.BeginFrame();
        update(frame);
        gpu.Device.EndFrame(frame);
        gpu.Device.WaitIdle();
    }

    /// <summary>
    /// A still is its scene's picture in a view of its own, pixel for pixel (the same renderer's steps, its light, camera and
    /// style, on no ground), each kind at a row's size at 1 and 1.65, all drawn in one frame.
    /// </summary>
    [Fact]
    public void AStillIsItsSceneInAView()
    {
        using var data = new ItemPictureData();
        using var pictures = new ItemPictures(gpu.Device, () => data.Data, new StillPictures(gpu.Device) { PerFrame = 100 });
        var shown = new List<(StillPicture Still, ItemPicture Picture, int Size, float Scale)>();
        foreach (var scale in new[] { 1f, 1.65f })
            foreach (var (name, picture, _) in ItemPictureSamples.All)
                shown.Add((pictures.Still(name, picture), picture, (int)MathF.Round(64 * scale), scale));
        Frame(frame =>
        {
            foreach (var (still, _, size, scale) in shown)
                still.Update(frame, size, size, scale, true);
        });
        foreach (var (still, picture, size, scale) in shown)
        {
            using var scene = pictures.LiveScene(data.Data, picture, ItemPictureSize.Small);
            using var view = new View3D(gpu.Device) { Background = null };
            scene.Show(view, size, size, 0);
            Frame(frame => view.Update(frame, size, size, scale));
            var expected = view.Picture!.ReadPixels();
            var actual = pictures.Stills.PictureOf(still.Key, size, size, scale)!.ReadPixels();
            Assert.True(expected.AsSpan().SequenceEqual(actual), $"{still.Key} at {size}: the still isn't its scene's picture");
            // The item is drawn: opaque pixels, and transparent ones round it.
            var alphas = Enumerable.Range(0, actual.Length / 4).Select(i => actual[i * 4 + 3]).ToList();
            Assert.True(alphas.Count(a => a > 0) > 2 * size && alphas.Count(a => a == 0) > size * size / 3, $"{still.Key} at {size}");
        }
        foreach (var (still, _, _, _) in shown)
            still.Dispose();
    }

    /// <summary>A document with a surface for each of the details' boxes, laid out at <paramref name="scale"/>.</summary>
    static (UiDocument Document, SurfaceViews Views) Details(float scale, params (int Width, int Height)[] boxes)
    {
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(460 * scale, 200 * boxes.Length * scale);
        document.SetZoom(scale, 1);
        document.AddStylesheet("body { margin: 0 } surface { display: block; margin-bottom: 8px }", "details");
        Markup.SetInnerHtml(document.Body, string.Concat(boxes.Select((b, i) => $"<surface id=s{i} style='width: {b.Width}px; height: {b.Height}px'></surface>")));
        document.Update(0);
        return (document, new SurfaceViews(document));
    }

    /// <summary>
    /// The details' live view (Q7): its kind's large pose at its moment, the very picture of its scene in a view at that
    /// moment; framed again at a new size; rocking with the document's frames, drawn only in view; off the frames while the
    /// document is hidden and going on where it stopped; the same picture shown again changes nothing; another takes its
    /// place; let go, nothing shows.
    /// </summary>
    [Fact]
    public void TheDetailsViewRocksWithTheFramesAndIsItsSceneAtItsMoment()
    {
        using var data = new ItemPictureData();
        using var pictures = new ItemPictures(gpu.Device, () => data.Data);
        const float Scale = 1.65f;
        var (document, views) = Details(Scale, (420, 112), (420, 156));
        var (lying, armour) = (document.GetElementById("s0")!, document.GetElementById("s1")!);
        using var shown = new ItemPictureViews(pictures, views, document, () => data.Data);
        shown.ShowLarge(lying, "sword", ItemPictureSamples.Sword);
        shown.ShowLarge(armour, "breastplate", ItemPictureSamples.Breastplate);
        var live = shown.LiveIn(lying)!;
        Assert.True(live.Running);
        // The same picture again: the same view.
        shown.ShowLarge(lying, "sword", ItemPictureSamples.Sword);
        Assert.Same(live, shown.LiveIn(lying));
        foreach (var (surface, picture, seconds) in new[] { (lying, ItemPictureSamples.Sword, 2.5), (armour, ItemPictureSamples.Breastplate, 6.0) })
        {
            var view = shown.LiveIn(surface)!;
            view.Seek(seconds);
            Frame(views.Update);
            var (w, h) = ((int)MathF.Round(surface.Box!.ContentWidth), (int)MathF.Round(surface.Box.ContentHeight));
            Assert.Equal((w, h), view.Size);
            using var scene = pictures.LiveScene(data.Data, picture, ItemPictureSize.Large);
            using var expected = new View3D(gpu.Device) { Background = null };
            scene.Show(expected, w, h, seconds);
            Frame(frame => expected.Update(frame, w, h, Scale));
            Assert.True(expected.Picture!.ReadPixels().AsSpan().SequenceEqual(view.View.Picture!.ReadPixels()), $"{picture.Kind} at {seconds} s");
        }
        // A new size: framed again for it.
        lying.SetAttribute("style", "width: 300px; height: 112px");
        document.UpdateLayout();
        Frame(views.Update);
        var narrow = ((int)MathF.Round(lying.Box!.ContentWidth), (int)MathF.Round(lying.Box.ContentHeight));
        Assert.Equal(narrow, live.Size);
        using (var scene = pictures.LiveScene(data.Data, ItemPictureSamples.Sword, ItemPictureSize.Large))
            Assert.Equal(scene.CameraFor(narrow.Item1, narrow.Item2).Position, live.View.Camera.Position);
        lying.SetAttribute("style", "width: 420px; height: 112px");
        document.UpdateLayout();
        // The frames rock it: 2 s on, its quarter of a sway.
        live.Seek(0);
        Frame(views.Update);
        var still = live.View.RenderCount;
        document.Update(1);
        document.Update(3);
        Assert.Equal(2, live.Seconds, 9);
        Frame(views.Update);
        Assert.Equal(still + 1, live.View.RenderCount);
        // Hidden: off the frames; shown again it goes on from where it stopped.
        document.SetHidden(true);
        Assert.False(live.Running);
        document.SetHidden(false);
        Assert.True(live.Running);
        document.Update(10);
        document.Update(10.5);
        Assert.Equal(2.5, live.Seconds, 9);
        // Out of view: not drawn, its clock going on.
        armour.SetAttribute("style", "width: 420px; height: 156px; margin-top: 2000px");
        document.Update(11);
        var armourView = shown.LiveIn(armour)!;
        var drawn = armourView.View.RenderCount;
        document.Update(11.5);
        Frame(views.Update);
        Assert.Equal(drawn, armourView.View.RenderCount);
        // Another picture in its place; then let go.
        shown.ShowLarge(lying, "bow", ItemPictureSamples.Bow);
        Assert.NotSame(live, shown.LiveIn(lying));
        shown.Hide(lying);
        Assert.Null(shown.LiveIn(lying));
        Assert.Null(views.Texture(lying));
    }
}

/// <summary>
/// The item pictures' mannequin, their models' shelf, what can't be made and the memory (GM3 step 14; Q8, GM3-P19).
/// </summary>
[Collection("GPU")]
public class ItemPictureMemoryTests(GpuFixture gpu)
{
    long Allocated()
    {
        gpu.Device.WaitIdle();
        gpu.Device.Collect();
        Brutal.VulkanApi.Vma.VmaAllocatorEx.CalculateStatistics(gpu.Device.Allocator, out var statistics);
        return (long)statistics.Total.Statistics.AllocationBytes;
    }

    void Frame(Action<Frame> update)
    {
        var frame = gpu.Device.BeginFrame();
        update(frame);
        gpu.Device.EndFrame(frame);
        gpu.Device.WaitIdle();
    }

    /// <summary>
    /// The mannequin an armour piece is shown on (Q8): the human fit body of the wearer's sex and build (the look's body's
    /// build; average when the data hasn't the body), the average man's without a wearer.
    /// </summary>
    [Fact]
    public void TheMannequinIsTheWearersSexAndBuild()
    {
        using var data = new ItemPictureData();
        var bodies = LookData.BodiesIn(data.Data);
        var look = LookData.Load(data.Data).Presets.Values.First(p => p.Look.Sex == LookNames.Female).Look;
        Assert.Equal("models/anime/mannequins/human-male-average", ItemPictures.MannequinOf(data.Data, null));
        foreach (var build in new[] { "slender", "average", "strong" })
        {
            var body = bodies.First(b => b.Value.Sex == LookNames.Female && b.Value.Build == build).Key;
            Assert.Equal($"models/anime/mannequins/human-female-{build}", ItemPictures.MannequinOf(data.Data, look with { Body = body }));
        }
        var strongMan = bodies.First(b => b.Value.Sex == LookNames.Male && b.Value.Build == "strong").Key;
        Assert.Equal("models/anime/mannequins/human-male-strong", ItemPictures.MannequinOf(data.Data, look with { Sex = LookNames.Male, Body = strongMan }));
        Assert.Equal("models/anime/mannequins/human-female-average", ItemPictures.MannequinOf(data.Data, look with { Body = "nobody" }));
        // Each names a body the data has (the six fit bodies).
        foreach (var sex in new[] { LookNames.Male, LookNames.Female })
            foreach (var build in new[] { "slender", "average", "strong" })
                Assert.True(data.Data.Exists($"{ItemPictures.MannequinFolder}/human-{sex}-{build}"));
    }

    /// <summary>
    /// An armour piece's still is the piece alone as fitted to the mannequin; the details show the mannequin wearing it (in
    /// GM3-P46's tone, at rest), framed on the piece: the mannequin's draw items are the difference, one group with it.
    /// </summary>
    [Fact]
    public void AnArmourPieceIsAloneInItsStillsAndWornInTheDetails()
    {
        using var data = new ItemPictureData();
        using var pictures = new ItemPictures(gpu.Device, () => data.Data);
        var picture = ItemPictureSamples.Breastplate;
        using var small = pictures.LiveScene(data.Data, picture, ItemPictureSize.Small);
        using var large = pictures.LiveScene(data.Data, picture, ItemPictureSize.Large);
        var (alone, worn) = (small.ItemsAt(0), large.ItemsAt(0));
        var body = pictures.Shelf.Rent(data.Data, picture.Mannequin!);
        var bodyItems = new List<DrawItem>();
        body.Draw(bodyItems, Matrix4x4.Identity, ItemPictures.MannequinPalette());
        pictures.Shelf.Return(body);
        Assert.True(bodyItems.Count > 0 && alone.Count > 0);
        Assert.Equal(alone.Count + bodyItems.Count, worn.Count);
        Assert.Equal(bodyItems.Select(i => (i.Mesh, i.Color)), worn.Where(i => !alone.Any(a => a.Mesh == i.Mesh)).Select(i => (i.Mesh, i.Color)));
        Assert.Single(worn.Select(i => i.Group).Distinct());
        Assert.All(worn, i => Assert.True(i.NewStyle));
        // Framed on the piece: the mannequin drawn round what is framed.
        Assert.True(large.Drawn.Count > large.Points.Count);
    }

    /// <summary>
    /// The mannequin's pieces a garment hides (GM3 step 18, batch 2c: the garment's record's <c>hides</c>; the mannequin's top
    /// and shorts nodes of their own) are left out of the details: neither drawn nor among the points drawn round the piece,
    /// everything else as before; a piece the mannequin hasn't refuses the picture.
    /// </summary>
    [Fact]
    public void TheMannequinsPiecesAGarmentHidesAreLeftOut()
    {
        using var data = new ItemPictureData();
        using var pictures = new ItemPictures(gpu.Device, () => data.Data);
        var picture = ItemPictureSamples.Breastplate;
        var mannequin = pictures.Shelf.Rent(data.Data, picture.Mannequin!);
        var body = mannequin.Data;
        pictures.Shelf.Return(mannequin);
        int Part(string name) => body.Nodes.ToList().FindIndex(n => n.Name == name && n.Mesh >= 0) + 1;
        int Vertices(string name) => body.Meshes[body.Nodes[Part(name) - 1].Mesh].Primitives.Sum(p => p.Positions.Length);
        Assert.True(Part("top") > 0 && Part("shorts") > 0);
        using var whole = pictures.LiveScene(data.Data, picture, ItemPictureSize.Large);
        using var open = pictures.LiveScene(data.Data, picture with { Hides = ["top"] }, ItemPictureSize.Large);
        using var bare = pictures.LiveScene(data.Data, picture with { Hides = ["shorts", "top"] }, ItemPictureSize.Large);
        var all = whole.ItemsAt(0);
        Assert.Contains(all, i => i.Part == Part("top"));
        Assert.Equal(all.Where(i => i.Part != Part("top")).Select(i => (i.Mesh, i.Color)), open.ItemsAt(0).Select(i => (i.Mesh, i.Color)));
        Assert.Equal(all.Where(i => i.Part != Part("top") && i.Part != Part("shorts")).Select(i => i.Mesh), bare.ItemsAt(0).Select(i => i.Mesh));
        // The sway's thirteen moments of each point drawn; the framed points (the piece's) the same.
        Assert.Equal(whole.Drawn.Count - 13 * Vertices("top"), open.Drawn.Count);
        Assert.Equal(whole.Drawn.Count - 13 * (Vertices("top") + Vertices("shorts")), bare.Drawn.Count);
        Assert.Equal(whole.Points, open.Points);
        Assert.Contains("has no piece cape to leave out",
            Assert.Throws<ArgumentException>(() => pictures.LiveScene(data.Data, picture with { Hides = ["cape"] }, ItemPictureSize.Large)).Message);
    }

    /// <summary>
    /// The models' shelf: a model read once and shared by every scene that rents it; given back, kept up to its bound (the
    /// least recently used going first), never one still rented, one given back too often changing nothing; another data
    /// starts afresh, the old one's models freed as their scenes give them back; everything given back to the device when
    /// it goes.
    /// </summary>
    [Fact]
    public void TheModelsAreReadOnceSharedAndKeptBounded()
    {
        using var data = new ItemPictureData();
        using var other = new ItemPictureData();
        var baseline = Allocated();
        var shelf = new ModelShelf(gpu.Device) { Bound = 2 };
        string[] paths = ["models/test/composite-blade", "models/test/composite-guard", "models/test/composite-handle", "models/test/composite-glyph"];
        var a = shelf.Rent(data.Data, paths[0]);
        Assert.Same(a, shelf.Rent(data.Data, paths[0]));
        Assert.Equal((1, 1, 2), (shelf.Loads, shelf.Count, shelf.Rented));
        shelf.Return(a);
        shelf.Return(a);
        Assert.Equal((1, 0), (shelf.Count, shelf.Rented));
        // Given back once too often: nothing more.
        shelf.Return(a);
        Assert.Equal((1, 0), (shelf.Count, shelf.Rented));
        // Three more rented and given back, the first held all along: two kept unrented, the oldest freed.
        var held = shelf.Rent(data.Data, paths[3]);
        foreach (var path in paths[..3])
            shelf.Return(shelf.Rent(data.Data, path));
        Assert.Equal(3, shelf.Count);
        Assert.Equal(4, shelf.Loads);
        // The blade (used before the guard and the handle) went: read again.
        shelf.Return(shelf.Rent(data.Data, paths[0]));
        Assert.Equal(5, shelf.Loads);
        // Another data: its own models; the old data's held one goes when given back.
        var fresh = shelf.Rent(other.Data, paths[0]);
        Assert.NotSame(a, fresh);
        Assert.Equal((2, 6), (shelf.Count, shelf.Loads));
        shelf.Return(held);
        Assert.Equal((1, 1), (shelf.Count, shelf.Rented));
        shelf.Return(fresh);
        shelf.Dispose();
        Assert.Equal(0, shelf.Count);
        var left = Allocated() - baseline;
        Assert.True(left == 0, $"{left / 1024.0:F0} KiB not given back");
    }

    /// <summary>
    /// A picture that can't be made (a model the data hasn't, an armour piece without its mannequin) leaves its box empty: the
    /// still is asked once, draws nothing and never again; the details show nothing; whatever its scene rented is given back.
    /// </summary>
    [Fact]
    public void APictureThatCantBeMadeLeavesItsBoxEmpty()
    {
        using var data = new ItemPictureData();
        using var pictures = new ItemPictures(gpu.Device, () => data.Data);
        var missing = ItemPictureSamples.Sword with { Item = ItemPictureSamples.Sword.Item! with { Model = "models/test/nothing" } };
        var missingPart = ItemPictureSamples.Shield with
        {
            Item = ItemPictureSamples.Shield.Item! with { Parts = [ItemPictureSamples.Shield.Item!.Parts[0] with { Join = "join.nowhere" }] },
        };
        var bare = ItemPictureSamples.Breastplate with { Mannequin = null };
        var stills = new[] { missing, missingPart, bare }.Select((p, i) => pictures.Still(i, p)).ToList();
        for (var frame = 0; frame < 3; frame++)
            Frame(f =>
            {
                foreach (var still in stills)
                    still.Update(f, 64, 64, 1, true);
            });
        Assert.All(stills, s => Assert.True(s.Refused && s.Texture is null));
        Assert.Equal(0, pictures.Stills.DrawCount);
        Assert.Equal(0, pictures.Shelf.Rented);
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(500, 400);
        Markup.SetInnerHtml(document.Body, "<surface id=large style='display: block; width: 420px; height: 112px'></surface>");
        document.Update(0);
        var views = new SurfaceViews(document);
        using var shown = new ItemPictureViews(pictures, views, document, () => data.Data);
        var surface = document.GetElementById("large")!;
        foreach (var picture in new[] { missing, missingPart, bare })
        {
            shown.ShowLarge(surface, picture.Kind, picture);
            Assert.Null(shown.LiveIn(surface));
            Assert.Null(views.PictureOf(surface));
        }
        Assert.Equal(0, pictures.Shelf.Rented);
        foreach (var still in stills)
            still.Dispose();
    }

    /// <summary>
    /// The memory (GM3-P19): the stills in their cache, the details' views and the models, all given back to the device when
    /// the surfaces let them go and the pictures go: the stills' renderer, targets and shadow map once the last still is let
    /// go, a live view's own view and target when its surface is, the models with the pictures; every round alike. The same
    /// item shown again in its surface keeps its still.
    /// </summary>
    [Fact]
    public void EverythingIsGivenBackWhenTheSurfacesLetGo()
    {
        using var data = new ItemPictureData();
        // Once first: the pipelines and the frames' upload buffers stay the device's.
        using (var first = new ItemPictures(gpu.Device, () => data.Data))
        {
            var still = first.Still("warm", ItemPictureSamples.Sword);
            Frame(f => still.Update(f, 64, 64, 1, true));
            still.Dispose();
        }
        var baseline = Allocated();
        for (var round = 0; round < 3; round++)
        {
            var pictures = new ItemPictures(gpu.Device, () => data.Data, new StillPictures(gpu.Device) { PerFrame = 100 });
            var document = new UiDocument(TestFonts.Library);
            document.SetViewport(900, 1200);
            document.AddStylesheet("body { margin: 0 } surface { display: block; width: 64px; height: 64px } .large { width: 420px; height: 156px }", "memory");
            Markup.SetInnerHtml(document.Body, string.Concat(ItemPictureSamples.All.Select((_, i) => $"<surface id=s{i}></surface>")) +
                "<surface id=large class=large></surface>");
            document.Update(0);
            var views = new SurfaceViews(document);
            var shown = new ItemPictureViews(pictures, views, document, () => data.Data);
            for (var i = 0; i < ItemPictureSamples.All.Count; i++)
                shown.ShowStill(document.GetElementById($"s{i}")!, ItemPictureSamples.All[i].Name, ItemPictureSamples.All[i].Picture);
            shown.ShowLarge(document.GetElementById("large")!, "breastplate", ItemPictureSamples.Breastplate);
            Frame(views.Update);
            // The same item again: the same still, not drawn again.
            var first = document.GetElementById("s0")!;
            var still = shown.StillIn(first);
            var drawCount = pictures.Stills.DrawCount;
            shown.ShowStill(first, ItemPictureSamples.All[0].Name, ItemPictureSamples.All[0].Picture);
            Frame(views.Update);
            Assert.Same(still, shown.StillIn(first));
            Assert.Equal(drawCount, pictures.Stills.DrawCount);
            Assert.Equal(ItemPictureSamples.All.Count, pictures.Stills.Count);
            var live = shown.LiveIn(document.GetElementById("large")!)!;
            Assert.NotNull(live.View.Picture);
            var holding = Allocated() - baseline;
            // The stills' own shadow map, their pictures and target, the live view's target, the models.
            Assert.True(holding > RenderTarget3D.OwnShadowSize * RenderTarget3D.OwnShadowSize * 4, $"round {round}: {holding >> 20} MiB held");
            foreach (var surface in shown.Stills.ToList())
                shown.Hide(surface);
            Assert.Equal((0, false), (pictures.Stills.Count, pictures.Stills.HasOwnShadowMap));
            shown.Hide(document.GetElementById("large")!);
            Assert.Equal(0, pictures.Shelf.Rented);
            // The models stay on the shelf (bounded) until the pictures go.
            Assert.True(pictures.Shelf.Count is > 0 and <= ModelShelf.DefaultBound);
            shown.Dispose();
            pictures.Dispose();
            var left = Allocated() - baseline;
            Assert.True(left == 0, $"round {round}: {left / 1024.0:F0} KiB not given back");
        }
    }
}

/// <summary>
/// The pictures for the step's approval (GM3-P20; not a check): with <c>STATVENTURE_ITEM_PICTURES</c> set to a folder, each
/// kind's still in the rows', the slots' and a catalogue row's boxes and each kind's details picture at three moments of its
/// sway, in the screens' own boxes (the game's stylesheets, the dark theme, each item's rarity), at 1 and 1.65, painted by
/// the engine's UI painter into PNGs there.
/// </summary>
[Collection("GPU")]
public class ItemPictureApprovalRenders(GpuFixture gpu)
{
    RgbaImage Paint(UiDocument document, SurfaceViews views, int width, int height)
    {
        using var painter = new Statventure.UI.Paint.UiPainter(document) { SurfaceTexture = views.Texture };
        using var canvas = new Statventure.Canvas.Canvas(gpu.Device);
        using var target = GpuImage.CreateRenderTarget(gpu.Device, width, height);
        // Twice: a still drawn the first frame shows the next (the budget allowing); the details' views rendered.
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

    static UiDocument Document(VirtualFileSystem data, float scale, int width, int height, string body)
    {
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(width * scale, height * scale);
        document.SetZoom(scale, 1);
        document.Root.ToggleClass("dark-mode", true);
        foreach (var sheet in new[] { "ui/styles/game", "ui/styles/inventory", "ui/styles/sheet" })
            document.AddStylesheet(Statventure.UI.Style.Stylesheet.Load(data, sheet));
        document.AddStylesheet("""
            body { margin: 0; padding: 16px; background: var(--paper); color: var(--ink); font: 13px/1.3 Lato, sans-serif; }
            .line { display: flex; align-items: center; gap: 18px; margin-bottom: 14px; }
            .line > span { width: 110px; }
            .box { display: flex; flex-direction: column; align-items: center; gap: 4px; font-size: 11px; color: var(--muted); }
            .inventory-entry { display: flex; }
            .inventory-entry > .item-row-view { margin-left: 0; }
            .catalogue > .item-row-view { width: 44px; height: 44px; flex-basis: 44px; }
            html { overflow: hidden; }
            .wide { width: 64px; height: 64px; }
            .narrow { width: 48px; height: 48px; }
            .details { width: 446px; margin-bottom: 10px; }
            .details .forged-art { margin: 0; }
            .moment { font-size: 11px; color: var(--muted); margin: 2px 0 4px; }
            """, "approval");
        Markup.SetInnerHtml(document.Body, body);
        document.Update(0);
        return document;
    }

    /// <summary>Each kind's still in the rows', the slots' and a catalogue row's boxes, a line a sample.</summary>
    void Stills(VirtualFileSystem data, ItemPictures pictures, float scale, string file, IReadOnlyList<(string Name, ItemPicture Picture, string Rarity)> samples)
    {
        var lines = string.Concat(samples.Select((s, i) =>
            $"<div class='line item-rarity-{s.Rarity}'><span>{s.Name} ({s.Rarity})</span>" +
            $"<div class=box><div class='inventory-entry item-rarity-{s.Rarity}'><surface id=s{i}-row class=item-row-view></surface></div>row 64</div>" +
            $"<div class=box><surface id=s{i}-slot class='equipment-slot-picture wide item-rarity-{s.Rarity}'></surface>slot 64</div>" +
            $"<div class=box><surface id=s{i}-narrow class='equipment-slot-picture narrow item-rarity-{s.Rarity}'></surface>slot 48</div>" +
            $"<div class=box><div class='inventory-entry catalogue item-rarity-{s.Rarity}'><surface id=s{i}-catalogue class=item-row-view></surface></div>catalogue 44</div>" +
            "</div>"));
        var (w, h) = (500, 32 + 96 * samples.Count);
        var document = Document(data, scale, w, h, lines);
        var views = new SurfaceViews(document);
        using var shown = new ItemPictureViews(pictures, views, document, () => data);
        for (var i = 0; i < samples.Count; i++)
            foreach (var box in new[] { "row", "slot", "narrow", "catalogue" })
                shown.ShowStill(document.GetElementById($"s{i}-{box}")!, samples[i].Name, samples[i].Picture);
        ImageFile.SavePng(file, Paint(document, views, (int)(w * scale), (int)(h * scale)));
    }

    /// <summary>A sample's details picture at three moments of its sway: at rest, a quarter (+30°) and three quarters (−30°).</summary>
    void Details(VirtualFileSystem data, ItemPictures pictures, float scale, string file, (string Name, ItemPicture Picture, string Rarity) sample,
        IReadOnlyList<(double Seconds, string Label)>? at = null)
    {
        var (name, picture, rarity) = sample;
        var (_, bh) = ItemPictureSamples.LargeBox(picture.Kind);
        var view = picture.Kind switch
        {
            ItemPictureKind.Weapon => "is-lying", ItemPictureKind.Bow => "is-upright", ItemPictureKind.Goods => "is-goods", _ => "is-armour",
        };
        var moments = at ?? [(0.0, "at rest"), (2.0, "2 s: turned +30°"), (6.0, "6 s: turned −30°")];
        var body = string.Concat(moments.Select((m, i) =>
            $"<div class='details item-rarity-{rarity}'><div class=moment>{name}, {m.Item2}</div>" +
            $"<div class='forged-art{(picture.Kind == ItemPictureKind.Goods ? " goods-art" : "")}'><surface id=m{i} class='item-art-view {view}'></surface></div></div>"));
        var (w, h) = (478, 32 + moments.Count * (bh + 50));
        var document = Document(data, scale, w, h, body);
        var views = new SurfaceViews(document);
        using var shown = new ItemPictureViews(pictures, views, document, () => data);
        for (var i = 0; i < moments.Count; i++)
        {
            var surface = document.GetElementById($"m{i}")!;
            shown.ShowLarge(surface, name, picture);
            shown.LiveIn(surface)!.Seek(moments[i].Item1);
        }
        ImageFile.SavePng(file, Paint(document, views, (int)(w * scale), (int)(h * scale)));
    }

    /// <summary>
    /// Two settings side by side (a column each): each sample's details picture at rest, or with <paramref name="stills"/>
    /// its 48 px slot and 44 px catalogue stills.
    /// </summary>
    RgbaImage Columns(VirtualFileSystem data, (string Label, ItemPictures Pictures)[] columns, float scale,
        IReadOnlyList<(string Name, ItemPicture Picture, string Rarity)> samples, bool stills)
    {
        string Cell(int c, int i, (string Name, ItemPicture Picture, string Rarity) s)
        {
            if (stills)
                return $"<div class=box><surface id=c{c}-s{i}-narrow class='equipment-slot-picture narrow item-rarity-{s.Rarity}'></surface>slot 48</div>" +
                    $"<div class=box><div class='inventory-entry catalogue item-rarity-{s.Rarity}'><surface id=c{c}-s{i}-catalogue class=item-row-view></surface></div>catalogue 44</div>";
            var view = s.Picture.Kind switch { ItemPictureKind.Weapon => "is-lying", ItemPictureKind.Bow => "is-upright", ItemPictureKind.Goods => "is-goods", _ => "is-armour" };
            return $"<div class='details item-rarity-{s.Rarity}'><div class=moment>{s.Name}, at rest</div>" +
                $"<div class=forged-art><surface id=c{c}-s{i}-large class='item-art-view {view}'></surface></div></div>";
        }
        var body = "<div style='display: flex; gap: 24px'>" + string.Concat(columns.Select((column, c) =>
            $"<div><div class=moment style='font-size: 13px; color: var(--ink)'>{column.Label}</div>" +
            string.Concat(samples.Select((s, i) => stills ? $"<div class='line item-rarity-{s.Rarity}'><span>{s.Name}</span>{Cell(c, i, s)}</div>" : Cell(c, i, s))) + "</div>")) + "</div>";
        var (w, h) = stills ? (40 + columns.Length * 330, 48 + 84 * samples.Count) : (40 + columns.Length * 470, 48 + samples.Sum(s => ItemPictureSamples.LargeBox(s.Picture.Kind).Height + 50));
        var document = Document(data, scale, w, h, body);
        var views = new SurfaceViews(document);
        var shown = columns.Select(column => new ItemPictureViews(column.Pictures, views, document, () => data)).ToList();
        try
        {
            for (var c = 0; c < columns.Length; c++)
                for (var i = 0; i < samples.Count; i++)
                {
                    var (name, picture, _) = samples[i];
                    if (stills)
                    {
                        shown[c].ShowStill(document.GetElementById($"c{c}-s{i}-narrow")!, name, picture);
                        shown[c].ShowStill(document.GetElementById($"c{c}-s{i}-catalogue")!, name, picture);
                    }
                    else
                        shown[c].ShowLarge(document.GetElementById($"c{c}-s{i}-large")!, name, picture);
                }
            return Paint(document, views, (int)(w * scale), (int)(h * scale));
        }
        finally
        {
            foreach (var views1 in shown)
                views1.Dispose();
        }
    }

    /// <summary><paramref name="image"/> enlarged <paramref name="times"/> times, each pixel a square of them.</summary>
    static RgbaImage Enlarged(RgbaImage image, int times)
    {
        var (w, h) = (image.Width * times, image.Height * times);
        var pixels = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                Array.Copy(image.Pixels, ((y / times) * image.Width + x / times) * 4, pixels, (y * w + x) * 4, 4);
        return new RgbaImage(w, h, pixels);
    }

    [Fact]
    public void RenderTheApprovalPictures()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_ITEM_PICTURES") is not { Length: > 0 } folder)
            return;
        Directory.CreateDirectory(folder);
        using var data = new ItemPictureData();
        foreach (var scale in new[] { 1f, 1.65f })
        {
            var tag = scale == 1 ? "1x" : "1.65x";
            string File(string name) => Path.Combine(folder, $"{name}-{tag}.png");
            using (var pictures = new ItemPictures(gpu.Device, () => data.Data, new StillPictures(gpu.Device) { PerFrame = 100 }))
                Stills(data.Data, pictures, scale, File("stills"), ItemPictureSamples.All);
            using (var pictures = new ItemPictures(gpu.Device, () => data.Data))
                foreach (var sample in ItemPictureSamples.All)
                    Details(data.Data, pictures, scale, File($"details-{sample.Name}"), sample);
            // The small pictures enlarged three times (nearest neighbour), to see their lines.
            using (var pictures = new ItemPictures(gpu.Device, () => data.Data, new StillPictures(gpu.Device) { PerFrame = 100 }))
                ImageFile.SavePng(File("stills-enlarged"), Enlarged(Columns(data.Data, [("ink 1.0/0.6", pictures)], scale, ItemPictureSamples.All, stills: true), 3));
        }
    }
}

/// <summary>
/// The pictures' cost (GM3 step 14; GM2-P16's rule: measured on the GPU and on lavapipe; not a check): with
/// <c>STATVENTURE_ITEM_PICTURE_COST</c> set to a file, the time a frame takes to draw stills (each kind's at a row's size at
/// 1.65, one to twelve a frame), a frame of the details' live view rocking (each kind's box at 1.65), and the device memory
/// each holds, written there.
/// </summary>
[Collection("GPU")]
public class ItemPictureCost(GpuFixture gpu)
{
    long Allocated()
    {
        gpu.Device.WaitIdle();
        gpu.Device.Collect();
        Brutal.VulkanApi.Vma.VmaAllocatorEx.CalculateStatistics(gpu.Device.Allocator, out var statistics);
        return (long)statistics.Total.Statistics.AllocationBytes;
    }

    /// <summary>The milliseconds a frame running <paramref name="update"/> takes, waited for (the median of <paramref name="rounds"/>).</summary>
    double Time(Action<Frame> update, int rounds = 7)
    {
        var times = new List<double>();
        for (var round = 0; round < rounds; round++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var frame = gpu.Device.BeginFrame();
            update(frame);
            gpu.Device.EndFrame(frame);
            gpu.Device.WaitIdle();
            times.Add(watch.Elapsed.TotalMilliseconds);
        }
        times.Sort();
        return times[times.Count / 2];
    }

    [Fact]
    public void MeasureThePicturesCost()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_ITEM_PICTURE_COST") is not { Length: > 0 } file)
            return;
        using var data = new ItemPictureData();
        var lines = new List<string> { $"device: {gpu.Device.Name}" };
        var empty = Time(_ => { });
        lines.Add($"an empty frame: {empty:F2} ms");
        const int Size = 106;
        const float Scale = 1.65f;
        // Warm: the pipelines made once.
        using (var warm = new ItemPictures(gpu.Device, () => data.Data, new StillPictures(gpu.Device) { PerFrame = 100 }))
            foreach (var (name, picture, _) in ItemPictureSamples.All)
            {
                using var still = warm.Still(name, picture);
                Time(f => still.Update(f, Size, Size, Scale, true), 1);
            }
        foreach (var (name, picture, _) in ItemPictureSamples.All)
            foreach (var count in new[] { 1, 6, 12 })
            {
                var times = new List<double>();
                for (var round = 0; round < 5; round++)
                {
                    using var pictures = new ItemPictures(gpu.Device, () => data.Data, new StillPictures(gpu.Device) { PerFrame = 100 });
                    // The models read and on the shelf first (a list's items share their parts): the frame draws.
                    using (var scene = pictures.LiveScene(data.Data, picture, ItemPictureSize.Small)) { }
                    var stills = Enumerable.Range(0, count).Select(i => pictures.Still((name, i), picture)).ToList();
                    times.Add(Time(f =>
                    {
                        foreach (var still in stills)
                            still.Update(f, Size, Size, Scale, true);
                    }, 1));
                    foreach (var still in stills)
                        still.Dispose();
                }
                times.Sort();
                lines.Add($"{count} {name} stills ({Size} px at {Scale}) in a frame: {times[2]:F2} ms ({(times[2] - empty) / count:F2} ms each over an empty frame)");
            }
        // A drawn still a frame: nothing.
        using (var pictures = new ItemPictures(gpu.Device, () => data.Data, new StillPictures(gpu.Device) { PerFrame = 100 }))
        {
            var stills = ItemPictureSamples.All.Select(s => pictures.Still(s.Name, s.Picture)).ToList();
            Time(f => stills.ForEach(s => s.Update(f, Size, Size, Scale, true)), 1);
            lines.Add($"five drawn stills a frame after: {Time(f => stills.ForEach(s => s.Update(f, Size, Size, Scale, true))):F2} ms");
            stills.ForEach(s => s.Dispose());
        }
        // The details' live view, rocking: a frame of it at each kind's box at 1.65.
        foreach (var (name, picture, _) in ItemPictureSamples.All)
        {
            var (bw, bh) = ItemPictureSamples.LargeBox(picture.Kind);
            var (w, h) = ((int)MathF.Round(bw * Scale), (int)MathF.Round(bh * Scale));
            using var pictures = new ItemPictures(gpu.Device, () => data.Data);
            using var scene = pictures.LiveScene(data.Data, picture, ItemPictureSize.Large);
            var before = Allocated();
            var view = new View3D(gpu.Device) { Background = null };
            scene.Show(view, w, h, 0);
            var seconds = 0.0;
            Time(f => view.Update(f, w, h, Scale), 1);
            var time = Time(f =>
            {
                seconds += 1 / 60.0;
                view.Items = scene.ItemsAt(seconds);
                view.Update(f, w, h, Scale);
            }, 15);
            var held = Allocated() - before;
            view.Dispose();
            lines.Add($"{name}'s live view ({w} × {h}) a frame: {time:F2} ms; it holds {held / 1048576.0:F1} MiB");
        }
        // Memory: the stills' renderer with one target a size, the own shadow map, a picture.
        {
            var before = Allocated();
            using var pictures = new ItemPictures(gpu.Device, () => data.Data, new StillPictures(gpu.Device) { PerFrame = 100 });
            using (var scene = pictures.LiveScene(data.Data, ItemPictureSamples.Sword, ItemPictureSize.Small)) { }
            var models = Allocated() - before;
            var one = pictures.Still("one", ItemPictureSamples.Sword);
            Time(f => one.Update(f, Size, Size, Scale, true), 1);
            var first = Allocated() - before - models;
            var more = Enumerable.Range(0, 20).Select(i => pictures.Still(("more", i), ItemPictureSamples.Sword)).ToList();
            Time(f => more.ForEach(s => s.Update(f, Size, Size, Scale, true)), 1);
            var twentyOne = Allocated() - before - models;
            lines.Add($"the sword's models: {models / 1024.0:F0} KiB; the first still with the renderer, its target and the own shadow map: {first / 1048576.0:F1} MiB; " +
                $"each still more: {(twentyOne - first) / 20 / 1024.0:F1} KiB ({pictures.Stills.Bytes / pictures.Stills.Count / 1024.0:F1} KiB of picture)");
            one.Dispose();
            more.ForEach(s => s.Dispose());
        }
        File.WriteAllLines(file, lines);
    }
}

