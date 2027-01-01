using System.Numerics;
using System.Text.Json;
using Statventure.Animation;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Looks;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Battle;
using Statventure.Render3D;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// The stage's numbers (GM5 step C4) beside the old stage's (<c>Reference/old-game/battle-stage.json</c>: the old module run
/// with a clock of its own): where the fighters stand, how the camera sees the ground they stand on, what follows what in a
/// beat and how long it takes, what floats over whom, and how long the enemies wait.
/// </summary>
public class BattleStageNumbersTests
{
    static readonly OldGameReference Old = OldGameReference.Load("battle-stage");

    static IEnumerable<(JsonElement Input, JsonElement Output)> Cases(string rule) => Old.Cases.Where(c => c.Input.GetProperty("rule").GetString() == rule);

    static float[] Numbers(JsonElement list) => [.. list.EnumerateArray().Select(n => n.GetSingle())];

    // ---------- Places ----------

    [Fact]
    public void EveryoneStandsWhereTheOldStagePutThem()
    {
        var compared = 0;
        foreach (var (input, output) in Cases("places"))
            foreach (var (side, name) in new[] { (BattleSide.Party, "party"), (BattleSide.Enemies, "enemies") })
            {
                var places = BattlePlaces.Of(side, Numbers(input.GetProperty(name)), input.GetProperty("width").GetSingle(), input.GetProperty("height").GetSingle());
                var old = output.GetProperty(name).EnumerateArray().Select(Numbers).ToList();
                Assert.Equal(old.Count, places.Length);
                foreach (var (place, want) in places.Zip(old))
                {
                    float[] got = [place.Left, place.Top, place.Width, place.Height, place.Feet.X, place.Feet.Y, place.Scale, place.Depth];
                    Assert.True(got.Zip(want).All(pair => MathF.Abs(pair.First - pair.Second) < .01f), $"{input}: {string.Join(" ", got)}, the old stage {string.Join(" ", want)}");
                    compared++;
                }
            }
        Assert.True(compared > 1500, $"{compared} places compared");
    }

    /// <summary>GM5-87: how many of a side are a crowd, whose narrowest plates (the old sheet's 74 px) would lie over each other.</summary>
    [Theory]
    [InlineData(1500, 15)]
    [InlineData(1416, 15)]
    [InlineData(1256, 13)]
    [InlineData(1076, 11)]
    [InlineData(940, 9)]
    [InlineData(700, 9)]
    public void ACrowdBeginsWhereThePlatesWouldLieOverEachOther(float width, int from)
    {
        for (var count = 1; count <= 50; count++)
        {
            Assert.Equal((count, count >= from), (count, BattlePlaces.RoomOf(count, width) < BattlePlaces.Plate));
            if (count <= 8)
                continue;
            // The room is what the places have: the next one of the same row is two on.
            var places = BattlePlaces.Of(BattleSide.Enemies, [.. Enumerable.Repeat(1f, count)], width, 600);
            Assert.All(places.Zip(places.Skip(2)), pair => Assert.Equal(BattlePlaces.RoomOf(count, width), MathF.Abs(pair.First.Ground.X - pair.Second.Ground.X), .01f));
        }
    }

