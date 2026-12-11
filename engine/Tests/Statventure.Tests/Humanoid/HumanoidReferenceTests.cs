using System.Text.Json;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Sandbox.Figure;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;
using Statventure.Tests.Sandbox;

namespace Statventure.Tests.Humanoid;

/// <summary>
/// The humanoid family's models as the engine draws them against Blender's renders (GM2 step 4a; Docs/Game/Hero.md, "How
/// it works", step 4a): the human man and woman assembled as the game assembles a figure (GM2-P8: the body with its
/// plain outfit, the face and the hair as garments on its bones) in the game's look, from the four sides at rest and in a
/// close-up of the face; then wearing the sample gear (the chain shirt as a garment, the sword and the shield on their
/// sockets: "Rendered gear") posed by the clip library's test clip, at three-quarter and from the battle's side. Drawn by
/// the sandbox's figure mode (the engine's own view of a figure) and written as Blender's harness reads them
/// (Reference/humanoid-scenes.json; make-blender-references.sh renders them into Golden/r3d-humanoid-*.png and -ink.png);
/// held to the detailed figures' limits (<see cref="ReferenceLimits.DetailedFigure"/>, measured on these scenes and
/// approved by the user, 2026-11-16, Q55, and tightened after GM2's ink task, 2026-11-18, Q58 and Q60): the shading (lines off) by <see cref="Render3DReferenceTests.Compare"/>, the lines
/// by <see cref="Render3DReferenceTests.CompareInk"/>.
/// </summary>
[Collection("GPU")]
public class HumanoidReferenceTests(GpuFixture gpu)
{
    static FigureSpec Spec(string sex, string view, bool gear, int width, int height) => new()
    {
        Body = HumanoidFiles.Body(sex),
        Garments = gear ? [HumanoidFiles.Face(sex), HumanoidFiles.Hair(sex), HumanoidFiles.ChainShirt(sex)] : [HumanoidFiles.Face(sex), HumanoidFiles.Hair(sex)],
        Items = gear ? [(HumanoidFiles.Sword, "socket.hand.R"), (HumanoidFiles.Shield, "socket.shield.L")] : [],
        Clips = gear ? HumanoidFiles.TestClips : null,
        Look = HumanoidFiles.Ember,
        View = view,
        Width = width,
        Height = height,
    };

    public static IReadOnlyList<FigureReferenceTests.FigureScene> Scenes { get; } = MakeScenes();

    static List<FigureReferenceTests.FigureScene> MakeScenes()
    {
        var scenes = new List<FigureReferenceTests.FigureScene>();
        foreach (var sex in new[] { "male", "female" })
        {
            foreach (var view in new[] { "front", "three-quarter", "side", "back" })
                scenes.Add(new($"humanoid-{sex}-{view}", Spec(sex, view, gear: false, 360, 480), 0));
            scenes.Add(new($"humanoid-{sex}-close-up", Spec(sex, "close-up", gear: false, 320, 320), 0));
            scenes.Add(new($"humanoid-{sex}-gear", Spec(sex, "three-quarter", gear: true, 360, 480), 0.5));
            scenes.Add(new($"humanoid-{sex}-gear-side", Spec(sex, "side", gear: true, 360, 480), 1.25));
        }
        scenes.AddRange(Posed());
        scenes.Add(Swung);
        return scenes;
    }

    /// <summary>
    /// The one skinning check on a simulated pose (GM3-P6, GM3 step 5): the lizardman with his first face and the lizard's
    /// tail, its chain swung by the game's preset (Assets/Data's data/springs) in evade's leap, from the side. The engine's
    /// swung chain is written into the scene (<see cref="FigureView.SceneOf"/>), so Blender skins the same turns: the tail's
    /// weights along its chain held to Blender's armature deformation.
    /// </summary>
    static FigureReferenceTests.FigureScene Swung => new("humanoid-lizardman-tail-swung", new FigureSpec
    {
        Body = HumanoidFiles.Glb("bodies/lizardman-male-average"),
        Garments = [HumanoidFiles.Glb("parts/face/lizardman-male-1/lizardman-male-average"), HumanoidFiles.Glb("parts/tail/lizard/lizardman-male-average")],
        Clips = HumanoidClipList.Library,
        Play = [new FigurePlay("evade"), new FigurePlay("evade")],
        Springs = Path.Combine(HumanoidFiles.Engine, "Assets", "Data"),
        Look = HumanoidFiles.Ember,
        View = "side",
        Width = 480,
        Height = 480,
    }, 11 / 60.0);

