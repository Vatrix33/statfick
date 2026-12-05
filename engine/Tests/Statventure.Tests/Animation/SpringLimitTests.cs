using Statventure.Animation;
using Xunit.Abstractions;

namespace Statventure.Tests.Animation;

/// <summary>
/// The limits (GM3-P47; Docs/Animation.md, "Spring bones"): VRMC_springBone_limit 1.0's cone and hinge, held to three-vrm
/// in the reference's "limits" scene (<see cref="SpringReferenceTests"/>), and here never exceeded after any step, with the
/// last pass and without; the cosine of their angle the same bits on every machine.
/// </summary>
public class SpringLimitTests(ITestOutputHelper output)
{
    /// <summary>
    /// Each limited joint's bone after the solver's last step, in its limit's space (worked out here again from the solver's
    /// turns: the parent's world turn, the joint's rest turn, its bone's rest axis made Y, the limit's own turn).
    /// </summary>
    static IEnumerable<(int Joint, SpringLimit Limit, DVector3 Bone)> InLimitSpace(SpringSolver solver, DAffine[] frame)
    {
        var world = new DAffine[solver.Count];
        for (var j = 0; j < solver.Count; j++)
        {
            var joint = solver.Joints[j];
            var parent = joint.Parent >= 0 ? world[joint.Parent] : frame[joint.Slot];
            world[j] = parent * DAffine.Compose(joint.Translation, solver.Rotation(j), joint.Scale);
            if (joint.Limit is not { } limit)
                continue;
            var space = (parent.Decompose().Rotation * joint.Rotation).Normalized() * DQuaternion.FromTo(new(0, 1, 0), joint.Tail.Normalized()) * limit.Rotation;
            yield return (j, limit, space.Conjugate.Rotate((solver.Tail(j) - solver.Position(j)).Normalized()));
        }
    }

    /// <summary>
    /// After every step of the limits' scene (the post shaken and turned), with the last pass and without, each cone's bone is
    /// within its angle of its axis and each hinge's in its plane and within its angle (to 1e-12); every limit is reached
    /// (its bone on its edge at some step), so the rule is tested where it holds something.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheLimitsAreNeverExceeded(bool lastPass)
    {
        var scene = SpringScenes.Named("limits");
        var solvers = scene.Chains.Select(c => new SpringSolver(c, scene.Colliders) { LastPass = lastPass }).ToList();
        foreach (var s in solvers)
            s.Reset(scene.Frames[0]);
        var (past, off) = (double.MinValue, 0.0);
        var reached = new HashSet<(int, int)>();
        foreach (var frame in scene.Frames.Skip(1))
            for (var c = 0; c < solvers.Count; c++)
            {
                solvers[c].Step(frame, SpringScene.Step);
                foreach (var (j, limit, bone) in InLimitSpace(solvers[c], frame))
                {
                    past = Math.Max(past, limit.Cos - bone.Y);
                    if (limit.Shape == SpringLimitShape.Hinge)
                        off = Math.Max(off, Math.Abs(bone.X));
                    if (bone.Y - limit.Cos < 1e-9)
                        reached.Add((c, j));

                }
            }
        output.WriteLine($"the pass {(lastPass ? "on" : "off")}: a bone at most {past:E2} past its limit's angle (in its cosine), a hinge's {off:E2} out of its plane; {reached.Count} of 4 limits reached");
        Assert.True(past <= 1e-12, $"a bone is past its limit by {past:E3} in the cosine");
        Assert.True(off <= 1e-12, $"a hinge's bone is {off:E3} out of its plane");
        Assert.Equal(4, reached.Count);
    }

    /// <summary>
    /// A bone along its parent's −Y (three-vrm turns the limit's Y onto it about X, not the shortest way's Z): a cone of 10°
    /// turned 30° about X, gravity alone pulling it down for ten seconds, leaves the bone on the cone's edge nearest straight
    /// down, 20° toward −Z (to 1e-6).
    /// </summary>
    [Fact]
    public void ABoneStraightDownItsParentsYTurnsItsLimitAboutX()
    {
        var half = 15 * Math.PI / 180;
        var turn = new DQuaternion(Math.Sqrt((1 - SpringMath.Cos(2 * half)) / 2), 0, 0, Math.Sqrt((1 + SpringMath.Cos(2 * half)) / 2));
        var cone = new SpringLimit { Shape = SpringLimitShape.Cone, Rotation = turn, Angle = 10 * Math.PI / 180 };
        var bone = new SpringJointSetup
        {
            Slot = 0, Translation = DVector3.Zero, Rotation = DQuaternion.Identity, Scale = new(1, 1, 1), Tail = new(0, -0.2, 0),
            Stiffness = 0, GravityPower = 1, Gravity = new(0, -1, 0), Drag = 0.4, HitRadius = 0, Limit = cone,
        };
        var solver = new SpringSolver([bone], []);
        DAffine[] still = [DAffine.Identity];
        solver.Reset(still);
        for (var k = 0; k < 600; k++)
            solver.Step(still, SpringScene.Step);
        var way = (solver.Tail(0) - solver.Position(0)).Normalized();
        var expected = new DVector3(0, -SpringMath.Cos(20 * Math.PI / 180), -Math.Sqrt(1 - Math.Pow(SpringMath.Cos(20 * Math.PI / 180), 2)));
        output.WriteLine($"the bone rests at {way}");
        Assert.True((way - expected).Length < 1e-6, $"the bone rests at {way}, not {expected}");
    }

