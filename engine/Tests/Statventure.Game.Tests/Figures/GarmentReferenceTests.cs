using System.Numerics;
using Statventure.Core;
using Statventure.Game.Data.Forge;
using Statventure.Game.Figures;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;

namespace Statventure.Game.Tests;

/// <summary>
/// The armour and the shields against Blender's renders (GM3 step 18, batch 2a; Docs/Game/Arms.md, "How it works", step
/// 18): a sample of the garments worn by their fit bodies (the mannequin in its tone) and every shield, drawn by the engine
/// on sheets as the game makes their figures (<see cref="ItemFigures.Armour"/>, <see cref="ItemFigures.Shield"/>, the worn
/// palettes over the records' tones) in the game's style, held to Blender's render of the same scene. A sheet per armour
/// type and maker on one body (the manager's choice of 2026-12-14, the sample: <see cref="BodyOf"/>, each type on all six
/// bodies, each maker on three of both sexes; every garment's structure is GarmentFamilyTests', every pack's bytes
/// make-parts.sh check's): the five rarity steps from the front at three-quarters and from behind, each in step 13's sheets'
/// materials of its step (arm13.py's <c>LADDER</c>: iron, Damascus steel, blacksteel, Vulcan alloy and star metal plates
/// over a wool, boiled leather, shadowhide, drakehide and woven starlight lining); a sheet per shield type and maker: the
/// five steps with a wooden face and with a metal one (sh13.py's rim and grip ladders). The scenes are written as Blender's
/// harness reads them (<c>Reference/garment-scenes.json</c>, git-ignored: only its hash is committed,
/// <c>Reference/garment-scenes.sha256</c>; <c>STATVENTURE_GARMENT_SCENES=write</c> writes both); the models are the
/// families' builds (make-blender-references.sh builds them with <c>make-parts.sh glb</c>, or takes a build given) and its
/// renders <c>Golden/r3d-garment-*.png</c>, <c>r3d-shield-*.png</c> and their <c>-ink.png</c>.
/// </summary>
[Collection("GPU")]
public class GarmentReferenceTests(GpuFixture gpu)
{
    /// <summary>Set to <c>write</c>: the scene file and its hash are written.</summary>
    public const string WriteVariable = "STATVENTURE_GARMENT_SCENES";

    static string Reference => Path.Combine(RaceOracle.Engine, "Tests", "Statventure.Tests", "Reference");
    internal static string ScenesPath => Path.Combine(Reference, "garment-scenes.json");
    internal static string HashPath => Path.Combine(Reference, "garment-scenes.sha256");

    /// <summary>A garments sheet's longer side in pixels: each figure about 480 px tall, as the humanoid family's sheets.</summary>
    const int FigureSheetSide = 1600;

    /// <summary>Every figure leans this far in the view (3°), as the parts' sheets' items: no long straight edge along the pixels' rows or columns.</summary>
    static readonly Matrix4x4 Lean = Matrix4x4.CreateRotationZ(3 * MathF.PI / 180);

    /// <summary>A figure from the front at three-quarters (turned 30° to its left) and from behind, leaning.</summary>
    static readonly Matrix4x4 Front = Matrix4x4.CreateRotationY(30 * MathF.PI / 180) * Lean, Behind = Matrix4x4.CreateRotationY(MathF.PI) * Lean;

    /// <summary>
    /// A shield as it is faced: its face (its socket frame's +Y) toward the view, its length (+X, its top) up, turned 20° so
    /// its rim shows, leaning.
    /// </summary>
    static readonly Matrix4x4 Faced = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateRotationZ(MathF.PI / 2) * Matrix4x4.CreateRotationY(20 * MathF.PI / 180) * Lean;

    /// <summary>Step 13's sheets' materials by rarity step (arm13.py's <c>LADDER</c>): the plates', the lining's and the fittings'.</summary>
    internal static readonly (string Plates, string Lining, string Fittings)[] Ladder =
    [
        ("iron", "wool", "boiled-leather"), ("damascus-steel", "boiled-leather", "iron"), ("blacksteel", "shadowhide", "blacksteel"),
        ("vulcan-alloy", "drakehide", "vulcan-alloy"), ("star-metal", "woven-starlight", "star-metal"),
    ];

