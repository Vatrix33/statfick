using System.Numerics;
using Statventure.Animation;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Forge;
using Statventure.Game.Figures;
using Statventure.Records;
using Statventure.Render3D;
using Statventure.Scene;

namespace Statventure.Game.Tests;

/// <summary>
/// A fighter's figure in battle (GM5 step B1; <see cref="BattleFigure"/>): what it is told it plays, telling each marker of
/// the clip at its frame and the end when it comes; what it stands in comes back after it; <c>evade</c>'s leap carries it
/// 0.85 m back between <c>leap</c> and <c>land</c>, exactly, whatever the frames, and it comes forward again. And how each
/// weapon is held and struck with (<see cref="WeaponMoves"/>; Docs/Game/Hero.md's clip table). The clips (<see cref="NewerClips"/>) and the
/// machine are the game's own files, played on the man's body without a picture. The machine's own rules: the engine's
/// BattleMachineTests.
/// </summary>
public class BattleFigureTests
{
    static string Family => Path.Combine(RaceOracle.Engine, "Assets", "Models", "humanoid");

    static readonly Lazy<(ModelData Body, AnimationClip[] Clips, StateMachineDefinition Machine)> Data = new(() => (
        ModelData.Load(Path.Combine(Family, "bodies", "human-male-average.glb")), AnimationClip.AllOf(NewerClips.Library, path => ModelData.Load(Path.Combine(Family, "..", path["models/".Length..] + ".glb"))),
        RecordSerializer.FromJson<StateMachineDefinition>(File.ReadAllText(Path.Combine(Family, "machines", "battle.json")))));

    static readonly WeaponMoves Sword = new(WeaponHold.OneHanded, "swing"), Staff = new(WeaponHold.Staff, "strike");

    static AnimationClip Clip(string name) => Data.Value.Clips.Single(c => c.Name == name);

    const double Frame = 1 / 60.0;

    /// <summary>A figure on a node of its own, its frames counted from when it stood ready, and what it says with the frame it says it at.</summary>
    sealed class Stand
    {
        readonly double _start;

        /// <param name="plays">Another clip for a state.</param>
        public Stand(WeaponMoves? weapon = null, (string State, string Clip)? plays = null)
        {
            var (body, clips, machine) = Data.Value;
            if (plays is { } other)
                machine = machine with { Layers = [.. machine.Layers.Select(layer => layer with { States = [.. layer.States.Select(state => state.Name == other.State ? state with { Clip = other.Clip } : state)] })] };
            Node = new SceneNode("place").Add("figure");
            Figure = new BattleFigure(BattleFigure.AnimatorOf(new AnimationStack(new Skeleton(body)), machine, clips), Node, weapon ?? Sword);
            _start = Figure.Animator.Time;
        }

        public SceneNode Node { get; }
        public BattleFigure Figure { get; }
        public StateMachine Machine => Figure.Animator.Machine!;
        public List<string> Said { get; } = [];

        /// <summary>The frame of the clock.</summary>
        public double Now => (Figure.Animator.Time - _start) * 60;

        public void Say(string marker) => Said.Add($"{marker}@{Math.Round(Now)}");

        public void Play(double frames)
        {
            for (; frames >= 1; frames--)
                Step(1);
            if (frames > 0)
                Step(frames);
        }

        /// <summary>One frame of the screen, <paramref name="frames"/> of the clips' long.</summary>
        public void Step(double frames)
        {
            Figure.Animator.Advance(frames * Frame);
            Figure.Animator.DispatchEvents();
        }

        /// <summary>Plays on until <paramref name="done"/> is, and says when that was.</summary>
        public int Until(Task done)
        {
            for (var i = 0; i < 300 && !done.IsCompleted; i++)
                Step(1);
            Assert.True(done.IsCompletedSuccessfully, "it never came to an end");
            return (int)Math.Round(Now);
        }
    }

    /// <summary>The clip each move plays, with the sword in the hand.</summary>
    static readonly Dictionary<BattleMove, string> Clips = new()
    {
        [BattleMove.Advance] = "advance", [BattleMove.Return] = "return", [BattleMove.Attack] = "swing", [BattleMove.OffHandAttack] = "swing-off-hand",
        [BattleMove.Cast] = "cast", [BattleMove.Skill] = "skill", [BattleMove.Item] = "item", [BattleMove.Drink] = "drink",
        [BattleMove.Meditate] = "meditate", [BattleMove.Victory] = "victory", [BattleMove.Hurt] = "hurt", [BattleMove.CriticalHurt] = "critical-hurt",
        [BattleMove.Stumble] = "stumble",
    };

    public static TheoryData<BattleMove> Moves => [.. Enum.GetValues<BattleMove>()];

    /// <summary>
    /// Told now, a move begins with the next frame; each marker of its clip is told in its frame, in their order, and the end
    /// with the clip's last. Nothing else is told of: not the markers of another clip, nor any after the end.
    /// </summary>
    [Theory]
    [MemberData(nameof(Moves))]
    public void AMovePlaysItsClipAndTellsItsMarkersAndItsEnd(BattleMove move)
    {
        var stand = new Stand();
        var clip = Clip(Clips[move]);
        Assert.False(stand.Figure.Busy);
        var done = stand.Figure.Play(move, stand.Say);
        Assert.True(stand.Figure.Busy);
        stand.Play(1);
        Assert.Contains(stand.Machine.Definition.Layers, l => stand.Machine.StateOf(l.Name) == clip.Name);
        Assert.Equal(1 + (int)Math.Round(clip.Duration * 60), stand.Until(done));
        Assert.False(stand.Figure.Busy);
        stand.Play(60);
        Assert.Equal(clip.Events.Select(e => $"{e.Name}@{1 + Math.Round(e.Time * 60)}"), stand.Said);
    }

