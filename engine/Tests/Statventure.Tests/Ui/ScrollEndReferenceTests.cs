using System.Globalization;
using System.Text;
using System.Text.Json;
using Statventure.Core;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Tests.Ui;

/// <summary>A page of scrollers scrolled to their ends, captured as Chromium's main frame: its size in CSS px, whole device pixels at every config used; <see cref="ScrollY"/> the page's own scroll.</summary>
public sealed record ScrollEndFixture(string Name, int Width, int Height, string Css, string Html, int ScrollY = 0);

/// <summary>
/// Where a scroller ends (GM3 step 23; Docs/Compositing-Port.md, "Where a scroller ends"): Blink's largest scroll offset
/// is the contents size less the visible size, each in whole device pixels of its own
/// (<c>PaintLayerScrollableArea::MaximumScrollOffsetInt</c>), not their difference rounded, so a scroller whose content and
/// padding box end at different fractions of a pixel ends a pixel short of, or past, that. Pages of scrollers with
/// fractional heights and widths, at fractional places, with borders, padding, scrollbars, content shorter than the box,
/// a box under a pixel, the page itself; each scrolled to 100000 (PaintReference's <c>data-scroll-top</c> and
/// <c>data-scroll-left</c>, <c>scrollY</c>), so each side stops at its own end. The references are Chromium 152's, made by
/// Tools/Scripts/make-scaled-paint-references.sh &lt;scale&gt; &lt;page zoom&gt; scroll-end-fixtures.json (every
/// element's box: Reference/scaled/ui-scroll-end-*@&lt;config&gt;.json; the pictures at 1 and 1.65:
/// Golden/ui-scroll-end-*@&lt;scale&gt;.png) and make-scaled-layout-references.sh &lt;scale&gt; &lt;page zoom&gt;
/// scroll-end-fixtures.json (each element's client and scroll sizes: Reference/scaled/layout-scroll-end-*@&lt;config&gt;.json)
/// at 1, 1.25, 1.5, 1.65, 1.75 and 1.65 with a page zoom of 1.2.
/// </summary>
[Collection("GPU")]
public class ScrollEndReferenceTests(GpuFixture gpu)
{
    const string Base = """
        html { background: #f4efe2; }
        body { margin: 0; font: 13px/20px Lato; color: #222; }
        .s { position: absolute; width: 30px; overflow: hidden; background: #ddd; }
        .s.w { width: 60px; }
        .c { background: #9bd; }
        .r { text-align: right; }
        """;

