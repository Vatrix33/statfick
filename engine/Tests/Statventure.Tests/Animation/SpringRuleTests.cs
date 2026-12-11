using Statventure.Animation;
using Statventure.Render3D;
using Xunit.Abstractions;

namespace Statventure.Tests.Animation;

/// <summary>
/// The springs' rules beyond three-vrm (GM3-P2, GM3-P3, GM3-P5, GM3-P39–GM3-P43; Docs/Animation.md, "Spring bones"): the
/// step's (the length kept, gravity, stiffness, drag, the colliders and the ground) on the solver, and the clock's (the
/// fixed step however frames split the time, the cap, a pause, a jump carried, the blend between steps, the replays,
/// settled chains asking for no redraw, a chain kept by its owner, root and item) on a figure's springs driven as an
/// actor drives them.
/// </summary>
public class SpringRuleTests(ITestOutputHelper output)
{
    static SpringJointSetup[][] Changed(SpringScene scene, Func<SpringJointSetup, SpringJointSetup> change) =>
        [.. scene.Chains.Select(c => c.Select(change).ToArray())];

    /// <summary>Runs chains for <paramref name="steps"/> steps with the slots at the scene's frame 0 throughout (a still figure): the solvers.</summary>
    static List<SpringSolver> Still(SpringScene scene, SpringJointSetup[][] chains, int steps, Action<int, List<SpringSolver>>? each = null)
    {
        var solvers = chains.Select(c => new SpringSolver(c, scene.Colliders)).ToList();
        foreach (var s in solvers)
            s.Reset(scene.Frames[0]);
        for (var k = 1; k <= steps; k++)
        {
            foreach (var s in solvers)
                s.Step(scene.Frames[0], SpringScene.Step);
            each?.Invoke(k, solvers);
        }
        return solvers;
    }

    /// <summary>
    /// GM3-P39: every joint's tail is at its length from the joint after every step, and the joints keep their rest distances
    /// along the chain, under the fastest scripted moves (the rope's lunge, the cape's run): the length taken once, at rest.
    /// </summary>
    [Theory]
    [InlineData("rope")]
    [InlineData("cape")]
    public void EveryStepKeepsTheLengths(string name)
    {
        var scene = SpringScenes.Named(name);
        var solvers = scene.Chains.Select(c => new SpringSolver(c, scene.Colliders)).ToList();
        foreach (var s in solvers)
            s.Reset(scene.Frames[0]);
        var rest = solvers.Select(s => Enumerable.Range(0, s.Count).Select(s.Length).ToArray()).ToList();
        var worst = 0.0;
        for (var f = 1; f < scene.Frames.Count; f++)
            for (var c = 0; c < solvers.Count; c++)
            {
                var s = solvers[c];
                s.Step(scene.Frames[f], SpringScene.Step);
                for (var j = 0; j < s.Count; j++)
                {
                    Assert.Equal(rest[c][j], s.Length(j));
                    worst = Math.Max(worst, Math.Abs((s.Tail(j) - s.Position(j)).Length - rest[c][j]));
                    if (j + 1 < s.Count)
                        worst = Math.Max(worst, Math.Abs((s.Position(j + 1) - s.Position(j)).Length - rest[c][j]));
                }
            }
        output.WriteLine($"{name}: the largest change of a length {worst:E2} m");
        Assert.True(worst < 1e-12, $"{name}: a length changed by {worst:E3} m");
    }

    /// <summary>Gravity alone (no stiffness) hangs a chain straight down: the pendulum, let go level, after ten seconds of drag.</summary>
    [Fact]
    public void GravityAloneHangsAChainStraightDown()
    {
        var scene = SpringScenes.Named("pendulum");
        var solvers = Still(scene, Changed(scene, j => j with { Stiffness = 0, Drag = 0.2 }), 600);
        var s = solvers.Single();
        for (var j = 0; j < s.Count; j++)
        {
            var hang = s.Tail(j) - s.Position(j);
            Assert.True(Math.Abs(hang.X) < 1e-6 && Math.Abs(hang.Z) < 1e-6 && hang.Y < 0, $"joint {j} hangs {hang}");
        }
    }

