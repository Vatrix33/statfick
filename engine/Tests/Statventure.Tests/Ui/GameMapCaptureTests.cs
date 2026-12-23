using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Imaging;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Tests.Ui;

/// <summary>
/// The old map window's states (GM4 step A4; Docs/Game/World.md, "How it works"): its caravan list, a caravan and a boat
/// trip under way, a journey on foot under way and paused, night, and the layout on either side of its narrow break. They
/// are what the port's map window is held to, captured by Reference/game-capture.js's mapCapture (Golden/game-ui-map*.json.gz, Golden/game-map-*.png,
/// Reference/scaled/game-layers-map@*.json). Here each is checked to show what it is for, and the engine lays it out,
/// paints it, composites it and hits its parts as Chromium does, as the game's other captured screens.
/// </summary>
[Collection("GPU")]
public class GameMapCaptureTests(GpuFixture gpu, Xunit.Abstractions.ITestOutputHelper output)
{
    /// <summary>The states and their windows' widths; every one is 960 high.</summary>
    static readonly (string Name, int Width)[] Listed =
    [
        ("map-width-660", 660), ("map-width-640", 640), ("map-caravan-list", 1440), ("map-caravan-trip", 1440),
        ("map-boat-trip", 1440), ("map-night-town", 1440), ("map-night", 1440), ("map-journey", 1440), ("map-journey-paused", 1440),
    ];

    static readonly float[] Scales = [1f, 1.65f];

    static string At(float scale) => scale == 1 ? "" : "@" + scale.ToString(CultureInfo.InvariantCulture);

