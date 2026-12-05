using System.Diagnostics;
using System.Numerics;
using Statventure.Animation;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;
using Xunit.Abstractions;

namespace Statventure.Tests.Animation;

/// <summary>
/// What the springs cost (GM3-P3, GM3-P43; Docs/Animation.md, "Spring bones"; a measurement, no bound): the springs'
/// test figure (34 chain bones) walking, one of them and three (102), each frame's animation work with the springs off and
/// on; and a chain met for the first time (the maker swapping hair: every chain bone fresh, its last second replayed), the
/// frame it happens in against the frames around it, the animation work alone and with the view drawn (on lavapipe, whether
/// it shows as a hitch).
/// </summary>
[Collection("Speed")]
public class SpringCostTests(GpuFixture gpu, ITestOutputHelper output)
{
    static string ModelPath(string file) => Path.Combine(Render3DReferenceTests.ModelDirectory, file);

    View3D NewView() => new(gpu.Device)
    {
        Camera = new Camera3D(Projection.Orthographic, new(0, 2, 6), new(0, 0.9f, 0), OrthographicHeight: 2.6f).ToCamera(),
        Sun = new SunLight(new(1, 1.1f, 0.7f), 3),
    };

    static List<Actor> Walkers(SceneView scene, Model body, int count)
    {
        var walk = AnimationClip.AllOf(body.Data).Single(c => c.Name == "walk");
        var actors = new List<Actor>();
        for (var i = 0; i < count; i++)
        {
            var skeleton = new Skeleton(body.Data);
            var stack = new AnimationStack(skeleton);
            stack.Add(new ClipBinding(walk, skeleton), 0, strip => strip.Repeat = 10000);
            var mark = scene.Root.Add($"walker.{i}");
            mark.Translation = new(i - (count - 1) / 2f, 0, 0);
            actors.Add(mark.Attach(new Actor(body, new Animator(stack))));
        }
        return actors;
    }

    static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return sorted[sorted.Length / 2];
    }

    [Fact]
    public void TheSpringsCostIsMeasured()
    {
        using var body = Model.Load(gpu.Device, ModelPath("springs.glb"));
        var bones = body.Data.SpringChains().Sum(c => c.Joints.Length);
        output.WriteLine($"the springs' test figure: {body.Data.SpringChains().Count} chains, {bones} chain bones");
        foreach (var count in new[] { 1, 3 })
        {
            // Each frame's animation work (the clips, the contacts, the springs, the draw items), springs off and on.
            double PerFrame(bool springs)
            {
                using var view = NewView();
                var scene = new SceneView(view);
                var actors = Walkers(scene, body, count);
                if (springs)
                    foreach (var actor in actors)
                        actor.SpringPresets = SpringTesting.Presets;
                scene.Refresh();
                for (var k = 0; k < 120; k++)
                    scene.Advance(1.0 / 60);
                var watch = Stopwatch.StartNew();
                const int Frames = 600;
                for (var k = 0; k < Frames; k++)
                    scene.Advance(1.0 / 60);
                return watch.Elapsed.TotalMilliseconds * 1000 / Frames;
            }
            // The least of three runs each, off and on in turn (other tests share the machine).
            var (off, on) = (double.MaxValue, double.MaxValue);
            for (var run = 0; run < 3; run++)
                (off, on) = (Math.Min(off, PerFrame(false)), Math.Min(on, PerFrame(true)));
            output.WriteLine($"{count} walking ({count * bones} chain bones): {off:F0} µs a frame without the springs, {on:F0} µs with them " +
                             $"(the springs {on - off:F0} µs, {(on - off) / (count * bones):F2} µs a chain bone)");
            // Every chain met for the first time: the frame that puts the presets on replays their last second (three runs).
            foreach (var drawn in new[] { false, false, false, true, true, true })
            {
                using var view = NewView();
                var scene = new SceneView(view);
                var actors = Walkers(scene, body, count);
                scene.Refresh();
                var (before, after) = (new List<double>(), new List<double>());
                double swap = 0;
                for (var k = 0; k < 40; k++)
                {
                    var watch = Stopwatch.StartNew();
                    if (k == 30)
                        foreach (var actor in actors)
                            actor.SpringPresets = SpringTesting.Presets;
                    scene.Advance(1.0 / 60);
                    if (drawn)
                    {
                        var frame = gpu.Device.BeginFrame();
                        view.Update(frame, 480, 600, 1);
                        gpu.Device.EndFrame(frame);
                        gpu.Device.WaitIdle();
                    }
                    var ms = watch.Elapsed.TotalMilliseconds;
                    if (k == 30)
                        swap = ms;
                    else if (k >= 10)
                        (k < 30 ? before : after).Add(ms);
                }
                output.WriteLine($"  {count * bones} chain bones put on at once{(drawn ? ", the 480 × 600 view drawn each frame" : ", animation work alone")}: " +
                                 $"that frame {swap:F2} ms; the frames before, without springs, {Median(before):F2} ms (most {before.Max():F2}), after, with them, {Median(after):F2} ms (most {after.Max():F2})");
            }
        }
    }
}
