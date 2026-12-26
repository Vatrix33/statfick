using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using Statventure.Core;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Platform;
using Statventure.UI.Dom;
using Statventure.UI.Paint;
using CanvasRenderer = Statventure.Canvas.Canvas;

namespace Statventure.UI;

/// <summary>
/// Runs a UI document in a window as Chromium 152 runs a page in its own: GLFW's input becomes the
/// document's (DOM key values and codes, wheel notches, focus and leaving), the document's cursor
/// becomes the window's (system shapes, cursor images), the system's clipboard, caret blink time
/// and reduced-motion setting become the document's, and every frame updates and paints it at the
/// window's pixel density. Images and text resources (SVG) come from <see cref="LoadImage"/> and
/// <see cref="LoadText"/>, else from the document's data (<see cref="UiDocument.Files"/>: PNG and JPEG images
/// decoded, SVG read as text; S7-1, S7-4, Q25). A minimized window's document is hidden (visibilitychange; no frames,
/// its timers throttled as Chromium's, with the sound's audibility from <see cref="Audio"/>), and
/// the document unloads when the host goes (pagehide, unload).
/// </summary>
public sealed class UiHost : IDisposable
{
    readonly Window _window;
    readonly GpuDevice _gpu;
    readonly UiPainter _painter;
    readonly CanvasRenderer _canvas;
    readonly Dictionary<string, LoadedImage?> _images = [];
    readonly UiResources _resources;
    readonly UiHostInput _input;
    Vector2 _viewport;
    float _scale;
    float _pageZoom = 1;

    sealed class LoadedImage
    {
        public required RgbaImage Pixels;
        // Drawn as Chromium draws a decoded image (premultiplied, its scaled-down copies made when needed).
        public Canvas.CanvasImage? Drawn;
    }

    public UiDocument Document { get; }

    /// <summary>The painter (for tests: the text resources it reads).</summary>
    internal UiPainter Painter => _painter;

    /// <summary>The 3D views shown in the document's surface elements (Docs/Renderer-3D.md, "3D views in the UI").</summary>
    public SurfaceViews Views { get; }

    /// <summary>Large pictures loaded beside the frame and let go again (<see cref="UiPictures"/>): drawn wherever a style names their url.</summary>
    public UiPictures Pictures { get; }

    /// <summary>Loads an image by url (RGBA, not premultiplied); null when there is none (then the document's data is read).</summary>
    public Func<string, RgbaImage?>? LoadImage
    {
        get => _resources.LoadImage;
        set => _resources.LoadImage = value;
    }

    /// <summary>Loads a text resource by url (SVG images); null when there is none (then the document's data is read).</summary>
    public Func<string, string?>? LoadText
    {
        get => _resources.LoadText;
        set => _resources.LoadText = value;
    }

    /// <summary>
    /// The application's sound: whether it is audible becomes the document's
    /// (<see cref="UiDocument.Audible"/>), as Chromium's audio service tells a page's scheduler.
    /// </summary>
    public Audio.AudioSystem? Audio { get; set; }

    /// <summary>
    /// The page zoom on top of the window's scale (Electron's zoom factor, 1.2 to the power of the
    /// zoom level); the document lays out at the window's content scale times this.
    /// </summary>
    public float PageZoom
    {
        get => _pageZoom;
        set
        {
            _pageZoom = value;
            Document.SetZoom(_scale > 0 ? _scale : _window.ContentScale, value);
        }
    }

    /// <summary>Pixels a wheel notch scrolls: Chromium 152's 120 on Linux, 100 (three lines of 33⅓) on Windows.</summary>
    public float WheelNotch
    {
        get => _input.WheelNotch;
        set => _input.WheelNotch = value;
    }

