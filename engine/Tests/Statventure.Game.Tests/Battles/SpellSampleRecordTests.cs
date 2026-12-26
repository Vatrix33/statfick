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

    // How long the longest way takes that a look must last for: one arrow's, the great one's, the last of all who are run to.
    static double Longest(string name) => name.EndsWith("-high", StringComparison.Ordinal) ? BattleLooksFilms.CastTimes.FlightOf(5000, high: true)
        : name.EndsWith("-many", StringComparison.Ordinal) ? BattleLooksFilms.CastTimes.FlightOf(5000, high: false) + BattleLooksFilms.CastTimes.All : BattleLooksFilms.CastTimes.FlightOf(5000, high: false);
}
