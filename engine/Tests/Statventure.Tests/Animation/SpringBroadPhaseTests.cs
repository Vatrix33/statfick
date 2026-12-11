using System.Runtime.CompilerServices;
using Statventure.Animation;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Humanoid;
using Xunit.Abstractions;

namespace Statventure.Tests.Animation;

/// <summary>
/// The broad phase (GM3-P64; Docs/Animation.md, "Spring bones", "The broad phase"): a joint's tail is tested against a
/// bone's colliders only when it is within reach of the sphere about them all. A bone out of reach is never tested (in the
/// step, the last pass's depth or its rounds); a bone that comes to a still tail is met on the step it arrives; and it
/// changes no bit: the reference scenes, the lizardman's and the Half-Beast's tails on the game's colliders, and random
/// bones turned, stretched and moved, each run with it and without.
/// </summary>
public class SpringBroadPhaseTests(ITestOutputHelper output)
{
    static readonly DVector3 Down = new(0, -1, 0);

    /// <summary>A joint hanging from slot 0's origin with its tail 1 m straight down, still (no stiffness, gravity or motion).</summary>
    static SpringJointSetup Hanging(IReadOnlyList<int> colliders) => new()
    {
        Slot = 0,
        Translation = DVector3.Zero,
        Rotation = DQuaternion.Identity,
        Scale = new(1, 1, 1),
        Tail = Down,
        Stiffness = 0,
        GravityPower = 0,
        Gravity = Down,
        Drag = 1,
        HitRadius = 0.02,
        Colliders = colliders,
    };

    static DAffine At(DVector3 place) => DAffine.Compose(place, DQuaternion.Identity, new(1, 1, 1));

    /// <summary>
    /// A bone out of reach is never tested: a tail between two spheres of one bone that overlap where it hangs (so the step
    /// pushes it from one into the other and the last pass turns it in rounds), a ground under it, and another bone's
    /// spheres and capsule 5 m away. With the broad phase the far bone's colliders are tested not once, in the step, the
    /// pass's depth or its rounds; the near bone's and the ground are; without it every collider is, and the tail is the
    /// same to the bit.
    /// </summary>
    [Fact]
    public void ABoneOutOfReachIsNeverTested()
    {
        SpringColliderSetup[] colliders =
        [
            new(SpringShape.Sphere, 1, new(0.05, -1, 0), DVector3.Zero, 0.1),
            new(SpringShape.Sphere, 1, new(-0.1, -1, 0), DVector3.Zero, 0.1),
            new(SpringShape.Plane, 0, new(0, -1.2, 0), new(0, 1, 0), 0),
            new(SpringShape.Sphere, 2, new(0, -1, 0), DVector3.Zero, 0.2),
            new(SpringShape.Capsule, 2, new(0, 0, 0), new(0, -1, 0), 0.1),
            new(SpringShape.Sphere, 2, new(0.3, -0.5, 0), DVector3.Zero, 0.05),
        ];
        DAffine[] slots = [DAffine.Identity, DAffine.Identity, At(new(5, 0, 0))];
        var joint = Hanging([0, 1, 2, 3, 4, 5]);
        SpringSolver Run(bool broadPhase, bool lastPass)
        {
            var solver = new SpringSolver([joint], colliders) { BroadPhase = broadPhase, LastPass = lastPass };
            solver.Reset(slots);
            for (var k = 0; k < 3; k++)
                solver.Step(slots, 1.0 / 60);
            return solver;
        }
        // The step alone leaves the tail inside the near bone: the last pass has rounds to turn.
        var stepAlone = Run(false, false);
        Assert.True(colliders.Take(2).Min(c => SpringSolver.Distance(c, slots, stepAlone.Tail(0), joint.HitRadius)) < 0,
            "the step alone left the tail outside the near bone: the pass would have no rounds");
        var with = Run(true, true);
        var without = Run(false, true);
        output.WriteLine($"tests of each collider with the broad phase: {string.Join(", ", colliders.Select((_, c) => with.TestsOf(c)))}; " +
                         $"without: {string.Join(", ", colliders.Select((_, c) => without.TestsOf(c)))}");
        Assert.Equal(without.Tail(0), with.Tail(0));
        foreach (var c in new[] { 0, 1, 2 })
            Assert.True(with.TestsOf(c) > 3, $"collider {c} (the near bone's or the ground) tested only {with.TestsOf(c)} times in 3 steps");
        foreach (var c in new[] { 3, 4, 5 })
        {
            Assert.True(with.TestsOf(c) == 0, $"collider {c}, on the bone 5 m away, tested {with.TestsOf(c)} times");
            Assert.True(without.TestsOf(c) == with.TestsOf(0), $"without the broad phase collider {c} tested {without.TestsOf(c)} times, not as often as the near one ({with.TestsOf(0)})");
        }
    }

