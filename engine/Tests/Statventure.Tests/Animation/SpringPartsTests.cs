using Statventure.Animation;
using Statventure.Tests.Anime;
using Xunit.Abstractions;

namespace Statventure.Tests.Animation;

/// <summary>
/// The figures' steps in two parts (GM3-P65, the user's Q43, 2026-12-11; Docs/Animation.md, "Spring bones", "Two parts a
/// step"): each 1/60 s step is taken in <see cref="FigureSprings.Parts"/> parts, the body halfway between the last step's
/// slots and the step's own for the first, so the chains move as at 120 Hz; a part keeps and pulls as much a second as a
/// whole step; one part is the whole step (the reference scenes', bit for bit); a figure carried while it moves, and a
/// seek, take their parts as if neither had happened; a seek's replay done by hand (from rest, the rise, two parts a
/// step) is the figure's, bit for bit.
/// </summary>
public class SpringPartsTests(ITestOutputHelper output)
{
    const double Seconds = 1.0 / 60;
    static readonly DVector3 Down = new(0, -1, 0);

    static DAffine At(DVector3 place) => DAffine.Compose(place, DQuaternion.Identity, new(1, 1, 1));

    static DQuaternion About(DVector3 axis, double angle)
    {
        var s = Math.Sin(angle / 2);
        return new(axis.X * s, axis.Y * s, axis.Z * s, Math.Cos(angle / 2));
    }

    /// <summary>A joint hanging from slot 0's origin with its tail <paramref name="length"/> straight down.</summary>
    static SpringJointSetup Hanging(double length, double stiffness, double gravity, double drag) => new()
    {
        Slot = 0,
        Translation = DVector3.Zero,
        Rotation = DQuaternion.Identity,
        Scale = new(1, 1, 1),
        Tail = Down * length,
        Stiffness = stiffness,
        GravityPower = gravity,
        Gravity = Down,
        Drag = drag,
        HitRadius = 0.04,
    };

    /// <summary>The slots halfway (or <paramref name="f"/> of the way) from <paramref name="from"/> to <paramref name="to"/>, mixed as the figures mix them.</summary>
    static DAffine[] Mix(IReadOnlyList<DAffine> from, IReadOnlyList<DAffine> to, double f) => [.. from.Zip(to, (a, b) =>
    {
        if (f >= 1 || a == b)
            return b;
        var (ta, ra, sa) = a.Decompose();
        var (tb, rb, sb) = b.Decompose();
        return DAffine.Compose(ta.Lerp(tb, f), ra.Nlerp(rb, f), sa.Lerp(sb, f));
    })];