    /// <summary>
    /// A bone pointing straight against its cone (three-vrm's singular case: no way across is the nearest) goes to the cone's
    /// edge on its space's +Z side, its length kept: a bone hanging down, its 30° cone turned a half turn to point up.
    /// </summary>
    [Fact]
    public void ABoneStraightAgainstItsConeGoesToTheEdgeOnItsZSide()
    {
        var cone = new SpringLimit { Shape = SpringLimitShape.Cone, Rotation = new DQuaternion(1, 0, 0, 0), Angle = 30 * Math.PI / 180 };
        var way = OneStep(new(0, -0.2, 0), cone);
        var expected = new DVector3(0, cone.Cos, Math.Sqrt(1 - cone.Cos * cone.Cos));
        output.WriteLine($"the bone after a step: {way}");
        Assert.True((way * (1 / 0.2) - expected).Length < 1e-12, $"the bone points {way}, not {expected} at 0.2 m");
        Assert.True(Math.Abs(way.Length - 0.2) < 1e-15, $"the bone is {way.Length} m long");
    }

    /// <summary>
    /// A bone along its hinge's axis (three-vrm's singular case: no way in its plane is the nearest) goes to the hinge's Y:
    /// a bone up, its hinge turned a quarter turn about Z so the hinge's axis is the bone's, after a step points along −X.
    /// </summary>
    [Fact]
    public void ABoneAlongItsHingesAxisGoesToTheHingesY()
    {
        var hinge = new SpringLimit { Shape = SpringLimitShape.Hinge, Rotation = new DQuaternion(0, 0, Math.Sqrt(0.5), Math.Sqrt(0.5)), Angle = 30 * Math.PI / 180 };
        var way = OneStep(new(0, 0.2, 0), hinge);
        output.WriteLine($"the bone after a step: {way}");
        Assert.True((way - new DVector3(-0.2, 0, 0)).Length < 1e-12, $"the bone points {way}, not along −X");
    }

    /// <summary>A bone at the origin, its tail at <paramref name="tail"/>, still and without forces, after one step: its tail less its head.</summary>
    static DVector3 OneStep(DVector3 tail, SpringLimit limit)
    {
        var bone = new SpringJointSetup
        {
            Slot = 0, Translation = DVector3.Zero, Rotation = DQuaternion.Identity, Scale = new(1, 1, 1), Tail = tail,
            Stiffness = 0, GravityPower = 0, Gravity = new(0, -1, 0), Drag = 0.4, HitRadius = 0, Limit = limit,
        };
        var solver = new SpringSolver([bone], []);
        DAffine[] still = [DAffine.Identity];
        solver.Reset(still);
        solver.Step(still, SpringScene.Step);
        return solver.Tail(0) - solver.Position(0);
    }

    /// <summary>
    /// The limits' cosine is taken once at load by + − × ÷ alone (the C runtime's cosine may differ in the last bit between
    /// glibc and Windows): within 4.5e-16 of the true one over 0 to π, 1 at 0, −1 at π, and nothing outside 0 to π.
    /// </summary>
    [Fact]
    public void TheLimitsCosineIsTheTrueOneByTheFourOperations()
    {
        var worst = 0.0;
        for (var k = 0; k <= 3600; k++)
        {
            var angle = Math.PI * k / 3600;
            worst = Math.Max(worst, Math.Abs(SpringMath.Cos(angle) - Math.Cos(angle)));
        }
        output.WriteLine($"the largest gap to Math.Cos over 0 to π: {worst:E2}");
        Assert.True(worst <= 4.5e-16, $"{worst:E3}");
        Assert.Equal(1.0, SpringMath.Cos(0));
        Assert.Equal(-1.0, SpringMath.Cos(Math.PI));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpringMath.Cos(-1e-9));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpringMath.Cos(Math.PI + 1e-9));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpringMath.Cos(double.NaN));
        // A limit's angle is held from 0 to π (three-vrm's clamp), its cosine taken with it.
        var wide = new SpringLimit { Shape = SpringLimitShape.Cone, Rotation = DQuaternion.Identity, Angle = 180 * (Math.PI / 180) + 1e-9 };
        Assert.Equal((Math.PI, -1.0), (wide.Angle, wide.Cos));
        var turned = wide with { Angle = Math.PI / 3 };
        Assert.Equal(SpringMath.Cos(Math.PI / 3), turned.Cos);
    }
}