    public UiHost(Window window, GpuDevice gpu, UiDocument document)
    {
        _window = window;
        _gpu = gpu;
        Document = document;
        _resources = new UiResources(document, message => Log.Warning("UI", message));
        document.Clipboard = new SystemClipboard();
        document.CaretBlinkInterval = SystemSettings.CaretBlinkInterval;
        Pictures = new UiPictures(document, gpu, _resources);
        document.Layout.Context.ImageSize = url => Pictures.Find(url) is { } picture ? new Vector2(picture.Width, picture.Height)
            : Image(url) is { } image ? new Vector2(image.Pixels.Width, image.Pixels.Height) : null;
        Views = new SurfaceViews(document);
        _painter = new UiPainter(document)
        {
            ImageTexture = Drawn,
            TextResource = _resources.Text,
            SurfaceTexture = Views.Texture,
            SurfacePicture = Views.PictureOf,
        };
        _canvas = new CanvasRenderer(gpu);
        _input = new UiHostInput(document.Input, Window.KeyName)
        {
            WheelNotch = Platform.PlatformBehaviour.Windows ? 100 : 120,
            // At the update's time: a hidden document's clock waits at its last wake-up.
            Visibility = hidden => document.SetHidden(hidden, _time),
        };
        // A task posted from another thread wakes the loop sleeping while the window is minimized.
        document.EventLoop.Wake = Window.PostEmptyEvent;
        _reducedMotion = SystemSettings.ReducedMotion;
        ResizeViewport();
    }

    readonly bool _reducedMotion;

    /// <summary>The system clipboard (GLFW's).</summary>
    sealed class SystemClipboard : IUiClipboard
    {
        public string? ReadText() => Window.Clipboard;
        public void WriteText(string text) => Window.Clipboard = text;
    }

    LoadedImage? Image(string url)
    {
        if (_images.TryGetValue(url, out var image))
            return image;
        image = _resources.Image(url) is { Width: > 0, Height: > 0 } pixels ? new LoadedImage { Pixels = pixels } : null;
        _images[url] = image;
        return image;
    }

    Canvas.CanvasImage? Drawn(string url)
    {
        if (Pictures.Find(url) is { } picture)
            return picture;
        if (Image(url) is not { } image)
            return null;
        return image.Drawn ??= new Canvas.CanvasImage(image.Pixels);
    }

    /// <summary>The document's viewport is the window's size in window units (DIPs), laid out at the window's content scale.</summary>
    void ResizeViewport()
    {
        var size = new Vector2(_window.Width, _window.Height);
        var scale = _window.ContentScale;
        if ((size == _viewport && scale == _scale) || size.X <= 0 || size.Y <= 0)
            return;
        _viewport = size;
        _scale = scale;
        Document.SetZoom(scale, _pageZoom);
        Document.SetViewport(size.X, size.Y, _reducedMotion);
    }

    /// <summary>
    /// A frame: the window's input of this frame goes to the document, which then updates at
    /// <paramref name="time"/> (seconds); the window shows the document's cursor.
    /// </summary>
    double _time;

    public void Update(double time)
    {
        _time = time;
        ResizeViewport();
        _input.Dispatch(_window.Input.Events);
        Document.Audible = Audio?.Audible ?? false;
        Document.Update(time);
        if (Document.Hidden)
        {
            // No frame: the loop sleeps until the document's next throttled timer or change.
            if (Document.NextWakeUp is { } next)
                _window.RequestWakeUp(next - time);
            return;
        }
        UpdateCursor();
    }

    /// <summary>The window closes: the document unloads (pagehide, visibilitychange, unload; <see cref="UiDocument.Unload"/>).</summary>
    public void Unload() => Document.Unload();

