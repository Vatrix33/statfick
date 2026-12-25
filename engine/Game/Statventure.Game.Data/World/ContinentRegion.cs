using Statventure.Audio;

namespace Statventure.Game.Data.World;

/// <summary>
/// A region as the continent's rules use it: its record with its place on the continent, its roads with their halves of the
/// crossings into other regions, and its zones made ready. All in the region's own units unless a name says otherwise.
/// </summary>
public sealed class ContinentRegion
{
    readonly double _scale, _reach;
    readonly Lines _rivers, _bridges;
    readonly List<IReadOnlyList<WorldPoint>> _paths;
    Lines _roads;
    readonly ContinentZone _water, _road, _town;
    readonly ContinentZone?[] _closed;
    readonly ContinentZone[] _sites, _zones;
    readonly ContinentZone?[] _nearTown;

    internal ContinentRegion(int index, string id, WorldRegion record, WorldContinent continent)
    {
        (Index, Id, Record, _scale, _reach) = (index, id, record, continent.Scale, continent.Reach);
        (X0, Y0, X1, Y1) = (record.Origin.X, record.Origin.Y, record.Origin.X + record.Width * _scale, record.Origin.Y + record.Height * _scale);
        _paths = [.. record.Roads.Select(r => r.Points())];
        _roads = RoadLines();
        _rivers = new(record.Rivers.Select(r => (r.Points(), (string?)r.Name, 0.0)));
        _bridges = new(record.Roads.Where(r => r.Bridge > 0).Select(r => (r.Points(), (string?)null, r.Bridge)));

        // What the zone says of the carriage; the region's and the water's words come before it (Refusal).
        static string Rough(string zone) => $"Rough ground for a carriage: {WorldNames.Within(zone)}.";
        _water = new() { Kind = ContinentZoneKind.Water, Name = record.WaterName, Speed = WaterSpeed, CarriageRefusal = "The carriage cannot cross water." };
        _road = new() { Kind = ContinentZoneKind.Road, Name = "Road", Speed = record.Speed };
        _town = new() { Kind = ContinentZoneKind.Town, Name = "Town", Speed = record.Speed };
        _closed = [.. record.Places.Select(p => p.Access is not { } access ? null
            : new ContinentZone { Kind = ContinentZoneKind.Closed, Id = access.Zone, Name = access.Name, Levels = access.Levels, Speed = record.Speed, CarriageRefusal = Rough(access.Name) })];
        _sites = [.. record.Sites.Select(s => new ContinentZone { Kind = ContinentZoneKind.Site, Name = s.Name, Speed = record.Speed })];
        ContinentZone Wild(WorldZone zone, string name, WorldLevels? levels) =>
            new() { Kind = ContinentZoneKind.Wild, Id = zone.Id, Name = name, Levels = levels, Speed = zone.Speed, CarriageRefusal = zone.Carriage ? null : Rough(name), Wild = zone };
        _zones = [.. record.Zones.Select(z => Wild(z, z.Name, z.Levels))];
        _nearTown = [.. record.Zones.Select(z => z.NearTown is not { } near ? null : Wild(z, $"{z.Name} - near Town", near.Levels))];
    }

    /// <summary>The old game's speed in water, which nobody walks: the least there is.</summary>
    internal const double WaterSpeed = 0.1;

    /// <summary>Its place among <see cref="Continent.Regions"/>.</summary>
    public int Index { get; }

    /// <summary>Its entry's name (alder-vale).</summary>
    public string Id { get; }

    public WorldRegion Record { get; }

    /// <summary>Its map's edges on the continent, in the continent's units.</summary>
    public double X0 { get; }
    public double Y0 { get; }
    public double X1 { get; }
    public double Y1 { get; }

    /// <summary>
    /// Its roads' points, then its parts of the roads between regions, in the links' order: from the road's end here to where the
    /// neighbour's ground begins (a road between two others that crosses its ground has a part here too).
    /// </summary>
    public IReadOnlyList<IReadOnlyList<WorldPoint>> Roads => _paths;

    /// <summary>Where one walks from a road's end to a point of another road near it, each by its road's and its point's number (<see cref="WorldContinent.RoadGap"/>).</summary>
    internal IReadOnlyList<((int Road, int Point) From, (int Road, int Point) To)> Gaps { get; set; } = [];

