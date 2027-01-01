using Statventure.Graphics;

namespace Statventure.Render3D;

/// <summary>
/// A picture a <c>surface</c> element shows (<see cref="UI.SurfaceViews"/>; Docs/Renderer-3D.md, "3D views in the UI",
/// "Still pictures"): a live <see cref="View3D"/>, or a still drawn once by the shared renderer (<see cref="StillPictures"/>).
/// </summary>
public interface ISurfacePicture
{
    /// <summary>The bindless index of its picture now (sRGB-encoded, straight colours unless <see cref="Premultiplied"/>); null: none yet, the surface shows its own ground.</summary>
    int? Texture { get; }

    /// <summary>
    /// Brought up to its surface's content box, <paramref name="width"/> × <paramref name="height"/> device pixels at
    /// <paramref name="scale"/> (the ink's), before the document paints; <paramref name="inView"/>: whether any of that box
    /// is in view (<see cref="UI.SurfaceViews.InView"/>).
    /// </summary>
    void Update(Frame frame, int width, int height, float scale, bool inView);

    /// <summary>Whether its colours are premultiplied, not straight: then a pixel may add light to what is under it.</summary>
    bool Premultiplied => false;

    /// <summary>Whether it belongs to the ground it lies on, as an image does: else it is a layer of its own, as a canvas is, and the text over it loses its LCD smoothing.</summary>
    bool PartOfGround => false;
}

/// <summary>
/// The still pictures (GM3 step 14; GM3-P19, Q6, Q7; Docs/Renderer-3D.md, "Still pictures"): one shared
/// <see cref="Renderer3D"/> draws each picture once, from a scene held in a view that is never shown (<see cref="View3D"/>:
/// its items, camera, sun, style and background), into a picture of the surface's size, by the very steps a view makes its
/// own pictures by (<see cref="View3D.RenderInto"/>), so a still is that view's picture pixel for pixel. Its pictures are
/// kept in a cache by key and size, bounded: past <see cref="Bound"/> bytes the stills least recently in view go, so a
/// list scrolled back shows its pictures at once while the memory stays bounded however long the list. A still is drawn
/// only while its surface is in view, at most <see cref="PerFrame"/> a frame (the rest the next frames, in the order their
/// surfaces are updated), and once drawn costs nothing a frame. A target a size (made at the first still of that size, the
/// last <see cref="MaxTargets"/> sizes kept) with one own shadow map for all of them (16 MiB, Docs/Renderer-3D.md, "Own
/// shadows"); when no still is shown any more (every <see cref="StillPicture"/> disposed) everything is given back: the
/// pictures, the targets, the map and the renderer's skinning arenas.
/// </summary>
public sealed class StillPictures(GpuDevice device) : IDisposable
{
    /// <summary>
    /// The cache's bound by default, bytes: 8 MiB, about 186 stills of a 64 px row at 1.65 (106² × 4 bytes), four times the
    /// rows, catalogue rows and slots in view at once on a 3840 × 2160 screen (about 50; Docs/Game/Arms.md, "The item
    /// pictures"), so a list scrolled back three screens draws nothing again.
    /// </summary>
    public const long DefaultBound = 8 << 20;

    /// <summary>The stills drawn a frame by default (Docs/Renderer-3D.md, "Still pictures": measured on the GPU and on lavapipe).</summary>
    public const int DefaultPerFrame = 6;

    /// <summary>The targets kept by default, one a size (a row's, a slot's, a catalogue row's; a fourth for a screen's change of scale).</summary>
    public const int DefaultMaxTargets = 4;

    /// <summary>The cache's bound in bytes of pictures (4 a pixel): past it the stills least recently in view go first; those in view this frame stay.</summary>
    public long Bound { get; init; } = DefaultBound;

    /// <summary>How many stills are drawn at most in one frame (the frame's budget).</summary>
    public int PerFrame { get; init; } = DefaultPerFrame;

    /// <summary>How many targets (one a size) are kept; the least recently used goes past it.</summary>
    public int MaxTargets { get; init; } = DefaultMaxTargets;

    readonly Renderer3D _renderer = new(device);
    readonly List<((int Width, int Height) Size, RenderTarget3D Target)> _targets = [];
    readonly Dictionary<(object Key, int Width, int Height, float Scale), Entry> _entries = [];
    GpuImage? _ownShadowMap;
    int _shown;
    long _frame = -1;
    int _drawnThisFrame;
    bool _disposed;

    sealed class Entry(GpuImage picture, long bytes)
    {
        public GpuImage Picture { get; } = picture;
        public long Bytes { get; } = bytes;
        public long LastInView;
    }

    /// <summary>The bytes of the pictures kept now.</summary>
    public long Bytes { get; private set; }

    /// <summary>How many pictures are kept now.</summary>
    public int Count => _entries.Count;

    /// <summary>How many stills it has drawn (each drawn once while it stays kept).</summary>
    public int DrawCount { get; private set; }

    /// <summary>How many stills are shown (<see cref="StillPicture"/>s not yet disposed).</summary>
    public int Shown => _shown;

    /// <summary>The targets kept now, by size (the tests' look at them).</summary>
    internal IReadOnlyList<(int Width, int Height)> TargetSizes => [.. _targets.Select(t => t.Size)];

    /// <summary>Whether the shared own shadow map was made (the tests' look at it).</summary>
    internal bool HasOwnShadowMap => _ownShadowMap is not null;

    /// <summary>The renderer (the tests' look at its arenas).</summary>
    internal Renderer3D Renderer => _renderer;