    /// <summary>
    /// Where those come to lie who fall beside a foe (GM5-176), for every number on both sides and every foe, all but the first of
    /// the party one after another: on the ground, the first three neither in each other nor under the feet of anybody at their place or of whoever comes to that foe next.
    /// </summary>
    [Theory]
    [InlineData(1500, 532)]
    [InlineData(1096, 400)]
    [InlineData(796, 340)]
    public void WhoeverFallsBesideAFoeLiesInNobodysWay(float width, float height)
    {
        const float Down = .27563736f;
        // Whether a body lies under somebody's feet or in another: along the stage from 1.4 m over its head to .7 m before its feet, in depth nearer than this, metres.
        bool In(BattlePlaces.Body body, Vector2 at, float left, float right, float within)
            => at.X + right > body.At.X - 1.4f * body.Metre && at.X - left < body.At.X + .7f * body.Metre && MathF.Abs(at.Y - body.At.Y) / body.Metre / Down < within;
        var (first, trodden, crossed, back, later, crowded) = (0, 0, 0, 0, 0, 0);
        for (var party = 2; party <= 8; party++)
            for (var enemies = 1; enemies <= 8; enemies++)
            {
                var heroes = BattlePlaces.Of(BattleSide.Party, [.. Enumerable.Repeat(1f, party)], width, height);
                var foes = BattlePlaces.Of(BattleSide.Enemies, [.. Enumerable.Repeat(1f, enemies)], width, height);
                foreach (var foe in foes)
                {
                    var stands = heroes.Select(hero => BattleStage.StandsAt(hero.Ground, hero.Scale, foe.Ground, 1.35f)).ToList();
                    List<BattlePlaces.Body> lying = [];
                    for (var i = 1; i < heroes.Length; i++)
                    {
                        var metre = BattleView.Metre * heroes[i].Scale;
                        var feet = heroes.Concat(foes).Select(place => place.Ground).Concat(stands.Where((_, k) => k == 0 || k > i)).ToList();
                        var spot = BattlePlaces.SpotOf(new(stands[i], 1, metre), lying, feet, height);
                        Assert.InRange(spot.Y, height * .47f, height * .9f);
                        Assert.InRange(stands[i].X - spot.X, -.01f, 2.21f * metre);
                        var body = new BattlePlaces.Body(spot, 1, metre);
                        var (under, others) = (feet.Any(at => In(body, at, .3f * metre, .3f * metre, .3f)), lying.Any(other => In(body, other.At, 1.4f * metre, .7f * metre, .5f)));
                        if (i <= 3)
                            (first, trodden, crossed) = (first + 1, trodden + (under ? 1 : 0), crossed + (others ? 1 : 0));
                        else
                            (later, crowded) = (later + 1, crowded + (under || others ? 1 : 0));
                        back += i <= 3 && stands[i].X - spot.X > metre ? 1 : 0;
                        lying.Add(body);
                    }
                }
            }
        Assert.Equal((648, 0, 0), (first, trodden, crossed));
        Assert.True(back <= 3, $"{back} of {first} lie further back");
        // From the fourth on there isn't always room.
        Assert.Equal(360, later);
        Assert.True(crowded <= 1, $"{crowded} of {later} lie in somebody or under somebody's feet");
        // An enemy falls the other way round. Up the stage first, down it where somebody lies or stands there; further where both are taken; back where that is too far; off the ground, where it is.
        const float Metre = 100, Near = .6f * Metre * Down;
        var alone = new BattlePlaces.Body(new(400, 380), -1, Metre);
        Vector2 Spot(IReadOnlyList<BattlePlaces.Body> bodies, params Vector2[] feet) => BattlePlaces.SpotOf(alone, bodies, feet, 532);
        void Same(Vector2 expected, Vector2 actual) => Assert.True(Vector2.Distance(expected, actual) < .01f, $"expected {expected}, is {actual}");
        Same(new(400, 380 - Near), Spot([]));
        var above = new BattlePlaces.Body(new(560, 375), -1, Metre);
        Same(new(400, 380 + Near + .2f * Metre * Down), Spot([above]));
        Same(new(400, 380 - Near), Spot([above with { At = new(640, 375) }]));
        Same(new(400, 380 + Near), Spot([], new Vector2(500, 360)));
        Same(new(400, 380 - Near), Spot([], new Vector2(280, 360)));
        Same(new(400, 380 - 5 * Near / 3), Spot([], new Vector2(500, 380 - Near * .8f), new Vector2(500, 380 + Near)));
        Same(new(400, 32.8f), BattlePlaces.SpotOf(new(new(400, 32.8f), 1, Metre), [], [], 40));
    }

    // ---------- The camera ----------

    [Theory]
    [InlineData(1416, 532)]
    [InlineData(796, 340)]
    public void AFigureOnTheGroundIsSeenWhereItsPlateStandsAndAsLargeAsTheOldOne(float width, float height)
    {
        var projection = BattleView.Camera().ViewProjection(width / height);
        Vector2 Seen(Vector3 point)
        {
            var clip = Vector4.Transform(point, projection);
            Assert.InRange(clip.Z / clip.W, 0, 1);
            return new((clip.X / clip.W + 1) / 2 * width, (clip.Y / clip.W + 1) / 2 * height);
        }
        foreach (var side in new[] { BattleSide.Party, BattleSide.Enemies })
            for (var count = 1; count <= 50; count++)
                foreach (var place in BattlePlaces.Of(side, [.. Enumerable.Repeat(1f, count)], width, height))
                {
                    var ground = BattleView.GroundAt(place.Ground, width, height);
                    Assert.Equal(0, ground.Y);
                    Assert.True(Vector2.Distance(place.Ground, Seen(ground)) < .02f);
                    Assert.True(Vector2.Distance(place.Ground, BattleView.SeenAt(ground, width, height)) < .02f);
                    // An average man, 1.84 m with his hair, is as high as the old drawn human.
                    var top = ground + new Vector3(0, 1.84f * BattleView.FigureScale(place.Scale, height), 0);
                    Assert.Equal(BattlePlaces.Figure.FeetY * place.Scale, place.Ground.Y - Seen(top).Y, BattlePlaces.Figure.FeetY * place.Scale * .005f);
                    Assert.True(Vector2.Distance(Seen(top), BattleView.SeenAt(top, width, height)) < .02f);
                }
    }

