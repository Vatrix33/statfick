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
/// make-parts.sh check's): the five rarity steps from the front at three-quarters and from behind, each in step 13's
/// sheets' materials of its step (arm13.py's <c>LADDER</c>: iron, Damascus steel, blacksteel, Vulcan alloy and star metal
/// plates over a wool, boiled leather, shadowhide, drakehide and woven starlight lining). A sheet per clothing type and
/// maker likewise (batch 2c; the manager's choice of 2026-12-19: the same rotation, <see cref="BodyOf"/> over the
/// clothing's makers and types in their records' order), its hood down (its default, Q201), in step 13's sheets' weave and
/// lining of the step (cloth13.py's <c>WEAVES</c> and <c>LININGS</c>: <see cref="ClothLadder"/>), the trim's kinds in turn
/// over the five steps (<see cref="TrimKindAt"/>, fabric, metal, fabric, …, so each is drawn; the trim <see cref="TrimOf"/>
/// the step's). The light armour a sheet a maker (the manager's choice of 2026-12-23, <see cref="LightSheetsOf"/>): its
/// three types in turn over the five steps, the seven makers over all six bodies, in step 13's light sheets' materials
/// (light13.py's ladders, the user's Q166: <see cref="LightLadder"/>), and a second sheet of the maker whose light armour
/// hides pieces of its body (Hearthforge), on the other sex. On every sheet a body's pieces a garment hides are left out,
/// on the engine's sheets and in Blender's scenes (render_scenes.py's <c>hide</c>; held apart, <see
/// cref="TheHiddenPiecesAreLeftOutAsBlenderLeftThemOut"/>). A sheet per shield type and maker: the five steps with a wooden
/// face and with a metal one (sh13.py's rim and grip ladders). The scenes are written as Blender's harness reads them
/// (<c>Reference/garment-scenes.json</c>, git-ignored: only its hash is committed, <c>Reference/garment-scenes.sha256</c>;
/// <c>STATVENTURE_GARMENT_SCENES=write</c> writes both); the models are the families' builds (make-blender-references.sh
/// builds them with <c>make-parts.sh glb</c>, or takes a build given) and its renders <c>Golden/r3d-garment-*.png</c>,
/// <c>r3d-shield-*.png</c> and their <c>-ink.png</c>.
/// </summary>
[Collection("GPU")]
public class GarmentReferenceTests(GpuFixture gpu, Xunit.Abstractions.ITestOutputHelper output)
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

    /// <summary>Step 13's clothing sheets' weave and lining by rarity step (cloth13.py's <c>WEAVES</c> and <c>LININGS</c>).</summary>
    internal static readonly (string Weave, string Lining)[] ClothLadder =
    [
        ("wool", "linen"), ("magithread", "steel-thread"), ("dragonvein", "velvet"), ("voidthread", "woven-mana"), ("woven-starlight", "gold-vulcan-thread"),
    ];

    /// <summary>
    /// Step 13's light armour sheets' materials by rarity step (light13.py's <c>METALS</c>, <c>LEATHERS</c>, <c>LININGS</c> and
    /// <c>FITTINGS</c>; the user's Q166): the shell in a metal, the leather armour's in a leather.
    /// </summary>
    internal static readonly (string Metal, string Leather, string Lining, string Fittings)[] LightLadder =
    [
        ("iron", "boiled-leather", "wool", "boiled-leather"), ("damascus-steel", "wolfhide", "silk", "iron"), ("blacksteel", "wyvern-hide", "velvet", "blacksteel"),
        ("vulcan-alloy", "drakehide", "woven-mana", "vulcan-alloy"), ("star-metal", "dragonhide", "woven-starlight", "star-metal"),
    ];

    /// <summary>
    /// The kind of trim a clothing sheet shows at a rarity step: the trim's kinds (its part's record's, in their order) in
    /// turn, so each kind is drawn (the manager's choice of 2026-12-19).
    /// </summary>
    internal static string TrimKindAt(ForgeTables t, int step) => t.ArmorParts[ItemFigures.ClothingTrim].Kinds[step % t.ArmorParts[ItemFigures.ClothingTrim].Kinds.Count];

    /// <summary>
    /// A trim of <paramref name="kind"/> at a rarity step: the first natural material of the kind and the step's rarity in the
    /// records' order, none only Outlaw's (cloth13.py's <c>TRIMS</c> where its kind is the step's: Damascus steel, golden
    /// thread, Vulcan alloy; linen and woven starlight for its iron and star metal).
    /// </summary>
    static string TrimOf(ForgeTables t, string kind, int step) =>
        t.Materials.Where(m => m.Value is { Natural: true, Armor: { OnlyOutlaw: false } armor } && armor.Kind == kind && m.Value.Rarity == PartModelPaths.Rarities[step])
            .OrderBy(m => m.Value.Armor!.Order).First().Key;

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
    /// The sample's body for the <paramref name="type"/>-th heavy armour (or clothing) type by the <paramref name="maker"/>-th
    /// maker of heavy armour (of clothing; both in their records' order): the bodies rotated, <c>(maker + 2 × type) mod 6</c>
    /// in <see cref="GarmentFamilyTests.Bodies"/>' order, so each type is worn by all six bodies and each maker's three types
    /// by three bodies of both sexes; each body on three heavy sheets (on three or four of the seven clothing makers').
    /// </summary>
    internal static string BodyOf(int maker, int type) => GarmentFamilyTests.Bodies[(maker + 2 * type) % GarmentFamilyTests.Bodies.Length];

    /// <summary>The types of a category of armour, in their records' order.</summary>
    static List<string> TypesOf(ForgeTables t, string category) => [.. t.Armors.Where(a => a.Value.Category == category).OrderBy(a => a.Value.Order).Select(a => a.Key)];

    /// <summary>The makers of a category of armour, in their records' order.</summary>
    static List<string> MakersOf(ForgeTables t, string category) =>
        [.. t.Makers.Where(m => m.Value.Armor?.Categories.Contains(category) == true).OrderBy(m => m.Value.Order).Select(m => m.Key)];

    /// <summary>The sample's garment sheets of a category: its makers' types, each on its body (<see cref="BodyOf"/>).</summary>
    static IEnumerable<(string Name, string Maker, string Type, string Body)> SheetsOf(ForgeTables t, string category) =>
        from maker in MakersOf(t, category).Select((maker, m) => (maker, m)) from type in TypesOf(t, category).Select((type, k) => (type, k))
        let body = BodyOf(maker.m, type.k)
        select ($"garment-{maker.maker}-{type.type}-{body}", maker.maker, type.type, body);

    /// <summary>
    /// The light armour's sheets (the manager's choice of 2026-12-23): one for each of its makers, in their records' order, on
    /// the bodies in turn (<see cref="GarmentFamilyTests.Bodies"/>), the types in turn over the rarity steps, a maker starting
    /// one type after the maker before it, so each type is drawn at every step; and a second one, on the other sex's body of
    /// the same build and one type further on, for the maker whose light armour hides pieces of its body.
    /// </summary>
    static IEnumerable<(string Name, string Maker, IReadOnlyList<string> Types, string Body)> LightSheetsOf(ForgeTables t)
    {
        var types = TypesOf(t, "light");
        var bodies = GarmentFamilyTests.Bodies;
        (string, string, IReadOnlyList<string>, string) Sheet(string maker, int first, int body) =>
            ($"garment-{maker}-light-{bodies[body % bodies.Length]}", maker, [.. Enumerable.Range(0, PartModelPaths.Rarities.Count).Select(step => types[(first + step) % types.Count])], bodies[body % bodies.Length]);
        foreach (var (maker, m) in MakersOf(t, "light").Select((maker, m) => (maker, m)))
        {
            yield return Sheet(maker, m, m);
            if (maker == GarmentFamilyTests.LightThatHides)
                yield return Sheet(maker, m + 1, m + bodies.Length / 2);
        }
    }

    static IEnumerable<Design> Designs(ForgeTables t)
    {
        var rules = new ForgeRules(t);
        // A forged piece worn by its body at a rarity step, from the front and from behind: the mannequin (its pieces the
        // garment hides left out) and the garment's pieces.
        IEnumerable<PartReferenceTests.Laid> Worn(ForgeSpec spec, string body, ItemModels models, int step)
        {
            var (worn, hides) = ItemFigures.Worn(t, rules.BuildArmorItem(spec), body, models);
            var mannequin = (Short($"{ItemPictures.MannequinFolder}/{body}"), ItemPictures.MannequinPalette());
            return new[] { Front, Behind }.Select((view, row) => new PartReferenceTests.Laid(row, step,
                [(mannequin.Item1, view, mannequin.Item2), .. worn.Select(w => (Short(w.Model), view, w.Palette))], Hides: hides));
        }
        foreach (var (name, maker, type, body) in SheetsOf(t, "heavy"))
            yield return new Design(name, FigureSheetSide, models => [.. Enumerable.Range(0, 5).SelectMany(step =>
            {
                var (plates, lining, fittings) = Ladder[step];
                return Worn(new ForgeSpec
                {
                    Type = type, Level = 50,
                    Parts = [new ForgePart("plates", maker, plates), new ForgePart("lining", maker, lining), new ForgePart("fittings", maker, fittings)],
                }, body, models, step);
            })]);
        foreach (var (name, maker, types, body) in LightSheetsOf(t))
            yield return new Design(name, FigureSheetSide, models => [.. Enumerable.Range(0, 5).SelectMany(step =>
            {
                var (metal, leather, lining, fittings) = LightLadder[step];
                return Worn(new ForgeSpec
                {
                    Type = types[step], Level = 50,
                    Parts = [new ForgePart("shell", maker, types[step] == "leather-armor" ? leather : metal), new ForgePart("lining", maker, lining), new ForgePart("fittings", maker, fittings)],
                }, body, models, step);
            })]);
        foreach (var (name, maker, type, body) in SheetsOf(t, "clothing"))
            yield return new Design(name, FigureSheetSide, models => [.. Enumerable.Range(0, 5).SelectMany(step =>
            {
                var (weave, lining) = ClothLadder[step];
                return Worn(new ForgeSpec
                {
                    Type = type, Level = 50,
                    Parts =
                    [
                        new ForgePart("weave", maker, weave), new ForgePart("lining", maker, lining),
                        new ForgePart(ItemFigures.ClothingTrim, maker, TrimOf(t, TrimKindAt(t, step), step)),
                    ],
                }, body, models, step);
            })]);
        var shieldTypes = t.Armors.Where(a => a.Value.Category == "shield").OrderBy(a => a.Value.Order).Select(a => a.Key).ToList();
        var shieldMakers = t.Makers.Where(m => m.Value.Armor?.Categories.Contains("shield") == true).OrderBy(m => m.Value.Order).Select(m => m.Key).ToList();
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

    /// <summary>The sheets on which a garment hides a piece of its body.</summary>
    public static TheoryData<string> HidingSheetNames => new(Sheets.Where(s => s.Models.Any(m => m.Hides is { Count: > 0 })).Select(s => s.Name));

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
    /// sheets' names). The sample's garments' every piece, every shield and every fit body are on a sheet, and nothing
    /// else; each heavy armour and clothing type and maker has its sheet, each type on all six bodies, each maker on both
    /// sexes, the bodies on as many sheets of a category, give or take one; the light armour a sheet a maker, each with all
    /// three types, each type at every step, all six bodies, and the maker whose light armour hides pieces on both sexes; a
    /// clothing sheet shows its hood down and each kind of trim, in turn; each figure's body leaves out the pieces its
    /// garment hides, and no other (at least one does).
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
        bool Light(string type) => Tables.Armors[type].Category == "light";
        string SheetOf((string Name, string Type, string Maker, string Rarity, string Body) g) => $"garment-{g.Maker}-{(Light(g.Type) ? "light" : g.Type)}-{g.Body}";
        var rarities = PartModelPaths.Rarities.ToList();
        bool Clothing(string type) => Tables.Armors[type].Category == "clothing";
        // The garments drawn: a sheet's type (a light sheet's of the step) by its maker on its body at each step, clothing's
        // trim of the step's kind with its hood down.
        var light = LightSheetsOf(Tables).ToList();
        var sampled = GarmentFamilyTests.Garments(Tables).Where(g => Names.Contains(SheetOf(g))
            && (!Light(g.Type) || light.Single(s => s.Name == SheetOf(g)).Types[rarities.IndexOf(g.Rarity)] == g.Type)
            && g.Name == PartModelPaths.Garment(g.Type, g.Maker, g.Rarity, g.Body, Clothing(g.Type) ? TrimKindAt(Tables, rarities.IndexOf(g.Rarity)) : null)).ToList();
        var all = sampled.SelectMany(g => packs.Load<ForgeGarment>(PartModelPaths.Folder + g.Name).Pieces.Select(p => Short(p.Model)))
            .Concat(GarmentFamilyTests.ShieldModels(Tables).Select(s => s.Name)).Concat(GarmentFamilyTests.Bodies.Select(b => Short($"{ItemPictures.MannequinFolder}/{b}")))
            .ToHashSet(StringComparer.Ordinal);
        Assert.Empty(all.Where(n => !drawn.Contains(n)));
        Assert.Empty(drawn.Where(n => !all.Contains(n)));
        Assert.Equal(Names, Sheets.Select(s => s.Name));
        Assert.Equal(6 * 3 + 7 + 1 + 7 * 3 + 3 * 6, Names.Count);      // (the shields' six makers, Outlaw's with them)
        Assert.Equal((6 * 3 + 7 + 1 + 7 * 3) * 5, sampled.Count);
        // The rotation: each type on all six bodies, each maker on both sexes, each body on as many sheets of the category as
        // any other, give or take one (on three heavy sheets).
        var sheets = SheetsOf(Tables, "heavy").Concat(SheetsOf(Tables, "clothing")).ToList();
        Assert.Equal(sheets.Select(s => s.Name).Concat(light.Select(s => s.Name)).Order(StringComparer.Ordinal),
            Names.Where(n => n.StartsWith("garment-", StringComparison.Ordinal)).Order(StringComparer.Ordinal));
        foreach (var category in new[] { "heavy", "clothing" })
        {
            var types = TypesOf(Tables, category);
            var ofCategory = sheets.Where(s => types.Contains(s.Type)).ToList();
            Assert.Equal(MakersOf(Tables, category).Count * types.Count, ofCategory.Count);
            Assert.All(types, type => Assert.Equal(GarmentFamilyTests.Bodies.Order(StringComparer.Ordinal),
                ofCategory.Where(s => s.Type == type).Select(s => s.Body).Distinct().Order(StringComparer.Ordinal)));
            Assert.All(MakersOf(Tables, category), maker => Assert.Equal(["female", "male"],
                ofCategory.Where(s => s.Maker == maker).Select(s => s.Body.Split('-')[1]).Distinct().Order(StringComparer.Ordinal)));
            var counts = GarmentFamilyTests.Bodies.Select(b => ofCategory.Count(s => s.Body == b)).ToList();
            Assert.True(counts.Max() - counts.Min() <= 1, $"{category}: the bodies on {string.Join(", ", counts)} sheets");
        }
        Assert.All(GarmentFamilyTests.Bodies, b => Assert.Equal(3, sheets.Count(s => s.Body == b && TypesOf(Tables, "heavy").Contains(s.Type))));
        // The light armour: a sheet a maker with all its types, each type at every step, on all six bodies; a second one, on the
        // other sex, for the maker whose light armour hides pieces of its body, and for no other.
        Assert.Equal(MakersOf(Tables, "light"), light.Select(s => s.Maker).Distinct());
        Assert.All(light, s => Assert.Equal(TypesOf(Tables, "light").Order(StringComparer.Ordinal), s.Types.Distinct().Order(StringComparer.Ordinal)));
        Assert.All(rarities.Select((_, step) => step), step => Assert.Equal(TypesOf(Tables, "light").Count, light.Select(s => s.Types[step]).Distinct().Count()));
        Assert.Equal(GarmentFamilyTests.Bodies.Order(StringComparer.Ordinal), light.Select(s => s.Body).Distinct().Order(StringComparer.Ordinal));
        var hiding = light.Where(s => Sheets.Single(sheet => sheet.Name == s.Name).Models.Any(m => m.Hides is { Count: > 0 })).Select(s => (s.Maker, s.Body.Split('-')[1])).ToList();
        Assert.Equal([(GarmentFamilyTests.LightThatHides, "female"), (GarmentFamilyTests.LightThatHides, "male")], hiding.Order());
        Assert.Equal(light.Count, light.Select(s => s.Maker).Distinct().Count() + 1);
        // A clothing sheet: its hood down, the trim's kinds in turn over the steps (in their order), so each is drawn.
        var kinds = Tables.ArmorParts[ItemFigures.ClothingTrim].Kinds;
        Assert.All(sampled.Where(g => Clothing(g.Type)).GroupBy(SheetOf), sheet => Assert.Equal(
            rarities.Select((rarity, step) => PartModelPaths.Garment(sheet.First().Type, sheet.First().Maker, rarity, sheet.First().Body, kinds[step % kinds.Count])),
            sheet.OrderBy(g => rarities.IndexOf(g.Rarity)).Select(g => g.Name)));
        Assert.True(kinds.Count > 1 && sampled.Where(g => Clothing(g.Type)).GroupBy(SheetOf).All(sheet => kinds.All(kind => sheet.Any(g => g.Name.EndsWith("-" + kind, StringComparison.Ordinal)))));
        // Each figure (a step's, from the front and from behind) its body first, leaving out the pieces its garment hides
        // and no other; at least one figure leaves one out.
        foreach (var sheet in Sheets.Where(s => s.Name.StartsWith("garment-", StringComparison.Ordinal)))
            foreach (var figure in sheet.Models.GroupBy(m => m.Item))
            {
                var garment = sampled.Single(g => SheetOf(g) == sheet.Name && g.Rarity == rarities[figure.Key / 2]);
                var hides = packs.Load<ForgeGarment>(PartModelPaths.Folder + garment.Name).Hides;
                var body = garment.Body;
                Assert.Equal(Short($"{ItemPictures.MannequinFolder}/{body}"), figure.First().Name);
                Assert.Equal(hides, figure.First().Hides ?? []);
                Assert.All(figure.Skip(1), m => Assert.Null(m.Hides));
            }
        Assert.Contains(Sheets.SelectMany(s => s.Models), m => m.Hides is { Count: > 0 });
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

    /// <summary>
    /// A body's pieces its garment hides are left out on both sides (the manager's choice of 2026-12-19): the sheets' limits
    /// (<see cref="LimitsOf"/>, set on the heavy sheets' chainmail) are far wider than a hidden piece's mark, so a piece drawn
    /// by the engine or by Blender alone passes them. On each sheet whose bodies hide anything, the engine draws the sheet a
    /// second time with nothing hidden, the shading and the lines. The pixels where the two drawings differ (a hidden piece
    /// showing through, its lines, its shadows) are not none in both (the Elven coat's shorts change only its lines: their
    /// outline shows through the coat), and over the shading's, Blender's is nearer the drawing that leaves the pieces out
    /// than the one that doesn't (the summed difference of each pixel's largest channel). Freestyle's lines aren't compared
    /// so: it draws a piece showing through at its silhouette, the engine at its outline beyond, and with the hides ignored
    /// in Blender they were as near one drawing as the other (the Vampiric robe's, 2026-12-19). A row a sheet (none at all
    /// would fail), so that a run on a CPU Vulkan can take them a few at a time.
    /// </summary>
    [Theory]
    [MemberData(nameof(HidingSheetNames))]
    public void TheHiddenPiecesAreLeftOutAsBlenderLeftThemOut(string name)
    {
        var sheet = Sheets.Single(s => s.Name == name);
        using var data = Data();
        // Over the pixels where the two drawings differ: how many, and the reference's summed difference from each.
        static (int Pixels, double Left, double Whole) Over(int count, Func<int, bool> differs, Func<int, double> left, Func<int, double> whole)
        {
            var (pixels, l, w) = (0, 0.0, 0.0);
            for (var i = 0; i < count; i++)
                if (differs(i))
                    (pixels, l, w) = (pixels + 1, l + left(i), w + whole(i));
            return (pixels, l, w);
        }
        static int Off(byte[] a, byte[] b, int i) =>
            Math.Max(Math.Abs(a[i * 4] - b[i * 4]), Math.Max(Math.Abs(a[i * 4 + 1] - b[i * 4 + 1]), Math.Abs(a[i * 4 + 2] - b[i * 4 + 2])));
        var whole = sheet with { Models = [.. sheet.Models.Select(m => m with { Hides = null })] };
        var shadeRef = Golden.GoldenPath("r3d-" + sheet.Name);
        Assert.True(File.Exists(shadeRef), $"no Blender reference for {sheet.Name}: run the tests, then Tools/Scripts/make-blender-references.sh {sheet.Name}");
        var blender = ImageFile.Load(shadeRef).Pixels;
        var (left, all) = (PartReferenceTests.Render(gpu.Device, data, sheet, inkOnly: false).Pixels,
            PartReferenceTests.Render(gpu.Device, data, whole, inkOnly: false).Pixels);
        var shade = Over(blender.Length / 4, i => Off(left, all, i) > 0, i => Off(blender, left, i), i => Off(blender, all, i));
        var (inkLeft, inkAll) = (PartReferenceTests.Render(gpu.Device, data, sheet, inkOnly: true).Pixels,
            PartReferenceTests.Render(gpu.Device, data, whole, inkOnly: true).Pixels);
        var lines = Enumerable.Range(0, inkLeft.Length / 4).Count(i => Off(inkLeft, inkAll, i) > 0);
        output.WriteLine($"{sheet.Name}: shading {shade.Pixels} pixels, Blender off by {shade.Left:F0} left out, {shade.Whole:F0} whole; lines {lines} pixels");
        Assert.True(shade.Pixels + lines > 0, $"{sheet.Name}: the engine draws the sheet the same with its bodies' hidden pieces left out and not");
        Assert.True(shade.Pixels == 0 || shade.Left < shade.Whole,
            $"{sheet.Name}: over the {shade.Pixels} pixels the hidden pieces change, Blender's shading is off the engine's by {shade.Left:F0} with them left out, {shade.Whole:F0} with them drawn");
    }
}
