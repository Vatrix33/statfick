using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Animation;
using Statventure.Core;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Looks;
using Statventure.Game.Figures;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Render3D;
using Statventure.Sandbox.Figure;
using Statventure.Scene;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;

namespace Statventure.Game.Tests;

/// <summary>
/// The families' items worn (GM3 step 18, batch 1; Docs/Game/Arms.md, "How it works", step 18), as step 9's hero renders
/// showed them: forged weapons (the forge's own items, <see cref="ForgeRules.BuildItem"/>, as the game's figures assemble
/// and colour them, <see cref="ItemFigures"/>) in the hands of GM2's heroes, the slender hobbit (0.773 in the hand) and
/// the strong Goliath (1.162), posed by the family's clips: one in each hand's kind (a one-handed sword, a dagger and a
/// mace in strikes, a two-handed axe, the flail at rest, a staff, a wand, a crossbow, a bow at rest; since batch 2a a
/// shield on each, a wooden face and a metal one, <see cref="ItemFigures.Shield"/>). The list is written
/// as Blender's assembly reads it (<c>Reference/forged-looks.json</c>, <c>STATVENTURE_FORGED_LOOKS=write</c>: the
/// AssemblyTests' list with composite items, each model's tones given); Blender's side places the parts on its own
/// (assemble.py and render.py's figure_models: the socket, the race's size in the hand from its record, each join at
/// rest) into <c>Reference/forged-scenes.json</c> and renders <c>Golden/r3d-forged-*.png</c>; the engine's figure is held
/// to that assembly (the same models, each part where Blender put it) and to its pictures under the detailed figures'
/// limits (<see cref="ReferenceLimits.DetailedFigure"/>).
/// </summary>
[Collection("GPU")]
public class ForgedAssemblyTests(GpuFixture gpu)
{
    /// <summary>Set to <c>write</c>: the list is written.</summary>
    public const string WriteVariable = "STATVENTURE_FORGED_LOOKS";

    static string Reference => Path.Combine(RaceOracle.Engine, "Tests", "Statventure.Tests", "Reference");
    static string ListPath => Path.Combine(Reference, "forged-looks.json");
    static string ScenesPath => Path.Combine(Reference, "forged-scenes.json");

    /// <summary>The family's clip library, as the list names it (relative to Reference/).</summary>
    const string GameLibrary = "../../../Assets/Models/humanoid/clips.glb";

    /// <summary>The view's background: the sheet's portrait panel's ground, as the assembled looks'.</summary>
    const string Background = "#2a1f1a";


    static ForgeTables Tables => PartFamilyTests.Game;

    /// <summary>
    /// A sample: its scene's name, the hero's look, the forged item's type and parts (by shape, maker and material; a
    /// caster's stone's tier), its socket, the view, a clip at a time (on one of the clip's keys, 60 a second: between keys
    /// the engine slerps a joint's turn where Blender's import interpolates the quaternion's parts, 0.04 mm apart at the
    /// Goliath's swung sword's grip) and the framing's margin, a share of the figure at rest on each side (the figure mode's
    /// 0.06 would cut a raised axe, a swung sword or a held staff's head off).
    /// </summary>
    public sealed record Sample(string Name, LookHero Look, string Type, ForgePart[] Parts, string Socket, string View, string Clip, double Time, float Margin = 0.25f);

    static LookHero Preset(string name) =>
        RecordSerializer.FromJson<LookPreset>(File.ReadAllBytes(Path.Combine(RaceOracle.Engine, "Assets", "Data", "data", "looks", "presets", name + ".json"))).Look;

    /// <summary>Step 9's heroes: the hobbit's and the Goliath's first presets on the slender and the strong body.</summary>
    static readonly LookHero Hobbit = Preset("hobbit-male-1") with { Body = "hobbit-male-slender" };

    static readonly LookHero Goliath = Preset("goliath-male-1") with { Body = "goliath-male-strong" };