    /// <summary>
    /// A part keeps (1 − drag)^(1/parts) of the last part's move and pulls for seconds × (1 − that) / (parts × drag)
    /// (seconds / parts² without drag), so a tail's speed falls off as much a second, and under a steady pull tends to the
    /// same speed, as in whole steps; one part keeps 1 − drag and pulls for the step, the whole step's own numbers; a chain
    /// swung by its root and let settle takes the same path in 2, 4 or 8 parts a step as whole (within 15 mm) and comes to
    /// the same rest (within 0.1 mm); a step is taken whole or in 2, 4 or 8 parts.
    /// </summary>
    [Fact]
    public void APartKeepsAndPullsAsMuchASecondAsAWholeStep()
    {
        foreach (var drag in new[] { 0, 0.05, 0.4, 0.45, 0.9, 1 })
        {
            Assert.Equal((1 - drag, Seconds), SpringSolver.PartOf(drag, Seconds, 1));
            foreach (var parts in new[] { 2, 4, 8 })
            {
                var (keep, push) = SpringSolver.PartOf(drag, Seconds, parts);
                Assert.True(Math.Abs(Math.Pow(keep, parts) - (1 - drag)) < 1e-12, $"drag {drag}, {parts} parts: keeps {Math.Pow(keep, parts)} a step, not {1 - drag}");
                if (drag > 0)
                    Assert.True(Math.Abs(push * parts / (1 - keep) - Seconds / drag) < 1e-12 * Seconds / drag,
                        $"drag {drag}, {parts} parts: a steady pull's speed is {push * parts / (1 - keep)} a step, not {Seconds / drag}");
                else
                    Assert.Equal(Seconds / (parts * parts), push);
            }
        }
        var solver = new SpringSolver([Hanging(0.5, 0, 0, 0.45)], []);
        solver.Reset([DAffine.Identity]);
        foreach (var parts in new[] { 0, 3, 16 })
            Assert.Throws<ArgumentOutOfRangeException>(() => solver.Step([DAffine.Identity], Seconds, parts));

        // A two-link chain on the skirt's preset, its root swung 60° in 0.2 s and held for 3 s.
        SpringJointSetup[] chain =
        [
            Hanging(0.25, 1.0, 0.5, 0.45),
            Hanging(0.25, 1.0, 0.5, 0.45) with { Slot = -1, Parent = 0, Translation = Down * 0.25 },
        ];
        DAffine Root(double t) => DAffine.Compose(DVector3.Zero, About(new(0, 0, 1), Math.PI / 3 * Math.Min(1, t / 0.2)), new(1, 1, 1));
        List<DVector3> Run(int parts)
        {
            var run = new SpringSolver(chain, []);
            run.Reset([Root(0)]);
            var tails = new List<DVector3>();
            for (var k = 1; k <= 200; k++)
            {
                for (var p = 1; p <= parts; p++)
                    run.Step([Root((k - 1 + (double)p / parts) * Seconds)], Seconds, parts);
                tails.Add(run.Tail(1));
            }
            return tails;
        }
        var whole = Run(1);
        Assert.True(whole.Max(t => (t - whole[^1]).Length) > 0.05, "the chain hardly swung: the test shows nothing");
        foreach (var parts in new[] { 2, 4, 8 })
        {
            var split = Run(parts);
            var apart = whole.Zip(split, (a, b) => (a - b).Length).Max();
            output.WriteLine($"{parts} parts a step: the tail at most {apart * 1000:F2} mm from the whole steps' path, {(whole[^1] - split[^1]).Length * 1000:F4} mm at rest");
            Assert.True(apart < 0.015, $"in {parts} parts the tail went {apart * 1000:F1} mm from the whole steps' path");
            Assert.True((whole[^1] - split[^1]).Length < 1e-4, $"in {parts} parts the tail came to rest {(whole[^1] - split[^1]).Length * 1000:F3} mm from the whole steps' rest");
        }
    }

    /// <summary>
    /// A figure's every step is two parts: on the springs' test body under the rope's lunge (the rope swung and the leg
    /// kicked into it), each chain's solver copied after 0.4 s and stepped by hand each frame of 1/60 s (one step a frame)
    /// in two parts, the first with the slots halfway from the frame before's, gives every tail the figure's, bit for bit,
    /// for the next second; whole steps don't.
    /// </summary>
    [Fact]
    public void AFiguresEveryStepIsTwoParts()
    {
        Assert.Equal(2, FigureSprings.Parts);
        var rig = new SpringRig(SpringTesting.Body, [], SpringTesting.Presets, t => SpringScenes.MotionAt("rope", t));
        for (var k = 0; k < 24; k++)
            rig.Frame(Seconds);
        var chains = rig.Springs.Chains.Select(c => c.Solver).ToList();
        SpringSolver Copy(SpringSolver s)
        {
            var copy = new SpringSolver(s.Joints, s.Colliders);
            copy.CopyStateFrom(s);
            return copy;
        }
        var (parted, whole) = (chains.Select(Copy).ToList(), chains.Select(Copy).ToList());
        var before = rig.Springs.SlotWorlds.ToArray();
        var wholeApart = 0.0;
        for (var k = 0; k < 60; k++)
        {
            rig.Frame(Seconds);
            var now = rig.Springs.SlotWorlds.ToArray();
            var half = Mix(before, now, 0.5);
            for (var c = 0; c < chains.Count; c++)
            {
                parted[c].Step(half, Seconds, 2);
                parted[c].Step(now, Seconds, 2);
                whole[c].Step(now, Seconds);
                for (var j = 0; j < chains[c].Count; j++)
                {
                    Assert.True(parted[c].Tail(j) == chains[c].Tail(j), $"frame {k}, chain {c}, joint {j}: the figure's tail isn't two parts' {chains[c].Tail(j)} against {parted[c].Tail(j)}");
                    wholeApart = Math.Max(wholeApart, (whole[c].Tail(j) - chains[c].Tail(j)).Length);
                }
            }
            before = now;
        }
        output.WriteLine($"whole steps from the same state: a tail at most {wholeApart * 1000:F2} mm from the figure's");
        Assert.True(wholeApart > 1e-3, "whole steps go where the figure's do: the test shows nothing");
    }

