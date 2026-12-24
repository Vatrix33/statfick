using Statventure.Game.Data.World;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Map;

/// <summary>The view of the map: where it is and how near (GM4 step B8; the camera itself is step C2's). The window's buttons and keys move it, its scale bar reads it.</summary>
public interface IMapCamera
{
    /// <summary>The px a unit of the continent takes.</summary>
    double Scale { get; }

    /// <summary>Whether the view stays on the hero.</summary>
    bool Following { get; }

    bool CanZoomIn { get; }
    bool CanZoomOut { get; }

    /// <summary>Whether it can be moved at all; if not, the window offers none of it.</summary>
    bool Moves { get; }

    /// <summary>The view is another one now.</summary>
    event Action? Changed;

    void ZoomIn();
    void ZoomOut();

    /// <summary>The whole continent (the old <c>map-fit</c>).</summary>
    void WholeMap();

    /// <summary>To the hero, and with them from now on.</summary>
    void Follow();

    /// <summary>Moves the view over the land by so many px.</summary>
    void Pan(double x, double y);
}

/// <summary>The view the map first opens with, three times as near as a whole region (<c>map.js</c> 94), which doesn't move (until GM4 step C2).</summary>
sealed class StillCamera : IMapCamera
{
    public double Scale => 1.065;
    public bool Following => true;
    public bool CanZoomIn => false;
    public bool CanZoomOut => false;
    public bool Moves => false;
    public event Action? Changed { add { } remove { } }
    public void ZoomIn() { }
    public void ZoomOut() { }
    public void WholeMap() { }
    public void Follow() { }
    public void Pan(double x, double y) { }
}

/// <summary>
/// What draws the land under the window's lettering: the seam to the 3D map (GM4 steps C3 to C7 and D5). The window gives it the <c>surface</c> to draw in
/// while it is open, and what is to be seen whenever that changes.
/// </summary>
public interface IMapView
{
    /// <summary>The window opened: draw into <paramref name="surface"/>.</summary>
    void Open(UiElement surface);

    /// <summary>What is to be seen now.</summary>
    void Show(MapSight sight);

    /// <summary>The road of the caravan's trip the player points at in its list; null: none.</summary>
    void Point(WorldCaravanTrip? trip);

    /// <summary>The window closed: nothing is drawn any more.</summary>
    void Close();
}

/// <summary>What the 3D map draws.</summary>
/// <param name="World">The world: where the hero is and goes, the regions entered, the carriage.</param>
/// <param name="Minute">The minute shown, for the light, the season and the weather.</param>
/// <param name="Trip">The trip under way; null: none.</param>
/// <param name="Shown">How much of its picture has been shown, from 0 to 1.</param>
public readonly record struct MapSight(WorldState World, double Minute, WorldTrip? Trip, double Shown);

/// <summary>No land yet: the surface shows its one colour (<c>map.css</c>).</summary>
sealed class FlatMapView : IMapView
{
    public void Open(UiElement surface) { }
    public void Show(MapSight sight) { }
    public void Point(WorldCaravanTrip? trip) { }
    public void Close() { }
}
