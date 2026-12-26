using System.Numerics;
using Statventure.Game.Data.Battles;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The samples of the spells' looks (GM7 step D1), which lie beside their script until they are chosen: the game could read them as they are, and none of them is in
/// the game yet. What can be seen of them is <c>spells.py --check</c>'s to say.
/// </summary>
public class SpellSampleRecordTests
{
    static Dictionary<string, T> Read<T>(string root, string folder) where T : notnull =>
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
    [Fact]
    public void EveryMomentOfASpellHasItsOwnLook()
    {
        var chosen = Read<StageEffect>(BattleLooksFilms.SpellSamples, StageEffect.Folder);
        (bool Many, bool High)[] all = [(false, false), (false, true), (true, false), (true, true)];
        List<string> wanted = [];
        // An attack differs by its tier and by whether it strikes one or all; it can miss. What strikes all at a high tier falls, the others fly or run.
        foreach (var (many, high) in all)
            wanted.AddRange(new[] { "cast", "impact", "miss", many && high ? "falls" : "flies" }.Select(moment => BattleLooksFilms.SpellNames(moment, "offensive", many, high)[0]));
        // Help and calls differ by their tier alone: help for the whole party is the same light on each.
        foreach (var kind in new[] { "support", "summon" })
            foreach (var high in new[] { false, true })
                wanted.AddRange(new[] { "cast", "impact" }.Select(moment => BattleLooksFilms.SpellNames(moment, kind, false, high)[0]));
        Assert.Equal(wanted.Order(), chosen.Keys.Order());
        foreach (var moment in new[] { "cast", "impact" })
            Assert.Equal($"{moment}-fire-support-high", BattleLooksFilms.SpellNames(moment, "support", many: true, high: true).First(chosen.ContainsKey));
    }

    /// <summary>A newcomer's gate is shut when it stands: the next beat may begin then.</summary>
    [Theory]
    [InlineData("impact-fire-summon"), InlineData("impact-fire-summon-high")]
    public void TheGateIsShutWhenTheNewcomerStands(string name)
    {
        var drawings = Read<StageDrawing>(BattleLooksFilms.SpellSamples, StageDrawing.Folder);
        var over = Read<StageEffect>(BattleLooksFilms.SpellSamples, StageEffect.Folder)[name].Parts.OfType<StagePart.Drawn>().Max(part => part.At + part.Runs * drawings[part.Drawing].Pictures.Count);
        Assert.InRange(over, BattleLooksFilms.CastTimes.Opens + BattleLooksFilms.CastTimes.Comes, BattleLooksFilms.CastTimes.Opens + BattleLooksFilms.CastTimes.Comes + BattleLooksFilms.CastTimes.AfterCall + 1e-6);
    }

    /// <summary>What misses goes on from where it was when it passed its target, as it is seen: the same drawing, in the same place and size, no jump.</summary>
    [Theory]
    [InlineData("", false, false), InlineData("-high", true, false), InlineData("-many", false, true)]
    public void AMissGoesOnWhereItsFlightPassed(string form, bool high, bool runs)
    {
        var chosen = Read<StageEffect>(BattleLooksFilms.SpellSamples, StageEffect.Folder);
        var (flown, goesOn) = (First(chosen, "flies-fire-offensive" + form), First(chosen, "miss-fire-offensive" + form));
        Assert.Equal(flown.Drawing, goesOn.Drawing);
        // (Two who stand 322 px apart, as in the films: the way the misses are drawn for. A flight ends .3 m before its target.)
        var takes = BattleLooksFilms.CastTimes.FlightOf(322, high) - (runs ? BattleLooksFilms.CastTimes.Drops : 0);
        var aside = runs ? BattleLooksFilms.CastTimes.RunsPast : BattleLooksFilms.CastTimes.FliesPast;
        Assert.InRange(Vector2.Distance(Seen(flown, takes) + new Vector2(.3f, 0) + Shifted(aside), Seen(goesOn, 0)), 0, .08);
        var grown = flown.Size * (1 + (flown.Grows - 1) * takes / (flown.Runs * 4));
        Assert.InRange(goesOn.Size / grown, .93, 1.07);
    }

    /// <summary>What falls and misses strikes the ground right under where it comes down.</summary>
    [Fact]
    public void AFallThatMissesStrikesTheGroundUnderIt()
    {
        var chosen = Read<StageEffect>(BattleLooksFilms.SpellSamples, StageEffect.Folder);
        var (flown, ring) = (First(chosen, "falls-fire-offensive-many-high"), First(chosen, "miss-fire-offensive-many-high"));
        Assert.True(ring.Lies);
        // (Its core lies 17 of 100 before the drawing's middle, along its way.)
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
