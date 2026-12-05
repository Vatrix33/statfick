using Statventure.Animation;
using Xunit.Abstractions;

namespace Statventure.Tests.Animation;

/// <summary>
/// The last pass (GM3-P48; Docs/Animation.md, "Spring bones", "The last pass"): after three-vrm's step for a joint, a tail
/// still inside one of its colliders or under the ground is turned out by the smallest turn of its bone about its head,
/// the length kept. It leaves a step that left no tail inside as it was, to the bit; it clears the reference scenes
/// (three-vrm's own step, with which the reference is compared, leaves tails inside); and the cases it can't clear are
/// named and measured here.
/// </summary>
public class SpringPassTests(ITestOutputHelper output)
{
    public static TheoryData<string> SceneNames => new(SpringScenes.All.Select(s => s.Name));

    /// <summary>
    /// How deep a tail went into a collider (the ground left out) and under the ground (both with its hit radius) after any
    /// step of the scene, with the last pass or without: the deepest of each and where.
    /// </summary>
    static (double Colliders, double Ground, string At) Depths(SpringScene scene, bool lastPass)
    {
        var run = scene.Run(lastPass);
        var joints = scene.Chains.SelectMany(c => c).ToArray();
        var (colliders, ground, at) = (0.0, 0.0, "");
        for (var s = 0; s < run.Count; s++)
            for (var j = 0; j < joints.Length; j++)
                foreach (var c in joints[j].Colliders)
                {
                    var depth = -SpringSolver.Distance(scene.Colliders[c], scene.Frames[s + 1], run[s][j], joints[j].HitRadius);
                    if (scene.Colliders[c].Shape == SpringShape.Plane)
                        ground = Math.Max(ground, depth);
                    else if (depth > colliders)
                        (colliders, at) = (depth, $"step {s + 1}, joint {j}, a {scene.Colliders[c].Shape.ToString().ToLowerInvariant()}");
                }
        return (colliders, ground, at);
    }

    /// <summary>
    /// What the pass leaves inside a reference scene, at most (metres): nothing (to 1e-9 m) but in the tail's fall, where at
    /// one step its last bone lies on the ground against a shin meeting the ground at a narrow angle, and the rounds
    /// (<see cref="SpringSolver.PassRounds"/>) close in on their corner without reaching it: 7.4e-6 m measured.
    /// </summary>
    static readonly Dictionary<string, double> Leftovers = new() { ["tail"] = 1e-5 };

    /// <summary>
    /// GM3-P48: with the last pass no tail is left inside a collider or under the ground after any step of the reference
    /// scenes (the rope driven into the ground by the hips, the tail, the skirt's ring on walking legs, the hair about the
    /// head's sphere, the cape on a run, the chains on their limits against the ball), save the tail's corner
    /// (<see cref="Leftovers"/>); without it three-vrm's step leaves them inside (the depths before and after go to
    /// Docs/Animation.md's table).
    /// </summary>
    [Theory]
    [MemberData(nameof(SceneNames))]
    public void ThePassLeavesNoTailInside(string name)
    {
        var scene = SpringScenes.Named(name);
        var before = Depths(scene, false);
        var after = Depths(scene, true);
        output.WriteLine($"| {name} | {before.Colliders:E2} | {before.Ground:E2} | {after.Colliders:E2} | {after.Ground:E2} | {after.At} |");
        if (scene.Colliders.Count > 0)
            Assert.True(Math.Max(before.Colliders, before.Ground) > 1e-4, $"{name}: without the pass no tail goes inside (the scene shows nothing)");
        Assert.True(after.Ground <= 1e-9, $"{name}: a tail is {after.Ground:E3} m under the ground with the pass");
        var allowed = Leftovers.GetValueOrDefault(name, 1e-9);
        Assert.True(after.Colliders <= allowed, $"{name}: a tail is {after.Colliders:E3} m inside a collider with the pass ({after.At}; at most {allowed:E0})");
    }

