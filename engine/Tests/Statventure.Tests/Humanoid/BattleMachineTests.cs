using Statventure.Animation;
using Statventure.Records;

namespace Statventure.Tests.Humanoid;

/// <summary>
/// The humanoids' battle machine (GM5 step B1; Docs/Game/Combat.md, "How it works", step B1),
/// Assets/Models/humanoid/machines/battle.json, played on both bodies without the game: every clip of the library's list
/// but the sheet's stand has its state, and so have the two the library waits for (<see cref="HumanoidClipList.Awaited"/>); a weapon's hold lies over the arms of whatever the body does and under a whole
/// action, on its own time; a clip played once ends in what the figure is still told to be. What a figure is told, its
/// markers and the evade's leap are the game's (Figures/BattleFigureTests).
/// </summary>
public class BattleMachineTests
{
    static StateMachineDefinition Definition => RecordSerializer.FromJson<StateMachineDefinition>(File.ReadAllText(Path.Combine(HumanoidFiles.Machines, "battle.json")));

    const double Frame = 1 / 60.0;

    /// <summary>The holds by the machine's parameter <c>stance</c>: 0 the clips' own arms, then the library's five loops.</summary>
    static readonly string?[] Holds = [null, "hold-two-handed", "hold-staff", "hold-unarmed", "hold-bow", "hold-crossbow"];

    /// <summary>The clips of a weapon's own blow and of what else takes the whole body.</summary>
    static readonly string[] Actions =
        ["swing", "thrust", "stab", "strike", "punch", "swing-off-hand", "swing-two-handed", "thrust-two-handed", "bow", "crossbow", "cast", "skill", "item", "drink", "meditate", "victory"];

    sealed class Fighter
    {
        public Fighter(string sex, int stance = 0)
        {
            Skeleton = new Skeleton(HumanoidFiles.Load($"bodies/human-{sex}-average"));
            var stack = new AnimationStack(Skeleton);
            Machine = new StateMachine(Definition, stack, name => new ClipBinding(HumanoidClipList.ClipOrStandIn(name), Skeleton));
            Animator = new Animator(stack, Machine);
            Animator.StateChanged += n => Entered.AddRange(n.Entered ? [n.State] : []);
            Machine.SetInt("stance", stance);
            Play(30);
            Entered.Clear();
        }

        public Skeleton Skeleton { get; }
        public StateMachine Machine { get; }
        public Animator Animator { get; }
        public List<string> Entered { get; } = [];

        public void Play(int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                Animator.Advance(Frame);
                Animator.DispatchEvents();
            }
        }

        public PoseBuffer Pose()
        {
            var pose = new PoseBuffer(Skeleton);
            Animator.Stack.Evaluate(Animator.Time, pose);
            return pose;
        }

        /// <summary>The clip a layer plays now, alone, at the time it has reached.</summary>
        public PoseBuffer Alone(string layer)
        {
            var strip = Machine.FadesOf(layer).Entries[^1].Strip!;
            var pose = new PoseBuffer(Skeleton);
            strip.Clip.Sample(strip.ClipTimeAt(Math.Clamp(Animator.Time, strip.Start, strip.End)), pose);
            return pose;
        }

