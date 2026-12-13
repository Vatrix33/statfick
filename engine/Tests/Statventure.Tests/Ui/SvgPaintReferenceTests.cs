using System.Globalization;
using System.Text.Json;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;
using Statventure.UI.Paint;
using CanvasRenderer = Statventure.Canvas.Canvas;

namespace Statventure.Tests.Ui;

/// <summary>
/// Inline SVG painted with the cascade's colours and dashes, as Chromium 152 paints it (GM3 step 24, gaps 1 and 2; Docs/
/// Compositing-Port.md, "SVG paint from the cascade"): fill, stroke, their opacities, stroke-width, the dashes, the fill
/// rule, the caps and joins are properties (presentation attributes below every author rule, the style attribute above
/// them, !important above it; inherited into the drawing from its HTML ancestors), and a dashed stroke is dashed as
/// Skia's dash path effect dashes it (SkDashPath: the pattern along each contour from the offset, a closed contour's first
/// dash joined to its last). The page holds a drawing per case (the inventory's epic rune icon, purple by a rule, among
/// them) and is a Chromium main frame captured through Tools/PaintReference with the flags of
/// Tools/Scripts/make-scaled-paint-references.sh &lt;scale&gt; 1 svg-paint-fixtures.json (on the PC inside a headless
/// cage), compared at 1 and 1.65 within the limits of the inline SVG paint fixture (<c>svg-transforms</c>: 60 levels,
/// 0.2 % of the pixels) and drawing by drawing (<see cref="EachDrawingPaintsLikeChromium"/>). Sizes are multiples of 20
/// px; each drawing lies on whole device pixels at both scales (the engine doesn't snap an SVG root to device pixels as
/// Blink's SVGRootPainter does).
/// </summary>
[Collection("GPU")]
public class SvgPaintReferenceTests(GpuFixture gpu)
{
    const string Diamond = "M8 1.6 L14.4 8 L8 14.4 L1.6 8Z";

    const string Css = """
        html { background: #fff; }
        body { margin: 0; padding: 20px; font: 14px/18px Lato; color: #333; }
        .row { display: flex; gap: 20px; flex-wrap: wrap; }
        svg { display: block; width: 100px; height: 100px; background: #f4efe4; }
        .ruled path { fill: #3a1e58; stroke: #c99aff; }
        .ruled2 > path:first-child { fill: #3a1e58; stroke: #c99aff; stroke-width: 2px; }
        .imp path { fill: #0a0 !important; }
        .wrap { fill: #a33; stroke: #33a; stroke-width: 3; }
        .inh circle { fill: inherit; }
        .dash1 { stroke-dasharray: 6 3; }
        .dash2 { stroke-dasharray: 5; stroke-dashoffset: 2px; }
        .dash3 { stroke-dasharray: 0 6; stroke-linecap: round; }
        .opac { fill-opacity: .4; stroke-opacity: 50%; }
        .rune { color: #6b5a44; }
        .forged-rune-glyph { display: grid; }
        .rarity-epic > .forged-rune-glyph .rune-icon.is-filled path:first-child { fill: #3a1e58; stroke: #c99aff; }
        .nodash path { stroke-dasharray: none; }
        .toned { --tone: #1f7a6a; color: #b0452a; }
        .toned path { fill: var(--tone); stroke: currentColor; stroke-width: 1.5px; }
        .cc { color: #7a1f8a; fill: currentColor; }
        .wrap2 { fill: #2a7; }
        @keyframes keep { from, to { fill: inherit; } }
        .anim { animation: keep 1s paused; }
        """;

