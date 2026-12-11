using System.Numerics;
using Statventure.Animation;
using Statventure.Render3D;
using Statventure.Sandbox.Figure;
using Statventure.Tests.Infrastructure;
using Xunit.Abstractions;

namespace Statventure.Tests.Humanoid;

/// <summary>
/// Q85 on the real tails (GM3 step 5; Docs/Game/Arms.md, "The springs", "Tails"): a tail on its chain no longer lifts the
/// fallen body (GM3-P7: what a chain moves leaves the contacts' shape), and it lies on the ground when the figure goes
/// down (the ground's plane among its chain's colliders), on each tailed race's bodies with each of its race's tails.
/// </summary>
[Collection("GPU")]
public class TailGroundTests(GpuFixture gpu, ITestOutputHelper output)
{
    /// <summary>The tailed races' bodies (each wears its race's six tails).</summary>
    public static TheoryData<string> Bodies() => new(
        from race in new[] { "lizardman", "half-beast" } from sex in new[] { "female", "male" } from build in new[] { "slender", "average", "strong" }
        select $"{race}-{sex}-{build}");

    /// <summary>The tails made on a body (parts/tail/&lt;kind&gt;/&lt;body&gt;).</summary>
    static string[] TailsOf(string body) =>
        [.. HumanoidFiles.Figures().Where(n => n.StartsWith("parts/tail/", StringComparison.Ordinal) && n.EndsWith("/" + body, StringComparison.Ordinal))];

    /// <summary>The hips' place at each of death's 61 frames with the clip's contacts kept on <paramref name="skeleton"/>.</summary>
    static Vector3[] HipsInDeath(Skeleton skeleton)
    {
        var binding = new ClipBinding(HumanoidClipList.Clip("death"), skeleton);
        var hips = skeleton.Find("hips");
        return [.. Enumerable.Range(0, 61).Select(f => skeleton.Model.WorldMatrices(binding.Pose(f / 60.0))[hips].Translation)];
    }

    /// <summary>
    /// GM2's rigid tail (Docs/Game/Hero.md, step 9d, "The tails in the clips") made of a chained one: the vertices its chain's
    /// joints move follow the hips alone, at rest where they were, and the chain's marks taken off.
    /// </summary>
    static ModelData Rigid(ModelData tail)
    {
        var moved = tail.SpringMoved();
        var hips = Enumerable.Range(0, tail.Nodes.Count).Single(n => tail.Nodes[n].Name == "hips");
        Matrix4x4.Invert(tail.WorldMatrices()[hips], out var hipsBind);
        return new ModelData
        {
            Nodes = [.. tail.Nodes.Select(n => n with { Spring = null })],
            Skins = [.. tail.Skins.Select(s => s with
            {
                Joints = [.. s.Joints.Select(j => moved[j] ? hips : j)],
                InverseBindMatrices = [.. s.InverseBindMatrices.Select((m, k) => moved[s.Joints[k]] ? hipsBind : m)],
            })],
            Meshes = tail.Meshes, Materials = tail.Materials, Animations = tail.Animations, Roots = tail.Roots, Cameras = tail.Cameras, Lights = tail.Lights,
        };
    }

    /// <summary>
    /// Death without the lift (Q85, GM3-P7): with each of its race's tails worn, a body's hips are where they are bare at
    /// every frame of `death` (to the micrometre: the contacts meet no vertex of the tail's chain), while the same tail made
    /// rigid on the hips as GM2 had it lifts them in the fall by at least 3 cm (measured: from 40 mm, the bear's, to 800 mm,
    /// the long lizard tails'; GM2's 410–805 mm).
    /// </summary>
    [Theory]
    [MemberData(nameof(Bodies))]
    public void ATailOnItsChainDoesntLiftTheFallenBody(string body)
    {
        var model = HumanoidFiles.Load($"bodies/{body}");
        var bare = HipsInDeath(new Skeleton(model));
        var tails = TailsOf(body);
        Assert.Equal(6, tails.Length);
        foreach (var name in tails)
        {
            var tail = HumanoidFiles.Load(name);
            var worn = HipsInDeath(new Skeleton(model, [tail]));
            var rigid = HipsInDeath(new Skeleton(model, [Rigid(tail)]));
            var apart = worn.Zip(bare, Vector3.Distance).Max();
            var lift = rigid.Zip(bare, (r, b) => r.Y - b.Y).Max();
            output.WriteLine($"{name}: the hips at most {apart * 1000:F3} mm from the bare body's; rigid, lifted up to {lift * 1000:F1} mm");
            Assert.True(apart <= 1e-6f, $"{name}: the hips up to {apart * 1000:F3} mm from where the bare body's are in death");
            Assert.True(lift >= 0.03f, $"{name}: rigid, it lifts the hips only {lift * 1000:F1} mm");
        }
    }

    /// <summary>
    /// The tail lies on the ground when the figure goes down (Q3, Q85): each race's average man with each of its tails,
    /// swung by the game's presets (Assets/Data's data/springs), at death's end (played twice, at the first turn's end: the
    /// cycle's end would be its start; the springs replaying the fall): none of its chain's joints under the ground, and its lowest within 5 cm of it
    /// (on it, kept off by its hit radius; measured: the lowest 15–35 mm over it, the highest 46–268 mm, the curled tail's
    /// curl).
    /// </summary>
    [Theory]
    [InlineData("lizardman-male-average")]
    [InlineData("half-beast-male-average")]
    public void AFallenFiguresTailLiesOnTheGround(string body)
    {
        var death = HumanoidClipList.Clip("death");
        foreach (var name in TailsOf(body))
        {
            using var figure = new FigureView(gpu.Device, new FigureSpec
            {
                Body = HumanoidFiles.Glb($"bodies/{body}"),
                Garments = [HumanoidFiles.Glb(name)],
                Clips = HumanoidClipList.Library,
                Play = [new FigurePlay("death"), new FigurePlay("death")],
                Springs = Path.Combine(HumanoidFiles.Engine, "Assets", "Data"),
                Look = HumanoidFiles.Ember,
            });
            figure.Seek(death.Duration);
            Assert.NotNull(figure.Actor.Springs);
            var tail = figure.Actor.Garments[0].Model.Data;
            var worlds = figure.Actor.Drawn().Garments[0];
            var moved = tail.SpringMoved();
            var heights = Enumerable.Range(0, tail.Nodes.Count).Where(n => moved[n]).Select(n => worlds[n].Translation.Y - figure.Actor.Ground).ToList();
            output.WriteLine($"{name}: its chain's joints from {heights.Min() * 1000:F1} to {heights.Max() * 1000:F1} mm over the ground at death's end");
            Assert.True(heights.Min() >= 0, $"{name}: a joint {-heights.Min() * 1000:F1} mm under the ground at death's end");
            Assert.True(heights.Min() <= 0.05f, $"{name}: its lowest joint {heights.Min() * 1000:F1} mm over the ground at death's end");
        }
    }
}
