using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Statventure.Game.Figures;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;

namespace Statventure.Game.Tests;

/// <summary>
/// The item pictures against Blender (GM3 step 14; Docs/Game/Arms.md, "The item pictures": each picture held to Blender on
/// its own): each sample's still (a row's 64 px at 1.65, its scene drawn <see cref="StillMagnified"/> times larger, as the
/// emblems are held at a size of their own, GM2-P47) and its details' picture (its kind's box at 1.65, at
/// <see cref="Moment"/> of its sway) are written as the scenes hold them (<c>Reference/item-picture-scenes.json</c>,
/// render_scenes.py's format: each model by its file, its place, its tones, one group; the pictures' camera, light and
/// style; <c>STATVENTURE_ITEM_PICTURE_SCENES=write</c>), rendered by <c>make-blender-references.sh</c> into
/// <c>Golden/r3d-item-*.png</c>, and each scene's draw is held to its render: the shading (own shadows on their own terms)
/// and the lines under <see cref="ReferenceLimits.ItemPicture"/>.
/// </summary>
[Collection("GPU")]
public class ItemPictureReferenceTests(GpuFixture gpu)
{
    const string WriteVariable = "STATVENTURE_ITEM_PICTURE_SCENES";

    static string ScenesPath => Path.Combine(RaceOracle.Engine, "Tests", "Statventure.Tests", "Reference", "item-picture-scenes.json");

    /// <summary>The details' moment the samples are drawn at (seconds of the sway: 30° × sin 45°, about 21.2° one way).</summary>
    public const double Moment = 1;

    /// <summary>The device scale the samples are drawn at (the reference PC's).</summary>
    public const float Scale = 1.65f;

    /// <summary>
    /// How many times larger a still's scene is held to Blender than the still (its camera, light, pose and style; its
    /// pixels and lines this many times more): at the still's own 106 px the lines are 1–1.65 px and a bow's 3.6 mm
    /// string 0.3 px, where the engine's four samples a pixel and Blender's filter part on what is less than a pixel
    /// (Docs/Renderer-3D.md, "The item pictures against Blender").
    /// </summary>
    public const int StillMagnified = 4;

    /// <summary>The ground the samples are drawn on: the rows' box's (inventory.css's <c>#17110d</c>; the views are transparent over it, Q147).</summary>
    const string Ground = "#17110d";

    /// <summary>A sample's picture at a size: its name, the picture, its size, the device pixels, the scale and the moment.</summary>
    public sealed record Sample(string Name, ItemPicture Picture, ItemPictureSize Size, int Width, int Height, float Scale, double Seconds);

    public static IReadOnlyList<Sample> Samples { get; } =
    [
        .. ItemPictureSamples.All.Select(s => new Sample($"item-{s.Name}-still", s.Picture, ItemPictureSize.Small,
            Device(64) * StillMagnified, Device(64) * StillMagnified, Scale * StillMagnified, 0)),
        .. ItemPictureSamples.All.Select(s => ItemPictureSamples.LargeBox(s.Picture.Kind) is var (w, h)
            ? new Sample($"item-{s.Name}-details", s.Picture, ItemPictureSize.Large, Device(w), Device(h), Scale, Moment) : null!),
    ];

    static int Device(int css) => (int)MathF.Round(css * Scale);

    public static TheoryData<string> SampleNames => new(Samples.Select(s => s.Name));

    /// <summary>A model's file from the engine's folder: the stand-ins the tests' (Data/Models), the mannequins the fit bodies' (Assets/Models/anime).</summary>
    static string FileOf(string path) => path.StartsWith("models/test/", StringComparison.Ordinal)
        ? "Tests/Statventure.Tests/Data/Models/" + path["models/test/".Length..] + ".glb"
        : "Assets/Models/" + path["models/".Length..] + ".glb";

    static string Hex(Vector4 linear)
    {
        var srgb = Colors.ToSrgb(linear);
        return string.Create(CultureInfo.InvariantCulture, $"#{(int)MathF.Round(srgb.X * 255):x2}{(int)MathF.Round(srgb.Y * 255):x2}{(int)MathF.Round(srgb.Z * 255):x2}");
    }

    static float[] V(Vector3 v) => [v.X, v.Y, v.Z];

    // A System.Numerics row (row vectors) is a column of the same matrix for column vectors, as glTF stores them.
    static float[][] Columns(Matrix4x4 m) =>
    [
        [m.M11, m.M12, m.M13, m.M14],
        [m.M21, m.M22, m.M23, m.M24],
        [m.M31, m.M32, m.M33, m.M34],
        [m.M41, m.M42, m.M43, m.M44],
    ];