    public static IReadOnlyList<Sample> Samples { get; } =
    [
        new("forged-hobbit-longsword", Hobbit, "longsword",
            [new("long-blade", "roundtable", "damascus-steel"), new("crossguard", "roundtable", "iron"), new("short-handle", "roundtable", "oakwood")],
            "socket.hand.R", "three-quarter", "idle", 0.60),
        new("forged-goliath-longsword-swing", Goliath, "longsword",
            [new("long-blade", "elven", "mythilium"), new("crossguard", "elven", "lumium"), new("short-handle", "elven", "elven-birch")],
            "socket.hand.R", "three-quarter", "swing", 10 / 60.0),
        new("forged-goliath-greataxe", Goliath, "greataxe",
            [new("axe-head", "dwarven", "dwarven-steel"), new("pommel", "dwarven", "iron"), new("long-handle", "dwarven", "oakwood")],
            "socket.hand.R", "three-quarter", "hold-two-handed", 0.50),
        new("forged-hobbit-mace-swing", Hobbit, "mace",
            [new("blunt-head", "hellmade", "hellstone"), new("pommel", "hellmade", "iron"), new("medium-handle", "hellmade", "quenchwood")],
            "socket.hand.R", "three-quarter", "swing", 17 / 60.0, 0.35f),
        new("forged-goliath-dagger-stab", Goliath, "dagger",
            [new("short-blade", "abyss", "blacksteel"), new("crossguard", "abyss", "iron"), new("short-handle", "abyss", "oakwood")],
            "socket.hand.R", "three-quarter", "stab", 5 / 60.0),
        new("forged-hobbit-flail", Hobbit, "flail",
            [new("blunt-head", "hearthforge", "vulcan-alloy"), new("pommel", "hearthforge", "iron"), new("short-handle", "hearthforge", "foundationbark")],
            "socket.hand.R", "three-quarter", "idle", 0.60),
        new("forged-goliath-staff", Goliath, "staff",
            [new("jewel", "church-of-talos", "ruby", 3), new("staff-handle", "dwarven", "dwarven-steel"), new("inscription", "elven", "red-ink")],
            "socket.hand.R", "three-quarter", "hold-staff", 0.60, 0.5f),
        new("forged-hobbit-wand", Hobbit, "wand",
            [new("gem", "institute-of-magic", "diamond", 2), new("wand-handle", "elven", "elven-birch"), new("inscription", "hellmade", "golden-ink")],
            "socket.hand.R", "three-quarter", "hold-staff", 0.60),
        new("forged-goliath-crossbow", Goliath, "crossbow",
            [new("heft", "boreal-bolt", "boreal-pine"), new("mechanism", "dwarven", "iron"), new("strong-string", "elven", "linen")],
            "socket.hand.R", "three-quarter", "hold-crossbow", 0.50),
        new("forged-hobbit-longbow", Hobbit, "longbow",
            [new("long-limb", "elven", "elven-birch"), new("reinforcement", "elven", "iron"), new("light-string", "elven", "magithread")],
            "socket.hand.L", "three-quarter", "idle", 0.60),
        new("forged-hobbit-kite-shield", Hobbit, "kite-shield",
            [new("face", "dwarven", "reinforced-wood"), new("rim", "dwarven", "damascus-steel"), new("grip", "dwarven", "wolfhide")],
            "socket.shield.L", "three-quarter", "idle", 0.60),
        new("forged-goliath-tower-shield", Goliath, "tower-shield",
            [new("face", "hellmade", "vulcan-alloy"), new("rim", "hellmade", "vulcan-alloy"), new("grip", "hellmade", "drakehide")],
            "socket.shield.L", "three-quarter", "idle", 0.60),
    ];

    public static TheoryData<string> SampleNames => new(Samples.Select(s => s.Name));

    /// <summary>A sample's forged item, as the forge builds it at level 60: a weapon, or a shield.</summary>
    internal static ForgeItem Item(Sample sample) => new ForgeRules(Tables).BuildItem(new ForgeSpec { Type = sample.Type, Level = 60, Parts = sample.Parts });

    /// <summary>A sample's gear: its forged item's figure (the families' models, the game's palettes) on its socket.</summary>
    internal static FigureGear Gear(Sample sample) => new()
    {
        Items = [Item(sample) switch
        {
            ForgeArmorItem shield => ItemFigures.Shield(Tables, shield, sample.Socket, ItemModels.Game),
            var weapon => ItemFigures.Weapon(Tables, Assert.IsType<ForgeWeaponItem>(weapon), sample.Socket, ItemModels.Game),
        }],
    };

    /// <summary>The game's packs, as the game mounts them (each family's beside models.pak and data.pak).</summary>
    internal static VirtualFileSystem Data() => new([.. Directory.GetFiles(TestPaths.Packs, "*.pak").Order(StringComparer.Ordinal).Select(Mount.Pack)]);

