using System.Numerics;
using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Battle;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The samples of the spells' looks (GM7 steps D1 and D2), which lie beside their script until they are chosen: the game could read them as they are, and none of them is in
/// the game yet. What can be seen of them is <c>spells.py --check</c>'s to say.
/// </summary>
public class SpellSampleRecordTests
{
    public static TheoryData<string> Elements => [.. BattleLooksFilms.SpellElements];

    /// <summary>The sample entries of one element.</summary>
    static Dictionary<string, StageEffect> Of(string element) =>
        Read<StageEffect>(BattleLooksFilms.SpellSamples, StageEffect.Folder).Where(one => one.Key.Contains($"-{element}-", StringComparison.Ordinal)).ToDictionary();

    internal static Dictionary<string, T> Read<T>(string root, string folder) where T : notnull =>
        Directory.GetFiles(Path.Combine(root, folder), "*.json").ToDictionary(file => Path.GetFileNameWithoutExtension(file), file => RecordSerializer.FromJson<T>(File.ReadAllBytes(file)));

    [Fact]
    public void TheGameCouldReadEverySampleAndHasNoneYet()
    {
        var game = Path.Combine(RaceOracle.Engine, "Assets", "Data");
        var (shipped, drawn) = (Read<StageDrawing>(game, StageDrawing.Folder), Read<StageDrawing>(BattleLooksFilms.SpellSamples, StageDrawing.Folder));
        Assert.All(drawn, drawing => Assert.Empty(RecordChecks.Check(drawing.Value)));
        Assert.Empty(drawn.Keys.Intersect(shipped.Keys));
        var drawings = shipped.Concat(drawn).ToDictionary();
        var (chosen, others) = (Read<StageEffect>(BattleLooksFilms.SpellSamples, StageEffect.Folder), Read<StageEffect>(BattleLooksFilms.SpellSamples, StageEffect.Folder + "-other"));
        // The other way of a moment stands beside one there is.
        Assert.Empty(others.Keys.Except(chosen.Keys));
        Assert.Empty(chosen.Keys.Intersect(Read<StageEffect>(game, StageEffect.Folder).Keys));
        // No entry but those of the elements there are.
        Assert.Equal(chosen.Count, BattleLooksFilms.SpellElements.Sum(element => Of(element).Count));
        foreach (var (name, effect) in chosen.Concat(others))
        {
            Assert.True(!RecordChecks.Check(effect).Any(), $"{name}: {string.Join("; ", RecordChecks.Check(effect))}");
            // Seen once, and there where nothing moves.
            Assert.True(effect is { Repeats: 0, StillFor: > 0 }, name);
            var parts = effect.Parts.OfType<StagePart.Drawn>().ToList();
            Assert.NotEmpty(parts);
            foreach (var part in parts)
                Assert.Equal(drawings[part.Drawing].Pictures.SelectMany(picture => picture.Shapes).Select(shape => shape.Colour).Distinct().Order(), part.Colours.Keys.Order());
            // Something of it is drawn at the moment it stands still in.
            Assert.Contains(parts, part => effect.StillAt >= part.At && effect.StillAt < part.At + part.Runs * drawings[part.Drawing].Pictures.Count);
            // Whatever flies is drawn from the first frame to the last of the longest way.
            if (name.StartsWith("flies-", StringComparison.Ordinal))
                Assert.Contains(parts, part => part.At == 0 && part.Runs * drawings[part.Drawing].Pictures.Count >= Longest(name));
        }
    }

    /// <summary>Every form of a spell that can be cast finds the look that is its own: none falls back to a plainer one, or to nothing.</summary>
    [Theory]
    [MemberData(nameof(Elements))]
    public void EveryMomentOfASpellHasItsOwnLook(string element)
    {
        var chosen = Of(element);
        (bool Many, bool High)[] all = [(false, false), (false, true), (true, false), (true, true)];
        List<string> wanted = [];
        // An attack differs by its tier and by whether it strikes one or all; it can miss. What strikes all at a high tier falls, the others fly or run.
        foreach (var (many, high) in all)
            wanted.AddRange(new[] { "cast", "impact", "miss", many && high ? "falls" : "flies" }.Select(moment => BattleLooksFilms.SpellNames(element, moment, "offensive", many, high)[0]));
        // Help and calls differ by their tier alone: help for the whole party is the same light on each.
        foreach (var kind in new[] { "support", "summon" })
            foreach (var high in new[] { false, true })
                wanted.AddRange(new[] { "cast", "impact" }.Select(moment => BattleLooksFilms.SpellNames(element, moment, kind, false, high)[0]));
        Assert.Equal(wanted.Order(), chosen.Keys.Order());
        foreach (var moment in new[] { "cast", "impact" })
            Assert.Equal($"{moment}-{element}-support-high", BattleLooksFilms.SpellNames(element, moment, "support", many: true, high: true).First(chosen.ContainsKey));
    }

