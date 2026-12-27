using Statventure.Audio;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Tests.Audio;

/// <summary>
/// The game's own themes (Docs/Audio.md, "The game's own themes"; GM4 step B9): their sources in engine/Assets/Audio/themes/,
/// the committed audio.pak holding exactly them after the old game's, and each playing the draws of the draft the user heard.
/// That they compile and perform as the old composer has them is MusicTests, over every theme; their full renders against
/// Chromium's, ThemeRenderTests.
/// </summary>
public class NewThemesTests
{
    public static TheoryData<string> Names => new(NewThemes.All.Select(t => t.Id));

    /// <summary>
    /// The sources are the seven, each in its record's JSON form as the packer's extraction writes it, under the path its id is stored
    /// at, passing the theme's checks with nothing for lint to find.
    /// </summary>
    [Fact]
    public void TheSourcesAreTheNewThemes()
    {
        Assert.Equal(NewThemes.All.Select(t => MusicNames.ToPathName(t.Id) + ".json").Order(StringComparer.Ordinal),
            Directory.GetFiles(NewThemes.Folder).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        using var data = new VirtualFileSystem([Mount.Pack(TestMusic.Pack)]);
        foreach (var (id, _) in NewThemes.All)
        {
            var source = NewThemes.Source(id);
            var theme = RecordSerializer.FromJson<ThemeSpec>(source);
            Assert.Equal(id, theme.Id);
            Assert.Empty(RecordChecks.Check(theme, data));
            Assert.Empty(Score.Lint(Score.Compile(theme)));
            Assert.Equal(RecordSerializer.ToJson(theme), source);
        }
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void TheCommittedPackHoldsEachAsItsSource(string id) =>
        Assert.Equal(NewThemes.Source(id), RecordSerializer.ToJson(TestMusic.Library.Theme(id)!));

    /// <summary>
    /// Each theme's draws are those of the draft the user heard: made as it was made then, under the draft's id and without a seed,
    /// it calls the same Web Audio operations with the same values, step by step (so its render is the heard file's).
    /// </summary>
    [Theory]
    [MemberData(nameof(Names))]
    public void EachPlaysTheDrawsOfTheDraftTheUserHeard(string id)
    {
        var theme = TestMusic.Library.Theme(id)!;
        var draft = theme with { Id = NewThemes.All.Single(t => t.Id == id).Draft, Seed = null };
        Assert.Equal(Calls(draft), Calls(theme));
        Assert.NotEqual(Calls(theme with { Seed = null }), Calls(theme));
    }

    /// <summary>A theme's seed draws it anew: 0 is none, another number other draws, the seed a render asks for counts beside it, and the score stays.</summary>
    [Fact]
    public void ASeedDrawsAThemeAnew()
    {
        var theme = TestMusic.Library.Theme("alder-vale")!;
        Assert.Null(theme.Seed);
        var plain = Calls(theme);
        Assert.Equal(plain, Calls(theme with { Seed = 0 }));
        var seeded = Calls(theme with { Seed = 7 });
        Assert.NotEqual(plain, seeded);
        Assert.NotEqual(seeded, Calls(theme with { Seed = 8 }));
        Assert.Equal(seeded, Calls(theme, seed: 7));
        Assert.Equal(plain, Calls(theme with { Seed = 7 }, seed: 7));
        Assert.Equal(MusicTests.Digest(Score.Compile(theme)), MusicTests.Digest(Score.Compile(theme with { Seed = 7 })));
    }

    /// <summary>Every call the composer makes for <paramref name="theme"/>, one pass of its form.</summary>
    static List<string> Calls(ThemeSpec theme, uint seed = 0)
    {
        var compiled = Score.Compile(theme);
        var log = new List<string>();
        var builder = new GraphBuilder(new AudioGraph(44100), TestMusic.Library, log);
        var performance = new Performance(builder, compiled, builder.Graph.Destination, seed);
        for (var index = 0; index < compiled.TotalSteps; index++)
            performance.Step(index, 0.05 + index * compiled.StepSeconds);
        return log;
    }
}
