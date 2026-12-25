using Statventure.Game.Data.World;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Map;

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
/// <param name="Look">Where the view is: the names and marks over the land lie by it (<see cref="MapOverlay"/>).</param>
public readonly record struct MapSight(WorldState World, double Minute, WorldTrip? Trip, double Shown, MapLook Look);

/// <summary>No land yet: the surface shows its one colour (<c>map.css</c>).</summary>
sealed class FlatMapView : IMapView
{
    public void Open(UiElement surface) { }
    public void Show(MapSight sight) { }
    public void Point(WorldCaravanTrip? trip) { }
    public void Close() { }
}