    /// <summary>A newcomer's gate is shut when it stands: the next beat may begin then.</summary>
    [Theory]
    [MemberData(nameof(Elements))]
    public void TheGateIsShutWhenTheNewcomerStands(string element)
    {
        var drawings = Read<StageDrawing>(BattleLooksFilms.SpellSamples, StageDrawing.Folder);
        foreach (var name in new[] { $"impact-{element}-summon", $"impact-{element}-summon-high" })
        {
            var over = Of(element)[name].Parts.OfType<StagePart.Drawn>().Max(part => part.At + part.Runs * drawings[part.Drawing].Pictures.Count);
            Assert.InRange(over, BattleLooksFilms.CastTimes.Opens + BattleLooksFilms.CastTimes.Comes, BattleLooksFilms.CastTimes.Opens + BattleLooksFilms.CastTimes.Comes + BattleLooksFilms.CastTimes.AfterCall + 1e-6);
        }
    }

    /// <summary>
    /// A strong spell has its light, a weak one none (GM7-56: from tier 5 on), and the light is one: when it has come it stays, from the caster's to the arrival's, however long the way takes,
    /// and on into that of the next strong spell right behind it. Then it goes. It is reckoned as the stage does (<see cref="StageLight"/>).
    /// </summary>
    [Theory]
    [MemberData(nameof(Elements))]
    public void AStrongSpellsLightStaysTillItsEndAndIntoTheNextOnes(string element)
    {
        var chosen = Of(element);
        StagePart.Light? LightOf(string name) => chosen[name].Parts.OfType<StagePart.Light>().SingleOrDefault();
        foreach (var name in chosen.Keys)
            Assert.True((LightOf(name) is not null) == (name.EndsWith("-high", StringComparison.Ordinal) && !name.StartsWith("flies-", StringComparison.Ordinal) && !name.StartsWith("falls-", StringComparison.Ordinal)), name);
        void Goes(string cast, string arrival, double way, double next)
        {
            var (thrown, there) = (LightOf($"cast-{element}-{cast}-high")!, LightOf($"{arrival}-{element}-{cast}-high")!);
            var shares = Course((thrown, 0), (there, way), (thrown, way + next), (there, way + next + way));
            Assert.All(shares[(int)Math.Ceiling((thrown.At + thrown.Comes) * 60)..(int)((way + next + way) * 60)], share => Assert.InRange(share, thrown.Share * .99f, thrown.Share + 1e-4f));
            Assert.Equal(0, shares[^1]);
            // At eight, at once or .03 or .06 s apart: what they do together is no quicker than what one does.
            var one = Quickest(Course((thrown, 0), (there, way)));
            foreach (var apart in new[] { 0, .03, .06 })
                Assert.InRange(Quickest(Course([(thrown, 0), .. Enumerable.Range(0, 8).Select(i => (there, way + i * apart))])), 0, one + 1e-3f);
        }
        foreach (var arrival in new[] { "impact", "miss" })
        {
            foreach (var px in new[] { 0, 322, 5000 })
                Goes("offensive", arrival, BattleLooksFilms.CastTimes.Thrown + BattleLooksFilms.CastTimes.FlightOf(px, high: true), BattleLooksFilms.CastTimes.AfterHigh);
            Goes("offensive-many", arrival, BattleLooksFilms.CastTimes.Thrown + BattleLooksFilms.CastTimes.Falls, BattleLooksFilms.CastTimes.AfterHigh);
        }
        // (The clip `skill` lets go at .28 s.)
        Goes("support", "impact", .28, BattleLooksFilms.CastTimes.Helped + BattleLooksFilms.CastTimes.AfterHelp);
        Goes("summon", "impact", .28, BattleLooksFilms.CastTimes.Opens + BattleLooksFilms.CastTimes.Comes + BattleLooksFilms.CastTimes.AfterCall);
    }

