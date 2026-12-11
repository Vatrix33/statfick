using Statventure.Animation;
using Statventure.Tests.Anime;
using Xunit.Abstractions;

namespace Statventure.Tests.Animation;

/// <summary>
/// The ties between a garment's neighbouring chains (GM3-P66, the user's Q44, 2026-12-11; Docs/Animation.md, "Spring
/// bones", "Ties"): tied links stay within their rest distance and <see cref="SpringTies.Slack"/> of each other, a chain a
/// collider pushes out staying out and lifting its neighbour, two pulled apart meeting halfway; ties that never stretch
/// change no bit; the fit woman's skirt and cape kicked through by her thigh keep their chains together, and the skirt's
/// ties keep their rest when her springs are found again.
/// </summary>
public class SpringTiesTests(ITestOutputHelper output)
{
    const double Seconds = 1.0 / 60;
    static readonly DVector3 Down = new(0, -1, 0);

    static DAffine At(DVector3 place) => DAffine.Compose(place, DQuaternion.Identity, new(1, 1, 1));

    /// <summary>A chain of <paramref name="links"/> links of 0.15 m hanging from slot <paramref name="slot"/> at <paramref name="x"/>, meeting <paramref name="colliders"/>.</summary>
    static SpringJointSetup[] Hanging(double x, int links, IReadOnlyList<int> colliders, int slot = 0) =>
    [
        .. Enumerable.Range(0, links).Select(k => new SpringJointSetup
        {
            Slot = k == 0 ? slot : -1,
            Parent = k - 1,
            Translation = k == 0 ? new DVector3(x, 0, 0) : Down * 0.15,
            Rotation = DQuaternion.Identity,
            Scale = new(1, 1, 1),
            Tail = Down * 0.15,
            Stiffness = 0.5,
            GravityPower = 1,
            Gravity = Down,
            Drag = 0.4,
            HitRadius = 0.02,
            Colliders = colliders,
        }),
    ];

    /// <summary>
    /// Three chains of three links 0.1 m apart in a row, the left one in the way of a ball (0.06 m, on slot 1) swung forward
    /// through it at its middle in 0.5 s and held: the slots at each step, the ball's way 2 cm out of the middle chain's
    /// reach.
    /// </summary>
    static (SpringSolver[] Chains, Func<int, DAffine[]> Slots) Knee()
    {
        SpringColliderSetup[] ball = [new(SpringShape.Sphere, 1, DVector3.Zero, DVector3.Zero, 0.06)];
        SpringSolver[] chains = [.. new[] { -0.1, 0, 0.1 }.Select(x => new SpringSolver(Hanging(x, 3, [0]), ball))];
        DAffine[] Slots(int step)
        {
            var f = Math.Clamp(step * Seconds / 0.5, 0, 1);
            return [DAffine.Identity, At(new(-0.1, -0.3, -0.2 + 0.4 * f * f * (3 - 2 * f)))];
        }
        foreach (var chain in chains)
            chain.Reset(Slots(0));
        return (chains, Slots);
    }

    /// <summary>
    /// The knee: tied (left to middle, middle to right), the chains' links stay within their rest distance and the slack
    /// (within 1 % of it), the slack taken; the left chain the ball pushes stays out of it, the middle one comes forward
    /// with it (more than 4 cm: the slack lets a neighbour lag 5.7 cm behind) and the right one with the middle (more than
    /// 3 mm, where untied it stays where it hangs);
    /// every link keeps its length (within 1e-12 m); untied, the ball parts the left and the middle to more than one and a
    /// half times their rest distance and the others stay where they hang; no tail ends inside the ball.
    /// </summary>
    [Fact]
    public void AChainPushedOutLiftsItsTiedNeighbours()
    {
        foreach (var tied in new[] { true, false })
        {
            var (chains, slots) = Knee();
            var ties = new SpringTies(chains, [(0, 1), (1, 2)]) { On = tied };
            ties.MeasureRest();
            Assert.Equal(0.1, ties.RestDistance(0, 2), 12);
            Assert.Equal(0.1, ties.RestDistance(1, 2), 12);
            var (most, middle, right, longest) = (0.0, 0.0, 0.0, 0.0);
            for (var k = 1; k <= 60; k++)
            {
                var now = slots(k);
                for (var p = 1; p <= 2; p++)
                    ties.Step(now, Seconds, 2);
                most = Math.Max(most, ties.Stretch());
                (middle, right) = (Math.Max(middle, chains[1].Tail(2).Z), Math.Max(right, chains[2].Tail(2).Z));
                foreach (var chain in chains)
                    for (var j = 0; j < 3; j++)
                    {
                        Assert.True(SpringSolver.Distance(chain.Colliders[0], now, chain.Tail(j), 0.02) >= -1e-9, $"step {k}: a tail inside the ball");
                        longest = Math.Max(longest, Math.Abs((chain.Tail(j) - chain.Position(j)).Length - 0.15));
                    }
            }
            output.WriteLine($"{(tied ? "tied" : "untied")}: the links at most {most:F4} times their rest distance apart; the middle chain's tail {middle * 1000:F1} mm forward at most, the right one's {right * 1000:F1} mm; a link's length off by {longest:E2} m at most");
            Assert.True(longest < 1e-12, $"a link's length went off by {longest} m");
            if (tied)
            {
                Assert.True(most <= 1 + SpringTies.Slack + 0.01, $"tied, the links came {most} times their rest distance apart");
                Assert.True(most >= 1 + SpringTies.Slack * 0.9, $"tied, the links came only {most} times their rest distance apart: the slack wasn't given");
                Assert.True(middle > 0.04, $"tied, the middle chain came only {middle} m forward");
                Assert.True(right > 0.003, $"tied, the right chain came only {right} m forward");
            }
            else
            {
                Assert.True(most > 1.5, $"untied, the ball parted the chains only to {most} times their rest distance");
                Assert.True(middle < 0.01 && right < 1e-9, $"untied, the middle chain came {middle} m forward and the right {right} m");
            }
        }
    }