    /// <summary>
    /// GM3-P48: a step that leaves no tail of a chain inside (three-vrm's step alone, from the same state) gives the same
    /// bits with the pass as without it: every tail, turn and place. Every step of every reference scene, each from the
    /// pass's state; the pass works in some of them (every scene with colliders: in most of the hair's, which lies on the
    /// head).
    /// </summary>
    [Theory]
    [MemberData(nameof(SceneNames))]
    public void WithNoTailInsideThePassChangesNoBit(string name)
    {
        var scene = SpringScenes.Named(name);
        var with = scene.Chains.Select(c => new SpringSolver(c, scene.Colliders)).ToList();
        var without = scene.Chains.Select(c => new SpringSolver(c, scene.Colliders) { LastPass = false }).ToList();
        foreach (var s in with)
            s.Reset(scene.Frames[0]);
        var (same, turned) = (0, 0);
        foreach (var frame in scene.Frames.Skip(1))
            for (var k = 0; k < with.Count; k++)
            {
                var (on, off) = (with[k], without[k]);
                off.CopyStateFrom(on);
                on.Step(frame, SpringScene.Step);
                off.Step(frame, SpringScene.Step);
                var inside = Enumerable.Range(0, off.Count).Any(j => off.Joints[j].Colliders.Any(c =>
                    SpringSolver.Distance(scene.Colliders[c], frame, off.Tail(j), off.Joints[j].HitRadius) < 0));
                if (inside)
                {
                    turned++;
                    continue;
                }
                same++;
                for (var j = 0; j < on.Count; j++)
                    Assert.True(on.Tail(j) == off.Tail(j) && on.Rotation(j) == off.Rotation(j) && on.PreviousRotation(j) == off.PreviousRotation(j)
                        && on.Position(j) == off.Position(j), $"{name}: joint {j} differs with the pass though no tail was inside");
            }
        output.WriteLine($"{name}: {same} chain steps left alone to the bit, {turned} with a tail inside");
        Assert.True(same > 0, $"{name}: no chain step without a tail inside");
        if (scene.Colliders.Count > 0)
            Assert.True(turned > 0, $"{name}: no tail inside in any step");
    }

    /// <summary>One bone hung from slot 1 (still: no stiffness, gravity or inertia), meeting the given colliders.</summary>
    static SpringJointSetup Bone(DVector3 tail, double hitRadius, int[] colliders, SpringLimit? limit = null) => new()
    {
        Slot = 1,
        Translation = DVector3.Zero,
        Rotation = DQuaternion.Identity,
        Scale = new(1, 1, 1),
        Tail = tail,
        Stiffness = 0,
        GravityPower = 0,
        Gravity = new(0, -1, 0),
        Drag = 1,
        HitRadius = hitRadius,
        Colliders = colliders,
        Limit = limit,
    };

    static readonly SpringColliderSetup Ground = new(SpringShape.Plane, 0, DVector3.Zero, new(0, 1, 0), 0);

    static DAffine At(DVector3 place, DQuaternion turn) => DAffine.Compose(place, turn, new(1, 1, 1));

    /// <summary>The bone's tail after a step at <paramref name="frame"/> from its rest at <paramref name="rest"/>, with the pass or without.</summary>
    static DVector3 Stepped(SpringJointSetup bone, IReadOnlyList<SpringColliderSetup> colliders, DAffine[] rest, DAffine[] frame, bool lastPass = true)
    {
        var solver = new SpringSolver([bone], colliders) { LastPass = lastPass };
        solver.Reset(rest);
        solver.Step(frame, SpringScene.Step);
        return solver.Tail(0);
    }

    /// <summary>
    /// GM3-P48's rule for a bone pointing straight into a collider (no turn is the smallest): it turns toward where it
    /// points at rest now (the head 0.15 m over the ground, the bone 0.2 m straight down, its parent turned 30° about X:
    /// out toward −Z, onto the ground); when that too is straight in, toward the world's X. Without the pass three-vrm's
    /// push leaves it straight down, 0.05 m under the ground.
    /// </summary>
    [Fact]
    public void ABoneStraightIntoAColliderTurnsTowardItsRest()
    {
        var bone = Bone(new(0, -0.2, 0), 0, [0]);
        DAffine[] rest = [DAffine.Identity, At(new(0, 0.15, 0), DQuaternion.Identity)];
        var half = Math.Sqrt((1 - Math.Sqrt(0.75)) / 2);
        DAffine[] turned = [DAffine.Identity, At(new(0, 0.15, 0), new DQuaternion(half, 0, 0, Math.Sqrt(1 - half * half)))];
        var toward = Stepped(bone, [Ground], rest, turned);
        Assert.InRange(toward.Y, 0, 1e-9);
        Assert.True(toward.X == 0 && toward.Z < -0.1, $"{toward}");
        Assert.Equal(0.2, (toward - new DVector3(0, 0.15, 0)).Length, 15);
        var world = Stepped(bone, [Ground], rest, rest);
        Assert.InRange(world.Y, 0, 1e-9);
        Assert.True(world.X > 0.1 && world.Z == 0, $"{world}");
        Assert.Equal(new DVector3(0, -0.05, 0).Y, Stepped(bone, [Ground], rest, turned, lastPass: false).Y, 15);
    }

