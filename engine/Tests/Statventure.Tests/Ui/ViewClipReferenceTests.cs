using System.Globalization;
using System.Text.Json;
using Statventure.Imaging;
using Statventure.Tests.Infrastructure;

namespace Statventure.Tests.Ui;

/// <summary>
/// The view's clip as Chromium 152 paints it (GM3 step 24, gap 7, the user's Q120; Docs/Compositing-Port.md, "The view's
/// clip"): the page's content is clipped to the view less its scrollbars (LayoutView's overflow clip, fixed boxes in it
/// too), the document's background isn't, so a page scrollbar's transparent track (the game's <c>scrollbar-color: …
/// transparent</c>) shows the background, not the shadows and filters of what lies at the view's bottom; a filter's output
/// is clipped there while its input isn't (Blink's pixel-moving filter clip expander; LongListReferenceTests' cases on
/// the page blur rows from beyond the view into it). The pages overflow the view sideways, so it has a horizontal
/// scrollbar; each is a Chromium main frame captured through Tools/PaintReference with the flags of
/// Tools/Scripts/make-scaled-paint-references.sh &lt;scale&gt; 1 view-clip-fixtures.json (on the PC inside a headless
/// cage), compared at 1 and 1.65 at the paint fixtures' limits (12 levels, 0.2 %) and in the scrollbar's strip
/// (<see cref="TheScrollbarsStripShowsTheBackground"/>). Sizes are multiples of 20 px. The boxes end above the strip by
/// 5 px: at 1.65 a box ending at its top edge overflows the engine's view (its scrollbar is 25 device px, 0.15 px more
/// than 15 CSS px) and gives it a vertical scrollbar Chromium's view doesn't get (not this rule's).
/// </summary>
[Collection("GPU")]
public class ViewClipReferenceTests(GpuFixture gpu)
{
    const string Css = """
        html { background: #e8dcc0; scrollbar-color: #8a7a60 transparent; }
        body { margin: 0; font: 14px/18px Lato; color: #333; }
        .wide { width: 700px; height: 10px; }
        .slot { position: absolute; left: 20px; width: 120px; height: 60px; background: #fbf6ec; box-shadow: 0 10px 18px #5a3a1a99; border-radius: 6px; }
        .blur { position: absolute; left: 180px; width: 100px; height: 50px; background: #36a; filter: blur(5px); }
        .drop { position: absolute; left: 300px; width: 80px; height: 40px; background: #a63; filter: drop-shadow(0 14px 4px #222); }
        .below { position: absolute; left: 20px; width: 360px; height: 30px; background: #3a8; }
        """;

    /// <summary>A page: a slot with a shadow (the paper doll's), a blur and a drop shadow ending 5 px above the strip, and what else is given.</summary>
    static string Page(string extra = "") =>
        """<div class="wide"></div><div class="slot" style="top:220px"></div><div class="blur" style="top:230px"></div><div class="drop" style="top:232px"></div>""" + extra;

    public static readonly LayoutUnitFixture[] All =
    [
        new("view-strip", 400, 300, Css, Page()),
        // Content running under the bar and past the view's bottom (the page then scrolls down too).
        new("view-under", 400, 300, Css, Page("""<div class="below" style="top:278px"></div>""")),
        // The body's background, propagated to the canvas.
        new("view-body", 400, 300, Css.Replace("html { background: #e8dcc0;", "html {").Replace("body { margin: 0;", "body { margin: 0; background: #d8e4c8;"), Page()),
        // A fixed box at the view's bottom, its shadow reaching into the strip.
        new("view-fixed", 400, 300, Css, Page("""<div style="position: fixed; left: 200px; bottom: 0; width: 120px; height: 30px; background: #c55; box-shadow: 0 0 10px #000"></div>""")),
        // Thin bars (the game's).
        new("view-thin", 400, 300, Css.Replace("scrollbar-color", "scrollbar-width: thin; scrollbar-color"), Page()),
    ];

    static readonly float[] Scales = [1, 1.65f];

    static string ReferenceDirectory => Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Reference");

    static string ScaleName(float scale) => scale.ToString(CultureInfo.InvariantCulture);

    public static TheoryData<string, float> PaintCases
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
        var path = Path.Combine(ReferenceDirectory, "view-clip-fixtures.json");
        var json = JsonSerializer.Serialize(All.Select(f => new { name = f.Name, width = f.Width, height = f.Height, css = f.Css, html = f.Html, gameFonts = true, mainFrame = true }));
        if (!File.Exists(path) || File.ReadAllText(path) != json)
            File.WriteAllText(path, json);
        Assert.NotEmpty(json);
    }

    [Theory]
    [MemberData(nameof(PaintCases))]
    public void ThePagePaintsLikeChromium(string name, float scale)
    {
        var fixture = All.Single(f => f.Name == name);
        var document = LayoutUnitReferenceTests.Build(fixture, scale);
        var image = PaintReferenceTests.Render(gpu.Device, document, (int)MathF.Round(fixture.Width * scale), (int)MathF.Round(fixture.Height * scale));
        Golden.Match($"ui-{name}@{ScaleName(scale)}", image, tolerance: 12, maxDifferentRatio: 0.002);
    }

    /// <summary>The pixels past 12 levels the scrollbar's strip may have (its thumb's ends a fraction aside take up to 12).</summary>
    const int StripLimit = 20;

    /// <summary>
    /// The horizontal scrollbar's strip (the view's bottom rows, as tall as the bar) against Chromium's: the shadows and
    /// the drop shadow drawn into it move hundreds of pixels of the background, which the page's 0.2 % can let through.
    /// </summary>
    [Theory]
    [MemberData(nameof(PaintCases))]
    public void TheScrollbarsStripShowsTheBackground(string name, float scale)
    {
        var fixture = All.Single(f => f.Name == name);
        var document = LayoutUnitReferenceTests.Build(fixture, scale);
        var image = PaintReferenceTests.Render(gpu.Device, document, (int)MathF.Round(fixture.Width * scale), (int)MathF.Round(fixture.Height * scale));
        var golden = ImageFile.Load(Golden.GoldenPath($"ui-{name}@{ScaleName(scale)}"));
        var viewport = document.Layout.Viewport;
        Assert.True(viewport.HorizontalScrollbar > 0, "the view has no horizontal scrollbar");
        var top = (int)MathF.Round(viewport.Height - viewport.HorizontalScrollbar);
        var beyond = 0;
        for (var y = top; y < image.Height; y++)
            for (var x = 0; x < image.Width; x++)
            {
                var p = (y * image.Width + x) * 4;
                var d = 0;
                for (var c = 0; c < 3; c++)
                    d = Math.Max(d, Math.Abs(image.Pixels[p + c] - golden.Pixels[p + c]));
                if (d > 12)
                    beyond++;
            }
        Assert.True(beyond <= StripLimit, $"{name}@{ScaleName(scale)}: {beyond} pixels of the strip (rows {top} on) past 12 levels (at most {StripLimit})");
    }
}
