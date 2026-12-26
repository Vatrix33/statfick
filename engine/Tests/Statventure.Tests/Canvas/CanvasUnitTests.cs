using System.Numerics;
using Statventure.Canvas;
using Statventure.Core;
using Statventure.Tests.Infrastructure;
using Statventure.Text;
using CanvasRenderer = Statventure.Canvas.Canvas;
using Path = Statventure.Canvas.Path;

namespace Statventure.Tests.Canvas;

public class ColorAndGeometryTests
{
    [Fact]
    public void HexColoursParseInEveryForm()
    {
        Assert.Equal(Color.FromBytes(255, 0, 0), Color.FromHex("#f00"));
        Assert.Equal(Color.FromBytes(0x13, 0x0e, 0x0b), Color.FromHex("#130e0b"));
        Assert.Equal(Color.FromBytes(255, 255, 255, 0x80), Color.FromHex("#ffffff80"));
        Assert.Equal("#c9533a", Color.FromHex("#C9533A").ToHex());
    }

    [Fact]
    public void ColoursMixInPremultipliedSpaceLikeCss()
    {
        // Half way from opaque red to transparent is half-transparent red, not darkened.
        var mixed = Color.Lerp(new Color(1, 0, 0), Color.Transparent, 0.5f);
        Assert.Equal(1f, mixed.R, 3);
        Assert.Equal(0.5f, mixed.A, 3);
    }

    [Fact]
    public void RectanglesIntersectAndTransform()
    {
        var a = new RectF(0, 0, 10, 10);
        Assert.Equal(new RectF(5, 5, 5, 5), a.Intersect(new RectF(5, 5, 10, 10)));
        Assert.True(a.Intersect(new RectF(20, 20, 5, 5)).IsEmpty);
        var rotated = a.Transform(Matrix3x2.CreateRotation(MathF.PI / 4));
        Assert.Equal(MathF.Sqrt(200), rotated.Width, 3);
    }

    [Fact]
    public void ColorMatricesFollowTheFilterEffectsSpecification()
    {
        var red = new Vector4(1, 0, 0, 1);
        var gray = ColorMatrix.For(Filter.Grayscale(1)).Apply(red);
        Assert.Equal(0.2126f, gray.X, 3);
        Assert.Equal(0.2126f, gray.Y, 3);
        var bright = ColorMatrix.For(Filter.Brightness(2)).Apply(new Vector4(0.25f, 0.5f, 0.1f, 1));
        Assert.Equal(new Vector4(0.5f, 1f, 0.2f, 1), bright);
        var half = ColorMatrix.For(Filter.Opacity(0.5f)).Apply(red);
        Assert.Equal(0.5f, half.W, 3);
        var chained = ColorMatrix.Then(ColorMatrix.For(Filter.Brightness(2)), ColorMatrix.For(Filter.Brightness(0.5f))).Apply(red);
        Assert.Equal(red, chained);
    }

    [Fact]
    public void CornerRadiiShrinkWhenTheyDoNotFit()
    {
        var radii = new CornerRadii(60).Fit(new Vector2(100, 40));
        Assert.Equal(20f, radii.TopLeft.X, 3);
        Assert.Equal(20f, radii.TopLeft.Y, 3);
    }
}

public class PathTests
{
    static byte[] Rasterize(Path path, int size, FillRule rule = FillRule.NonZero) =>
        PathRasterizer.Fill(path.Flatten(Matrix3x2.Identity).Select(c => (IReadOnlyList<Vector2>)c.Points), size, size, rule);

    [Fact]
    public void ASquareCoversExactlyItsArea()
    {
        var coverage = Rasterize(Path.Rectangle(new RectF(2.5f, 2.5f, 10, 10)), 16);
        var area = coverage.Sum(b => b / 255.0);
        Assert.Equal(100.0, area, 0);
        Assert.InRange(coverage[2 * 16 + 2], 60, 68);    // a quarter-covered corner pixel
        Assert.InRange(coverage[2 * 16 + 5], 125, 130);  // a half-covered edge pixel
        Assert.Equal(255, coverage[5 * 16 + 5]);
    }

