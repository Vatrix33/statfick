using System.Numerics;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;

namespace Statventure.Tests.Render3D;

/// <summary>
/// The cel shading at each sample (the user's Q90, the manager's GM2-P52; Docs/Renderer-3D.md, "Cel shading"): on a device
/// with sample-rate shading the cel-shaded meshes are shaded at each sample, the band a hard step there as each of
/// Blender's samples has it, and the resolve averages them; on a device without it (the tests' second device,
/// <see cref="GpuFixture.PixelRateDevice"/>, run as one) once per pixel as before, the band a ramp over the pixel. The ink
/// and the hatching read the pixel's centre on either, so neither moves; the fallback's pictures are held to Blender
/// under M6's limits. The game's tests hold the line the band drew down the lizardman's legs (BandLineTests).
/// </summary>
[Collection("GPU")]
public class CelPerSampleTests(GpuFixture gpu)
{
    /// <summary>
    /// The tests' device shades the cel surfaces at each sample (the PC's GPU and lavapipe both have the feature; a device
    /// without it would draw the fallback's pictures, which the limits tightened after Q90 don't all allow: the Windows
    /// check list's item); the second device, run as one without the feature, once per pixel; a pipeline asking for
    /// sample-rate shading of a device without it is refused.
    /// </summary>
    [Fact]
    public void TheCelShadingFollowsTheDevice()
    {
        Assert.True(gpu.Device.SupportsSampleRateShading, $"{gpu.Device.Name} has no sample-rate shading: the cel shading runs once per pixel there");
        Assert.Equal(("mesh_cel.frag", true), Renderer3D.CelShading(gpu.Device));
        var pixelRate = gpu.PixelRateDevice;
        Assert.False(pixelRate.SupportsSampleRateShading);
        Assert.Equal(("mesh_cel_pixel.frag", false), Renderer3D.CelShading(pixelRate));
        // The meshes' pipelines as the renderer asks for them: the cel ones at each sample on the device with it, every
        // other shading (flat, terrain, water) once per pixel on both.
        foreach (var (device, perSample) in new[] { (gpu.Device, true), (pixelRate, false) })
            foreach (var shading in Enum.GetValues<Shading>())
                foreach (var doubleSided in new[] { false, true })
                {
                    var desc = Renderer3D.MeshPipelineDesc(device, shading, doubleSided, mirrored: false);
                    Assert.Equal(shading == Shading.Cel && perSample, desc.SampleShading);
                    if (shading == Shading.Cel)
                        Assert.Equal(perSample ? "mesh_cel.frag" : "mesh_cel_pixel.frag", desc.FragmentShader);
                }
        var asked = new GraphicsPipelineDesc
        {
            VertexShader = "mesh.vert", FragmentShader = "mesh_cel_pixel.frag", Blend = BlendMode.Opaque,
            ColorFormats = [RenderTarget3D.ColorFormat, RenderTarget3D.SurfaceFormat, RenderTarget3D.SheetFormat], DepthFormat = RenderTarget3D.DepthFormat,
            Samples = RenderTarget3D.Samples, SampleShading = true,
        };
        Assert.Throws<InvalidOperationException>(() => pixelRate.Pipelines.Get(asked));
    }

    const int Size = 64;

    /// <summary>
    /// A quad filling the picture, its corners' normals turned from the sun so that the band edge crosses it slanted (each
    /// row's crossing a different fraction of a pixel along), no hatching. At each sample the band is a hard step, so a
    /// pixel is the lit tone, the shadow tone or one of three mixes of them by how many of its four samples are lit: five
    /// colours at most, and some of the mixes. Once per pixel (the fallback) the ramp gives each pixel the band's share
    /// across it: many more.
    /// </summary>
    [Fact]
    public void TheBandIsAHardStepAtEachSample()
    {
        var perSample = Colours(Band(gpu.Device, hatch: false));
        Assert.True(perSample.Count is >= 3 and <= 5, $"{perSample.Count} colours where the band is a step at each sample (lit, shadow and up to three mixes)");
        var perPixel = Colours(Band(gpu.PixelRateDevice, hatch: false));
        Assert.True(perPixel.Count > 10, $"only {perPixel.Count} colours where the band's ramp spreads over the pixel");
    }

