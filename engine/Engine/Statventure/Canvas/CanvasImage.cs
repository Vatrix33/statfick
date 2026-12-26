using Statventure.Graphics;
using Statventure.Imaging;

namespace Statventure.Canvas;

/// <summary>
/// A raster image as Chromium 152 keeps a decoded one for drawing: its pixels premultiplied
/// (<see cref="SkiaMipmap.Premultiply"/>) and, made the first time a draw needs them, the scaled-down copies cc's
/// software decode cache would make (<see cref="ImageDecodeScale"/>, <see cref="SkiaMipmap.ScalePixels"/>), each a
/// texture of its own. Drawn with <see cref="Canvas.DrawImage(CanvasImage, Core.RectF, Core.RectF?, CornerRadii, SamplerKind)"/>.
/// The textures are made on the device of the first canvas that draws the image. A large picture loaded beside the frame
/// (<see cref="UI.UiPictures"/>) comes with its textures made, itself and one copy of half its size, and keeps no pixels.
/// </summary>
public sealed class CanvasImage : IDisposable
{
    readonly RgbaImage? _premultiplied;
    readonly GpuImage? _half;
    readonly Lock _lock = new();
    readonly Dictionary<(ImageDecodeScale.RectI Source, int Width, int Height), GpuImage> _scaled = [];
    GpuDevice? _device;
    GpuImage? _original;

    /// <param name="straight">The image's pixels as decoded from its file (straight alpha).</param>
    public CanvasImage(RgbaImage straight)
    {
        _premultiplied = SkiaMipmap.Premultiply(straight);
        (Width, Height) = (straight.Width, straight.Height);
    }

    /// <summary>A picture whose textures are made (premultiplied), its own from now on: itself, and a copy of half its size.</summary>
    internal CanvasImage(GpuDevice device, GpuImage original, GpuImage half)
    {
        (_device, _original, _half) = (device, original, half);
        (Width, Height) = (original.Width, original.Height);
    }

    public int Width { get; }
    public int Height { get; }

    /// <summary>
    /// The copy of half the size of the whole image that a picture loaded beside the frame is drawn from wherever it is shrunk to half
    /// or less, null for any other image. Chromium would make a copy of the part drawn for each size of the window, on the frame's thread
    /// here some 50 ms for a room; this one is the same pixels where the part begins on an even pixel, and past a quarter of the size
    /// it is drawn too fine.
    /// </summary>
    internal GpuImage? Half => _half;

    /// <summary>The scaled copies made so far (tests).</summary>
    internal int ScaledCopies
    {
        get
        {
            lock (_lock)
                return _scaled.Count;
        }
    }

    /// <summary>The texture of the image itself.</summary>
    internal GpuImage Original(GpuDevice device)
    {
        lock (_lock)
        {
            Use(device);
            return _original ??= GpuImage.CreateTexture(device, Width, Height, Pixels.Pixels);
        }
    }

    /// <summary>The texture of <paramref name="source"/> scaled down to <paramref name="width"/> × <paramref name="height"/> (cc's kSubrectAndScale).</summary>
    internal GpuImage Scaled(GpuDevice device, ImageDecodeScale.RectI source, int width, int height)
    {
        lock (_lock)
        {
            Use(device);
            if (!_scaled.TryGetValue((source, width, height), out var texture))
            {
                var pixels = ScaledPixels(source, width, height);
                texture = GpuImage.CreateTexture(device, width, height, pixels.Pixels);
                _scaled[(source, width, height)] = texture;
            }
            return texture;
        }
    }

    RgbaImage Pixels => _premultiplied ?? throw new ObjectDisposedException(nameof(CanvasImage), "a picture let go is drawn");

    /// <summary>The scaled copy's pixels (premultiplied): the source part cut out, then <see cref="SkiaMipmap.ScalePixels"/>.</summary>
    internal RgbaImage ScaledPixels(ImageDecodeScale.RectI source, int width, int height)
    {
        var part = Pixels;
        if (source != new ImageDecodeScale.RectI(0, 0, Width, Height))
        {
            part = new RgbaImage(source.Width, source.Height);
            for (var y = 0; y < source.Height; y++)
                Array.Copy(Pixels.Pixels, ((source.Y + y) * Width + source.X) * 4, part.Pixels, y * source.Width * 4, source.Width * 4);
        }
        return SkiaMipmap.ScalePixels(part, width, height);
    }

    void Use(GpuDevice device)
    {
        _device ??= device;
        if (_device != device)
            throw new InvalidOperationException("a canvas image is drawn on one device");
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _original?.Dispose();
            _original = null;
            _half?.Dispose();
            foreach (var texture in _scaled.Values)
                texture.Dispose();
            _scaled.Clear();
        }
    }
}
