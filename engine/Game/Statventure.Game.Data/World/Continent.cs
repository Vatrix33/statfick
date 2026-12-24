using Statventure.Audio;

namespace Statventure.Game.Data.World;

/// <summary>
/// The continent's rules (GM4 step B1; the old <c>continent-engine.js</c> and the ground of <c>world-engine.js</c>): which
/// region a point belongs to, whether it is land, its zone, speed, levels and whether the carriage may go there, all from the
/// world's records and nothing else, so a region a mod adds follows them like the game's. Made once from the tables; asking
/// takes no memory and may be done from several threads. Points of the continent are in its units, x east and y south.
/// </summary>
public sealed class Continent
{
    readonly WorldContinent _continent;
    readonly ContinentRegion[] _regions;
    readonly Dictionary<string, ContinentRegion> _byId;
    readonly ContinentLand _land;

    public Continent(WorldTables world)
    {
        _continent = world.Continent ?? throw new InvalidDataException("the world has no continent (world/continent)");
        _regions = [.. world.Regions.Select((r, i) => new ContinentRegion(i, r.Key, r.Value, _continent))];
        _byId = _regions.ToDictionary(r => r.Id);
        foreach (var link in world.Links.Values)
            Cross(link);
        _land = new(new[] { _continent.Land }.Concat(_regions.Select(r => r.Record.Land).OfType<string>()).Distinct().Select(name => world.Land[name]));
        KeepGround(world);
    }

    /// <summary>The regions in their order.</summary>
    public IReadOnlyList<ContinentRegion> Regions => _regions;

    /// <summary>The region with an id; a <see cref="KeyNotFoundException"/> for one there isn't.</summary>
    public ContinentRegion Region(string id) => _byId[id];

    /// <summary>The region with an id (one a save names); null for one there isn't.</summary>
    public ContinentRegion? Find(string? id) => id != null && _byId.TryGetValue(id, out var region) ? region : null;

    /// <summary>The settlement with an id, of whatever region; null for one there isn't.</summary>
    public WorldPlace? Place(string? id)
    {
        foreach (var region in _regions)
            foreach (var place in region.Record.Places)
                if (place.Id == id)
                    return place;
        return null;
    }

    /// <summary>The numbers that hold for the whole continent.</summary>
    public WorldContinent Record => _continent;

    /// <summary>The region a point belongs to, on land or water: the one whose map is nearest, the first in the regions' order where two are as near.</summary>
    public ContinentRegion RegionAt(WorldPoint point)
    {
        // Nearly always on a map, which needs no distances.
        foreach (var region in _regions)
            if (region.Holds(point))
                return region;
        var best = _regions[0];
        var distance = double.PositiveInfinity;
        foreach (var region in _regions)
            if (region.Outside(point) is var own && own < distance)
                (best, distance) = (region, own);
        return best;
    }

    /// <summary>The boxes there can be land in, a picture's each, in the continent's units.</summary>
    internal IEnumerable<(double X0, double Y0, double X1, double Y1)> Lands => _land.Boxes;

    /// <summary>The continent's land at a point, before the regions' lakes: above 0 on land, about the distance to the shore in the continent's units.</summary>
    public double LandAt(WorldPoint point) => _land.At(point.X, point.Y);

    /// <summary>Whether land may lie in a box of the continent; where this says no there is none.</summary>
    internal bool LandMayLieIn(double x0, double y0, double x1, double y1) => _land.MayLieIn(x0, y0, x1, y1);

    /// <summary>The box past which all is water.</summary>
    internal (double X0, double Y0, double X1, double Y1) LandBounds() => _land.Bounds();

    /// <summary>
    /// All the rules say of a point: terrain, zone with its levels, settlement or site, speed, and whether the carriage may go there.
    /// </summary>
    /// <param name="point">The point, in the continent's units.</param>
    /// <param name="bonus">What helps the traveller along; nothing given: on foot.</param>
    /// <param name="classes">The ids of the traveller's classes, for the settlements that let in only one; null: none.</param>
    public ContinentGround GroundAt(WorldPoint point, TravelBonus bonus = default, IReadOnlySet<string>? classes = null)
    {
        var region = RegionAt(point);
        return GroundAt(region, region.ToLocal(point), bonus, classes);
    }

