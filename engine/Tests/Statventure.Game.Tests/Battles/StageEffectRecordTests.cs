using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Battles;
using Statventure.Records;
using Statventure.Render3D;

namespace Statventure.Game.Tests;

/// <summary>What is seen of blows, statuses, reactions and falls as data (GM5 step D1): the game's own entries and what the records refuse.</summary>
public partial class StageEffectRecordTests
{
    static readonly string Folder = Path.Combine(RaceOracle.Engine, "Assets", "Data", "data", "battle");

    internal static Dictionary<string, T> Read<T>(string folder) where T : notnull =>
        Directory.GetFiles(Path.Combine(Folder, folder), "*.json").ToDictionary(file => Path.GetFileNameWithoutExtension(file), file => RecordSerializer.FromJson<T>(File.ReadAllBytes(file)));

    static string[] Problems(object record) => [.. RecordChecks.Check(record).Select(problem => problem.ToString())];

    [Fact]
    public void TheGamesEntriesAreForMomentsThatAreThereWithDrawingsAndColoursThatAre()
    {
        var drawings = Read<StageDrawing>("stage-drawings");
        Assert.All(drawings, drawing => Assert.Empty(Problems(drawing.Value)));
        var elements = BattleElementsRecordTests.Game;
        var effects = Read<StageEffect>("stage-effects");
        foreach (var (name, effect) in effects)
        {
            Assert.True(Problems(effect).Length == 0, $"{name}: {string.Join("; ", Problems(effect))}");
            foreach (var (drawing, colours) in effect.Parts.OfType<StagePart.Drawn>().Select(part => (part.Drawing, part.Colours)).Concat(effect.Icon is { } icon ? [(icon.Drawing, icon.Colours)] : []))
                Assert.Equal(drawings[drawing].Pictures.SelectMany(picture => picture.Shapes).Select(shape => shape.Colour).Distinct().Order(), colours.Keys.Order());
            // What is shown without movement is there, and what lasts comes again.
            Assert.True(effect.StillFor > 0 != effect.Repeats > 0, name);
            var moment = Moment.Match(name);
            var (status, stack, acts, reaction) = (moment.Groups["status"].Value, moment.Groups["stack"].Value, moment.Groups["acts"].Success, moment.Groups["reaction"].Value);
            Assert.Equal(name == "lies" || ActsThatLast.Contains(name) || status != "" && !acts, effect.Repeats > 0);
            Assert.Equal(status != "" && !acts && stack == "", effect.Icon is not null);
            if (status != "")
                Assert.True(elements.Statuses.TryGetValue(status, out var kind) && (stack == "" || int.Parse(stack, CultureInfo.InvariantCulture) <= kind.MostStacks), name);
            // A reaction is over before the next blow asks to be seen.
            if (reaction != "")
                Assert.True(elements.Reactions.ContainsKey(reaction) && effect.Parts.Max(part => Over(part, drawings)) < 1.5, name);
        }
        // Every status has its look, one that hurts, heals or costs something at a turn is seen to, and each further stack; every reaction has its own.
        string[] of = [.. elements.Statuses.SelectMany(status => new[] { $"status-{status.Key}" }.Concat(Enumerable.Range(2, status.Value.MostStacks - 1).Select(stack => $"status-{status.Key}-{stack}"))
            .Concat(status.Value is { EachTurn: not BattleStatus.Nothing } or { MaxHpLossPercent: > 0 } or { ActionPoints: > 0 } or { Stuns: true } ? [$"status-{status.Key}-acts"] : [])),
            .. elements.Reactions.Keys.Select(id => $"reaction-{id}")];
        Assert.Equal(of.Concat(["critical", "fades", "fall", "hit", "lies", "miss", "rises"]).Concat(Acts).Order(StringComparer.Ordinal), effects.Keys.Order(StringComparer.Ordinal));
        Assert.Equal((13, 12), (elements.Statuses.Count, elements.Reactions.Count));
        // No drawing lies there that nothing shows.
        Assert.Equal(effects.Values.SelectMany(effect => effect.Parts.OfType<StagePart.Drawn>().Select(part => part.Drawing).Concat(effect.Icon is { } icon ? [icon.Drawing] : [])).Distinct().Order(StringComparer.Ordinal), drawings.Keys.Order(StringComparer.Ordinal));
    }