    static readonly IReadOnlyDictionary<string, SpringPreset> SkirtPresets = new Dictionary<string, SpringPreset>
    {
        ["skirt-pleated"] = new() { Stiffness = 1.0, GravityPower = 0.5, Drag = 0.45, HitRadius = 0.04 },
        ["skirt-front"] = new() { Stiffness = 0.4, GravityPower = 0.9, Drag = 0.45, HitRadius = 0.04 },
        ["bust"] = new() { Stiffness = 3.0, GravityPower = 0.1, Drag = 0.2, LimitAngle = 7 },
    };

    /// <summary>The fit woman's legs swaying 3° a second and her left thigh kicked forward 57° in 0.1 s from 1.2 s and held.</summary>
    static SpringPose Kick(double t)
    {
        var sway = 0.05 * Math.Sin(2 * Math.PI * t);
        var f = Math.Clamp((t - 1.2) / 0.1, 0, 1);
        return new(DAffine.Identity, new Dictionary<string, DQuaternion>
        {
            ["thigh.L"] = About(new(1, 0, 0), sway + f * f * (3 - 2 * f)),
            ["thigh.R"] = About(new(1, 0, 0), -sway),
        }, new Dictionary<string, DVector3>());
    }

    static SpringRig Skirted(Func<double, SpringPose> motion) =>
        new(AnimeFiles.Load("mannequins/human-female-average"), [AnimeFiles.Load("parts/skirt/test/human-female-average")], SkirtPresets, motion);

    /// <summary>
    /// A figure carried (moved faster than <see cref="FigureSprings.CarrySpeed"/>, GM3-P40) while its thigh kicks through its
    /// skirt: its springs, on the figure, are as if it hadn't been carried (within 1 µm): the parts' slots between the last
    /// step's and the step's own move with it.
    /// </summary>
    [Fact]
    public void AFigureCarriedWhileItMovesTakesItsPartsAsIfItStayed()
    {
        var jumped = Skirted(t => Kick(t) with { Figure = t >= 1.25 ? At(new(2, 0, 1)) : DAffine.Identity });
        var stayed = Skirted(Kick);
        var apart = 0.0;
        for (var k = 1; k <= 90; k++)
        {
            jumped.Frame(Seconds);
            stayed.Frame(Seconds);
            apart = Math.Max(apart, jumped.TailsOnTheFigure().Zip(stayed.TailsOnTheFigure(), (a, b) => (a - b).Length).Max());
        }
        output.WriteLine($"carried 2.2 m mid-kick: the tails on the figure at most {apart * 1e6:F3} µm from the figure that stayed");
        Assert.True(apart < 1e-6, $"carried mid-kick, a tail is {apart * 1000:F3} mm from where it is on the figure that stayed");
    }

    /// <summary>
    /// A seek replays its last 1.25 s in two parts a step from rest whatever came before (GM3-P5): the fit woman's skirt
    /// sought to the held kick after a second and a half of kicking gives what a figure that never moved gets there, bit
    /// for bit.
    /// </summary>
    [Fact]
    public void ASeekTakesItsPartsFromRest()
    {
        var (played, fresh) = (Skirted(Kick), Skirted(Kick));
        for (var k = 1; k <= 80; k++)
            played.Frame(Seconds);
        played.Seek(1.6);
        fresh.Seek(1.6);
        Assert.True(played.Tails().SequenceEqual(fresh.Tails()), "a seek's springs depend on what came before it");
    }