    /// <summary>Stiffness without gravity keeps a still chain at rest (every tail where its rest puts it) and brings a moved one back.</summary>
    [Fact]
    public void StiffnessAloneKeepsAChainInItsShape()
    {
        var scene = SpringScenes.Named("pendulum");
        var chains = Changed(scene, j => j with { Stiffness = 1, GravityPower = 0 });
        var resting = Still(scene, chains, 1).Single();
        var rest = Enumerable.Range(0, resting.Count).Select(j => resting.Tail(j)).ToArray();
        var still = Still(scene, chains, 180).Single();
        Assert.True(SpringRig.Apart(rest, Enumerable.Range(0, still.Count).Select(still.Tail).ToArray()) < 1e-12);
        // The cape's run with gravity off: ten seconds after the figure stops, the tails are where a cape put on there settles.
        var cape = SpringScenes.Named("cape");
        var solvers = Changed(cape, j => j with { GravityPower = 0 }).Select(c => new SpringSolver(c, cape.Colliders)).ToList();
        foreach (var s in solvers)
            s.Reset(cape.Frames[0]);
        foreach (var frame in cape.Frames.Skip(1))
            foreach (var s in solvers)
                s.Step(frame, SpringScene.Step);
        var last = cape.Frames[^1];
        var settled = solvers.Select(c => new SpringSolver(c.Joints, cape.Colliders)).ToList();
        foreach (var s in settled)
            s.Reset(last);
        for (var k = 0; k < 600; k++)
            foreach (var s in solvers.Concat(settled))
                s.Step(last, SpringScene.Step);
        var apart = SpringRig.Apart([.. solvers.SelectMany(s => Enumerable.Range(0, s.Count).Select(s.Tail))], [.. settled.SelectMany(s => Enumerable.Range(0, s.Count).Select(s.Tail))]);
        Assert.True(apart < 1e-4, $"the cape is {apart} m from its shape ten seconds after the run");
    }

    /// <summary>
    /// A chain at rest pressed onto the ground lies on it (GM3-P48): the tail's end pose (the hips leaned back and dropped,
    /// the tail pressed onto the ground) held for ten seconds leaves its lowest tail on the ground's surface, its hit radius
    /// above it (to 1e-9 m). Without the last pass three-vrm's one push (then the length kept again) leaves it inside its
    /// hit radius, about 1 cm in (Docs/Animation.md, "Spring bones", measured there).
    /// </summary>
    [Fact]
    public void AChainAtRestLiesOnTheGround()
    {
        var scene = SpringScenes.Named("tail");
        double Lowest(bool lastPass)
        {
            var solvers = scene.Chains.Select(c => new SpringSolver(c, scene.Colliders) { LastPass = lastPass }).ToList();
            foreach (var s in solvers)
                s.Reset(scene.Frames[0]);
            foreach (var frame in scene.Frames.Skip(1).Concat(Enumerable.Repeat(scene.Frames[^1], 600)))
                foreach (var s in solvers)
                    s.Step(frame, SpringScene.Step);
            var ground = scene.Colliders.Single(c => c.Shape == SpringShape.Plane);
            return solvers.SelectMany(s => Enumerable.Range(0, s.Count).Select(j => SpringSolver.Distance(ground, scene.Frames[^1], s.Tail(j), s.Joints[j].HitRadius))).Min();
        }
        var (on, off) = (Lowest(true), Lowest(false));
        output.WriteLine($"the tail's lowest point at rest is {on:E3} m outside its hit radius of the ground with the last pass, {off:E3} m without");
        Assert.InRange(on, -1e-9, 1e-9);
        Assert.True(off < -5e-3, $"without the pass the tail lies {off} m from the ground's surface");
    }