    [Fact]
    public void ACircleCoversPiRSquared()
    {
        // Curves are flattened to within 0.1 px, so the area is a little under pi r^2.
        var coverage = Rasterize(Path.Circle(new Vector2(20, 20), 15), 40);
        Assert.InRange(coverage.Sum(b => b / 255.0), Math.PI * 225 * 0.99, Math.PI * 225);
    }

    [Fact]
    public void EvenOddLeavesTheStarCentreEmpty()
    {
        var star = Path.ParseSvg("M60 5 L95 110 L5 40 L115 40 L25 110 Z");
        var nonzero = Rasterize(star, 120);
        var evenOdd = Rasterize(star, 120, FillRule.EvenOdd);
        Assert.Equal(255, nonzero[60 * 120 + 60]);
        Assert.Equal(0, evenOdd[60 * 120 + 60]);
    }

    [Fact]
    public void SvgPathDataParsesRelativeAndShorthandCommands()
    {
        var a = Path.ParseSvg("M10 10 h20 v20 h-20 z");
        var b = Path.ParseSvg("M10,10 L30,10 L30,30 L10,30 Z");
        Assert.Equal(b.ToString(), a.ToString());
        // S reflects the previous control point (20,10) through the current point (20,20).
        var smooth = Path.ParseSvg("M0 0 C10 0 20 10 20 20 S30 40 40 40");
        Assert.Equal("M0 0 C10 0 20 10 20 20 C20 30 30 40 40 40", smooth.ToString());
        var exponents = Path.ParseSvg("M1e1 -5E-1 l.5.5");
        Assert.Equal("M10 -0.5 L10.5 0", exponents.ToString());
        // A command after a Z goes on from where the piece began.
        Assert.Equal("M10 10 L30 10 Z M10 10 L15 15", Path.ParseSvg("M10 10 h20 z l5 5").ToString());
    }

    [Theory]
    [InlineData("10 10 L20 20")]
    // Numbers after a Z, which takes none: a second piece without its M.
    [InlineData("M0 0 L10 0 L0 10 Z 20 20 L30 20 L20 30 Z")]
    // An arc that stops before its flags, between them, and one whose flag is none.
    [InlineData("M0 0 A5 5 0")]
    [InlineData("M0 0 A5 5 0 1")]
    [InlineData("M0 0 A5 5 0 1 2 9 9")]
    [InlineData("M0 0 L10")]
    [InlineData("M0 0 X10 10")]
    public void SvgPathDataThatCantBeReadIsRefused(string data) =>
        Assert.True(Task.Run(() => Assert.Throws<FormatException>(() => Path.ParseSvg(data))).Wait(TimeSpan.FromSeconds(10)), "it never ends");

    [Fact]
    public void ArcsEndExactlyWhereTheyShould()
    {
        var path = Path.ParseSvg("M10 60 A50 50 0 0 1 110 60");
        var last = path.Flatten(Matrix3x2.Identity)[0].Points[^1];
        Assert.Equal(110f, last.X, 3);
        Assert.Equal(60f, last.Y, 3);
        // A half circle above the chord: its top is 50 above.
        var top = path.Flatten(Matrix3x2.Identity)[0].Points.Min(p => p.Y);
        Assert.Equal(10f, top, 1);
    }

    [Fact]
    public void StrokesCoverWidthTimesLength()
    {
        var line = Path.ParseSvg("M5 10 L35 10");
        var polygons = PathRasterizer.Stroke(line.Flatten(Matrix3x2.Identity), new StrokeStyle(4));
        var coverage = PathRasterizer.Fill(polygons, 40, 20, FillRule.NonZero);
        Assert.Equal(120.0, coverage.Sum(b => b / 255.0), 0);
        var squared = PathRasterizer.Stroke(line.Flatten(Matrix3x2.Identity), new StrokeStyle(4, Cap: LineCap.Square));
        Assert.Equal(136.0, PathRasterizer.Fill(squared, 40, 20, FillRule.NonZero).Sum(b => b / 255.0), 0);
    }
}

