using Statventure.Core;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.UI;
using Statventure.UI.Dom;

namespace Statventure.Game.Figures;

/// <summary>
/// The item pictures in a document's surfaces (GM3 step 14; Q6, Q7, GM3-P19): a still in a row's, a catalogue row's or a
/// slot's surface (<see cref="ShowStill"/>: drawn once by the shared renderer when its surface is in view, under the
/// frame's budget, kept in the stills' cache), the details' picture a live view rocking slowly (<see cref="ShowLarge"/>:
/// one <see cref="View3D"/> of its own, its scene's models rented while it shows). A surface given another picture never
/// shows the one before; one let go (<see cref="Hide"/>) gives back its still or its view. A live view draws only while its
/// surface is in view (<see cref="SurfaceViews.InView"/>), framed for the size it is drawn at. The live views are on the
/// document's frames while it is visible and taken off while it is hidden (the game's window minimized), going on where
/// they stopped. Step 20's <c>IItemViews</c> shows a <c>GameItem</c>'s picture through this.
/// </summary>
public sealed class ItemPictureViews : IDisposable
{
    readonly ItemPictures _pictures;
    readonly SurfaceViews _surfaces;
    readonly Func<VirtualFileSystem?> _data;
    readonly Dictionary<UiElement, StillPicture> _stills = new(ReferenceEqualityComparer.Instance);
    readonly Dictionary<UiElement, LiveItemView> _live = new(ReferenceEqualityComparer.Instance);
    readonly Action<UiEvent> _visibility;
    bool _disposed;

    /// <param name="pictures">The game's item pictures (the shared renderer, the models' shelf).</param>
    /// <param name="surfaces">The window's surface views (its <see cref="UiHost.Views"/>).</param>
    /// <param name="document">The document whose frames move the live views.</param>
    /// <param name="data">The game's data the pictures' models are read from.</param>
    public ItemPictureViews(ItemPictures pictures, SurfaceViews surfaces, UiDocument document, Func<VirtualFileSystem?> data)
    {
        _pictures = pictures;
        _surfaces = surfaces;
        Document = document;
        _data = data;
        _visibility = _ => Follow();
        document.AddEventListener("visibilitychange", _visibility);
    }

    internal UiDocument Document { get; }

    internal ItemPictures Pictures => _pictures;

    /// <summary>The surfaces with a still.</summary>
    public IReadOnlyCollection<UiElement> Stills => _stills.Keys;

    /// <summary>The surfaces with a live view.</summary>
    public IReadOnlyCollection<UiElement> Live => _live.Keys;

    /// <summary>The live view in <paramref name="surface"/>, if any (the tests' look at it).</summary>
    internal LiveItemView? LiveIn(UiElement surface) => _live.GetValueOrDefault(surface);

    /// <summary>The still in <paramref name="surface"/>, if any.</summary>
    public StillPicture? StillIn(UiElement surface) => _stills.GetValueOrDefault(surface);

    /// <summary>
    /// The still of <paramref name="picture"/> under <paramref name="key"/> (<see cref="ItemPictures.Still"/>) in
    /// <paramref name="surface"/>, in place of what it showed; the same key shown again changes nothing.
    /// </summary>
    public void ShowStill(UiElement surface, object key, ItemPicture picture)
    {
        if (_disposed)
            return;
        if (_stills.TryGetValue(surface, out var shown) && Equals(shown.Key, key))
            return;
        Release(surface);
        var still = _pictures.Still(key, picture);
        _stills[surface] = still;
        _surfaces.Show(surface, still);
    }

