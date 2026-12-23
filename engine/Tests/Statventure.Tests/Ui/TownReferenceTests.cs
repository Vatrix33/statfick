using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Statventure.Imaging;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Tests.Ui;

/// <summary>
/// The captures of the old towns' windows, the shops with their anvil and the Apothecary (GM6 step B1; Docs/Game/Towns.md,
/// "How it works", "Step B1"; made by Tools/Scripts/make-town-references.sh): Golden/town-ui[@1.65].json.gz and a picture
/// for each state without the room and the drawings. They are whole, of the old game as it is now, and the engine lays each
/// state out as the browser did, so that the port's windows can be held to them.
/// </summary>
public class TownReferenceTests
{
    static string At(float scale) => scale == 1 ? "" : "@" + scale.ToString(CultureInfo.InvariantCulture);

    static readonly Dictionary<float, Lazy<JsonElement>> Captures = new[] { 1f, 1.65f }.ToDictionary(scale => scale, scale => new Lazy<JsonElement>(() =>
    {
        var path = Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, $"town-ui{At(scale)}.json.gz");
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
        Assert.True(stale.Count == 0, "the old game changed since the towns were captured (run Tools/Scripts/make-town-references.sh and check what moved): " + string.Join(", ", stale));
    }

    [Theory]
    [MemberData(nameof(Pictures))]
    public void TheStateHasItsPicture(float scale, string name)
    {
        var state = StatesOf(scale).Single(s => NameOf(s) == name);
        var picture = ImageFile.Load(Golden.GoldenPath($"town-{name}{At(scale)}"));
        Assert.Equal((MathF.Round(state.GetProperty("width").GetInt32() * scale), MathF.Round(state.GetProperty("height").GetInt32() * scale)), (picture.Width, picture.Height));
    }

    [Theory]
    [MemberData(nameof(States))]
    public void TheEngineLaysTheStateOutLikeTheBrowser(float scale, string name)
    {
        var state = StatesOf(scale).Single(s => NameOf(s) == name);
        var document = GameLayoutTests.Build(state, deviceScale: scale);
        // What has the focus, which the markup doesn't say: a part on the anvil shows its card by the keyboard's.
        if (state.GetProperty("focus") is { ValueKind: JsonValueKind.Array } focus)
        {
            UiElement[] elements = [document.Root, document.Body, .. document.Body.Descendants()];
            document.Input.Focus(elements[focus[0].GetInt32()], focus[1].GetBoolean() ? FocusOrigin.Keyboard : FocusOrigin.Pointer);
            document.Update();
        }
        var problems = LayoutReferenceTests.Compare(document, state);
        Assert.True(problems.Count == 0, $"{name}: {problems.Count} differences\n" + string.Join("\n", problems.Take(40)));
    }
}
