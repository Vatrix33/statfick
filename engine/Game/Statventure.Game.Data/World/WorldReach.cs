using System.Security.Cryptography;
using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// The checks' question which settlements and sites a new hero can't get to: from the starting point over every point of the
/// lands' grid that can be stood on (land, and the ground roads and places keep, less the lakes), from neighbour to
/// neighbour, and on by every boat of a settlement reached. A coarse answer for data on its way in; the exact rules of the
/// ground (GM4 step B1) are the game's.
/// </summary>
internal static class WorldReach
{
    /// <summary>The last answer and what it was asked of: every region's check asks the same world.</summary>
    static (byte[] World, IReadOnlySet<string>? Lost) _last = ([], null);
    static readonly Lock Guard = new();

    /// <summary>The ids of the settlements and sites that can't be reached, or null when the world lacks what the question needs (reported where it is missing).</summary>
    public static IReadOnlySet<string>? Unreachable(WorldTables world)
    {
        var asked = DigestOf(world);
        lock (Guard)
        {
            if (!asked.AsSpan().SequenceEqual(_last.World))
                _last = (asked, Search(world));
            return _last.Lost;
        }
    }

    /// <summary>The SHA-256 of everything the answer depends on: the continent, the regions, the links and the lands, each with its id.</summary>
    static byte[] DigestOf(WorldTables world)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Add(string id, object record)
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(id + "\n"));
            hash.AppendData(RecordSerializer.ToBinary(record.GetType(), record));
        }
        if (world.Continent is { } continent)
            Add(WorldNames.Continent, continent);
        foreach (var (id, region) in world.Regions)
            Add(id, region);
        foreach (var (id, link) in world.Links)
            Add(id, link);
        foreach (var (id, land) in world.Land)
            Add(id, land);
        return hash.GetHashAndReset();
    }

    static HashSet<string>? Search(WorldTables world)
    {
        if (world.Continent is not { } continent || !world.Land.TryGetValue(continent.Land, out var main) || !world.Regions.TryGetValue(continent.StartRegion, out var start))
            return null;
        var lands = new List<WorldLand> { main };
        foreach (var region in world.Regions.Values)
            if (region.Land is { } own && world.Land.TryGetValue(own, out var land) && !lands.Contains(land))
                lands.Add(land);
        // (A start that can't be stood on is its region's problem; nothing would be reached from it.)
        if (WorldFooting.Problem(world, start, start.Start) is not null || lands.Any(l => l.Cells.Length != (long)l.Columns * l.Rows || l.Columns < 2 || l.Rows < 2 || !(l.Step > 0)))
            return null;
        if (Ground.Over(lands) is not { } ground)
            return null;
        double scale = continent.Scale;
        var keep = continent.Keep;
        foreach (var region in world.Regions.Values)
            foreach (var lake in region.Lakes)
                ground.Drown(region, lake, scale);
        foreach (var (id, region) in world.Regions)
        {
            WorldPoint C(WorldPoint p) => region.ToContinent(p, scale);
            var paths = region.Roads.Select(r => (IReadOnlyList<WorldPoint>)[.. r.Points().Select(C)]).ToList();
            // A road goes on into the next region from its link's end.
            foreach (var link in world.Links.Values.Where(l => l.Ends.Any(e => e.Region == id)))
                if (link.Ends.All(e => world.Regions.ContainsKey(e.Region)))
                    paths.Add([.. link.Ends.Select(e => world.Regions[e.Region].ToContinent(e.At, scale))]);
            for (var i = 0; i < paths.Count; i++)
            {
                var path = paths[i];
                // (A road without a bridge keeps no ground in a lake; a link's crossing is outside every region's map.)
                var wide = i < region.Roads.Count && region.Roads[i].Bridge > 0 ? Math.Max(region.Roads[i].Bridge * scale, ground.Step) : 0;
                for (var k = 1; k < path.Count; k++)
                {
                    ground.Keep(path[k - 1], path[k], keep.Road, inLakes: false);
                    if (wide > 0)
                        ground.Keep(path[k - 1], path[k], wide, inLakes: true);
                }
                // Two roads' ends near enough are walked across as one road.
                foreach (var end in new[] { path[0], path[^1] })
                {
                    var best = (Distance: continent.RoadGap, Point: (WorldPoint?)null);
                    for (var j = 0; j < paths.Count; j++)
                        if (j != i)
                            foreach (var point in paths[j])
                                if (point.DistanceTo(end) is var d && d < best.Distance && d > 1e-7)
                                    best = (d, point);
                    if (best.Point is { } other)
                        ground.Keep(end, other, keep.Road, inLakes: false);
                }
            }
            foreach (var place in region.Places)
                ground.Keep(C(place.At), C(place.At), place.Kind == WorldNames.CastleCity ? keep.CastleCity : keep.Town, inLakes: false);
            foreach (var site in region.Sites)
                ground.Keep(C(site.At), C(site.At), site.Radius * scale + keep.Site, inLakes: false);
            foreach (var end in world.Links.Values.SelectMany(l => l.Ends).Where(e => e.Region == id))
                ground.Keep(C(end.At), C(end.At), keep.Exit, inLakes: false);
            if (!region.Uncharted)
                ground.Keep(C(region.Start), C(region.Start), keep.Start, inLakes: false);
        }

        ground.Walk(start.ToContinent(start.Start, scale));
        var harbours = world.Regions.Values.SelectMany(r => r.Places.Where(p => p.Boat is not null).Select(p => (At: r.ToContinent(p.At, scale), Boat: p.Boat!))).ToList();
        for (var sailed = true; sailed;)
        {
            sailed = false;
            foreach (var harbour in harbours.Where(h => ground.Reached(h.At)).ToList())
            {
                harbours.Remove(harbour);
                if (world.Regions.TryGetValue(harbour.Boat.Region, out var other) && other.Places.FirstOrDefault(p => p.Id == harbour.Boat.Place) is { } landing)
                {
                    ground.Walk(other.ToContinent(landing.At, scale));
                    sailed = true;
                }
            }
        }
        var lost = new HashSet<string>(StringComparer.Ordinal);
        foreach (var region in world.Regions.Values)
        {
            foreach (var place in region.Places.Where(p => !ground.Reached(region.ToContinent(p.At, scale))))
                lost.Add(place.Id);
            foreach (var site in region.Sites.Where(s => !ground.Reached(region.ToContinent(s.At, scale))))
                lost.Add(site.Id);
        }
        return lost;
    }

    /// <summary>The points of a grid over every land, at the first land's step: which can be stood on, and which are reached.</summary>
    sealed class Ground
    {
        const byte Water = 0, Lake = 1, Land = 2, Walked = 3;

        readonly double _x0, _y0;
        readonly int _columns, _rows;
        readonly byte[] _cells;

        public double Step { get; }

        /// <summary>The most points a grid may have (the game's continent has 1.2 million).</summary>
        const double MostPoints = 1 << 26;

        /// <summary>The ground over <paramref name="lands"/>, or null when one lies so far off that the grid would be out of all measure (its own check says where it lies).</summary>
        public static Ground? Over(IReadOnlyList<WorldLand> lands)
        {
            var main = lands[0];
            double step = main.Step;
            // The first land's grid, grown in whole steps to hold the others.
            double west = lands.Max(l => Math.Ceiling((main.X0 - l.X0) / step)), north = lands.Max(l => Math.Ceiling((main.Y0 - l.Y0) / step));
            double x0 = main.X0 - west * step, y0 = main.Y0 - north * step;
            double columns = lands.Max(l => Math.Ceiling((l.X0 + (l.Columns - 1) * l.Step - x0) / step)) + 1;
            double rows = lands.Max(l => Math.Ceiling((l.Y0 + (l.Rows - 1) * l.Step - y0) / step)) + 1;
            return columns * rows <= MostPoints ? new Ground(lands, x0, y0, (int)columns, (int)rows) : null;
        }

        Ground(IReadOnlyList<WorldLand> lands, double x0, double y0, int columns, int rows)
        {
            (Step, _x0, _y0, _columns, _rows) = (lands[0].Step, x0, y0, columns, rows);
            _cells = new byte[_columns * _rows];
            foreach (var land in lands)
                for (var row = 0; row < _rows; row++)
                    for (var column = 0; column < _columns; column++)
                    {
                        double x = _x0 + column * Step, y = _y0 + row * Step;
                        if (!land.Covers(x, y))
                            continue;
                        int c = (int)Math.Round((x - land.X0) / land.Step), r = (int)Math.Round((y - land.Y0) / land.Step);
                        if (land.Cells[r * land.Columns + c] > WorldLand.Shore)
                            _cells[row * _columns + column] = Land;
                    }
        }

        /// <summary>A lake's water, which only a bridge crosses.</summary>
        public void Drown(WorldRegion region, WorldLake lake, double scale)
        {
            var middle = region.ToContinent(lake.At, scale);
            var (left, top, right, bottom) = Within(middle, middle, Math.Max(lake.Rx, lake.Ry) * scale);
            for (var row = top; row <= bottom; row++)
                for (var column = left; column <= right; column++)
                {
                    var at = PlaceOf(column, row);
                    var local = new WorldPoint((at.X - region.Origin.X) / scale, (at.Y - region.Origin.Y) / scale);
                    if (region.Maps(local) && lake.Holds(local))
                        _cells[row * _columns + column] = Lake;
                }
        }

        /// <summary>The ground kept within <paramref name="radius"/> of the line from <paramref name="a"/> to <paramref name="b"/>.</summary>
        public void Keep(WorldPoint a, WorldPoint b, double radius, bool inLakes)
        {
            var (left, top, right, bottom) = Within(a, b, radius);
            for (var row = top; row <= bottom; row++)
                for (var column = left; column <= right; column++)
                {
                    ref var cell = ref _cells[row * _columns + column];
                    if (cell != Land && (inLakes || cell != Lake) && WorldFooting.Distance(a, b, PlaceOf(column, row)) < radius)
                        cell = Land;
                }
        }

        /// <summary>Everywhere that can be walked to from <paramref name="from"/>.</summary>
        public void Walk(WorldPoint from)
        {
            if (Index(from) is not { } first || _cells[first] != Land)
                return;
            var open = new Stack<int>();
            _cells[first] = Walked;
            open.Push(first);
            while (open.TryPop(out var index))
            {
                var column = index % _columns;
                if (column > 0) Reach(index - 1);
                if (column < _columns - 1) Reach(index + 1);
                if (index >= _columns) Reach(index - _columns);
                if (index < _cells.Length - _columns) Reach(index + _columns);
            }

            void Reach(int next)
            {
                if (_cells[next] != Land)
                    return;
                _cells[next] = Walked;
                open.Push(next);
            }
        }

        public bool Reached(WorldPoint point) => Index(point) is { } index && _cells[index] == Walked;

        int? Index(WorldPoint point)
        {
            double column = Math.Round((point.X - _x0) / Step), row = Math.Round((point.Y - _y0) / Step);
            return column >= 0 && row >= 0 && column < _columns && row < _rows ? (int)row * _columns + (int)column : null;
        }

        WorldPoint PlaceOf(int column, int row) => new(_x0 + column * Step, _y0 + row * Step);

        /// <summary>The columns and rows with every point within <paramref name="radius"/> of the line from <paramref name="a"/> to <paramref name="b"/>.</summary>
        (int Left, int Top, int Right, int Bottom) Within(WorldPoint a, WorldPoint b, double radius) => (
            Bound(Math.Min(a.X, b.X) - radius - _x0, _columns), Bound(Math.Min(a.Y, b.Y) - radius - _y0, _rows),
            Bound(Math.Max(a.X, b.X) + radius - _x0 + Step, _columns), Bound(Math.Max(a.Y, b.Y) + radius - _y0 + Step, _rows));

        int Bound(double offset, int count) => (int)Math.Clamp(Math.Floor(offset / Step), 0, count - 1);
    }
}
