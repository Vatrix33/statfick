using System.Runtime.ExceptionServices;
using Brutal.VulkanApi;
using Statventure.Canvas;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.UI.Dom;

namespace Statventure.UI;

/// <summary>
/// Large pictures of a window's document, loaded beside the frame and let go again (GM6 step C2: the shops' painted rooms). An image
/// that a style merely names is read and decoded on the frame's thread when it is first laid out or drawn, and kept as long as the
/// window: right for a small one, but a picture of 1920 × 1350 took some 100 ms that way. One asked for here (<see cref="Load"/>) is
/// read, decoded and put into memory the graphics card copies from by another thread, one picture after the other; the frame that
/// shows it first only records the copy. Of all that only the file goes through the managed heap: the 13 MB of a large picture would
/// bring on collections, which hold up every thread. From when it is there, a url that names it is this picture, until
/// <see cref="LetGo"/>. Its textures and the pixels copied into them have memory of their own (<see cref="ImageDesc.OwnMemory"/>), so that all of
/// it goes back then.
/// <para>
/// Everything here is called on the document's thread, and what was asked for is told there. A picture comes from the document's data
/// (<see cref="UiDocument.Files"/>), not from <see cref="UiHost.LoadImage"/>, whose code is the game's and runs on its own thread. One that
/// can't be shown is reported as any image is.
/// </para>
/// </summary>
public sealed class UiPictures : IDisposable
{
    /// <summary>A picture asked for. The other thread reads <see cref="LetGo"/> and gives <see cref="Made"/>, all else is the document's thread's.</summary>
    sealed class Asked(string url)
    {
        public readonly string Url = url;
        public readonly List<Action<bool>> Tell = [];
        public volatile bool LetGo;
        public Made? Made;
        public CanvasImage? Picture;
    }

    /// <summary>The two textures, empty, and the pixels to be copied into them; the half's begin at <paramref name="HalfAt"/>.</summary>
    sealed record Made(GpuImage Whole, GpuImage Half, GpuBuffer Pixels, ulong HalfAt) : IDisposable
    {
        public void Dispose()
        {
            Whole.Dispose();
            Half.Dispose();
            Pixels.Dispose();
        }
    }

    readonly UiDocument _document;
    readonly GpuDevice _device;
    readonly UiResources _resources;
    readonly Dictionary<string, Asked> _asked = new(StringComparer.Ordinal);
    // Being made, those let go meanwhile too; and those whose copy no frame has recorded yet.
    readonly List<Asked> _inWork = [];
    readonly List<Asked> _toCopy = [];
    // What the other thread has to do, what it is doing now first.
    readonly Queue<(Asked Asked, VirtualFileSystem Files)> _waiting = new();
    Task _worker = Task.CompletedTask;
    bool _disposed;

    internal UiPictures(UiDocument document, GpuDevice device, UiResources resources) => (_document, _device, _resources) = (document, device, resources);