    [GeneratedRegex("^(status-(?<status>[a-z-]+?)(-(?<stack>[2-9]))?(?<acts>-acts)?|reaction-(?<reaction>.+))$")]
    private static partial Regex Moment { get; }

    // When nothing more is seen of a part, seconds after its effect began.
    static double Over(StagePart part, Dictionary<string, StageDrawing> drawings) => part.At + part switch
    {
        StagePart.Drawn drawn => drawn.Runs * drawings[drawn.Drawing].Pictures.Count,
        StagePart.Sparks sparks => sparks.Lasts + sparks.Effect!.Life.Max,
        _ => part.Runs,
    };

    /// <summary>
    /// What repeats goes on where it left off: a drawing that is seen then was seen as it is there each time and is at the same place in
    /// its pictures at both ends, a colour is the same. What isn't is its beginning, over by then (a trap's dust isn't blown up again
    /// as it waits), and doesn't stand there either where nothing moves.
    /// </summary>
    [Fact]
    public void WhatRepeatsGoesOnWithoutAJumpAndItsBeginningIsSeenOnce()
    {
        var drawings = Read<StageDrawing>("stage-drawings");
        var repeats = Read<StageEffect>("stage-effects").Where(effect => effect.Value.Repeats > 0).ToList();
        Assert.True(repeats.Count > 20);
        const double hair = 1e-6;
        foreach (var (name, effect) in repeats)
        {
            var (from, to) = (effect.RepeatsFrom, effect.Repeats);
            Assert.True(effect.StillAt >= from - hair && effect.StillAt < to, $"{name} stands still at {effect.StillAt}: what repeats is seen from {from} to {to}");
            // (Particles come and go by themselves.)
            foreach (var (part, i) in effect.Parts.Select((part, i) => (part, i)).Where(one => one.part is not StagePart.Sparks))
            {
                var over = Over(part, drawings);
                // Its beginning; or seen for a moment, each time around.
                if (over <= from + hair || part.At >= from - hair && over <= to + hair)
                    continue;
                Assert.True(part.At <= from + hair && over >= to - hair, $"{name}, part {i}: seen from {part.At} to {over}, what repeats from {from} to {to}");
                if (part is StagePart.Drawn drawn)
                {
                    var round = drawn.Every * drawings[drawn.Drawing].Pictures.Count;
                    Assert.True(Math.Abs(Math.IEEERemainder(to - from, round)) < hair, $"{name}, part {i}: a round of its pictures takes {round}, what repeats {to - from}");
                    if (part.At < from - hair)
                        Assert.True(drawn.Grows == 1 && drawn.Moves == Vector3.Zero, $"{name}, part {i} grows or moves on");
                }
                else if (part.At < from - hair && part is StagePart.Tint tint)
                    Assert.True(tint.Eases == 0, $"{name}, part {i} comes and goes");
            }
        }
    }

    static readonly ParticleEffect Dust = new()
    {
        Shape = new ParticleShape.Disc(), StartColor = "#ffffff", EndColor = "#ffffff", Life = 1, Size = 1, Speed = 1, Spawn = new ParticleSpawn.Point(),
    };

