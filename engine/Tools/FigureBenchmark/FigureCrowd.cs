using System.Numerics;
using Statventure.Animation;
using Statventure.Graphics;
using Statventure.Render3D;
using Statventure.Scene;

namespace Statventure.Tools.FigureBenchmark;

/// <summary>
/// The battle's worst case as a scene (Docs/Game/Combat.md, step B2): up to sixteen geared figures (men and women in turn;
/// the battle level has the man alone), each the body, the face, the hair, the chain shirt, the sword and the shield, playing
/// the clip library's test clip a little apart in time, in two rows of eight, on a stage that receives their shadows or on
/// nothing. What the benchmark times and the tests count (FigureWorkTests).
/// </summary>
public sealed class FigureCrowd : IDisposable
{
    /// <summary>What the figures stand on: nothing; a plain ground with a rock, a wall and an arch (872 triangles); Ji'ruan's stage, a whole wood (56,444 triangles, most of them out of the view).</summary>
    public enum Ground { None, Plain, Wood }

    readonly Dictionary<string, Model> _models = [];

    public View3D View { get; }
    public SceneView Scene { get; }

    /// <param name="engine">The repo's engine folder (the models are the game's and the tests').</param>
    public FigureCrowd(GpuDevice device, string engine, int figures, Ground ground, bool battleLevel = false)
    {
        string Test(string name) => Path.Combine(engine, "Tests", "Statventure.Tests", "Data", "Models", name + ".glb");
        string Figure(string name) => battleLevel ? Test("humanoid/battle/" + name) : Path.Combine(engine, "Assets", "Models", "humanoid", name + ".glb");
        Model Of(string path) => _models.TryGetValue(path, out var model) ? model : _models[path] = Model.Load(device, path);
        View = new View3D(device)
        {
            Camera = new Camera
            {
                Projection = Projection.Orthographic, Position = new(0, 4, 12), Target = new(0, 0.9f, -1.5f), OrthographicHeight = 6, Near = 0.1f, Far = 50,
            },
            Sun = new SunLight(new(-0.45f, 0.8f, 0.55f), 3), Background = Colors.LinearFromHex("#c9b48f"),
        };
        Scene = new SceneView(View);
        if (ground != Ground.None)
        {
            var stage = Scene.Root.Add("stage");
            stage.Scale = ground == Ground.Plain ? new(3, 1, 3) : Vector3.One;
            stage.Instance(Of(Test(ground == Ground.Plain ? "stage" : "jiruan")), scenery: true);
        }
        var clip = AnimationClip.AllOf(Of(Test("humanoid/test-clips")).Data).Single(c => c.Name == "rest-sway");
        for (var i = 0; i < figures; i++)
        {
            var sex = i % 2 == 0 || battleLevel ? "male" : "female";
            var body = Of(Figure($"bodies/human-{sex}-average"));
            var skeleton = new Skeleton(body.Data);
            var stack = new AnimationStack(skeleton);
            var layer = new AnimationLayer();
            layer.Strips.Add(new AnimationStrip(new ClipBinding(clip, skeleton)) { Start = -i * 0.13, Repeat = 100000 });
            stack.Layers.Add(layer);
            var mark = Scene.Root.Add($"mark.{i}");
            mark.Translation = new(i % 8 - 3.5f, 0, i / 8 * -1.5f);
            var actor = mark.Attach(new Actor(body, new Animator(stack)));
            foreach (var worn in new[] { $"parts/face/human-{sex}-1/human-{sex}-average", $"parts/hair/{(sex == "male" ? "swept-back" : "long-tied")}/human-{sex}-average", $"gear/chain-shirt/human-{sex}-average" })
                actor.Garments.Add(new ActorGarment(Of(Figure(worn)), new Garment(Of(Figure(worn)).Data, skeleton)));
            actor.Items.Add(new ActorItem(Of(Figure("gear/sword")), new Socket(skeleton, "socket.hand.R")));
            actor.Items.Add(new ActorItem(Of(Figure("gear/shield")), new Socket(skeleton, "socket.shield.L")));
        }
        Scene.Advance(0);
    }

    public void Dispose()
    {
        View.Dispose();
        foreach (var model in _models.Values)
            model.Dispose();
    }
}