    /// <summary>Drag loses energy: let go level, a pendulum with drag travels less in its second and third seconds than one without.</summary>
    [Fact]
    public void DragLosesEnergy()
    {
        var scene = SpringScenes.Named("pendulum");
        double Travel(double drag)
        {
            var travel = 0.0;
            var last = default(DVector3);
            Still(scene, Changed(scene, j => j with { Stiffness = 0, Drag = drag }), 180, (k, solvers) =>
            {
                var end = solvers[0].Tail(solvers[0].Count - 1);
                if (k > 60)
                    travel += (end - last).Length;
                last = end;
            });
            return travel;
        }
        var (free, dragged) = (Travel(0), Travel(0.1));
        output.WriteLine($"the pendulum's end travels {free:F3} m in its second and third seconds without drag, {dragged:F3} m with 0.1");
        Assert.True(dragged < 0.8 * free, $"with drag the pendulum's end still travels {dragged} m (without, {free} m)");
    }

    /// <summary>The rope's scene's motion: the lunge, the leg into the rope, the hips dropping.</summary>
    static SpringPose Lunge(double time) => SpringScenes.MotionAt("rope", time);

    static SpringRig Rig(Func<double, SpringPose> motion, IReadOnlyList<ModelData>? worn = null) =>
        new(SpringTesting.Body, worn ?? [], SpringTesting.Presets, motion);

    /// <summary>
    /// GM3-P3: a still figure's chains reach the same states however frames split the time (1/30, 1/60, 1/144 s and an
    /// uneven run), exactly: a fixed step of 1/60 s, the time carried between frames.
    /// </summary>
    [Fact]
    public void FramesSplittingTheTimeGiveTheSameStates()
    {
        DVector3[] Run(Func<int, double> frame)
        {
            var rig = Rig(_ => SpringPose.Still);
            rig.Frame(0);
            var time = 0.0;
            for (var k = 0; time < 2 - 1e-9; k++)
            {
                var seconds = Math.Min(frame(k), 2 - time);
                rig.Frame(seconds);
                time += seconds;
            }
            return rig.Tails();
        }
        var sixty = Run(_ => 1.0 / 60);
        Assert.True(SpringRig.Apart(sixty, Rig(_ => SpringPose.Still).Tails()) > 0.01, "the chains don't move from rest in two seconds");
        foreach (var (label, frame) in new (string, Func<int, double>)[] { ("1/30", _ => 1.0 / 30), ("1/144", _ => 1.0 / 144), ("uneven", k => k % 3 == 0 ? 0.031 : k % 3 == 1 ? 0.0047 : 0.0123) })
            Assert.True(SpringRig.Apart(sixty, Run(frame)) == 0, $"frames of {label} s give other states");
    }

    /// <summary>
    /// GM3-P41, GM3-P42: on a moving figure (the rope's lunge and the leg into it, the first 1.5 s: before the hips drop it
    /// onto the ground) frames of 1/144 s and of 1/30 s draw the same path, within <see cref="FrameRateTolerance"/> (the body
    /// between frames taken as moving evenly; measured 2.2°, at the lunge's start, where it speeds up most). A chain thrown
    /// onto the ground can come to lie otherwise (a collision is all or nothing): Docs/Animation.md, "Spring bones".
    /// </summary>
    [Fact]
    public void FramesOf144And30HzDrawTheSamePath()
    {
        List<System.Numerics.Quaternion[]> Run(int hertz)
        {
            var rig = Rig(Lunge);
            rig.Frame(0);
            var drawn = new List<System.Numerics.Quaternion[]>();
            for (var k = 1; k * 2 <= 3 * hertz; k++)
            {
                rig.Frame(1.0 / hertz);
                if (k % (hertz / 6) == 0)
                    drawn.Add(rig.Drawn());
            }
            return drawn;
        }
        var (fast, slow) = (Run(144), Run(30));
        var worst = fast.Zip(slow).Max(p => SpringRig.Angle(p.First, p.Second));
        output.WriteLine($"144 Hz against 30 Hz: the largest angle between drawn turns {worst * 180 / Math.PI:F3}°");
        Assert.True(worst < FrameRateTolerance, $"at 144 Hz and 30 Hz the drawn turns differ by {worst * 180 / Math.PI}°");
    }