    /// <summary>The shields' rims and grips by rarity step (sh13.py's <c>METAL_LADDER</c> and <c>GRIP_LADDER</c>); a face of metal the rims' metal.</summary>
    internal static readonly (string Rim, string Grip)[] ShieldLadder =
        [("iron", "boiled-leather"), ("damascus-steel", "wolfhide"), ("blacksteel", "wyvern-hide"), ("vulcan-alloy", "drakehide"), ("star-metal", "dragonhide")];

    /// <summary>A wooden face at each rarity step: the first natural wood of the step's rarity in the records' order.</summary>
    static string WoodOf(ForgeTables t, int step) =>
        t.Materials.Where(m => m.Value.Armor is { Kind: "wood", OnlyOutlaw: false } && m.Value.Rarity == PartModelPaths.Rarities[step]).OrderBy(m => m.Value.Armor!.Order).First().Key;

    static ForgeTables Tables => PartFamilyTests.Game;

    /// <summary>The game's packs: the families', the mannequins', data.pak's records and style.</summary>
    internal static VirtualFileSystem Data() => new(
    [
        .. GarmentFamilyTests.GarmentPacks.Select(Mount.Pack), Mount.Pack(GarmentFamilyTests.ShieldsPack), Mount.Pack(GarmentFamilyTests.MannequinsPack),
        Mount.Pack(Path.Combine(TestPaths.Packs, "data.pak")),
    ]);

    static string Short(string model) => model[PartModelPaths.Folder.Length..];

    /// <summary>A sheet's design: its name and its items, made from the data's models.</summary>
    sealed record Design(string Name, int LongSide, Func<ItemModels, IReadOnlyList<PartReferenceTests.Laid>> Items);

    /// <summary>
    /// The sample's body for the <paramref name="type"/>-th heavy armour type by the <paramref name="maker"/>-th maker of
    /// heavy armour (both in their records' order): the bodies rotated, <c>(maker + 2 × type) mod 6</c> in
    /// <see cref="GarmentFamilyTests.Bodies"/>' order, so each type is worn by all six bodies and each maker's three types by
    /// three bodies of both sexes, each body on three sheets.
    /// </summary>
    internal static string BodyOf(int maker, int type) => GarmentFamilyTests.Bodies[(maker + 2 * type) % GarmentFamilyTests.Bodies.Length];

    static IEnumerable<Design> Designs(ForgeTables t)
    {
        var rules = new ForgeRules(t);
        var types = t.Armors.Where(a => a.Value.Category == "heavy").OrderBy(a => a.Value.Order).Select(a => a.Key).ToList();
        var heavy = t.Makers.Where(m => m.Value.Armor?.Categories.Contains("heavy") == true).OrderBy(m => m.Value.Order).Select(m => m.Key).ToList();
        foreach (var (maker, m) in heavy.Select((maker, m) => (maker, m)))
            foreach (var (type, k) in types.Select((type, k) => (type, k)))
                if (BodyOf(m, k) is var body)
                    yield return new Design($"garment-{maker}-{type}-{body}", FigureSheetSide, models => [.. Enumerable.Range(0, 5).SelectMany(step =>
                    {
                        var (plates, lining, fittings) = Ladder[step];
                        var item = rules.BuildArmorItem(new ForgeSpec
                        {
                            Type = type, Level = 50,
                            Parts = [new ForgePart("plates", maker, plates), new ForgePart("lining", maker, lining), new ForgePart("fittings", maker, fittings)],
                        });
                        var worn = ItemFigures.Armour(t, item, body, models);
                        var mannequin = (Short($"{ItemPictures.MannequinFolder}/{body}"), ItemPictures.MannequinPalette());
                        return new[] { Front, Behind }.Select((view, row) => new PartReferenceTests.Laid(row, step,
                            [(mannequin.Item1, view, mannequin.Item2), .. worn.Select(w => (Short(w.Model), view, w.Palette))]));
                    })]);
        var shieldTypes = t.Armors.Where(a => a.Value.Category == "shield").OrderBy(a => a.Value.Order).Select(a => a.Key).ToList();
        var shieldMakers = t.Makers.Where(m => m.Value.Armor?.Categories.Contains("shield") == true).OrderBy(m => m.Value.Order).Select(m => m.Key)
            .Except(GarmentFamilyTests.LaterShields).ToList();
        foreach (var type in shieldTypes)
            foreach (var maker in shieldMakers)
                yield return new Design($"shield-{type}-{maker}", PartReferenceTests.LongSide, models => [.. new[] { "wood", "metal" }.SelectMany((kind, row) =>
                    Enumerable.Range(0, 5).Select(step =>
                    {
                        var (rim, grip) = ShieldLadder[step];
                        var item = rules.BuildArmorItem(new ForgeSpec
                        {
                            Type = type, Level = 50,
                            Parts = [new ForgePart("face", maker, kind == "wood" ? WoodOf(t, step) : rim), new ForgePart("rim", maker, rim), new ForgePart("grip", maker, grip)],
                        });
                        var figure = ItemFigures.Shield(t, item, "socket.shield.L", models);
                        return new PartReferenceTests.Laid(row, step, [(Short(figure.Model), Faced, figure.Palette!)]);
                    }))]);
    }