    /// <summary>
    /// A bone that comes to a still tail is met on the step it arrives: the tail hangs still (the same bits each step) while
    /// a bone's sphere is 5 m away, then the bone moves so the sphere holds the tail; that step pushes it out, as without
    /// the broad phase (what a bone was found to be out of reach of is asked again once the bones have moved).
    /// </summary>
    [Fact]
    public void ABoneThatComesToAStillTailMeetsItTheStepItArrives()
    {
        SpringColliderSetup[] colliders = [new(SpringShape.Sphere, 1, new(0.05, -1, 0), DVector3.Zero, 0.1)];
        DAffine[] far = [DAffine.Identity, At(new(5, 0, 0))], near = [DAffine.Identity, DAffine.Identity];
        var tails = new List<DVector3>[2];
        foreach (var broadPhase in new[] { true, false })
        {
            var solver = new SpringSolver([Hanging([0])], colliders) { BroadPhase = broadPhase };
            solver.Reset(far);
            var list = tails[broadPhase ? 0 : 1] = [];
            foreach (var slots in new[] { far, far, near, near })
            {
                solver.Step(slots, 1.0 / 60);
                list.Add(solver.Tail(0));
            }
        }
        output.WriteLine($"the tail with the broad phase: {string.Join("; ", tails[0])}");
        Assert.Equal(Down, tails[0][0]);
        Assert.Equal(Down, tails[0][1]);
        Assert.True(tails[0][2] != Down, "the sphere came to the still tail and the step didn't push it out");
        Assert.True(SpringSolver.Distance(colliders[0], near, tails[0][2], 0.02) > -1e-9, "the tail left inside the sphere that came to it");
        Assert.Equal(tails[1], tails[0]);
    }