    /// <summary>How far apart (radians) the turns drawn at 144 Hz and at 30 Hz may be on the rope's lunge: 3°.</summary>
    public const double FrameRateTolerance = 3 * Math.PI / 180;

    /// <summary>
    /// GM3-P41: above 60 Hz the drawn turns move every frame (blended between the last two steps by the time left over),
    /// at most a step behind. (The blend is drawn only, never the state: <see cref="FramesSplittingTheTimeGiveTheSameStates"/>.)
    /// </summary>
    [Fact]
    public void Above60HzTheDrawnTurnsMoveEveryFrame()
    {
        var rig = Rig(Lunge);
        rig.Frame(0);
        var drawn = new List<System.Numerics.Quaternion[]>();
        for (var k = 1; k <= 144; k++)
        {
            rig.Frame(1.0 / 144);
            drawn.Add(rig.Drawn());
        }
        // From the lunge's start (0.3 s) to its swing's end the rope moves: no frame draws it where the frame before did.
        var held = Enumerable.Range(60, 60).Count(k => SpringRig.Angle(drawn[k], drawn[k - 1]) == 0);
        Assert.Equal(0, held);
    }

    /// <summary>GM3-P3: a frame longer than six steps takes six (the rest of its time dropped), the body at the frame's end.</summary>
    [Fact]
    public void ALongGapTakesSixSteps()
    {
        var gap = Rig(_ => SpringPose.Still);
        gap.Frame(0);
        gap.Frame(1);
        var six = Rig(_ => SpringPose.Still);
        six.Frame(0);
        six.Frame(6.0 / 60);
        Assert.True(SpringRig.Apart(gap.Tails(), six.Tails()) == 0, "a second's gap didn't take six steps");
        // Its leftover dropped: a frame of 1/60 s after it is one step, as after six.
        gap.Frame(1.0 / 60);
        six.Frame(1.0 / 60);
        Assert.True(SpringRig.Apart(gap.Tails(), six.Tails()) == 0);
    }

    /// <summary>A paused view (frames of no time) changes nothing: no step, the same drawn turns, no redraw asked.</summary>
    [Fact]
    public void FramesOfNoTimeChangeNothing()
    {
        var rig = Rig(Lunge);
        rig.Frame(0);
        for (var k = 0; k < 40; k++)
            rig.Frame(1.0 / 60);
        var (tails, drawn) = (rig.Tails(), rig.Drawn());
        for (var k = 0; k < 10; k++)
            Assert.False(rig.Frame(0, clock: 0));
        Assert.True(SpringRig.Apart(tails, rig.Tails()) == 0);
        Assert.Equal(drawn, rig.Drawn());
    }

    /// <summary>A figure's chains ask for a redraw every frame while they move, then, settled after it stops, none (every tail moving under a micrometre a step).</summary>
    [Fact]
    public void SettledChainsAskForNoRedraw()
    {
        // The lunge and the leg's swing, then still from 1.5 s.
        var rig = Rig(t => Lunge(Math.Min(t, 1.5)));
        Assert.True(rig.Frame(0));
        for (var k = 1; k <= 90; k++)
            Assert.True(rig.Frame(1.0 / 60) || k <= 18, $"frame {k} of the lunge asked for no redraw");
        // Settled: a second of frames asking for no redraw (a swing's turning point can pass under the bound for a frame or two).
        var (frames, quiet) = (0, 0);
        for (; quiet < 60 && frames < 6000; frames++)
            quiet = rig.Frame(1.0 / 60) ? 0 : quiet + 1;
        output.WriteLine($"the test figure's chains settle {frames - 60} frames after it stops");
        Assert.InRange(frames, 70, 5999);
    }

