using System.Numerics;
using Statventure.Animation;
using Statventure.Render3D;

namespace Statventure.Tests.Animation;

/// <summary>
/// A figure's springs driven as an actor drives them, without a scene (Docs/Animation.md, "Spring bones"): a body (and
/// what it wears) under a scripted motion by time (<see cref="SpringPose"/>: the figure's node and its bones' turns and
/// moves), its clips' clock and seeks kept here, each frame <see cref="FigureSprings.Update"/> with the frame's time.
/// </summary>
public sealed class SpringRig
{
    readonly Func<double, SpringPose> _motion;
    readonly float _ground;

    /// <summary>
    /// The body's springs under <paramref name="motion"/>; its model space raised by −<paramref name="ground"/> from the
    /// figure's node (<c>Actor.Placement</c>), its own lowest point at rest unless given; holding <paramref name="held"/>.
    /// </summary>
    public SpringRig(ModelData body, IReadOnlyList<ModelData> worn, IReadOnlyDictionary<string, SpringPreset> presets, Func<double, SpringPose> motion,
        float? ground = null, IReadOnlyList<HeldItem>? held = null)
    {
        Body = body;
        Worn = worn;
        Presets = presets;
        _motion = motion;
        _ground = ground ?? body.LowestAtRest() ?? 0;
        var skeleton = new Skeleton(body, worn);
        Garments = [.. worn.Select(w => (w, new Garment(w, skeleton)))];
        Held = held ?? [];
        Springs = new FigureSprings(body, Garments, presets, null, Held);
    }

    public ModelData Body { get; }
    public IReadOnlyList<ModelData> Worn { get; }
    public IReadOnlyDictionary<string, SpringPreset> Presets { get; }
    public IReadOnlyList<(ModelData Model, Garment Garment)> Garments { get; private set; }
    public IReadOnlyList<HeldItem> Held { get; private set; }
    public FigureSprings Springs { get; private set; }
    /// <summary>The clips' clock.</summary>
    public double Time { get; private set; }
    public int Seeks { get; private set; }
    /// <summary>How often the motion was asked for a pose (the frame's and the replays').</summary>
    public int PosesAsked { get; private set; }

    /// <summary>A frame of <paramref name="seconds"/>, the clips' clock moving on by <paramref name="clock"/> (by the frame's time unless given): whether what the springs draw changed.</summary>
    public bool Frame(double seconds, double? clock = null)
    {
        Time += clock ?? seconds;
        return Update(seconds);
    }

    /// <summary>A jump of the clips' clock (a seek), shown by a frame of no time.</summary>
    public bool Seek(double time)
    {
        Time = time;
        Seeks++;
        return Update(0);
    }

    /// <summary>
    /// The figure now wears <paramref name="worn"/> and holds <paramref name="held"/> (what it held, unless given): its
    /// springs found again, those it had keeping their state.
    /// </summary>
    public void Wear(IReadOnlyList<ModelData> worn, IReadOnlyList<HeldItem>? held = null)
    {
        Held = held ?? Held;
        var skeleton = new Skeleton(Body, worn);
        Garments = [.. worn.Select(w => (w, new Garment(w, skeleton)))];
        Springs = new FigureSprings(Body, Garments, Presets, Springs, Held);
    }

    bool Update(double seconds)
    {
        var pose = _motion(Time);
        var figure = pose.Figure.ToSingle();
        var placement = Matrix4x4.CreateTranslation(0, -_ground, 0) * figure;
        return Springs.Update(seconds, Time, Seeks, figure, placement, PoseOf(pose), t => PoseOf(_motion(t)));
    }

    ModelPose PoseOf(SpringPose pose)
    {
        PosesAsked++;
        var model = new ModelPose();
        for (var n = 0; n < Body.Nodes.Count; n++)
        {
            var node = Body.Nodes[n];
            var turned = pose.Turns.TryGetValue(node.Name, out var turn);
            var moved = pose.Moves.TryGetValue(node.Name, out var move);
            if (!turned && !moved)
                continue;
            var rotation = turned ? (DQuaternion.From(node.Rotation).Normalized() * turn).Normalized().ToSingle() : node.Rotation;
            model.Set(n, moved ? (DVector3.From(node.Translation) + move).ToSingle() : node.Translation, rotation, node.Scale);
        }
        return model;
    }

    /// <summary>Every chain's tails after the last step, the chains in order (world).</summary>
    public DVector3[] Tails() => [.. Springs.Chains.SelectMany(c => Enumerable.Range(0, c.Solver.Count).Select(j => c.Solver.Tail(j)))];

    /// <summary>Every chain's tails in the figure node's space (where a carried chain keeps them).</summary>
    public DVector3[] TailsOnTheFigure()
    {
        var back = _motion(Time).Figure.Inverse();
        return [.. Tails().Select(back.Point)];
    }

    /// <summary>The turns the springs draw, every chain's joints in order.</summary>
    public Quaternion[] Drawn()
    {
        var pose = new ModelPose();
        var worn = Springs.Apply(pose);
        var turns = new List<Quaternion>();
        foreach (var (owner, _, joints, _) in Springs.Chains)
        {
            var from = owner == Body ? pose : worn.First(w => w.Key.Clothing == owner).Value;
            foreach (var joint in joints)
                turns.Add(from.TryGet(joint, out var local) ? local.Rotation : throw new InvalidOperationException("a chain joint without a drawn turn"));
        }
        return [.. turns];
    }

    /// <summary>The largest distance between two lists of points.</summary>
    public static double Apart(IReadOnlyList<DVector3> a, IReadOnlyList<DVector3> b) => a.Zip(b).Max(p => (p.First - p.Second).Length);

    /// <summary>The largest angle (radians) between two lists of turns.</summary>
    public static double Angle(IReadOnlyList<Quaternion> a, IReadOnlyList<Quaternion> b) =>
        a.Zip(b).Max(p => 2 * Math.Acos(Math.Min(1, Math.Abs((double)Quaternion.Dot(Quaternion.Normalize(p.First), Quaternion.Normalize(p.Second))))));
}