    /// <summary>
    /// The window shows the document's cursor: a cursor image (scaled to the window's pixel
    /// density), else the keyword's system cursor. GLFW has no wait, help, cell, alias, copy,
    /// zoom or grab shapes; those show the arrow unless the page gives an image.
    /// </summary>
    void UpdateCursor()
    {
        var input = Document.Input;
        if (input.CursorImage is { } custom && Image(custom.Url) is { } image)
        {
            var scale = _window.ContentScale;
            var hotX = (int)MathF.Round(custom.Hotspot.X * scale);
            var hotY = (int)MathF.Round(custom.Hotspot.Y * scale);
            var key = $"{custom.Url}@{scale}";
            _window.SetCursorImage(key, scale == 1 ? image.Pixels : Scale(image.Pixels, scale), hotX, hotY);
            return;
        }
        _window.Cursor = input.Cursor switch
        {
            "none" => CursorShape.Hidden,
            "pointer" => CursorShape.Hand,
            "text" or "vertical-text" => CursorShape.Text,
            "crosshair" => CursorShape.Crosshair,
            "move" or "all-scroll" => CursorShape.Move,
            "not-allowed" or "no-drop" => CursorShape.NotAllowed,
            "ew-resize" or "e-resize" or "w-resize" or "col-resize" => CursorShape.ResizeHorizontal,
            "ns-resize" or "n-resize" or "s-resize" or "row-resize" => CursorShape.ResizeVertical,
            "nwse-resize" or "nw-resize" or "se-resize" => CursorShape.ResizeNwse,
            "nesw-resize" or "ne-resize" or "sw-resize" => CursorShape.ResizeNesw,
            _ => CursorShape.Arrow,
        };
    }

    /// <summary>An image resampled bilinearly to <paramref name="scale"/> times its size.</summary>
    static RgbaImage Scale(RgbaImage source, float scale)
    {
        var width = Math.Max(1, (int)MathF.Round(source.Width * scale));
        var height = Math.Max(1, (int)MathF.Round(source.Height * scale));
        var result = new RgbaImage(width, height);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var sx = Math.Clamp((x + 0.5f) / scale - 0.5f, 0, source.Width - 1);
                var sy = Math.Clamp((y + 0.5f) / scale - 0.5f, 0, source.Height - 1);
                int x0 = (int)sx, y0 = (int)sy;
                int x1 = Math.Min(x0 + 1, source.Width - 1), y1 = Math.Min(y0 + 1, source.Height - 1);
                float fx = sx - x0, fy = sy - y0;
                for (var c = 0; c < 4; c++)
                {
                    float At(int px, int py) => source.Pixels[(py * source.Width + px) * 4 + c];
                    var top = At(x0, y0) + (At(x1, y0) - At(x0, y0)) * fx;
                    var bottom = At(x0, y1) + (At(x1, y1) - At(x0, y1)) * fx;
                    result.Pixels[(y * width + x) * 4 + c] = (byte)MathF.Round(top + (bottom - top) * fy);
                }
            }
        return result;
    }

    /// <summary>
    /// Paints the document into <paramref name="target"/> (the window's pixels; the document already
    /// works in device pixels), its 3D views rendered first where they changed.
    /// </summary>
    public void Render(Frame frame, GpuImage target)
    {
        Pictures.Upload(frame);
        Views.Update(frame);
        _canvas.Begin(target.Width, target.Height);
        _painter.Paint(_canvas);
        _canvas.Render(frame, target);
        Document.Painted();
    }

    public void Dispose()
    {
        // The document unloads with its window (its listeners run here if Unload wasn't called).
        Document.Unload();
        Document.EventLoop.Wake = null;
        _painter.Dispose();
        _canvas.Dispose();
        Pictures.Dispose();
        foreach (var image in _images.Values)
            image?.Drawn?.Dispose();
        _images.Clear();
    }
}

/// <summary>
/// The images and SVG text a document's urls name (Docs/Assets.md, "UI"; S7-1, S7-4, Q25): what the game's
/// callbacks give, else the file at that data path in the document's data (<see cref="UiDocument.Files"/>),
/// a PNG or JPEG decoded to RGBA (whichever its first bytes say it is, as Chromium goes by them and not by the
/// name), an SVG's UTF-8 text. An image or SVG that isn't there (or isn't a data path, or is a record), isn't a PNG
/// or JPEG, is a JPEG the engine would show otherwise than Chromium (<see cref="JpegFile"/>), is too large
/// (<see cref="MostPixels"/>), doesn't decode or isn't UTF-8 shows nothing and is reported once per url, as Chromium shows a broken image; a damaged pack entry stays an error (Q6). SVG images (<c>.svg</c>, and
/// <c>data:image/svg+xml</c> urls, which the painter reads itself) aren't images here.
/// </summary>
internal sealed class UiResources(UiDocument document, Action<string> report)
{
    static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>
    /// The most pixels an image may have, 4096 × 4096 (GM6-160): a town's four rooms from a mod are then at most some 340 MB of a graphics card's
    /// memory. A file says itself how large it is, and 700 bytes that say 23,000 × 23,000 took 2.8 GB to decode.
    /// </summary>
    internal const int MostPixels = 4096 * 4096;

