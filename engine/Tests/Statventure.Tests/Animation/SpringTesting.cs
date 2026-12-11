using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Statventure.Animation;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Render3D;

namespace Statventure.Tests.Animation;

/// <summary>
/// The springs' test models and presets (GM3-P10; Docs/Animation.md, "Spring bones"): the test figure with a rope, a tail,
/// a skirt and hair on chains (<c>springs.glb</c>), its cape (<c>springs-cape.glb</c>), a pendulum
/// (<c>springs-pendulum.glb</c>), a post with chains on cone and hinge limits (<c>springs-limits.glb</c>) and a flail
/// whose chain is its own (<c>springs-flail.glb</c>, GM3 step 5), all made by make_models.py, and the presets of
/// <c>Data/Springs</c>.
/// </summary>
public static class SpringTesting
{
    static readonly Lazy<ModelData> BodyModel = new(() => GltfImport.Load(Path.Combine(Render3DReferenceTests.ModelDirectory, "springs.glb")));
    static readonly Lazy<ModelData> CapeModel = new(() => GltfImport.Load(Path.Combine(Render3DReferenceTests.ModelDirectory, "springs-cape.glb")));
    static readonly Lazy<ModelData> PendulumModel = new(() => GltfImport.Load(Path.Combine(Render3DReferenceTests.ModelDirectory, "springs-pendulum.glb")));
    static readonly Lazy<ModelData> LimitsModel = new(() => GltfImport.Load(Path.Combine(Render3DReferenceTests.ModelDirectory, "springs-limits.glb")));
    static readonly Lazy<ModelData> FlailModel = new(() => GltfImport.Load(Path.Combine(Render3DReferenceTests.ModelDirectory, "springs-flail.glb")));
    static readonly Lazy<IReadOnlyDictionary<string, SpringPreset>> TestPresets = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Folder(PresetFolder)]);
        return SpringPreset.LoadAll(data);
    });

    public static string PresetFolder => Path.Combine(Render3DReferenceTests.ModelDirectory, "..", "Springs");
    public static ModelData Body => BodyModel.Value;
    public static ModelData Cape => CapeModel.Value;
    public static ModelData Pendulum => PendulumModel.Value;
    public static ModelData Limits => LimitsModel.Value;
    /// <summary>A flail for the hand socket with a chain of its own (GM3 step 5: an item's own chains).</summary>
    public static ModelData Flail => FlailModel.Value;
    public static IReadOnlyDictionary<string, SpringPreset> Presets => TestPresets.Value;

    /// <summary>The presets with <paramref name="name"/>'s changed.</summary>
    public static IReadOnlyDictionary<string, SpringPreset> With(string name, Func<SpringPreset, SpringPreset> change) =>
        Presets.ToDictionary(p => p.Key, p => p.Key == name ? change(p.Value) : p.Value);

    public static int Find(ModelData model, string name)
    {
        for (var i = 0; i < model.Nodes.Count; i++)
            if (model.Nodes[i].Name == name)
                return i;
        throw new ArgumentException($"no node {name}");
    }
}

/// <summary>
/// What a scripted motion does at a time: where the figure's node is (its world) and the turns and moves it gives bones
/// by name (a turn after the bone's rest turn, in its own space, as a pose bone's; a move added to its rest place, in its
/// parent's space). Built from +, −, ×, ÷ and √ only, so every machine makes the same numbers.
/// </summary>
public sealed record SpringPose(DAffine Figure, IReadOnlyDictionary<string, DQuaternion> Turns, IReadOnlyDictionary<string, DVector3> Moves)
{
    public static readonly SpringPose Still = new(DAffine.Identity, new Dictionary<string, DQuaternion>(), new Dictionary<string, DVector3>());
}

/// <summary>
/// A scene for the springs' reference (Docs/Animation.md, "Spring bones", "The reference"): chains of joints as the solver
/// takes them, the colliders, and the slots' world matrices at rest (frame 0) and after each step, from a test model's
/// chains under a scripted motion. Written to Reference/spring-scenes.json for three-vrm; run here by the engine's solver.
/// </summary>
public sealed record SpringScene(string Name, IReadOnlyList<SpringJointSetup[]> Chains, IReadOnlyList<SpringColliderSetup> Colliders, IReadOnlyList<DAffine[]> Frames)
{
    public const double Step = 1.0 / 60;