    /// <summary>
    /// GM3-P40: a move of the figure's node faster than 15 m/s carries its chains (their shape on the figure as it was);
    /// one just under swings them. At 30 Hz the frame's two steps take the body between the frame before, carried too,
    /// and this one (GM3-P42): a still body, not one halfway across the jump.
    /// </summary>
    [Theory]
    [InlineData(60)]
    [InlineData(30)]
    public void AJumpOfTheFigureCarriesItsChains(int hertz)
    {
        var place = DVector3.Zero;
        var rig = Rig(_ => SpringPose.Still with { Figure = DAffine.Compose(place, DQuaternion.Identity, new(1, 1, 1)) });
        rig.Frame(0);
        for (var k = 0; k < 10 * hertz; k++)
            rig.Frame(1.0 / hertz);
        var before = rig.TailsOnTheFigure();
        place = new(3, 0, 0);
        rig.Frame(1.0 / hertz);
        var carried = SpringRig.Apart(before, rig.TailsOnTheFigure());
        Assert.True(carried < 1e-6, $"a 3 m jump moved the chains on the figure by {carried} m");
        for (var k = 0; k < 10 * hertz; k++)
            rig.Frame(1.0 / hertz);
        before = rig.TailsOnTheFigure();
        place = new(3 + 0.95 * FigureSprings.CarrySpeed / hertz, 0, 0);
        rig.Frame(1.0 / hertz);
        var swung = SpringRig.Apart(before, rig.TailsOnTheFigure());
        output.WriteLine($"{hertz} Hz: carried {carried:E2} m on the figure; a move just under the speed: {swung:F4} m");
        Assert.True(swung > 0.01, $"a move just under the speed moved the chains on the figure only {swung} m");
    }

    /// <summary>
    /// The ground (a chain's group "ground") is the plane where the figure stands, its node's (Actor.Placement raises the
    /// model by its Ground above it), not its model's origin: the test body's model sunk 5 cm under its node (as a body
    /// whose lowest point is 5 cm over its origin), the tail laid on the ground at the end of its scene's motion and held
    /// ten seconds lies with its hit radius on the node's plane (to 1e-9 m, the last pass on).
    /// </summary>
    [Fact]
    public void TheGroundIsWhereTheFigureStands()
    {
        var rig = new SpringRig(SpringTesting.Body, [], SpringTesting.Presets, t => SpringScenes.MotionAt("tail", t), ground: 0.05f);
        rig.Frame(0);
        for (var k = 0; k < 750; k++)
            rig.Frame(1.0 / 60);
        var figure = SpringScenes.MotionAt("tail", rig.Time).Figure;
        var up = figure.Linear(new(0, 1, 0)).Normalized();
        var (_, _, _, tail) = rig.Springs.Chains.Single(c => c.Owner.Nodes[c.Root].Name == "tail.0");
        var lowest = Enumerable.Range(0, tail.Count).Min(j => (tail.Tail(j) - figure.T).Dot(up) - tail.Joints[j].HitRadius);
        output.WriteLine($"the tail's lowest point is {lowest:E3} m over the figure's ground, its hit radius counted");
        Assert.InRange(lowest, -1e-9, 1e-9);
    }

