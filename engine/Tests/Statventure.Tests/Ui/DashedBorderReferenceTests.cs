using System.Globalization;
using System.Text.Json;
using Statventure.Core;
using Statventure.Imaging;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Tests.Ui;

/// <summary>
/// Dashed borders as Chromium 152 paints them (GM3 step 24, gaps 3 to 5; Docs/Compositing-Port.md, "Dashed borders"):
/// Blink's BoxBorderPainter paints a dashed border side by side, each dashed by its own width (StyledStrokeData: a side
/// under 3 px three times its width on and twice off, else two and one, fitted to its length), a side of a rounded box
/// whose inner corners arc as the whole border's centreline stroked and clipped to the side's quad, the others as lines
/// down their middles; and a rounded box whose border doesn't hide its background's edge (dashed, translucent) is painted
/// inside a rounded clip and a layer (bleed avoidance), which ends the opaque analysis of what's inside: in the
/// inventory's faded rune slot (opacity .78 inside a dialog's backdrop) the text is grayscale, where a solid or a square
/// slot keeps LCD. The pages are Chromium main frames captured through Tools/PaintReference with the flags of
/// Tools/Scripts/make-scaled-paint-references.sh &lt;scale&gt; 1 dashed-border-fixtures.json (on the PC inside a headless
/// cage), compared at 1 and 1.65 at the paint fixtures' limits (12 levels, 0.2 %), box by box
/// (<see cref="EachBorderPaintsLikeChromium"/>) and, for the slots' text, by the verdict the pixels show
/// (<see cref="EachSlotsTextIsLcdOrGrayscaleAsInChromium"/>, LcdTextRuleReferenceTests' fringes, a fixture per slot). Sizes are multiples of
/// 20 px.
/// </summary>
[Collection("GPU")]
public class DashedBorderReferenceTests(GpuFixture gpu)
{
    const string BordersCss = """
        html { background: #f4efe2; }
        body { margin: 0; font: 14px/18px Lato; color: #3b2f22; }
        .b { position: absolute; box-sizing: border-box; }
        .rune { display: flex; gap: 9px; padding: 8px 10px; border: 1px dashed #b9a88c; border-left: 4px dashed #7b54b3; border-radius: 4px; background: #fbf6ec; opacity: .78; width: 200px; height: 44px; }
        .rune.same { border-left-color: #b9a88c; }
        .slot { width: 200px; min-height: 58px; padding: 9px 10px; border: 1px dashed #a08a68; border-radius: 3px; background: rgba(255,255,255,.3); }
        .sq1 { width: 120px; height: 60px; border: 1px dashed #5a4a36; }
        .sq2 { width: 120px; height: 60px; border: 2px dashed #5a4a36; }
        .sq3 { width: 120px; height: 60px; border: 3px dashed #5a4a36; }
        .sq4 { width: 121px; height: 61px; border: 4px dashed #5a4a36; }
        .sqmix { width: 160px; height: 50px; border: 1px dashed #5a4a36; border-left: 4px dashed #8a3a3a; }
        .r2 { width: 140px; height: 60px; border: 2px dashed #3a5a8a; border-radius: 8px; }
        .r3 { width: 150px; height: 70px; border: 3px dashed #3a5a8a; border-radius: 12px; }
        .circ { width: 80px; height: 80px; border: 2px dashed #2a7aa8; border-radius: 50%; }
        .tr { width: 160px; height: 50px; border: 2px dashed rgba(90,40,20,.5); border-radius: 6px; }
        .big { width: 180px; height: 40px; border: 1px dashed #5a4a36; border-radius: 10px; }
        .cols { width: 160px; height: 56px; border-style: dashed; border-width: 2px; border-color: #a33 #3a3 #33a #aa3; border-radius: 5px; }
        .thick { width: 120px; height: 50px; border: 4px dashed #5a4a36; border-radius: 3px; }
        .pill { width: 160px; height: 40px; border: 1px dashed #6a3a8a; border-radius: 999px; }
        .tiny { width: 17px; height: 17px; border: 4px dashed #5a4a36; }
        .cols2 { width: 140px; height: 80px; border: 16px dashed; border-color: #000 #fff #fff #000; background: #777; }
        .seam { width: 160px; height: 90px; border: 20px dashed #000; border-radius: 20px; background: #fff; }
        .seam2 { width: 160px; height: 90px; border: 16px dashed #000; border-radius: 36px; background: #fff; }
        .cols3 { width: 140px; height: 80px; border: 16px dashed; border-color: #fff #fff #fff rgba(0,0,0,.6); background: #777; }
        .seam3 { width: 180px; height: 100px; border: dashed #000; border-width: 24px 12px; border-radius: 40px; background: #fff; }
        """;

