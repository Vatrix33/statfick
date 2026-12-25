using System.Numerics;
using Statventure.Core;
using Statventure.Game.Data.Things;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.UI.Dom;

namespace Statventure.Game.Figures;

/// <summary>
/// The things a fixture's picture is put together of (<see cref="ThingLooks"/>): each one's look, and its model from the item pictures'
/// shelf, held until the picture goes. What the data has not, or not whole, is left out (logged once).
/// </summary>
sealed class FixtureParts(ItemPictures pictures, VirtualFileSystem data) : IDisposable
{
    /// <summary>A thing with its colours and the corners of what its model fills.</summary>
    public sealed record Part(Model Model, Palette Palette, Vector3 Low, Vector3 High);

    readonly Dictionary<string, ThingLook?> _looks = new(StringComparer.Ordinal);
    readonly Dictionary<string, Part?> _parts = new(StringComparer.Ordinal);

    public ThingLook? LookOf(string name) => _looks.TryGetValue(name, out var look) ? look : _looks[name] = ThingLooks.Of(data, name);

    public Part? Of(string name)
    {
        if (_parts.TryGetValue(name, out var part))
            return part;
        if (LookOf(name) is { } look)
            try
            {
                var model = pictures.Shelf.Rent(data, look.Model);
                if (model.Data.RestPoints(Matrix4x4.Identity) is { Count: > 0 } points)
                    part = new Part(model, ThingLooks.PaletteOf(look), points.Aggregate(Vector3.Min), points.Aggregate(Vector3.Max));
                else
                {
                    // A mod's: there is nothing of it to see, and no place to put it by.
                    pictures.Shelf.Return(model);
                    Log.Warning("Items", $"{name} can't be shown ({look.Model} has no points)");
                }
            }
            catch (Exception problem) when (ItemPictures.CantBeMade(problem))
            {
                Log.Warning("Items", $"{name} can't be shown ({problem.Message})");
            }
        return _parts[name] = part;
    }

    public void Dispose()
    {
        foreach (var part in _parts.Values)
            if (part is not null)
                pictures.Shelf.Return(part.Model);
        _parts.Clear();
    }
}

/// <summary>
/// The picture of a fixture of the town (GM6 step C3): one figure put together of models as it is at a moment, seen from the front and
/// above, in the item pictures' light, lens and ink. It is drawn again only when something in it changes, so at rest it costs nothing; a
/// movement is on the document's frames while it lasts. Whoever has movements switched off sees none: only what they lead to.
/// </summary>
abstract class FixtureView : ISurfacePicture, IUiFrameClient, IDisposable
{
    /// <summary>Metres to a unit of the things' models (Tools/Models/things/kit.py), in which places and frames are given here.</summary>
    protected const float Unit = 0.05f;

    /// <summary>A picture lower than this many pixels of the page has the small pictures' thin lines.</summary>
    const float ThinUnder = 100;

    /// <summary>The lines of a higher one: between the small pictures' and the details', which hold one thing each.</summary>
    const float Outline = 1.7f, Inner = 0.95f;

    readonly UiDocument _document;
    readonly CelStyle _style;
    readonly View3D _view;
    readonly Matrix4x4 _seen;
    readonly object _group = new();
    readonly List<Vector3> _frame;
    readonly float _margin;
    double? _at;
    bool _over, _changed = true;
    (int Width, int Height, bool Thin, bool Still) _drawnFor;

    /// <param name="stands">The thing whose look says how all of it stands.</param>
    /// <param name="frame">What the picture must hold, whatever happens in it: nothing jumps.</param>
    /// <param name="margin">The share of each side kept clear of that.</param>
    protected FixtureView(ItemPictures pictures, VirtualFileSystem data, UiDocument document, string stands, IEnumerable<Vector3> frame, float margin)
    {
        (_document, _margin, Pictures, Files) = (document, margin, pictures, data);
        Parts = new FixtureParts(pictures, data);
        _style = pictures.StyleOf(data).Cel;
        _view = new View3D(pictures.Device) { Background = null, Sun = ItemPictureRules.Light };
        var look = Parts.LookOf(stands);
        _seen = Matrix4x4.CreateRotationY(Radians(look?.Turn ?? 0)) * Matrix4x4.CreateRotationX(Radians(look?.FromAbove ?? 0));
        FromAbove = (float)(look?.FromAbove ?? 0);
        _frame = [.. frame.Select(point => Vector3.Transform(point * Unit, _seen))];
    }