    static string Css(float value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Lines of text, 20 px each: the content's end shows where each side stopped.</summary>
    static string Lines(int count) => string.Join("<br>", Enumerable.Range(1, count));

    /// <summary>
    /// 72 scrollers with <c>overflow: hidden</c>: padding boxes 100 px plus a fraction, contents 300 px plus a fraction (0,
    /// 0.25, 0.3, 0.5, 0.6, 0.75 each), at whole and half pixel tops. The engine's earlier end (the difference rounded)
    /// missed Chromium's in 89 of 390 such scrollers over the five scales; one snapped from the scroller's place on the page
    /// would miss 98.
    /// </summary>
    static readonly ScrollEndFixture Fractions = MakeFractions();

    static ScrollEndFixture MakeFractions()
    {
        float[] fractions = [0, 0.25f, 0.5f, 0.75f, 0.3f, 0.6f];
        var html = new StringBuilder();
        var i = 0;
        foreach (var place in new[] { 0f, 0.5f })
            foreach (var content in fractions)
                foreach (var box in fractions)
                {
                    var left = 10 + i % 24 * 40;
                    var top = 10 + i / 24 * 150 + place;
                    html.Append($"""<div class="s" id="f{i}" style="left: {left}px; top: {Css(top)}px; height: {Css(100 + box)}px" data-scroll-top="100000"><div class="c" style="height: {Css(300 + content)}px">{Lines(15)}</div></div>""").Append('\n');
                    i++;
                }
        return new("scroll-end-fractions", 1000, 500, Base, html.ToString());
    }

    /// <summary>
    /// Scrollers of other kinds, each scrolled to 100000: borders (the padding box's offset, whole device pixels), fractional
    /// padding, <c>overflow: auto</c> and <c>scroll</c> with their scrollbars (the visible size without them), overflows of
    /// under a pixel to two, content shorter than the box (nowhere to go), a box and its content under a pixel (the contents
    /// at least one pixel: <c>SnapSizeToPixel</c>), a box and its content of 1/16 device px or less (none: the pixel is only
    /// for more than 4/64), the horizontal axis at fractional places, and both axes at once. (An
    /// <c>overflow: auto</c> box overflowing by under a pixel isn't here: Chromium gives it no scrollbar where its rounded
    /// sizes are equal, the engine one; Docs/Compositing-Port.md, "Where a scroller ends".)
    /// </summary>
    static readonly ScrollEndFixture Kinds = MakeKinds();

    static ScrollEndFixture MakeKinds()
    {
        (string Id, string Style, float Content, int Lines)[] vertical =
        [
            ("b0", "border: 1px solid #555; height: 100.6px", 300.3f, 15),
            ("b1", "border: 3px solid #555; height: 100.3px", 300.6f, 15),
            ("p0", "padding: 0.3px 0 0.4px; height: 100px", 300.25f, 15),
            ("p1", "padding: 5.6px 0 3.3px; height: 100.25px", 300, 15),
            ("a0", "overflow: auto; height: 100.6px", 300.3f, 15),
            ("a1", "overflow: auto; height: 100.3px", 300.6f, 15),
            ("a2", "overflow: scroll; height: 100.6px", 300.3f, 15),
            ("t0", "height: 100.6px", 100.9f, 5),
            ("t1", "height: 100px", 100.4f, 5),
            ("t2", "height: 100.6px", 101.4f, 5),
            ("t3", "overflow: scroll; height: 100.6px", 101.4f, 5),
            ("short", "height: 100.6px", 60.3f, 3),
            ("sub", "height: 0.1px", 0.25f, 0),
        ];
        var html = new StringBuilder();
        for (var k = 0; k < vertical.Length; k++)
        {
            var (id, style, content, lines) = vertical[k];
            html.Append($"""<div class="s w" id="{id}" style="left: {10 + k * 70}px; top: 10.3px; {style}" data-scroll-top="100000"><div class="c" style="height: {Css(content)}px">{Lines(lines)}</div></div>""").Append('\n');
        }
        html.Append($"""<div class="s w" id="both" style="left: {10 + vertical.Length * 70}px; top: 10.3px; overflow: scroll; height: 100.6px" data-scroll-left="100000" data-scroll-top="100000"><div class="c r" style="width: 200.6px; height: 300.25px">{Lines(15)}</div></div>""").Append('\n');
        (float Width, float Content)[] horizontal = [(100.3f, 300.6f), (100.6f, 300.3f), (100.75f, 300.25f), (100.25f, 300.75f), (100, 300.5f), (100.5f, 300)];
        for (var k = 0; k < horizontal.Length; k++)
        {
            var (width, content) = horizontal[k];
            var left = 10 + k * 160 + 0.5f * (k % 2);
            html.Append($"""<div class="s" id="x{k}" style="left: {Css(left)}px; top: 150px; width: {Css(width)}px; height: 40px" data-scroll-left="100000"><div class="c r" style="width: {Css(content)}px; height: 20px">end {k}</div></div>""").Append('\n');
        }
        // 0.02 CSS px is 1.3/64 to 2.5/64 device px at the scales here (1 to 1.65 × 1.2).
        html.Append("""<div class="s" id="tiny" style="left: 940px; top: 150px; height: 0.02px" data-scroll-top="100000"><div class="c" style="height: 0.02px"></div></div>""").Append('\n');
        return new("scroll-end-kinds", 1000, 300, Base, html.ToString());
    }

    /// <summary>The page itself scrolled to its end (the viewport: a whole number of device pixels), its content a fraction past one.</summary>
    static readonly ScrollEndFixture Page = new("scroll-end-page", 400, 300, Base + """
        .long { margin: 7.3px 11px 0; height: 1000.6px; background: #9bd; padding: 0 9px; }
        """, $"""<div class="long">{Lines(50)}</div>""", ScrollY: 100000);

    public static readonly ScrollEndFixture[] All = [Fractions, Kinds, Page];

    const float Tolerance = 0.002f;

    static readonly (float Scale, float PageZoom)[] Configs = [(1, 1), (1.25f, 1), (1.5f, 1), (1.65f, 1), (1.75f, 1), (1.65f, 1.2f)];
    static readonly float[] PaintScales = [1, 1.65f];

    static string ReferenceDirectory => Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Reference");

    static string ConfigName(float scale, float pageZoom) =>
        scale.ToString(CultureInfo.InvariantCulture) + (pageZoom == 1 ? "" : "x" + pageZoom.ToString(CultureInfo.InvariantCulture));

    public static TheoryData<string, float, float> ConfigCases
    {
        get
        {
            var data = new TheoryData<string, float, float>();
            foreach (var fixture in All)
                foreach (var (scale, pageZoom) in Configs)
                    data.Add(fixture.Name, scale, pageZoom);
            return data;
        }
    }

    public static TheoryData<string, float> PaintCases
    {
        get
        {
            var data = new TheoryData<string, float>();
            foreach (var fixture in All)
                foreach (var scale in PaintScales)
                    data.Add(fixture.Name, scale);
            return data;
        }
    }

    [Fact]
    public void TheFixtureListIsUpToDate()
    {
        var path = Path.Combine(ReferenceDirectory, "scroll-end-fixtures.json");
        var json = JsonSerializer.Serialize(All.Select(f => new { name = f.Name, width = f.Width, height = f.Height, css = f.Css, html = f.Html, scrollY = f.ScrollY, gameFonts = true, mainFrame = true }));
        if (!File.Exists(path) || File.ReadAllText(path) != json)
            File.WriteAllText(path, json);
        Assert.Equal(All.Length, All.Select(f => f.Name).Distinct().Count());
    }

    /// <summary>The fixture as the engine shows it, at a device scale and a page zoom, every scroller scrolled as PaintReference scrolls it.</summary>
    public static UiDocument Build(ScrollEndFixture fixture, float scale, float pageZoom = 1)
    {
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(fixture.Width * pageZoom, fixture.Height * pageZoom);
        document.SetZoom(scale, pageZoom);
        document.AddStylesheet(fixture.Css, fixture.Name);
        Markup.SetInnerHtml(document.Body, fixture.Html);
        document.Update(0);
        foreach (var element in document.AllElements().ToList())
        {
            if (element.GetAttribute("data-scroll-left") is { } left)
                element.ScrollLeft = float.Parse(left, CultureInfo.InvariantCulture);
            if (element.GetAttribute("data-scroll-top") is { } top)
                element.ScrollTop = float.Parse(top, CultureInfo.InvariantCulture);
        }
        document.ScrollPosition = new System.Numerics.Vector2(0, fixture.ScrollY);
        document.Update(0);
        return document;
    }

    static JsonElement Reference(string kind, string name, string config, string script)
    {
        var path = Path.Combine(ReferenceDirectory, "scaled", $"{kind}-{name}@{config}.json");
        if (!File.Exists(path))
            throw new FileNotFoundException($"run Tools/Scripts/{script} <scale> <page zoom> scroll-end-fixtures.json to capture the fixtures in Chromium", path);
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement;
    }

    /// <summary>Every box where Chromium has it, to a fraction of 1/64 device px: a scroller a pixel short of or past Chromium's end moves its content by that pixel.</summary>
    [Theory]
    [MemberData(nameof(ConfigCases))]
    public void EveryBoxIsChromiums(string name, float scale, float pageZoom)
    {
        var fixture = All.Single(f => f.Name == name);
        var config = ConfigName(scale, pageZoom);
        var reference = Reference("ui", name, config, "make-scaled-paint-references.sh");
        var document = Build(fixture, scale, pageZoom);
        var zoom = document.Zoom;
        var elements = new List<UiElement> { document.Body };
        elements.AddRange(document.Body.Descendants().OfType<UiElement>());
        Assert.Equal(reference.GetArrayLength(), elements.Count);
        var problems = new List<string>();
        for (var i = 0; i < elements.Count; i++)
        {
            var want = reference[i];
            Assert.Equal(want[0].GetString(), elements[i].Tag);
            var expected = new RectF(want[1].GetSingle(), want[2].GetSingle(), want[3].GetSingle(), want[4].GetSingle());
            var got = elements[i].GetBoundingClientRect();
            float[] off = [got.X - expected.X, got.Y - expected.Y, got.Width - expected.Width, got.Height - expected.Height];
            if (off.Any(d => MathF.Abs(d) * zoom > Tolerance))
                problems.Add($"#{i} {elements[i].Tag}#{elements[i].Id}.{elements[i].ClassName}: ({got.X * zoom:0.####}, {got.Y * zoom:0.####}, {got.Width * zoom:0.####}×{got.Height * zoom:0.####}) device px, Chromium ({expected.X * zoom:0.####}, {expected.Y * zoom:0.####}, {expected.Width * zoom:0.####}×{expected.Height * zoom:0.####})");
        }
        Assert.True(problems.Count == 0, $"{name}@{config}: {problems.Count} boxes off Chromium's\n" + string.Join("\n", problems.Take(30)));
    }

    /// <summary>
    /// Each scroller's values as Chromium's: <c>clientWidth</c>, <c>clientHeight</c>, <c>scrollWidth</c>,
    /// <c>scrollHeight</c> (whole CSS px), and the largest <c>scrollLeft</c> and <c>scrollTop</c>, the offset it stopped at
    /// (Chromium's from its content's place in the scroller), in whole device pixels; the page's own as well.
    /// </summary>
    [Theory]
    [MemberData(nameof(ConfigCases))]
    public void EachEndIsChromiums(string name, float scale, float pageZoom)
    {
        var fixture = All.Single(f => f.Name == name);
        var config = ConfigName(scale, pageZoom);
        var reference = Reference("layout", name, config, "make-scaled-layout-references.sh").GetProperty("elements");
        var document = Build(fixture, scale, pageZoom);
        var zoom = document.Zoom;
        var elements = new List<UiElement> { document.Root, document.Body };
        elements.AddRange(document.Body.Descendants().OfType<UiElement>());
        Assert.Equal(reference.GetArrayLength(), elements.Count);
        var problems = new List<string>();
        var scrollers = 0;
        for (var i = 0; i < elements.Count; i++)
        {
            var element = elements[i];
            var want = reference[i];
            var isScroller = element == document.Root || element.HasAttribute("data-scroll-top") || element.HasAttribute("data-scroll-left");
            if (!isScroller)
                continue;
            scrollers++;
            int[] got = [element.ClientWidth, element.ClientHeight, element.ScrollWidth, element.ScrollHeight];
            int[] expected = [want[5].GetInt32(), want[6].GetInt32(), want[7].GetInt32(), want[8].GetInt32()];
            if (!got.SequenceEqual(expected))
                problems.Add($"{element.Tag}#{element.Id}: client {got[0]}×{got[1]}, scroll {got[2]}×{got[3]}; Chromium's client {expected[0]}×{expected[1]}, scroll {expected[2]}×{expected[3]}");
            // The offset it stopped at, in device px: the page's from the body's place in the window (its place in the
            // document less the offset), a scroller's from its content's in it (less the scroller's border and padding).
            float chromiumLeft, chromiumTop;
            if (element == document.Root)
            {
                var body = reference[1];
                var place = document.Body.GetBoundingClientRect();
                chromiumLeft = (place.X + element.ScrollLeft - body[1].GetSingle()) * zoom;
                chromiumTop = (place.Y + element.ScrollTop - body[2].GetSingle()) * zoom;
            }
            else
            {
                var box = element.Box!;
                var content = reference[i + 1];
                chromiumLeft = (want[1].GetSingle() - content[1].GetSingle()) * zoom + box.Border.Left + box.Padding.Left;
                chromiumTop = (want[2].GetSingle() - content[2].GetSingle()) * zoom + box.Border.Top + box.Padding.Top;
            }
            var engine = new System.Numerics.Vector2(element.ScrollLeft, element.ScrollTop) * zoom;
            if (MathF.Abs(engine.X - chromiumLeft) > Tolerance || MathF.Abs(engine.Y - chromiumTop) > Tolerance)
                problems.Add($"{element.Tag}#{element.Id}: ends at ({engine.X:0.####}, {engine.Y:0.####}) device px, Chromium at ({chromiumLeft:0.####}, {chromiumTop:0.####})");
        }
        Assert.True(scrollers > 0);
        Assert.True(problems.Count == 0, $"{name}@{config}: {problems.Count} of {scrollers} scrollers off Chromium's\n" + string.Join("\n", problems.Take(30)));
    }

    [Theory]
    [MemberData(nameof(PaintCases))]
    public void ThePagePaintsLikeChromium(string name, float scale)
    {
        var fixture = All.Single(f => f.Name == name);
        var document = Build(fixture, scale);
        var image = PaintReferenceTests.Render(gpu.Device, document, (int)MathF.Round(fixture.Width * scale), (int)MathF.Round(fixture.Height * scale));
        Golden.Match($"ui-{name}@{ConfigName(scale, 1)}", image, tolerance: 12, maxDifferentRatio: 0.002);
    }
}
