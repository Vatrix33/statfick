using Statventure.Core;
using Statventure.Graphics;

namespace Statventure.Tests.Infrastructure;

/// <summary>One headless GPU device shared by every GPU test (creating devices is slow).</summary>
public sealed class GpuFixture : IDisposable
{
    public GpuDevice Device { get; }

    readonly Lazy<GpuDevice> _pixelRate = new(() => GpuDevice.Create(new GpuDeviceOptions
    {
        Headless = true, ApplicationName = "Statventure Tests", SampleRateShading = false,
    }));

    public GpuFixture()
    {
#if !STATVENTURE_GAME_TESTS
        // Warnings and errors only, from the first GPU test on. Not in the game's tests: their log captures run beside the
        // GPU tests and need Info, set once for the process (Statventure.Game.Tests' GameTesting.cs, LogCapture).
        Log.Level = LogLevel.Warning;
#endif
        Device = GpuDevice.Create(new GpuDeviceOptions { Headless = true, ApplicationName = "Statventure Tests" });
    }

    /// <summary>
    /// A second device on the same GPU run as one without sample-rate shading (the user's Q90): the cel shading's
    /// fallback, once per pixel (Render3D.Renderer3D.CelShading). Made the first time a test asks for it.
    /// </summary>
    public GpuDevice PixelRateDevice => _pixelRate.Value;

    public void Dispose()
    {
        if (_pixelRate.IsValueCreated)
            _pixelRate.Value.Dispose();
        Device.Dispose();
    }
}

[CollectionDefinition("GPU")]
public sealed class GpuCollection : ICollectionFixture<GpuFixture>;

/// <summary>
/// Wall-clock speed measurements, run alone: xunit runs this collection after the parallel ones, so
/// no other test competes for the cores while they measure (the user's decision of 2026-11-03; on a
/// CPU Vulkan the other tests' rendering shares them too). It has a GPU device of its own.
/// </summary>
[CollectionDefinition("Speed", DisableParallelization = true)]
public sealed class SpeedCollection : ICollectionFixture<GpuFixture>;