    /// <summary>One more part of a road between regions (while the continent is made).</summary>
    internal void AddCrossing(IReadOnlyList<WorldPoint> part)
    {
        _paths.Add(part);
        _roads = RoadLines();
    }

    Lines RoadLines() => new(_paths.Select(points => (points, (string?)null, 0.0)));

    /// <summary>A point of the region on the continent.</summary>
    public WorldPoint ToContinent(WorldPoint local) => Record.ToContinent(local, _scale);

    /// <summary>A point of the continent in the region's own units, wherever it lies.</summary>
    public WorldPoint ToLocal(WorldPoint point) => new((point.X - X0) / _scale, (point.Y - Y0) / _scale);

    /// <summary>Whether a point of the continent is on the region's map, its edges too.</summary>
    internal bool Holds(WorldPoint point) => point.X >= X0 && point.X <= X1 && point.Y >= Y0 && point.Y <= Y1;

    /// <summary>How far a point of the continent lies outside the region's map, in the continent's units; 0 on it (the old <c>rectDistance</c>).</summary>
    public double Outside(WorldPoint point) => JsMath.Hypot(Math.Max(Math.Max(X0 - point.X, 0), point.X - X1), Math.Max(Math.Max(Y0 - point.Y, 0), point.Y - Y1));

    /// <summary>How far a point of the continent lies inside the region's map, from its nearest edge, in the continent's units; 0 outside it.</summary>
    double Inside(WorldPoint point) => Math.Max(0, Math.Min(Math.Min(point.X - X0, X1 - point.X), Math.Min(point.Y - Y0, Y1 - point.Y)));

    /// <summary>The distance to the region's map's edge, in the continent's units: above 0 outside it, below 0 inside.</summary>
    internal double FromEdge(WorldPoint point) => Outside(point) - Inside(point);