    public int Joints => Chains.Sum(c => c.Length);

    /// <summary>
    /// The engine's solver on the scene: every joint's tail (chains in order) after each step; without the last pass
    /// (GM3-P48) unless <paramref name="lastPass"/> (three-vrm has none); with the broad phase (GM3-P64) unless
    /// <paramref name="broadPhase"/> is off; how many collider tests the solvers made into <paramref name="tests"/>.
    /// </summary>
    public List<DVector3[]> Run(bool lastPass = false, bool broadPhase = true, StrongBox<long>? tests = null)
    {
        var solvers = Chains.Select(c => new SpringSolver(c, Colliders) { LastPass = lastPass, BroadPhase = broadPhase }).ToList();
        var steps = Steps(solvers);
        if (tests != null)
            tests.Value = solvers.Sum(s => s.CollisionTests);
        return steps;
    }

    List<DVector3[]> Steps(List<SpringSolver> solvers)
    {
        foreach (var solver in solvers)
            solver.Reset(Frames[0]);
        var steps = new List<DVector3[]>();
        for (var f = 1; f < Frames.Count; f++)
        {
            var tails = new List<DVector3>();
            foreach (var solver in solvers)
            {
                solver.Step(Frames[f], Step);
                for (var j = 0; j < solver.Count; j++)
                    tails.Add(solver.Tail(j));
            }
            steps.Add([.. tails]);
        }
        return steps;
    }
}

/// <summary>
/// The reference scenes: a pendulum, a rope on a lunging figure, a tail over the ground, a skirt on walking legs, hair on a
/// shaking head, a cape on a run, and chains on cone and hinge limits on a shaken post.
/// </summary>
public static class SpringScenes
{
    static readonly Lazy<IReadOnlyList<SpringScene>> AllScenes = new(() =>
    [
        Make("pendulum", SpringTesting.Pendulum, [], "pendulum.", 180, _ => SpringPose.Still),
        Make("rope", SpringTesting.Body, [], "rope.", 150, Rope),
        Make("tail", SpringTesting.Body, [], "tail.", 150, Tail),
        Make("skirt", SpringTesting.Body, [], "skirt.", 120, Skirt),
        Make("hair", SpringTesting.Body, [], "hair.", 120, Hair),
        Make("cape", SpringTesting.Body, [SpringTesting.Cape], "cape.", 120, Cape),
        Make("limits", SpringTesting.Limits, [], "", 180, Limits),
    ]);

    public static IReadOnlyList<SpringScene> All => AllScenes.Value;

    public static SpringScene Named(string name) => All.Single(s => s.Name == name);

    /// <summary>A scene's scripted motion at any time (seconds; still before 0).</summary>
    public static SpringPose MotionAt(string scene, double time) => scene switch
    {
        "pendulum" => SpringPose.Still,
        "rope" => Rope(time),
        "tail" => Tail(time),
        "skirt" => Skirt(time),
        "hair" => Hair(time),
        "cape" => Cape(time),
        "limits" => Limits(time),
        _ => throw new ArgumentException($"no scene {scene}"),
    };

    /// <summary>0 before 0, 1 after 1, smooth between (3u² − 2u³).</summary>
    public static double Smooth(double u) => u <= 0 ? 0 : u >= 1 ? 1 : u * u * (3 - 2 * u);

    /// <summary>A smooth wave between −1 and 1 of <paramref name="hertz"/> (a triangle wave rounded by a cubic: no sine needed).</summary>
    public static double Wave(double t, double hertz)
    {
        var p = t * hertz - Math.Floor(t * hertz);
        var triangle = 4 * Math.Abs(p - 0.5) - 1;
        return triangle * (1.5 - 0.5 * triangle * triangle);
    }

