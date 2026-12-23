using System.Numerics;
using Statventure.Core;
using Statventure.Game.Data.World;
using Statventure.Game.Figures;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;

namespace Statventure.Game.Tests;

/// <summary>
/// The world map's models against Blender's renders (GM4 step C7; Docs/Game/World.md, "How it works", C7): every model at
/// every level, leaned as the approved pictures' camera sees the map (50° down, heights at 0.85), in the colours a region and
/// a season give it (<see cref="WorldLooks"/>, <see cref="MapPalettes"/>), drawn by the engine in the game's style and held
/// to Blender's render of the same scene; the castle city and the town in all six regional looks and in winter. The scenes
/// are written as Blender's harness reads them (<c>Reference/map-scenes.json</c>, git-ignored: only its hash is committed,
/// <c>Reference/map-scenes.sha256</c>; <c>STATVENTURE_MAP_SCENES=write</c> writes both); the renders are
/// <c>Golden/r3d-map-*.png</c> and <c>-ink.png</c> (<c>Tools/Scripts/make-map-models.sh sheets</c>, which builds the models
/// afresh).
/// </summary>
[Collection("GPU")]
public class MapModelReferenceTests(GpuFixture gpu)
{
    /// <summary>Set to <c>write</c>: the scene file and its hash are written.</summary>
    public const string WriteVariable = "STATVENTURE_MAP_SCENES";

    static string Reference => Path.Combine(RaceOracle.Engine, "Tests", "Statventure.Tests", "Reference");
    internal static string ScenesPath => Path.Combine(Reference, "map-scenes.json");
    internal static string HashPath => Path.Combine(Reference, "map-scenes.sha256");

    const float Degrees = MathF.PI / 180;

    /// <summary>
    /// How the map shows a model: the ground stretched south and the heights set so that 50° down the ground is seen in its
    /// own measure and a height at 0.85 of its own, then the 3° every sheet's item leans so no edge runs along the pixels.
    /// </summary>
    static readonly Matrix4x4 Seen = Matrix4x4.CreateScale(1, 0.85f / MathF.Cos(50 * Degrees), 1 / MathF.Sin(50 * Degrees))
        * Matrix4x4.CreateRotationX(50 * Degrees) * Matrix4x4.CreateRotationZ(3 * Degrees);

    static readonly string[] Levels = ["near", "mid", "far"];

    /// <summary>An item of a sheet: a model at a level, in a region's and a season's colours (<paramref name="Some"/>: those only some of the things <c>tree-broad</c> have).</summary>
    sealed record Item(string Model, string Level, string Region, string Season = "summer", bool Some = false);

    /// <summary>A sheet: its name, its longer side, its rows of items.</summary>
    sealed record Design(string Name, int LongSide, IReadOnlyList<IReadOnlyList<Item>> Rows);

    /// <summary>Sheets of so many items at most have them one before the other; the woods' small ones, more than the camera sees in depth, lie side by side.</summary>
    const int Apart = 9;

    /// <summary>The kinds of trees, each in the colours of a region it grows in.</summary>
    static readonly (string Kind, string Region)[] Trees =
    [
        ("broad", "alder-vale"), ("pine", "high-stoneveil"), ("jungle", "verdigris-jungle"), ("dead", "ancient-battlefield"), ("ember", "cinder-isle"), ("palm", "saffron-expanse"),
        ("frost", "stoneveil-summit"), ("dusk", "duskpine-forest"), ("scrub", "saffron-expanse"),
    ];

    /// <summary>A region of each look (GM4-71), and two in winter: a lowland's and a mountain's.</summary>
    static readonly (string Region, string Season)[] Looks =
    [
        ("alder-vale", "summer"), ("high-stoneveil", "summer"), ("verdant-reach", "summer"), ("deep-desert", "summer"), ("sunward-coast", "summer"), ("cinder-isle", "summer"),
        ("alder-vale", "winter"), ("high-stoneveil", "winter"),
    ];

    /// <summary>A row for each of <paramref name="models"/>, near, mid and far.</summary>
    static IReadOnlyList<IReadOnlyList<Item>> ByLevel(params (string Model, string Region)[] models) =>
        [.. models.Select(m => Levels.Select(l => new Item(m.Model, l, m.Region)).ToArray())];