    /// <summary>The same by a region's rules at a point in its own units, wherever it lies: past the region's own ground too, as far as its rules are asked for there (a way's steps, the old game's saves).</summary>
    public ContinentGround GroundAt(ContinentRegion region, WorldPoint local, TravelBonus bonus = default, IReadOnlySet<string>? classes = null) =>
        region.GroundAt(local, LandAt(region.ToContinent(local)), bonus, classes, _continent);

    /// <summary>
    /// The nearest point that can be stood on (the old <c>nearestPassable</c>): the point itself, else the first on rings of 10 to
    /// 1,200 units, about 10 apart on each; null when there is none.
    /// </summary>
    public WorldPoint? NearestGround(WorldPoint point)
    {
        if (GroundAt(point).Passable)
            return point;
        for (var radius = 10; radius <= 1200; radius += 10)
        {
            var steps = Math.Ceiling(2 * Math.PI * radius / 10);
            for (var k = 0; k < steps; k++)
            {
                var angle = k / steps * 2 * Math.PI;
                var near = new WorldPoint(point.X + Math.Cos(angle) * radius, point.Y + Math.Sin(angle) * radius);
                if (GroundAt(near).Passable)
                    return near;
            }
        }
        return null;
    }

    /// <summary>
    /// Where a beaten hero of a region is brought: its settlement nearest to the point; where none there lets the hero in, the one of
    /// its retreat (<see cref="WorldRegion.Retreat"/>) nearest to that region's start, and so on from retreat to retreat; null
    /// when none of them does.
    /// </summary>
    public (ContinentRegion Region, WorldPlace Place)? RetreatFrom(ContinentRegion region, WorldPoint local, IReadOnlySet<string>? classes = null)
    {
        var at = local;
        for (var steps = 0; steps <= _regions.Length; steps++)
        {
            if (region.NearestPlace(at, classes) is { } place)
                return (region, place);
            if (region.Record.Retreat is not { } next || !_byId.TryGetValue(next, out var there))
                return null;
            (region, at) = (there, there.Record.Start);
        }
        return null;
    }

    /// <summary>
    /// How far a point that belongs to <paramref name="home"/> is from the ground that belongs to <paramref name="other"/>, in km:
    /// 0 on the border between the two and on the other's own ground, evenly more away from it, without a jump (the weather's
    /// blend over a border, GM4 step A3). It is at most the true distance, for the border bends where the maps' corners are.
    /// </summary>
    public double DistanceTo(ContinentRegion other, ContinentRegion home, WorldPoint point) =>
        Math.Max(0, (other.FromEdge(point) - home.FromEdge(point)) / 2) / _continent.UnitsPerKm;

    /// <summary>How many km a point lies inside the ground of the region it belongs to: the distance to the nearest other region's (infinite when there is only one).</summary>
    public double DepthAt(WorldPoint point)
    {
        var home = RegionAt(point);
        var least = double.PositiveInfinity;
        foreach (var other in _regions)
            if (other != home)
                least = Math.Min(least, DistanceTo(other, home, point));
        return least;
    }

