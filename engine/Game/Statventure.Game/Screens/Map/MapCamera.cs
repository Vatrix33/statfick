using Statventure.Game.Data.World;

namespace Statventure.Game.Screens.Map;

/// <summary>The view of the map: where it is and how near (GM4 step C2). The window's buttons, keys and mouse move it, its marks, its scale bar and the land are drawn by it.</summary>
public interface IMapCamera
{
    /// <summary>Where the view is now.</summary>
    MapLook Look { get; }

    /// <summary>Whether the view stays on the hero.</summary>
    bool Following { get; }

    bool CanZoomIn { get; }
    bool CanZoomOut { get; }

    /// <summary>Whether it is still on its way to the hero (<see cref="Pass"/>).</summary>
    bool Moving { get; }

    /// <summary>The view is another one now.</summary>
    event Action? Changed;

    /// <summary>The view has this size, in px.</summary>
    void Resize(double width, double height);

    /// <summary>The hero is here; a view that follows them goes after them (<see cref="Pass"/>), or is there <paramref name="atOnce"/>.</summary>
    void Stand(WorldPoint hero, bool atOnce = false);

    /// <summary>Real time passes: the view goes on after the hero.</summary>
    void Pass(double seconds);

    void ZoomIn();
    void ZoomOut();

    /// <summary>So many times nearer, with the land under a point of the view staying where it is; a view that follows stays on the hero.</summary>
    void ZoomAt(double factor, double x, double y);

    /// <summary>The whole continent (the old <c>map-fit</c>).</summary>
    void WholeMap();

    /// <summary>To the hero, and with them from now on.</summary>
    void Follow();

    /// <summary>To the hero with the zoom a map first opens with, and with them from now on.</summary>
    void Settle();

    /// <summary>Moves the view over the land by so many px.</summary>
    void Pan(double x, double y);

    /// <summary>A way whole in the view, with a margin round it in the continent's units.</summary>
    /// <param name="covered">How much of the view something lies over, in px from the left: the way goes into the rest.</param>
    void Frame(IEnumerable<WorldPoint> way, double margin, double covered = 0);
}

/// <summary>Where a view of the map is: all that a mark's place and a click hang on, since it looks straight down.</summary>
/// <param name="X">The point of the continent in its middle.</param>
/// <param name="Y"><inheritdoc cref="X" path="/summary"/></param>
/// <param name="Scale">The px a unit of the continent takes.</param>
/// <param name="Width">How wide it is, in px.</param>
/// <param name="Height">How high it is, in px.</param>
/// <param name="Region">The scale at which one region fills it: what the names' sizes go by.</param>
/// <param name="Whole">The scale at which the whole continent does, the least there is.</param>
public readonly record struct MapLook(double X, double Y, double Scale, double Width, double Height, double Region, double Whole)
{
    /// <summary>Where a point of the continent is in the view, in px from its left upper corner.</summary>
    public (double X, double Y) ToView(WorldPoint point) => ((point.X - X) * Scale + Width / 2, (point.Y - Y) * Scale + Height / 2);

    /// <summary>The point of the continent under a point of the view.</summary>
    public WorldPoint ToLand(double x, double y) => new(X + (x - Width / 2) / Scale, Y + (y - Height / 2) / Scale);
}

/// <summary>
/// The camera's rules (<c>map.js</c> 78–108 and 345–369), without a document: the zoom goes from the whole continent to ten times a region that fills the
/// view, and the view never leaves the continent and the sea round it. Its limits are the regions' own, so they grow with the data.
/// </summary>
public sealed class MapCamera : IMapCamera
{
    /// <summary>The sea that still shows round the regions, in the continent's units.</summary>
    public const double Margin = 900;

    // How many times nearer than a whole region the view is at first and at the most; what one step of the buttons is; and what is left of the way to the
    // hero after a sixtieth of a second.
    const double First = 3, Nearest = 10, Left = 0.82;

    /// <inheritdoc cref="First"/>
    internal const double Step = 1.5;

    // As near as this to where it goes to, in the continent's units, the view is there.
    const double There = 0.05;

    readonly double _x0, _y0, _x1, _y1, _regionWidth, _regionHeight;
    double _x, _y, _width, _height;
    // How much of the view at its left something lies over: a way framed beside it (Frame) stays there.
    double _covered;
    // The zoom, as a multiple of a region that fills the view: a window of another size keeps it.
    double _zoom = First;
    WorldPoint _hero;

    /// <param name="regions">The regions' maps on the continent.</param>
    public MapCamera(IReadOnlyCollection<ContinentRegion> regions)
    {
        (_x0, _y0, _x1, _y1) = Bounds(regions);
        // "A region" is as large as most are: one that is much larger or smaller doesn't change the zoom of all the others.
        (_regionWidth, _regionHeight) = (Middle(regions.Select(r => r.X1 - r.X0)), Middle(regions.Select(r => r.Y1 - r.Y0)));
        (_width, _height) = (1, 1);
        (_x, _y) = ((_x0 + _x1) / 2, (_y0 + _y1) / 2);
    }