    static IEnumerable<Design> Designs()
    {
        foreach (var level in Levels)
            yield return new($"map-trees-{level}", 1280, [.. Enumerable.Range(1, 3).Select(shape => Trees.Select(t => new Item($"trees/{t.Kind}-{shape}", level, t.Region)).ToArray())]);
        yield return new("map-crowns", 960, ByLevel(("trees/crown-broad", "alder-vale"), ("trees/crown-pine", "high-stoneveil"), ("trees/crown-jungle", "verdigris-jungle"), ("trees/crown-dusk", "duskpine-forest")));
        // The seasons on the woods (GM4-58, GM4-60), the last column spring's blossom.
        yield return new("map-seasons", 1280, [.. new[] { "trees/broad-1", "trees/pine-1", "trees/dusk-1", "trees/scrub-1", "trees/crown-broad" }.Select(model =>
            new[] { "spring", "summer", "autumn", "winter" }.Select(season => new Item(model, "near", "alder-vale", season)).Append(new Item(model, "near", "alder-vale", "spring", Some: true)).ToArray())]);
        foreach (var name in new[] { "castle", "town" })
        {
            yield return new($"map-{name}-looks", 1600, [.. Looks.Chunk(4).Select(row => row.Select(l => new Item($"buildings/{name}", "near", l.Region, l.Season)).ToArray())]);
            yield return new($"map-{name}-far", 1280, [[new($"buildings/{name}", "mid", "alder-vale"), new($"buildings/{name}", "far", "alder-vale")]]);
        }
        yield return new("map-sites", 960, ByLevel(("buildings/church", "stormwake-hills"), ("buildings/institute", "mirrormere-basin"), ("buildings/hearth", "cinder-isle")));
        yield return new("map-ferry-wagon", 960, ByLevel(("buildings/ferry", "sunward-coast"), ("buildings/wagon", "alder-vale")));
        yield return new("map-coast", 960, ByLevel(("landmarks/lighthouse", "sunward-coast"), ("landmarks/wreck", "sunward-coast"), ("landmarks/belltower", "low-city")));
        yield return new("map-crossings", 960, ByLevel(("landmarks/bridge", "alder-vale"), ("landmarks/causeway", "low-city"), ("landmarks/seagate", "low-city")));
        yield return new("map-milestone", 640, ByLevel(("landmarks/milestone", "alder-vale")));
        yield return new("map-drowned", 1280, ByLevel(("landmarks/drowned", "low-city")));
        yield return new("map-sinkholes", 1280, ByLevel(("landmarks/sink-garden", "hollow-tors"), ("landmarks/sink-water", "hollow-tors"), ("landmarks/sink-gulp", "hollow-tors")));
        yield return new("map-craters", 1280, ByLevel(("landmarks/crater-fresh", "starpit-plain"), ("landmarks/crater-old", "starpit-plain")));
        yield return new("map-pyramid", 960, [.. ByLevel(("landmarks/pyramid", "deep-desert"))[0].Chunk(1)]);
        yield return new("map-first-pit", 1280, ByLevel(("landmarks/firstpit", "starpit-plain")));
        yield return new("map-rift", 960, [.. ByLevel(("landmarks/rift", "gloamfen-marsh"))[0].Chunk(1)]);
        yield return new("map-lake-of-fire", 1280, ByLevel(("landmarks/lavalake", "cinder-isle")));
    }

    /// <summary>The game's packs a sheet needs: the map's models, the world's records, data.pak's style.</summary>
    static VirtualFileSystem Data() => new([.. new[] { "models-map.pak", "world.pak", "data.pak" }.Select(p => Mount.Pack(Path.Combine(TestPaths.Packs, p)))]);

    static readonly Lazy<IReadOnlyList<string>> LazyNames = new(() => [.. Designs().Select(d => d.Name)]);

    public static TheoryData<string> SheetNames => new(LazyNames.Value);

    static readonly Lazy<IReadOnlyList<PartReferenceTests.Sheet>> LazySheets = new(() =>
    {
        using var data = Data();
        var looks = new WorldLooks(WorldTables.Load(data).Looks);
        var models = new Dictionary<string, ModelData>(StringComparer.Ordinal);
        ModelData Load(string name) => models.TryGetValue(name, out var m) ? m : models[name] = ModelData.Load(data, PartModelPaths.Folder + name);
        var palettes = new Dictionary<(string, string, bool), Palette>();
        Palette Colours(Item item)
        {
            if (!palettes.TryGetValue((item.Region, item.Season, item.Some), out var palette))
            {
                var colours = looks.In(item.Region, item.Season);
                palettes[(item.Region, item.Season, item.Some)] = palette = MapPalettes.Of(item.Some ? colours.Some["tree-broad"].Tones : colours.Tones);
            }
            return palette;
        }
        return [.. Designs().Select(design =>
        {
            static string File(Item item) => $"map/{item.Model}-{item.Level}";
            // Every sheet in one measure for the harness's camera, which stands 10 from the sheet: its largest item 4 across.
            var items = design.Rows.SelectMany(r => r).ToList();
            var sizes = items.Select(item =>
            {
                var points = Load(File(item)).RestPoints(Seen);
                return points.Aggregate(new Vector3(float.MinValue), Vector3.Max) - points.Aggregate(new Vector3(float.MaxValue), Vector3.Min);
            }).ToList();
            var scale = 4 / sizes.Max(size => MathF.Max(size.X, size.Y));
            var place = Seen * Matrix4x4.CreateScale(scale);
            var sheet = PartReferenceTests.Lay(design.Name, [.. design.Rows.SelectMany((row, r) => row.Select((item, c) => new PartReferenceTests.Laid(r, c, [(File(item), place, Colours(item))])))],
                Load, design.LongSide);
            if (items.Count > Apart)
                return sheet;
            // Each item stands wholly before the one it follows, so none lies in another's shadow (the sun stands above and to the
            // left): Blender's shadows are the softer the farther they fall, the engine's aren't, and these are no part of a model.
            var depth = sizes.Max(size => size.Z) * scale;
            return sheet with { Models = [.. sheet.Models.Select(m => m with { Matrix = m.Matrix * Matrix4x4.CreateTranslation(0, 0, 9 - depth / 2 - (items.Count - 1 - m.Item) * depth) })] };
        })];
    });