    /// <summary>
    /// Random bones (turned, stretched up to twice and squeezed to half along each axis, sheared, moved) carrying spheres and
    /// capsules of random sizes around a three-joint chain swung by its slot, with a random hit radius, stiffness,
    /// gravity and drag and sometimes a ground: 300 cases of 40 steps, every tail the same to the bit with the broad phase
    /// as without it, with the last pass and without; the colliders change the path in most cases, and the broad phase
    /// skips tests.
    /// </summary>
    [Fact]
    public void RandomBonesGiveTheSameBitsWithTheBroadPhaseAsWithout()
    {
        var random = new Random(64);
        double U(double from, double to) => from + (to - from) * random.NextDouble();
        DVector3 V(double size) => new(U(-size, size), U(-size, size), U(-size, size));
        DQuaternion Q() => new DQuaternion(U(-1, 1), U(-1, 1), U(-1, 1), U(-1, 1)).Normalized();
        // A bone's world: a turn and a stretch under a parent's turn and stretch, so sheared as a child of a stretched bone is.
        DAffine Bone() => DAffine.Compose(V(0.4) + new DVector3(0, -0.5, 0), Q(), new(U(0.5, 2), U(0.5, 2), U(0.5, 2)))
            * DAffine.Compose(DVector3.Zero, Q(), new(U(0.5, 2), U(0.5, 2), U(0.5, 2)));
        var (changed, cases, testsWith, testsWithout) = (0, 300, 0L, 0L);
        for (var n = 0; n < cases; n++)
        {
            var bones = random.Next(1, 4);
            var colliders = new List<SpringColliderSetup>();
            for (var b = 1; b <= bones; b++)
                for (var k = random.Next(1, 5); k > 0; k--)
                {
                    var offset = V(0.25);
                    colliders.Add(random.Next(2) == 0
                        ? new(SpringShape.Sphere, b, offset, DVector3.Zero, U(0.01, 0.15))
                        : new(SpringShape.Capsule, b, offset, offset + V(0.3), U(0.01, 0.15)));
                }
            if (random.Next(3) == 0)
                colliders.Add(new(SpringShape.Plane, 0, new(0, U(-1.1, -0.6), 0), new(0, 1, 0), 0));
            var order = colliders.Select((_, c) => c).OrderBy(_ => random.Next()).ToArray();
            var hit = U(0, 0.08);
            var (stiffness, gravity, drag) = (U(0, 2), U(0, 2), U(0.1, 0.9));
            var bonesOfTheChain = Enumerable.Range(0, 3).Select(_ => new DVector3(U(-0.1, 0.1), -0.3, U(-0.1, 0.1))).ToArray();
            var chain = Enumerable.Range(0, 3).Select(j => new SpringJointSetup
            {
                Parent = j - 1,
                Slot = j == 0 ? 0 : -1,
                Translation = j == 0 ? DVector3.Zero : bonesOfTheChain[j - 1],
                Rotation = j == 0 ? Q() : DQuaternion.Identity,
                Scale = new(1, 1, 1),
                Tail = bonesOfTheChain[j],
                Stiffness = stiffness,
                GravityPower = gravity,
                Gravity = Down,
                Drag = drag,
                HitRadius = hit,
                Colliders = order,
            }).ToArray();
            // Each slot goes from one random place to another over the steps: the chain's slot turning about the origin, a
            // bone's transform mixed column by column (sheared on the way as at its ends).
            var from = Enumerable.Range(0, bones + 1).Select(s => s == 0 ? DAffine.Compose(DVector3.Zero, Q(), new(1, 1, 1)) : Bone()).ToArray();
            var to = Enumerable.Range(0, bones + 1).Select(s => s == 0 ? DAffine.Compose(DVector3.Zero, Q(), new(1, 1, 1)) : Bone()).ToArray();
            var frames = Enumerable.Range(0, 41).Select(f =>
                Enumerable.Range(0, bones + 1).Select(s =>
                {
                    var (a, b, u) = (from[s], to[s], f / 40.0);
                    if (s == 0)
                    {
                        var (ta, ra, sa) = a.Decompose();
                        var (tb, rb, sb) = b.Decompose();
                        return DAffine.Compose(ta.Lerp(tb, u), ra.Nlerp(rb, u), sa.Lerp(sb, u));
                    }
                    return new DAffine(a.X.Lerp(b.X, u), a.Y.Lerp(b.Y, u), a.Z.Lerp(b.Z, u), a.T.Lerp(b.T, u));
                }).ToArray()).ToList();
            List<DVector3> Run(bool broadPhase, bool lastPass, IReadOnlyList<SpringColliderSetup> setups, out long tests)
            {
                var solver = new SpringSolver(setups.Count == 0 ? [.. chain.Select(j => j with { Colliders = [] })] : chain, setups)
                {
                    BroadPhase = broadPhase,
                    LastPass = lastPass,
                };
                solver.Reset(frames[0]);
                var tails = new List<DVector3>();
                foreach (var frame in frames.Skip(1))
                {
                    solver.Step(frame, 1.0 / 60);
                    tails.AddRange(Enumerable.Range(0, solver.Count).Select(solver.Tail));
                }
                tests = solver.CollisionTests;
                return tails;
            }
            foreach (var lastPass in new[] { true, false })
            {
                var with = Run(true, lastPass, colliders, out var a);
                var without = Run(false, lastPass, colliders, out var b);
                var first = with.Zip(without).Select((p, i) => (p, i)).FirstOrDefault(q => q.p.First != q.p.Second);
                Assert.True(with.SequenceEqual(without),
                    $"case {n} (last pass {lastPass}): tail {first.i % 3} at step {first.i / 3 + 1} is {first.p.First} with the broad phase, {first.p.Second} without");
                (testsWith, testsWithout) = (testsWith + a, testsWithout + b);
                if (lastPass && !with.SequenceEqual(Run(false, true, [], out _)))
                    changed++;
            }
        }
        output.WriteLine($"{cases} cases: the colliders changed the path in {changed}; {testsWith} collider tests with the broad phase, {testsWithout} without");
        Assert.True(changed >= cases / 2, $"the colliders changed the path in only {changed} of {cases} cases: too few meetings to show anything");
        Assert.True(testsWith < testsWithout, "the broad phase skipped no test");
    }

