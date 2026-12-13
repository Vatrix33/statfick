using System.Globalization;
using System.Text;
using System.Text.Json;
using Statventure.Imaging;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;
using Statventure.UI.Paint;

namespace Statventure.Tests.Ui;

/// <summary>A page of long lists in scrollers, captured as Chromium's main frame: its size in CSS px (multiples of 20); <see cref="ScrollY"/> the page's own scroll.</summary>
public sealed record LongListFixture(string Name, int Width, int Height, string Css, string Html, int ScrollY = 0);

/// <summary>
/// What the painter paints of a long list (GM3 step 10, the user's Q12; Docs/Compositing-Port.md, "What the painter
/// paints"): Blink's cull rects (<see cref="CullRect"/>), a scroller's contents painted only within its view grown by 4000
/// px along the axes it scrolls, each box, line and item left out when its ink misses. The pages: an entry list as the
/// editor's was before P37 (rows that clip, half a row at each edge), rows whose ink crosses the view's edges from outside
/// (box and text shadows, outlines, decorations, glyphs taller than their line) and two whose shadows land in the view from
/// more than 4000 px away, and the page itself scrolled with a panel of scrollers (one that only clips, a horizontal one,
/// lines of text, positioned and transformed rows). The references are Chromium 152's, made by
/// Tools/Scripts/make-scaled-paint-references.sh &lt;scale&gt; 1 long-list-fixtures.json at 1 and 1.65
/// (Golden/ui-long-list-*@&lt;scale&gt;.png); the engine paints them as Chromium does, and paints them the same to the
/// byte with its cull rects, without their expansion, and without culling. Then the rules one at a time on small pages:
/// which rows a traversal paints (its hit regions) under each kind of cull rect, what it culls and how often, and each kind
/// of ink that reaches past its box, on a row just outside the view.
/// </summary>
[Collection("GPU")]
public class LongListReferenceTests(GpuFixture gpu)
{
    const string Base = """
        html { background: #f4efe2; }
        body { margin: 0; font: 13px/22px Lato; color: #2b2622; }
        """;

    /// <summary>An entry list as the editor's made it before P37: every row an element, a flex row that clips, a name, marks and a kind, with ellipses.</summary>
    static readonly LongListFixture Entries = MakeEntries();

    /// <summary>The entry list's rows, the scroll that puts a row half out at each edge (100 rows and 3 px down).</summary>
    const int EntryRows = 300, EntryScroll = 100 * 22 + 3;

    static LongListFixture MakeEntries()
    {
        var html = new StringBuilder($"""<div class="pane" data-scroll-top="{EntryScroll}">""");
        for (var i = 0; i < EntryRows; i++)
        {
            var name = i % 7 == 3 ? $"glyphs/gjpqy-Åg-{i:000}" : $"rooms/r{i / 100:00}/room-{i:0000}-with-a-long-name";
            html.Append($"""<div class="i{(i == 101 ? " sel" : "")}"><b>{name}</b><i>{(i % 5 == 0 ? "•" : "")}</i><u>Room</u></div>""");
        }
        html.Append("</div>");
        return new("long-list-entries", 360, 440, Base + """
            .pane { position: absolute; left: 20px; top: 20px; width: 300px; height: 400px; overflow: auto; background: #fbf8f1; }
            .i { height: 22px; padding: 0 8px 0 28px; overflow: hidden; white-space: nowrap; display: flex; }
            .i b { flex: 1 1 auto; min-width: 0; overflow: hidden; text-overflow: ellipsis; font-weight: 400; }
            .i i { flex: none; margin-left: 4px; color: #c0612b; font-style: normal; }
            .i u { flex: 0 1 auto; min-width: 0; max-width: 55%; margin-left: 8px; overflow: hidden; color: #8a8178; text-overflow: ellipsis; text-decoration: none; }
            .i.sel { background: #f3dcc8; }
            """, html.ToString());
    }

