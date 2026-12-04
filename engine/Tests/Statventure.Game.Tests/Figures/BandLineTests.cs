using Statventure.Game.Figures;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Render3D;

namespace Statventure.Game.Tests;

/// <summary>
/// The line the band drew down the lizardman's legs, gone with the cel shading at each sample (the user's Q90, the
/// manager's GM2-P52; Docs/Renderer-3D.md, "Cel shading"). Shaded once per pixel, a pixel where the forward leg's inner
/// side (seen nearly edge-on) covers three samples and the back leg's front the fourth took the band's ramp at the
/// pixel's centre on the back leg's triangle, right at the band edge there, and gave its one sample half the shadow:
/// a column of pixels a few levels dark down the legs that Blender, which shades each sample where it lies, doesn't
/// have. Held where Blender has a reference (the carousel's lizardman) and, in the maker, against the engine's own
/// picture at 4 × 4 its pixels filtered down (each sample there a 16th of a pixel); the fallback's pictures (a device
/// without sample-rate shading, <see cref="GpuFixture.PixelRateDevice"/>) still have it.
/// </summary>
[Collection("GPU")]
public class BandLineTests(GpuFixture gpu)
{
    /// <summary>The inside pixels (the reference's 3 × 3 one colour) off by more than 2 levels, as the comparisons count them, within the given columns.</summary>
    static int Inside(RgbaImage expected, RgbaImage actual, int fromX = 0, int toX = int.MaxValue)
    {
        int w = expected.Width, h = expected.Height, count = 0;
        byte[] e = expected.Pixels, a = actual.Pixels;
        for (var y = 1; y < h - 1; y++)
            for (var x = Math.Max(1, fromX); x <= Math.Min(w - 2, toX); x++)
            {
                var i = (y * w + x) * 4;
                var uniform = true;
                for (var dy = -1; dy <= 1 && uniform; dy++)
                    for (var dx = -1; dx <= 1 && uniform; dx++)
                    {
                        var j = ((y + dy) * w + x + dx) * 4;
                        uniform = e[j] == e[i] && e[j + 1] == e[i + 1] && e[j + 2] == e[i + 2];
                    }
                if (uniform && Enumerable.Range(0, 3).Any(c => Math.Abs(e[i + c] - a[i + c]) > 2))
                    count++;
            }
        return count;
    }

    /// <summary>
    /// The carousel's lizardman (<c>live-races-lizardman-1</c>) against Blender's render: no inside pixel off at each sample
    /// (24 on the GPU and 26 on lavapipe before, nearly all down the legs, columns 106 and 107); once per pixel the line is
    /// there, in the legs' columns.
    /// </summary>
    [Fact]
    public void TheCarouselsLizardmanHasNoLineDownItsLegs()
    {
        var sample = LiveViewReferenceTests.Samples.Single(s => s.Name == "live-races-lizardman-1");
        var reference = ImageFile.Load(Golden.GoldenPath("r3d-" + sample.Name));
        RgbaImage Drawn(GpuDevice device)
        {
            using var shown = new LiveViewReferenceTests.Shown(device, sample);
            var (width, height) = shown.Figure.Size;
            return LiveViewReferenceTests.Render(device, shown.Figure.View, width, height, sample.Scale, lines: false);
        }
        Assert.Equal(0, Inside(reference, Drawn(gpu.Device)));
        var perPixel = Inside(reference, Drawn(gpu.PixelRateDevice), 100, 115);
        Assert.True(perPixel >= 15, $"once per pixel only {perPixel} inside pixels off down the legs");
    }

    /// <summary>The maker's lizardman presets, the four of each sex (the scan that found the line in all eight).</summary>
    public static TheoryData<string> Presets => new(new[] { "male", "female" }.SelectMany(sex => Enumerable.Range(1, 4).Select(n => $"lizardman-{sex}-{n}")));

    /// <summary>
    /// Each of the maker's lizardman presets at scale 1, as the maker shows it at the stand's moment, against the engine's
    /// own picture of the view at 4 × 4 its pixels filtered down (a box in linear light): at each sample no line, at most
    /// one lone inside pixel off by more than 2 (none on the GPU; on lavapipe one in two of the men's, where their legs
    /// part); once per pixel against its own filtered picture, the line down the legs (6 to 14 inside pixels in each, in
    /// runs of 3 to 7 down a column).
    /// </summary>
    [Theory]
    [MemberData(nameof(Presets))]
    public void TheMakersLizardmanPresetHasNoLineDownItsLegs(string preset)
    {
        var perSample = AgainstItsSupersample(gpu.Device, preset);
        Assert.True(perSample <= 1, $"{preset}: at each sample {perSample} inside pixels off against its own filtered picture");
        var perPixel = AgainstItsSupersample(gpu.PixelRateDevice, preset);
        Assert.True(perPixel >= 5, $"{preset}: once per pixel only {perPixel} inside pixels off against its own filtered picture");
    }

    static int AgainstItsSupersample(GpuDevice device, string preset)
    {
        using var data = new LiveViewData(shipped: true);
        using var screens = new LiveScreens(device, data);
        screens.S.NewHero();
        screens.H.Frame();
        screens.S.Click(screens.H.Q("#races-strip .races-strip-item[data-race=\"lizardman\"]"));
        screens.H.Frame();
        screens.H.Q("#races-choose").Click();
        screens.H.Frame();
        screens.H.Q($"#maker-presets [data-preset=\"{preset}\"]").Click();
        screens.H.Frame();
        var figure = (LiveFigure)screens.Maker.ViewIn(screens.Surface.Maker)!;
        figure.Actor!.Animator.Seek(LiveViewReferenceTests.Moment);
        figure.Scene.Advance(0);
        var (width, height) = figure.Size;
        var small = LiveViewReferenceTests.Render(device, figure.View, width, height, 1, lines: false);
        const int k = 4;
        var large = LiveViewReferenceTests.Render(device, figure.View, width * k, height * k, k, lines: false);
        static float Linear(byte b) { var c = b / 255f; return c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f); }
        static byte Srgb(float v) { var c = v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1 / 2.4f) - 0.055f; return (byte)Math.Clamp(MathF.Round(c * 255), 0, 255); }
        var filtered = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                for (var c = 0; c < 4; c++)
                {
                    float sum = 0;
                    for (var dy = 0; dy < k; dy++)
                        for (var dx = 0; dx < k; dx++)
                        {
                            var v = large.Pixels[((y * k + dy) * width * k + x * k + dx) * 4 + c];
                            sum += c == 3 ? v / 255f : Linear(v);
                        }
                    filtered[(y * width + x) * 4 + c] = c == 3 ? (byte)MathF.Round(sum / (k * k) * 255) : Srgb(sum / (k * k));
                }
        return Inside(new RgbaImage(width, height, filtered), small);
    }
}