[Collection("GPU")]
public class AtlasTests(GpuFixture gpu)
{
    [Fact]
    public void EntriesArePackedWithoutOverlap()
    {
        using var atlas = new TextureAtlas(gpu.Device, pageSize: 128, maxPages: 1);
        var entries = Enumerable.Range(0, 20).Select(i => atlas.Add(20, 10 + i % 5, new byte[20 * (10 + i % 5)])).ToList();
        for (var i = 0; i < entries.Count; i++)
            for (var j = i + 1; j < entries.Count; j++)
            {
                var a = entries[i];
                var b = entries[j];
                var overlap = a.Page == b.Page && a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
                Assert.False(overlap, $"entries {i} and {j} overlap");
            }
    }

    /// <summary>
    /// A full atlas takes pages past its budget rather than clear while a frame's draws still use its entries (GM3-P67:
    /// cleared in the middle of a frame, it spoiled what the frame had drawn from it), and is cleared between frames, back
    /// within its budget; an atlas within its budget keeps its entries from one frame to the next.
    /// </summary>
    [Fact]
    public void AFullAtlasGrowsInTheFrameAndIsClearedAfterIt()
    {
        using var atlas = new TextureAtlas(gpu.Device, pageSize: 128, maxPages: 1);
        var generation = atlas.Generation;
        // Four 60 px squares to a page of 128 (two shelves of two).
        var entries = Enumerable.Range(0, 40).Select(_ => atlas.Add(60, 60, new byte[3600])).ToList();
        Assert.Equal(generation, atlas.Generation);
        Assert.Equal(10, atlas.PageCount);
        Assert.Equal(40, entries.Select(e => (e.Page, e.X, e.Y)).Distinct().Count());
        Assert.True(atlas.TrimAfterFrame());
        Assert.Equal(generation + 1, atlas.Generation);
        Assert.Equal(1, atlas.PageCount);
        Assert.Equal(0, atlas.UsedPages);
        for (var i = 0; i < 4; i++)
            atlas.Add(60, 60, new byte[3600]);
        Assert.False(atlas.TrimAfterFrame());
        Assert.Equal(generation + 1, atlas.Generation);
        Assert.Equal(1, atlas.UsedPages);
    }

    /// <summary>
    /// The canvas's atlases are trimmed when its next frame begins: the shared coverage atlas, the LCD glyphs' and the
    /// hairlines', each filled past its budget in one frame (an entry over half a page wide takes a page of its own).
    /// </summary>
    [Fact]
    public void EachOfTheCanvasAtlasesIsTrimmedWhenTheNextFrameBegins()
    {
        using var canvas = new CanvasRenderer(gpu.Device);
        canvas.Begin(100, 100);
        TextureAtlas[] atlases = [canvas.Atlas, canvas.LcdAtlas, canvas.HairlineAtlas];
        var generations = atlases.Select(a => a.Generation).ToArray();
        foreach (var atlas in atlases)
        {
            var side = atlas.PageSize / 2 + 1;
            var pixels = new byte[side * side * atlas.BytesPerPixel];
            for (var i = 0; i <= atlas.MaxPages; i++)
                atlas.Add(side, side, pixels);
            Assert.Equal(atlas.MaxPages + 1, atlas.PageCount);
        }
        Assert.Equal(generations, atlases.Select(a => a.Generation));
        canvas.Begin(100, 100);
        Assert.Equal(generations.Select(g => g + 1), atlases.Select(a => a.Generation));
        Assert.All(atlases, a => Assert.Equal(a.MaxPages, a.PageCount));
        Assert.All(atlases, a => Assert.Equal(0, a.UsedPages));
    }