        /// <summary>What the machine is told to be or to play next: a bool held, or a trigger.</summary>
        public void Tell(string what)
        {
            if (Machine.Definition.Parameters.Single(p => p.Name == what).Kind == ParameterKind.Bool)
                Machine.SetBool(what, true);
            else
                Machine.SetTrigger(what);
        }
    }

    static bool Same(PoseBuffer a, PoseBuffer b, int node) =>
        a.Set[node] == b.Set[node] && a.Rotation.AsSpan(4 * node, 4).SequenceEqual(b.Rotation.AsSpan(4 * node, 4)) && a.Translation.AsSpan(3 * node, 3).SequenceEqual(b.Translation.AsSpan(3 * node, 3));

    /// <summary>
    /// Three layers, the holds' on the arms alone (both bodies have the two bones it names, and under them the bones a hold
    /// turns and the hands' and the shield's sockets, no other); a state for every clip of the list but <c>stand</c>, looping
    /// where the clip loops; its file the record's own JSON form.
    /// </summary>
    [Fact]
    public void TheMachinePlaysEveryClipOfTheBattle()
    {
        var file = File.ReadAllText(Path.Combine(HumanoidFiles.Machines, "battle.json"));
        Assert.Equal(file, RecordSerializer.ToJson(Definition).TrimEnd('\n') + "\n");
        Definition.Validate();
        Assert.Equal([("base", "idle"), ("stance", "none"), ("action", "none")], Definition.Layers.Select(l => (l.Name, l.Entry)));
        Assert.All(Definition.Layers, l => Assert.Equal(BlendMode.Replace, l.Mode));
        Assert.Equal([null, ["shoulder.L", "shoulder.R"], null], Definition.Layers.Select(l => l.Mask));
        foreach (var sex in new[] { "male", "female" })
        {
            var skeleton = new Skeleton(HumanoidFiles.Load($"bodies/human-{sex}-average"));
            var mask = new BoneMask(skeleton, Definition.Layers[1].Mask!);
            Assert.Equal(HumanoidClipList.Arms.Concat(["socket.hand.L", "socket.hand.R", "socket.shield.L"]).Order(StringComparer.Ordinal),
                Enumerable.Range(0, skeleton.Count).Where(mask.Covers).Select(n => skeleton[n].Name).Order(StringComparer.Ordinal));
        }
        var states = Definition.Layers.SelectMany(l => l.States).Where(s => s.Clip != null).ToList();
        Assert.All(states, s => Assert.Equal((s.Clip, HumanoidClipList.Of(s.Clip!).Loop, 1.0), (s.Clip, s.Loop, s.Speed)));
        Assert.Equal(HumanoidClipList.All.Concat(HumanoidClipList.Awaited).Select(e => e.Name).Where(n => n != "stand").Order(StringComparer.Ordinal), states.Select(s => s.Clip!).Distinct().Order(StringComparer.Ordinal));
        // Each state is its clip's name but the way forward after an evade.
        Assert.Equal([("evade-return", "advance")], states.Where(s => s.Name != s.Clip).Select(s => (s.Name, s.Clip!)));
    }

    public static TheoryData<string, string> BodiesAndHolds
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var sex in new[] { "male", "female" })
                foreach (var hold in Holds.OfType<string>())
                    data.Add(sex, hold);
            return data;
        }
    }

    /// <summary>
    /// A weapon's hold lies over the arms of all the body does (GM2-P21: idle, moving, reactions, guard, evade), at every
    /// frame of each clip and of the blends between them: the arms are the hold's own at the time it has run to since it was
    /// taken, and everything else is what the same figure shows with its hands free of a hold, to the bit.
    /// </summary>
    [Theory]
    [MemberData(nameof(BodiesAndHolds))]
    public void AHoldLiesOverTheArmsOfWhateverTheBodyDoes(string sex, string hold)
    {
        var (held, free) = (new Fighter(sex, Array.IndexOf(Holds, hold)), new Fighter(sex));
        var mask = held.Machine.FadesOf("stance").Mask!;
        var seen = new HashSet<string>();
        void Watch(int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                held.Play(1);
                free.Play(1);
                seen.Add(held.Machine.StateOf("base"));
                Assert.Equal(hold, held.Machine.StateOf("stance"));
                // Taken in the first frame, and running since.
                var ran = held.Machine.FadesOf("stance").Entries[^1].Strip!.ClipTimeAt(held.Animator.Time);
                Assert.Equal(0, Math.IEEERemainder(held.Animator.Time - Frame - ran, 2), 6);
                var (actual, arms, body) = (held.Pose(), held.Alone("stance"), free.Pose());
                for (var n = 0; n < held.Skeleton.Count; n++)
                    Assert.True(Same(actual, mask.Covers(n) ? arms : body, n), $"{held.Machine.StateOf("base")} at {held.Animator.Time:F3} s: {held.Skeleton[n].Name}");
            }
        }
        void Both(Action<Fighter> tell)
        {
            tell(held);
            tell(free);
        }
        foreach (var once in new[] { "advance", "return", "hurt", "critical-hurt", "stumble" })
        {
            Both(f => f.Tell(once));
            Watch(HumanoidClipList.Of(once).Frames + 12);
        }
        foreach (var stand in new[] { "guard", "evade", "flee" })
        {
            Both(f => f.Tell(stand));
            Watch(60);
            // The game says so while an evade has carried the figure from its place.
            Both(f => f.Machine.SetBool("away", stand == "evade"));
            Both(f => f.Machine.SetBool(stand, false));
            Watch(20);
            Both(f => f.Machine.SetBool("away", false));
            Watch(30);
        }
        Assert.Equal(["advance", "critical-hurt", "evade", "evade-hold", "evade-return", "flee", "guard", "guard-hold", "hurt", "idle", "return", "stumble"], seen.Order(StringComparer.Ordinal));
        Assert.Equal("idle", held.Machine.StateOf("base"));
    }

    /// <summary>
    /// An action is the whole body's, its arms its own whatever the hold; the hold runs on under it, so when the clip has
    /// ended the arms ease straight back into it, never by way of the idle's.
    /// </summary>
    [Theory]
    [InlineData("male")]
    [InlineData("female")]
    public void AnActionTakesTheWholeBodyAndGivesTheArmsBackToTheHold(string sex)
    {
        for (var stance = 0; stance < Holds.Length; stance++)
            foreach (var action in Actions)
            {
                var fighter = new Fighter(sex, stance);
                var frames = HumanoidClipList.Of(action).Frames;
                fighter.Tell(action);
                fighter.Play(8);
                Assert.Equal(action, fighter.Machine.StateOf("action"));
                for (var frame = 8; frame <= frames; frame++)
                {
                    var (actual, alone) = (fighter.Pose(), fighter.Alone("action"));
                    for (var n = 0; n < fighter.Skeleton.Count; n++)
                        if (alone.Set[n] != ChannelSet.None)
                            Assert.True(Same(actual, alone, n), $"{action} over {Holds[stance]}, frame {frame}: {fighter.Skeleton[n].Name}");
                    fighter.Play(1);
                }
                // It ends with its clip, at the frame after the one it was told in.
                Assert.Equal([action, "none"], fighter.Entered);
                Assert.Equal((stance == 0 ? "none" : Holds[stance], "idle"), (fighter.Machine.StateOf("stance"), fighter.Machine.StateOf("base")));
                Assert.Single(fighter.Machine.FadesOf("stance").Entries);
                Assert.Single(fighter.Machine.FadesOf("base").Entries);
                fighter.Play(10);
                Assert.Single(fighter.Machine.FadesOf("action").Entries);
            }
    }

    /// <summary>
    /// What a figure is told to be, it is again after each clip that breaks into it: a guard held, not taken up from its
    /// beginning; an evade held where it has leapt from its place, else leapt; dazed; fleeing; coming forward when it stands away
    /// from its place. The first that holds, in that order.
    /// </summary>
    [Fact]
    public void AClipPlayedOnceEndsInWhatTheFigureStillIs()
    {
        foreach (var once in new[] { "advance", "return", "hurt", "critical-hurt", "stumble" })
            foreach (var (told, begin, held) in new (string[], string[], string)[]
            {
                ([], [], "idle"), (["guard"], ["guard", "guard-hold"], "guard-hold"), (["evade"], ["evade", "evade-hold"], "evade-hold"),
                (["stunned"], ["stunned"], "stunned"), (["flee"], ["flee"], "flee"), (["guard", "evade"], ["evade", "evade-hold"], "evade-hold"),
                (["flee", "evade"], ["flee"], "flee"), (["stunned", "flee"], ["stunned"], "stunned"),
            })
            {
                var fighter = new Fighter("male");
                foreach (var what in told)
                    fighter.Tell(what);
                fighter.Play(60);
                // The game says so once an evade has carried the figure from its place.
                fighter.Machine.SetBool("away", held == "evade-hold");
                fighter.Tell(once);
                fighter.Play(HumanoidClipList.Of(once).Frames + 1);
                Assert.Equal([.. begin, once, held], fighter.Entered);
            }
        // In its place all the same, whatever it was told in the midst of the clip; the way forward ends so too.
        foreach (var once in new[] { "advance", "return", "hurt", "critical-hurt", "stumble", "evade-return" })
            foreach (var (told, next) in new (string[], string[])[]
            {
                ([], ["idle"]), (["guard"], ["guard-hold"]), (["evade"], ["evade", "evade-hold"]), (["stunned"], ["stunned"]), (["flee"], ["flee"]),
                (["evade", "guard"], ["evade", "evade-hold"]), (["flee", "evade"], ["flee"]), (["stunned", "flee"], ["stunned"]), (["stunned", "evade"], ["stunned"]),
            })
            {
                var fighter = new Fighter("male");
                fighter.Tell(once == "evade-return" ? "away" : once);
                fighter.Play(5);
                // The game says so once it is in its place.
                fighter.Machine.SetBool("away", false);
                foreach (var what in told)
                    fighter.Tell(what);
                fighter.Play(HumanoidClipList.Of(once == "evade-return" ? "advance" : once).Frames - 3);
                Assert.Equal([once, next[0]], fighter.Entered);
                fighter.Play(HumanoidClipList.Of("evade").Frames + 1);
                Assert.Equal([once, .. next], fighter.Entered);
            }
        // Away from its place and no longer evading: forward first, then its guard.
        var back = new Fighter("male");
        back.Tell("away");
        back.Tell("guard");
        back.Tell("hurt");
        back.Play(26);
        back.Machine.SetBool("away", false);
        back.Play(30);
        Assert.Equal(["hurt", "evade-return", "guard-hold"], back.Entered);
    }

    /// <summary>A guard and an evade are left at once, while they are taken as when they are held: for the daze, for running away, for the way forward, for idling.</summary>
    [Fact]
    public void AStanceIsLeftAtOnce()
    {
        foreach (var stance in new[] { "guard", "evade" })
            foreach (var (frames, state) in new[] { (5, stance), (40, stance + "-hold") })
                foreach (var next in new[] { "stunned", "flee", "evade-return", "idle" })
                {
                    if (stance == "guard" && next == "evade-return")
                        continue;
                    var fighter = new Fighter("male");
                    fighter.Tell(stance);
                    fighter.Play(frames);
                    Assert.Equal(state, fighter.Machine.StateOf("base"));
                    if (next is "stunned" or "flee")
                        fighter.Tell(next);
                    // Dazed before running.
                    if (next == "stunned")
                        fighter.Tell("flee");
                    if (next is "evade-return" or "idle")
                        fighter.Machine.SetBool(stance, false);
                    fighter.Machine.SetBool("away", next == "evade-return");
                    fighter.Play(1);
                    // Straight into it: the way forward doesn't pass through the idle's fade.
                    Assert.Equal(state == stance ? [stance, next] : [stance, state, next], fighter.Entered);
                }
    }

    /// <summary>A leap begins as softly from any clip as from standing, and so does running away from whatever a figure stands in.</summary>
    [Fact]
    public void ALeapAndAFlightBeginAsFromStanding()
    {
        var ways = Definition.Layers[0].Transitions;
        double Fade(string from, string to) => ways.Single(way => way.From == from && way.To == to).Duration;
        Assert.All(new[] { "advance", "return", "hurt", "critical-hurt", "stumble", "evade-return" }, clip => Assert.Equal(Fade("idle", "evade"), Fade(clip, "evade")));
        Assert.All(new[] { "guard", "guard-hold", "evade", "evade-hold" }, stance => Assert.Equal(Fade("idle", "flee"), Fade(stance, "flee")));
    }

    /// <summary>A figure whose weapon goes, or changes for another, lets the one hold go for the other's at once.</summary>
    [Fact]
    public void AnotherWeaponIsAnotherHold()
    {
        var fighter = new Fighter("male", 1);
        foreach (var stance in new[] { 4, 0, 5, 2, 3, 1, 0 })
        {
            fighter.Machine.SetInt("stance", stance);
            fighter.Play(1);
            Assert.Equal(Holds[stance] ?? "none", fighter.Machine.StateOf("stance"));
        }
    }

    /// <summary>Blows come one on another: each reaction, and each action, starts again from its beginning over itself.</summary>
    [Fact]
    public void WhatIsToldAgainStartsAgain()
    {
        foreach (var what in Actions.Concat(["advance", "return", "hurt", "critical-hurt", "stumble"]))
        {
            var fighter = new Fighter("male");
            fighter.Tell(what);
            fighter.Play(10);
            fighter.Tell(what);
            fighter.Play(1);
            Assert.Equal([what, what], fighter.Entered);
        }
    }

    /// <summary>Dazed, the arms are the clip's own (GM2-P21's list leaves it out); the weapon's hold comes back with the senses.</summary>
    [Fact]
    public void ADazedFigureLetsItsHoldGo()
    {
        var fighter = new Fighter("male", 2);
        fighter.Tell("stunned");
        fighter.Play(20);
        Assert.Equal(("stunned", "none"), (fighter.Machine.StateOf("base"), fighter.Machine.StateOf("stance")));
        var (actual, alone) = (fighter.Pose(), fighter.Alone("base"));
        Assert.All(HumanoidClipList.Arms, bone => Assert.True(Same(actual, alone, fighter.Skeleton.Find(bone)), bone));
        fighter.Machine.SetBool("stunned", false);
        fighter.Play(1);
        Assert.Equal(("idle", "hold-staff"), (fighter.Machine.StateOf("base"), fighter.Machine.StateOf("stance")));
    }

    /// <summary>The fallen lie as the death's last frame leaves them, whatever else they are told; a stop ends any action but that.</summary>
    [Fact]
    public void TheFallenStayDown()
    {
        var fighter = new Fighter("female", 1);
        fighter.Tell("swing-two-handed");
        fighter.Play(10);
        fighter.Tell("dead");
        fighter.Play(70);
        foreach (var what in Actions.Concat(["stop", "hurt", "guard"]))
            fighter.Tell(what);
        fighter.Play(30);
        Assert.Equal("death", fighter.Machine.StateOf("action"));
        Assert.Equal(["swing-two-handed", "death"], fighter.Entered.Where(s => s is "death" || Actions.Contains(s)));
        var last = new PoseBuffer(fighter.Skeleton);
        new ClipBinding(HumanoidClipList.Clip("death"), fighter.Skeleton).Sample(1, last);
        var actual = fighter.Pose();
        Assert.All(HumanoidClipList.WholeBody, bone => Assert.True(Same(actual, last, fighter.Skeleton.Find(bone)), bone));

        var stopped = new Fighter("female");
        stopped.Tell("meditate");
        stopped.Play(10);
        stopped.Tell("stop");
        stopped.Play(1);
        Assert.Equal(["meditate", "none"], stopped.Entered);
    }

    /// <summary>
    /// Whoever is no longer dead gets up (GM5-92): from where the fall ends, not before it does, the whole body the clip's; and
    /// once on its feet the figure goes over into its weapon's hold.
    /// </summary>
    [Theory]
    [InlineData("male")]
    [InlineData("female")]
    public void TheRaisedGetUpFromWhereTheyLieIntoTheirHold(string sex)
    {
        var (fall, stands) = (HumanoidClipList.Of("death").Frames, HumanoidClipList.Of("rise").Markers.Single().Frame);
        for (var stance = 0; stance < Holds.Length; stance++)
            foreach (var raised in new[] { fall / 3, fall + 30 })
            {
                var fighter = new Fighter(sex, stance);
                fighter.Tell("dead");
                fighter.Play(raised);
                fighter.Machine.SetBool("dead", false);
                fighter.Play(Math.Max(0, fall - raised));
                Assert.Equal(["death"], fighter.Entered);
                fighter.Play(1);
                Assert.Equal(["death", "rise"], fighter.Entered);
                fighter.Play(7);
                for (var frame = 7; frame <= stands; frame++)
                {
                    var (actual, alone) = (fighter.Pose(), fighter.Alone("action"));
                    for (var n = 0; n < fighter.Skeleton.Count; n++)
                        if (alone.Set[n] != ChannelSet.None)
                            Assert.True(Same(actual, alone, n), $"over {Holds[stance]}, raised at {raised}, frame {frame}: {fighter.Skeleton[n].Name}");
                    Assert.Equal("rise", fighter.Machine.StateOf("action"));
                    fighter.Play(1);
                }
                Assert.Equal(["death", "rise", "none"], fighter.Entered);
                fighter.Play(15);
                Assert.Single(fighter.Machine.FadesOf("action").Entries);
                Assert.Equal((Holds[stance] ?? "none", "idle"), (fighter.Machine.StateOf("stance"), fighter.Machine.StateOf("base")));
            }
    }
}
