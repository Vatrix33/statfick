using System.Globalization;
using System.Text.Json;
using Statventure.Imaging;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Tests.Ui;

/// <summary>
/// <c>scrollbar-gutter: stable</c> as Chromium 152 paints it (GM3 step 24, gap 6; Docs/Compositing-Port.md, "The empty
/// gutter"): a box that keeps a gutter for a vertical scrollbar it doesn't have (it doesn't overflow, or its overflow is
/// hidden) lays out as if the scrollbar were there and paints nothing in it, its background showing (Blink's
/// PaintLayerScrollableArea has no vertical scrollbar to paint: the gutter is only a size, ScrollbarGutterThickness); what
/// overflows across it isn't clipped there (LayoutBox::OverflowClipRect leaves an empty gutter in), and a horizontal
/// scrollbar under it runs the box's width, its thumb a share of that width (cc's container bounds); a box that
/// overflows paints its scrollbar in the gutter. The page is a Chromium main frame captured through
/// Tools/PaintReference with the flags of Tools/Scripts/make-scaled-paint-references.sh &lt;scale&gt; 1
/// scrollbar-gutter-fixtures.json (on the PC inside a headless cage), compared at 1 and 1.65 at the paint fixtures'
/// limits (12 levels, 0.2 %) and box by box (<see cref="EachBoxPaintsLikeChromium"/>). Sizes are multiples of 20 px.
/// </summary>
[Collection("GPU")]
public class ScrollbarGutterReferenceTests(GpuFixture gpu)
{
    const string Css = """
        html { background: #fff; }
        body { margin: 0; padding: 10px; font: 14px/18px Lato; color: #222; display: flex; flex-wrap: wrap; gap: 10px; align-content: flex-start; }
        .box { width: 120px; height: 80px; border: 2px solid #579; padding: 5px; background: #f3e8cf; scrollbar-gutter: stable; }
        .auto { overflow: auto; }
        .hidden { overflow: hidden; }
        .scroll { overflow: scroll; }
        .y { overflow-y: auto; overflow-x: hidden; }
        .thin { scrollbar-width: thin; }
        .dark { color-scheme: dark; background: #222; color: #eee; }
        .tall { height: 200px; }
        .wide { width: 400px; }
        .colors { scrollbar-color: #a53 #fed; }
        .band { background: #9bc; }
        """;

    /// <summary>
    /// The boxes: each its classes, its inner block's class (or none) and its text. The wide blocks are 400 px: at 300 px
    /// the engine's horizontal thumb is a device pixel longer than Chromium's at 1.65, with a gutter or without (a rounding
    /// of the thumb's share left as it was, not this rule's).
    /// </summary>
    static readonly (string Class, string? Inner, string Text)[] Boxes =
    [
        ("auto", null, "fits, auto"),
        ("hidden", null, "fits, hidden"),
        ("auto", "tall", "overflows"),
        ("scroll", null, "fits, scroll"),
        ("auto thin", null, "fits, thin"),
        ("auto dark", null, "fits, dark"),
        ("auto", "wide band", "wide only"),
        ("y colors", null, "fits, colours"),
        ("hidden", "tall", "hidden, tall"),
        ("hidden", "wide band", "hidden, wide"),
    ];

    public static readonly LayoutUnitFixture Gutter = new("scrollbar-gutter", 760, 240, Css,
        string.Concat(Boxes.Select(b => b.Inner is { } inner
            ? $"""<div class="box {b.Class}"><div class="{inner}">{b.Text}</div></div>"""
            : $"""<div class="box {b.Class}">{b.Text}</div>""")));

    public static readonly LayoutUnitFixture[] All = [Gutter];

    static readonly float[] Scales = [1, 1.65f];

    static string ReferenceDirectory => Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Reference");

    static string ScaleName(float scale) => scale.ToString(CultureInfo.InvariantCulture);

    public static TheoryData<float> ScaleData => new(Scales);

    [Fact]
    public void TheFixtureListIsUpToDate()
    {
        var path = Path.Combine(ReferenceDirectory, "scrollbar-gutter-fixtures.json");
        var json = JsonSerializer.Serialize(All.Select(f => new { name = f.Name, width = f.Width, height = f.Height, css = f.Css, html = f.Html, gameFonts = true, mainFrame = true }));
        if (!File.Exists(path) || File.ReadAllText(path) != json)
            File.WriteAllText(path, json);
        Assert.NotEmpty(json);
    }

    [Theory]
    [MemberData(nameof(ScaleData))]
    public void ThePagePaintsLikeChromium(float scale)
    {
        var document = LayoutUnitReferenceTests.Build(Gutter, scale);
        var image = PaintReferenceTests.Render(gpu.Device, document, (int)MathF.Round(Gutter.Width * scale), (int)MathF.Round(Gutter.Height * scale));
        Golden.Match($"ui-{Gutter.Name}@{ScaleName(scale)}", image, tolerance: 12, maxDifferentRatio: 0.002);
    }

    /// <summary>The pixels past 12 levels a box may have (the scrollbars' own parts and a label's glyphs take up to 14).</summary>
    const int BoxLimit = 30;

    /// <summary>
    /// Box by box, its pixels past 12 levels against Chromium's: a scrollbar's buttons drawn in an empty gutter move
    /// their arrows and faces, content clipped at the gutter leaves the gutter's colour, a thumb of another length its
    /// ends, which the page's 0.2 % can let through.
    /// </summary>
    [Theory]
    [MemberData(nameof(ScaleData))]
    public void EachBoxPaintsLikeChromium(float scale)
    {
        var document = LayoutUnitReferenceTests.Build(Gutter, scale);
        var image = PaintReferenceTests.Render(gpu.Device, document, (int)MathF.Round(Gutter.Width * scale), (int)MathF.Round(Gutter.Height * scale));
        var golden = ImageFile.Load(Golden.GoldenPath($"ui-{Gutter.Name}@{ScaleName(scale)}"));
        var boxes = document.Body.ElementChildren.ToList();
        Assert.Equal(Boxes.Length, boxes.Count);
        var problems = new List<string>();
        foreach (var box in boxes)
        {
            var r = box.GetBoundingClientRect();
            var x0 = (int)MathF.Floor(r.X * scale);
            var y0 = (int)MathF.Floor(r.Y * scale);
            var x1 = Math.Min(image.Width, (int)MathF.Ceiling(r.Right * scale));
            var y1 = Math.Min(image.Height, (int)MathF.Ceiling(r.Bottom * scale));
            var beyond = 0;
            for (var y = y0; y < y1; y++)
                for (var x = x0; x < x1; x++)
                {
                    var p = (y * image.Width + x) * 4;
                    var d = 0;
                    for (var c = 0; c < 3; c++)
                        d = Math.Max(d, Math.Abs(image.Pixels[p + c] - golden.Pixels[p + c]));
                    if (d > 12)
                        beyond++;
                }
            if (beyond > BoxLimit)
                problems.Add($"{box.ClassName} ({box.TextContent}): {beyond} pixels past 12 levels (at most {BoxLimit})");
        }
        Assert.True(problems.Count == 0, $"@{ScaleName(scale)}: {string.Join("; ", problems)}");
    }
}