    [Fact]
    public void TheAverageManIsAsHighAsTheStageTakesHim()
    {
        using var data = new LiveViewData(shipped: true);
        double Height(LookHero look) => Portraits.HeightOf(Portraits.RestPoints(data.Data, look));
        Assert.Equal(BattleView.ManBody, Height(SheetHeroes.Look("human")), .001);
        Assert.Equal(1.84, Height(LookData.Read(data.Data).Presets["human-male-1"].Look), .005);
    }

    // ---------- Beats ----------

    static readonly string Family = Path.Combine(RaceOracle.Engine, "Assets", "Models", "humanoid");

    [Fact]
    public void TheMarkersTheBeatsWaitForAreTheGamesClips()
    {
        var clips = AnimationClip.AllOf(NewerClips.Library);
        var times = new BeatTimes();
        foreach (var (clip, marker) in BeatTimes.Waited)
            Assert.Equal((clip, marker, clips.Single(c => c.Name == clip).Events.First(e => e.Name == marker).Time), (clip, marker, times.At(clip, marker)));
        // Another library's own.
        var slow = new AnimationClip("swing", clips.Single(c => c.Name == "swing").Tracks, [new("hit", .7), new("other", .1)]);
        Assert.Equal(.7, new BeatTimes([slow]).At("swing", "hit"));
        Assert.Equal(times.At("bow", "shoot"), new BeatTimes([slow]).At("bow", "shoot"));
    }

    /// <summary>The beat of the port that does what the old one of this name did.</summary>
    static BattleBeat Beat(string name)
    {
        var item = new Cause(CauseKind.Item, "x", "X");
        Weapon weapon = new("Sword", "melee", 1, null), bow = new("Bow", "ranged", 2, null);
        WeaponMoves swing = new(WeaponHold.OneHanded, "swing"), shoot = new(WeaponHold.Bow, "bow");
        BattleBeat Attack(WeaponMoves moves, params BattleEvent[] blows)
        {
            var beat = new BattleBeat(BeatKind.Attack, "player", "foe") { Moves = moves };
            beat.Parts.Clear();
            beat.Parts.AddRange(blows.Select(blow => new BeatPart(blow)));
            return beat;
        }
        BattleBeat Of(BeatKind kind, BattleEvent opening)
        {
            var beat = new BattleBeat(kind, "player") { Opening = opening };
            beat.Parts[0].Events.Add(opening);
            return beat;
        }
        return name switch
        {
            "turn" or "turn-friend" or "turn-foe" => Of(BeatKind.Turn, new TurnBegan("player", 5)),
            "strike" or "strike-critical" or "strike-kills" => Attack(swing, new StrikeLanded("player", "foe", weapon, false, false)),
            "strike-missed" => Attack(swing, new StrikeMissed("player", "foe", weapon, false)),
            "strike-off-hand" => Attack(swing, new StrikeLanded("player", "foe", weapon, true, false)),
            "shot" or "shot-far" => Attack(shoot, new StrikeLanded("player", "foe", bow, false, false)),
            "potion" => Of(BeatKind.Drink, new ItemUsed("player", null, item, 4)),
            "item" => Of(BeatKind.Item, new ItemUsed("player", "foe", item, 4)),
            "guard" => Of(BeatKind.Stance, new StanceTaken("player", Stance.Guard, 3)),
            "evade" => Of(BeatKind.Stance, new StanceTaken("player", Stance.Evade, 3)),
            "meditate" => Of(BeatKind.Meditate, new Meditated("player", 1)),
            "skill" => Of(BeatKind.Skill, new SkillUsed("player", null, item, 3)),
            "run-fails" => Of(BeatKind.Stumble, new EscapeTried("player", 40, false, 4)),
            "run" => Of(BeatKind.Flight, new EscapeTried("player", 40, true, 4)),
            "stunned" => Of(BeatKind.Loose, new TurnLost("foe")),
            "risen" => Of(BeatKind.Loose, new RoseAgain("friend", 5, item)),
            _ => Of(BeatKind.Finish, new BattleEnded(BattleOutcome.Victory, 0, 0)),
        };
    }

    /// <summary>
    /// What an action does is seen when its clip says so, not at the old stage's guess for its drawn figure; the result's
    /// window waits at the end. All that follows takes what it took.
    /// </summary>
    static readonly Dictionary<string, double> SeenAfter = new()
    {
        ["strike"] = 18 + 17, ["strike-critical"] = 18 + 17, ["strike-kills"] = 18 + 17, ["strike-missed"] = 18 + 17, ["strike-off-hand"] = 18 + 13,
        ["shot"] = 36, ["shot-far"] = 36, ["potion"] = 32, ["item"] = 23, ["guard"] = 9, ["evade"] = 19, ["meditate"] = 42, ["skill"] = 17,
    };

