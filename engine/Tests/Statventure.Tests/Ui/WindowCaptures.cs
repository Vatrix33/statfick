using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Statventure.Core;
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

    /// <param name="known">Where the state is known to differ: each of these has to be found once, as it says to a tenth of a
    /// pixel, or it is known no more.</param>
    public void TheEngineLaysTheStateOutLikeTheBrowser(float scale, string name, params IEnumerable<KnownDifference> known)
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
        var left = known.Where(difference => difference.Scale == scale).ToList();
        var problems = LayoutReferenceTests.Compare(document, state, known: (text, got, want) =>
        {
            var found = left.FindIndex(difference => difference.Symbol == text && difference.Is(got, want));
            if (found >= 0)
                left.RemoveAt(found);
            return found >= 0;
        });
        Assert.True(problems.Count == 0, $"{name}: {problems.Count} differences\n" + string.Join("\n", problems.Take(40)));
        Assert.True(left.Count == 0, $"{name}: no longer so, take them off the known differences: " + string.Join(", ", left));
    }
}

/// <summary>
/// A symbol whose box or line of text the engine is known to lay out otherwise than the browser at one scale: how much lower it
/// stands and how much taller it is (CSS px).
/// </summary>
readonly record struct KnownDifference(float Scale, string Symbol, float Lower, float Taller = 0)
{
    public bool Is(RectF got, RectF want)
    {
        return Near(got.X, want.X) && Near(got.Width, want.Width) && Near(got.Y, want.Y + Lower) && Near(got.Height, want.Height + Taller);
        static bool Near(float a, float b) => MathF.Abs(a - b) <= 0.1f;
    }
}