    /// <summary>The ink list's view: from 6017 px, 360 px tall; its rows 24 px tall every 36 px from 12 px.</summary>
    const int InkScroll = 6017, InkRows = 400;

    /// <summary>
    /// Rows whose ink crosses the view's edges from outside: above it (ink reaching down), below it (ink reaching up), and
    /// two far away whose shadows land in the view (a box shadow from a row 5500 px below, a text shadow from one 5600 px
    /// above: Blink paints them for their ink overflow).
    /// </summary>
    static readonly LongListFixture Ink = MakeInk();

    static LongListFixture MakeInk()
    {
        var kinds = new Dictionary<int, string>
        {
            [10] = "fart", [163] = "dec", [164] = "tsd", [165] = "shd", [166] = "ol dec", [167] = "big", [168] = "ov",
            [175] = "ov", [176] = "big", [177] = "ol", [178] = "shu", [179] = "tsu", [330] = "far",
        };
        var html = new StringBuilder($"""<div class="pane" data-scroll-top="{InkScroll}">""");
        for (var i = 0; i < InkRows; i++)
            html.Append($"""<div class="r {kinds.GetValueOrDefault(i, "")}">Row {i} Ågjpqy fly</div>""");
        html.Append("</div>");
        return new("long-list-ink", 400, 400, Base + """
            .pane { position: absolute; left: 20px; top: 20px; width: 340px; height: 360px; overflow: auto; background: #fbf8f1; }
            .r { height: 24px; margin: 12px 30px; padding: 0 6px; font: 15px/24px Lato; background: #e8dcc4; }
            .shd { box-shadow: 0 40px 4px #6a3; }
            .shu { box-shadow: 0 -44px 4px 1px #36a; }
            .tsd { text-shadow: 0 80px 2px #a3c; }
            .tsu { text-shadow: 0 -80px 2px #c63; }
            .ol { outline: 3px solid #c33; outline-offset: 6px; }
            .dec { text-decoration: underline 3px #333; text-underline-offset: 9px; }
            .ov { text-decoration: overline 2px #393; }
            .big { font-size: 40px; }
            .far { box-shadow: 0 -5700px 0 #d44; }
            .fart { text-shadow: 0 5800px 0 #44d; }
            """, html.ToString());
    }

    /// <summary>
    /// The page itself scrolled 5003 px down a column of rows, under a fixed panel of scrollers: one that only clips (the
    /// user can't scroll it: no expansion), a horizontal one, a paragraph of lines, rows that are layers (positioned,
    /// some transformed).
    /// </summary>
    static readonly LongListFixture Page = MakePage();

    static LongListFixture MakePage()
    {
        var html = new StringBuilder();
        for (var i = 0; i < 400; i++)
            html.Append($"""<div class="p">Page row {i} — gjpqy</div>""");
        html.Append("""<div class="panel"><div class="h" data-scroll-top="503">""");
        for (var i = 0; i < 60; i++)
            html.Append($"<div>Clipped {i}</div>");
        html.Append("""</div><div class="x" data-scroll-left="1601">""");
        for (var i = 0; i < 80; i++)
            html.Append($"<span>{i}</span>");
        // (The lines in a paragraph of their own: the engine paints a scroller's own lines where they are unscrolled; and the
        // transformed layers short of the scroller's edge: the engine leaves a transform out of its scroller's scrollable
        // overflow, where Chromium gives it a scrollbar. Faults found here and not this step's: Docs/Compositing-Port.md,
        // "What the painter paints".)
        html.Append("""</div><div class="t" data-scroll-top="805"><p>""");
        html.Append(string.Join("<br>", Enumerable.Range(0, 80).Select(i => $"Line {i} of the paragraph")));
        html.Append("""</p></div><div class="rel" data-scroll-top="507">""");
        for (var i = 0; i < 50; i++)
            html.Append($"""<div class="{(i % 5 == 2 ? "m" : "")}">Layer {i}</div>""");
        html.Append("</div></div>");
        return new("long-list-page", 400, 400, Base + """
            .p { height: 29px; border-bottom: 1px solid #c8bca4; padding-left: 12px; line-height: 30px; }
            .panel { position: fixed; left: 200px; top: 0; width: 200px; height: 400px; background: #e9e1cf; }
            .h, .x, .t, .rel { margin: 8px 10px; background: #fbf8f1; }
            .h { height: 82px; overflow: hidden; }
            .x { height: 40px; overflow-x: auto; overflow-y: hidden; white-space: nowrap; }
            .x span { display: inline-block; width: 40px; text-align: center; border-right: 1px solid #c8bca4; }
            .t { height: 110px; overflow: auto; line-height: 20px; }
            .t p { margin: 0; }
            .rel { height: 100px; overflow: auto; }
            .rel div { position: relative; height: 20px; padding-left: 6px; }
            .rel .m { transform: translateX(14px); margin-right: 20px; background: #f3dcc8; }
            """, html.ToString(), ScrollY: 5003);
    }