    public static TheoryData<string> Scenes => new(SpringScenes.All.Select(s => s.Name).Concat(["lizardman", "half-beast"]));

    /// <summary>The game's tail presets (Assets/Data's data/springs).</summary>
    static readonly Lazy<IReadOnlyDictionary<string, SpringPreset>> GamePresets = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(HumanoidFiles.Engine, "Assets", "Data"))]);
        return SpringPreset.LoadAll(data);
    });

    /// <summary>
    /// A race's average man with a tail on its chain, on the body's colliders (GM3-P62's bands) and the ground, swung by the
    /// game's presets under the reference tail scene's motion (a turn a second, then the hips leaning back 60° and
    /// dropping half a metre, so the tail sweeps the legs and meets the ground).
    /// </summary>
    static readonly Dictionary<string, Lazy<SpringScene>> RaceScenes = new()
    {
        ["lizardman"] = new(() => RaceScene("lizardman", "lizard")),
        ["half-beast"] = new(() => RaceScene("half-beast", "fox")),
    };

    static SpringScene RaceScene(string race, string tail) =>
        SpringScenes.Make(race, HumanoidFiles.Load($"bodies/{race}-male-average"), [HumanoidFiles.Load($"parts/tail/{tail}/{race}-male-average")],
            "tail.", 150, t => SpringScenes.MotionAt("tail", t), GamePresets.Value);

    /// <summary>
    /// The broad phase changes no bit in a scene: the reference scenes and the two races' tails on the game's colliders,
    /// with the last pass and without; how many collider tests each made with it and without goes to the output (on the
    /// races' tails it skips most of them).
    /// </summary>
    [Theory]
    [MemberData(nameof(Scenes))]
    public void TheBroadPhaseChangesNoBitInAScene(string name)
    {
        var scene = RaceScenes.TryGetValue(name, out var race) ? race.Value : SpringScenes.Named(name);
        foreach (var lastPass in new[] { true, false })
        {
            var (with, without) = (new StrongBox<long>(), new StrongBox<long>());
            var on = scene.Run(lastPass, true, with);
            var off = scene.Run(lastPass, false, without);
            output.WriteLine($"{name}, last pass {(lastPass ? "on" : "off")}: {scene.Joints} joints, {scene.Colliders.Count} colliders, " +
                             $"{with.Value} collider tests with the broad phase, {without.Value} without ({100.0 * with.Value / Math.Max(1, without.Value):F1} %)");
            for (var s = 0; s < on.Count; s++)
                Assert.True(on[s].SequenceEqual(off[s]), $"{name} (last pass {lastPass}): the tails at step {s + 1} differ with the broad phase");
            if (race != null)
                Assert.True(with.Value < without.Value, $"{name}: the broad phase skipped no test");
        }
    }
}