    /// <summary>
    /// The figures posed by the family's clips (GM2 step 4b; the library models.pak holds, the clip played twice in turn so
    /// that its last frame is a meeting, where the first is at its end, not the cycle's start again): the skin in the most
    /// bent poses. The man in the chain shirt with the sword and the shield in guard-hold, at death's last frame (lying, so
    /// a wider picture from the side) and in evade's leap; in the chain shirt with empty hands (their weapons are GM3's) in
    /// swing-two-handed with the arms overhead and in bow at full draw (the string held to frame 34, loosed at 36); the
    /// woman geared and standing relaxed (stand); the man and the woman geared at swing's hit (frame 17, three-quarter,
    /// 360 × 480), the chain shirt's skirt in the lunge, owed to GM2-P24's task until the engine posed its normals as
    /// Blender does (the GM2 normals task, 2026-11-22; Docs/Game/Hero.md, "How it works", "The posed normals").
    /// </summary>
    static FigureReferenceTests.FigureScene[] Posed() =>
    [
        PosedScene("male", "swing-hit", "swing", 17, "three-quarter", 360, 480),
        PosedScene("male", "swing-two-handed-overhead", "swing-two-handed", 12, "three-quarter", 360, 480, items: false),
        PosedScene("male", "bow-draw", "bow", 34, "side", 480, 480, items: false),
        PosedScene("male", "guard-hold", "guard-hold", 60, "three-quarter", 360, 480),
        PosedScene("male", "death-down", "death", 60, "side", 720, 400),
        PosedScene("male", "evade-leap", "evade", 11, "side", 360, 480),
        PosedScene("female", "swing-hit", "swing", 17, "three-quarter", 360, 480),
        PosedScene("female", "stand", "stand", 60, "three-quarter", 360, 480),
    ];

    static FigureReferenceTests.FigureScene PosedScene(string sex, string name, string clip, int frame, string view, int width, int height, bool items = true) =>
        new($"humanoid-{sex}-{name}", Spec(sex, view, gear: true, width, height) with
        {
            Items = items ? [(HumanoidFiles.Sword, "socket.hand.R"), (HumanoidFiles.Shield, "socket.shield.L")] : [],
            Clips = HumanoidClipList.Library,
            Play = [new FigurePlay(clip), new FigurePlay(clip)],
        }, frame / 60.0);

    public static TheoryData<string> SceneNames => new(Scenes.Select(s => s.Name));

    internal static string SceneFile(GpuDevice device) =>
        FigureView.SceneFile(Scenes.Select(s =>
        {
            using var figure = new FigureView(device, s.Spec);
            figure.Seek(s.Time);
            return figure.SceneOf(s.Name, HumanoidFiles.Models);
        }).ToList(), HumanoidFiles.Models, FigureFiles.Reference);

