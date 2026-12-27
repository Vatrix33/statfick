using Statventure.Audio;

namespace Statventure.Game.Data.World;

/// <summary>
/// The ways over the continent (GM4 step B2; the old planner and caravans of <c>world-engine.js</c>): always the fastest there is
/// for the traveller (GM4-53), on foot and by carriage, over any distance, from the records alone. Off the roads they
/// cross only regions the traveller has entered and those the way begins and ends in (W30). Made once from the continent, which
/// takes a moment (off the game's thread); it may be asked from several threads, one after the other.
/// </summary>
public sealed class WorldRoutes
{
    /// <summary>How many of the nearest points of a region's roads a way can go to or come from straight.</summary>
    const int NearestRoads = 24;

    /// <summary>How many different travellers' road times are kept.</summary>
    const int TravellersKept = 8;

    readonly Continent _continent;
    readonly WorldRoutesNet _net;
    readonly WorldRoutesSearch _search;
    readonly string[] _classes;
    readonly Dictionary<(TravelBonus, string), WorldRoutesGoing> _goings = [];
    readonly Dictionary<(string, string), WorldCaravanTrip?> _trips = [];
    readonly Lock _lock = new();

    public WorldRoutes(Continent continent)
    {
        _continent = continent;
        _net = new(continent, new WorldRoutesRoads(continent));
        _search = new(_net);
        _classes = [.. continent.Regions.SelectMany(r => r.Record.Places).Select(p => p.Access?.Class).OfType<string>().Distinct().Order(StringComparer.Ordinal)];
    }

    /// <summary>The points and steps the ways are looked for over.</summary>
    internal WorldRoutesNet Net => _net;

    /// <summary>
    /// The way over points that are given (one from a save), whatever regions it crosses; null where it goes over ground the traveller can't pass.
    /// </summary>
    public WorldRoute? Along(WorldPoint start, IReadOnlyList<WorldPoint> points, WorldTraveller traveller = default) => WorldRoute.Along(_continent, start, points, traveller);

    /// <summary>The fastest way between two points of the continent; null when there is none.</summary>
    public WorldRoute? Plan(WorldPoint start, WorldPoint end, WorldTraveller traveller = default)
    {
        lock (_lock)
            return Along(start, WayOf(start, end, traveller, null), traveller);
    }

    /// <summary>
    /// The way on to a way's end from where the traveller is on it after so many minutes: the rest of it, unless another is faster by more than
    /// the planner can err by (now that they have the carriage, or know another region). It begins where they stand, so nothing
    /// jumps; null when there is none.
    /// </summary>
    public WorldRoute? Replan(WorldRoute way, double minutes, WorldTraveller traveller = default)
    {
        if (way.Points.Count == 0)
            return way;
        var here = way.At(minutes);
        List<WorldPoint> rest = here.Next < way.Points.Count ? [.. way.Points.Skip(here.Next)] : [way.Points[^1]];
        lock (_lock)
            return Along(here.Point, WayOf(here.Point, way.Points[^1], traveller, new(rest, [.. rest.Select(_ => true)])), traveller);
    }

    /// <summary>The caravan's trip between two castle cities by their ids; null for a city to itself, a settlement that isn't one, an id there isn't, and where no road leads.</summary>
    public WorldCaravanTrip? Caravan(string? from, string? to)
    {
        if (from == null || to == null || from == to)
            return null;
        lock (_lock)
        {
            if (!_trips.TryGetValue((from, to), out var trip))
                _trips.Add((from, to), trip = TripOf(from, to));
            return trip;
        }
    }

    /// <summary>
    /// What the caravan offers at a castle city: a trip to every other one whose caravan is open and that lets the traveller in, the nearest
    /// first (the old <c>caravanTrips</c>); nothing where its own caravan isn't open.
    /// </summary>
    /// <param name="open">The castle cities whose caravan the hero has opened by coming there.</param>
    /// <param name="from">The one they are in.</param>
    /// <param name="classes">The ids of their classes.</param>
    public IReadOnlyList<WorldCaravanTrip> Caravans(IReadOnlyCollection<string> open, string? from, IReadOnlySet<string>? classes = null) =>
        from == null || !open.Contains(from) ? []
            : [.. open.Where(to => CastleCity(to) is { } city && ContinentRegion.LetsIn(city.Place, classes)).Select(to => Caravan(from, to)).OfType<WorldCaravanTrip>().OrderBy(t => t.Km)];