    static readonly Dictionary<string, double> OldSeenAfter = new()
    {
        ["strike"] = 400, ["strike-critical"] = 400, ["strike-kills"] = 400, ["strike-missed"] = 400, ["strike-off-hand"] = 400, ["shot"] = 240, ["shot-far"] = 240,
        ["potion"] = 560, ["item"] = 360, ["guard"] = 300, ["evade"] = 300, ["meditate"] = 520, ["skill"] = 340,
    };

    [Fact]
    public void WhatFollowsAnActionTakesWhatItTookOnTheOldStage()
    {
        var times = new BeatTimes();
        List<Cue> cues = [];
        foreach (var (input, output) in Cases("beats").Where(c => c.Input.GetProperty("beats").GetArrayLength() == 1 && c.Input.GetProperty("settings").ToString() == "{}"))
        {
            var name = input.GetProperty("beats")[0].GetString()!;
            var old = output.GetProperty("idle").GetDouble() / 1000;
            if (name is "victory" or "defeat" or "escaped")
            {
                Assert.Equal(.4, old);
                Assert.Equal(1.2, times.Of(Beat(name), 0, cues));
                continue;
            }
            var flown = output.GetProperty("seen").EnumerateArray().Where(e => name.StartsWith("shot") && e.GetProperty("at").GetDouble() == 240).Select(e => e.GetProperty("ms").GetDouble() / 1000).FirstOrDefault();
            // The way the old arrow flew, from its flight.
            var distance = flown > 0 ? (flown - .16) / .0003 : 0;
            var over = times.Of(Beat(name), distance, cues);
            Assert.Equal((name, Math.Round(old - OldSeenAfter.GetValueOrDefault(name) / 1000, 3)), (name, Math.Round(over - SeenAfter.GetValueOrDefault(name) / 60, 3)));
            var shows = cues.Single(cue => cue.Kind == CueKind.Shows);
            var first = output.GetProperty("seen").EnumerateArray().Where(e => e.GetProperty("what").GetString() is "float").Select(e => e.GetProperty("at").GetDouble() / 1000).FirstOrDefault(double.NaN);
            if (!double.IsNaN(first))
                Assert.Equal((name, Math.Round(first - OldSeenAfter.GetValueOrDefault(name) / 1000, 3)), (name, Math.Round(shows.At - SeenAfter.GetValueOrDefault(name) / 60, 3)));
        }
        Assert.Equal(.38, BeatTimes.FlightOf(5000));
    }

    [Fact]
    public void AnAttackOfTwoBlowsGoesToItsFoeOnce()
    {
        Weapon sword = new("Sword", "melee", 1, null);
        var beat = new BattleBeat(BeatKind.Attack, "player", "foe") { Moves = new(WeaponHold.OneHanded, "stab") };
        beat.Parts[0].Struck(new StrikeLanded("player", "foe", sword, false, false));
        beat.Parts.Add(new(new StrikeMissed("player", "foe", sword, true)));
        List<Cue> cues = [new(9, CueKind.Flies)];
        var over = new BeatTimes().Of(beat, 300, cues);
        Assert.Equal([(CueKind.Begins, 0, 0), (CueKind.Strikes, 0, 18), (CueKind.Shows, 0, 27), (CueKind.Strikes, 1, 39), (CueKind.Shows, 1, 52), (CueKind.Returns, 0, 64)],
            cues.Select(cue => (cue.Kind, cue.Part, (int)Math.Round(cue.At * 60))));
        Assert.Equal(70, over * 60, 6);

        // Two crossbows: from where it stands, the second bolt after the first has struck.
        var shots = beat with { Moves = new(WeaponHold.Crossbow, "crossbow") };
        over = new BeatTimes().Of(shots, 200, cues);
        Assert.Equal([(CueKind.Begins, 0, 0), (CueKind.Strikes, 0, 0), (CueKind.Flies, 0, 433), (CueKind.Shows, 0, 653), (CueKind.Strikes, 1, 853), (CueKind.Flies, 1, 1287), (CueKind.Shows, 1, 1507)],
            cues.Select(cue => (cue.Kind, cue.Part, (int)Math.Round(cue.At * 1000))));
        Assert.All(cues.Where(cue => cue.Kind == CueKind.Flies), cue => Assert.Equal(.22, cue.Lasts, 6));
        Assert.Equal(1.727, over, 3);
    }