    /// <summary>
    /// Text that turns has a new matrix, and so new images, every frame (GM4 step C2). What the canvas remembers of them goes
    /// when their atlas is cleared, and only then: it never holds more than the atlas, and text that stands still keeps its
    /// images. The coverage atlas and the LCD glyphs' are each on their own.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TurnedGlyphsAreForgottenWithTheirAtlas(bool lcd)
    {
        using var canvas = new CanvasRenderer(gpu.Device) { FontSettings = new() { Antialias = TextAntialias.SubpixelRgb } };
        var line = TextLayout.Create(TestFonts.Library, "Greenwatch", new TextStyle { Families = ["Lato"], Size = 20 });
        int Kept(bool ofLcd) => ofLcd ? canvas.TurnedGlyphsKept.Lcd : canvas.TurnedGlyphsKept.Coverage;
        // One frame with the line turned by each of the angles; returns how many images are kept after it.
        int Turned(bool asLcd, params float[] angles)
        {
            canvas.Begin(300, 300);
            canvas.TextLcd = asLcd;
            foreach (var angle in angles)
            {
                canvas.PushTransform(Matrix3x2.CreateRotation(angle, new Vector2(150, 150)));
                canvas.DrawText(line, new Vector2(100, 140));
                canvas.PopTransform();
            }
            return Kept(asLcd);
        }
        var other = Turned(!lcd, 0.3f);
        var one = Turned(lcd, 0.3f);
        Assert.InRange(one, 5, 10);
        Assert.Equal(one, Turned(lcd, 0.3f));
        var many = Turned(lcd, [.. Enumerable.Range(0, 50).Select(i => 0.3f + i * 0.01f)]);
        Assert.InRange(many, 45 * 5, 50 * 10);

        var atlas = lcd ? canvas.LcdAtlas : canvas.Atlas;
        var side = atlas.PageSize / 2 + 1;
        for (var i = 0; i <= atlas.MaxPages; i++)
            atlas.Add(side, side, new byte[side * side * atlas.BytesPerPixel]);
        Assert.Equal(many, Kept(lcd));
        Assert.Equal(one, Turned(lcd, 0.3f));
        Assert.Equal(1, atlas.Generation);
        // From then on they are kept again, and the other atlas's never went.
        Assert.True(Turned(lcd, 0.5f) > one);
        Assert.Equal(other, Kept(!lcd));
        Assert.Equal(other, Turned(!lcd, 0.3f));
    }

    /// <summary>
    /// A frame whose masks fill the canvas's coverage atlas (GM3-P67; the old game's shop, whose scenery's paths filled it
    /// and lost glyphs drawn before them): a star drawn first, then twenty squares' masks of about a megapixel each, more
    /// than the atlas's four pages of 2048² hold; the star's pixels are those it has drawn alone, and the atlas is cleared
    /// when the next frame begins.
    /// </summary>
    [Fact]
    public void AFrameThatFillsTheAtlasKeepsItsEarlierDraws()
    {
        const int width = 1250, height = 1000, star = 240;
        var device = gpu.Device;
        using var canvas = new CanvasRenderer(device);
        using var target = Statventure.Graphics.GpuImage.CreateRenderTarget(device, width, height);
        byte[] Draw(int squares)
        {
            var frame = device.BeginFrame();
            canvas.Begin(width, height);
            canvas.FillRect(new RectF(0, 0, width, height), Color.White);
            canvas.FillPath(Path.ParseSvg("M120 10 L190 230 L10 90 L230 90 L50 230 Z"), Brush.Solid(Color.FromHex("#2a4d8f")));
            for (var i = 0; i < squares; i++)
                canvas.FillPath(Path.Rectangle(new RectF(250 + i * 0.25f, 0.5f, 1000 - i, 999)), Brush.Solid(Color.FromHex("#c9533a")));
            if (squares > 0)
            {
                Assert.True(canvas.Atlas.PageCount > canvas.Atlas.MaxPages, $"{canvas.Atlas.PageCount} pages");
                Assert.Equal(0, canvas.Atlas.Generation);
            }
            canvas.Render(frame, target);
            device.EndFrame(frame);
            device.WaitIdle();
            return target.ReadPixels();
        }
        var alone = Draw(0);
        var filled = Draw(20);
        var differing = 0;
        for (var y = 0; y < star; y++)
            for (var x = 0; x < star; x++)
                for (var c = 0; c < 4; c++)
                    if (alone[(y * width + x) * 4 + c] != filled[(y * width + x) * 4 + c])
                    {
                        differing++;
                        break;
                    }
        Assert.Equal(0, differing);
        canvas.Begin(width, height);
        Assert.Equal(1, canvas.Atlas.Generation);
        Assert.Equal(canvas.Atlas.MaxPages, canvas.Atlas.PageCount);
    }
}