    (ContinentRegion Region, WorldPlace Place)? CastleCity(string id)
    {
        foreach (var region in _continent.Regions)
            foreach (var place in region.Record.Places)
                if (place.Id == id && place.Kind == WorldNames.CastleCity)
                    return (region, place);
        return null;
    }

    WorldCaravanTrip? TripOf(string from, string to)
    {
        if (CastleCity(from) is not var (region, place) || CastleCity(to) is not var (there, city))
            return null;
        WorldPoint start = region.ToContinent(place.At), end = there.ToContinent(city.At);
        // Whoever pays: the caravan's own way, over every region.
        if (AlongRoads(start, region, end, there, GoingOf(default), null) is not { } lines || WorldRoute.Along(_continent, start, lines.Points, default) is not { } way)
            return null;
        // Halves up, as the old game rounded.
        static double Whole(double value) => Math.Round(value, MidpointRounding.AwayFromZero);
        return new(from, to, there, city, way, way.Km, Whole(way.Km / _continent.Record.CaravanSpeed * 60), Whole(way.Km * _continent.Record.CaravanFare));
    }

    WorldRoute? Along(WorldPoint start, WorldRoutesLines? way, WorldTraveller traveller) => way == null ? null : WorldRoute.Along(_continent, start, way.Points, traveller);

    // The fastest way, the rest of a present one if none is faster.
    WorldRoutesLines? WayOf(WorldPoint start, WorldPoint end, WorldTraveller traveller, WorldRoutesLines? present)
    {
        if (Distance(start, end) < Same)
            return new([end], [false]);
        var from = _continent.RegionAt(start);
        var to = _continent.GroundAt(end, traveller.Bonus, traveller.Classes);
        if (!WorldRoute.Passes(to, traveller.Bonus))
            return null;
        var going = GoingOf(traveller);
        var regions = traveller.Entered is { } entered ? _continent.Regions.Select(r => r == from || r == to.Region || entered.Contains(r.Id)).ToArray() : null;

        var best = present;
        var minutes = present == null ? double.PositiveInfinity : going.Minutes(start, present, regions) * Worth;
        void Take(WorldRoutesLines way)
        {
            // Not for the last digits of a sum.
            if (going.Minutes(start, way, regions) is var taken && taken < minutes - 1e-7)
                (best, minutes) = (way, taken);
        }

        // Straight; and that is all there can be where the ground round the two doesn't hang together, which needs no search.
        Take(new([end], [false]));
        List<(int Point, double Minutes)> starts = Joins(start, p => going.Minutes(start, p, regions)), ends = Joins(end, p => going.Minutes(p, end, regions));
        IEnumerable<int> Areas(List<(int Point, double Minutes)> joins) => joins.Select(j => _net.AreaOf(j.Point, traveller.Bonus.Carriage));
        if (starts.Count > 0 && ends.Count > 0 && !Areas(starts).Intersect(Areas(ends)).Any())
            return minutes < double.PositiveInfinity ? best : null;

        // The old planner's ways, in exact minutes and without the bounds that hid some from it: none of them is to be faster.
        if (double.IsInfinity(minutes) && Distance(start, end) <= WorldRoutesShortest.Farthest && WorldRoutesShortest.Find(_continent, start, end, going, regions) is { } shortest)
            Take(WorldRoutesLines.Across(shortest));
        if (AlongRoads(start, from, end, to.Region, going, regions) is { } road)
            Take(road);

        // Over land and roads as they come.
        if (_search.Find(end, starts, ends, going, regions, overLand: true) is { } found)
            Take(LinesOf(start, found, end).Pulled(start, going, regions));
        return minutes < double.PositiveInfinity ? best : null;
    }

    /// <summary>What share of the present way's minutes another may take to be taken instead: a hundredth less, about what two ways' reckoning differs by.</summary>
    const double Worth = 0.99;

    /// <summary>Nearer than this two points are one, in the continent's units.</summary>
    internal const double Same = 1e-7;