    /// <summary>
    /// Ties that never stretch change no bit: two chains carried sideways and back together (their links stay their rest
    /// distance apart), stepped tied, give each tail what each chain stepped alone gives, bit for bit; and so does a tied
    /// pair with its ties off.
    /// </summary>
    [Fact]
    public void TiesThatNeverStretchChangeNothing()
    {
        DAffine[] Slots(int k) => [At(new(0.3 * Math.Sin(2 * Math.PI * k * Seconds), 0, 0)), DAffine.Identity];
        SpringColliderSetup[] none = [new(SpringShape.Sphere, 1, new(0, -5, 0), DVector3.Zero, 0.01)];
        foreach (var on in new[] { true, false })
        {
            var (tiedLeft, tiedRight) = (new SpringSolver(Hanging(-0.05, 3, [0]), none), new SpringSolver(Hanging(0.05, 3, [0]), none));
            var (left, right) = (new SpringSolver(Hanging(-0.05, 3, [0]), none), new SpringSolver(Hanging(0.05, 3, [0]), none));
            foreach (var solver in new[] { tiedLeft, tiedRight, left, right })
                solver.Reset(Slots(0));
            var ties = new SpringTies([tiedLeft, tiedRight], [(0, 1)]) { On = on };
            ties.MeasureRest();
            for (var k = 1; k <= 90; k++)
            {
                var now = Slots(k);
                for (var p = 1; p <= 2; p++)
                {
                    ties.Step(now, Seconds, 2);
                    left.Step(now, Seconds, 2);
                    right.Step(now, Seconds, 2);
                }
                for (var j = 0; j < 3; j++)
                    Assert.True(tiedLeft.Tail(j) == left.Tail(j) && tiedRight.Tail(j) == right.Tail(j) && tiedLeft.Rotation(j) == left.Rotation(j),
                        $"ties {(on ? "on" : "off")}, step {k}, joint {j}: the tied chains went otherwise");
            }
            Assert.True(ties.Stretch() < 1 + 1e-9);
        }
    }

