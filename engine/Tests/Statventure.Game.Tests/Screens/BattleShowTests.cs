using Statventure.Game.Data.Battles;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Battle;

namespace Statventure.Game.Tests;

/// <summary>The show's queue (GM5 step C4): beats one after another on its own clock, skipped, slowed and dropped at any moment, and when it rests.</summary>
public class BattleShowTests
{
    readonly StagePace _pace = new();
    readonly BattleShow _show;
    readonly List<string> _seen = [];
    int _rested;

    public BattleShowTests()
    {
        _show = new(_pace);
        _show.Cued += (beat, cue, skipped) => _seen.Add($"{beat.Fighter} {cue.Kind}{(skipped ? " at once" : "")}");
        _show.Rested += () => _rested++;
    }

    static BattleBeat Turn(string who)
    {
        var beat = new BattleBeat(BeatKind.Turn, who) { Opening = new TurnBegan(who, 5) };
        beat.Parts[0].Events.Add(beat.Opening);
        return beat;
    }

    static BattleBeat Drinks(string who) => new(BeatKind.Drink, who);

    // The seen since the last asking.
    string Seen()
    {
        var seen = string.Join(", ", _seen);
        _seen.Clear();
        return seen;
    }

    [Fact]
    public void BeatsFollowEachOtherAndTheRestOfAFrameGoesToTheNext()
    {
        Assert.False(_show.Busy);
        _show.Add([Turn("a"), Drinks("b")]);
        // Nothing before the first frame.
        Assert.Equal((true, "", null), (_show.Busy, Seen(), _show.Beat));
        _show.Advance(.1);
        Assert.Equal("a Begins, a Shows", Seen());
        // The turn takes .12 s; the drink shows 32 frames after it began.
        _show.Advance(.02 + 32 / 60.0 - .001);
        Assert.Equal(("b Begins", "b"), (Seen(), _show.Beat!.Fighter));
        _show.Advance(.002);
        Assert.Equal("b Shows", Seen());
        _show.Advance(.21);
        Assert.Equal((true, 0), (_show.Busy, _rested));
        _show.Advance(.01);
        Assert.Equal((false, 1, "", null), (_show.Busy, _rested, Seen(), _show.Beat));
        // At rest nothing happens, and it isn't told twice.
        _show.Advance(5);
        _show.Skip();
        _show.Clear();
        Assert.Equal((1, ""), (_rested, Seen()));

        // One long frame plays all of it, in order; what comes while it plays waits its turn.
        _show.Add([Drinks("a")]);
        _show.Advance(.01);
        _show.Add([Turn("b")]);
        _show.Advance(10);
        Assert.Equal(("a Begins, a Shows, b Begins, b Shows", 2, false), (Seen(), _rested, _show.Busy));
    }

    [Fact]
    public void SlowTakesHalfAsLongAgain()
    {
        _pace.Slow = true;
        _show.Add([Drinks("a")]);
        _show.Advance(32 / 60.0 * 1.5 - .001);
        Assert.Equal("a Begins", Seen());
        _show.Advance(.002);
        Assert.Equal("a Shows", Seen());
        _show.Advance(.22 * 1.5 - .003);
        Assert.True(_show.Busy);
        _show.Advance(.003);
        Assert.False(_show.Busy);
    }