    /// <summary>
    /// The boxes: the inventory's empty rune slot (its 4 px left side another colour, and the same), the paper doll's empty
    /// slot, square boxes 1 to 4 px and of mixed widths, rounded ones (2 and 3 px, a circle, translucent, a large radius on
    /// 1 px, four colours, a radius the width swallows (no inner arc), a pill), a square box whose sides just fit two dashes
    /// (proportioned to the side at both scales: 17 px, 4 px wide at 1 and 6 device px at 1.65), a thick square box of two
    /// colours meeting at two corners (each side's clip, hard where the colours match and soft where they don't, at the
    /// right end) and two thick rounded boxes of one colour with a background (Blink's clip layer): one whose radius the
    /// width swallows (its sides overlap at the corners, the rounded edge covered once) and one whose inner corners arc
    /// (its sides' clips hard: a soft one leaves a light seam), a thick square box whose translucent left side is painted
    /// first (the bottom's clip at its left end, or the bottom covers it) and a thick rounded box of one colour with sides of
    /// two widths (dashed apart, so a dash ends at its side's clip, hard).
    /// </summary>
    static readonly (string Class, string Text)[] Boxes =
    [
        ("rune", "Empty socket"), ("rune same", "Empty socket"), ("slot", "Empty · Choose item"), ("sq1", ""),
        ("sq2", ""), ("sq3", ""), ("sq4", ""), ("sqmix", ""),
        ("r2", ""), ("r3", ""), ("circ", ""), ("tr", ""),
        ("big", ""), ("cols", ""), ("thick", ""), ("pill", ""),
        ("tiny", ""), ("cols2", ""), ("seam", ""), ("seam2", ""),
        ("cols3", ""), ("seam3", ""),
    ];

    public static readonly LayoutUnitFixture Borders = new("dashed-borders", 980, 640, BordersCss,
        string.Concat(Boxes.Select((b, i) => $"""<div class="b {b.Class}" style="left:{20 + i % 4 * 240}px; top:{20 + i / 4 * 100}px">{b.Text}</div>""")));

    const string FadedCss = """
        html { background: #ecdfbf; }
        body { margin: 0; padding: 10px; font: 16px/20px Lato; color: #3a2a1a; }
        .modal { position: fixed; inset: 0; padding: 20px; background: #091d2678; backdrop-filter: blur(3px); }
        .forged-runes { display: grid; gap: 6px; width: 360px; }
        .forged-rune { display: flex; align-items: flex-start; gap: 9px; padding: 8px 10px; border: 1px solid #c9b48a; border-left: 4px solid #3f9a4a; border-radius: 4px; background: #f3e8cf; }
        .forged-part-text { display: grid; gap: 1px; min-width: 0; }
        .forged-part-text strong { color: #2f7a3a; font: 700 .9375rem/1.3 Lato; }
        .forged-part-text em { color: #6b5a44; font: normal .8125rem/1.4 Lato; }
        .forged-rune.is-empty { border-style: dashed; border-left-style: dashed; opacity: .78; }
        .forged-rune.solid { border-style: solid; }
        .forged-rune.ghost { border: 1px solid #0003; border-left: 4px solid #3f9a4a80; }
        .forged-rune.square { border-radius: 0; }
        .forged-rune.nofade { opacity: 1; }
        .forged-rune { box-sizing: border-box; height: 60px; }
        """;

    /// <summary>
    /// The faded fixtures' slots, a fixture each (slots of different kinds side by side are layered otherwise: their
    /// text all LCD in Chromium): the inventory's empty rune slot (rounded, dashed, faded: grayscale), solid (opaque
    /// border: LCD), its border translucent (grayscale), square (no rounded clip: LCD), not faded (grayscale: the layer
    /// alone does it); Chromium's verdicts at 1 and 1.65. The slots are 60 px tall, on whole device pixels at 1.65: a slot
    /// with LCD text is a layer of its own there, and Chromium draws a dark row under such a layer when its box ends a
    /// fraction into a pixel (the engine doesn't; not this rule's).
    /// </summary>
    static readonly (string Case, string Class, bool At1, bool At165)[] Slots =
    [
        ("dashed", "is-empty", false, false),
        ("solid", "is-empty solid", true, true),
        ("ghost", "is-empty ghost", false, false),
        ("square", "is-empty square", true, true),
        ("nofade", "is-empty nofade", false, false),
    ];

    static LayoutUnitFixture Faded(string @case) => new($"dashed-faded-{@case}", 420, 120, FadedCss,
        $"""<div class="modal"><span class="forged-runes"><span class="forged-rune {Slots.Single(s => s.Case == @case).Class}"><span class="forged-part-text"><strong>Empty rune slot</strong><em>Runes are slotted at a Magic Tower</em></span></span></span></div>""");

    public static readonly LayoutUnitFixture[] All = [Borders, .. Slots.Select(s => Faded(s.Case))];

    static readonly float[] Scales = [1, 1.65f];

    static string ReferenceDirectory => Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Reference");

    static string ScaleName(float scale) => scale.ToString(CultureInfo.InvariantCulture);

    public static TheoryData<float> ScaleData => new(Scales);