    /// <summary>What a view can show at the most: the regions and the sea round them.</summary>
    public static (double X0, double Y0, double X1, double Y1) Bounds(IReadOnlyCollection<ContinentRegion> regions) =>
        (regions.Min(r => r.X0) - Margin, regions.Min(r => r.Y0) - Margin, regions.Max(r => r.X1) + Margin, regions.Max(r => r.Y1) + Margin);

    static double Middle(IEnumerable<double> sizes)
    {
        var sorted = sizes.Order().ToList();
        return sorted[sorted.Count / 2];
    }

    public event Action? Changed;
    public MapLook Look => new(_x, _y, Scale, _width, _height, Region, Whole);
    public bool Following { get; private set; } = true;
    public bool CanZoomIn => Scale < Region * Nearest - 0.001 * Whole;
    public bool CanZoomOut => Scale > 1.001 * Whole;
    public bool Moving => Following && Goal is var (x, y) && (x != _x || y != _y);

    double Scale => Math.Max(Whole, Region * Math.Min(Nearest, _zoom));

    // The scales at which one region and the whole continent fill the view.
    double Region => Math.Min(_width / _regionWidth, _height / _regionHeight);
    double Whole => Math.Min(_width / (_x1 - _x0), _height / (_y1 - _y0));

    public void Resize(double width, double height) => Change(() => (_width, _height) = (Math.Max(1, width), Math.Max(1, height)));

    public void Stand(WorldPoint hero, bool atOnce = false) => Change(() =>
    {
        _hero = hero;
        if (atOnce && Following)
            Centre();
    });

    public void Pass(double seconds)
    {
        if (!Moving || seconds <= 0)
            return;
        Change(() =>
        {
            var share = 1 - Math.Pow(Left, 60 * seconds);
            (_x, _y) = (_x + (_hero.X - _x) * share, _y + (_hero.Y - _y) * share);
            Keep();
            var (x, y) = Goal;
            if (Math.Abs(x - _x) < There && Math.Abs(y - _y) < There)
                (_x, _y) = (x, y);
        });
    }

    public void ZoomIn() => ZoomAt(Step, _width / 2, _height / 2);
    public void ZoomOut() => ZoomAt(1 / Step, _width / 2, _height / 2);

    public void ZoomAt(double factor, double x, double y) => Change(() =>
    {
        var under = Look.ToLand(x, y);
        To(Scale * factor);
        if (Following)
            Centre();
        else
            (_x, _y) = (under.X - (x - _width / 2) / Scale, under.Y - (y - _height / 2) / Scale);
    });

    public void WholeMap() => Change(() =>
    {
        (Following, _covered) = (false, 0);
        To(Whole);
    });

    public void Follow() => Change(() =>
    {
        (Following, _covered) = (true, 0);
        Centre();
    });

    public void Settle() => Change(() =>
    {
        (_zoom, Following, _covered) = (First, true, 0);
        Centre();
    });

    public void Pan(double x, double y) => Change(() =>
    {
        Following = false;
        (_x, _y) = (_x + x / Scale, _y + y / Scale);
    });

    public void Frame(IEnumerable<WorldPoint> way, double margin, double covered = 0) => Change(() =>
    {
        var points = way.ToList();
        double left = points.Min(p => p.X), right = points.Max(p => p.X), top = points.Min(p => p.Y), bottom = points.Max(p => p.Y);
        (Following, _covered) = (false, covered);
        To(Math.Min((_width - covered) / (right - left + 2 * margin), _height / (bottom - top + 2 * margin)));
        (_x, _y) = ((left + right) / 2 - covered / 2 / Scale, (top + bottom) / 2);
    });

    void To(double scale) => _zoom = Math.Clamp(scale, Whole, Region * Nearest) / Region;

    void Centre() => (_x, _y) = (_hero.X, _hero.Y);

    // Where a view that follows ends: the hero's place, as near as the continent's edge lets it.
    (double X, double Y) Goal => (Inside(_hero.X, _x0, _x1, _width), Inside(_hero.Y, _y0, _y1, _height));

    // What is covered may lie past the continent's edge, so that all of the land can be seen beside it.
    void Keep()
    {
        var aside = _covered / 2 / Scale;
        (_x, _y) = (Inside(_x + aside, _x0, _x1, _width - _covered) - aside, Inside(_y, _y0, _y1, _height));
    }

    // The view's middle on one axis: in the continent's where the view shows all of it, else so that its edges stay inside.
    double Inside(double at, double from, double to, double size)
    {
        var half = size / 2 / Scale;
        return 2 * half >= to - from ? (from + to) / 2 : Math.Clamp(at, from + half, to - half);
    }

    void Change(Action how)
    {
        var before = (Look, Following);
        how();
        Keep();
        if (before != (Look, Following))
            Changed?.Invoke();
    }
}