    /// <summary>
    /// A seek's replay by hand (GM3-P5, GM3-P61, GM3-P65): each chain's solver set at the body's rest pose, the figure where
    /// it is at the seek, then stepped at each 1/60 s of the last 1.25 s in two parts a step, the body mixed from its rest
    /// pose into the clips' by a smoothstep over the first quarter second (15 steps), gives every tail of the springs' test
    /// body sought into the rope's lunge, bit for bit; without the rise, or rising for half a second, the tails end
    /// elsewhere.
    /// </summary>
    [Fact]
    public void ASeekReplaysFromRestRisingIntoThePoseInTwoPartsAStep()
    {
        // The rope's scene, its lunge the hips' (a replay keeps the figure's node where it is at the seek), sought to 1.85 s:
        // the replay from 0.6 s, the lunge and the swing at their full.
        static SpringPose Lunge(double time)
        {
            var pose = SpringScenes.MotionAt("rope", time);
            return pose with { Figure = DAffine.Identity, Moves = new Dictionary<string, DVector3> { ["hips"] = pose.Moves["hips"] + pose.Figure.T } };
        }
        const double seekTo = 1.85;
        var seeking = new SpringRig(SpringTesting.Body, [], SpringTesting.Presets, Lunge);
        seeking.Seek(seekTo);
        // The slots at a time: a figure's that seeks there (its slots are its frame's); at rest: a figure's in its rest pose.
        var probe = new SpringRig(SpringTesting.Body, [], SpringTesting.Presets, Lunge);
        DAffine[] SlotsAt(double time)
        {
            probe.Seek(time);
            return [.. probe.Springs.SlotWorlds];
        }
        var resting = new SpringRig(SpringTesting.Body, [], SpringTesting.Presets, _ => SpringPose.Still);
        resting.Seek(0);
        var rest = resting.Springs.SlotWorlds.ToArray();
        var steps = (int)Math.Round(FigureSprings.ReplaySeconds / Seconds);
        Assert.Equal(75, steps);
        var start = seekTo - FigureSprings.ReplaySeconds;
        var slots = Enumerable.Range(0, steps + 1).Select(k => k == 0 ? rest : k == steps ? SlotsAt(seekTo) : SlotsAt(Math.Max(0, start + k * Seconds))).ToArray();
        DVector3[] ByHand(int rising)
        {
            var chains = seeking.Springs.Chains.Select(c => new SpringSolver(c.Solver.Joints, c.Solver.Colliders)).ToList();
            foreach (var chain in chains)
                chain.Reset(rest);
            var last = rest;
            for (var k = 1; k <= steps; k++)
            {
                var now = slots[k];
                if (k < rising)
                {
                    var f = (double)k / rising;
                    now = Mix(rest, now, f * f * (3 - 2 * f));
                }
                var half = Mix(last, now, 0.5);
                foreach (var chain in chains)
                {
                    chain.Step(half, Seconds, 2);
                    chain.Step(now, Seconds, 2);
                }
                last = now;
            }
            return [.. chains.SelectMany(c => Enumerable.Range(0, c.Count).Select(c.Tail))];
        }
        Assert.True(seeking.Tails().SequenceEqual(ByHand(15)), "the seek's replay isn't the replay by hand");
        var (none, longer) = (SpringRig.Apart(seeking.Tails(), ByHand(0)), SpringRig.Apart(seeking.Tails(), ByHand(30)));
        output.WriteLine($"by hand without the rise: a tail up to {none * 1000:F2} mm from the seek's; rising for half a second: {longer * 1000:F2} mm");
        Assert.True(none > 1e-3 && longer > 1e-3, "the rise makes no difference: the test shows nothing");
    }
}