    /// <summary>GM3-P40: a turn of the figure faster than two turns a second carries its chains; one just under swings them.</summary>
    [Fact]
    public void AFastTurnOfTheFigureCarriesItsChains()
    {
        var turn = DQuaternion.Identity;
        var rig = Rig(_ => SpringPose.Still with { Figure = DAffine.Compose(DVector3.Zero, turn, new(1, 1, 1)) });
        rig.Frame(0);
        for (var k = 0; k < 600; k++)
            rig.Frame(1.0 / 60);
        var before = rig.TailsOnTheFigure();
        turn = new DQuaternion(0, 1, 0, 0);
        rig.Frame(1.0 / 60);
        Assert.True(SpringRig.Apart(before, rig.TailsOnTheFigure()) < 1e-6, "a half turn in a frame swung the chains");
        for (var k = 0; k < 600; k++)
            rig.Frame(1.0 / 60);
        before = rig.TailsOnTheFigure();
        // Just under two turns a second: 0.95 · 12° in the frame.
        var half = 0.95 * FigureSprings.CarryTurns * Math.PI / 60;
        turn = (turn * new DQuaternion(0, Math.Sin(half), 0, Math.Cos(half))).Normalized();
        rig.Frame(1.0 / 60);
        Assert.True(SpringRig.Apart(before, rig.TailsOnTheFigure()) > 0.005, "a turn just under the speed didn't swing the chains");
    }

    /// <summary>
    /// GM3-P5 and GM3-P61: after a seek the chains replay the last <see cref="FigureSprings.ReplaySeconds"/> (1.25 s), the body
    /// rising from its rest pose into the clips' over the replay's first quarter second (<see cref="FigureSprings.RiseSeconds"/>):
    /// a figure that seeks to a time is where continuous playback left one whose clips held the rest pose until the rise
    /// was over (its chains at rest: gravity off), and seeking there again gives the same bytes; when the clips are away
    /// from their rest pose during the rise, the replay rises into their pose instead, and the two differ.
    /// </summary>
    [Fact]
    public void ASeekReplaysTheTimeBeforeIt()
    {
        var presets = SpringTesting.Presets.ToDictionary(p => p.Key, p => p.Value with { GravityPower = 0 });
        // The rope's motion some time later (the rope still in the rest pose until 0.3 s), the lunge the hips' (the clips'),
        // not the figure's node's: a replay knows the clips' past, not where the game had the node.
        static Func<double, SpringPose> Late(double later) => time =>
        {
            var pose = SpringScenes.MotionAt("rope", time - later);
            return pose with { Figure = DAffine.Identity, Moves = new Dictionary<string, DVector3> { ["hips"] = pose.Moves["hips"] + pose.Figure.T } };
        };
        SpringRig Playing(double later)
        {
            var playing = new SpringRig(SpringTesting.Body, [], presets, Late(later));
            playing.Frame(0);
            for (var k = 0; k < 150; k++)
                playing.Frame(1.0 / 60);
            return playing;
        }
        SpringRig Seeking(double later)
        {
            var seeking = new SpringRig(SpringTesting.Body, [], presets, Late(later));
            seeking.Seek(150.0 / 60);
            return seeking;
        }
        // The seek to 2.5 s replays from 2.5 s less the replay (1.25 s), rising for a quarter second. 1.8 s later: the rope
        // still until 2.1 s, past the rise.
        const double seekTo = 150.0 / 60, still = 0.3;
        var replayFrom = seekTo - FigureSprings.ReplaySeconds;
        Assert.True(still + 1.8 > replayFrom + FigureSprings.RiseSeconds, "the rope moves inside the rise");
        var seeking = Seeking(1.8);
        var apart = SpringRig.Apart(Playing(1.8).Tails(), seeking.Tails());
        output.WriteLine($"continuous playback against the seek's replay: {apart:E2} m apart");
        Assert.True(apart < 1e-9, $"the seek's replay is {apart} m from continuous playback");
        // The chains moved in the replayed time (a replay of a still time would hold nothing).
        Assert.True(SpringRig.Apart(seeking.Tails(), new SpringRig(SpringTesting.Body, [], presets, Late(1.8)).Tails()) > 0.01);
        var tails = seeking.Tails();
        seeking.Frame(0.4);
        seeking.Seek(150.0 / 60);
        Assert.True(SpringRig.Apart(tails, seeking.Tails()) == 0, "seeking to the same time again gave other states");
        // The replay starting with the rope's lunge and swing at their full (0.6 s into its scene), so the rise blends the
        // rest pose into them where playback had them all along.
        var rising = SpringRig.Apart(Playing(replayFrom - 0.6).Tails(), Seeking(replayFrom - 0.6).Tails());
        output.WriteLine($"with the lunge at its full in the rise: {rising:F4} m apart");
        Assert.True(rising > 0.01, "the seek's replay didn't rise from the rest pose");
    }