    /// <summary>A turn about an axis of 2·atan(<paramref name="amount"/>) (the axis unit): normalised (axis · amount, 1).</summary>
    public static DQuaternion Turn(DVector3 axis, double amount) => new DQuaternion(axis.X * amount, axis.Y * amount, axis.Z * amount, 1).Normalized();

    /// <summary>
    /// A steady spin about Y from <paramref name="start"/> to <paramref name="end"/> (seconds): one small turn per step of
    /// 1/60 s built up (products only), the part of a step a share of the turn's amount.
    /// </summary>
    public static DQuaternion Spin(double time, double start, double end, double amountPerStep)
    {
        var steps = Math.Clamp((time - start) / SpringScene.Step, 0, (end - start) / SpringScene.Step);
        if (Math.Abs(steps - Math.Round(steps)) < 1e-9)
            steps = Math.Round(steps);
        var whole = Math.Floor(steps);
        var step = Turn(new(0, 1, 0), amountPerStep);
        var q = DQuaternion.Identity;
        for (var k = 0; k < whole; k++)
            q = (q * step).Normalized();
        return steps > whole ? (q * Turn(new(0, 1, 0), amountPerStep * (steps - whole))).Normalized() : q;
    }

    static readonly DVector3 X = new(1, 0, 0), Y = new(0, 1, 0);

    static Dictionary<string, DQuaternion> Turns(params (string Bone, DQuaternion Turn)[] turns) => turns.ToDictionary(t => t.Bone, t => t.Turn);

    static Dictionary<string, DVector3> Moves(params (string Bone, DVector3 Move)[] moves) => moves.ToDictionary(m => m.Bone, m => m.Move);

    static DAffine At(DVector3 place, DQuaternion turn) => DAffine.Compose(place, turn, new(1, 1, 1));

    /// <summary>The rope: the figure lunges 0.6 m forward in a quarter second and back (3.6 m/s at most), the left thigh swings into it, then the hips drop 0.6 m so its end meets the ground.</summary>
    static SpringPose Rope(double t)
    {
        var lunge = 0.6 * (Smooth((t - 0.3) / 0.25) - Smooth((t - 0.9) / 0.5));
        var swing = 0.45 * (Smooth((t - 0.3) / 0.3) - Smooth((t - 1.0) / 0.4));
        var drop = 0.6 * Smooth((t - 1.6) / 0.6);
        return new(At(new(0, 0, lunge), DQuaternion.Identity), Turns(("thigh.L", Turn(X, swing))), Moves(("hips", new(0, -drop, 0))));
    }

    /// <summary>The tail: the figure spins a turn a second for a second, then the hips lean back 60° and drop half a metre, so the tail meets the ground.</summary>
    static SpringPose Tail(double t)
    {
        var lean = -0.57735 * Smooth((t - 1.4) / 0.6);
        var drop = 0.5 * Smooth((t - 1.4) / 0.6);
        return new(At(DVector3.Zero, Spin(t, 0, 1, 0.0524)), Turns(("hips", Turn(X, lean))), Moves(("hips", new(0, -drop, 0))));
    }

    /// <summary>The skirt: walking forward at 1.2 m/s, the thighs swinging 35° each way at 1.5 Hz, the hips bobbing.</summary>
    static SpringPose Skirt(double t)
    {
        var w = Wave(t, 1.5);
        return new(At(new(0, 0, 1.2 * t), DQuaternion.Identity), Turns(("thigh.L", Turn(X, 0.315 * w)), ("thigh.R", Turn(X, -0.315 * w))),
            Moves(("hips", new(0, 0.03 * w * w, 0))));
    }

    /// <summary>The hair: the head shakes 35° each way at 1.2 Hz and nods; the figure turns half a turn in the second second.</summary>
    static SpringPose Hair(double t)
    {
        var shake = Turn(Y, 0.315 * Wave(t, 1.2));
        var nod = Turn(X, 0.15 * Wave(t + 0.2, 0.7));
        return new(At(DVector3.Zero, Spin(t, 1, 1.5, 0.0524)), Turns(("head", (shake * nod).Normalized())), Moves());
    }

