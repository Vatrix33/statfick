namespace Statventure.Game.Data.World;

/// <summary>What the weather leaves of a traveller's speed (GM4-P11): 1 is all of it, 0.5 half; above 0.</summary>
/// <param name="place">The place, in the continent's units.</param>
/// <param name="minute">The hero's minute there.</param>
/// <param name="onRoad">Whether it is on a road.</param>
public delegate double WorldSlowdown(WorldPoint place, double minute, bool onRoad);

/// <summary>
/// The hero on their way (GM4 step C1; the old <c>step</c>): the world at every minute of a journey. Everything follows from how long they have been
/// going, never from the step before, so steps of any size lead to the same places and minutes to the last bit. They end exactly
/// at the way's end and not a minute later. What they come through is noted at the end of every 5-unit piece of the way and wherever a step
/// ends: only a corner of a region shorter than a piece can be noted in small steps and missed in a long one.
/// </summary>
public sealed class WorldTravel
{
    readonly Continent _continent;
    readonly IReadOnlySet<string>? _classes;
    readonly WorldSlowdown? _slowdown;
    readonly double _from, _km;

    // The piece the hero is on (null once they have arrived), what the weather leaves of their speed on it, and the minutes it cost on those before.
    WorldRoutePiece? _piece;
    double _left = 1, _lost;

    /// <param name="continent">The continent.</param>
    /// <param name="world">The world the hero sets out in.</param>
    /// <param name="way">Their way, from where they stand; its end becomes the destination.</param>
    /// <param name="classes">The ids of the hero's classes; null: none.</param>
    /// <param name="slowdown">The weather's slowdown; null: none.</param>
    /// <exception cref="ArgumentException">The way begins elsewhere.</exception>
    public WorldTravel(Continent continent, WorldState world, WorldRoute way, IReadOnlySet<string>? classes = null, WorldSlowdown? slowdown = null)
    {
        if (!(WorldRoutes.Distance(way.Start, world.Standing()) <= WorldRoutes.Same))
            throw new ArgumentException($"the way begins at {way.Start}, the hero stands at {world.Standing()}", nameof(way));
        (_continent, Way, _classes, _slowdown, _from, _km) = (continent, way, classes, slowdown, world.Minute, world.Km);
        World = way.Points.Count == 0 ? world : world with { Destination = way.Points[^1], Route = way.Points };
        Begin(way.PieceAt(0));
        if (Arrived)
            Stand(way.At(0) with { Next = way.Points.Count });
    }

    /// <summary>The way they go.</summary>
    public WorldRoute Way { get; }

    /// <summary>The world as it is now, the journey in it; without one once they have arrived.</summary>
    public WorldState World { get; private set; }

    /// <summary>How long they have been going, in the game's minutes.</summary>
    public double Minutes { get; private set; }

    /// <summary>The same as the way counts it, without what bad weather cost (<see cref="WorldRoute.At"/>, <see cref="WorldRoutes.Replan"/>).</summary>
    public double Walked { get; private set; }

    /// <summary>Whether they are at its end.</summary>
    public bool Arrived => _piece == null;

    /// <summary>Goes on until they have been going for so many minutes, or have arrived: the ids of the regions they came into on the way, one after the other.</summary>
    public IReadOnlyList<string> GoTo(double minutes)
    {
        if (Arrived || !(minutes > Minutes))
            return [];
        List<string> entered = [];
        while (_piece is { } piece)
        {
            var ends = _left == 1 ? piece.Until + _lost : piece.From + _lost + (piece.Until - piece.From) / _left;
            if (minutes < ends)
            {
                (Minutes, Walked) = (minutes, _left == 1 ? minutes - _lost : Math.Min(piece.Until, piece.From + (minutes - _lost - piece.From) * _left));
                Stand(Way.At(Walked), entered);
                break;
            }
            (Minutes, Walked) = (ends, piece.Until);
            if (_left != 1)
                _lost = ends - piece.Until;
            Begin(piece.Until < Way.Minutes ? Way.PieceAt(piece.Until) : null);
            Stand(Way.At(piece.Until), entered);
        }
        return entered;
    }

    /// <summary>Changes how fast time runs from here on.</summary>
    internal void Run(double speed) => World = World with { TimeSpeed = speed };

    void Begin(WorldRoutePiece? next)
    {
        _piece = next;
        if (next is not { } piece || _slowdown == null)
            return;
        _left = _slowdown(piece.Middle, _from + piece.From + _lost, piece.OnRoad);
        if (!(_left > 0))
            throw new InvalidOperationException($"the weather can't leave {_left} of the speed");
    }

    // Puts the hero where they are on the way. The points to go are listed anew only when one is passed.
    void Stand(WorldRouteSpot spot, List<string>? entered = null)
    {
        var there = World.At(_continent, spot.Point, _classes);
        if (there.Region != World.Region)
            entered?.Add(there.Region);
        var left = Arrived ? 0 : Way.Points.Count - spot.Next;
        World = there with
        {
            Minute = Math.Min(WorldState.LastMinute, _from + Minutes), Km = _km + spot.Km,
            Destination = Arrived ? null : there.Destination, Route = left == there.Route.Count ? there.Route : [.. Way.Points.Skip(Way.Points.Count - left)],
        };
    }
}