    /// <summary>
    /// GM3-P61: nothing of the rise is seen: it is over inside the replay, before the frame that shows the replay's end. A
    /// figure that seeks to a time in a pose far from its rest (the hips bent 60° forward, the head turned 45°, held:
    /// its chains and the cape it wears swing far from where they were made) moves its chains less than a millimetre a
    /// frame in the half second after the seek and less than two in all: no more than what is left of their settling.
    /// </summary>
    [Fact]
    public void TheRiseIsOverBeforeTheFrameThatShowsTheReplay()
    {
        var pose = SpringScenes.MotionAt("tail", 3) with
        {
            Turns = new Dictionary<string, DQuaternion> { ["hips"] = SpringScenes.Turn(new(1, 0, 0), 0.57735), ["head"] = SpringScenes.Turn(new(0, 1, 0), 0.414) },
            Moves = new Dictionary<string, DVector3>(),
        };
        var seeking = Rig(_ => pose, [SpringTesting.Cape]);
        seeking.Frame(0);
        seeking.Seek(10);
        var start = seeking.Tails();
        var last = start;
        var worst = 0.0;
        for (var k = 0; k < 30; k++)
        {
            seeking.Frame(1.0 / 60);
            worst = Math.Max(worst, SpringRig.Apart(last, seeking.Tails()));
            last = seeking.Tails();
        }
        var moved = SpringRig.Apart(start, last);
        output.WriteLine($"after the seek's replay: at most {worst * 1000:F3} mm a frame, {moved * 1000:F3} mm in the half second");
        Assert.True(worst < 1e-3, $"after the seek's replay a chain moves {worst} m in a frame");
        Assert.True(moved < 2e-3, $"after the seek's replay a chain moves {moved} m in half a second");
        // The rise was a long way: the chains of a figure only now met in that pose hang far from their rest.
        Assert.True(SpringRig.Apart(seeking.Tails(), Rig(_ => pose, [SpringTesting.Cape]).Tails()) > 0.1);
    }

    /// <summary>
    /// GM3-P61: a replay asks the clips for no time before 0 (a time under 0 is taken as 0: the pose the clips start in), the
    /// first meeting at the clock's 0 and at 0.4 s, and a seek to 0.7 s.
    /// </summary>
    [Fact]
    public void AReplayAsksForNoTimeBefore0()
    {
        var asked = new List<double>();
        SpringPose Motion(double time)
        {
            asked.Add(time);
            return Lunge(time);
        }
        var rig = new SpringRig(SpringTesting.Body, [], SpringTesting.Presets, Motion);
        rig.Frame(0);
        Assert.True(asked.Count >= 60, $"the first meeting asked {asked.Count} poses");
        var late = new SpringRig(SpringTesting.Body, [], SpringTesting.Presets, Motion);
        late.Frame(0.4);
        rig.Seek(0.7);
        Assert.True(asked.Count >= 180, $"the replays asked {asked.Count} poses");
        Assert.Equal(0, asked.Min());
    }