    /// <summary>The drawings, in the row's order.</summary>
    static readonly string[] Drawings =
    [
        // Author rules over the presentation attributes; a rule's stroke-width on the first child only.
        $"""<svg class="ruled" viewBox="0 0 16 16"><path d="{Diamond}" fill="#203a5e" stroke="#9fd0ff" stroke-width="1.1"/></svg>""",
        $"""<svg class="ruled2" viewBox="0 0 16 16"><path d="{Diamond}" fill="#203a5e" stroke="#9fd0ff" stroke-width="1.1"/><path d="M8 4.2 V11.8" stroke="#dff0ff" stroke-width="1.3"/></svg>""",
        // The style attribute over the rules; an important rule over the style attribute.
        $"""<svg class="ruled" viewBox="0 0 16 16"><path d="{Diamond}" fill="#203a5e" style="fill: #e80; stroke-width: .5"/></svg>""",
        $"""<svg class="imp" viewBox="0 0 16 16"><path d="{Diamond}" fill="#203a5e" style="fill: #e80"/></svg>""",
        // Inherited from an HTML ancestor; fill: inherit over an attribute.
        $"""<span class="wrap"><svg viewBox="0 0 16 16"><path d="{Diamond}"/></svg></span>""",
        """<span class="wrap inh"><svg viewBox="0 0 16 16"><g fill="#0a0"><circle cx="8" cy="8" r="5" fill="#000"/></g></svg></span>""",
        $"""<svg class="opac" viewBox="0 0 16 16"><path d="{Diamond}" fill="#203a5e" stroke="#203a5e" stroke-width="2"/></svg>""",
        // Dashes: the empty rune slot's diamond (attributes), rules, an odd count, an offset, zero-length round dashes, a
        // negative offset on an open path, a closed rect.
        $"""<svg class="rune" viewBox="0 0 16 16"><path d="{Diamond}" fill="none" stroke="currentColor" stroke-width="1.2" stroke-dasharray="2 1.4"/></svg>""",
        $"""<svg viewBox="0 0 16 16"><path class="dash1" d="{Diamond}" fill="none" stroke="#333" stroke-width="1"/></svg>""",
        """<svg viewBox="0 0 16 16"><circle class="dash2" cx="8" cy="8" r="6" fill="none" stroke="#a33" stroke-width="1.5"/></svg>""",
        """<svg viewBox="0 0 16 16"><line class="dash3" x1="2" y1="8" x2="14" y2="8" stroke="#33a" stroke-width="2"/></svg>""",
        """<svg viewBox="0 0 16 16"><path d="M2 3 H14 V13 H2" fill="none" stroke="#063" stroke-width="1" stroke-dasharray="3 1 1 1" stroke-dashoffset="-2"/></svg>""",
        """<svg viewBox="0 0 16 16"><rect x="2.5" y="2.5" width="11" height="11" fill="none" stroke="#630" stroke-width="1" stroke-dasharray="2,2"/></svg>""",
        // The inventory's epic rune icon (game.css's rule).
        $"""<span class="rarity-epic"><span class="forged-rune-glyph"><svg class="rune-icon is-filled" viewBox="0 0 16 16"><path d="{Diamond}" fill="#203a5e" stroke="#9fd0ff" stroke-width="1.1"/><path d="M8 4.2 V11.8 M8 7 L5.6 4.6 M8 7 L10.4 4.6" stroke="#dff0ff" stroke-width="1.3" fill="none" stroke-linecap="round"/></svg></span></span>""",
        // A rule's none over an attribute's dashes; var() and currentColor in rules; fill: currentColor inherited.
        $"""<span class="nodash"><svg viewBox="0 0 16 16"><path d="{Diamond}" fill="none" stroke="#333" stroke-width="1" stroke-dasharray="2 1.4"/></svg></span>""",
        $"""<span class="toned"><svg viewBox="0 0 16 16"><path d="{Diamond}" fill="#000"/></svg></span>""",
        """<span class="cc"><svg viewBox="0 0 16 16"><circle cx="8" cy="8" r="5"/></svg></span>""",
        """<svg viewBox="0 0 16 16"><polygon points="8,1 15,15 1,15" fill="none" stroke="#606" stroke-width="1" stroke-dasharray="4 2 1" stroke-linejoin="round"/></svg>""",
        // The nearest HTML ancestor's fill (the outer one's stroke); a keyframe's fill: inherit over an attribute (a paused
        // animation holds its first keyframe).
        $"""<div class="wrap"><div class="wrap2"><svg viewBox="0 0 16 16"><path d="{Diamond}"/></svg></div></div>""",
        $"""<svg viewBox="0 0 16 16"><g fill="#2a7"><path class="anim" d="{Diamond}" fill="#c33"/></g></svg>""",
        // A closed contour whose last dash runs to its end (35.32 units, 5 on and 2 off): the first dash is joined to it,
        // a miter at the apex.
        """<svg viewBox="0 0 16 16"><polygon points="8,4 14,14 2,14" fill="none" stroke="#222" stroke-width="3" stroke-dasharray="5 2"/></svg>""",
    ];

    public static readonly LayoutUnitFixture Paint = new("svg-paint", 900, 420, Css, "<div class=\"row\">" + string.Concat(Drawings) + "</div>");

    public static readonly LayoutUnitFixture[] All = [Paint];

    static readonly float[] Scales = [1, 1.65f];

    static string ReferenceDirectory => Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Reference");

    static string ScaleName(float scale) => scale.ToString(CultureInfo.InvariantCulture);

    public static TheoryData<float> ScaleData => new(Scales);

    [Fact]
    public void TheFixtureListIsUpToDate()
    {
        var path = Path.Combine(ReferenceDirectory, "svg-paint-fixtures.json");
        var json = JsonSerializer.Serialize(All.Select(f => new { name = f.Name, width = f.Width, height = f.Height, css = f.Css, html = f.Html, gameFonts = true, mainFrame = true }));
        if (!File.Exists(path) || File.ReadAllText(path) != json)
            File.WriteAllText(path, json);
        Assert.NotEmpty(json);
    }

    RgbaImage Render(UiDocument document, LayoutUnitFixture fixture, float scale) =>
        PaintReferenceTests.Render(gpu.Device, document, (int)MathF.Round(fixture.Width * scale), (int)MathF.Round(fixture.Height * scale));