    internal static double Distance(WorldPoint a, WorldPoint b) => JsMath.Hypot(b.X - a.X, b.Y - a.Y);

    WorldRoutesGoing GoingOf(WorldTraveller traveller)
    {
        // Two travellers whom the same settlements let in are the same.
        var key = (traveller.Bonus, traveller.Classes is { } classes ? string.Join(',', _classes.Where(classes.Contains)) : "");
        if (!_goings.TryGetValue(key, out var going))
        {
            if (_goings.Count == TravellersKept)
                _goings.Clear();
            _goings.Add(key, going = new(_continent, _net, traveller.Bonus, traveller.Classes));
        }
        return going;
    }

    /// <summary>
    /// The fastest way along the roads alone: straight onto them and straight off them at one of the points near its ends, or, where none can
    /// be gone to straight, the shortest way across country to the nearest.
    /// </summary>
    WorldRoutesLines? AlongRoads(WorldPoint start, ContinentRegion from, WorldPoint end, ContinentRegion to, WorldRoutesGoing going, bool[]? regions)
    {
        var (starts, onto) = Ways(start, from, back: false);
        var (ends, off) = Ways(end, to, back: true);
        if (starts.Count == 0 || ends.Count == 0 || _search.Find(end, starts, ends, going, regions, overLand: false) is not { } way)
            return null;
        var lines = LinesOf(start, way, end);
        // The last point across country is the road's own.
        if (onto != null)
            lines = new([.. onto, .. lines.Points.Skip(1)], [.. onto.Select(_ => false), .. lines.Road.Skip(1)]);
        if (off != null)
            lines = new([.. lines.Points.SkipLast(1), .. off], [.. lines.Road.SkipLast(1), .. off.Select(_ => false)]);
        return lines;

        // The roads' points one can go to from the way's end, or from there to it, with the minutes; and the points across country, where there is no other way.
        (List<(int, double)>, List<WorldPoint>?) Ways(WorldPoint point, ContinentRegion region, bool back)
        {
            List<(int, double)> ways = [];
            var near = RoadsNear(point, region).ToList();
            foreach (var road in near)
                if ((back ? going.Minutes(_net.Points[road], point, regions) : going.Minutes(point, _net.Points[road], regions)) is var minutes and < double.PositiveInfinity)
                    ways.Add((road, minutes));
            if (ways.Count > 0 || near.Count == 0)
                return (ways, null);
            WorldPoint nearest = _net.Points[near[0]], first = back ? nearest : point;
            if (WorldRoutesShortest.Find(_continent, first, back ? point : nearest, going, regions) is not { } across)
                return ([], null);
            return ([(near[0], going.Minutes(first, WorldRoutesLines.Across(across), regions))], across);
        }
    }

    // The nearest points of the region's roads, and both ends of every road's line one stands on, however far they are.
    IEnumerable<int> RoadsNear(WorldPoint point, ContinentRegion region) =>
        _net.RoadsOf(region).ToArray().Select(road => (Away: Distance(point, _net.Points[road]), road)).Order().Take(NearestRoads).Select(r => r.road).Union(_net.LinesAt(point, region.Record.RoadReach * _continent.Record.Scale));

    // The cells beside a point that can be gone to from it, or from them to it, with the minutes; where none can, on a narrow shore, those a
    // little farther off. (The roads near it are joined to them.)
    List<(int Point, double Minutes)> Joins(WorldPoint point, Func<WorldPoint, double> minutes)
    {
        List<(int, double)> joins = [];
        for (var far = 1; far <= 3 && joins.Count == 0; far++)
            foreach (var cell in _net.CellsRound(point, far))
                if (minutes(_net.Points[cell]) is var taken and < double.PositiveInfinity)
                    joins.Add((cell, taken));
        return joins;
    }

    // The search's points as lines, and one to the end.
    WorldRoutesLines LinesOf(WorldPoint start, List<int> way, WorldPoint end) =>
        new WorldRoutesLines([.. way.Select(at => _net.Points[at]), end], [.. way.Select((at, i) => i > 0 && way[i - 1] >= _net.Cells && at >= _net.Cells), false]).Cleaned(start);
}
