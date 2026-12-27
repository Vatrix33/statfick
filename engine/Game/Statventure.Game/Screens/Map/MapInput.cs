using Statventure.Game.Data.World;

namespace Statventure.Game.Screens.Map;

/// <summary>What the mouse is doing on the map.</summary>
enum MapGrip
{
    None,

    /// <summary>The left button is down, not long enough yet to steer: let go now it is a click.</summary>
    Held,

    /// <summary>The hero follows the pointer.</summary>
    Steering,

    /// <summary>The right or the middle button moves the view.</summary>
    Panning,
}

/// <summary>
/// The mouse and the wheel on the map (GM4 step C2; <c>map.js</c> 938–964 and 1267–1332), without a document: a click sets out, the left button held steers,
/// the right or the middle one drags the view, the wheel zooms round the pointer. Places are px from the view's left upper corner.
/// </summary>
/// <param name="camera">The view it moves.</param>
/// <param name="steer">The hero is to go to this point; whether they do.</param>
sealed class MapInput(IMapCamera camera, Func<WorldPoint, bool> steer)
{
    /// <summary>How long the left button is down before it steers, and how long until the pointer is looked at again, in ms.</summary>
    public const double Hold = 180, Again = 150;

    // The hero gets a new way once the pointer's place on the land is another by as much, in the continent's units.
    const double Another = 6;

    double _x, _y;
    WorldPoint? _last;
    bool _steered;

    public MapGrip Grip { get; private set; }

    /// <summary>A button goes down on the map.</summary>
    /// <param name="button">As the DOM numbers them: 0 the left, 1 the middle, 2 the right one.</param>
    /// <param name="x">Where.</param>
    /// <param name="y"><inheritdoc cref="Press" path="/param[@name='x']"/></param>
    /// <param name="steers">Whether the hero can be steered now.</param>
    /// <returns>Whether it holds something now; <see cref="Look"/> is due in <see cref="Hold"/> ms if that is the hero.</returns>
    public bool Press(int button, double x, double y, bool steers)
    {
        if (button == 0)
            _steered = false;
        if (Grip != MapGrip.None || button > 2 || button == 0 && !steers)
            return false;
        (Grip, _x, _y, _last) = (button == 0 ? MapGrip.Held : MapGrip.Panning, x, y, null);
        return true;
    }

    /// <summary>The pointer moves.</summary>
    public void Move(double x, double y)
    {
        if (Grip == MapGrip.Panning)
            camera.Pan(_x - x, _y - y);
        (_x, _y) = (x, y);
    }

    /// <summary>The time is up: the held button begins to steer, or the pointer is looked at again. Every <see cref="Again"/> ms from then on, while <see cref="Grip"/> says so.</summary>
    public void Look()
    {
        if (Grip == MapGrip.Held)
            Grip = MapGrip.Steering;
        var look = camera.Look;
        // Past the view's edge the hero keeps the way they have.
        if (Grip != MapGrip.Steering || _x < 0 || _y < 0 || _x > look.Width || _y > look.Height)
            return;
        var to = look.ToLand(_x, _y);
        if (_last is { } last && Math.Sqrt((to.X - last.X) * (to.X - last.X) + (to.Y - last.Y) * (to.Y - last.Y)) < Another)
            return;
        if (steer(to))
            _last = to;
    }

    /// <summary>The button is up, or gone some other way: the window lost the pointer or the focus.</summary>
    public void Let()
    {
        _steered |= Grip == MapGrip.Steering;
        Grip = MapGrip.None;
    }

    /// <summary>Whether a click now only ends the steering; asked once a click.</summary>
    public bool Swallows() => _steered && !(_steered = false);

    /// <summary>The wheel turns, in px: it zooms round the pointer, sideways or with Shift it moves the view that way.</summary>
    public void Wheel(double dx, double dy, bool shift, double x, double y)
    {
        if (shift || Math.Abs(dx) > Math.Abs(dy))
            camera.Pan(dx != 0 ? dx : dy, 0);
        else
            camera.ZoomAt(Math.Exp(-dy * 0.0016), x, y);
    }
}