    [Fact]
    public void WhatNobodySeesTakesNoTime()
    {
        var item = new Cause(CauseKind.Item, "x", "X");
        double Takes(BattleEvent e)
        {
            var beat = new BattleBeat(BeatKind.Loose);
            beat.Parts[0].Events.Add(e);
            return new BeatTimes().Of(beat, 0, []);
        }
        foreach (var seen in new BattleEvent[] { new HpLost("a", 3, 0, null, item, null), new HpRestored("a", 3, item, null), new Fell("a", null), new RoseAgain("a", 3, item), new Summoned("a", "b", item),
            new WentHome("a"), new TurnLost("a"), new ManaRestored("a", 3, item), new LossAwaits("a", 1, ActionPointLoss.Roots, item) })
            Assert.Equal((seen, .16), (seen, Takes(seen)));
        foreach (var unseen in new BattleEvent[] { new BattleBegan(), new HpLost("a", 0, 3, null, item, null), new Charged("a", 1, 3, item), new ActionPointsLost("a", 1, ActionPointLoss.Roots), new LossAwaits("a", 1, ActionPointLoss.Traps, item) })
            Assert.Equal((unseen, 0.0), (unseen, Takes(unseen)));
    }

    [Fact]
    public void WhatComesNextWaitsForWhoeverGetsUp()
    {
        var item = new Cause(CauseKind.Item, "x", "X");
        // How long the beat of this event takes, with somebody who takes so long to stand.
        double Takes(double rising, BattleEvent e, BeatKind kind = BeatKind.Loose)
        {
            var asked = new List<string>();
            var show = new BattleShow(new StagePace()) { Rising = fighter => { asked.Add(fighter); return rising; } };
            var beat = new BattleBeat(kind, "b");
            beat.Parts[0].Events.Add(e);
            show.Add([beat]);
            show.Add([new BattleBeat(BeatKind.Loose) { Opening = new TurnBegan("b", 5) }]);
            show.Advance(.001);
            Assert.Equal(e is RoseAgain rose ? [rose.Fighter] : [], asked);
            for (var i = 1; i < 600; i++)
            {
                if (show.Beat != beat)
                    return i * .01;
                show.Advance(.01);
            }
            return double.NaN;
        }
        var rose = new RoseAgain("a", 3, item);
        Assert.Equal(.16, Takes(0, rose), .02);
        // From when they are seen to be raised: an item is used first.
        Assert.Equal(23 / 60.0 + 1.07, Takes(1.07, rose, BeatKind.Item), .02);
        Assert.Equal(1.07, Takes(1.07, rose), .02);
        Assert.Equal(.16, Takes(.1, rose), .02);
        Assert.Equal(.16, Takes(1.07, new HpRestored("a", 3, item, null)), .02);
    }

    // ---------- What floats ----------

    [Fact]
    public void WhatFloatsSaysWhatTheOldStageSaid()
    {
        var item = new Cause(CauseKind.Item, "x", "X");
        Weapon sword = new("Sword", "melee", 1, null);
        List<string> Old(string beat) => [.. Cases("beats").First(c => c.Input.GetProperty("beats")[0].GetString() == beat).Output.GetProperty("seen").EnumerateArray()
            .Where(e => e.GetProperty("what").GetString() == "float").Select(e => $"{e.GetProperty("text").GetString()} {e.GetProperty("kind").GetString()}")];
        string Said(BattleEvent e, bool critical = false, bool party = true) => StageSign.Of(e, critical, party) is { } sign ? $"{sign.Text} {sign.Look}" : "";

        Assert.Equal(string.Join(", ", Old("strike")), string.Join(", ", new[] { Said(new HpLost("foe", 20, 5, "fire", item, "player")) }));
        Assert.Equal(string.Join(", ", Old("strike-critical")), string.Join(", ", new[] { Said(new HpLost("player", 40, 0, null, item, "foe"), critical: true) }));
        Assert.Equal(string.Join(", ", Old("strike-missed")), string.Join(", ", new[] { Said(new StrikeMissed("player", "far", sword, false)) }));
        Assert.Equal(string.Join(", ", Old("potion")), string.Join(", ", new[] { Said(new HpRestored("player", 30, item, null)), Said(new ManaRestored("player", 30, item)) }));
        Assert.Equal(string.Join(", ", Old("meditate")), string.Join(", ", new[] { Said(new ManaRestored("player", 30, item)) }));
        Assert.Equal(string.Join(", ", Old("stunned")), string.Join(", ", new[] { Said(new TurnLost("foe")) }));
        Assert.Equal(string.Join(", ", Old("risen")), string.Join(", ", new[] { Said(new RoseAgain("friend", 9, item)) }));
        Assert.Equal("Rooted debuff", Said(new LossAwaits("foe", 1, ActionPointLoss.Roots, item)));
        Assert.Equal("", Said(new ManaRestored("foe", 30, item), party: false));
        Assert.Equal("", Said(new HpLost("foe", 0, 12, null, item, null)));
        // Over whom.
        Assert.Equal("far", StageSign.Of(new StrikeMissed("player", "far", sword, false))!.Value.Fighter);
        Assert.Equal("foe", StageSign.Of(new HpLost("foe", 20, 0, null, item, "player"))!.Value.Fighter);
    }