    /// <summary>
    /// GM3-P43: a chain met for the first time (a cape put on) replays its last 1.25 s, as a seek replays it (the same
    /// bytes as a figure that wore the cape and seeked to that time); the chains the figure had keep their state (the same
    /// bytes as a figure that didn't change).
    /// </summary>
    [Fact]
    public void ANewChainReplaysAndTheOthersKeepTheirState()
    {
        var changing = Rig(Lunge);
        var same = Rig(Lunge);
        changing.Frame(0);
        same.Frame(0);
        for (var k = 0; k < 50; k++)
        {
            changing.Frame(1.0 / 60);
            same.Frame(1.0 / 60);
        }
        changing.Wear([SpringTesting.Cape]);
        changing.Frame(1.0 / 60);
        same.Frame(1.0 / 60);
        DVector3[] Tails(SpringRig rig, ModelData owner) =>
            [.. rig.Springs.Chains.Where(c => c.Owner == owner).SelectMany(c => Enumerable.Range(0, c.Solver.Count).Select(c.Solver.Tail))];
        Assert.True(SpringRig.Apart(Tails(changing, SpringTesting.Body), same.Tails()) == 0, "putting on the cape changed the body's chains");
        var cape = Tails(changing, SpringTesting.Cape);
        Assert.Equal(12, cape.Length);
        var seeking = Rig(Lunge, [SpringTesting.Cape]);
        seeking.Seek(51.0 / 60);
        Assert.True(SpringRig.Apart(cape, Tails(seeking, SpringTesting.Cape)) == 0, "the cape put on isn't the cape a seek replays");
        // The replay holds the second's motion: a figure held still in the pose for that second hangs the cape otherwise.
        var held = Rig(_ => Lunge(51.0 / 60), [SpringTesting.Cape]);
        held.Seek(51.0 / 60);
        var apart = SpringRig.Apart(cape, Tails(held, SpringTesting.Cape));
        output.WriteLine($"the cape put on, against one held still for its second: {apart:F4} m apart");
        Assert.True(apart > 0.01, "the cape put on hangs as if the figure had been still");
    }

    /// <summary>
    /// GM3 step 5, an item's own chains: a chain is the one the figure had when its owner, its root and its item's place
    /// among the held items are the same. A figure holding the flail in its right hand that takes a second flail on its
    /// back (the same model: the same chain) has the new one's chain replay its last 1.25 s (the same bytes as a figure that
    /// held both and seeked to that time), the first's keep its state (the same bytes as a figure that didn't change).
    /// </summary>
    [Fact]
    public void ASecondItemOfTheSameModelBringsItsOwnChain()
    {
        var skeleton = new Skeleton(SpringTesting.Body);
        HeldItem Flail(string socket) => new(SpringTesting.Flail, new Socket(skeleton, socket));
        SpringRig Holding(params HeldItem[] held) => new(SpringTesting.Body, [], SpringTesting.Presets, Lunge, held: held);
        var changing = Holding(Flail("socket.hand.R"));
        var same = Holding(Flail("socket.hand.R"));
        changing.Frame(0);
        same.Frame(0);
        for (var k = 0; k < 50; k++)
        {
            changing.Frame(1.0 / 60);
            same.Frame(1.0 / 60);
        }
        changing.Wear([], [Flail("socket.hand.R"), Flail("socket.back")]);
        changing.Frame(1.0 / 60);
        same.Frame(1.0 / 60);
        DVector3[] Tails(SpringRig rig, int item) =>
            [.. rig.Springs.Chains.Where(c => c.Owner == SpringTesting.Flail && rig.Springs.SlotItems[c.Solver.Joints[0].Slot] == item).SelectMany(c => Enumerable.Range(0, c.Solver.Count).Select(c.Solver.Tail))];
        var hand = Tails(changing, 0);
        Assert.Equal(4, hand.Length);
        Assert.True(SpringRig.Apart(hand, Tails(same, 0)) == 0, "taking the second flail changed the first's chain");
        var seeking = Holding(Flail("socket.hand.R"), Flail("socket.back"));
        seeking.Seek(51.0 / 60);
        var back = Tails(changing, 1);
        Assert.Equal(4, back.Length);
        Assert.True(SpringRig.Apart(back, Tails(seeking, 1)) == 0, "the flail taken on the back isn't the one a seek replays");
    }
}