    /// <summary>Its attack is its weapon's; another weapon is taken into its hold; a figure stands in its hold from its first frame.</summary>
    [Fact]
    public void ItStrikesWithTheWeaponItHolds()
    {
        var stand = new Stand(Staff);
        Assert.Equal("hold-staff", stand.Machine.StateOf("stance"));
        Assert.Single(stand.Machine.FadesOf("stance").Entries);
        stand.Figure.Play(BattleMove.Attack);
        stand.Play(1);
        Assert.Equal("strike", stand.Machine.StateOf("action"));
        foreach (var (hold, state) in new[] { (WeaponHold.OneHanded, "none"), (WeaponHold.TwoHanded, "hold-two-handed"), (WeaponHold.Unarmed, "hold-unarmed"),
            (WeaponHold.Bow, "hold-bow"), (WeaponHold.Crossbow, "hold-crossbow"), (WeaponHold.Staff, "hold-staff") })
        {
            stand.Figure.Weapon = new WeaponMoves(hold, "stab");
            stand.Play(1);
            Assert.Equal(state, stand.Machine.StateOf("stance"));
        }
        Assert.Equal(6, Enum.GetValues<WeaponHold>().Length);
        stand.Figure.Play(BattleMove.Attack);
        stand.Play(1);
        Assert.Equal("stab", stand.Machine.StateOf("action"));
    }

    /// <summary>The way back at a frame of the evade's clip: evenly from its frame 6 (<c>leap</c>) to 15 (<c>land</c>).</summary>
    static double Leapt(double frame) => 0.85 * Math.Clamp((frame - 6) / 9, 0, 1);

    /// <summary>Forward again: evenly over the dash's 18 frames to its second step.</summary>
    static double Returned(double frame) => 0.85 * (1 - Math.Clamp(frame / 18, 0, 1));

    /// <summary>
    /// The evade's leap in the game's hands: the node goes straight back (a figure faces +Z), where the clip's time has it at
    /// every frame, whether they come even, uneven, or one so long that the whole leap falls into it; the marker's handler
    /// finds it there. Back it stays until it is told to come forward, and forward it is in its place by the last step.
    /// </summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(0.4)]
    [InlineData(2.7)]
    [InlineData(200.0)]
    public void AnEvadeLeapsBackAndComesForwardAgain(double step)
    {
        Assert.Equal([("leap", 6.0), ("land", 15.0), ("evade", 19.0)], Clip("evade").Events.Select(e => (e.Name, Math.Round(e.Time * 60, 3))));
        Assert.Equal(("step2", 18.0), Clip("advance").Events.Select(e => (e.Name, Math.Round(e.Time * 60, 3))).Last());
        var stand = new Stand();
        var places = new Dictionary<string, float>();
        var done = stand.Figure.Take(Stance.Evade, marker => places[marker] = stand.Node.Translation.Z);
        Assert.Equal(Stance.Evade, stand.Figure.Stance);
        stand.Step(step);
        var began = stand.Now;
        void Follow(Func<double, double> way, double from)
        {
            for (var i = 0; i < 130; i++)
            {
                var back = way(stand.Now - from);
                Assert.Equal(back, stand.Figure.Back, 6);
                Assert.Equal(new Vector3(0, 0, (float)-stand.Figure.Back), stand.Node.Translation);
                stand.Step(step);
            }
        }
        Follow(Leapt, began);
        Assert.True(done.IsCompletedSuccessfully);
        Assert.Equal(["leap", "land", "evade"], places.Keys);
        Assert.InRange(-places["leap"], 0, (float)Leapt(6 + step) + 1e-6f);
        Assert.Equal(-0.85f, places["land"], 5);
        Assert.Equal(("evade-hold", 0.85), (stand.Machine.StateOf("base"), stand.Figure.Back));

        var forward = stand.Figure.Take(Stance.None);
        stand.Step(step);
        Assert.Equal("evade-return", stand.Machine.StateOf("base"));
        Follow(Returned, stand.Now);
        Assert.True(forward.IsCompletedSuccessfully);
        Assert.Equal(("idle", 0.0, Vector3.Zero, Stance.None), (stand.Machine.StateOf("base"), stand.Figure.Back, stand.Node.Translation, stand.Figure.Stance));
    }