    [Fact]
    public void AnEffectThatCantBeShownIsRefusedWithItsPlace()
    {
        string[] Of(StagePart part) => Problems(new StageEffect { Parts = [part] });
        Assert.Empty(Of(new StagePart.Drawn { Drawing = "slash", Colours = new Dictionary<string, string> { ["paper"] = "#fbf3df" } }));
        Assert.Equal(["it names no drawing (at $.parts[0])"], Of(new StagePart.Drawn()));
        Assert.Equal(["the colour of \"paper\" isn't a colour: \"white\" (at $.parts[0])"], Of(new StagePart.Drawn { Drawing = "slash", Colours = new Dictionary<string, string> { ["paper"] = "white" } }));
        foreach (var colour in new[] { "", "ffffff0", "#fffff", "#fffffff", "#ggffff" })
            Assert.Equal([$"\"{colour}\" isn't a colour (at $.parts[0])"], Of(new StagePart.Tint { Colour = colour }));
        Assert.Empty(Of(new StagePart.Tint { Colour = "#0aF9bE" }));
        // A light's two colours (the lower one may be left out), and no light so quick that it could flash.
        var light = new StagePart.Light { Colour = "#0aF9bE", Lasts = 1 };
        Assert.Empty(Of(light));
        Assert.Empty(Of(light with { Horizon = "#f7b96a", Comes = .2, Goes = .2, Lasts = .4 }));
        Assert.Equal(["\"warm\" isn't a colour (at $.parts[0])"], Of(light with { Colour = "warm" }));
        Assert.Equal(["\"\" isn't a colour (at $.parts[0])"], Of(light with { Horizon = "" }));
        foreach (var quick in new[] { light with { Comes = .19 }, light with { Goes = .19 } })
            Assert.Contains("0.2", Assert.Single(Of(quick)));
        Assert.Single(Of(light with { Share = 1.1f }));
        // One that would have to go before it has come.
        Assert.Equal(["it lasts 0.7 s, and it takes 0.8 s to come and to go (at $.parts[0])"], Of(light with { Lasts = .7 }));
        Assert.Equal(["it has no particles (at $.parts[0])"], Of(new StagePart.Sparks()));
        Assert.Empty(Of(new StagePart.Sparks { Effect = Dust }));
        Assert.Equal(["its particles' colour isn't a colour: \"ember\" (at $.parts[0])"], Of(new StagePart.Sparks { Effect = Dust with { StartColor = "ember" } }));
        Assert.Equal(["its particles' colour isn't a colour: \"ember\" (at $.parts[0])"], Of(new StagePart.Sparks { Effect = Dust with { EndColor = "ember" } }));
        // (The particles' own rules hold besides, said once.)
        Assert.Contains("its life's min", Assert.Single(Of(new StagePart.Sparks { Effect = Dust with { Life = new(2, 1) } })));
        // The part that has the problem is the one named.
        Assert.Equal(["it names no drawing (at $.parts[1])"], Problems(new StageEffect { Parts = [new StagePart.Shake(), new StagePart.Drawn()] }));
        Assert.Equal(["the moment without movement is shown for no time (at $.stillFor)"], Problems(new StageEffect { StillAt = 1 }));
        Assert.Empty(Problems(new StageEffect { StillAt = 1, StillFor = 1 }));
        Assert.Empty(Problems(new StageEffect { StillAt = 1, Repeats = 2 }));
        foreach (var (from, repeats) in new[] { (1d, 0d), (1, 1), (1.5, 1) })
            Assert.Equal(["it would go on from a moment that never comes: it must be before the time it repeats after (at $.repeatsFrom)"], Problems(new StageEffect { RepeatsFrom = from, Repeats = repeats }));
        Assert.Empty(Problems(new StageEffect { RepeatsFrom = .9, Repeats = 1 }));
        Assert.Equal(["the icon names no drawing (at $.icon)"], Problems(new StageEffect { Icon = new("", new Dictionary<string, string>()) }));
        // A name no file can have: it would never be found.
        Assert.Equal(["it names no drawing (\"Slash\": 'S' isn't allowed (only a–z, 0–9, '-', '_', '.' and '/')) (at $.parts[0])"], Of(new StagePart.Drawn { Drawing = "Slash" }));
        Assert.StartsWith("the icon names no drawing (\"big flame\": ", Assert.Single(Problems(new StageEffect { Icon = new("big flame", new Dictionary<string, string>()) })));
        Assert.Equal(["the icon's colour of \"back\" isn't a colour: \"red\" (at $.icon)"], Problems(new StageEffect { Icon = new("flame", new Dictionary<string, string> { ["back"] = "red" }) }));
    }