    /// <summary>How far the sky turns in each frame until the last of <paramref name="lights"/> is gone, each with when its moment begins.</summary>
    static float[] Course(params (StagePart.Light Light, double From)[] lights)
    {
        // (It is only reckoned: there is nothing to be painted on.)
        var stage = new StageLight(null!, null!);
        return [.. Enumerable.Range(0, (int)((lights.Max(one => one.From + one.Light.At + one.Light.Lasts) + .2) * 60)).Select(frame => stage.Together([.. lights
            .Select(one => (one.Light, Since: frame / 60.0 - one.From - one.Light.At)).Where(one => one.Since >= 0 && one.Since < one.Light.Lasts).Select(one => StageLight.Shining.Of(one.Light, one.Since))], 1 / 60.0).Share)];
    }

    static float Quickest(float[] shares) => shares.Zip(shares.Skip(1), (a, b) => MathF.Abs(b - a)).Max();

    /// <summary>What misses goes on from where it was when it passed its target, as it is seen: the same drawing, in the same place and size, no jump.</summary>
    [Theory]
    [MemberData(nameof(Elements))]
    public void AMissGoesOnWhereItsFlightPassed(string element)
    {
        foreach (var (form, high, runs) in new[] { ("", false, false), ("-high", true, false), ("-many", false, true) })
            GoesOn(First(Of(element), $"flies-{element}-offensive{form}"), First(Of(element), $"miss-{element}-offensive{form}"), high, runs);
    }

    static void GoesOn(StagePart.Drawn flown, StagePart.Drawn goesOn, bool high, bool runs)
    {
        Assert.Equal(flown.Drawing, goesOn.Drawing);
        // (Two who stand 322 px apart, as in the films: the way the misses are drawn for. A flight ends .3 m before its target.)
        var takes = BattleLooksFilms.CastTimes.FlightOf(322, high) - (runs ? BattleLooksFilms.CastTimes.Drops : 0);
        var aside = runs ? BattleLooksFilms.CastTimes.RunsPast : BattleLooksFilms.CastTimes.FliesPast;
        Assert.InRange(Vector2.Distance(Seen(flown, takes) + new Vector2(.3f, 0) + Shifted(aside), Seen(goesOn, 0)), 0, .08);
        var grown = flown.Size * (1 + (flown.Grows - 1) * takes / (flown.Runs * 4));
        Assert.InRange(goesOn.Size / grown, .93, 1.07);
    }

    /// <summary>What falls and misses strikes the ground right under where it comes down.</summary>
    [Theory]
    [MemberData(nameof(Elements))]
    public void AFallThatMissesStrikesTheGroundUnderIt(string element)
    {
        var (flown, ring) = (First(Of(element), $"falls-{element}-offensive-many-high"), First(Of(element), $"miss-{element}-offensive-many-high"));
        Assert.True(ring.Lies);
        // (Its core lies about 17 of 100 before the drawing's middle, along its way.)
        var core = Seen(flown, BattleLooksFilms.CastTimes.Falls) - .17f * flown.Size * new Vector2(MathF.Cos(flown.Angle * MathF.PI / 180), MathF.Sin(flown.Angle * MathF.PI / 180)) + Shifted(BattleLooksFilms.CastTimes.FallsBeside);
        var beneath = core - Seen(ring, 0);
        Assert.InRange(beneath.X, -.15f, .15f);
        Assert.InRange(beneath.Y, 0, .45f);
    }

    static StagePart.Drawn First(Dictionary<string, StageEffect> entries, string name) => entries[name].Parts.OfType<StagePart.Drawn>().First();

    // The camera looks down by 16 degrees. An entry's own Z leads straight to it and moves nothing on the picture; a step over the stage does.
    static readonly (float Up, float Down) Tilt = (MathF.Cos(16 * MathF.PI / 180), MathF.Sin(16 * MathF.PI / 180));

    static Vector2 Seen(StagePart.Drawn part, double time) => new(part.Place.X + part.Moves.X * (float)time, (part.Place.Y + part.Moves.Y * (float)time) * Tilt.Up);

    static Vector2 Shifted(Vector3 step) => new(step.X, step.Y * Tilt.Up - step.Z * Tilt.Down);

    // How long the longest way takes that a look must last for: one arrow's, the great one's, the last of all who are run to.
    static double Longest(string name) => name.EndsWith("-high", StringComparison.Ordinal) ? BattleLooksFilms.CastTimes.FlightOf(5000, high: true)
        : name.EndsWith("-many", StringComparison.Ordinal) ? BattleLooksFilms.CastTimes.FlightOf(5000, high: false) + BattleLooksFilms.CastTimes.All : BattleLooksFilms.CastTimes.FlightOf(5000, high: false);
}