    /// <summary>
    /// The hatching in shadow is the same at each sample as once per pixel: each sample takes the pixel's share of the
    /// hatch line (from the pixel's centre, not from the sample's own place, where it would be the box filter moved and the
    /// lines blurred), so a surface in shadow throughout draws the same bytes on either device.
    /// </summary>
    [Fact]
    public void TheHatchingIsTheSameAtEachSample()
    {
        var shadowed = Band(gpu.Device, hatch: true, inShadow: true);
        Assert.True(Colours(shadowed).Count > 2, "no hatch lines drawn");
        Assert.Equal(Band(gpu.PixelRateDevice, hatch: true, inShadow: true), shadowed);
    }

    /// <summary>
    /// The ink reads the surface record from the pixel's centre on either device (the view position there, the same in
    /// every sample): the lines of M6's scenes with models are the same bytes at each sample as once per pixel.
    /// </summary>
    [Theory]
    [InlineData("cel-side")]
    [InlineData("cel-closeup")]
    [InlineData("ink-models")]
    [InlineData("gear-swing")]
    [InlineData("pose-side")]
    [InlineData("shadow-stage")]
    public void TheInkIsTheSameAtEachSample(string name)
    {
        var scenes = new Render3DReferenceTests(gpu);
        var scene = Scenes3D.All.Single(s => s.Name == name);
        Assert.Equal(scenes.Render(scene, inkOnly: true, device: gpu.PixelRateDevice).Pixels, scenes.Render(scene, inkOnly: true).Pixels);
    }

    /// <summary>
    /// The fallback's pictures (a device without sample-rate shading, the cel shading once per pixel as before Q90) are
    /// held to Blender under M6's limits, which Q90 left as they were: the scenes with the most band edges and hatching.
    /// </summary>
    [Theory]
    [InlineData("cel-side")]
    [InlineData("cel-closeup")]
    [InlineData("model-blocks")]
    [InlineData("gear-swing")]
    [InlineData("shadow-side")]
    public void TheFallbackDrawsWhatBlenderDrew(string name)
    {
        var (problems, actual) = new Render3DReferenceTests(gpu).AgainstBlender(name, gpu.PixelRateDevice);
        var actualPath = Golden.ActualPath("r3d-" + name + "-per-pixel");
        if (problems.Length > 0)
            ImageFile.SavePng(actualPath, actual);
        Assert.True(problems.Length == 0, $"{name} once per pixel: {problems}; render in {actualPath}");
    }

    static HashSet<(byte, byte, byte)> Colours(byte[] pixels) =>
        [.. Enumerable.Range(0, pixels.Length / 4).Select(i => (pixels[i * 4], pixels[i * 4 + 1], pixels[i * 4 + 2]))];

    /// <summary>
    /// The quad drawn on a device: its normals tilted toward +x from the sun by 61.7° to 81.7° across it along a slant
    /// (the band edge at N·L 0.314, 71.7°, near its middle), or 85° to 95° (in shadow throughout).
    /// </summary>
    static byte[] Band(GpuDevice device, bool hatch, bool inShadow = false)
    {
        var corners = new Vector3[] { new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0) };
        Vector3 Normal(Vector3 p)
        {
            var along = (p.X + 0.37f * p.Y) / 1.37f;
            var tilt = (inShadow ? 90 + 5 * along : 71.7f + 10 * along) * MathF.PI / 180;
            return Vector3.Normalize(Vector3.UnitX * MathF.Sin(tilt) + Vector3.UnitZ * MathF.Cos(tilt));
        }
        using var mesh = Mesh.Create(device, [.. corners.Select(p => new Vertex3D(p, Normal(p), default))], [0, 1, 2, 0, 2, 3]);
        var lit = Colors.LinearFromHex("#c8a070");
        var camera = new Camera { Projection = Projection.Orthographic, Position = new(0, 0, 5), Target = Vector3.Zero, OrthographicHeight = 1.8f };
        using var target = new RenderTarget3D(device, Size, Size);
        using var renderer = new Renderer3D(device);
        var frame = device.BeginFrame();
        var item = new DrawItem(mesh, Matrix4x4.Identity, lit) { Shading = Shading.Cel, Shadow = CelStyle.Default.ShadowOf(lit), Hatch = hatch };
        renderer.Render(frame, target, camera, [item], lit, new SunLight(Vector3.UnitZ, 3), CelStyle.Default with { OutlineWidth = 0, InnerWidth = 0 });
        device.EndFrame(frame);
        device.WaitIdle();
        return target.Resolved.ReadPixels();
    }
}