    // ---------- The pace ----------

    [Fact]
    public void WhoActsByItselfWaitsAsLongAsOnTheOldStage()
    {
        foreach (var (input, output) in Cases("delays"))
        {
            var settings = input.GetProperty("settings");
            string? Set(string name) => settings.TryGetProperty(name, out var value) ? value.ToString() : null;
            var pace = new StagePace { Slow = Set("battlePace") == "slow", Still = Set("combatAnimations") == "False", Fast = Set("battleSpeed") == "instant" };
            Assert.Equal((input.ToString(), output.GetDouble()), (input.ToString(), pace.Pause(input.GetProperty("first").GetBoolean(), shown: true)));
        }
        // Behind the sheet nothing is played: as without animations.
        Assert.Equal(650, new StagePace().Pause(true, shown: false));
        Assert.Equal(650, new StagePace().Pause(false, shown: false));
        // "Slow" makes everything last half as long again.
        foreach (var beat in new[] { "strike-off-hand", "guard", "run" })
        {
            double Idle(string settings) => Cases("beats").First(c => c.Input.GetProperty("beats")[0].GetString() == beat && c.Input.GetProperty("settings").ToString() == settings).Output.GetProperty("idle").GetDouble();
            Assert.Equal(Idle("{}"), Idle("""{"battlePace":"slow"}""") * new StagePace { Slow = true }.Rate, 6);
        }
        Assert.Equal(1, new StagePace().Rate);
    }

    // ---------- What the rules report, as beats ----------

    /// <summary>The beats of what was reported, a word for each: what is done, by whom, on whom, and the events of each part.</summary>
    static List<string> Told(Battle battle, params BattleEvent[] events) => Told(battle, false, events);

    static List<string> Told(Battle battle, bool rises, params BattleEvent[] events) => [.. BattleBeat.Of(battle, events, rises: rises).Select(beat =>
        $"{beat.Kind} {beat.Fighter}>{beat.Target}: {string.Join(" | ", beat.Parts.Select(part => string.Join(" ", part.Events.Select(e => e.GetType().Name))))}")];

    internal static Battle Fight()
    {
        var rules = new BattleRules(ItemRulesTests.Rules, Statventure.Game.Data.Actors.SheetContext.Plain);
        return new(rules, [new("player", "You", BattleSide.Party, Enemy(1, "x").Sheet), Enemy(1, "Bandit"), Enemy(2, "Archer")], () => .5);
    }