    /// <summary>
    /// The straight road between a link's two ends, each region it goes over given the part on its own ground. Where two maps lie
    /// straight across from each other they meet in the middle, and the parts are the old game's halves to the last bit; where
    /// a mod's region lies askew the border is elsewhere on the way, and a third region's ground can lie on it.
    /// </summary>
    void Cross(WorldLink link)
    {
        ContinentRegion from = _byId[link.From.Region], to = _byId[link.To.Region];
        WorldPoint a = from.ToContinent(link.From.At), b = to.ToContinent(link.To.At), middle = new((a.X + b.X) / 2, (a.Y + b.Y) / 2);
        WorldPoint At(double share) => new(a.X + (b.X - a.X) * share, a.Y + (b.Y - a.Y) * share);

        // Where the way goes from one region's ground to another's: looked for a kilometre at a time, then halved down.
        var length = JsMath.Hypot(b.X - a.X, b.Y - a.Y);
        var steps = (int)Math.Clamp(Math.Ceiling(length / _continent.UnitsPerKm), 2, 100_000);
        List<(ContinentRegion Region, double Until)> parts = [];
        var here = from;
        for (var i = 1; i <= steps; i++)
        {
            var next = i == steps ? to : RegionAt(At((double)i / steps));
            if (next == here)
                continue;
            double low = (double)(i - 1) / steps, high = (double)i / steps;
            while (high - low > 1e-12 && (low + high) / 2 is var half && half > low && half < high)
                if (RegionAt(At(half)) == here) low = half; else high = half;
            parts.Add((here, high));
            here = next;
        }
        parts.Add((here, 1));

        if (parts.Count == 2 && Math.Abs(parts[0].Until - 0.5) * length < 1e-6)
        {
            from.AddCrossing([link.From.At, from.ToLocal(middle)]);
            to.AddCrossing([link.To.At, to.ToLocal(middle)]);
            return;
        }
        var begin = 0.0;
        foreach (var (region, until) in parts)
        {
            WorldPoint start = begin == 0 ? link.From.At : region.ToLocal(At(begin)), end = until == 1 ? link.To.At : region.ToLocal(At(until));
            // From the link's end in the region outwards, as the halves go.
            region.AddCrossing(until == 1 ? [end, start] : [start, end]);
            begin = until;
        }
    }

    // Every road and its crossings, the gaps in the roads one walks across, the settlements, the sites, the roads' ends and the
    // charted regions' starts keep their ground, whatever the pictures say (the old makeShape).
    void KeepGround(WorldTables world)
    {
        var keep = _continent.Keep;
        var gap = _continent.RoadGap;
        foreach (var region in _regions)
        {
            var record = region.Record;
            WorldPoint[][] paths = [.. region.Roads.Select(path => path.Select(region.ToContinent).ToArray())];
            foreach (var path in paths)
                for (var k = 1; k < path.Length; k++)
                    _land.Keep(path[k - 1], path[k], keep.Road);
            region.Gaps = GapsOf(paths, gap);
            foreach (var (from, to) in region.Gaps)
                _land.Keep(paths[from.Road][from.Point], paths[to.Road][to.Point], keep.Road);
            void Round(WorldPoint local, double radius)
            {
                var at = region.ToContinent(local);
                _land.Keep(at, at, radius);
            }
            foreach (var place in record.Places)
                Round(place.At, place.Kind == WorldNames.CastleCity ? keep.CastleCity : keep.Town);
            foreach (var site in record.Sites)
                Round(site.At, site.Radius * _continent.Scale + keep.Site);
            foreach (var end in world.Links.Values.SelectMany(l => l.Ends).Where(e => e.Region == region.Id))
                Round(end.At, keep.Exit);
            if (!record.Uncharted)
                Round(record.Start, keep.Start);
        }
    }

    // Where one walks from a road's end to another road of the region: to its nearest point within the gap, the northernmost
    // where two are as near, then the westernmost.
    static List<((int Road, int Point) From, (int Road, int Point) To)> GapsOf(WorldPoint[][] paths, double gap)
    {
        List<((int, int), (int, int))> gaps = [];
        for (var i = 0; i < paths.Length; i++)
            foreach (var end in new[] { 0, paths[i].Length - 1 })
            {
                (int Road, int Point)? best = null;
                var nearest = (Distance: gap, Y: double.NegativeInfinity, X: double.NegativeInfinity);
                for (var other = 0; other < paths.Length; other++)
                    if (other != i)
                        for (var k = 0; k < paths[other].Length; k++)
                        {
                            var point = paths[other][k];
                            var key = (JsMath.Hypot(point.X - paths[i][end].X, point.Y - paths[i][end].Y), point.Y, point.X);
                            if (key.Item1 > 1e-7 && key.CompareTo(nearest) < 0)
                                (best, nearest) = ((other, k), key);
                        }
                if (best is { } to)
                    gaps.Add(((i, end), to));
            }
        return gaps;
    }
}
