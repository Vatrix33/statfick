using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Statventure.Imaging;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Tests.Ui;

/// <summary>
/// The captures of the old battle's stage view (GM5 step C1; Docs/Game/Combat.md, "How it works", "Step C1"; made by
/// Tools/Scripts/make-battle-references.sh): Golden/battle-ui[@1.65].json.gz and a picture for each state without the 3D
/// part. They are whole, of the old game as it is now, and the engine lays each state out as the browser did, so that
/// the port's battle screen can be held to them.
/// </summary>
public class BattleReferenceTests
{
    static string At(float scale) => scale == 1 ? "" : "@" + scale.ToString(CultureInfo.InvariantCulture);

    static readonly Dictionary<float, Lazy<JsonElement>> Captures = new[] { 1f, 1.65f }.ToDictionary(scale => scale, scale => new Lazy<JsonElement>(() =>
    {
        var path = Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, $"battle-ui{At(scale)}.json.gz");
        using var stream = new GZipStream(File.OpenRead(path), CompressionMode.Decompress);
        return JsonDocument.Parse(stream).RootElement;
    }));

    static IEnumerable<JsonElement> StatesOf(float scale) => Captures[scale].Value.GetProperty("states").EnumerateArray();

    static string NameOf(JsonElement state) => state.GetProperty("name").GetString()!;

    // At 1.65 only some states have a picture in the repo (the script says which and why).
    static IEnumerable<string> PicturesOf(float scale) => Captures[scale].Value.GetProperty("pictures").EnumerateArray().Select(name => name.GetString()!);

    static TheoryData<float, string> AtBothScales(Func<float, IEnumerable<string>> names)
    {
        var data = new TheoryData<float, string>();
        foreach (var scale in Captures.Keys)
            foreach (var name in names(scale))
                data.Add(scale, name);
        return data;
    }

    public static TheoryData<float, string> States => AtBothScales(scale => StatesOf(scale).Select(NameOf));

    public static TheoryData<float, string> Pictures => AtBothScales(PicturesOf);

    [Fact]
    public void BothScalesHaveTheSameStates() => Assert.Equal(StatesOf(1).Select(NameOf), StatesOf(1.65f).Select(NameOf));

    [Fact]
    public void EveryStateHasAPictureAtScaleOne() => Assert.Equal(StatesOf(1).Select(NameOf), PicturesOf(1));

    [Theory]
    [InlineData(1f)]
    [InlineData(1.65f)]
    public void TheCapturesAreOfTheOldGameAsItIsNow(float scale)
    {
        var sources = Captures[scale].Value.GetProperty("sources").EnumerateObject().ToList();
        Assert.NotEmpty(sources);
        var stale = sources.Where(source => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(TestPaths.OldGame, source.Name)))) != source.Value.GetString())
            .Select(source => source.Name).ToList();
        Assert.True(stale.Count == 0, "the old game changed since the battle was captured (run Tools/Scripts/make-battle-references.sh and check what moved): " + string.Join(", ", stale));
    }

    [Theory]
    [MemberData(nameof(Pictures))]
    public void TheStateHasItsPicture(float scale, string name)
    {
        var state = StatesOf(scale).Single(s => NameOf(s) == name);
        var picture = ImageFile.Load(Golden.GoldenPath($"battle-{name}{At(scale)}"));
        Assert.Equal((MathF.Round(state.GetProperty("width").GetInt32() * scale), MathF.Round(state.GetProperty("height").GetInt32() * scale)), (picture.Width, picture.Height));
    }

    [Theory]
    [MemberData(nameof(States))]
    public void TheEngineLaysTheStateOutLikeTheBrowser(float scale, string name)
    {
        var state = StatesOf(scale).Single(s => NameOf(s) == name);
        var document = GameLayoutTests.Build(state, deviceScale: scale);
        // A skill's description shows while the skill has the focus, which the markup doesn't say.
        if (state.GetProperty("focus") is { ValueKind: JsonValueKind.Array } focus)
        {
            UiElement[] elements = [document.Root, document.Body, .. document.Body.Descendants()];
            elements[focus[0].GetInt32()].Focus();
            document.Update();
        }
        var problems = LayoutReferenceTests.Compare(document, state);
        Assert.True(problems.Count == 0, $"{name}: {problems.Count} differences\n" + string.Join("\n", problems.Take(40)));
    }
}