    /// <summary>The item pictures whose models, look and scenes these are made of, and the data they are read from.</summary>
    protected ItemPictures Pictures { get; }
    protected VirtualFileSystem Files { get; }

    protected FixtureParts Parts { get; }

    /// <summary>From how far above it is seen, in degrees.</summary>
    protected float FromAbove { get; }

    /// <summary>How long its movement takes, in seconds.</summary>
    protected abstract double Lasts { get; }

    /// <summary>How far its movement is, in seconds; null: it rests.</summary>
    public double? At => _at;

    /// <summary>Whether nothing may move (the system's setting).</summary>
    public bool Unmoved => _document.Styles.Environment.ReducedMotion;

    /// <summary>The tests' look at its pictures.</summary>
    internal View3D View => _view;

    /// <summary>Its movement begins, from the start if it was under way.</summary>
    protected void Play()
    {
        if (_at is null && !_over)
            _document.AddFrameClient(this);
        (_at, _over, _changed) = (0, false, true);
    }

    /// <summary>It looks otherwise now.</summary>
    protected void Changed() => _changed = true;

    /// <summary>Puts everything there is at this moment into <paramref name="scene"/>.</summary>
    protected abstract void Fill(Scene scene);

    protected static float Radians(double degrees) => (float)(degrees * Math.PI / 180);

    /// <summary>From 0 to 1 while <paramref name="at"/> goes from one moment to the other, slow at both.</summary>
    protected static float Smooth(double from, double to, double at)
    {
        var u = (float)Math.Clamp((at - from) / (to - from), 0, 1);
        return u * u * (3 - 2 * u);
    }

    /// <summary>What <see cref="Fill"/> puts together.</summary>
    protected sealed class Scene(FixtureView view, CelStyle style)
    {
        public List<DrawItem> Items { get; } = [];

        /// <summary>A thing at a place, in its own colours or others.</summary>
        public void Add(string name, Matrix4x4 at, Palette? palette = null)
        {
            if (view.Parts.Of(name) is { } part)
                part.Model.Draw(Items, at * view._seen, palette ?? part.Palette, style, owner: view._group, anchor: Vector3.Zero);
        }

        /// <summary>What another picture is made of, at a place.</summary>
        public void Add(IEnumerable<DrawItem> made) => Items.AddRange(made.Select(one => one with { Model = one.Model * view._seen, Group = view._group, Anchor = Vector3.Zero }));

        /// <summary>A flat thing that faces the viewer, turned by <paramref name="roll"/> degrees.</summary>
        public void AddFacing(string name, Vector3 at, float scale, float roll = 0, Palette? palette = null) =>
            Add(name, Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationZ(Radians(roll)) * Matrix4x4.CreateRotationX(Radians(-view.FromAbove)) * Matrix4x4.CreateTranslation(at * Unit), palette);
    }

    int? ISurfacePicture.Texture => _view.Texture;

    void ISurfacePicture.Update(Frame frame, int width, int height, float scale, bool inView)
    {
        if (!inView || width <= 0 || height <= 0)
            return;
        var thin = height < ThinUnder * scale;
        // Movements switched off in the middle of one: what stands still in its place is shown at once.
        var drawnFor = (width, height, thin, _at is not null && Unmoved);
        if (_changed || drawnFor != _drawnFor)
        {
            var style = ItemPictureRules.StyleOf(_style, ItemPictureSize.Small);
            if (!thin)
                style = style with { OutlineWidth = Outline, InnerWidth = Inner, NewStyleGlow = ItemPictureRules.GlowPerOutline * Outline };
            var scene = new Scene(this, style);
            Fill(scene);
            (_view.Items, _view.Style, _view.Camera) = (scene.Items, style, ItemPictureRules.CameraFor(_frame, width, height, _margin));
            (_changed, _drawnFor) = (false, drawnFor);
        }
        _view.Update(frame, width, height, scale);
    }

    void IUiFrameClient.AdvanceFrame(double seconds)
    {
        if (seconds == 0 || _at is not { } at)
            return;
        _over = at + seconds >= Lasts;
        _at = _over ? null : at + seconds;
        _changed |= _over || !Unmoved;
    }

    void IUiFrameClient.DispatchFrameEvents(UiEventLoop loop)
    {
        // Not while the frame goes through its clients.
        if (_over)
            _document.RemoveFrameClient(this);
        _over = false;
    }

    public virtual void Dispose()
    {
        if (_at is not null || _over)
            _document.RemoveFrameClient(this);
        _view.Dispose();
        Parts.Dispose();
    }
}