    public static readonly LongListFixture[] All = [Entries, Ink, Page];

    static readonly float[] Scales = [1, 1.65f];

    static string ReferenceDirectory => Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Reference");

    static string ScaleName(float scale) => scale.ToString(CultureInfo.InvariantCulture);

    public static TheoryData<string, float> Cases
    {
        get
        {
            var data = new TheoryData<string, float>();
            foreach (var fixture in All)
                foreach (var scale in Scales)
                    data.Add(fixture.Name, scale);
            return data;
        }
    }

    [Fact]
    public void TheFixtureListIsUpToDate()
    {
        var path = Path.Combine(ReferenceDirectory, "long-list-fixtures.json");
        var json = JsonSerializer.Serialize(All.Select(f => new { name = f.Name, width = f.Width, height = f.Height, css = f.Css, html = f.Html, scrollY = f.ScrollY, gameFonts = true, mainFrame = true }));
        if (!File.Exists(path) || File.ReadAllText(path) != json)
            File.WriteAllText(path, json);
        Assert.Equal(All.Length, All.Select(f => f.Name).Distinct().Count());
    }

    /// <summary>The fixture as the engine shows it at a device scale, every scroller scrolled as PaintReference scrolls it.</summary>
    public static UiDocument Build(LongListFixture fixture, float scale)
    {
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(fixture.Width, fixture.Height);
        document.SetZoom(scale, 1);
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

    RgbaImage Render(LongListFixture fixture, float scale, Action<UiPainter>? setUp = null) =>
        PaintReferenceTests.Render(gpu.Device, Build(fixture, scale), (int)MathF.Round(fixture.Width * scale), (int)MathF.Round(fixture.Height * scale), setUp);

    [Theory]
    [MemberData(nameof(Cases))]
    public void ThePagePaintsLikeChromium(string name, float scale)
    {
        var fixture = All.Single(f => f.Name == name);
        Golden.Match($"ui-{name}@{ScaleName(scale)}", Render(fixture, scale), tolerance: 12, maxDifferentRatio: 0.002);
    }

    /// <summary>
    /// What culling leaves out can't be seen: the page painted with Blink's cull rects, with them not expanded (the view
    /// alone: every box, line and item whose ink misses it left out, so an ink bound short of what is drawn shows), and
    /// without culling, the same to the byte.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void CullingChangesNoPixel(string name, float scale)
    {
        var fixture = All.Single(f => f.Name == name);
        var unculled = Render(fixture, scale, painter => painter.Culls = false);
        var culled = Render(fixture, scale);
        var tight = Render(fixture, scale, painter => painter.ExpandsCullRects = false);
        Assert.True(unculled.Pixels.AsSpan().SequenceEqual(culled.Pixels), $"{name}@{scale}: culled with expansion, {Differing(unculled, culled)} pixels differ");
        Assert.True(unculled.Pixels.AsSpan().SequenceEqual(tight.Pixels), $"{name}@{scale}: culled to the view, {Differing(unculled, tight)} pixels differ");
    }

    /// <summary>The image's top left corner, <paramref name="width"/> × <paramref name="height"/> pixels.</summary>
    static RgbaImage Crop(RgbaImage image, int width, int height)
    {
        var crop = new RgbaImage(width, height);
        for (var y = 0; y < height; y++)
            image.Pixels.AsSpan(y * image.Width * 4, width * 4).CopyTo(crop.Pixels.AsSpan(y * width * 4));
        return crop;
    }

    static int Differing(RgbaImage a, RgbaImage b)
    {
        var count = 0;
        for (var i = 0; i < a.Pixels.Length; i += 4)
            if (!a.Pixels.AsSpan(i, 4).SequenceEqual(b.Pixels.AsSpan(i, 4)))
                count++;
        return count;
    }

    /// <summary>
    /// A pane of rows (22 px, clipping; the entry list's) at the top and scrolled to the middle and the end, with 29 rows
    /// and with 2,021: the rows painted are exactly those that meet the cull rect, Blink's (the view, 400 px, grown by 4000
    /// px each way the pane scrolls, within its contents: at most 383 rows however long the list) or, not expanded, the view
    /// alone (at most 20). A row's ink is its box here (it clips, and has no shadow or outline).
    /// </summary>
    [Theory]
    [InlineData(29, 1f)]
    [InlineData(2021, 1f)]
    [InlineData(2021, 1.65f)]
    public void OnlyTheRowsInTheCullRectArePainted(int count, float scale)
    {
        var html = new StringBuilder("""<div class="pane">""");
        for (var i = 0; i < count; i++)
            html.Append($"""<div class="i" id="r{i}"><b>row {i}</b><u>Room</u></div>""");
        html.Append("</div>");
        var fixture = Entries with { Html = html.ToString() };
        var document = Build(fixture, scale);
        var pane = document.Body.Children.OfType<UiElement>().Single();
        var contents = count * 22;
        foreach (var scroll in new[] { 0, contents / 2 + 5, contents })
        {
            pane.ScrollTop = scroll;
            document.Update(0);
            var top = pane.ScrollTop;
            foreach (var expands in new[] { true, false })
            {
                using var painter = new UiPainter(document) { ExpandsCullRects = expands };
                painter.RecordHitRegions();
                var painted = painter.HitRegions.Select(r => r.Box.Element?.Id).Where(id => id is not null && id.StartsWith('r')).Distinct().Select(id => int.Parse(id![1..])).Order().ToList();
                // The cull rect in the pane's contents (CSS px): the view, or the view grown by 4000 px, cut to the contents.
                var (from, to) = expands && contents > 400 ? (MathF.Max(0, top - 4000), MathF.Min(contents, top + 400 + 4000)) : (top, top + 400);
                // (At 1.65 rows and edges fall within device pixels, each enclosed: a row touching an edge's pixel may be in.)
                var slack = scale == 1 ? 0 : 1;
                var expected = Enumerable.Range(0, count).Where(i => i * 22 < to - slack && i * 22 + 22 > from + slack).ToList();
                var possible = Enumerable.Range(0, count).Where(i => i * 22 < to + slack && i * 22 + 22 > from - slack).ToList();
                Assert.True(expected.All(painted.Contains) && painted.All(possible.Contains),
                    $"{count} rows at {scale}, scrolled {top}, {(expands ? "expanded" : "not expanded")}: painted rows {Describe(painted)}, the cull rect's {Describe(expected)}");
                Assert.True(painted.Count <= (expands ? 383 : 20));
            }
        }
    }

    static string Describe(List<int> rows) => rows.Count == 0 ? "none" : $"{rows.Count} ({rows[0]}–{rows[^1]})";

    /// <summary>The rows (elements with ids "r0", "r1", …) a traversal recorded, in order.</summary>
    static List<int> PaintedRows(UiDocument document)
    {
        using var painter = new UiPainter(document);
        painter.RecordHitRegions();
        return PaintedRows(painter);
    }

    /// <summary>Rows with no text (a row's ink is its box: the cull rect's edges are exact), each holding <paramref name="inner"/>.</summary>
    static string Rows(int count, int height, string style = "", string inner = "") =>
        string.Concat(Enumerable.Range(0, count).Select(i => $"""<div id="r{i}" style="height: {height}px; {style}">{inner}</div>"""));

    static UiDocument Document(string css, string html, int scrollY = 0, Action<UiDocument>? after = null, int width = 400, int height = 400)
    {
        var document = Build(new LongListFixture("cull", width, height, Base + css, html), 1);
        document.ScrollPosition = new System.Numerics.Vector2(0, scrollY);
        document.Update(0);
        after?.Invoke(document);
        return document;
    }

    /// <summary>The document with its scroller (the element of class "s") scrolled to (<paramref name="left"/>, <paramref name="top"/>).</summary>
    static UiDocument Scrolled(string css, string html, int top, int left = 0) => Document(css, html, after: d =>
    {
        var scroller = d.AllElements().Single(e => e.ClassName == "s");
        scroller.ScrollTop = top;
        scroller.ScrollLeft = left;
        d.Update(0);
    });

    static void AssertRows(List<int> painted, int from, int to, string what) =>
        Assert.True(painted.SequenceEqual(Enumerable.Range(from, to - from + 1)), $"{what}: painted rows {Describe(painted)}, the cull rect's {to - from + 1} ({from}–{to})");

    /// <summary>
    /// The cull rect of the page itself and of what isn't a user's scroller, each as Blink's (rows that are boxes with no
    /// text: the edges exact). The page scrolled 5003 px down 400 rows of 30 px paints those within 4000 px of its view
    /// (rows 33 to 313), however small its view (the root is never a small scroller), unless the user can't scroll it
    /// (<c>overflow: hidden</c> on the root: the view only); a scroller with <c>overflow: hidden</c> scrolled by script
    /// paints its view only, with <c>overflow: auto</c> its view grown by 4000 px, a small one's (200 × 100) by 1024 px, one
    /// drawn at half its size by 8000 px of its own (4000 of the page's); rows that are layers (positioned) are culled as
    /// layers; rows that clip their contents along y (<c>overflow-y: clip</c>) are culled by their own box; a clip that
    /// doesn't scroll cuts the cull rect, and a layer in it that may move fast (<c>will-change: transform</c>, or a sticky
    /// box with a clip between it and its scroller) grows it by 4000 px where it is shorter; under a running transform
    /// animation nothing is culled.
    /// </summary>
    [Fact]
    public void ThePageClipsAndFastLayersAreCulledAsBlinksAre()
    {
        AssertRows(PaintedRows(Document("", Rows(400, 30), scrollY: 5003)), 33, 313, "the page scrolled");
        AssertRows(PaintedRows(Document("", Rows(400, 30), scrollY: 5003, width: 200, height: 100)), 33, 303, "a small page scrolled");
        AssertRows(PaintedRows(Document("html { overflow: hidden; }", Rows(400, 30), after: d => { d.ScrollPosition = new System.Numerics.Vector2(0, 5003); d.Update(0); })), 166, 180,
            "the page scrolled, overflow: hidden");
        AssertRows(PaintedRows(Document("", Rows(400, 30, "overflow-y: clip", """<div style="height: 3000px"></div>"""), scrollY: 5003)), 33, 313, "rows that clip along y");
        const string Pane = ".s { position: absolute; left: 0; top: 0; width: 300px; height: 400px; }";
        AssertRows(PaintedRows(Scrolled(Pane + ".s { overflow: hidden; }", $"""<div class="s">{Rows(300, 22)}</div>""", 2203)), 100, 118, "overflow: hidden, scrolled by script");
        AssertRows(PaintedRows(Scrolled(Pane + ".s { overflow: auto; }", $"""<div class="s">{Rows(300, 22)}</div>""", 2203)), 0, 299, "overflow: auto (its contents 6600 px)");
        AssertRows(PaintedRows(Scrolled(Pane + ".s { overflow: auto; width: 200px; height: 100px; }", $"""<div class="s">{Rows(300, 22)}</div>""", 2203)), 53, 151, "a small scroller");
        AssertRows(PaintedRows(Scrolled(Pane + ".s { overflow: auto; } .half { transform: scale(0.5); transform-origin: 0 0; }",
            $"""<div class="half"><div class="s">{Rows(600, 22)}</div></div>""", 2203)), 0, 481, "a scroller at half its size");
        AssertRows(PaintedRows(Scrolled(Pane + ".s { overflow: auto; }", $"""<div class="s">{Rows(600, 22, "position: relative")}</div>""", 6603)), 118, 500, "positioned rows");
        const string Clip = ".c { position: absolute; left: 0; top: 0; width: 300px; height: 200px; overflow: hidden; }";
        AssertRows(PaintedRows(Document(Clip, $"""<div class="c"><div>{Rows(300, 22)}</div></div>""")), 0, 9, "a clip");
        AssertRows(PaintedRows(Document(Clip + ".f { will-change: transform; }", $"""<div class="c"><div class="f">{Rows(300, 22)}</div></div>""")), 0, 190,
            "will-change: transform");
        AssertRows(PaintedRows(Document(Clip + "@keyframes k { from { transform: translateX(0); } to { transform: translateX(10px); } } .f { animation: k 10s linear infinite; }",
            $"""<div class="c"><div class="f">{Rows(300, 22)}</div></div>""", after: d => d.Update(0.1))), 0, 299, "a running transform animation");
        AssertRows(PaintedRows(Document(Pane + ".s { overflow: auto; } .k { height: 200px; overflow: clip; } .st { position: sticky; top: 0; }",
            $"""<div class="s"><div class="k"><div class="st">{Rows(300, 22)}</div></div><div style="height: 20000px"></div></div>""")), 0, 190, "a sticky box in a clip");
    }

    /// <summary>
    /// Lines and the items on them, and what is culled left out whole: a paragraph of 600 lines (40 px, each a span) in a
    /// scroller scrolled 6003 px (the cull rect from 2003 to 10403 px) paints the spans that meet it (50 to 259); each line
    /// outside it is culled once, nothing on it looked at (389: lines 0–49 and 261–599), and on line 260, whose text's ink
    /// reaches in (a text's ink is bounded from its line's top, a pixel past it), its span (from 10412 px) is culled as an
    /// item (390 in all); a line of 400 inline blocks (40 px) in a scroller 400 × 300 (not a small one) scrolled 6003 px
    /// across paints the blocks that meet it (50 to 260); and a row of the entry list outside it is
    /// culled once in each of the three phases that walk the rows (backgrounds, foreground, outlines), nothing in it looked
    /// at.
    /// </summary>
    [Fact]
    public void WhatIsCulledIsLeftOutWhole()
    {
        // (The scrollers in flow: a body with nothing in flow is empty, and culled too.)
        const string Pane = ".s { width: 300px; height: 400px; overflow: auto; }";
        var lines = Scrolled(Pane + "p { margin: 0; line-height: 40px; }",
            $"""<div class="s"><p>{string.Concat(Enumerable.Range(0, 600).Select(i => $"""<span id="r{i}">line {i}</span><br>"""))}</p></div>""", 6003);
        using (var painter = new UiPainter(lines))
        {
            painter.RecordHitRegions();
            var painted = PaintedRows(painter);
            AssertRows(painted, 50, 259, "spans");
            Assert.True(painter.CulledCount == 390, $"lines: {painter.CulledCount} culled, 390 the cull rect's");
        }
        var blocks = Scrolled(".s { width: 400px; height: 300px; overflow-x: auto; overflow-y: hidden; white-space: nowrap; }",
            $"""<div class="s">{string.Concat(Enumerable.Range(0, 400).Select(i => $"""<span id="r{i}" style="display: inline-block; width: 40px; height: 20px"></span>"""))}</div>""", 0, left: 6003);
        AssertRows(PaintedRows(blocks), 50, 260, "inline blocks across");
        var html = new StringBuilder("""<div class="pane">""");
        for (var i = 0; i < 2021; i++)
            html.Append($"""<div class="i" id="r{i}"><b>row {i}</b><i>•</i><u>Room</u></div>""");
        var entries = Build(Entries with { Css = Entries.Css + ".pane { position: static; }", Html = html.Append("</div>").ToString() }, 1);
        var pane = entries.Body.Children.OfType<UiElement>().Single();
        pane.ScrollTop = 22000;
        entries.Update(0);
        using (var painter = new UiPainter(entries))
        {
            painter.RecordHitRegions();
            var painted = PaintedRows(painter);
            Assert.True(painter.CulledCount == 3 * (2021 - painted.Count), $"rows: {painter.CulledCount} culled, the rows outside the cull rect {2021 - painted.Count}");
        }
    }

    static List<int> PaintedRows(UiPainter painter) =>
        painter.HitRegions.Select(r => r.Box.Element?.Id).Where(id => id is not null && id.StartsWith('r') && int.TryParse(id[1..], out _))
            .Select(id => int.Parse(id![1..])).Distinct().Order().ToList();

    /// <summary>
    /// Each kind of ink that reaches past its box (CSS's ink overflow), on a row just outside the view: the row shows in
    /// the view (its pixels there differ from the row hidden), and the view is painted the same with the cull rect not
    /// expanded (the view alone, so the row is left out unless its ink is bounded right) as without culling. In a
    /// scroller (200 × 100 at 10, 10), or for a filter or a blurred text shadow on the page itself (its view 200 × 100
    /// drawn at the top of a target 400 × 400: the view's clip cuts the page there, and a row below the view still blurs
    /// into it, the clip kept from the filter's input as Blink's clip expander keeps it, GM3 step 24); the row 20 px tall (or
    /// as tall as its style sets), above the view by the gap or, when the gap is negative, below it; in a wrapper (a
    /// blur, a transform) the rows around it are in it too.
    /// </summary>
    [Theory]
    [InlineData("box-shadow", 6, "box-shadow: 0 16px 2px #c33;", "")]
    [InlineData("outline", 4, "outline: 3px solid #c33; outline-offset: 4px;", "")]
    [InlineData("a focus ring", 6, "outline: auto 3px #33c; outline-offset: 6px;", " ")]
    [InlineData("a focus ring around a block's content", 21, "outline: auto 3px #33c;", "<div style=\"height: 40px\"></div>")]
    [InlineData("text-shadow", 10, "text-shadow: 0 30px 0 #33c;", "")]
    [InlineData("a text shadow's blur", -6, "font-weight: bold; text-shadow: 0 0 20px #33c;", "WWWWWWWWWW", "", true)]
    [InlineData("underline", 8, "line-height: 14px; height: 14px; text-decoration: underline 3px #333; text-underline-offset: 16px;", "")]
    [InlineData("a glyph taller than its line", -4, "font-size: 60px;", "H")]
    [InlineData("a glyph above its font's ascent", -27, "font-size: 60px;", "\u1E78")]
    [InlineData("an inline box's outline", 7, "", "<span style=\"outline: 5px solid #3a3; outline-offset: 5px;\">row</span>")]
    [InlineData("a focus ring around an inline box's content", 11, "", "<span style=\"outline: auto 3px #33c;\">x<span style=\"display: inline-block; width: 10px; height: 30px; vertical-align: top;\"></span></span>")]
    [InlineData("an inline box's shadow", 8, "", "<span style=\"box-shadow: 0 16px 0 #c33;\">row</span>")]
    [InlineData("a child's shadow", 6, "", "<div style=\"height: 20px; box-shadow: 0 16px 0 #c33;\"></div>")]
    [InlineData("a slider's thumb", 3, "height: 4px; line-height: 4px;", "<input type=\"range\" style=\"height: 4px; margin: 0; padding: 0; border: 0; vertical-align: top;\">")]
    [InlineData("a list marker", -6, "display: list-item; list-style: decimal outside; margin-left: 40px; font-size: 40px; line-height: 4px; height: 4px;", "<span style=\"font-size: 4px;\">x</span>")]
    [InlineData("a disclosure marker", -6, "font-size: 40px; line-height: 4px; height: 4px;", "<details><summary><span style=\"font-size: 4px;\">x</span></summary></details>")]
    [InlineData("an anchor's focus ring", 21, "", "<a href=\"#\" style=\"display: block; position: relative; outline: auto 3px #33c; height: 4px;\"><span style=\"position: absolute; top: 30px; left: 60px; width: 30px; height: 10px;\"></span></a>")]
    [InlineData("a layer's layer", 50, "position: relative; z-index: 1;", "<div style=\"position: absolute; top: 75px; width: 50px; height: 10px; background: #36a;\"></div>")]
    [InlineData("a transform", 20, "transform: translateY(40px); background: #36a;", "")]
    [InlineData("in a transform", -100, "", "", "transform: translateY(-200px);")]
    [InlineData("a blur", -4, "filter: blur(6px); background: #36a;", "", "", true)]
    [InlineData("a drop shadow", -10, "filter: drop-shadow(0 -30px 0 #c33);", "", "", true)]
    [InlineData("in a blur", -3, "background: #36a;", "", "filter: blur(4px);", true)]
    public void EachKindOfInkShowsAsWithoutCulling(string kind, int gap, string style, string content, string wrapper = "", bool onPage = false)
    {
        var rowHeight = System.Text.RegularExpressions.Regex.Match(style, @"(?<![-\w])height: (\d+)px") is { Success: true } height ? int.Parse(height.Groups[1].Value) : 20;
        var scroll = gap < 0 ? 300 + gap - 100 : 300 + rowHeight + gap;
        var row = $"""<div class="row" style="{style}">{(content.Length > 0 ? content : "row")}</div>""";
        var inner = $"""<div style="height: 300px"></div>{row}<div style="height: 1000px"></div>""";
        if (wrapper.Length > 0)
            inner = $"""<div style="{wrapper}">{inner}</div>""";
        const string Row = ".row { height: 20px; padding-left: 8px; }";
        const string Scroller = ".s { position: absolute; left: 10px; top: 10px; width: 200px; height: 100px; overflow: auto; background: #fbf8f1; }";
        RgbaImage Paint(string extra, Action<UiPainter>? setUp = null)
        {
            var document = onPage
                ? Document(Row + extra, inner, scrollY: scroll, width: 200, height: 100)
                : Document(Scroller + Row + extra, $"""<div class="s">{inner}</div>""", after: d => { d.Body.Children.OfType<UiElement>().Single().ScrollTop = scroll; d.Update(0); });
            var image = PaintReferenceTests.Render(gpu.Device, document, 400, 400, setUp);
            return onPage ? Crop(image, 200, 100) : image;
        }
        var shown = Paint("", painter => painter.Culls = false);
        var hidden = Paint(".row, .row * { visibility: hidden; }", painter => painter.Culls = false);
        Assert.True(Differing(shown, hidden) > 0, $"{kind}: the row's ink doesn't reach the view");
        var tight = Paint("", painter => painter.ExpandsCullRects = false);
        Assert.True(shown.Pixels.AsSpan().SequenceEqual(tight.Pixels), $"{kind}: culled to the view, {Differing(shown, tight)} pixels differ");
    }
}