    static string Hex(Vector4 linear)
    {
        var c = Colors.ToSrgb(linear);
        return $"#{(int)MathF.Round(c.X * 255):x2}{(int)MathF.Round(c.Y * 255):x2}{(int)MathF.Round(c.Z * 255):x2}";
    }

    /// <summary>A palette's tones as Blender's harness reads a new-style model's.</summary>
    static JsonObject Tones(Palette palette)
    {
        var tones = new JsonObject();
        foreach (var (slot, tone) in palette.Slots.OrderBy(s => s.Key, StringComparer.Ordinal))
        {
            var json = new JsonObject { ["lit"] = Hex(tone.Lit), ["shadow"] = Hex(tone.Shadow ?? tone.Lit) };
            if (tone.Band is { } band)
                json["band"] = band;
            if (tone.Shine is { } shine)
                json["shine"] = new JsonObject { ["colour"] = Hex(shine.Color), ["roughness"] = shine.Roughness, ["threshold"] = shine.Threshold };
            if (tone.Glow is { } glow)
                json["glow"] = new JsonArray(glow.X, glow.Y, glow.Z);
            tones[slot] = json;
        }
        return tones;
    }

    /// <summary>
    /// The list Blender's side reads (AssemblyTests' form, the game's data alone): each sample's look, its forged item as
    /// a composite one (its root model on its socket in its tones, each part's model, join, part it joins, tones, aim and
    /// whether it is drawn only while followed), the view and the clip.
    /// </summary>
    internal static string ListJson()
    {
        var scenes = new JsonArray();
        foreach (var s in Samples)
        {
            var item = Gear(s).Items.Single();
            scenes.Add(new JsonObject
            {
                ["name"] = s.Name,
                ["look"] = JsonNode.Parse(RecordSerializer.ToJson(s.Look)),
                ["gear"] = new JsonObject
                {
                    ["garments"] = new JsonArray(),
                    ["items"] = new JsonArray(new JsonObject
                    {
                        ["model"] = item.Model, ["socket"] = item.Socket, ["tones"] = Tones(item.Palette!),
                        ["parts"] = new JsonArray([.. item.Parts.Select(p => (JsonNode)new JsonObject
                        {
                            ["model"] = p.Model, ["join"] = p.Join, ["on"] = p.On, ["tones"] = Tones(p.Palette!), ["whileFollowed"] = p.WhileFollowed,
                            ["aim"] = p.Aim is { } aim ? new JsonObject { ["part"] = aim.Part, ["node"] = aim.Node, ["axis"] = new JsonArray(aim.Axis.X, aim.Axis.Y, aim.Axis.Z) } : null,
                        })]),
                    }),
                    ["colours"] = new JsonObject(),
                },
                ["view"] = s.View,
                ["width"] = 360,
                ["height"] = 480,
                ["clip"] = s.Clip,
                ["time"] = s.Time,
                ["clips"] = GameLibrary,
                ["margin"] = s.Margin,
            });
        }
        var list = new JsonObject
        {
            ["format"] = "statventure.assembly",
            ["version"] = 1,
            ["data"] = new JsonArray("../../../Assets/Data"),
            // The game's models and the families' (make-blender-references.sh lays the families' build beside Assets/Models' humanoid/ and names that folder here).
            ["models"] = "../../../Assets/Models",
            ["background"] = Background,
            ["scenes"] = scenes,
        };
        return list.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n";
    }

    /// <summary>
    /// The list is what the samples make (written with STATVENTURE_FORGED_LOOKS=write; then make-blender-references.sh
    /// assembles and renders it): a change to the items, the palettes, the looks or the clips fails here until it is
    /// written and rendered again. Each sample's item is the forge's own, its figure refused nowhere.
    /// </summary>
    [Fact]
    public void TheListIsUpToDate()
    {
        var list = ListJson();
        if (Environment.GetEnvironmentVariable(WriteVariable) == "write")
            File.WriteAllText(ListPath, list);
        Assert.True(File.Exists(ListPath) && File.ReadAllText(ListPath) == list,
            $"Reference/forged-looks.json isn't what the samples make: run the game's tests with {WriteVariable}=write (ForgedAssemblyTests), then make-blender-references.sh with the forged scenes' names");
        // Each weapon kind's hold among them, on both heroes.
        Assert.Equal(["crossbow", "dagger", "flail", "greataxe", "kite-shield", "longbow", "longsword", "mace", "staff", "tower-shield", "wand"],
            Samples.Select(s => s.Type).Distinct().Order(StringComparer.Ordinal));
        Assert.Equal(["metal", "wood"], Samples.Where(s => s.Socket == "socket.shield.L").Select(s => Tables.Materials[s.Parts[0].Material].Armor!.Kind).Order(StringComparer.Ordinal));
        Assert.Equal(["goliath-male-strong", "hobbit-male-slender"], Samples.Select(s => s.Look.Body).Distinct().Order(StringComparer.Ordinal));
    }