    /// <summary>
    /// Asks for the picture at <paramref name="url"/>, a path in the document's data. <paramref name="there"/> is told once: true as soon as
    /// it can be drawn (at once when it is there already), false when there is none to show. Let go before that, nothing is told.
    /// </summary>
    public void Load(string url, Action<bool>? there = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_asked.TryGetValue(url, out var asked))
        {
            if (asked.Picture is not null)
                there?.Invoke(true);
            else if (there is not null)
                asked.Tell.Add(there);
            return;
        }
        if (_document.Files is not { } files)
        {
            there?.Invoke(false);
            return;
        }
        _asked[url] = asked = new Asked(url);
        if (there is not null)
            asked.Tell.Add(there);
        _inWork.Add(asked);
        lock (_waiting)
        {
            _waiting.Enqueue((asked, files));
            if (_waiting.Count == 1)
                _worker = Task.Factory.StartNew(WorkAll, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
    }

    /// <summary>
    /// Lets the picture go: its memory is free once the graphics card has drawn the last frame with it. Before that the document's styles must
    /// name it no more; one that still does would have it read again, on the frame's thread, and kept.
    /// </summary>
    public void LetGo(string url)
    {
        if (!_asked.Remove(url, out var asked))
            return;
        asked.LetGo = true;
        asked.Picture?.Dispose();
        if (_toCopy.Remove(asked))
            asked.Made!.Pixels.Dispose();
    }

    /// <summary>The pictures that are there (tests, measurements).</summary>
    internal int Count => _asked.Values.Count(asked => asked.Picture is not null);

    /// <summary>Whether the picture asked for at <paramref name="url"/> can be drawn.</summary>
    public bool IsThere(string url) => Find(url) is not null;

    /// <summary>The picture a url names, once it can be drawn.</summary>
    internal CanvasImage? Find(string url) => _asked.TryGetValue(url, out var asked) ? asked.Picture : null;

    /// <summary>Records the copies of the pictures that came since the last frame, before anything draws them.</summary>
    internal void Upload(Frame frame)
    {
        if (_toCopy.Count == 0)
            return;
        var commands = frame.Commands;
        foreach (var asked in _toCopy)
        {
            var made = asked.Made!;
            foreach (var (texture, at) in new[] { (made.Whole, 0ul), (made.Half, made.HalfAt) })
            {
                commands.Transition(texture, VkImageLayout.TransferDstOptimal);
                commands.CopyBufferToImage(made.Pixels, texture, 0, at);
                commands.Transition(texture, VkImageLayout.ShaderReadOnlyOptimal);
            }
            // Within the frame: gone once its copy is done.
            made.Pixels.Dispose();
            asked.Made = null;
        }
        _toCopy.Clear();
    }

    /// <summary>
    /// On the other thread: one picture after the other until none waits. One thread for all of them, which then ends: the C library keeps
    /// some 28 MB of what was freed for each thread that decoded a picture, and the pool's are many.
    /// </summary>
    void WorkAll()
    {
        while (true)
        {
            (Asked Asked, VirtualFileSystem Files) next;
            lock (_waiting)
                next = _waiting.Peek();
            Work(next.Asked, next.Files);
            lock (_waiting)
            {
                _waiting.Dequeue();
                if (_waiting.Count == 0)
                    return;
            }
        }
    }

    /// <summary>On the other thread: makes the picture and says so to the document's.</summary>
    void Work(Asked asked, VirtualFileSystem files)
    {
        Made? made = null;
        ExceptionDispatchInfo? failed = null;
        try
        {
            if (!asked.LetGo)
                made = _resources.Image(asked.Url, files, (width, height, pixels) => Make(_device, width, height, pixels));
        }
        catch (Exception exception)
        {
            // Damaged data is an error (Q6), told on the thread that asked for it.
            failed = ExceptionDispatchInfo.Capture(exception);
        }
        asked.Made = made;
        _document.EventLoop.PostTask(() => Done(asked, failed));
    }

    void Done(Asked asked, ExceptionDispatchInfo? failed)
    {
        if (_disposed)
            return;
        _inWork.Remove(asked);
        var made = asked.Made;
        if (asked.LetGo)
        {
            made?.Dispose();
            return;
        }
        if (made is not null)
        {
            made.Whole.EnterBindless();
            made.Half.EnterBindless();
            asked.Picture = new CanvasImage(_device, made.Whole, made.Half);
            _toCopy.Add(asked);
        }
        else
            _asked.Remove(asked.Url);
        foreach (var tell in asked.Tell)
            tell(made is not null);
        asked.Tell.Clear();
        failed?.Throw();
    }

    static Made Make(GpuDevice device, int width, int height, ReadOnlySpan<byte> image)
    {
        // Premultiplied as CanvasImage keeps it; a JPEG and most pictures have nothing to multiply.
        if (!Opaque(image))
            image = SkiaMipmap.Premultiply(new RgbaImage(width, height, image.ToArray())).Pixels;
        var (halfWidth, halfHeight) = ImageDecodeScale.SizeForLevel(width, height, 1);
        var halfAt = (ulong)image.Length;
        GpuImage? whole = null, half = null;
        GpuBuffer? pixels = null;
        try
        {
            whole = Texture(device, width, height);
            half = Texture(device, halfWidth, halfHeight);
            pixels = GpuBuffer.Create(device, halfAt + (ulong)(halfWidth * halfHeight * 4), 0, MemoryKind.Upload, ownMemory: true);
            pixels.Write(image);
            // For even sizes the same pixels in a fifth of the time, and nothing for the collector.
            if (width % 2 == 0 && height % 2 == 0)
                SkiaMipmap.Downsample(image, width, height, pixels.MappedBytes[(int)halfAt..]);
            else
                pixels.Write<byte>(SkiaMipmap.ScalePixels(new RgbaImage(width, height, image.ToArray()), halfWidth, halfHeight).Pixels, halfAt);
            return new Made(whole, half, pixels, halfAt);
        }
        catch
        {
            whole?.Dispose();
            half?.Dispose();
            pixels?.Dispose();
            throw;
        }
    }

    static bool Opaque(ReadOnlySpan<byte> pixels)
    {
        for (var i = 3; i < pixels.Length; i += 4)
            if (pixels[i] != 255)
                return false;
        return true;
    }

    /// <summary>An empty texture, outside the bindless table, which only the document's thread writes.</summary>
    static GpuImage Texture(GpuDevice device, int width, int height) => GpuImage.Create(device, new ImageDesc { Width = width, Height = height, Bindless = false, OwnMemory = true });

    public void Dispose()
    {
        if (_disposed)
            return;
        foreach (var asked in _inWork)
            asked.LetGo = true;
        _worker.Wait();
        _disposed = true;
        // What was made and not told of any more.
        foreach (var asked in _inWork)
            asked.Made?.Dispose();
        foreach (var url in _asked.Keys.ToList())
            LetGo(url);
        _inWork.Clear();
    }
}
