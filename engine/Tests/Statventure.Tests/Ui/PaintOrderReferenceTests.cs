using System.Text.Json;
using Statventure.Tests.Infrastructure;

namespace Statventure.Tests.Ui;

/// <summary>
/// Overlapping flex and grid items with an <c>order</c>: the later one lies on top, also when they are layers (positioned,
/// see-through, with a backdrop filter or a z-index), whose list goes by the order too; an item out of flow counts as order 0. As
/// Chromium 152 paints them (Golden/ui-paint-order@1.png, made by Tools/Scripts/make-scaled-paint-references.sh 1 1
/// order-fixtures.json). The shop's window needs it: its two panels change places by <c>order</c>, and their shadows overlap.
/// </summary>
[Collection("GPU")]
public class PaintOrderReferenceTests(GpuFixture gpu)
{
    const string Css = """
        body { background: #fff; }
        .f { position: absolute; display: flex; width: 160px; height: 60px; }
        .g { position: absolute; display: grid; grid-template-columns: 50px 50px 50px; width: 160px; height: 60px; }
        .f > *, .g > * { flex: none; width: 70px; height: 40px; margin-right: -20px; }
        .a { background: #c4473a; order: 2; }
        .b { background: #2a7a4a; margin-top: 8px; }
        .c { background: #2a5a8a; margin-top: 16px; order: -1; }
        .rel > * { position: relative; }
        .see > * { opacity: 0.999; }
        .back > * { backdrop-filter: blur(1px); }
        .z > * { z-index: 1; }
        .zz > .b { z-index: 2; }
        .in > * > * { position: relative; width: 70px; height: 40px; }
        .in > .a > * { background: #e0a030; }
        .in > .b > * { background: #7a3a9a; }
        .in > .c > * { background: #30b0c0; }
        .out { position: absolute; left: 60px; top: 24px; background: #444; order: 5; }
        """;

    static string Items(string kind, int left, int top, string inside = "", string more = "") =>
        $"<div class=\"{kind}\" style=\"left: {left}px; top: {top}px\"><div class=\"a\">{inside}</div><div class=\"b\">{inside}</div><div class=\"c\">{inside}</div>{more}</div>";

    public static readonly PaintFixture Fixture = new("paint-order", 560, 270, Css, string.Concat(
        Items("f", 10, 10), Items("f rel", 200, 10), Items("f see", 390, 10),
        Items("g back", 10, 75), Items("g z", 200, 75), Items("f z zz", 390, 75),
        Items("f in", 10, 140, "<div></div>"), Items("g rel", 200, 140), Items("f back", 390, 140),
        Items("f rel", 10, 205, more: "<div class=\"out\"></div>"), Items("g", 200, 205, more: "<div class=\"out\"></div>")));

    [Fact]
    public void TheFixtureListIsUpToDate()
    {
        var path = Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Reference", "order-fixtures.json");
        var json = JsonSerializer.Serialize(new[] { Fixture }.Select(f => new
        {
            name = f.Name, width = f.Width, height = f.Height, css = LayoutFixtures.BaseCss + f.Css, html = f.Html,
            scrollX = f.ScrollX, scrollY = f.ScrollY, windowFocused = f.WindowFocused,
        }));
        if (!File.Exists(path) || File.ReadAllText(path) != json)
            File.WriteAllText(path, json);
        Assert.NotEmpty(json);
    }

    [Fact]
    public void ItemsLieAsInChromium()
    {
        var image = PaintReferenceTests.Render(gpu.Device, PaintReferenceTests.Build(Fixture), Fixture.Width, Fixture.Height);
        Golden.Match($"ui-{Fixture.Name}@1", image, tolerance: Fixture.Tolerance, maxDifferentRatio: 0.002);
    }
}
