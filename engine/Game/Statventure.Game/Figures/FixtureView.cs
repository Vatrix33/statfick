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
/// above, in the item pictures' light, lens and ink. It is drawn again only when something in it changes, so at rest it costs nothing; what
/// moves is on the document's frames while it does: a movement while it lasts, what simmers as long as it is shown (GM6-122). Whoever has
/// movements switched off, in the system or the shops' in the game's settings (GM6-165), sees none: only what they lead to.
/// </summary>
abstract class FixtureView : ISurfacePicture, IUiFrameClient, IDisposable
{
    /// <summary>Metres to a unit of the things' models (Tools/Models/things/kit.py), in which places and frames are given here.</summary>
    protected const float Unit = 0.05f;

    /// <summary>A picture lower than this many pixels of the page has the small pictures' thin lines.</summary>
    const float ThinUnder = 100;

    /// <summary>The lines of a higher one: between the small pictures' and the details', which hold one thing each.</summary>
    const float Outline = 1.7f, Inner = 0.95f;

    /// <summary>How often what simmers is drawn, a second: it moves slowly.</summary>
    const int SimmersAt = 30;

    readonly UiDocument _document;
    readonly Func<bool>? _moves;
    readonly CelStyle _style;
    readonly View3D _view;
    readonly Matrix4x4 _seen;
    readonly object _group = new();
    readonly List<Vector3> _frame;
    readonly float _margin;
    double? _at;
    double _simmered;
    bool _running, _changed = true;
    (int Width, int Height, bool Thin, bool Still) _drawnFor;

    /// <param name="stands">The thing whose look says how all of it stands.</param>
    /// <param name="frame">What the picture must hold, whatever happens in it: nothing jumps.</param>
    /// <param name="margin">The share of each side kept clear of that.</param>
    /// <param name="moves">Whether the game's settings let the shops' fixtures move (none: they do).</param>
    protected FixtureView(ItemPictures pictures, VirtualFileSystem data, UiDocument document, string stands, IEnumerable<Vector3> frame, float margin, Func<bool>? moves)
    {
        (_document, _margin, _moves, Pictures, Files) = (document, margin, moves, pictures, data);
        Parts = new FixtureParts(pictures, data);
        _style = pictures.StyleOf(data).Cel;
        _view = new View3D(pictures.Device) { Background = null, Sun = ItemPictureRules.Light };
        var look = Parts.LookOf(stands);
        _seen = Matrix4x4.CreateRotationY(Radians(look?.Turn ?? 0)) * Matrix4x4.CreateRotationX(Radians(look?.FromAbove ?? 0));
        (FromAbove, Turned) = ((float)(look?.FromAbove ?? 0), Radians(look?.Turn ?? 0));
        _frame = [.. frame.Select(point => Vector3.Transform(point * Unit, _seen))];
    }

    /// <summary>The item pictures whose models, look and scenes these are made of, and the data they are read from.</summary>
    protected ItemPictures Pictures { get; }
    protected VirtualFileSystem Files { get; }

    protected FixtureParts Parts { get; }

    /// <summary>From how far above it is seen, in degrees.</summary>
    protected float FromAbove { get; }

    /// <summary>How far all of it is turned about its upright, in radians.</summary>
    protected float Turned { get; }

    /// <summary>How long its movement takes, in seconds.</summary>
    protected abstract double Lasts { get; }

    /// <summary>Whether it moves a little by itself, as long as it is shown.</summary>
    protected virtual bool Simmers => false;

    /// <summary>How far its movement is, in seconds; null: it rests.</summary>
    public double? At => _at;

    /// <summary>How long it has simmered, in seconds: 0 where nothing may move.</summary>
    public double Simmered => Unmoved ? 0 : _simmered;

    /// <summary>Whether nothing may move (the system's setting, or the game's for the shops).</summary>
    public bool Unmoved => _document.Styles.Environment.ReducedMotion || _moves?.Invoke() == false;

    /// <summary>The tests' look at its pictures.</summary>
    internal View3D View => _view;

    /// <summary>Its movement begins, from the start if it was under way.</summary>
    protected void Play()
    {
        (_at, _changed) = (0, true);
        Follow();
    }

    // On the document's frames only while something moves. (Never called while a frame goes through its clients.)
    void Follow()
    {
        var runs = _at is not null || Simmers && !Unmoved;
        if (runs == _running)
            return;
        _running = runs;
        if (runs)
            _document.AddFrameClient(this);
        else
            _document.RemoveFrameClient(this);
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
        // Movements may have been switched on or off since.
        Follow();
        if (!inView || width <= 0 || height <= 0)
            return;
        var thin = height < ThinUnder * scale;
        // Switched off in the middle of one: what stands still in its place is shown at once.
        var drawnFor = (width, height, thin, (_at is not null || Simmers) && Unmoved);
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
        if (seconds == 0)
            return;
        if (_at is { } at)
        {
            _at = at + seconds < Lasts ? at + seconds : null;
            _changed |= _at is null || !Unmoved;
            return;
        }
        var before = Math.Floor(_simmered * SimmersAt);
        _simmered += seconds;
        _changed |= Simmers && !Unmoved && Math.Floor(_simmered * SimmersAt) != before;
    }

    void IUiFrameClient.DispatchFrameEvents(UiEventLoop loop) => Follow();

    public virtual void Dispose()
    {
        if (_running)
            _document.RemoveFrameClient(this);
        _view.Dispose();
        Parts.Dispose();
    }
}