    public static TheoryData<string, float> SlotCases
    {
        get
        {
            var data = new TheoryData<string, float>();
            foreach (var slot in Slots)
                foreach (var scale in Scales)
                    data.Add(slot.Case, scale);
            return data;
        }
    }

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
        var path = Path.Combine(ReferenceDirectory, "dashed-border-fixtures.json");
        var json = JsonSerializer.Serialize(All.Select(f => new { name = f.Name, width = f.Width, height = f.Height, css = f.Css, html = f.Html, gameFonts = true, mainFrame = true }));
        if (!File.Exists(path) || File.ReadAllText(path) != json)
            File.WriteAllText(path, json);
        Assert.NotEmpty(json);
    }

    (UiDocument Document, RgbaImage Render, RgbaImage Golden) Rendered(LayoutUnitFixture fixture, float scale)
    {
        var document = LayoutUnitReferenceTests.Build(fixture, scale);
        var image = PaintReferenceTests.Render(gpu.Device, document, (int)MathF.Round(fixture.Width * scale), (int)MathF.Round(fixture.Height * scale));
        var golden = ImageFile.Load(Golden.GoldenPath($"ui-{fixture.Name}@{ScaleName(scale)}"));
        return (document, image, golden);
    }

    [Theory]
    [MemberData(nameof(PaintCases))]
    public void ThePagePaintsLikeChromium(string name, float scale)
    {
        var fixture = All.Single(f => f.Name == name);
        var (_, image, _) = Rendered(fixture, scale);
        Golden.Match($"ui-{name}@{ScaleName(scale)}", image, tolerance: 12, maxDifferentRatio: 0.002);
    }

    /// <summary>The pixels past 60 levels a box of <c>dashed-borders</c> may have (the circle's edge takes 3).</summary>
    const int BoxLimit = 10;

    /// <summary>
    /// Box by box in <c>dashed-borders</c> (a pixel around it), its pixels past 60 levels against Chromium's: a dash
    /// where Chromium has a gap is the border's colour on the ground, past 60 levels in every box here, and a side dashed
    /// by another side's width moves dozens of them, which the page's 0.2 % can let through; the edges' antialiasing stays
    /// within <see cref="BoxLimit"/>.
    /// </summary>
    [Theory]
    [MemberData(nameof(ScaleData))]
    public void EachBorderPaintsLikeChromium(float scale)
    {
        var (document, image, golden) = Rendered(Borders, scale);
        var boxes = document.Body.Descendants().OfType<UiElement>().Where(e => e.ClassName.StartsWith("b ", StringComparison.Ordinal)).ToList();
        Assert.Equal(Boxes.Length, boxes.Count);
        var problems = new List<string>();
        foreach (var box in boxes)
        {
            var r = box.GetBoundingClientRect();
            var (beyond, worst) = Beyond(image, golden, new RectF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), scale, 60);
            if (beyond > BoxLimit)
                problems.Add($"{box.ClassName} at ({r.X}, {r.Y}): {beyond} pixels past 60 levels (at most {BoxLimit}), the worst {worst}");
        }
        Assert.True(problems.Count == 0, $"@{ScaleName(scale)}: {problems.Count} of {boxes.Count} boxes\n" + string.Join("\n", problems));
    }

    static (int Beyond, int Worst) Beyond(RgbaImage image, RgbaImage golden, RectF box, float scale, int levels)
    {
        var x0 = Math.Max(0, (int)MathF.Floor(box.X * scale));
        var y0 = Math.Max(0, (int)MathF.Floor(box.Y * scale));
        var x1 = Math.Min(image.Width, (int)MathF.Ceiling(box.Right * scale));
        var y1 = Math.Min(image.Height, (int)MathF.Ceiling(box.Bottom * scale));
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
                if (d > levels)
                    beyond++;
            }
        return (beyond, worst);
    }

    /// <summary>
    /// Slot by slot (<c>dashed-faded-*</c>), its text LCD or grayscale as the pixels show it (LcdTextRuleReferenceTests'
    /// fringes): Chromium's is the case's expectation, and the engine's is Chromium's.
    /// </summary>
    [Theory]
    [MemberData(nameof(SlotCases))]
    public void EachSlotsTextIsLcdOrGrayscaleAsInChromium(string @case, float scale)
    {
        var (document, image, golden) = Rendered(Faded(@case), scale);
        var (_, _, at1, at165) = Slots.Single(s => s.Case == @case);
        var expected = scale == 1 ? at1 : at165;
        // Each line apart (one colour each: LcdTextRuleReferenceTests' fringes measure from the ground to one ink).
        var problems = new List<string>();
        foreach (var line in document.Body.Descendants().OfType<UiElement>().Where(e => e.Tag is "strong" or "em"))
        {
            var box = line.GetBoundingClientRect();
            var chromium = LcdTextRuleReferenceTests.Fringes(golden, box, scale, []);
            var engine = LcdTextRuleReferenceTests.Fringes(image, box, scale, []);
            if (chromium > LcdTextRuleReferenceTests.FringesOfLcd != expected || engine > LcdTextRuleReferenceTests.FringesOfLcd != expected)
                problems.Add($"{line.Tag}: Chromium's {chromium} fringe pixels, the engine's {engine}");
        }
        Assert.True(problems.Count == 0,
            $"{@case}@{ScaleName(scale)}: LCD expected {expected} (past {LcdTextRuleReferenceTests.FringesOfLcd} fringe pixels); " + string.Join("; ", problems));
    }
}
