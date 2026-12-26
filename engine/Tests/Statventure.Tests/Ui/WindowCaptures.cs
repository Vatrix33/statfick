using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Statventure.Imaging;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Tests.Ui;

/// <summary>
/// The captures of some of the old game's windows as Tools/Scripts/capture-windows.sh writes them: Golden/&lt;name&gt;-ui[@1.65].json.gz
/// and a picture for each state, Golden/&lt;name&gt;-&lt;state&gt;[@1.65].png, without the room and the drawings; and what every such
/// set is held to (<see cref="TownReferenceTests"/>, <see cref="MagicWindowReferenceTests"/>).
/// </summary>
sealed class WindowCaptures
{
    readonly string _name;
    readonly Dictionary<float, Lazy<JsonElement>> _captures;

    public WindowCaptures(string name)
    {
        _name = name;
        _captures = new[] { 1f, 1.65f }.ToDictionary(scale => scale, scale => new Lazy<JsonElement>(() =>
        {
            using var stream = new GZipStream(File.OpenRead(Path.Combine(Folder, $"{name}-ui{At(scale)}.json.gz")), CompressionMode.Decompress);
            return JsonDocument.Parse(stream).RootElement;
        }));
    }

    static string Folder => Path.GetDirectoryName(Golden.GoldenPath("x"))!;

    static string At(float scale) => scale == 1 ? "" : "@" + scale.ToString(CultureInfo.InvariantCulture);

    static string NameOf(JsonElement state) => state.GetProperty("name").GetString()!;

    IEnumerable<JsonElement> StatesOf(float scale) => _captures[scale].Value.GetProperty("states").EnumerateArray();

    JsonElement State(float scale, string name) => StatesOf(scale).Single(state => NameOf(state) == name);

    public IReadOnlyList<string> NamesOf(float scale) => [.. StatesOf(scale).Select(NameOf)];

    // At 1.65 only some states have a picture in the repo (the scripts say which and why).
    public IReadOnlyList<string> PicturesOf(float scale) => [.. _captures[scale].Value.GetProperty("pictures").EnumerateArray().Select(name => name.GetString()!)];

    TheoryData<float, string> AtBothScales(Func<float, IEnumerable<string>> names)
    {
        var data = new TheoryData<float, string>();
        foreach (var scale in _captures.Keys)
            foreach (var name in names(scale))
                data.Add(scale, name);
        return data;
    }

    public TheoryData<float, string> States => AtBothScales(NamesOf);

    public TheoryData<float, string> Pictures => AtBothScales(PicturesOf);

    /// <summary>The repo has the pictures the archives name and no others: one left from a state that is gone would look like one that counts.</summary>
    public void ThePicturesAreTheOnesNamed() => Assert.Equal(
        _captures.Keys.SelectMany(scale => PicturesOf(scale).Select(name => $"{_name}-{name}{At(scale)}.png")).Order(StringComparer.Ordinal),
        Directory.GetFiles(Folder, _name + "-*.png").Select(file => Path.GetFileName(file)).Order(StringComparer.Ordinal));

    public void AreOfTheOldGameAsItIsNow(float scale)
    {
        var sources = _captures[scale].Value.GetProperty("sources").EnumerateObject().ToList();
        Assert.NotEmpty(sources);
        var stale = sources.Where(source => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(TestPaths.OldGame, source.Name)))) != source.Value.GetString())
            .Select(source => source.Name).ToList();
        Assert.True(stale.Count == 0, $"the old game changed since these windows were captured (run Tools/Scripts/make-{_name}-references.sh and check what moved): " + string.Join(", ", stale));
    }

    public void TheStateHasItsPicture(float scale, string name)
    {
        var state = State(scale, name);
        var picture = ImageFile.Load(Golden.GoldenPath($"{_name}-{name}{At(scale)}"));
        Assert.Equal((MathF.Round(state.GetProperty("width").GetInt32() * scale), MathF.Round(state.GetProperty("height").GetInt32() * scale)), (picture.Width, picture.Height));
    }

    /// <param name="misplaced">The symbols whose texts and boxes the engine is known to lay out otherwise, and still does.</param>
    public void TheEngineLaysTheStateOutLikeTheBrowser(float scale, string name, params string[] misplaced)
    {
        var state = State(scale, name);
        var document = GameLayoutTests.Build(state, deviceScale: scale);
        // What has the focus, which the markup doesn't say: a part on the anvil shows its card by the keyboard's.
        if (state.GetProperty("focus") is { ValueKind: JsonValueKind.Array } focus)
        {
            UiElement[] elements = [document.Root, document.Body, .. document.Body.Descendants()];
            document.Input.Focus(elements[focus[0].GetInt32()], focus[1].GetBoolean() ? FocusOrigin.Keyboard : FocusOrigin.Pointer);
            document.Update();
        }
        var problems = LayoutReferenceTests.Compare(document, state);
        if (misplaced.Length > 0)
            Assert.True(problems.RemoveAll(problem => misplaced.Any(symbol => problem.Contains($"\"{symbol}\""))) > 0, $"{name}: the symbols are where the browser has them: take them off the known differences");
        Assert.True(problems.Count == 0, $"{name}: {problems.Count} differences\n" + string.Join("\n", problems.Take(40)));
    }
}