    /// <summary>
    /// Two tied chains pulled apart (their roots, on two slots, from 0.1 m to 0.16 m apart in 0.5 s), neither pushed by a
    /// collider: the round brings them together, each moving half the way, so they stay mirror images of each other (within
    /// 1e-12 m) and within their rest distance and the slack (within 1 % of it), the slack taken, every link its length;
    /// untied they hang as far apart as their roots.
    /// </summary>
    [Fact]
    public void ChainsPulledApartMeetHalfway()
    {
        DAffine[] Slots(int k)
        {
            var f = Math.Clamp(k * Seconds / 0.5, 0, 1);
            var apart = 0.03 * f * f * (3 - 2 * f);
            return [At(new(-apart, 0, 0)), At(new(apart, 0, 0))];
        }
        SpringColliderSetup[] none = [new(SpringShape.Sphere, 0, new(0, -5, 0), DVector3.Zero, 0.01)];
        foreach (var tied in new[] { true, false })
        {
            var (left, right) = (new SpringSolver(Hanging(-0.05, 3, [0]), none), new SpringSolver(Hanging(0.05, 3, [0], 1), none));
            left.Reset(Slots(0));
            right.Reset(Slots(0));
            var ties = new SpringTies([left, right], [(0, 1)]) { On = tied };
            ties.MeasureRest();
            var (most, mirror, longest) = (0.0, 0.0, 0.0);
            for (var k = 1; k <= 60; k++)
            {
                for (var p = 1; p <= 2; p++)
                    ties.Step(Slots(k), Seconds, 2);
                most = Math.Max(most, ties.Stretch());
                for (var j = 0; j < 3; j++)
                {
                    var (l, r) = (left.Tail(j), right.Tail(j));
                    mirror = Math.Max(mirror, Math.Max(Math.Abs(l.X + r.X), Math.Max(Math.Abs(l.Y - r.Y), Math.Abs(l.Z - r.Z))));
                    foreach (var chain in new[] { left, right })
                        longest = Math.Max(longest, Math.Abs((chain.Tail(j) - chain.Position(j)).Length - 0.15));
                }
            }
            output.WriteLine($"{(tied ? "tied" : "untied")}: the links at most {most:F4} times their rest distance apart; the chains {mirror:E2} m from mirror images; a link's length off by {longest:E2} m at most");
            Assert.True(mirror < 1e-12, $"the chains went {mirror} m from mirror images of each other");
            Assert.True(longest < 1e-12, $"a link's length went off by {longest} m");
            if (tied)
            {
                Assert.True(most <= 1 + SpringTies.Slack + 0.01, $"tied, the links came {most} times their rest distance apart");
                Assert.True(most >= 1 + SpringTies.Slack * 0.9, $"tied, the links came only {most} times their rest distance apart: the slack wasn't given");
            }
            else
                Assert.True(most > 1.55, $"untied, the chains came only {most} times their rest distance apart");
        }
    }

    /// <summary>A tie is two of the chains, each pair once, the chains of as many joints: else an <see cref="ArgumentException"/>.</summary>
    [Fact]
    public void ATieIsTwoOfTheChainsOfAsManyJoints()
    {
        SpringColliderSetup[] none = [new(SpringShape.Sphere, 1, new(0, -5, 0), DVector3.Zero, 0.01)];
        var (a, b, shorter) = (new SpringSolver(Hanging(-0.05, 3, [0]), none), new SpringSolver(Hanging(0.05, 3, [0]), none), new SpringSolver(Hanging(0.15, 2, [0]), none));
        Assert.Equal(2, new SpringTies([a, b], [(0, 1)]).Solvers.Count);
        Assert.Throws<ArgumentException>(() => new SpringTies([a, b], [(0, 2)]));
        Assert.Throws<ArgumentException>(() => new SpringTies([a, b], [(-1, 1)]));
        Assert.Throws<ArgumentException>(() => new SpringTies([a, b], [(1, 1)]));
        Assert.Throws<ArgumentException>(() => new SpringTies([a, b], [(0, 1), (1, 0)]));
        Assert.Throws<ArgumentException>(() => new SpringTies([a, shorter], [(0, 1)]));
        Assert.Throws<ArgumentException>(() => new SpringTies([], []));
    }

    static readonly IReadOnlyDictionary<string, SpringPreset> GarmentPresets = new Dictionary<string, SpringPreset>
    {
        ["skirt-pleated"] = new() { Stiffness = 1.0, GravityPower = 0.5, Drag = 0.45, HitRadius = 0.04 },
        ["skirt-front"] = new() { Stiffness = 0.4, GravityPower = 0.9, Drag = 0.45, HitRadius = 0.04 },
        ["cape"] = new() { Stiffness = 0.6, GravityPower = 0.8, Drag = 0.35, HitRadius = 0.03 },
        ["bust"] = new() { Stiffness = 3.0, GravityPower = 0.1, Drag = 0.2, LimitAngle = 7 },
    };

    static DQuaternion About(DVector3 axis, double angle)
    {
        var s = Math.Sin(angle / 2);
        return new(axis.X * s, axis.Y * s, axis.Z * s, Math.Cos(angle / 2));
    }

    /// <summary>The fit woman's legs swaying, her left thigh kicked forward 80° in 0.15 s from 1.2 s and held.</summary>
    static SpringPose Kick(double t)
    {
        var sway = 0.05 * Math.Sin(2 * Math.PI * t);
        var f = Math.Clamp((t - 1.2) / 0.15, 0, 1);
        return new(DAffine.Identity, new Dictionary<string, DQuaternion>
        {
            ["thigh.L"] = About(new(1, 0, 0), sway + 1.4 * f * f * (3 - 2 * f)),
            ["thigh.R"] = About(new(1, 0, 0), -sway),
        }, new Dictionary<string, DVector3>());
    }