    /// <summary>The cape: a run from standing to 4 m/s in a second, the thighs swinging 40° at 2.5 Hz, the figure turning a quarter turn at the end.</summary>
    static SpringPose Cape(double t)
    {
        var z = t <= 0 ? 0 : t < 1 ? 2 * t * t : 2 + 4 * (t - 1);
        var w = Wave(t, 2.5) * Smooth(t / 0.5);
        return new(At(new(0, 0, z), Spin(t, 1.5, 2, 0.0262)), Turns(("thigh.L", Turn(X, 0.36 * w)), ("thigh.R", Turn(X, -0.36 * w))), Moves());
    }

    /// <summary>
    /// The limits: the post shaken side to side (0.25 m at 1.6 Hz) and back and forth (0.2 m at 1.1 Hz), coming in over
    /// the first 0.4 s, and turned half a turn in the third second: the cone chain swings out against its cones, the hinge
    /// chain sideways out of its planes and into the ball.
    /// </summary>
    static SpringPose Limits(double t)
    {
        var come = Smooth(t / 0.4);
        return new(At(new(0.25 * Wave(t, 1.6) * come, 0, 0.2 * Wave(t + 0.3, 1.1) * come), Spin(t, 2, 2.5, 0.0524)), Turns(), Moves());
    }

    /// <summary>
    /// A scene of the chains whose roots' names start with <paramref name="chains"/> (the body's and those the worn models
    /// bring, <see cref="FigureSprings"/>'s setups with the test presets, or <paramref name="presets"/>), only the slots and
    /// colliders they use, under the motion for <paramref name="steps"/> steps.
    /// </summary>
    internal static SpringScene Make(string name, ModelData body, IReadOnlyList<ModelData> worn, string chains, int steps, Func<double, SpringPose> motion,
        IReadOnlyDictionary<string, SpringPreset>? presets = null)
    {
        var skeleton = new Skeleton(body, worn);
        var springs = new FigureSprings(body, [.. worn.Select(w => (w, new Garment(w, skeleton)))], presets ?? SpringTesting.Presets);
        var chosen = springs.Chains.Where(c => c.Owner.Nodes[c.Root].Name.StartsWith(chains, StringComparison.Ordinal)).ToList();
        var colliders = chosen.SelectMany(c => c.Solver.Joints.SelectMany(j => j.Colliders)).Distinct().Order().ToList();
        var slots = new SortedSet<int> { 0 };
        foreach (var c in chosen)
            slots.Add(c.Solver.Joints[0].Slot);
        foreach (var c in colliders)
            slots.Add(springs.Colliders[c].Slot);
        var slotList = slots.ToList();
        var ground = (double)(body.LowestAtRest() ?? 0);
        var frames = new List<DAffine[]>();
        for (var step = 0; step <= steps; step++)
        {
            var pose = motion(step * SpringScene.Step);
            var world = PosedWorld(body, pose);
            var place = pose.Figure * DAffine.Compose(new(0, -ground, 0), DQuaternion.Identity, new(1, 1, 1));
            frames.Add([.. slotList.Select(s =>
            {
                var (model, node) = springs.Slots[s];
                if (model is null)
                    return pose.Figure;
                if (node < 0)
                    return place;
                // A worn model's node by the body's bone of its name (the test cape is made on the body's rig).
                var bodyNode = model == body ? node : SpringTesting.Find(body, model.Nodes[node].Name);
                return place * world[bodyNode];
            })]);
        }
        var chainSetups = chosen.Select(c => c.Solver.Joints.Select(j => j with
        {
            Slot = j.Slot < 0 ? -1 : slotList.IndexOf(j.Slot),
            Colliders = [.. j.Colliders.Select(k => colliders.IndexOf(k))],
        }).ToArray()).ToList();
        var colliderSetups = colliders.Select(k => springs.Colliders[k] with { Slot = slotList.IndexOf(springs.Colliders[k].Slot) }).ToList();
        return new SpringScene(name, chainSetups, colliderSetups, frames);
    }