    [Fact]
    public void EachActionIsABeatWithWhatCameOfIt()
    {
        var battle = Fight();
        var item = new Cause(CauseKind.Item, "x", "X");
        Weapon sword = new("Sword", "melee", 1, null);
        BattleEvent Hit(string by, string who) => new HpLost(who, 3, 0, null, item, by);
        BattleEvent Landed(string by, string who, bool second = false) => new StrikeLanded(by, who, sword, second, false);

        // Two blows of one attack are two parts; what comes before the first belongs to it.
        Assert.Equal(["Attack player>enemy-1: AttackBegan PowerReleased StrikeLanded HpLost | StrikeMissed AttackReadied"],
            Told(battle, new AttackBegan("player", "enemy-1", 3), new PowerReleased("player", 5, item), Landed("player", "enemy-1"), Hit("player", "enemy-1"), new StrikeMissed("player", "enemy-1", sword, true), new AttackReadied("enemy-1", 5, item)));
        // An answer strikes on its own, and so does what goes on after it, or at another foe.
        Assert.Equal(["Attack player>enemy-1: AttackBegan StrikeLanded HpLost", "Attack enemy-1>player: StrikeLanded HpLost", "Attack player>enemy-1: StrikeLanded", "Attack player>enemy-2: StrikeLanded Fell"],
            Told(battle, new AttackBegan("player", "enemy-1", 3), Landed("player", "enemy-1"), Hit("player", "enemy-1"), Landed("enemy-1", "player"), Hit("enemy-1", "player"), Landed("player", "enemy-1", true), Landed("player", "enemy-2"), new Fell("enemy-2", "player")));
        // After a turn's end nothing is anybody's; each turn lost stands alone.
        Assert.Equal(["Loose >: HpLost EffectEnded TurnLost", "Loose >: TurnLost", "Loose >: HpLost", "Turn player>: TurnBegan ActionPointsLost"],
            Told(battle, new TurnEnded("player"), Hit("enemy-1", "enemy-1"), new EffectEnded("enemy-1", new("k", "K", new BattleEffect.Stun())), new TurnLost("enemy-1"), new TurnLost("enemy-2"), Hit("enemy-1", "player"),
                new TurnBegan("player", 5), new ActionPointsLost("player", 1, ActionPointLoss.Roots)));
        Assert.Equal(["Skill player>enemy-1: SkillUsed DieRolled", "Stance player>: StanceTaken EffectBegan", "Meditate player>: Meditated ManaRestored", "Stumble player>: EscapeTried", "Flight player>: EscapeTried", "Finish >: BattleEnded WonAlone"],
            Told(battle, new SkillUsed("player", "enemy-1", item, 3), new DieRolled("player", 1, 6, item), new StanceTaken("player", Stance.Guard, 3), new EffectBegan("player", new("g", "G", new BattleEffect.Stanced(Stance.Guard))),
                new Meditated("player", 1), new ManaRestored("player", 5, item), new EscapeTried("player", 5, false, 1), new EscapeTried("player", 5, true, 1), new BattleEnded(BattleOutcome.Escaped, 0, 0), new WonAlone("player")));
        // A stance somebody has already is nobody's action and takes no time (GM5-201); the blow before it is over, and it says so if a turn is.
        BattleEvent[] again = [new AttackBegan("player", "enemy-1", 3), new StanceTaken("player", Stance.Evade, 0) { Again = true }, new TurnEnded("player"), new StanceTaken("enemy-1", Stance.Guard, 3) { Again = true }, new AttackBegan("enemy-1", "player", 0)];
        Assert.Equal(["Attack player>enemy-1: AttackBegan", "Loose >: StanceTaken", "Loose >: StanceTaken", "Attack enemy-1>player: AttackBegan"], Told(battle, again));
        Assert.Equal([(false, 0.0), (true, 0)], BattleBeat.Of(battle, again)[1..3].Select(beat => (beat.TurnOver, new BeatTimes().Of(beat, 200, []))));
        // Raised in the breath they fell in: seen to get up, they fall first; only they, and only if they fell before.
        BattleEvent[] kindled = [new TurnEnded("enemy-1"), Hit("enemy-1", "player"), new Fell("player", null), new PlumeKindled("player", "player", item), new RoseAgain("player", 5, item), new HpRestored("player", 3, item, null), new TurnBegan("player", 5)];
        Assert.Equal(["Loose >: HpLost Fell PlumeKindled RoseAgain HpRestored", "Turn player>: TurnBegan"], Told(battle, kindled));
        Assert.Equal(["Loose >: HpLost Fell PlumeKindled", "Loose >: RoseAgain HpRestored", "Turn player>: TurnBegan"], Told(battle, true, kindled));
        Assert.Equal(["Loose >: Fell RoseAgain Fell"], Told(battle, true, new Fell("enemy-1", null), new RoseAgain("player", 5, item), new Fell("player", null)));
        Assert.Equal(["Attack player>enemy-1: StrikeLanded Fell | StrikeMissed", "Loose >: RoseAgain"], Told(battle, true, Landed("player", "enemy-1"), new Fell("player", null), new StrikeMissed("player", "enemy-1", sword, true), new RoseAgain("player", 5, item)));
        // Whatever follows a turn's end in the same breath, though the action before was open.
        Assert.Equal(["Attack player>enemy-1: AttackBegan", "Loose >: HpLost"], Told(battle, new AttackBegan("player", "enemy-1", 3), new TurnEnded("player"), Hit("enemy-1", "player")));
        // The first beat after it says so, whatever it is.
        Assert.Equal([false, true, false, true], BattleBeat.Of(battle, [new AttackBegan("player", "enemy-1", 3), new TurnEnded("player"), new TurnLost("enemy-1"), new TurnBegan("enemy-2", 5), new TurnEnded("enemy-2"), new BattleEnded(BattleOutcome.Defeat, 0, 0)]).Select(beat => beat.TurnOver));
    }

    [Fact]
    public void APotionIsDrunkByWhoeverUsesItAndAnythingElseUsed()
    {
        var battle = Fight();
        string Kind(string id, string? target) => Told(battle, new ItemUsed("player", target, new Cause(CauseKind.Item, id, id), 4)).Single();
        Assert.Equal("Drink player>: ItemUsed", Kind(Health, null));
        Assert.Equal("Drink player>player: ItemUsed", Kind(Barkskin, "player"));
        Assert.Equal("Item player>enemy-1: ItemUsed", Kind(Health, "enemy-1"));
        Assert.Equal("Item player>enemy-1: ItemUsed", Kind(Viper, "enemy-1"));
        Assert.Equal("Item player>: ItemUsed", Kind(Trap, null));
    }