    [Fact]
    public void ADrawingNeedsPicturesWhoseShapesEncloseSomething()
    {
        string[] Of(params StageShape[] shapes) => Problems(new StageDrawing { Pictures = [new([]), new(shapes)] });
        Assert.Equal(["it has no picture (at $.pictures)"], Problems(new StageDrawing()));
        Assert.Empty(Of(new StageShape("paper", "M0 0 L10 0 L0 10 Z")));
        Assert.Equal(["its colour has no name (at $.pictures[1].shapes[0])"], Of(new StageShape("", "M0 0 L10 0 L0 10 Z")));
        Assert.Equal(["its outline encloses nothing (at $.pictures[1].shapes[1])"], Of(new("paper", "M0 0 L10 0 L0 10 Z"), new("paper", "M0 0 L10 0")));
        // (Also a second piece without its M, and an arc that is cut off.)
        foreach (var outline in new[] { "M0 0 L10 zero", "M0 0 L10 0 L0 10 Z 20 20 L30 20 L20 30 Z", "M0 0 A5 5 0" })
            Assert.StartsWith("its outline can't be read: ", Assert.Single(Of(new StageShape("paper", outline))));
    }

    [Fact]
    public void AnOutlinesCurvesAreFollowedToAQuarterOfAHundredth()
    {
        // A circle 100 across: its corners lie on it, and the straight lines between them no further inside than that.
        var circle = Assert.Single(new StageShape("paper", "M0 -50 A50 50 0 1 1 0 50 A50 50 0 1 1 0 -50 Z").Outlines());
        Assert.All(circle, at => Assert.InRange(at.Length(), 49.9f, 50.1f));
        for (var i = 1; i < circle.Count; i++)
            Assert.True(((circle[i] + circle[i - 1]) / 2).Length() > 49.6f);
        Assert.InRange(circle.Count, 16, 64);
        // Two closed pieces are two.
        Assert.Equal([3, 4], new StageShape("paper", "M0 0 L9 0 L0 9 Z M20 0 L29 0 L29 9 L20 9 Z").Outlines().Select(piece => piece.Distinct().Count()));
    }

    [Fact]
    public void EveryVersionHasAFixture()
    {
        LibraryRecords.Ensure("every-field", new StageDrawing { Pictures = [new([new("paper", "M0 0 L10 0 L0 10 Z"), new("ink", "M0 0 L-10 0 L0 -10 Z")]), new([])] });
        LibraryRecords.Ensure("every-field", new StageEffect
        {
            Repeats = 1.44, RepeatsFrom = .25, StillAt = .15, StillFor = .5, Icon = new("flame", new Dictionary<string, string> { ["dark"] = "#d8432f" }),
            Parts =
            [
                new StagePart.Drawn
                {
                    At = .1, Drawing = "slash", Every = .045, Rounds = 2, Size = 1.75f, Grows = 1.5f, Place = new(.5f, 1.1f, .7f), Moves = new(0, .35f, 0), Angle = 8, Lies = true, Ink = false, Glows = true,
                    Colours = new Dictionary<string, string> { ["paper"] = "#fbf3df", ["shade"] = "#dcc391" },
                },
                new StagePart.Sparks { At = .07, Effect = Dust, Burst = 7, Rate = 5, Lasts = 1.44f, Place = new(0, 1.2f, .8f) },
                new StagePart.Tint { At = .09, Lasts = .1, Colour = "#fbf3df", Share = .95f, Eases = .2f },
                new StagePart.Shake { At = .04, Lasts = .16, Far = 4 },
                new StagePart.Hold { At = .12, Lasts = .1 },
            ],
        });
        // GM7 step D2's: the parts' union of version 2, with the light.
        LibraryRecords.Ensure("light", new StageEffect
        {
            StillAt = .15, StillFor = .5,
            Parts = [new StagePart.Light { At = .05, Lasts = 1.4, Colour = "#b4482c", Horizon = "#f7b96a", Share = .62f, Comes = .35, Goes = .45 }, new StagePart.Light { Lasts = 1 }, new StagePart.Shake { At = .04, Lasts = .16, Far = 4 }],
        });
        Assert.All(new[] { ("battle.stage-drawing", "every-field"), ("battle.stage-effect", "every-field"), ("battle.stage-effect", "light") }, one => Assert.Empty(Problems(LibraryRecords.Load(one.Item1, one.Item2, ".rec"))));
    }
}