    /// <summary>A sample's figure in its view: built from the game's packs, its springs off (its chain at rest, as Blender's assembly draws it), posed, turned and framed as the figure mode frames one with its items (<see cref="Portraits.RestPoints(Actor, bool)"/>).</summary>
    internal sealed class Shown : IDisposable
    {
        public Shown(GpuDevice device, VirtualFileSystem data, Sample sample)
        {
            Figure = HeroFigure.Build(device, data, sample.Look, Gear(sample));
            Figure.Actor.SpringPresets = null;
            var library = AnimationClip.AllOf(Path.GetFullPath(Path.Combine(Reference, GameLibrary))).Single(c => c.Name == sample.Clip);
            Figure.Actor.Animator.Stack.Layers.Add(new FigureClips([library]).Layer(Figure.Skeleton));
            Style = GameStyle.Load(data);
            View = new View3D(device) { Background = Colors.LinearFromHex(Background), Sun = Style.SunLight, Style = Style.Cel };
            var spec = new FigureSpec { Body = "", Look = GameStyleTests.Look, View = sample.View, Width = 360, Height = 480, Margin = sample.Margin };
            var lift = Matrix4x4.CreateTranslation(0, -Figure.Actor.Ground, 0);
            var focus = FigureFraming.FocusPoint(Figure.Actor.Model.Data, "head") is { } head ? Vector3.Transform(head, lift) : (Vector3?)null;
            View.Camera = FigureFraming.CameraFor(spec, sample.View, Portraits.RestPoints(Figure.Actor), focus);
            Scene = new SceneView(View) { Rate = 0 };
            var node = Scene.Root.Add("figure");
            node.Attach(Figure.Actor);
            node.SetLocal(Vector3.Zero, Quaternion.CreateFromAxisAngle(Vector3.UnitY, FigureFraming.TurnOf(sample.View) * MathF.PI / 180), Vector3.One);
            Figure.Actor.Animator.Seek(sample.Time);
            Scene.Advance(0);
        }

        public HeroFigure Figure { get; }
        public RenderStyle Style { get; }
        public View3D View { get; }
        public SceneView Scene { get; }

        public void Dispose()
        {
            View.Dispose();
            Figure.Dispose();
        }
    }

    static string FileOf(string model) => model["models/".Length..] + ".glb";

    static Vector3 V(JsonElement e) => new(e[0].GetSingle(), e[1].GetSingle(), e[2].GetSingle());

    static void Near(string what, Vector3 expected, Vector3 actual, float tolerance) =>
        Assert.True(Vector3.Distance(expected, actual) <= tolerance * MathF.Max(1, expected.Length()), $"{what}: expected {expected}, got {actual}");

