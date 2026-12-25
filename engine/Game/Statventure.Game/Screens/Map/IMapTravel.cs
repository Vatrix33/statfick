using Statventure.Core;
using Statventure.Game.Data.World;
using Statventure.Game.Session;

namespace Statventure.Game.Screens.Map;

/// <summary>
/// The hero's world as the map shows it, and all a player can do to it from there (GM4 step B8; Docs/Game/World.md, "How it works", "B8"). The window
/// asks and shows, and changes nothing itself. <see cref="WorldClock"/> fits behind it as it is: <see cref="World"/> is its <c>Now</c>,
/// <see cref="Travelling"/> says whether it has a <c>Travel</c>, <see cref="Trip"/>, <see cref="Shown"/> and <see cref="ShownMinute"/> are its own.
/// </summary>
public interface IMapTravel
{
    /// <summary>The world as it is now, ahead of the save while the hero travels; null: no character is open, or there is no world.</summary>
    WorldState? World { get; }

    /// <summary>The minute the map's clock shows.</summary>
    double ShownMinute { get; }

    /// <summary>Whether the hero is going, not pausing, on the journey <see cref="World"/> holds.</summary>
    bool Travelling { get; }

    /// <summary>The boat's or caravan's trip whose picture is being shown; null: none.</summary>
    WorldTrip? Trip { get; }

    /// <summary>How much of that picture has been shown, from 0 to 1.</summary>
    double Shown { get; }

    /// <summary>Whether a battle keeps the hero (GM5).</summary>
    bool Stands { get; }

    /// <summary>Whether anything done here is carried out; if not, the window offers none of it.</summary>
    bool Works { get; }

    /// <summary>Who travels: what makes them faster (the carriage while they drive it), and their classes, which some settlements ask for.</summary>
    WorldTraveller Traveller { get; }

    /// <summary>The planner of ways, for the caravans' trips.</summary>
    WorldRoutes Routes { get; }

    /// <summary>What the map shows may be different now; it looks again.</summary>
    event Action? Changed;

    /// <summary>Something happened that the line below the map tells (<see cref="MapTexts"/>).</summary>
    event Action<string>? Said;

    /// <summary>The hero sets out for a point of the continent, or goes there instead.</summary>
    /// <param name="to">The point.</param>
    /// <param name="steered">Whether they follow the held mouse, which gives them a new way several times a second (<see cref="WorldClock.SetOut"/>).</param>
    void SetOut(WorldPoint to, bool steered = false);

    /// <summary>The hero takes up the paused journey.</summary>
    void GoOn();

    /// <summary>A journey pauses, a trip is skipped to its end; asked too before the map closes (<see cref="WorldClock.Stop"/>).</summary>
    void Stop();

    /// <summary>The journey is given up.</summary>
    void Clear();

    /// <summary>Time runs at another speed (<see cref="WorldState.TimeSpeeds"/>).</summary>
    void ChangeSpeed(double speed);

    /// <summary>The hero takes the carriage, or leaves it.</summary>
    void SwitchCarriage();

    /// <summary>The hero takes a boat or a caravan.</summary>
    void Board(WorldTrip trip);
}

/// <summary>The saved world, standing still: what the map shows until its clock runs (GM4 steps D1 and D2). Nothing done to it is carried out, and each try is logged.</summary>
sealed class StandingTravel(GameSession session) : IMapTravel
{
    WorldRoutes? _routes;

    public WorldState? World => session.Continent is null ? null : session.Current?.World;
    public double ShownMinute => World?.Minute ?? 0;
    public bool Travelling => false;
    public WorldTrip? Trip => null;
    public double Shown => 0;
    public bool Stands => false;
    public bool Works => false;
    public WorldTraveller Traveller => new(new TravelBonus(Carriage: World?.Carriage is { On: true }));
    public WorldRoutes Routes => _routes ??= new WorldRoutes(session.Continent ?? throw new InvalidOperationException("there is no world"));

    // The window looks again at every save by itself.
    public event Action? Changed { add { } remove { } }
    public event Action<string>? Said { add { } remove { } }

    public void SetOut(WorldPoint to, bool steered = false) => Not($"set out for {to}");
    public void GoOn() => Not("go on");
    public void Stop() { }
    public void Clear() => Not("clear the marker");
    public void ChangeSpeed(double speed) => Not("change the speed");
    public void SwitchCarriage() => Not("switch the carriage");
    public void Board(WorldTrip trip) => Not($"board for {trip.Place.Name}");

    static void Not(string what) => Log.Info("Map", $"{what}: the map's clock doesn't run yet, nothing done");
}