    /// <summary>
    /// The fit woman's test skirt and cape (their chains tied round the waist and across, Tools/Models/anime/garments.py)
    /// while her left thigh kicks up through the skirt's front and, its top swinging back, into the cape's middle: tied, no
    /// two neighbouring links come farther apart than <paramref name="tiedMost"/> times their rest distance; untied, the
    /// thigh parts them to more than <paramref name="untiedLeast"/>. Where a pushed chain's neighbour is hinged (each
    /// garment chain swings only in its own plane, straight out from the body, the user's Q31) the tie brings it only as
    /// near as its plane allows, and the planes of chains lifted far fan apart: so the tied garments keep more than the
    /// slack (measured 1.95 and 3.23; untied 6.16 and 8.46).
    /// </summary>
    [Theory]
    [InlineData("parts/skirt/test/human-female-average", 2.0, 4.0)]
    [InlineData("parts/cape/test/human-female-average", 3.5, 6.0)]
    public void AKneeLiftsTheGarmentInsteadOfPartingIt(string garment, double tiedMost, double untiedLeast)
    {
        foreach (var tied in new[] { true, false })
        {
            var rig = new SpringRig(AnimeFiles.Load("mannequins/human-female-average"), [AnimeFiles.Load(garment)], GarmentPresets, Kick);
            var ties = Assert.Single(rig.Springs.Ties);
            ties.On = tied;
            var (calm, most, longest) = (0.0, 0.0, 0.0);
            for (var k = 1; k <= 120; k++)
            {
                rig.Frame(Seconds);
                if (k < 72)
                    calm = Math.Max(calm, ties.Stretch());
                most = Math.Max(most, ties.Stretch());
                foreach (var chain in ties.Solvers)
                    for (var j = 0; j < chain.Count; j++)
                        longest = Math.Max(longest, Math.Abs((chain.Tail(j) - chain.Position(j)).Length - chain.Length(j)));
            }
            output.WriteLine($"{garment}, {(tied ? "tied" : "untied")}: neighbouring links at most {most:F3} times their rest distance apart ({calm:F3} before the kick); a link's length off by {longest:E2} m at most");
            // Before the kick the ties never stretch: the garment hangs and sways as untied.
            Assert.True(calm < 1 + SpringTies.Slack, $"before the kick, neighbouring links came {calm} times their rest distance apart");
            Assert.True(longest < 1e-12, $"a link's length went off by {longest} m");
            if (tied)
                Assert.True(most <= tiedMost, $"tied, neighbouring links came {most} times their rest distance apart");
            else
                Assert.True(most > untiedLeast, $"untied, the thigh parted neighbouring links only to {most} times their rest distance");
        }
    }

    /// <summary>
    /// A garment's ties kept when the figure's springs are found again (its clothes changed: <see cref="FigureSprings"/>
    /// made with the springs before): the fit woman in the test skirt, her thigh kicked into it and held, her springs
    /// found again with the skirt on as before: the ties take the rest distances they had, not the pose's, and the skirt
    /// goes on as in a figure whose springs weren't found again, bit for bit.
    /// </summary>
    [Fact]
    public void AGarmentsTiesKeepTheirRestWhenItsSpringsAreFoundAgain()
    {
        static SpringPose Held(double t) => Kick(Math.Min(t, 1.4));
        var body = AnimeFiles.Load("mannequins/human-female-average");
        var skirt = AnimeFiles.Load("parts/skirt/test/human-female-average");
        var (same, changing) = (new SpringRig(body, [skirt], GarmentPresets, Held), new SpringRig(body, [skirt], GarmentPresets, Held));
        for (var k = 1; k <= 90; k++)
        {
            same.Frame(Seconds);
            changing.Frame(Seconds);
        }
        var was = Assert.Single(changing.Springs.Ties);
        var stretched = was.Stretch();
        changing.Wear([skirt]);
        var ties = Assert.Single(changing.Springs.Ties);
        output.WriteLine($"the skirt's links at most {stretched:F3} times their rest distance apart when its springs were found again");
        Assert.NotSame(was, ties);
        Assert.True(stretched > 1 + SpringTies.Slack / 2, $"the thigh stretched the skirt's ties only to {stretched}");
        for (var p = 0; p < ties.Pairs.Count; p++)
            for (var j = 0; j < ties.Solvers[0].Count; j++)
                Assert.True(ties.RestDistance(p, j) == was.RestDistance(p, j), $"the tie {p}'s rest distance at joint {j} wasn't kept");
        for (var k = 1; k <= 30; k++)
        {
            same.Frame(Seconds);
            changing.Frame(Seconds);
            Assert.True(SpringRig.Apart(same.Tails(), changing.Tails()) == 0, $"frame {k} after: the skirt found again went otherwise");
        }
    }
}