    /// <summary>The sheets' names, in order (from the tables alone).</summary>
    internal static IReadOnlyList<string> Names => LazyNames.Value;

    static readonly Lazy<IReadOnlyList<string>> LazyNames = new(() => [.. Designs(Tables).Select(d => d.Name)]);

    public static TheoryData<string> SheetNames => new(Names);

    static readonly Lazy<IReadOnlyList<PartReferenceTests.Sheet>> LazySheets = new(() =>
    {
        using var data = Data();
        var models = new Dictionary<string, ModelData>(StringComparer.Ordinal);
        ModelData Load(string name)
        {
            lock (models)
                return models.TryGetValue(name, out var m) ? m : models[name] = ModelData.Load(data, PartModelPaths.Folder + name);
        }
        var table = ItemModels.Of(data);
        var sheets = new PartReferenceTests.Sheet[Names.Count];
        var designs = Designs(Tables).ToList();
        // A sheet's models are read once for its bounds; then let go (the garments are large).
        for (var i = 0; i < designs.Count; i++)
        {
            sheets[i] = PartReferenceTests.Lay(designs[i].Name, designs[i].Items(table), Load, designs[i].LongSide);
            lock (models)
                models.Clear();
        }
        return sheets;
    });

    /// <summary>Every sheet, laid out (its models' bounds read from the packs).</summary>
    internal static IReadOnlyList<PartReferenceTests.Sheet> Sheets => LazySheets.Value;