    /// <summary>The evade is told of as a move is, and so is the way back; the leap goes the way the stage's node faces, by its size.</summary>
    [Fact]
    public void TheLeapIsInItsPlacesOwnMeasure()
    {
        var stand = new Stand();
        stand.Node.Parent!.SetLocal(new Vector3(3, 0, 1), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2), new Vector3(2));
        Assert.Equal(31, stand.Until(stand.Figure.Take(Stance.Evade, stand.Say)));
        // Turned to face +X, twice the size: 1.7 m toward −X.
        Assert.True(Vector3.Distance(new Vector3(3 - 1.7f, 0, 1), stand.Node.World.Translation) < 1e-5f, stand.Node.World.Translation.ToString());
        Assert.Equal(31 + 29, stand.Until(stand.Figure.Take(Stance.None, stand.Say)));
        Assert.Equal(["leap@7", "land@16", "evade@20", "step@43", "step2@50"], stand.Said);
    }

    /// <summary>
    /// Struck in the air it stops where it was and holds its evade there; struck on its way forward it goes on to its place once
    /// the blow is over, though nobody tells it again.
    /// </summary>
    [Fact]
    public void ALeapBrokenOffStaysWhereItWasAndStillComesHome()
    {
        var stand = new Stand();
        var leap = stand.Figure.Take(Stance.Evade);
        stand.Play(11);
        var hurt = stand.Figure.Play(BattleMove.Hurt);
        Assert.True(leap.IsCompleted);
        stand.Play(1);
        // The blow lands with this frame, the clip's eleventh.
        Assert.Equal(Leapt(11), stand.Figure.Back, 6);
        stand.Until(hurt);
        Assert.Equal(("evade-hold", Stance.Evade), (stand.Machine.StateOf("base"), stand.Figure.Stance));
        Assert.Equal(Leapt(11), stand.Figure.Back, 6);

        stand.Figure.Take(Stance.None);
        stand.Play(10);
        stand.Until(stand.Figure.Play(BattleMove.Hurt));
        Assert.Equal(Leapt(11) * (1 - 10 / 18.0), stand.Figure.Back, 6);
        Assert.Equal("evade-return", stand.Machine.StateOf("base"));
        stand.Play(40);
        Assert.Equal((0.0, "idle"), (stand.Figure.Back, stand.Machine.StateOf("base")));
        // Ended before its feet had left the ground, there is no way back to go.
        stand.Figure.Take(Stance.Evade);
        stand.Play(4);
        Assert.True(stand.Figure.Take(Stance.None).IsCompleted);
        stand.Play(1);
        Assert.Equal("idle", stand.Machine.StateOf("base"));
    }

    /// <summary>What the body can be at, by its state in the machine, and how a figure comes to be at it.</summary>
    static readonly Dictionary<string, Action<Stand>> At = new()
    {
        ["idle"] = stand => stand.Play(5),
        ["guard"] = stand => { stand.Figure.Take(Stance.Guard); stand.Play(5); },
        ["guard-hold"] = stand => stand.Until(stand.Figure.Take(Stance.Guard)),
        ["evade"] = stand => { stand.Figure.Take(Stance.Evade); stand.Play(11); },
        ["evade-hold"] = stand => stand.Until(stand.Figure.Take(Stance.Evade)),
        ["evade-return"] = stand => { stand.Until(stand.Figure.Take(Stance.Evade)); stand.Figure.Take(Stance.None); stand.Play(3); },
        ["advance"] = stand => { stand.Figure.Play(BattleMove.Advance); stand.Play(3); },
        ["return"] = stand => { stand.Figure.Play(BattleMove.Return); stand.Play(3); },
        ["hurt"] = stand => { stand.Figure.Play(BattleMove.Hurt); stand.Play(3); },
        ["critical-hurt"] = stand => { stand.Figure.Play(BattleMove.CriticalHurt); stand.Play(3); },
        ["stumble"] = stand => { stand.Figure.Play(BattleMove.Stumble); stand.Play(3); },
        ["stunned"] = stand => { stand.Figure.Stunned = true; stand.Play(3); },
    };

    static Stand Being(string state)
    {
        var stand = new Stand();
        At[state](stand);
        Assert.Equal(state, stand.Machine.StateOf("base"));
        return stand;
    }

    static TheoryData<string, double> InSteps(IEnumerable<string> states, params double[] steps)
    {
        var data = new TheoryData<string, double>();
        foreach (var state in states)
            foreach (var step in steps)
                data.Add(state, step);
        return data;
    }

    static readonly string[] PlayedOnce = ["advance", "return", "hurt", "critical-hurt", "stumble", "evade-return"];

    public static TheoryData<string, double> ClipsPlayedOnce => InSteps(PlayedOnce, 1, .4, 2.7, 200);

    /// <summary>
    /// Told to evade in the midst of a clip played once (its own way back, a blow), it leaps as soon as that is over: the whole leap from its place, with
    /// its markers and its end, and it comes forward again from there. All of it in one step too.
    /// </summary>
    [Theory]
    [MemberData(nameof(ClipsPlayedOnce))]
    public void AnEvadeToldAmidAnotherClipLeapsAfterIt(string state, double step)
    {
        var stand = Being(state);
        // It has played two frames of that clip.
        var began = stand.Now - 2;
        var over = began + Clip(state == "evade-return" ? "advance" : state).Duration * 60;
        var evade = stand.Figure.Take(Stance.Evade, stand.Say);
        while (stand.Now + step < over - .01)
        {
            stand.Step(step);
            Assert.Equal(state, stand.Machine.StateOf("base"));
            Assert.Equal(state == "evade-return" ? Returned(stand.Now - began) : 0, stand.Figure.Back, 5);
        }
        for (var i = 0; i < 100; i++)
        {
            stand.Step(step);
            Assert.Equal(Leapt(stand.Now - over), stand.Figure.Back, 5);
        }
        Assert.True(evade.IsCompletedSuccessfully);
        Assert.Equal(("evade-hold", BattleFigure.Leap, (float)-BattleFigure.Leap), (stand.Machine.StateOf("base"), stand.Figure.Back, stand.Node.Translation.Z));
        Assert.Equal(["leap", "land", "evade"], stand.Said.Select(said => said[..said.IndexOf('@')]));
        stand.Until(stand.Figure.Take(Stance.None));
        Assert.Equal(("idle", 0.0), (stand.Machine.StateOf("base"), stand.Figure.Back));
    }

    /// <summary>Struck before its feet have left the ground, it hasn't leapt: it does after the blow. (Once it is in the air: <see cref="ALeapBrokenOffStaysWhereItWasAndStillComesHome"/>.)</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void ABlowBeforeTheLeapOnlyPutsItOff(int frames)
    {
        var stand = new Stand();
        stand.Figure.Take(Stance.Evade);
        stand.Play(frames);
        // (The blow lands with the next frame, the clip's frame of that number.)
        stand.Until(stand.Figure.Play(BattleMove.Hurt));
        stand.Play(60);
        Assert.Equal("evade-hold", stand.Machine.StateOf("base"));
        Assert.Equal(frames <= 6 ? BattleFigure.Leap : Leapt(frames), stand.Figure.Back, 6);
    }

    public static TheoryData<string, double> States => InSteps(At.Keys, 1, 200);

    /// <summary>Whatever its body is at, it comes to stand as it is told to: dazed, else running, else in its stance, which of the evade is behind its place and of all else on it.</summary>
    [Theory]
    [MemberData(nameof(States))]
    public void WhateverItIsAtItComesToWhatItIsTold(string state, double step)
    {
        foreach (var (stunned, flees) in new[] { (false, false), (false, true), (true, false), (true, true) })
            foreach (var stance in Enum.GetValues<Stance>())
            {
                var stand = Being(state);
                (stand.Figure.Stunned, stand.Figure.Fleeing) = (stunned, flees);
                var taken = stand.Figure.Take(stance);
                for (var i = 0; i < 100; i++)
                    stand.Step(step);
                var expected = stunned ? "stunned" : flees ? "flee" : stance switch { Stance.Guard => "guard-hold", Stance.Evade => "evade-hold", _ => "idle" };
                Assert.Equal((stunned, flees, stance, expected), (stunned, flees, stance, stand.Machine.StateOf("base")));
                Assert.True(taken.IsCompleted && !stand.Figure.Busy);
                if (!stunned && !flees)
                    Assert.Equal((stance, stance == Stance.Evade ? BattleFigure.Leap : 0), (stance, Math.Round(stand.Figure.Back, 6)));
            }
    }

    /// <summary>
    /// Whoever flees runs at once, from where its leap took it too: not in the guard or the evade it stood in, and an action whose beat was over before
    /// its clip is (a drink) is not played on.
    /// </summary>
    [Fact]
    public void WhoeverFleesRunsAtOnce()
    {
        foreach (var state in new[] { "idle", "guard", "guard-hold", "evade", "evade-hold" })
        {
            var stand = Being(state);
            var back = stand.Figure.Back;
            Assert.Equal(state is "evade" or "evade-hold", back > 0);
            stand.Figure.Fleeing = true;
            for (var i = 0; i < 90; i++)
            {
                stand.Play(1);
                Assert.Equal((state, "flee"), (state, stand.Machine.StateOf("base")));
                Assert.InRange(stand.Figure.Back, back, back + (state == "evade" ? .1 : 0));
            }
        }
        foreach (var move in new[] { BattleMove.Drink, BattleMove.Item, BattleMove.Meditate, BattleMove.Skill, BattleMove.Cast, BattleMove.Attack })
        {
            var stand = new Stand();
            var done = stand.Figure.Play(move);
            stand.Play(10);
            stand.Figure.Fleeing = true;
            stand.Play(1);
            Assert.Equal((move, "flee", "none", true), (move, stand.Machine.StateOf("base"), stand.Machine.StateOf("action"), done.IsCompleted));
            stand.Play(12);
            Assert.Single(stand.Machine.FadesOf("action").Entries);
        }
        // Told that nobody flees (any more), it goes on.
        var strikes = new Stand();
        strikes.Figure.Play(BattleMove.Attack);
        strikes.Play(10);
        strikes.Figure.Fleeing = false;
        strikes.Play(1);
        Assert.Equal(("idle", "swing"), (strikes.Machine.StateOf("base"), strikes.Machine.StateOf("action")));
    }

    /// <summary>
    /// Dazed in its evade it stays where it has leapt to, and takes the evade up again there. A way forward that begins
    /// within a frame, as the blow before it ends, is that far on in it.
    /// </summary>
    [Fact]
    public void WhereItStandsOutlastsWhatComesOverIt()
    {
        var stand = new Stand();
        stand.Until(stand.Figure.Take(Stance.Evade));
        stand.Figure.Stunned = true;
        stand.Play(30);
        Assert.Equal(("stunned", 0.85), (stand.Machine.StateOf("base"), stand.Figure.Back));
        stand.Figure.Stunned = false;
        for (var i = 0; i < 45; i++)
        {
            stand.Play(1);
            Assert.Equal(0.85, stand.Figure.Back, 6);
        }
        Assert.Equal("evade-hold", stand.Machine.StateOf("base"));

        stand.Figure.Play(BattleMove.Hurt);
        stand.Play(1);
        stand.Figure.Take(Stance.None);
        stand.Step(Math.Round(Clip("hurt").Duration * 60) + 9);
        Assert.Equal("evade-return", stand.Machine.StateOf("base"));
        Assert.Equal(Returned(9), stand.Figure.Back, 5);
    }

    /// <summary>What the body does under an action, begun in the same frame, says nothing to whoever asked for the action.</summary>
    [Fact]
    public void OnlyTheMovesOwnClipIsToldOf()
    {
        var stand = new Stand();
        stand.Until(stand.Figure.Take(Stance.Evade));
        stand.Figure.Take(Stance.None);
        var attack = stand.Figure.Play(BattleMove.Attack, stand.Say);
        stand.Play(1);
        Assert.Equal(("evade-return", "swing"), (stand.Machine.StateOf("base"), stand.Machine.StateOf("action")));
        var began = Math.Round(stand.Now);
        stand.Until(attack);
        Assert.Equal(Clip("swing").Events.Select(e => $"{e.Name}@{began + Math.Round(e.Time * 60)}"), stand.Said);
    }

    /// <summary>The guard: raised and told of, held through blows and its own actions, lowered at once; from an evade it comes forward first.</summary>
    [Fact]
    public void AGuardIsHeldThroughWhatItIsTold()
    {
        var stand = new Stand();
        Assert.Equal(15, stand.Until(stand.Figure.Take(Stance.Guard, stand.Say)));
        Assert.Equal(["guard@10"], stand.Said);
        Assert.True(stand.Figure.Take(Stance.Guard).IsCompleted);
        foreach (var move in new[] { BattleMove.Hurt, BattleMove.Attack, BattleMove.CriticalHurt })
        {
            stand.Until(stand.Figure.Play(move));
            Assert.Equal(("guard-hold", "none"), (stand.Machine.StateOf("base"), stand.Machine.StateOf("action")));
        }
        Assert.True(stand.Figure.Take(Stance.None).IsCompleted);
        stand.Play(1);
        Assert.Equal("idle", stand.Machine.StateOf("base"));

        stand.Until(stand.Figure.Take(Stance.Evade));
        var guarded = stand.Figure.Take(Stance.Guard);
        stand.Until(guarded);
        Assert.Equal(("guard-hold", 0.0), (stand.Machine.StateOf("base"), stand.Figure.Back));
        // Told so while it is on its way already.
        stand.Until(stand.Figure.Take(Stance.Evade));
        stand.Figure.Take(Stance.None);
        stand.Play(5);
        stand.Until(stand.Figure.Take(Stance.Guard));
        Assert.Equal(("guard-hold", 0.0), (stand.Machine.StateOf("base"), stand.Figure.Back));
        // Told in the midst of a blow, it goes over into the held guard.
        stand.Figure.Take(Stance.None);
        stand.Figure.Play(BattleMove.Hurt);
        stand.Play(5);
        stand.Until(stand.Figure.Take(Stance.Guard));
        Assert.Equal("guard-hold", stand.Machine.StateOf("base"));
    }

    /// <summary>
    /// A new move ends the one before it: its end is told, its markers no more, though its clip still fades out; a blow
    /// taken shows at once from under the action it breaks off; one told and never begun is not played; a stop left over
    /// from an action that ended by itself doesn't stop the next.
    /// </summary>
    [Fact]
    public void ANewMoveEndsTheOneBefore()
    {
        var stand = new Stand();
        var first = stand.Figure.Play(BattleMove.Attack, m => stand.Say("first " + m));
        stand.Play(17);
        // Its hit comes in the next frame, within the second's fade.
        stand.Figure.Play(BattleMove.Attack, m => stand.Say("second " + m));
        Assert.True(first.IsCompleted);
        stand.Play(20);
        Assert.Equal(["first step@16", "second step@33", "second hit@35"], stand.Said);

        var hurt = stand.Figure.Play(BattleMove.Hurt);
        stand.Play(1);
        Assert.Equal(("hurt", "none"), (stand.Machine.StateOf("base"), stand.Machine.StateOf("action")));
        stand.Until(hurt);

        // Told and taken back within one frame.
        var never = stand.Figure.Play(BattleMove.Cast);
        stand.Figure.Play(BattleMove.Hurt);
        Assert.True(never.IsCompleted);
        stand.Play(1);
        Assert.Equal(("hurt", "none"), (stand.Machine.StateOf("base"), stand.Machine.StateOf("action")));
        stand.Play(60);

        // The blow told as the action's last frame is due: the action ends by itself, and the next one plays whole.
        stand.Figure.Play(BattleMove.Attack);
        stand.Play(46);
        stand.Figure.Play(BattleMove.Hurt);
        stand.Step(1.5);
        stand.Said.Clear();
        var next = stand.Figure.Play(BattleMove.Attack, stand.Say);
        stand.Play(1);
        Assert.Equal("swing", stand.Machine.StateOf("action"));
        stand.Until(next);
        Assert.Equal(2, stand.Said.Count);
        // A stance taken ends an action too.
        stand.Figure.Play(BattleMove.Meditate);
        stand.Play(10);
        stand.Until(stand.Figure.Take(Stance.Guard));
        Assert.Equal(("guard-hold", "none"), (stand.Machine.StateOf("base"), stand.Machine.StateOf("action")));
    }

    /// <summary>A handler may tell the next move: one from the hit (a second blow in the same frame's events) plays from its own beginning.</summary>
    [Fact]
    public void AMarkersHandlerMayTellTheNextMove()
    {
        var stand = new Stand();
        Task? second = null;
        var first = stand.Figure.Play(BattleMove.Attack, marker =>
        {
            if (marker == "hit")
                second = stand.Figure.Play(BattleMove.OffHandAttack, stand.Say);
        });
        // One frame with the whole clip in it: what is left of it is not the second's.
        stand.Play(1);
        stand.Step(100);
        Assert.True(first.IsCompleted);
        Assert.False(second!.IsCompleted);
        Assert.Empty(stand.Said);
        stand.Until(second);
        Assert.Equal(["step@114", "hit@115"], stand.Said);
    }

    /// <summary>Dazed and fleeing are what it is until told otherwise; a blow that dazes plays first; nobody waits in vain for a stance it can't take now.</summary>
    [Fact]
    public void ItIsDazedAndFleesUntilToldOtherwise()
    {
        var stand = new Stand(Staff);
        var hurt = stand.Figure.Play(BattleMove.Hurt);
        stand.Figure.Stunned = true;
        Assert.False(hurt.IsCompleted);
        stand.Play(1);
        Assert.Equal("hurt", stand.Machine.StateOf("base"));
        stand.Until(hurt);
        Assert.Equal(("stunned", "none"), (stand.Machine.StateOf("base"), stand.Machine.StateOf("stance")));
        Assert.True(stand.Figure.Take(Stance.Guard).IsCompleted);
        stand.Figure.Stunned = false;
        stand.Play(1);
        Assert.False(stand.Figure.Stunned);
        Assert.Equal("guard", stand.Machine.StateOf("base"));
        stand.Figure.Take(Stance.None);
        stand.Play(1);
        var guard = stand.Figure.Take(Stance.Guard);
        stand.Figure.Fleeing = true;
        Assert.True(guard.IsCompleted);
        stand.Play(1);
        Assert.Equal((true, "flee", "hold-staff"), (stand.Figure.Fleeing, stand.Machine.StateOf("base"), stand.Machine.StateOf("stance")));
        stand.Figure.Fleeing = false;
        stand.Play(1);
        Assert.Equal("guard", stand.Machine.StateOf("base"));
    }

    public static TheoryData<string, double> HeldUp => InSteps(At.Keys, 1, .7, 5);

    // What it is told: a stance, or to run as the stage has them run.
    static readonly string[] Orders = ["evade", "guard", "flee"];

    static double WaitsFor(Stand stand, string order) => 60 * (order == "flee" ? stand.Figure.RunsIn : stand.Figure.TakesIn(order == "evade" ? Stance.Evade : Stance.Guard));

    static void Tell(Stand stand, string order)
    {
        if (order == "flee")
            (stand.Figure.Stunned, stand.Figure.Fleeing) = (false, true);
        else
            stand.Figure.Take(order == "evade" ? Stance.Evade : Stance.Guard);
    }

    static (string State, double Since) Plays(Stand stand) => (stand.Machine.StateOf("base"), stand.Now - (stand.Figure.Animator.Time - stand.Machine.FadesOf("base").Entries[^1].Strip!.Start) * 60);

    /// <summary>
    /// How long it is held up before it takes a stance or runs, to the frame (GM5-195, GM5-197): by every clip that is played to its end first, and by nothing
    /// else. Told so within the frame that ends in, it begins there.
    /// </summary>
    [Theory]
    [MemberData(nameof(HeldUp))]
    public void ItSaysHowLongItIsHeldUp(string state, double step)
    {
        foreach (var order in Orders)
        {
            var stand = Being(state);
            // (Of a clip played once two frames have passed.)
            var left = PlayedOnce.Contains(state) ? Clip(state == "evade-return" ? "advance" : state).Duration * 60.0 - 2 : 0;
            for (; left > step + .001; left -= step)
            {
                Assert.Equal(left, WaitsFor(stand, order), 3);
                stand.Step(step);
            }
            Assert.Equal((order, Math.Round(left, 3)), (order, Math.Round(WaitsFor(stand, order), 3)));
            var (was, over) = (Plays(stand), stand.Now + (left > 0 ? left : step));
            Tell(stand, order);
            stand.Step(step);
            // What it holds already it holds on, dazed it takes no stance; and nobody guards behind their place, or takes a guard up from its beginning after a clip.
            var expected = (state, order) switch
            {
                ("stunned", "evade" or "guard") or ("evade" or "evade-hold", "evade") or ("guard" or "guard-hold", "guard") => state,
                ("evade" or "evade-hold", "guard") => "evade-return",
                (_, "guard") when left > 0 => "guard-hold",
                _ => order,
            };
            var plays = Plays(stand);
            Assert.Equal((order, expected), (order, plays.State));
            Assert.Equal(expected == state ? was.Since : over, plays.Since, 3);
        }
    }

    /// <summary>
    /// What it was told since the last frame comes first, and nobody knows how long that lasts before it has begun. An action holds nothing up, nor what it stands in. It waits
    /// through as many clips as come first, whichever a machine has, for a stance it has already until it stands in it again, and never for what it can't take.
    /// </summary>
    [Fact]
    public void WhatHoldsItUpIsWhatHasToEndFirst()
    {
        void Waits(Stand stand, double evade, double guard, double flee) =>
            Assert.Equal((evade, guard, flee), (Math.Round(WaitsFor(stand, "evade"), 3), Math.Round(WaitsFor(stand, "guard"), 3), Math.Round(WaitsFor(stand, "flee"), 3)));
        double Lasts(string clip) => Math.Round(Clip(clip).Duration * 60.0, 3);
        const double Unknown = double.PositiveInfinity;
        foreach (var (weapon, move) in new[] { Sword, new(WeaponHold.Bow, "bow"), new(WeaponHold.Crossbow, "crossbow") }.SelectMany(weapon => Enum.GetValues<BattleMove>().Select(move => (weapon, move))))
        {
            var stand = new Stand(weapon);
            stand.Figure.Play(move);
            var over = move is BattleMove.Advance or BattleMove.Return or BattleMove.Hurt or BattleMove.CriticalHurt or BattleMove.Stumble;
            Waits(stand, over ? Unknown : 0, over ? Unknown : 0, over ? Unknown : 0);
            stand.Play(1);
            var lasts = over ? Lasts(Clips[move]) : 0;
            Waits(stand, lasts, lasts, lasts);
        }
        // The hurt of a machine that has another clip for it.
        var mod = new Stand(plays: ("hurt", "victory"));
        mod.Figure.Play(BattleMove.Hurt);
        mod.Play(1);
        Waits(mod, Lasts("victory"), Lasts("victory"), Lasts("victory"));
        Assert.NotEqual(Lasts("hurt"), Lasts("victory"));

        // Told to come forward, it can run from where it stands; to evade again it is on its way first.
        var evader = Being("evade-hold");
        Waits(evader, 0, 0, 0);
        evader.Figure.Take(Stance.None);
        Waits(evader, Unknown, Unknown, 0);
        evader.Play(1);
        Waits(evader, Lasts("advance"), Lasts("advance"), Lasts("advance"));
        // Struck hard on the way it staggers, and only then goes on: the guard is taken after both, and the next leap leapt, which is from its place.
        evader.Figure.Play(BattleMove.CriticalHurt);
        evader.Play(1);
        Waits(evader, Lasts("critical-hurt") + Lasts("advance"), Lasts("critical-hurt") + Lasts("advance"), Lasts("critical-hurt"));

        // It has the stance already and is on its way back into it.
        foreach (var stance in new[] { Stance.Evade, Stance.Guard })
        {
            var holds = Being(stance == Stance.Evade ? "evade-hold" : "guard-hold");
            holds.Figure.Play(BattleMove.Return);
            holds.Play(3);
            Waits(holds, Lasts("return") - 2, Lasts("return") - 2, Lasts("return") - 2);
        }
        // Dazed by the blow it is seen to be so first, though it takes no stance then.
        var dazed = Being("hurt");
        dazed.Figure.Stunned = true;
        Waits(dazed, Lasts("hurt") - 2, Lasts("hurt") - 2, Lasts("hurt") - 2);
        // Told so and not yet seen, that holds nothing up.
        var told = new Stand();
        told.Figure.Stunned = true;
        Waits(told, 0, 0, 0);
    }

    /// <summary>It falls whatever it was at, is down at the marker and plays nothing more.</summary>
    [Fact]
    public void ItFallsAndStaysDown()
    {
        var stand = new Stand();
        var attack = stand.Figure.Play(BattleMove.Attack);
        stand.Play(5);
        var fall = stand.Figure.Fall(stand.Say);
        Assert.True(attack.IsCompleted && stand.Figure.Fallen);
        Assert.Equal(5 + 1 + 34, stand.Until(fall));
        Assert.Equal(["fall@32", "down@40"], stand.Said);
        stand.Play(60);
        foreach (var told in new[] { stand.Figure.Play(BattleMove.Hurt), stand.Figure.Play(BattleMove.Attack), stand.Figure.Take(Stance.Evade), stand.Figure.Fall() })
            Assert.True(told.IsCompleted);
        stand.Play(5);
        Assert.Equal(("idle", "death", Stance.None), (stand.Machine.StateOf("base"), stand.Machine.StateOf("action"), stand.Figure.Stance));
    }

    /// <summary>
    /// Raised, it gets up from where it lies and is on its feet at the marker, whatever it stood in before; told while it still
    /// falls, it lies there first. Then it is as before the fall: it strikes, and falls again.
    /// </summary>
    [Fact]
    public void WhoeverIsRaisedGetsUp()
    {
        var stand = new Stand(Staff);
        Assert.Equal((true, 0.0), (stand.Figure.Rise(stand.Say).IsCompleted, stand.Figure.Falls));
        stand.Play(5);
        Assert.Equal(("none", "idle"), (stand.Machine.StateOf("action"), stand.Machine.StateOf("base")));
        stand.Until(stand.Figure.Take(Stance.Guard));
        stand.Figure.Stunned = true;
        stand.Play(3);
        stand.Figure.Fleeing = true;
        stand.Play(3);
        // (Its clip begins with the next frame.)
        stand.Figure.Fall();
        stand.Play(1);
        Assert.Equal(1, stand.Figure.Falls, 6);
        stand.Play(20);
        Assert.Equal(40 / 60.0, stand.Figure.Falls, 6);
        stand.Play(60);
        Assert.Equal(0, stand.Figure.Falls);
        var told = Math.Round(stand.Now);
        var up = stand.Figure.Rise(stand.Say);
        Assert.False(stand.Figure.Fallen || up.IsCompleted || !stand.Figure.Busy);
        stand.Play(1);
        Assert.Equal(("rise", "idle", "hold-staff"), (stand.Machine.StateOf("action"), stand.Machine.StateOf("base"), stand.Machine.StateOf("stance")));
        Assert.Equal((false, false, Stance.None), (stand.Figure.Stunned, stand.Figure.Fleeing, stand.Figure.Stance));
        Assert.Equal(told + 1 + 64, stand.Until(up));
        Assert.Equal([$"stands@{told + 1 + 64}"], stand.Said);
        Assert.False(stand.Figure.Busy);
        stand.Play(30);
        Assert.Equal(("none", "idle"), (stand.Machine.StateOf("action"), stand.Machine.StateOf("base")));
        stand.Until(stand.Figure.Play(BattleMove.Attack));

        // Raised before it lies there.
        stand.Said.Clear();
        told = Math.Round(stand.Now);
        var fall = stand.Figure.Fall(stand.Say);
        stand.Play(10);
        up = stand.Figure.Rise(stand.Say);
        Assert.True(fall.IsCompleted);
        stand.Play(50);
        Assert.Equal("death", stand.Machine.StateOf("action"));
        stand.Play(1);
        Assert.Equal("rise", stand.Machine.StateOf("action"));
        Assert.Equal(told + 1 + 60 + 64, stand.Until(up));
        Assert.Equal([$"stands@{told + 1 + 60 + 64}"], stand.Said);

        // Raised before a frame has seen it fall: it falls all the same, and it is known how long that takes.
        stand.Play(60);
        stand.Said.Clear();
        told = Math.Round(stand.Now);
        stand.Figure.Take(Stance.Guard);
        fall = stand.Figure.Fall(stand.Say);
        Assert.Equal(1, stand.Figure.Falls, 6);
        up = stand.Figure.Rise(stand.Say);
        Assert.Equal((true, false, true), (fall.IsCompleted, stand.Figure.Fallen, stand.Figure.Busy));
        Assert.Equal(1, stand.Figure.Falls, 3);
        stand.Play(59);
        Assert.Equal("death", stand.Machine.StateOf("action"));
        stand.Play(1);
        Assert.Equal("rise", stand.Machine.StateOf("action"));
        Assert.Equal(told + 60 + 64, stand.Until(up), 1.0);
        Assert.StartsWith("stands@", Assert.Single(stand.Said));
        Assert.Equal(Stance.None, stand.Figure.Stance);
        // Fallen anew while it gets up, it has all of the fall before it.
        stand.Play(60);
        stand.Figure.Fall();
        stand.Play(70);
        stand.Figure.Rise();
        stand.Play(10);
        stand.Figure.Fall();
        Assert.Equal(("rise", 1), (stand.Machine.StateOf("action"), Math.Round(stand.Figure.Falls, 6)));
    }

    /// <summary>All it was told is over at once, whatever it was at: every task ended, nothing eases in any more, its body where that leaves it.</summary>
    [Fact]
    public void ItIsDoneWithWhatItWasToldAtOnce()
    {
        var stand = new Stand(Staff);
        void Done(Task told, string state, double back, string action = "none", string hold = "hold-staff")
        {
            stand.Figure.Finish();
            stand.Figure.Animator.DispatchEvents();
            Assert.True(told.IsCompleted && !stand.Figure.Busy);
            Assert.Equal((state, action, hold), (stand.Machine.StateOf("base"), stand.Machine.StateOf("action"), stand.Machine.StateOf("stance")));
            Assert.All(new[] { "base", "action", "stance" }, layer => Assert.Single(stand.Machine.FadesOf(layer).Entries));
            Assert.Equal((back, (float)-back), (stand.Figure.Back, stand.Node.Translation.Z));
        }
        Done(Task.CompletedTask, "idle", 0);
        Done(stand.Figure.Take(Stance.Guard), "guard-hold", 0);
        Done(stand.Figure.Take(Stance.Evade), "evade-hold", BattleFigure.Leap);
        Done(stand.Figure.Play(BattleMove.Attack), "evade-hold", BattleFigure.Leap);
        Done(stand.Figure.Take(Stance.None), "idle", 0);
        // In the middle of a leap, a blow and a way back.
        foreach (var (stance, state, back) in new[] { (Stance.Evade, "evade-hold", BattleFigure.Leap), (Stance.None, "idle", 0) })
        {
            var taken = stand.Figure.Take(stance);
            stand.Play(8);
            Done(taken, state, back);
        }
        // An evade not leapt yet, amid whatever it was told in.
        foreach (var state in PlayedOnce)
        {
            stand.Figure.Take(Stance.None);
            stand.Figure.Finish();
            At[state](stand);
            Assert.Equal(state, stand.Machine.StateOf("base"));
            Done(stand.Figure.Take(Stance.Evade), "evade-hold", BattleFigure.Leap);
        }
        var struck = stand.Figure.Play(BattleMove.Hurt);
        stand.Play(3);
        stand.Figure.Take(Stance.None);
        Done(struck, "idle", 0);
        stand.Figure.Stunned = true;
        Done(Task.CompletedTask, "stunned", 0, hold: "none");
        stand.Figure.Stunned = false;
        Done(Task.CompletedTask, "idle", 0);
        Done(stand.Figure.Fall(), "idle", 0, "death");
        Assert.Equal(0, stand.Figure.Falls);
        Done(stand.Figure.Rise(), "idle", 0);
    }

    /// <summary>Whoever evaded is raised where they fell, and comes forward once told that they evade no more.</summary>
    [Fact]
    public void WhoeverFellWhereAnEvadeHadTakenThemGetsUpThere()
    {
        var stand = new Stand();
        stand.Until(stand.Figure.Take(Stance.Evade));
        stand.Figure.Fall();
        stand.Play(61);
        Assert.Equal(.85, stand.Figure.Back, 6);
        stand.Until(stand.Figure.Rise());
        Assert.Equal((.85, Stance.Evade), (Math.Round(stand.Figure.Back, 6), stand.Figure.Stance));
        stand.Until(stand.Figure.Take(Stance.None));
        Assert.Equal(0, stand.Figure.Back, 6);
    }

    static Weapon Forged(string type) => Forged(ItemRulesTests.Rules.Forge.Generate(new ForgeWeaponOptions { Type = type, Level = 30, Source = "loot" }, () => 0.5), type);

    static Weapon Forged(ForgeSpec spec, string type)
    {
        var rules = ItemRulesTests.Rules;
        var item = rules.Get(rules.Forge.Encode(spec))!;
        Assert.Equal(type, item.ForgedSpec!.Type);
        return new Weapon(item.Name, item.Type, item.Handed ?? 1, item);
    }

    /// <summary>
    /// Every weapon type the game has, by the clip table (Hero.md, step 4b) where it names it: a spear in both hands while the
    /// other is empty; those it doesn't name by their likeness, a new one of a mod's by its hands.
    /// </summary>
    [Fact]
    public void EveryWeaponHasItsHoldAndItsBlow()
    {
        var expected = new Dictionary<string, (WeaponHold, string)>
        {
            ["axe"] = (WeaponHold.OneHanded, "swing"), ["club"] = (WeaponHold.OneHanded, "swing"), ["flail"] = (WeaponHold.OneHanded, "swing"),
            ["greatclub"] = (WeaponHold.OneHanded, "swing"), ["longsword"] = (WeaponHold.OneHanded, "swing"), ["mace"] = (WeaponHold.OneHanded, "swing"),
            ["dagger"] = (WeaponHold.OneHanded, "stab"), ["rapier"] = (WeaponHold.OneHanded, "thrust"), ["spear"] = (WeaponHold.OneHanded, "thrust"),
            ["greataxe"] = (WeaponHold.TwoHanded, "swing-two-handed"), ["greathammer"] = (WeaponHold.TwoHanded, "swing-two-handed"),
            ["greatsword"] = (WeaponHold.TwoHanded, "swing-two-handed"), ["zweihander"] = (WeaponHold.TwoHanded, "swing-two-handed"),
            ["lance"] = (WeaponHold.TwoHanded, "swing-two-handed"),
            ["staff"] = (WeaponHold.Staff, "strike"), ["wand"] = (WeaponHold.Staff, "strike"), ["quarterstaff"] = (WeaponHold.Staff, "strike"),
            ["shortbow"] = (WeaponHold.Bow, "bow"), ["longbow"] = (WeaponHold.Bow, "bow"), ["warbow"] = (WeaponHold.Bow, "bow"),
            ["compoundbow"] = (WeaponHold.Bow, "bow"), ["ballistabow"] = (WeaponHold.Bow, "bow"), ["crossbow"] = (WeaponHold.Crossbow, "crossbow"),
        };
        Assert.Equal(expected.Keys.Order(StringComparer.Ordinal), ItemRulesTests.Rules.Forge.Tables.Weapons.Keys.Order(StringComparer.Ordinal));
        foreach (var (type, (hold, attack)) in expected)
        {
            Assert.Equal((type, new WeaponMoves(hold, attack)), (type, WeaponMoves.Of(Forged(type), offHandEmpty: false)));
            Assert.Equal((type, type == "spear" ? new WeaponMoves(WeaponHold.TwoHanded, "swing-two-handed") : new WeaponMoves(hold, attack)), (type, WeaponMoves.Of(Forged(type), offHandEmpty: true)));
            // GM5-144: the thrust in both hands, once there is one.
            Assert.Equal((type, new WeaponMoves(hold, type == "lance" ? WeaponMoves.BothHandsThrust : attack)), (type, WeaponMoves.Of(Forged(type), offHandEmpty: false, thrusts: true)));
            Assert.Equal((type, type is "spear" or "lance" ? new WeaponMoves(WeaponHold.TwoHanded, WeaponMoves.BothHandsThrust) : new WeaponMoves(hold, attack)), (type, WeaponMoves.Of(Forged(type), offHandEmpty: true, thrusts: true)));
        }
        var punch = new WeaponMoves(WeaponHold.Unarmed, "punch");
        Assert.Equal(punch, WeaponMoves.Of(new Weapon("Unarmed", "melee", 1, null), true));
        foreach (var kind in new[] { "beast-claws", "sunhorn-antlers" })
            Assert.Equal(punch, WeaponMoves.Of(new Weapon(kind, "melee", 2, ItemRulesTests.Rules.NaturalWeapon(kind, 30)), true));
        Weapon Unknown(string of) => Forged(of) is var w && w.Item!.Forge is ForgeWeaponItem f ? w with { Item = w.Item with { Forge = f with { Forged = f.Forged! with { Spec = f.Forged.Spec with { Type = "glaive" } } } } } : null!;
        Assert.Equal(new WeaponMoves(WeaponHold.OneHanded, "swing"), WeaponMoves.Of(Unknown("dagger"), true));
        Assert.Equal(new WeaponMoves(WeaponHold.TwoHanded, "swing-two-handed"), WeaponMoves.Of(Unknown("staff"), false));
        // A wand in its making, a sword in the hand: the item says what it attacks as.
        Assert.Equal(new WeaponMoves(WeaponHold.OneHanded, "swing"), WeaponMoves.Of(Forged(ItemRulesTests.Rules.Forge.GenerateMasterwork("plasma-blade", 30, () => 0.5)!, "wand"), true));
        // Gear that isn't forged yet is held as the first it may become.
        Weapon Unforged(string id) => ItemRulesTests.Rules.Get(id)! is var item ? new(item.Name, item.Type, item.Handed ?? 1, item) : null!;
        Assert.Equal(new WeaponMoves(WeaponHold.OneHanded, "swing"), WeaponMoves.Of(Unforged("forge-weapon-1-longsword+rapier"), true));
        Assert.Equal(new WeaponMoves(WeaponHold.OneHanded, "thrust"), WeaponMoves.Of(Unforged("forge-weapon-1-rapier+longsword"), true));
        Assert.Equal(new WeaponMoves(WeaponHold.TwoHanded, "swing-two-handed"), WeaponMoves.Of(Unforged("forge-weapon-2-greataxe"), true));
        Assert.Equal(new WeaponMoves(WeaponHold.Bow, "bow"), WeaponMoves.Of(Unforged("forge-weapon-2-shortbow"), false));
        Assert.Equal(new WeaponMoves(WeaponHold.Crossbow, "crossbow"), WeaponMoves.Of(Unforged("forge-weapon-1-crossbow"), true));
        Assert.Equal(new WeaponMoves(WeaponHold.Staff, "strike"), WeaponMoves.Of(Unforged("forge-weapon-2-staff"), true));
        // Each hold and blow is the machine's own.
        var states = Data.Value.Machine.Layers.Single(l => l.Name == "action").States.Select(s => s.Name).ToHashSet();
        Assert.All(expected.Values.Select(v => v.Item2).Append("punch").Append(WeaponMoves.OffHand).Append(WeaponMoves.BothHandsThrust), attack => Assert.Contains(attack, states));
    }
}