    static IReadOnlyList<PartReferenceTests.Sheet> Sheets => LazySheets.Value;

    /// <summary>
    /// The scenes Blender's references were rendered from are what the packs and the records make now (the models, the looks,
    /// the style, the layout): their hash is the committed one; a change fails here until they are written again
    /// (<c>STATVENTURE_MAP_SCENES=write</c>) and rendered again. Every model at every level is on a sheet; the castle city
    /// and the town wear every regional look.
    /// </summary>
    [Fact]
    public void TheSceneFileIsUpToDateAndHoldsEveryModel()
    {
        string text;
        using (var data = Data())
            text = PartReferenceTests.SceneFile(Sheets, data);
        var hash = PartReferenceTests.HashOf(text);
        if (Environment.GetEnvironmentVariable(WriteVariable) == "write")
        {
            File.WriteAllText(ScenesPath, text);
            File.WriteAllText(HashPath, hash + "\n");
        }
        Assert.True(File.Exists(HashPath) && File.ReadAllText(HashPath).Trim() == hash,
            $"Reference/map-scenes.sha256 isn't the hash of what the map's models and looks make: run the game's tests with {WriteVariable}=write (MapModelReferenceTests), then Tools/Scripts/make-map-models.sh sheets");
        Assert.Equal(MapModelTests.Models.Keys.Select(p => p[PartModelPaths.Folder.Length..]).Order(StringComparer.Ordinal),
            Sheets.SelectMany(s => s.Models.Select(m => m.Name)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
        Assert.Equal(LazyNames.Value.Count, LazyNames.Value.Distinct().Count());
        var looks = WorldDataTests.Committed.Looks;
        Assert.Equal(looks.Where(l => l.Value is { Step: 1, Follows: null }).Select(l => l.Key).Order(StringComparer.Ordinal),
            Looks.Where(l => l.Season == "summer").Select(l => looks.Single(k => k.Value is { Step: 1, Follows: null } && k.Value.Regions.Contains(l.Region)).Key).Order(StringComparer.Ordinal));
    }

    /// <summary>The limits the sheets are held to: the parts' (the user's Q157), the same new-style models at the same size.</summary>
    static ReferenceLimits Limits => ReferenceLimits.Part;

    [Theory]
    [MemberData(nameof(SheetNames))]
    public void TheEngineShadesTheMapsModelsAsBlenderDid(string name)
    {
        var sheet = Sheets.Single(s => s.Name == name);
        var reference = Golden.GoldenPath("r3d-" + name);
        Assert.True(File.Exists(reference), $"no Blender reference for {name}: run the tests, then Tools/Scripts/make-map-models.sh sheets {name}");
        using var data = Data();
        var actual = PartReferenceTests.Render(gpu.Device, data, sheet, inkOnly: false);
        var problems = Render3DReferenceTests.Compare(ImageFile.Load(reference), actual, Limits);
        var actualPath = Golden.ActualPath("r3d-" + name);
        if (problems.Length > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
            ImageFile.SavePng(actualPath, actual);
        Assert.True(problems.Length == 0, $"{name}: {problems}; render in {actualPath}");
    }

    [Theory]
    [MemberData(nameof(SheetNames))]
    public void TheEngineInksTheMapsModelsAsFreestyleDid(string name)
    {
        var sheet = Sheets.Single(s => s.Name == name);
        var reference = Golden.GoldenPath("r3d-" + name + "-ink");
        Assert.True(File.Exists(reference), $"no Freestyle reference for {name}: run the tests, then Tools/Scripts/make-map-models.sh sheets {name}");
        using var data = Data();
        var actual = PartReferenceTests.Render(gpu.Device, data, sheet, inkOnly: true);
        var problems = Render3DReferenceTests.CompareInk(Render3DReferenceTests.InkCoverage(ImageFile.Load(reference), alpha: true),
            Render3DReferenceTests.InkCoverage(actual, alpha: false), actual.Width, Limits);
        var actualPath = Golden.ActualPath("r3d-" + name + "-ink");
        if (problems.Length > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
            ImageFile.SavePng(actualPath, actual);
        Assert.True(problems.Length == 0, $"{name}: {problems}; lines in {actualPath}");
    }
}