    /// <summary>
    /// The height of a point of the region, 0 (the lowland) to 1 (the highest ground): <see cref="WorldRegion.Climb"/>'s share of the
    /// climb, evenly from its southern to its northern edge and on past them, as the smooth step the old map's fog had (W32).
    /// </summary>
    public double HeightAt(WorldPoint local)
    {
        if (Record.Climb is not { } climb)
            return 0;
        var t = Math.Clamp(climb.South + (climb.North - climb.South) * (1 - local.Y / Record.Height), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>
    /// The settlement nearest to a point of the region, of those that let the traveller in, the first in the region's order where two
    /// are as near (the old <c>nearestSettlement</c>, which held the point within the region's reach first); null: none does.
    /// </summary>
    public WorldPlace? NearestPlace(WorldPoint local, IReadOnlySet<string>? classes = null)
    {
        var from = new WorldPoint(Math.Clamp(local.X, -_reach, Record.Width + _reach), Math.Clamp(local.Y, -_reach, Record.Height + _reach));
        WorldPlace? nearest = null;
        var best = double.PositiveInfinity;
        var places = Record.Places;
        for (var i = 0; i < places.Count; i++)
            if (LetsIn(places[i], classes) && Distance(places[i].At, from) is var distance && distance < best)
                (nearest, best) = (places[i], distance);
        return nearest;
    }

    /// <summary>Whether a settlement lets in a traveller of these classes.</summary>
    public static bool LetsIn(WorldPlace place, IReadOnlySet<string>? classes) => place.Access is not { } access || classes?.Contains(access.Class) == true;

    /// <summary>
    /// The region's own zone at a point, whatever road, settlement or site lies on it: the one its weather and its ground are of.
    /// Ground past the map's edge has the edge's zone (W17).
    /// </summary>
    public ContinentZone WildAt(WorldPoint local)
    {
        var zone = ZoneAt(Held(local), Near(_rivers, local, Record.RiverReach) >= 0, out _);
        return _zones[zone];
    }

    /// <summary>What the region's rules say of a point of it, wherever it lies; <paramref name="land"/> is the continent's land there.</summary>
    internal ContinentGround GroundAt(WorldPoint local, double land, TravelBonus bonus, IReadOnlySet<string>? classes, WorldContinent continent)
    {
        var inside = Record.Maps(local);
        if (!(land > 0) || inside && InLake(local))
            return new(this, local, ContinentTerrain.Water, _water, null, null, null, null, SpeedOf(WaterSpeed, bonus, 0, continent.CarriageOffRoad), Record.CarriageBarred ?? _water.CarriageRefusal);

        var terrain = ContinentTerrain.Land;
        string? river = null;
        if (Near(_roads, local, Record.RoadReach) >= 0)
            terrain = ContinentTerrain.Road;
        else if (Near(_rivers, local, Record.RiverReach) is >= 0 and var line)
            (terrain, river) = (ContinentTerrain.River, _rivers.All[line].Name);

        WorldPlace? place = null;
        WorldSite? site = null;
        WorldShape? shape = null;
        ContinentZone zone;
        if (IndexOfPlace(local) is >= 0 and var p)
        {
            place = Record.Places[p];
            zone = LetsIn(place, classes) ? _town : _closed[p]!;
        }
        else if (IndexOfSite(local) is >= 0 and var s)
        {
            site = Record.Sites[s];
            zone = _sites[s];
        }
        else if (terrain == ContinentTerrain.Road)
            zone = _road;
        else
        {
            var held = Held(local);
            var i = ZoneAt(held, terrain == ContinentTerrain.River, out shape);
            zone = _nearTown[i] is { } near && NearTown(held) ? near : _zones[i];
        }

        var refusal = Record.CarriageBarred ?? terrain switch
        {
            ContinentTerrain.Road => null,
            ContinentTerrain.River => "The carriage cannot ford a river.",
            _ => zone.CarriageRefusal,
        };
        return new(this, local, terrain, zone, place, site, shape, river, SpeedOn(terrain, zone.Speed, bonus, continent), refusal);
    }

    /// <summary>How fast one goes on a ground that can be walked, in km/h: on roads and rivers the continent's speed, elsewhere the zone's.</summary>
    internal static double SpeedOn(ContinentTerrain terrain, double zone, TravelBonus bonus, WorldContinent continent) => terrain switch
    {
        ContinentTerrain.Road => SpeedOf(continent.RoadSpeed, bonus, 0, continent.CarriageRoad),
        ContinentTerrain.River => SpeedOf(continent.RiverSpeed, bonus, bonus.River, continent.CarriageOffRoad),
        _ => SpeedOf(zone, bonus, 0, continent.CarriageOffRoad),
    };

    // The old speedAt: the bonuses first, one after the other, then the carriage's factor; never slower than the least.
    static double SpeedOf(double ground, TravelBonus bonus, double river, double carriage) =>
        Math.Max(WaterSpeed, (ground + Math.Max(0, bonus.All) + Math.Max(0, river)) * (bonus.Carriage ? carriage : 1));

    // The nearest point of the region's map.
    WorldPoint Held(WorldPoint local) => new(Math.Clamp(local.X, 0, Record.Width), Math.Clamp(local.Y, 0, Record.Height));

    // The first zone with a shape at a point of the map, else the last, which takes the rest.
    int ZoneAt(WorldPoint held, bool onRiver, out WorldShape? shape)
    {
        var zones = Record.Zones;
        for (var i = 0; i < zones.Count - 1; i++)
        {
            var shapes = zones[i].Shapes;
            for (var k = 0; k < shapes.Count; k++)
                if (shapes[k].Holds(held, onRiver))
                {
                    shape = shapes[k];
                    return i;
                }
        }
        shape = null;
        return zones.Count - 1;
    }

    bool NearTown(WorldPoint held)
    {
        var places = Record.Places;
        for (var i = 0; i < places.Count; i++)
            if (Distance(places[i].At, held) <= Record.NearTown)
                return true;
        return false;
    }

    int IndexOfPlace(WorldPoint local)
    {
        var places = Record.Places;
        for (var i = 0; i < places.Count; i++)
            if (Distance(places[i].At, local) <= places[i].Radius)
                return i;
        return -1;
    }

    int IndexOfSite(WorldPoint local)
    {
        var sites = Record.Sites;
        for (var i = 0; i < sites.Count; i++)
            if (Distance(sites[i].At, local) <= sites[i].Radius)
                return i;
        return -1;
    }

    // In a lake's water, on no island and no bridge (the old ownLand; asked only on the region's own map).
    bool InLake(WorldPoint local)
    {
        var lakes = Record.Lakes;
        for (var i = 0; i < lakes.Count; i++)
            if (WorldOval.Holds(local, lakes[i].At, lakes[i].Rx, lakes[i].Ry) && !OnIsland(lakes[i].Islands, local))
                return !OnBridge(local);
        return false;
    }

    static bool OnIsland(IReadOnlyList<WorldOval> islands, WorldPoint local)
    {
        for (var i = 0; i < islands.Count; i++)
            if (islands[i].Holds(local))
                return true;
        return false;
    }

    bool OnBridge(WorldPoint local)
    {
        foreach (ref readonly var line in _bridges.All.AsSpan())
        {
            var t = line.ShareOf(local);
            if (JsMath.Hypot(local.X - (line.X + line.Dx * t), local.Y - (line.Y + line.Dy * t)) <= line.Reach)
                return true;
        }
        return false;
    }

    static double Distance(WorldPoint a, WorldPoint b) => JsMath.Hypot(b.X - a.X, b.Y - a.Y);

    // The first line within reach of a point, or -1 (the old nearSegments).
    static int Near(Lines all, WorldPoint at, double reach)
    {
        var limit = reach * reach;
        var lines = all.All;
        foreach (ref readonly var path in all.Paths.AsSpan())
        {
            if (!path.Box.Near(at, reach))
                continue;
            for (var i = path.First; i < path.End; i++)
            {
                ref readonly var line = ref lines[i];
                if (!line.Box.Near(at, reach))
                    continue;
                var t = line.ShareOf(at);
                double dx = at.X - (line.X + line.Dx * t), dy = at.Y - (line.Y + line.Dy * t);
                if (dx * dx + dy * dy <= limit)
                    return i;
            }
        }
        return -1;
    }

    /// <summary>The lines of roads or rivers, path after path, and each path's box, which most points are far from.</summary>
    sealed class Lines
    {
        public readonly Line[] All;
        public readonly (Box Box, int First, int End)[] Paths;

        public Lines(IEnumerable<(IReadOnlyList<WorldPoint> Points, string? Name, double Reach)> paths)
        {
            List<Line> all = [];
            List<(Box, int, int)> boxes = [];
            foreach (var (points, name, reach) in paths)
            {
                var first = all.Count;
                for (var i = 1; i < points.Count; i++)
                    all.Add(new(points[i - 1], points[i], name, reach));
                boxes.Add((new(points.Min(p => p.X), points.Min(p => p.Y), points.Max(p => p.X), points.Max(p => p.Y)), first, all.Count));
            }
            (All, Paths) = ([.. all], [.. boxes]);
        }
    }

    readonly record struct Box(double Left, double Top, double Right, double Bottom)
    {
        /// <summary>Whether a point is no farther from the box than <paramref name="reach"/> on either axis.</summary>
        public bool Near(WorldPoint at, double reach) => !(at.X < Left - reach || at.X > Right + reach || at.Y < Top - reach || at.Y > Bottom + reach);
    }

    /// <summary>A straight part of a road or river, with its box.</summary>
    readonly struct Line(WorldPoint from, WorldPoint to, string? name, double reach)
    {
        public readonly double X = from.X, Y = from.Y, Dx = to.X - from.X, Dy = to.Y - from.Y;
        public readonly Box Box = new(Math.Min(from.X, to.X), Math.Min(from.Y, to.Y), Math.Max(from.X, to.X), Math.Max(from.Y, to.Y));
        readonly double _length = (to.X - from.X) * (to.X - from.X) + (to.Y - from.Y) * (to.Y - from.Y);
        public readonly string? Name = name;
        public readonly double Reach = reach;

        /// <summary>How far along the line, 0 to 1, the point of it nearest to <paramref name="at"/> is.</summary>
        public double ShareOf(WorldPoint at) => _length > 0 ? Math.Clamp(((at.X - X) * Dx + (at.Y - Y) * Dy) / _length, 0, 1) : 0;
    }
}