    /// <summary>The kept picture of <paramref name="key"/> at this size, if any (the tests' look at it).</summary>
    internal GpuImage? PictureOf(object key, int width, int height, float scale) => _entries.GetValueOrDefault((key, width, height, scale))?.Picture;

    /// <summary>Whether a picture of <paramref name="key"/> at this size is kept.</summary>
    public bool Has(object key, int width, int height, float scale) => _entries.ContainsKey((key, width, height, scale));

    /// <summary>
    /// A still of <paramref name="key"/> for a surface (<see cref="UI.SurfaceViews.Show(UI.Dom.UiElement, ISurfacePicture)"/>):
    /// its picture the cache's for its key at the surface's size, drawn when it isn't there from the scene
    /// <paramref name="scene"/> makes for that size (a view of its own, never shown; null: nothing can be drawn, the surface
    /// keeps its ground), which is disposed once drawn. Dispose it when the surface lets it go.
    /// </summary>
    public StillPicture Show(object key, Func<int, int, float, View3D?> scene)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _shown++;
        return new StillPicture(this, key, scene);
    }

    /// <summary>A still let go: when it was the last, everything is given back.</summary>
    internal void Released()
    {
        if (--_shown > 0 || _disposed)
            return;
        GiveBack();
    }

    /// <summary>The picture of <paramref name="key"/> at this size, drawn now if it isn't kept, it is in view and the frame's budget allows.</summary>
    internal GpuImage? PictureFor(Frame frame, object key, Func<int, int, float, View3D?> scene, ref bool refused, int width, int height, float scale, bool inView)
    {
        if (frame.Number != _frame)
            (_frame, _drawnThisFrame) = (frame.Number, 0);
        if (_entries.TryGetValue((key, width, height, scale), out var entry))
        {
            if (inView)
                entry.LastInView = frame.Number;
            return entry.Picture;
        }
        if (!inView || refused || _drawnThisFrame >= PerFrame || width <= 0 || height <= 0)
            return null;
        var view = scene(width, height, scale);
        if (view is null)
        {
            // Nothing to draw for it: asked again only when the surface is given another scene.
            refused = true;
            return null;
        }
        _drawnThisFrame++;
        GpuImage picture;
        using (view)
        {
            var target = TargetFor(width, height);
            picture = GpuImage.CreateRenderTarget(device, width, height);
            view.RenderInto(frame, _renderer, target, picture, scale);
        }
        DrawCount++;
        entry = new Entry(picture, 4L * width * height) { LastInView = frame.Number };
        _entries[(key, width, height, scale)] = entry;
        Bytes += entry.Bytes;
        Trim(frame.Number);
        return picture;
    }

    /// <summary>Past the bound, the stills least recently in view go (those in view this frame stay, so a frame can hold more than the bound).</summary>
    void Trim(long frame)
    {
        if (Bytes <= Bound)
            return;
        foreach (var (key, entry) in _entries.Where(e => e.Value.LastInView < frame).OrderBy(e => e.Value.LastInView).ToList())
        {
            if (Bytes <= Bound)
                break;
            _entries.Remove(key);
            Bytes -= entry.Bytes;
            // Released once the frames still drawing with it finish.
            entry.Picture.Dispose();
        }
    }

    RenderTarget3D TargetFor(int width, int height)
    {
        var at = _targets.FindIndex(t => t.Size == (width, height));
        if (at >= 0)
        {
            var found = _targets[at];
            _targets.RemoveAt(at);
            _targets.Add(found);
            return found.Target;
        }
        if (_targets.Count >= MaxTargets)
        {
            _targets[0].Target.Dispose();
            _targets.RemoveAt(0);
        }
        var target = new RenderTarget3D(device, width, height, OwnShadowMap);
        _targets.Add(((width, height), target));
        return target;
    }

    GpuImage OwnShadowMap() => _ownShadowMap ??= GpuImage.CreateDepth(device, RenderTarget3D.OwnShadowSize, RenderTarget3D.OwnShadowSize, RenderTarget3D.DepthFormat, sampled: true);

    /// <summary>Every picture, target and the map given back, and the renderer's arenas (released once the frames still drawing with them finish).</summary>
    void GiveBack()
    {
        foreach (var entry in _entries.Values)
            entry.Picture.Dispose();
        _entries.Clear();
        Bytes = 0;
        foreach (var (_, target) in _targets)
            target.Dispose();
        _targets.Clear();
        _ownShadowMap?.Dispose();
        _ownShadowMap = null;
        _renderer.Dispose();
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        GiveBack();
    }
}

/// <summary>
/// One surface's still (<see cref="StillPictures.Show"/>): the cache's picture of its key at the surface's size, drawn when
/// its surface is in view and the frame's budget allows; until then none (the surface shows its ground), never another
/// key's picture. Disposed when its surface lets it go.
/// </summary>
public sealed class StillPicture : ISurfacePicture, IDisposable
{
    readonly StillPictures _stills;
    readonly Func<int, int, float, View3D?> _scene;
    bool _refused, _disposed;

    internal StillPicture(StillPictures stills, object key, Func<int, int, float, View3D?> scene)
    {
        _stills = stills;
        Key = key;
        _scene = scene;
    }

    /// <summary>What it shows (the cache's key).</summary>
    public object Key { get; }

    public int? Texture { get; private set; }

    /// <summary>Whether its scene could make nothing (the surface keeps its ground).</summary>
    public bool Refused => _refused;

    public void Update(Frame frame, int width, int height, float scale, bool inView)
    {
        if (_disposed)
            return;
        Texture = _stills.PictureFor(frame, Key, _scene, ref _refused, width, height, scale, inView)?.BindlessIndex;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        Texture = null;
        _stills.Released();
    }
}