    /// <summary>
    /// The scene file Blender's references were rendered from is the one the figure mode writes now: a change to the
    /// scenes, the models or the look fails here until the file is written again (STATVENTURE_HUMANOID_SCENES=write) and
    /// the references rendered again from it (make-blender-references.sh humanoid-…).
    /// </summary>
    [Fact]
    public void TheSceneFileIsUpToDate()
    {
        var path = Path.Combine(FigureFiles.Reference, "humanoid-scenes.json");
        var text = SceneFile(gpu.Device);
        if (Environment.GetEnvironmentVariable("STATVENTURE_HUMANOID_SCENES") == "write")
            File.WriteAllText(path, text);
        Assert.True(File.Exists(path) && File.ReadAllText(path) == text,
            "Reference/humanoid-scenes.json isn't what the figure mode writes: run with STATVENTURE_HUMANOID_SCENES=write, then make-blender-references.sh with the humanoid scenes' names");
        Assert.Equal(Scenes.Count, JsonDocument.Parse(text).RootElement.GetProperty("scenes").GetArrayLength());
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void TheEngineShadesTheFigureAsBlenderShadedIt(string name)
    {
        var scene = Scenes.Single(s => s.Name == name);
        var reference = Golden.GoldenPath("r3d-" + name);
        Assert.True(File.Exists(reference), $"no Blender reference for {name}: run the tests, then Tools/Scripts/make-blender-references.sh {name}");
        using var figure = new FigureView(gpu.Device, scene.Spec);
        figure.Seek(scene.Time);
        var actual = FigureReferenceTests.Render(gpu.Device, figure, lines: false);
        var problems = Render3DReferenceTests.Compare(ImageFile.Load(reference), actual, ReferenceLimits.DetailedFigure);
        var actualPath = Golden.ActualPath("r3d-" + name);
        if (problems.Length > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
            ImageFile.SavePng(actualPath, actual);
        Assert.True(problems.Length == 0, $"{name}: {problems}; render in {actualPath}");
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void TheEngineInksTheFigureAsFreestyleInkedIt(string name)
    {
        var scene = Scenes.Single(s => s.Name == name);
        var reference = Golden.GoldenPath("r3d-" + name + "-ink");
        Assert.True(File.Exists(reference), $"no Freestyle reference for {name}: run the tests, then Tools/Scripts/make-blender-references.sh {name}");
        using var figure = new FigureView(gpu.Device, scene.Spec);
        figure.Seek(scene.Time);
        var actual = FigureReferenceTests.Render(gpu.Device, figure, inkOnly: true);
        var problems = Render3DReferenceTests.CompareInk(Render3DReferenceTests.InkCoverage(ImageFile.Load(reference), alpha: true),
            Render3DReferenceTests.InkCoverage(actual, alpha: false), actual.Width, ReferenceLimits.DetailedFigure);
        var actualPath = Golden.ActualPath("r3d-" + name + "-ink");
        if (problems.Length > 0 || Environment.GetEnvironmentVariable("STATVENTURE_KEEP_RENDERS") == "1")
            ImageFile.SavePng(actualPath, actual);
        Assert.True(problems.Length == 0, $"{name}: {problems}; lines in {actualPath}");
    }

    /// <summary>
    /// The detailed figures' limits are M6's but where these scenes were measured past them (the PC's GPU and lavapipe;
    /// each the worst plus about a tenth: ReferenceLimits.DetailedFigure's comments; the user's Q55, Q58 and Q60, and Q82's
    /// tightening on the cel shading at each sample, Q90).
    /// </summary>
    [Fact]
    public void TheDetailedFiguresLimitsAreM6sWidenedWhereMeasured() =>
        Assert.Equal(ReferenceLimits.M6 with { InsideEvery = 23000, EdgeEvery = 1400, Unlike = 0.083 }, ReferenceLimits.DetailedFigure);

    /// <summary>
    /// Each widened limit bites: a scene measured past M6's for it fails once that limit is set just under what the scene
    /// measured on both drivers, and passes under the limits as set. Since the cel shading at each sample (the user's Q90,
    /// 2026-12-04) the woman's close-up for the inside pixels (2 on both drivers; the man's close-up had 3 and 5 before, 0
    /// now; the worst share is an assembled look's, the woman's close-up with twin braids, 4, held by the game's
    /// AssemblyTests) and the man in guard-hold for the edge pixels (108 on the GPU, 105 on lavapipe; 113 and 109 before);
    /// the woman geared from the side for unlike ink (7.56 %).
    /// </summary>
    [Theory]
    [InlineData("inside", "humanoid-female-close-up")]
    [InlineData("edge", "humanoid-male-guard-hold")]
    [InlineData("unlike", "humanoid-female-gear-side")]
    public void EachWidenedLimitBites(string limit, string name)
    {
        var limits = ReferenceLimits.DetailedFigure;
        var tighter = limit switch
        {
            "inside" => limits with { InsideEvery = 60000 },         // allows 1 of 102,400
            "edge" => limits with { EdgeEvery = 1700 },              // allows 101 of 172,800
            "unlike" => limits with { Unlike = 0.075 },
            _ => throw new ArgumentException(limit),
        };
        var scene = Scenes.Single(s => s.Name == name);
        using var figure = new FigureView(gpu.Device, scene.Spec);
        figure.Seek(scene.Time);
        string Check(ReferenceLimits l) => limit is "inside" or "edge"
            ? Render3DReferenceTests.Compare(ImageFile.Load(Golden.GoldenPath("r3d-" + name)), FigureReferenceTests.Render(gpu.Device, figure, lines: false), l)
            : Render3DReferenceTests.CompareInk(Render3DReferenceTests.InkCoverage(ImageFile.Load(Golden.GoldenPath("r3d-" + name + "-ink")), alpha: true),
                Render3DReferenceTests.InkCoverage(FigureReferenceTests.Render(gpu.Device, figure, inkOnly: true), alpha: false), scene.Spec.Width, l);
        Assert.Equal("", Check(limits));
        Assert.NotEqual("", Check(tighter));
    }
}