    /// <summary>Every node's world in model space under the pose's turns and moves (double precision, the nodes' rest from the model).</summary>
    static DAffine[] PosedWorld(ModelData model, SpringPose pose)
    {
        var world = new DAffine[model.Nodes.Count];
        var stack = new Stack<(int Node, DAffine Parent)>();
        foreach (var root in model.Roots)
            stack.Push((root, DAffine.Identity));
        while (stack.Count > 0)
        {
            var (n, parent) = stack.Pop();
            var node = model.Nodes[n];
            var rotation = DQuaternion.From(node.Rotation).Normalized();
            if (pose.Turns.TryGetValue(node.Name, out var turn))
                rotation = (rotation * turn).Normalized();
            var place = DVector3.From(node.Translation);
            if (pose.Moves.TryGetValue(node.Name, out var move))
                place += move;
            world[n] = parent * DAffine.Compose(place, rotation, DVector3.From(node.Scale));
            foreach (var child in node.Children)
                stack.Push((child, world[n]));
        }
        return world;
    }

    static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string V(DVector3 v) => $"[{N(v.X)}, {N(v.Y)}, {N(v.Z)}]";

    static string M(DAffine m) => $"[{N(m.X.X)}, {N(m.X.Y)}, {N(m.X.Z)}, {N(m.Y.X)}, {N(m.Y.Y)}, {N(m.Y.Z)}, {N(m.Z.X)}, {N(m.Z.Y)}, {N(m.Z.Z)}, {N(m.T.X)}, {N(m.T.Y)}, {N(m.T.Z)}]";

    /// <summary>The scene file for the harness (Tools/SpringReference/harness.mjs): every number as the shortest text that reads back as it.</summary>
    public static string SceneFile()
    {
        var text = new StringBuilder();
        text.Append("{\n\"step\": ").Append(N(SpringScene.Step)).Append(",\n\"scenes\": [\n");
        for (var s = 0; s < All.Count; s++)
        {
            var scene = All[s];
            text.Append("{\"name\": \"").Append(scene.Name).Append("\",\n\"chains\": [\n");
            text.AppendJoin(",\n", scene.Chains.Select(chain => "[" + string.Join(",\n ", chain.Select(j =>
                $"{{\"parent\": {j.Parent}, \"slot\": {j.Slot}, \"translation\": {V(j.Translation)}, \"rotation\": [{N(j.Rotation.X)}, {N(j.Rotation.Y)}, {N(j.Rotation.Z)}, {N(j.Rotation.W)}], " +
                $"\"scale\": {V(j.Scale)}, \"tail\": {V(j.Tail)}, \"stiffness\": {N(j.Stiffness)}, \"gravityPower\": {N(j.GravityPower)}, \"gravity\": {V(j.Gravity)}, " +
                $"\"drag\": {N(j.Drag)}, \"hitRadius\": {N(j.HitRadius)}, \"colliders\": [{string.Join(", ", j.Colliders)}]" +
                (j.Limit is { } l ? $", \"limit\": {{\"shape\": \"{l.Shape.ToString().ToLowerInvariant()}\", \"angle\": {N(l.Angle)}, \"rotation\": [{N(l.Rotation.X)}, {N(l.Rotation.Y)}, {N(l.Rotation.Z)}, {N(l.Rotation.W)}]}}" : "") +
                "}")) + "]"));
            text.Append("],\n\"colliders\": [\n");
            text.AppendJoin(",\n", scene.Colliders.Select(c =>
                $"{{\"shape\": \"{c.Shape.ToString().ToLowerInvariant()}\", \"slot\": {c.Slot}, \"offset\": {V(c.Offset)}, \"tail\": {V(c.Tail)}, \"radius\": {N(c.Radius)}}}"));
            text.Append("],\n\"frames\": [\n");
            text.AppendJoin(",\n", scene.Frames.Select(frame => "[" + string.Join(", ", frame.Select(M)) + "]"));
            text.Append("]}").Append(s + 1 < All.Count ? ",\n" : "\n");
        }
        text.Append("]}\n");
        return text.ToString();
    }
}