    [Theory]
    [MemberData(nameof(ScaleData))]
    public void ThePagePaintsLikeChromium(float scale)
    {
        var image = Render(LayoutUnitReferenceTests.Build(Paint, scale), Paint, scale);
        Golden.Match($"ui-{Paint.Name}@{ScaleName(scale)}", image, tolerance: 60, maxDifferentRatio: 0.002);
    }

    /// <summary>A drawing may have this share of its box's pixels past 60 levels (the dashed circle's dash ends take 0.2 %).</summary>
    const double DrawingLimit = 0.01;

    /// <summary>
    /// Drawing by drawing, its box's pixels past 60 levels against Chromium's: a colour from the wrong declaration moves
    /// a whole fill or stroke (thousands of pixels), a stroke left solid its gaps (the rune's diamond about 700 at 1),
    /// which the page's 0.2 % can let through; the canvas's own antialiasing and a dash end a fraction of a pixel aside
    /// stay under <see cref="DrawingLimit"/>.
    /// </summary>
    [Theory]
    [MemberData(nameof(ScaleData))]
    public void EachDrawingPaintsLikeChromium(float scale)
    {
        var document = LayoutUnitReferenceTests.Build(Paint, scale);
        var image = Render(document, Paint, scale);
        var golden = ImageFile.Load(Golden.GoldenPath($"ui-{Paint.Name}@{ScaleName(scale)}"));
        var svgs = document.Body.Descendants().OfType<UiElement>().Where(e => e.Tag == "svg").ToList();
        Assert.Equal(Drawings.Length, svgs.Count);
        var problems = new List<string>();
        for (var i = 0; i < svgs.Count; i++)
        {
            var r = svgs[i].GetBoundingClientRect();
            var (x0, y0) = ((int)MathF.Round(r.X * scale), (int)MathF.Round(r.Y * scale));
            var (x1, y1) = ((int)MathF.Round(r.Right * scale), (int)MathF.Round(r.Bottom * scale));
            var beyond = 0;
            var worst = 0;
            for (var y = y0; y < y1; y++)
                for (var x = x0; x < x1; x++)
                {
                    var p = (y * image.Width + x) * 4;
                    var d = 0;
                    for (var c = 0; c < 3; c++)
                        d = Math.Max(d, Math.Abs(image.Pixels[p + c] - golden.Pixels[p + c]));
                    worst = Math.Max(worst, d);
                    if (d > 60)
                        beyond++;
                }
            if (beyond > DrawingLimit * (x1 - x0) * (y1 - y0))
                problems.Add($"drawing {i} at ({r.X}, {r.Y}): {beyond} pixels past 60 levels, the worst {worst}");
        }
        Assert.True(problems.Count == 0, $"@{ScaleName(scale)}: {problems.Count} of {svgs.Count} drawings\n" + string.Join("\n", problems));
    }

    /// <summary>
    /// A class that a rule reads, set and taken away on the drawing's HTML ancestor, repaints the drawing in the rule's
    /// colours and back (the painter keeps a shape's paint by its element's computed style).
    /// </summary>
    [Fact]
    public void AClassOnAnAncestorRepaintsTheDrawing()
    {
        var fixture = new LayoutUnitFixture("svg-class", 100, 100,
            "body { margin: 0; } svg { display: block; width: 100px; height: 100px; } .epic path { fill: #3a1e58; }",
            """<span><svg viewBox="0 0 16 16"><path d="M0 0 H16 V16 H0Z" fill="#203a5e"/></svg></span>""");
        var document = LayoutUnitReferenceTests.Build(fixture, 1);
        var span = document.Body.Descendants().OfType<UiElement>().First(e => e.Tag == "span");
        // One painter for the three frames, as the game's window keeps one.
        using var painter = new UiPainter(document);
        using var canvas = new CanvasRenderer(gpu.Device);
        using var target = GpuImage.CreateRenderTarget(gpu.Device, 100, 100);
        (byte, byte, byte) Centre()
        {
            var frame = gpu.Device.BeginFrame();
            canvas.Begin(100, 100);
            painter.Paint(canvas);
            canvas.Render(frame, target);
            gpu.Device.EndFrame(frame);
            gpu.Device.WaitIdle();
            var pixels = target.ReadPixels();
            var p = (50 * 100 + 50) * 4;
            return (pixels[p], pixels[p + 1], pixels[p + 2]);
        }
        Assert.Equal(((byte)0x20, (byte)0x3a, (byte)0x5e), Centre());
        span.ClassName = "epic";
        document.Update(0);
        Assert.Equal(((byte)0x3a, (byte)0x1e, (byte)0x58), Centre());
        span.ClassName = "";
        document.Update(0);
        Assert.Equal(((byte)0x20, (byte)0x3a, (byte)0x5e), Centre());
    }
}