    /// <summary>
    /// The scenes Blender's references were rendered from are what the game's data and the packs make now (the models, the
    /// figures, the palettes, the style, the layout): their hash is the committed one; a change fails here until they are
    /// written again (<c>STATVENTURE_GARMENT_SCENES=write</c>) and rendered again (make-blender-references.sh with the
    /// sheets' names). The sample's garments' every piece, every shield and every fit body are on a sheet, and nothing else;
    /// each heavy armour type and maker has its sheet, each type on all six bodies, each maker on both sexes.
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
            $"Reference/garment-scenes.sha256 isn't the hash of what the families make: run the game's tests with {WriteVariable}=write (GarmentReferenceTests), then make-blender-references.sh with the garment and shield sheets' names");
        var drawn = Sheets.SelectMany(s => s.Models.Select(m => m.Name)).ToHashSet(StringComparer.Ordinal);
        using var packs = Data();
        var sampled = GarmentFamilyTests.Garments(Tables).Where(g => Names.Contains($"garment-{g.Maker}-{g.Type}-{g.Body}")).ToList();
        var all = sampled.SelectMany(g => packs.Load<ForgeGarment>(PartModelPaths.Folder + g.Name).Pieces.Select(Short))
            .Concat(GarmentFamilyTests.ShieldModels(Tables).Select(s => s.Name)).Concat(GarmentFamilyTests.Bodies.Select(b => Short($"{ItemPictures.MannequinFolder}/{b}")))
            .ToHashSet(StringComparer.Ordinal);
        Assert.Empty(all.Where(n => !drawn.Contains(n)));
        Assert.Empty(drawn.Where(n => !all.Contains(n)));
        Assert.Equal(Names, Sheets.Select(s => s.Name));
        Assert.Equal(6 * 3 + 3 * 5, Names.Count);
        Assert.Equal(6 * 3 * 5, sampled.Count);
        // The rotation: each type on all six bodies, each maker on both sexes, each body on three sheets.
        var garmentSheets = Names.Where(n => n.StartsWith("garment-", StringComparison.Ordinal)).ToList();
        string BodyIn(string name) => GarmentFamilyTests.Bodies.Single(b => name.EndsWith("-" + b, StringComparison.Ordinal));
        Assert.All(GarmentFamilyTests.Bodies, b => Assert.Equal(3, garmentSheets.Count(n => BodyIn(n) == b)));
        Assert.All(Tables.Armors.Where(a => a.Value.Category == "heavy").Select(a => a.Key),
            type => Assert.Equal(GarmentFamilyTests.Bodies.Order(StringComparer.Ordinal), garmentSheets.Where(n => n.Contains($"-{type}-", StringComparison.Ordinal)).Select(BodyIn).Order(StringComparer.Ordinal)));
        Assert.All(sampled.Select(g => g.Maker).Distinct(), maker => Assert.Equal(["female", "male"],
            garmentSheets.Where(n => n.StartsWith($"garment-{maker}-", StringComparison.Ordinal)).Select(n => BodyIn(n).Split('-')[1]).Distinct().Order(StringComparer.Ordinal)));
    }

    /// <summary>The limits a sheet is held to: a garments sheet's <see cref="ReferenceLimits.Garment"/>, a shields sheet's <see cref="ReferenceLimits.Shield"/> (the user's Q210).</summary>
    internal static ReferenceLimits LimitsOf(string name) => name.StartsWith("garment-", StringComparison.Ordinal) ? ReferenceLimits.Garment : ReferenceLimits.Shield;

    [Theory]
    [MemberData(nameof(SheetNames))]
    public void TheEngineShadesTheArmourAsBlenderDid(string name)
    {
        var sheet = Sheets.Single(s => s.Name == name);
        var reference = Golden.GoldenPath("r3d-" + name);
        Assert.True(File.Exists(reference), $"no Blender reference for {name}: run the tests, then Tools/Scripts/make-blender-references.sh {name}");
        using var data = Data();
        var actual = PartReferenceTests.Render(gpu.Device, data, sheet, inkOnly: false);
        var problems = Render3DReferenceTests.Compare(ImageFile.Load(reference), actual, LimitsOf(name));
        var actualPath = Golden.ActualPath("r3d-" + name);
        if (problems.Length > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
            ImageFile.SavePng(actualPath, actual);
        Assert.True(problems.Length == 0, $"{name}: {problems}; render in {actualPath}");
    }

    [Theory]
    [MemberData(nameof(SheetNames))]
    public void TheEngineInksTheArmourAsFreestyleDid(string name)
    {
        var sheet = Sheets.Single(s => s.Name == name);
        var reference = Golden.GoldenPath("r3d-" + name + "-ink");
        Assert.True(File.Exists(reference), $"no Freestyle reference for {name}: run the tests, then Tools/Scripts/make-blender-references.sh {name}");
        using var data = Data();
        var actual = PartReferenceTests.Render(gpu.Device, data, sheet, inkOnly: true);
        var limits = LimitsOf(name);
        var problems = Render3DReferenceTests.CompareInk(Render3DReferenceTests.InkCoverage(ImageFile.Load(reference), alpha: true),
            Render3DReferenceTests.InkCoverage(actual, alpha: false), actual.Width, limits);
        var actualPath = Golden.ActualPath("r3d-" + name + "-ink");
        if (problems.Length > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
            ImageFile.SavePng(actualPath, actual);
        Assert.True(problems.Length == 0, $"{name}: {problems}; lines in {actualPath}");
    }
}