    [Fact]
    public void APoisonIsThrownAtWhomeverItStrikes()
    {
        var battle = Fight();
        BattleBeat Uses(string id, string? target, params BattleEvent[] then) => BattleBeat.Of(battle, [new ItemUsed("player", target, new Cause(CauseKind.Item, id, id), 4), .. then]).Single();
        var (item, poison) = (new Cause(CauseKind.Item, "x", "X"), new TimedEffect("item:x", "Poison", new BattleEffect.Poison(3, 4)));
        Assert.Equal([true, true, false, false, false], new[] { Uses(Viper, "enemy-1"), Uses("consumable-plague-bomb", null), Uses(Health, "enemy-1"), Uses(Trap, null), Uses("consumable-of-a-mod-that-is-gone", "enemy-1") }.Select(beat => beat.Thrown));
        // One for everybody goes to the middle one of those it does some harm, or would have; whoever threw it isn't one.
        var all = Uses("consumable-plague-bomb", null, new HpLost("player", 1, 0, null, item, null), new EffectBegan("enemy-1", poison), new HpLost("enemy-1", 3, 0, null, item, "player"), new EffectRefused("enemy-2", poison, item), new ManaLost("a", 1, item, null),
            new LossAwaits("b", 1, ActionPointLoss.Roots, item), new LossRefused("c", ActionPointLoss.Roots, item), new HpRestored("d", 1, item, null));
        Assert.Equal(["enemy-1", "enemy-2", "a", "b", "c"], all.StruckBy(0));
        Assert.Equal(("a", "enemy-1", null), (all.Aim, Uses(Viper, "enemy-1", new EffectBegan("enemy-2", poison)).Aim, Uses("consumable-plague-bomb", null).Aim));

        // It leaves the hand as an item is used, flies as a shot does and is seen as it breaks.
        List<Cue> cues = [];
        var over = new BeatTimes().Of(all, 200, cues);
        Assert.Equal([(CueKind.Begins, 0, 0), (CueKind.Flies, 23, 13.2), (CueKind.Shows, 36.2, 0)], cues.Select(cue => (cue.Kind, Math.Round(cue.At * 60, 3), Math.Round(cue.Lasts * 60, 3))));
        List<Cue> used = [];
        Assert.Equal(over - .22, new BeatTimes().Of(Uses(Health, "enemy-1"), 200, used), 6);
        Assert.Equal([(CueKind.Begins, 0), (CueKind.Shows, 23)], used.Select(cue => (cue.Kind, (int)Math.Round(cue.At * 60))));
    }

    [Fact]
    public void AFighterStrikesAsItsWeaponIsHeld()
    {
        var battle = Fight();
        var enemy = battle.Find("enemy-1")!;
        WeaponMoves Moves() => BattleBeat.Of(battle, [new AttackBegan("enemy-1", "player", 3)]).Single().Moves!;
        Assert.Equal(WeaponHold.Unarmed, Moves().Hold);
        void Holds(string? weapon, string? second = null) =>
            enemy.Sheet = enemy.Sheet with { Gear = new() { Items = [.. new[] { weapon, second }.OfType<string>()], Equipment = new() { PrimaryHand = weapon, OffHand = second } } };
        Holds(Sword);
        Assert.Equal((WeaponHold.OneHanded, "swing"), (Moves().Hold, Moves().Attack));
        Assert.False(BattleBeat.Of(battle, [new AttackBegan("enemy-1", "player", 3)]).Single().Ranged);
        const string spear = "weapon-forged-spear-30-hflum-rtiro-rtpin-s2", bow = "weapon-forged-longbow-30-rtrei-bboak-elelv-s0";
        Holds(spear);
        Assert.Equal(WeaponHold.TwoHanded, Moves().Hold);
        Assert.Equal("swing-two-handed", Moves().Attack);
        Assert.Equal(new WeaponMoves(WeaponHold.TwoHanded, WeaponMoves.BothHandsThrust), BattleBeat.Of(battle, [new AttackBegan("enemy-1", "player", 3)], thrusts: true).Single().Moves);
        Holds(spear, Sword);
        Assert.Equal(WeaponHold.OneHanded, Moves().Hold);
        Holds(bow);
        Assert.Equal(WeaponHold.Bow, Moves().Hold);
        Assert.True(BattleBeat.Of(battle, [new AttackBegan("enemy-1", "player", 3)]).Single().Ranged);
    }
}