    /// <summary>
    /// The details' picture of <paramref name="picture"/> (under <paramref name="key"/>) in <paramref name="surface"/>: a live
    /// view of its kind's large pose, rocking slowly (Q7), framed for the surface's size; the same key shown again changes
    /// nothing. A picture that can't be made (its models not in the data) is logged and shows nothing.
    /// </summary>
    public void ShowLarge(UiElement surface, object key, ItemPicture picture)
    {
        if (_disposed)
            return;
        if (_live.TryGetValue(surface, out var shown) && Equals(shown.Key, key))
            return;
        Release(surface);
        if (_data() is not { } data)
            return;
        ItemScene scene;
        try
        {
            scene = _pictures.LiveScene(data, picture, ItemPictureSize.Large);
        }
        catch (Exception problem) when (ItemPictures.CantBeMade(problem))
        {
            Log.Warning("Items", $"#{surface.Id}: a {picture.Kind} picture can't be made ({problem.Message}): its box stays empty");
            return;
        }
        var live = new LiveItemView(this, key, scene);
        _live[surface] = live;
        _surfaces.Show(surface, live);
        Follow();
    }

    /// <summary>Nothing shown in <paramref name="surface"/> any more: its still or its view given back.</summary>
    public void Hide(UiElement surface) => Release(surface);

    void Release(UiElement surface)
    {
        if (_stills.Remove(surface, out var still))
        {
            _surfaces.Hide(surface);
            still.Dispose();
        }
        if (_live.Remove(surface, out var live))
        {
            _surfaces.Hide(surface);
            if (live.Running)
                Document.RemoveFrameClient(live);
            live.Dispose();
        }
    }

    /// <summary>Whether the live views are off the document's frames (it is hidden).</summary>
    public bool Paused => Document.Hidden;

    void Follow()
    {
        var paused = Paused;
        foreach (var live in _live.Values)
        {
            if (live.Running == !paused)
                continue;
            if (paused)
                Document.RemoveFrameClient(live);
            else
                Document.AddFrameClient(live);
            live.Running = !paused;
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        foreach (var surface in _stills.Keys.Concat(_live.Keys).ToList())
            Release(surface);
        _disposed = true;
        Document.RemoveEventListener("visibilitychange", _visibility);
    }
}

/// <summary>
/// The details' live picture (Q7): its scene's view rocking slowly by its kind's pose (<see cref="ItemPose.AngleAt"/>), on
/// no ground (the box's own shows), framed for the size its surface draws it at (its camera holding the whole sway), drawn
/// only while its surface is in view (its clock goes on meanwhile).
/// </summary>
sealed class LiveItemView : ISurfacePicture, IUiFrameClient, IDisposable
{
    readonly ItemScene _scene;
    double _seconds;
    bool _moved = true;

    public LiveItemView(ItemPictureViews owner, object key, ItemScene scene)
    {
        Key = key;
        _scene = scene;
        View = new View3D(owner.Pictures.Device) { Background = null, Sun = ItemPictureRules.Light, Style = scene.Style };
    }

    public object Key { get; }

    /// <summary>Its own view (never in a surface itself).</summary>
    public View3D View { get; }

    /// <summary>Whether it is on the document's frames.</summary>
    public bool Running { get; set; }

    /// <summary>How long it has rocked, in seconds.</summary>
    public double Seconds => _seconds;

    /// <summary>The size it is framed for, (0, 0) before it is first drawn.</summary>
    public (int Width, int Height) Size { get; private set; }

    internal ItemScene Scene => _scene;

    public int? Texture => View.Texture;

    public void Update(Frame frame, int width, int height, float scale, bool inView)
    {
        if (!inView || width <= 0 || height <= 0)
            return;
        if ((width, height) != Size)
        {
            Size = (width, height);
            View.Camera = _scene.CameraFor(width, height);
        }
        if (_moved)
        {
            View.Items = _scene.ItemsAt(_seconds);
            _moved = false;
        }
        View.Update(frame, width, height, scale);
    }

    /// <summary>The tests' and the approval pictures' moment: rocked for <paramref name="seconds"/> from its rest.</summary>
    internal void Seek(double seconds)
    {
        _seconds = seconds;
        _moved = true;
    }

    void IUiFrameClient.AdvanceFrame(double seconds)
    {
        if (seconds == 0)
            return;
        _seconds += seconds;
        _moved = true;
    }

    void IUiFrameClient.DispatchFrameEvents(UiEventLoop loop)
    {
    }

    public void Dispose()
    {
        View.Dispose();
        _scene.Dispose();
    }
}