    /// <summary>
    /// Each figure holds what Blender's assembly of it holds (Reference/forged-scenes.json): the body's model, then the
    /// item's root and each part drawn, by their files; the camera the framing gives; each model's place (the root on its
    /// socket at the race's size, each part at its join) within a micrometre, number for number.
    /// </summary>
    [Fact]
    public void TheFiguresHoldWhatBlendersAssemblyHolds()
    {
        Assert.True(File.Exists(ScenesPath), "no Reference/forged-scenes.json: run the tests, then make-blender-references.sh (it assembles the forged looks)");
        using var scenes = JsonDocument.Parse(File.ReadAllText(ScenesPath));
        Assert.Equal("parts", scenes.RootElement.GetProperty("modelFolder").GetString());
        Assert.Equal(Samples.Select(s => s.Name), scenes.RootElement.GetProperty("scenes").EnumerateArray().Select(s => s.GetProperty("name").GetString()));
        using var data = Data();
        foreach (var sample in Samples)
        {
            var scene = scenes.RootElement.GetProperty("scenes").EnumerateArray().Single(s => s.GetProperty("name").GetString() == sample.Name);
            using var shown = new Shown(gpu.Device, data, sample);
            var plan = shown.Figure.Plan;
            var item = plan.Items.Single();
            var placed = shown.Figure.Actor.PlaceItem(0);
            var drawn = Enumerable.Range(0, item.Parts.Count + 1).Where(k => placed.Shown[k]).ToList();
            var models = scene.GetProperty("models").EnumerateArray().ToList();
            Assert.Equal([FileOf(plan.Body), .. plan.GarmentModels.Select(FileOf), .. drawn.Select(k => FileOf(k == 0 ? item.Model : item.Parts[k - 1].Model))],
                models.Select(m => m.GetProperty("file").GetString()));
            var camera = scene.GetProperty("camera");
            Near(sample.Name, V(camera.GetProperty("position")), shown.View.Camera.Position, 1e-4f);
            Near(sample.Name, V(camera.GetProperty("target")), shown.View.Camera.Target, 1e-4f);
            Assert.True(MathF.Abs(camera.GetProperty("orthographicHeight").GetSingle() - shown.View.Camera.OrthographicHeight) < 1e-4f, $"{sample.Name}: the framed height");
            var first = 1 + plan.GarmentModels.Count();
            for (var d = 0; d < drawn.Count; d++)
            {
                var transform = placed.Transforms[drawn[d]];
                var matrix = models[first + d].GetProperty("matrix").EnumerateArray().Select(c => c.EnumerateArray().Select(v => v.GetSingle()).ToArray()).ToArray();
                var what = $"{sample.Name}, part {drawn[d]}";
                Near(what, new Vector3(matrix[3][0], matrix[3][1], matrix[3][2]), transform.Translation, 1e-5f);
                for (var axis = 0; axis < 3; axis++)
                    Near(what, new Vector3(matrix[axis][0], matrix[axis][1], matrix[axis][2]),
                        axis == 0 ? new(transform.M11, transform.M12, transform.M13) : axis == 1 ? new(transform.M21, transform.M22, transform.M23) : new(transform.M31, transform.M32, transform.M33), 1e-5f);
            }
        }
    }

    [Theory]
    [MemberData(nameof(SampleNames))]
    public void TheEngineShadesTheForgedLookAsBlenderDid(string name)
    {
        var sample = Samples.Single(s => s.Name == name);
        var reference = Golden.GoldenPath("r3d-" + name);
        Assert.True(File.Exists(reference), $"no Blender reference for {name}: run the tests, then Tools/Scripts/make-blender-references.sh {name}");
        using var data = Data();
        using var shown = new Shown(gpu.Device, data, sample);
        var actual = AssemblyTests.Render(gpu.Device, shown.View, 360, 480, lines: false);
        var problems = Render3DReferenceTests.Compare(ImageFile.Load(reference), actual, Limits);
        var actualPath = Golden.ActualPath("r3d-" + name);
        if (problems.Length > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
            ImageFile.SavePng(actualPath, actual);
        Assert.True(problems.Length == 0, $"{name}: {problems}; render in {actualPath}");
    }

    [Theory]
    [MemberData(nameof(SampleNames))]
    public void TheEngineInksTheForgedLookAsFreestyleDid(string name)
    {
        var sample = Samples.Single(s => s.Name == name);
        var reference = Golden.GoldenPath("r3d-" + name + "-ink");
        Assert.True(File.Exists(reference), $"no Freestyle reference for {name}: run the tests, then Tools/Scripts/make-blender-references.sh {name}");
        using var data = Data();
        using var shown = new Shown(gpu.Device, data, sample);
        var actual = AssemblyTests.Render(gpu.Device, shown.View, 360, 480, inkOnly: true);
        var problems = Render3DReferenceTests.CompareInk(Render3DReferenceTests.InkCoverage(ImageFile.Load(reference), alpha: true),
            Render3DReferenceTests.InkCoverage(actual, alpha: false), actual.Width, Limits);
        var actualPath = Golden.ActualPath("r3d-" + name + "-ink");
        if (problems.Length > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
            ImageFile.SavePng(actualPath, actual);
        Assert.True(problems.Length == 0, $"{name}: {problems}; lines in {actualPath}");
    }

    /// <summary>The limits the worn items are held to: the detailed figures'.</summary>
    internal static ReferenceLimits Limits => ReferenceLimits.DetailedFigure;
}