    static readonly Dictionary<float, Lazy<Dictionary<string, JsonElement>>> Captures = Scales.ToDictionary(s => s, s => new Lazy<Dictionary<string, JsonElement>>(() =>
    {
        using var stream = new GZipStream(File.OpenRead(Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, $"game-ui-map{At(s)}.json.gz")), CompressionMode.Decompress);
        return JsonDocument.Parse(stream).RootElement.GetProperty("states").EnumerateArray().ToDictionary(state => state.GetProperty("name").GetString()!);
    }));

    static readonly Dictionary<float, Lazy<JsonElement>> Layers = Scales.ToDictionary(s => s, s => new Lazy<JsonElement>(() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Reference", "scaled",
            $"game-layers-map@{s.ToString(CultureInfo.InvariantCulture)}.json"))).RootElement));

    public static TheoryData<string> Names => new(Listed.Select(l => l.Name));

    public static TheoryData<string, float> Cases
    {
        get
        {
            var data = new TheoryData<string, float>();
            foreach (var scale in Scales)
                foreach (var (name, _) in Listed)
                    data.Add(name, scale);
            return data;
        }
    }

    [Fact]
    public void EveryListedStateIsCapturedAtBothScalesInItsSize()
    {
        foreach (var scale in Scales)
        {
            Assert.Equal(Listed.Select(l => l.Name).Order(), Captures[scale].Value.Keys.Order());
            Assert.Equal(Listed.Select(l => l.Name).Order(), Layers[scale].Value.EnumerateObject().Select(p => p.Name).Order());
            foreach (var (name, width) in Listed)
            {
                var state = Captures[scale].Value[name];
                Assert.Equal((width, 960), (state.GetProperty("width").GetInt32(), state.GetProperty("height").GetInt32()));
                var picture = ImageFile.Load(Golden.GoldenPath($"game-{name}{At(scale)}"));
                Assert.Equal(((int)MathF.Round(width * scale), (int)MathF.Round(960 * scale)), (picture.Width, picture.Height));
            }
        }
    }

    /// <summary>What each state is there to show, read from its markup: a capture made again must still show it.</summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void TheStateShowsWhatItIsFor(string name, float scale)
    {
        var state = Captures[scale].Value[name];
        var map = GameLayoutTests.Build(state, deviceScale: scale);
        UiElement Get(string id) => map.GetElementById(id) ?? throw new InvalidOperationException("no #" + id);
        string Text(string id) => Get(id).TextContent.Trim();
        bool Shown(string id) => !Get(id).HasAttribute("hidden");
        UiElement[] In(string id, Func<UiElement, bool> which) => [.. Get(id).Descendants().Where(which)];
        string Clock() => $"{Text("map-day")} {Text("map-clock")} {Text("map-light-label")}";
        // The land is painted: a note says so while it isn't.
        Assert.True(Shown("map-modal") && !Shown("map-charting"));
        Assert.Equal(name == "map-caravan-list", Shown("map-caravan-panel"));
        Assert.Equal(name == "map-caravan-trip", Shown("map-caravan-wagon"));
        Assert.Equal(name == "map-boat-trip", Shown("map-voyage"));
        // The hero's mark is hidden during a trip.
        Assert.Equal(name.EndsWith("-trip"), Get("map-character").GetAttribute("visibility") == "hidden");
        // Lit windows in the dark.
        Assert.Equal(name.StartsWith("map-night"), In("map-lanterns", e => e.Tag == "circle").Length > 0 && Get("map-night").GetAttribute("opacity") == "0.66");
        // Over the whole continent the regions' names show and the least zoom is reached.
        Assert.Equal(name == "map-night", Get("map-zoom-out").HasAttribute("disabled"));
        Assert.Equal(name == "map-night-town", Get("map-zoom-in").HasAttribute("disabled"));
        switch (name)
        {
            case "map-width-660" or "map-width-640":
                // The narrow layout gives the time a row of its own under the title.
                var time = map.QuerySelector(".map-time")!.Box!.ViewportRect;
                Assert.Equal(name == "map-width-640", time.Top > Get("map-title").Box!.ViewportRect.Bottom);
                Assert.Equal("Day 1 08:00 Daylight", Clock());
                break;
            case "map-caravan-list":
                var rows = In("map-caravan-list", e => e.Tag == "li");
                Assert.Equal(["Greenwatch", "Crownspire", "Stormhold", "Westport", "Lakespire", "Mirewatch"], rows.Select(r => r.Descendants().First(e => e.GetAttribute("class") == "caravan-name").TextContent));
                Assert.Equal([false, false, false, true, true, true], rows.Select(r => r.Descendants().Single(e => e.Tag == "button").HasAttribute("disabled")));
                Assert.Equal("Stormhold", Assert.Single(rows, r => r.GetAttribute("class") == "is-previewed").Descendants().First(e => e.GetAttribute("class") == "caravan-name").TextContent);
                Assert.Equal("Stormwake Hills · 232 km of road · 11.1 hours · 4 Gold · 64 Silver", rows[2].Descendants().First(e => e.GetAttribute("class") == "caravan-facts").TextContent);
                Assert.StartsWith("M", Get("map-caravan-route").GetAttribute("d"));
                break;
            case "map-caravan-trip":
                Assert.Equal("0.600", Get("map-caravan-wagon").GetAttribute("data-progress"));
                Assert.Equal("Day 12 15:37 Daylight", Clock());
                Assert.Equal("By caravan from Alderkeep to Stormhold… (click or Esc to skip)", Text("map-status"));
                break;
            case "map-boat-trip":
                Assert.Equal("0.600", Get("map-voyage").GetAttribute("data-progress"));
                Assert.Equal("Day 12 16:33 Daylight", Clock());
                Assert.Equal("Sailing from Seabridge to Emberhaven… (click or Esc to skip)", Text("map-status"));
                break;
            case "map-journey" or "map-journey-paused":
                Assert.Equal("Day 12 10:40 Daylight", Clock());
                var paused = name == "map-journey-paused";
                Assert.Equal(paused ? "Resume travel" : "Pause travel", Text("map-pause"));
                Assert.Equal((paused ? "Travel paused" : "Travelling") + " · Fastest route · 67.5 km remaining · 9h 39m · Arrive 20:19. Click to reroute, or hold the left mouse button to steer.", Text("map-instructions"));
                Assert.Equal("Fastest route set. Click another point, or hold the left mouse button to steer.", Text("map-status"));
                Assert.StartsWith("M", Get("map-route").GetAttribute("d"));
                break;
            default:
                Assert.Equal("Day 12 23:00 Night", Clock());
                break;
        }
        // The hero's ring is gold and the way is walked only while the journey goes on.
        Assert.Equal(name == "map-journey", Get("map-character").HasClass("is-travelling"));
        // The flag stands where the hero is going, and the journey can be paused or gone on with; in no other state.
        Assert.Equal(name.StartsWith("map-journey"), Shown("map-marker") && !Get("map-pause").HasAttribute("disabled"));
    }

    public static TheoryData<string, string, float> MarkCases
    {
        get
        {
            var data = new TheoryData<string, string, float>();
            foreach (var scale in Scales)
                foreach (var (name, mark, _, _) in Marks)
                    data.Add(name, mark, scale);
            return data;
        }
    }

    /// <summary>What of the map each state's picture must show: the mark, its colour, and at least how many square CSS px of it (about half of what it shows).</summary>
    static readonly (string Name, string Mark, uint Colour, int Area)[] Marks =
    [
        ("map-width-660", "map-character", 0x5e2620, 80),
        ("map-width-640", "map-character", 0x5e2620, 80),
        ("map-caravan-list", "map-caravan-route", 0xffd98a, 600),
        ("map-caravan-trip", "map-caravan-wagon", 0xe8d6aa, 120),
        ("map-boat-trip", "map-voyage", 0x5a3a24, 70),
        ("map-night-town", "map-lanterns", 0xffcf75, 130),
        ("map-night", "map-region-names", 0xf4e6c4, 24),
        // The night lies over everything: the sea's colour under it.
        ("map-night", "map-night", 0x1a2d40, 250000),
        // The way's dashes, the flag's cloth, and the hero's ring: gold on the way, pale at rest.
        ("map-journey", "map-route", 0xe8d8ad, 250),
        ("map-journey", "map-marker", 0x8a2c22, 45),
        ("map-journey", "map-character", 0xffe171, 170),
        ("map-journey-paused", "map-route", 0xe8d8ad, 250),
        ("map-journey-paused", "map-marker", 0x8a2c22, 45),
        ("map-journey-paused", "map-character", 0xfff2c6, 70),
    ];

    /// <summary>The paint test takes the browser's own pixels for the land, so a picture without the map's marks (as game-map's) would pass it.</summary>
    [Theory]
    [MemberData(nameof(MarkCases))]
    public void ThePictureShowsTheMapsMark(string name, string mark, float scale)
    {
        var (_, _, colour, area) = Marks.Single(m => m.Name == name && m.Mark == mark);
        var row = Captures[scale].Value[name].GetProperty("marks").EnumerateArray().Single(r => r[0].GetString() == mark);
        var picture = ImageFile.Load(Golden.GoldenPath($"game-{name}{At(scale)}"));
        var (left, top, right, bottom) = Edges(row);
        var count = 0;
        for (var y = Math.Max(0, (int)(top * scale)); y < Math.Min(picture.Height, bottom * scale); y++)
            for (var x = Math.Max(0, (int)(left * scale)); x < Math.Min(picture.Width, right * scale); x++)
            {
                var pixel = picture.Pixels.AsSpan((y * picture.Width + x) * 4, 3);
                if (Math.Abs(pixel[0] - (int)(colour >> 16)) <= 4 && Math.Abs(pixel[1] - (int)(colour >> 8 & 255)) <= 4 && Math.Abs(pixel[2] - (int)(colour & 255)) <= 4)
                    count++;
            }
        Assert.True(count >= area * scale * scale, $"{name}@{scale}: {count / scale / scale:0} square px of #{colour:x6} in {mark}, not {area}");
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheWindowLaysOutLikeTheBrowser(string name, float scale)
    {
        var state = Captures[scale].Value[name];
        // The ☰ of the page's "Field tools" button, shown behind the window when it is narrow: the reference PC draws it from a
        // font the tests don't have (the port has an icon of its own for it).
        var problems = LayoutReferenceTests.Compare(GameLayoutTests.Build(state, deviceScale: scale), state).Where(p => !p.Contains("\"☰\"")).ToList();
        Assert.True(problems.Count == 0, $"{name}@{scale}: {problems.Count} differences\n" + string.Join("\n", problems.Take(40)));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheWindowPaintsLikeTheBrowser(string name, float scale)
    {
        var state = Captures[scale].Value[name];
        var image = GamePaintTests.Render(gpu.Device, state, scale);
        var golden = ImageFile.Load(Golden.GoldenPath($"game-{name}{At(scale)}"));
        // The land and its marks (a canvas and inline SVG) become the port's 3D map: those areas take the browser's pixels,
        // but not where the caravan's list lies over them. Its ground is nine tenths opaque, so the land behind it stays
        // within the comparison's tolerance.
        var list = Row(state, "map-caravan-panel");
        foreach (var row in state.GetProperty("elements").EnumerateArray().Where(r => r.ValueKind == JsonValueKind.Array && r[0].GetString() == "svg").Select(Edges))
            for (var y = Math.Max(0, (int)MathF.Floor(row.Top * scale)); y < Math.Min(image.Height, (int)MathF.Ceiling(row.Bottom * scale)); y++)
                for (var x = Math.Max(0, (int)MathF.Floor(row.Left * scale)); x < Math.Min(image.Width, (int)MathF.Ceiling(row.Right * scale)); x++)
                {
                    if (list is { } l && x >= l.Left * scale && x + 1 <= l.Right * scale && y >= l.Top * scale && y + 1 <= l.Bottom * scale)
                        continue;
                    golden.Pixels.AsSpan((y * golden.Width + x) * 4, 4).CopyTo(image.Pixels.AsSpan((y * image.Width + x) * 4, 4));
                }
        // At most 0.04 % of the pixels differ (the speed buttons' thin rounded borders); the other game screens' 3 % would let the whole list go wrong.
        Golden.Match($"game-{name}{At(scale)}", image, tolerance: 24, maxDifferentRatio: 0.002);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheWindowCompositesLikeChromium(string name, float scale) =>
        CompositingReferenceTests.Check(Captures[scale].Value[name], Layers[scale].Value.GetProperty(name), name, scale, row => name switch
        {
            // Chromium's layer of the page behind the window is 7 px wider than the window there (no element's box reaches past
            // it); the engine's is as wide as the window.
            "map-width-640" when row.Name == "#document" => row with { Quad = row.Quad with { Width = 640 * scale } },
            // At scale 1 Chromium puts some of the map's names and marks, and the compass and the scale bar over them, into
            // layers of their own, so that text under them keeps its LCD antialiasing. The engine paints an inline SVG as one
            // picture. All of it lies on the land, which is 3D in the port.
            "map-boat-trip" or "map-night-town" when scale == 1 =>
                row.Name.StartsWith("svg id='regional-map'") ? row with { Lcd = "background-color-not-opaque" }
                : Regex.IsMatch(row.Name, "^(g|path|text)\\b|class='map-(compass|scale-bar)'") ? null : row,
            _ => row,
        });

    [Theory]
    [MemberData(nameof(Names))]
    public void ThePointerHitsWhatTheBrowserHits(string name) => GameHitTests.Check(Captures[1].Value[name], name, output);

    static (float Left, float Top, float Right, float Bottom) Edges(JsonElement row)
    {
        float x = row[1].GetSingle(), y = row[2].GetSingle();
        return (x, y, x + row[3].GetSingle(), y + row[4].GetSingle());
    }

    /// <summary>The browser's box of the element with this id, null when it has none.</summary>
    static (float Left, float Top, float Right, float Bottom)? Row(JsonElement state, string id)
    {
        var document = GameLayoutTests.Build(state);
        var index = document.AllElements().ToList().FindIndex(e => e.Id == id);
        var edges = Edges(state.GetProperty("elements")[index]);
        return edges.Right > edges.Left ? edges : null;
    }
}