    /// <summary>The most an image may measure on one side: a texture of more many graphics cards don't take.</summary>
    internal const int MostOnASide = 16384;

    readonly HashSet<string> _reported = new(StringComparer.Ordinal);

    public Func<string, RgbaImage?>? LoadImage { get; set; }
    public Func<string, string?>? LoadText { get; set; }

    /// <summary>The image a url names, or null.</summary>
    public RgbaImage? Image(string url)
    {
        if (LoadImage?.Invoke(url) is { } given)
            return given;
        return document.Files is { } files ? Image(url, files) : null;
    }

    /// <summary>The image a url names in <paramref name="files"/>, without the game's callbacks: on any thread.</summary>
    public RgbaImage? Image(string url, VirtualFileSystem files) => Image(url, files, (width, height, pixels) => new RgbaImage(width, height, pixels.ToArray()));

    /// <summary>What <paramref name="use"/> makes of the image a url names in <paramref name="files"/> (<see cref="ImageFile.Decode"/>): on any thread.</summary>
    public T? Image<T>(string url, VirtualFileSystem files, PixelsUse<T> use) where T : class
    {
        if (IsSvg(url))
            return null;
        if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            Report(url, "is a data: url of a kind the engine doesn't decode (only SVG)");
            return null;
        }
        if (Read(files, url) is not { } bytes)
            return null;
        var jpeg = JpegFile.Is(bytes);
        if (!jpeg && !bytes.AsSpan().StartsWith(PngSignature))
        {
            Report(url, "isn't a PNG or JPEG image");
            return null;
        }
        (long Width, long Height) size = default;
        if (jpeg)
        {
            if (JpegFile.Problem(bytes, out var named) is { } problem)
            {
                Report(url, problem);
                return null;
            }
            size = named;
        }
        // A PNG begins with its size, after the signature and the first chunk's length and name.
        else if (bytes.Length >= 24)
            size = (BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16)), BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20)));
        if (size.Width > MostOnASide || size.Height > MostOnASide || size.Width * size.Height > MostPixels)
        {
            Report(url, $"is {size.Width} × {size.Height} pixels, more than the engine shows ({MostOnASide} on a side, {MostPixels / 1_000_000} million in all)");
            return null;
        }
        try
        {
            return ImageFile.Decode(bytes, use);
        }
        catch (InvalidDataException)
        {
            Report(url, $"doesn't decode as a {(jpeg ? "JPEG" : "PNG")} image");
            return null;
        }
    }

    /// <summary>The text an SVG url names, or null.</summary>
    public string? Text(string url)
    {
        if (LoadText?.Invoke(url) is { } given)
            return given;
        if (document.Files is not { } files || Read(files, url) is not { } bytes)
            return null;
        var start = bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]) ? 3 : 0;
        try
        {
            return Utf8.GetString(bytes, start, bytes.Length - start);
        }
        catch (DecoderFallbackException)
        {
            Report(url, "isn't UTF-8 text");
            return null;
        }
    }

    static bool IsSvg(string url) =>
        url.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) || url.StartsWith("data:image/svg+xml", StringComparison.OrdinalIgnoreCase);

    byte[]? Read(VirtualFileSystem files, string url)
    {
        if (PackPath.Problem(url) is { } problem)
        {
            Report(url, $"isn't a data path ({problem})");
            return null;
        }
        if (!files.Exists(url))
        {
            Report(url, "isn't in the game's data");
            return null;
        }
        if (files.IsRecord(url))
        {
            Report(url, "is a record, not a file");
            return null;
        }
        return files.ReadAllBytes(url);
    }

    void Report(string url, string why)
    {
        lock (_reported)
            if (!_reported.Add(url))
                return;
        report($"'{url}' {why}: it shows nothing");
    }
}