    /// <summary>
    /// A case the pass can't clear (GM3-P48): a head deeper inside than the bone is long (0.3 m under the ground, a bone of
    /// 0.2 m, a hit radius of 0.02 m): the bone points straight out, the tail left the head's depth less the bone's length
    /// plus its hit radius inside (0.12 m).
    /// </summary>
    [Fact]
    public void AHeadDeeperInsideThanTheBoneIsLongPointsStraightOut()
    {
        var bone = Bone(new(0.2, 0, 0), 0.02, [0]);
        DAffine[] frame = [DAffine.Identity, At(new(0, -0.3, 0), DQuaternion.Identity)];
        var tail = Stepped(bone, [Ground], frame, frame);
        Assert.True(tail.X == 0 && tail.Z == 0, $"{tail}");
        Assert.Equal(-0.1, tail.Y, 15);
        var left = -SpringSolver.Distance(Ground, frame, tail, 0.02);
        output.WriteLine($"a head 0.3 m under the ground, a bone of 0.2 m: the tail left {left:F4} m inside");
        Assert.Equal(0.12, left, 15);
    }

    /// <summary>
    /// A case the pass can't clear (GM3-P48): colliders that leave no free direction (a skirt panel's bone of 0.05 m between
    /// two thighs, capsules of 0.09 m at ±0.1 m, its head inside both their reaches with its hit radius of 0.03 m): each
    /// round turns it out of one into the other, none less deep than three-vrm's tail, which the pass keeps: 0.0398 m
    /// inside, as without the pass.
    /// </summary>
    [Fact]
    public void CollidersThatLeaveNoFreeDirectionLeaveTheTailInsideOne()
    {
        SpringColliderSetup[] thighs = [new(SpringShape.Capsule, 0, new(0.1, 0.1, 0), new(0.1, -0.4, 0), 0.09), new(SpringShape.Capsule, 0, new(-0.1, 0.1, 0), new(-0.1, -0.4, 0), 0.09)];
        var bone = Bone(new(0, -0.05, 0), 0.03, [0, 1]);
        DAffine[] frame = [DAffine.Identity, DAffine.Identity];
        double Deepest(DVector3 tail) => thighs.Max(c => -SpringSolver.Distance(c, frame, tail, 0.03));
        var (with, without) = (Stepped(bone, thighs, frame, frame), Stepped(bone, thighs, frame, frame, lastPass: false));
        output.WriteLine($"a panel between two thighs: {Deepest(with):F4} m inside with the pass, {Deepest(without):F4} m without");
        Assert.Equal(without, with);
        Assert.InRange(Deepest(with), 0.0395, 0.04);
    }

    /// <summary>
    /// GM3-P47 with GM3-P48: the limit holds over the pass (it is kept after each round): a bone on a cone of 10° about
    /// straight down, a ball under it that only a turn of 22° would clear, ends on its cone (to 1e-12), inside the ball by
    /// the leftover measured here (0.0367 m).
    /// </summary>
    [Fact]
    public void ALimitHoldsTheBoneInsideAColliderItCantLeave()
    {
        var cone = new SpringLimit { Shape = SpringLimitShape.Cone, Rotation = DQuaternion.Identity, Angle = 10 * Math.PI / 180 };
        SpringColliderSetup[] ball = [new(SpringShape.Sphere, 0, new(0, -0.25, 0), DVector3.Zero, 0.1)];
        var bone = Bone(new(0, -0.2, 0), 0, [0], cone);
        DAffine[] frame = [DAffine.Identity, DAffine.Identity];
        var tail = Stepped(bone, ball, frame, frame);
        var angle = Math.Acos(-tail.Y / 0.2);
        var left = -SpringSolver.Distance(ball[0], frame, tail, 0);
        output.WriteLine($"a cone of 10° into a ball: the bone at {angle * 180 / Math.PI:F6}°, {left:F4} m inside");
        Assert.True(-tail.Y / 0.2 >= cone.Cos - 1e-12, $"the bone is {angle * 180 / Math.PI}° from its axis");
        Assert.InRange(left, 0.036, 0.037);
        // Without the limit the pass clears it.
        Assert.True(SpringSolver.Distance(ball[0], frame, Stepped(bone with { Limit = null }, ball, frame, frame), 0) >= 0);
    }
}