    [Fact]
    public void WhatIsLeftIsShownAtOnceOrNotAtAllAtAnyMoment()
    {
        _show.Add([Drinks("a"), Turn("b")]);
        _show.Advance(.1);
        Assert.Equal("a Begins", Seen());
        // What was seen isn't seen again.
        _show.Skip();
        Assert.Equal(("a Shows at once, b Begins at once, b Shows at once", 1, false), (Seen(), _rested, _show.Busy));

        _show.Add([Drinks("a"), Turn("b")]);
        _show.Advance(.1);
        _show.Clear();
        Assert.Equal(("a Begins", 2, false), (Seen(), _rested, _show.Busy));
        _show.Advance(10);
        Assert.Equal("", Seen());
        // The next begins at its beginning.
        _show.Add([Drinks("c")]);
        _show.Advance(.5);
        Assert.Equal("c Begins", Seen());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhoeverHearsACueMaySkipOrDropTheRest(bool drop)
    {
        // As when the page closes, or the player speeds up, because of what they saw.
        _show.Cued += (beat, cue, _) =>
        {
            if (beat.Fighter != "a" || cue.Kind != CueKind.Shows)
                return;
            if (drop)
                _show.Clear();
            else
                _show.Skip();
        };
        _show.Add([Drinks("a"), Drinks("b")]);
        _show.Advance(10);
        Assert.Equal(drop ? "a Begins, a Shows" : "a Begins, a Shows, b Begins at once, b Shows at once", Seen());
        Assert.Equal((1, false), (_rested, _show.Busy));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ItGoesOnAlsoWhereNobodyListens(bool skipped)
    {
        var show = new BattleShow(_pace);
        show.Add([Turn("a"), Drinks("b")]);
        // (Elsewhere: one that stood still would do so for ever.)
        var played = Task.Run(() =>
        {
            if (skipped)
                show.Skip();
            else
                show.Advance(10);
        });
        Assert.Same(played, await Task.WhenAny(played, Task.Delay(5000)));
        Assert.False(show.Busy);
    }

    /// <summary>What comes next waits until whoever is raised stands, counted from the part of the beat in which they are seen to rise.</summary>
    [Theory]
    [InlineData(null, 1.94)]
    [InlineData(0, 2.76)]
    [InlineData(1, 3.72)]
    public void TheNextBeatWaitsForWhoeverRises(int? part, double over)
    {
        _show.Rising = who => who == "c" ? 2 : 0;
        // (Two arrows: seen .76 and 1.72 s after the first is drawn, the next beat .22 s later.)
        var shots = new BattleBeat(BeatKind.Attack, "a", "b") { Moves = new(WeaponHold.Bow, "bow") };
        shots.Parts.Add(new());
        if (part is { } raised)
            shots.Parts[raised].Events.Add(new RoseAgain("c", 5, new(CauseKind.Item, "x", "X")));
        _show.Add([shots, Turn("d")]);
        _show.Advance(over - .001);
        Assert.Equal("a", _show.Beat!.Fighter);
        _show.Advance(.002);
        Assert.Equal("d", _show.Beat!.Fighter);
    }

    /// <summary>A beat that has to wait begins at the very moment that is over, whatever the frames, and everything after it waits with it (GM5-195).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ABeatWaitsUntilItMayBegin(bool slow)
    {
        _pace.Slow = slow;
        // As the clip that holds somebody up, on the show's clock: it goes on once the show has.
        var home = 1.0;
        _show.Waits = beat => beat.Fighter == "b" ? home : 0;
        void Frame(double seconds)
        {
            _show.Advance(seconds / _pace.Rate);
            home = Math.Max(0, home - seconds);
        }
        _show.Add([Turn("a"), Drinks("b"), Turn("c")]);
        Frame(.5);
        Assert.Equal(("a Begins, a Shows", null, true, 0), (Seen(), _show.Beat?.Fighter, _show.Busy, _rested));
        Frame(.4999);
        // The page may stand still meanwhile.
        Frame(0);
        Assert.Equal("", Seen());
        // The rest of the frame is the beat's: the drink shows 32 frames after it began.
        Frame(.0001 + 32 / 60.0 - .001);
        Assert.Equal("b Begins", Seen());
        Frame(.002);
        Assert.Equal("b Shows", Seen());
        Frame(1);
        Assert.Equal(("c Begins, c Shows", 1, false), (Seen(), _rested, _show.Busy));

        // It is no pause: whoever is home before the beat before is over loses no time.
        home = .05;
        _show.Add([Turn("a"), Drinks("b")]);
        Frame(.12 + 32 / 60.0 - .001);
        Assert.Equal("a Begins, a Shows, b Begins", Seen());
        Frame(.002);
        Assert.Equal("b Shows", Seen());
        Frame(1);
        // Over with the frame, to a millionth of a second, it begins in it.
        _seen.Clear();
        (home, var frame) = (.1 + 5e-7, .1);
        _show.Add([Drinks("b")]);
        Frame(frame);
        Assert.Equal("b Begins", Seen());
        _show.Clear();
        (home, _rested) = (.1 + 1e-5, 0);
        _show.Add([Drinks("b")]);
        Frame(frame);
        Assert.Equal(("", 0), (Seen(), _rested));
        // One long frame has room for all of it, but not while nobody knows when it is over.
        home = double.PositiveInfinity;
        Frame(100);
        Assert.Equal("", Seen());
        home = 2;
        Frame(100);
        Assert.Equal(("b Begins, b Shows", 1), (Seen(), _rested));
    }

    /// <summary>What waits is shown at once or dropped like all that is left.</summary>
    [Fact]
    public void ABeatThatWaitsIsSkippedAndDroppedLikeAnyOther()
    {
        _show.Waits = _ => 5;
        _show.Add([Drinks("a"), Turn("b")]);
        _show.Advance(.1);
        Assert.Equal(("", true), (Seen(), _show.Busy));
        _show.Skip();
        Assert.Equal(("a Begins at once, a Shows at once, b Begins at once, b Shows at once", 1, false), (Seen(), _rested, _show.Busy));
        _show.Add([Drinks("a")]);
        _show.Advance(.1);
        _show.Clear();
        _show.Advance(10);
        Assert.Equal(("", 2, false), (Seen(), _rested, _show.Busy));
    }

    [Fact]
    public void WhoeverHearsItRestMayAddMore()
    {
        var more = 2;
        _show.Rested += () =>
        {
            if (more-- > 0)
                _show.Add([Turn("next")]);
        };
        _show.Add([Turn("a")]);
        _show.Skip();
        Assert.True(_show.Busy);
        _show.Skip();
        _show.Skip();
        Assert.Equal((3, false), (_rested, _show.Busy));
        Assert.Equal(6, _seen.Count);
    }

    [Fact]
    public void ShotsFlyTheWayToTheirFoeAndTheClipsSayWhenABlowLands()
    {
        var shot = new BattleBeat(BeatKind.Attack, "a", "b") { Moves = new(WeaponHold.Bow, "bow") };
        _show.Distance = beat => beat.Target == "b" ? 400 : 0;
        var cues = new List<Cue>();
        _show.Cued += (_, cue, _) => cues.Add(cue);
        _show.Add([shot]);
        _show.Skip();
        Assert.Equal(.28, cues.Single(cue => cue.Kind == CueKind.Flies).Lasts, 6);
        _show.Times = new([new("bow", [], [new("shoot", 1)])]);
        cues.Clear();
        _show.Add([shot]);
        _show.Skip();
        Assert.Equal(1, cues.Single(cue => cue.Kind == CueKind.Flies).At);
    }

    [Fact]
    public void WhoIsStillToComeIsKnownUntilTheirBeatBegins()
    {
        var beat = new BattleBeat(BeatKind.Loose);
        beat.Parts[0].Events.Add(new Summoned("wolf", "a", new(CauseKind.Item, "x", "X")));
        _show.Add([Turn("a"), beat]);
        Assert.True(_show.Brings("wolf") && !_show.Brings("a"));
        _show.Advance(.1);
        Assert.True(_show.Brings("wolf"));
        _show.Advance(.1);
        Assert.True(_show.Busy && !_show.Brings("wolf"));
    }
}