    /// <summary>A new-style palette's tones as render_scenes.py takes them (Tone3D's form: only what is set).</summary>
    static SortedDictionary<string, object> TonesOf(Palette? palette)
    {
        var tones = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (slot, tone) in palette?.Slots ?? new Dictionary<string, PaletteTone>())
        {
            var json = new Dictionary<string, object> { ["lit"] = Hex(tone.Lit), ["shadow"] = Hex(tone.Shadow ?? tone.Lit) };
            if (tone.Band is { } band)
                json["band"] = band;
            if (tone.Shine is { } shine)
                json["shine"] = new Dictionary<string, object> { ["colour"] = Hex(shine.Color), ["roughness"] = shine.Roughness, ["threshold"] = shine.Threshold };
            if (tone.Glow is { } glow)
                json["glow"] = V(glow);
            tones[slot] = json;
        }
        return tones;
    }

    /// <summary>A sample's scene, made as the pictures make it.</summary>
    internal sealed class Shown : IDisposable
    {
        readonly ItemPictureData _data = new();
        readonly ItemPictures _pictures;

        public Shown(GpuDevice device, Sample sample)
        {
            _pictures = new ItemPictures(device, () => _data.Data);
            Scene = _pictures.LiveScene(_data.Data, sample.Picture, sample.Size);
            View = new View3D(device) { Background = null };
            Scene.Show(View, sample.Width, sample.Height, sample.Seconds);
        }

        public ItemScene Scene { get; }
        public View3D View { get; }

        public void Dispose()
        {
            View.Dispose();
            Scene.Dispose();
            _pictures.Dispose();
            _data.Dispose();
        }
    }

    /// <summary>The samples' scenes as their views hold them (render_scenes.py's format), on the rows' ground.</summary>
    internal static string ScenesJson(GpuDevice device)
    {
        var scenes = new List<object>();
        foreach (var sample in Samples)
        {
            using var shown = new Shown(device, sample);
            var (camera, style, sun) = (shown.View.Camera, shown.View.Style, shown.View.Sun);
            var models = shown.Scene.ModelsAt(sample.Seconds).ToList();
            var anchor = V(models[0].World.Translation);
            scenes.Add(new
            {
                name = sample.Name,
                width = sample.Width,
                height = sample.Height,
                background = Ground,
                camera = new
                {
                    projection = camera.Projection.ToString().ToLowerInvariant(),
                    position = V(camera.Position),
                    target = V(camera.Target),
                    up = V(camera.Up),
                    fieldOfViewDegrees = camera.VerticalFieldOfView * 180 / MathF.PI,
                    orthographicHeight = camera.OrthographicHeight,
                    near = camera.Near,
                    far = camera.Far,
                },
                objects = Array.Empty<object>(),
                // (a body's pieces a garment hides left out by name, only where there are any: render_scenes.py's "hide")
                models = models.Select(m => m.Hides.Count > 0
                    ? (object)new
                    {
                        file = FileOf(m.Path), matrix = Columns(m.World), scenery = false, pose = (object?)null, group = "item", anchor,
                        objects = (bool?)null, clipTime = (double?)null, palette = (Dictionary<string, string>?)null, tones = TonesOf(m.Palette),
                        hide = m.Hides,
                    }
                    : new
                    {
                        file = FileOf(m.Path), matrix = Columns(m.World), scenery = false, pose = (object?)null, group = "item", anchor,
                        objects = (bool?)null, clipTime = (double?)null, palette = (Dictionary<string, string>?)null, tones = TonesOf(m.Palette),
                    }).ToArray(),
                palette = new Dictionary<string, string>(),
                shadows = new Dictionary<string, string>(),
                sun = new { direction = V(sun.Direction), strength = sun.Strength, angle = sun.Angle },
                style = new
                {
                    ink = Hex(Colors.ToLinear(style.Ink)),
                    shadowMix = style.ShadowMix, bandEdge = style.BandEdge,
                    outlineWidth = style.OutlineWidth * sample.Scale, innerWidth = style.InnerWidth * sample.Scale, creaseAngle = style.CreaseAngle,
                    hatchSpacing = style.HatchSpacing, hatchWidth = style.HatchWidth, hatchAngle = style.HatchAngle, hatchInk = style.HatchInk,
                    glowWide = style.GlowWide, glowCore = style.GlowCore, glowBoost = style.GlowBoost, newStyleGlow = style.NewStyleGlow,
                },
                scale = sample.Scale,
                terrain = (object?)null,
                time = 0,
                particles = Array.Empty<object>(),
            });
        }
        return JsonSerializer.Serialize(new { modelFolder = "../../..", terrainFolder = ".", shapes = new Dictionary<string, object>(), scenes },
            new JsonSerializerOptions { WriteIndented = true }) + "\n";
    }

    /// <summary>
    /// The scenes are what the pictures draw (written with STATVENTURE_ITEM_PICTURE_SCENES=write; then
    /// make-blender-references.sh renders them): a change of a pose, the framing, the light, the style, the samples or their
    /// models fails here until they are written and rendered again.
    /// </summary>
    [Fact]
    public void TheScenesAreUpToDate()
    {
        var scenes = ScenesJson(gpu.Device);
        if (Environment.GetEnvironmentVariable(WriteVariable) == "write")
            File.WriteAllText(ScenesPath, scenes);
        Assert.True(File.Exists(ScenesPath) && File.ReadAllText(ScenesPath) == scenes,
            $"Reference/item-picture-scenes.json isn't what the pictures draw: run the game's tests with {WriteVariable}=write (ItemPictureReferenceTests), then make-blender-references.sh with the item scenes' names");
    }

    /// <summary>
    /// The list's models are what the scene draws: as many draw items as the models give drawn where the list places them
    /// with their palettes, in one group; and the scene's every model is in it (so Blender draws what the picture does).
    /// </summary>
    [Fact]
    public void TheListHoldsWhatTheSceneDraws()
    {
        using var data = new ItemPictureData();
        using var pictures = new ItemPictures(gpu.Device, () => data.Data);
        foreach (var sample in Samples)
        {
            using var scene = pictures.LiveScene(data.Data, sample.Picture, sample.Size);
            var drawn = scene.ItemsAt(sample.Seconds);
            var listed = new List<DrawItem>();
            foreach (var (path, world, palette, hides) in scene.ModelsAt(sample.Seconds))
            {
                var model = pictures.Shelf.Rent(data.Data, path);
                var own = new List<DrawItem>();
                model.Draw(own, world, palette, scene.Style);
                ItemPictures.LeaveOut(own, ItemPictures.Hidden(model.Data, hides, path));
                listed.AddRange(own);
                pictures.Shelf.Return(model);
            }
            Assert.Equal(listed.Count, drawn.Count);
            for (var i = 0; i < drawn.Count; i++)
            {
                Assert.Equal(listed[i].Mesh, drawn[i].Mesh);
                Assert.Equal(listed[i].Color, drawn[i].Color);
                Assert.True(Vector3.Distance(listed[i].Model.Translation, drawn[i].Model.Translation) < 1e-5f, $"{sample.Name}: item {i}'s place");
            }
            Assert.Single(drawn.Select(i => i.Group).Distinct());
        }
    }

    /// <summary>The scene's draw at its size as its picture shows it: the shading with the lines off (own shadows or not), or the lines alone.</summary>
    static RgbaImage Render(GpuDevice device, Sample sample, View3D view, bool lines = true, bool inkOnly = false, bool shadows = true)
    {
        var items = shadows ? view.Items : [.. view.Items.Select(i => i with { ReceivesShadows = false, OwnShadows = false })];
        using var shadowless = new View3D(device) { Items = items, Camera = view.Camera, Sun = view.Sun, Style = view.Style, Background = null };
        return LiveViewReferenceTests.Render(device, shadowless, sample.Width, sample.Height, sample.Scale, Colors.LinearFromHex(Ground), lines, inkOnly);
    }

    /// <summary>What a sample's draw differs by from Blender's render of its scene ("" when within <paramref name="limits"/>): the shading, then the lines.</summary>
    internal static string Problems(GpuDevice device, Sample sample, View3D view, ReferenceLimits limits, bool keep = false)
    {
        var reference = Golden.GoldenPath("r3d-" + sample.Name);
        var inkReference = Golden.GoldenPath("r3d-" + sample.Name + "-ink");
        Assert.True(File.Exists(reference) && File.Exists(inkReference),
            $"no Blender reference for {sample.Name}: run the game's tests, then Tools/Scripts/make-blender-references.sh {sample.Name}");
        var actual = Render(device, sample, view, lines: false);
        var unshadowed = Render(device, sample, view, lines: false, shadows: false);
        var expected = ImageFile.Load(reference);
        var shading = unshadowed.Pixels.AsSpan().SequenceEqual(actual.Pixels)
            ? Render3DReferenceTests.Compare(expected, actual, limits)
            : Render3DReferenceTests.CompareShadowed(expected, actual, unshadowed, limits);
        var ink = Render(device, sample, view, inkOnly: true);
        var lines = Render3DReferenceTests.CompareInk(Render3DReferenceTests.InkCoverage(ImageFile.Load(inkReference), alpha: true),
            Render3DReferenceTests.InkCoverage(ink, alpha: false), ink.Width, limits);
        if (keep || shading.Length > 0 || lines.Length > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
        {
            ImageFile.SavePng(Golden.ActualPath("r3d-" + sample.Name), actual);
            ImageFile.SavePng(Golden.ActualPath("r3d-" + sample.Name + "-unshadowed"), unshadowed);
            ImageFile.SavePng(Golden.ActualPath("r3d-" + sample.Name + "-ink"), ink);
        }
        return string.Join("; ", new[] { shading, lines }.Where(p => p.Length > 0));
    }

    /// <summary>Each sample's picture draws as Blender renders its scene, under the item pictures' limits.</summary>
    [Theory]
    [MemberData(nameof(SampleNames))]
    public void EachPictureDrawsAsBlenderRendersItsScene(string name)
    {
        var sample = Samples.Single(s => s.Name == name);
        using var shown = new Shown(gpu.Device, sample);
        var problems = Problems(gpu.Device, sample, shown.View, ReferenceLimits.ItemPicture);
        Assert.True(problems.Length == 0, $"{name}: {problems}; renders in {Golden.ActualPath("r3d-" + name)}");
    }

    /// <summary>The item pictures' limits are M6's with the edges' mean, the stray edge pixels and the shadows' left over widened, and the left over judged only where the shadows are more than next to nothing.</summary>
    [Fact]
    public void TheItemPicturesLimitsAreM6sWidenedWhereMeasured() =>
        Assert.Equal(ReferenceLimits.M6 with { EdgeMean = 6.6, StrayEvery = 5800, LeftOver = 0.14, ShadowFloor = 0.1 }, ReferenceLimits.ItemPicture);

    /// <summary>
    /// Each widened limit bites, on the sample that measured it: the bow's details' edges (6.0 levels) fail at 5.9, the
    /// sceptre's details' 12 stray edge pixels at one in 6,400 (11 allowed), the sceptre's still's left over (12.1–12.8 %)
    /// at 11.5 % (so the floor judges it), and with no floor the sword's still's left over of next to nothing fails. (The
    /// stray edge pixels of the pictures without own shadows are M6's since the user's Q330: none.)
    /// </summary>
    [Theory]
    [InlineData("EdgeMean", "item-bow-details", "edges differ by")]
    [InlineData("StrayEvery", "item-sceptre-details", "edge pixels differ beyond")]
    [InlineData("LeftOver", "item-sceptre-still", "of the shadows' difference left over")]
    [InlineData("ShadowFloor", "item-sword-still", "of the shadows' difference left over")]
    public void EachOfTheItemPicturesWidenedLimitsBites(string limit, string name, string failure)
    {
        var limits = ReferenceLimits.ItemPicture;
        var tighter = limit switch
        {
            "EdgeMean" => limits with { EdgeMean = 5.9 },
            "StrayEvery" => limits with { StrayEvery = 6400 },
            "LeftOver" => limits with { LeftOver = 0.115 },
            _ => limits with { ShadowFloor = 0 },
        };
        var sample = Samples.Single(s => s.Name == name);
        using var shown = new Shown(gpu.Device, sample);
        Assert.Equal("", Problems(gpu.Device, sample, shown.View, limits));
        Assert.Contains(failure, Problems(gpu.Device, sample, shown.View, tighter));
    }

    /// <summary>The samples' measures against Blender with no limits (STATVENTURE_ITEM_PICTURE_MEASURES set to a file; a record, not a check).</summary>
    [Fact]
    public void MeasureThePicturesAgainstBlender()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_ITEM_PICTURE_MEASURES") is not { Length: > 0 } file)
            return;
        var none = ReferenceLimits.M6 with
        {
            Missed = 0, Extra = 0, TotalInk = 0, Coverage = 0, Unlike = 0, EdgeMean = 0, FarInside = 0, LeftOver = 0, StrayEvery = int.MaxValue,
        };
        var lines = new List<string> { $"device: {gpu.Device.Name}" };
        foreach (var sample in Samples)
        {
            using var shown = new Shown(gpu.Device, sample);
            lines.Add($"{sample.Name}: {Problems(gpu.Device, sample, shown.View, none, keep: true)}");
        }
        File.WriteAllLines(file, lines);
    }
}
