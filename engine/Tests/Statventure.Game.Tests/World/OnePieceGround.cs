using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// The bake's heights and shores worked out a second time, slowly and with no tiles: at single points of the continent's lattice, by looking at every
/// sample round them, however far a lake goes. What the bake makes tile by tile must be this, at the tiles' edges as in their middles.
/// </summary>
sealed class OnePieceGround(WorldTables world, Func<string, WorldTerrain?> terrain)
{
    const double Step = WorldTile.Step;
    const int Far = 73;

    readonly Continent _continent = new(world);
    readonly ContinentPainting _painting = new(new(world));
    readonly WorldTiling _tiling = world.Tiling!;
    readonly (ContinentRegion Region, WorldTerrain Ground)[] _wet = [.. new Continent(world).Regions.Where(r => r.Record.Terrain is not null).Select(r => (r, terrain(r.Record.Terrain!)!)).Where(r => r.Item2?.Water.Length > 0)];
    readonly Dictionary<(int, int), double> _values = [];
    readonly Dictionary<(int, int), Water> _waters = [];

    /// <summary>A water: how high it lies.</summary>
    public sealed class Water { public double Level; public bool IsSea; public int Samples; }

    static WorldPoint At(int column, int row) => new(column * Step, row * Step);

    double[] Weights(WorldPoint point, double blend, bool corridors)
    {
        var weights = new double[_continent.Regions.Count];
        _painting.Over(point.X, point.Y, point.X, point.Y).Weights(point, blend, corridors, weights);
        return weights;
    }

    // The painted borders by blocks of the continent: the roads and places near one are looked up once.
    readonly Dictionary<(int, int), ContinentPainting.Part> _parts = [];

    int SeenAt(WorldPoint point)
    {
        const double Side = 500;
        var block = ((int)Math.Floor(point.X / Side), (int)Math.Floor(point.Y / Side));
        if (!_parts.TryGetValue(block, out var part))
            _parts.Add(block, part = _painting.Over(block.Item1 * Side, block.Item2 * Side, (block.Item1 + 1) * Side, (block.Item2 + 1) * Side));
        var weights = new double[_continent.Regions.Count];
        part.Weights(point, _continent.Record.Borders!.Blend, true, weights);
        return Array.IndexOf(weights, weights.Max());
    }

    static double Between(WorldTerrain ground, WorldPoint local, Func<int, double> of)
    {
        double x = Math.Clamp((local.X - ground.X0) / ground.Step, 0, ground.Columns - 1), y = Math.Clamp((local.Y - ground.Y0) / ground.Step, 0, ground.Rows - 1), sum = 0;
        for (var row = (int)y; row <= (int)y + 1; row++)
            for (var column = (int)x; column <= (int)x + 1; column++)
                if ((1 - Math.Abs(x - column)) * (1 - Math.Abs(y - row)) is var share and > 0)
                    sum += share * of(row * ground.Columns + column);
        return sum;
    }

    // The same with the scraps of water beside the dry ground.
    double Raised(int column, int row)
    {
        if (_values.TryGetValue((column, row), out var value))
            return value;
        var point = At(column, row);
        value = _continent.LandAt(point);
        if (value > 0)
            foreach (var (region, ground) in _wet)
                if (ground.InPictures(region.ToLocal(point)) is var place && place.X >= ground.X0 && place.Y >= ground.Y0 && place.X <= ground.X0 + (ground.Columns - 1) * ground.Step && place.Y <= ground.Y0 + (ground.Rows - 1) * ground.Step &&
                    Between(ground, place, i => ground.Water[i]) / 255 is var water and > 0 && SeenAt(point) == region.Index)
                    value = Math.Min(value, Grown(24 - 48 * water, DryAt(point)));
        return _values[(column, row)] = value;
    }

    // How far inside the dry ground of the regions' roads without a bridge, places, sites and starts a point is: each reaches as far as it must and a wandering bit farther, and what is about as
    // far in two of them is farther in both.
    double DryAt(WorldPoint point)
    {
        double Noise(double large, int seed) => ContinentPainting.Noise(point.X / large, point.Y / large, seed);
        var more = Math.Clamp(1.8 * (0.6 * Noise(44, 79) + 0.4 * Noise(17, 80)) - 0.4, 0, 1);
        var inside = double.NegativeInfinity;
        foreach (var (way, isRoad) in _dry)
            inside = Grown(inside, (isRoad ? _tiling.DryRoad + 8 * more : _tiling.DryRound + 20 * more) - way.Min(piece => Away(point, piece.A, piece.B)));
        return inside;
    }

    // Each region's roads piece by piece, of one with a bridge the two ends, then its places, sites and start.
    readonly ((WorldPoint A, WorldPoint B)[] Way, bool IsRoad)[] _dry =
    [
        .. new Continent(world).Regions.SelectMany(region => region.Roads.Select((road, i) =>
            {
                WorldPoint[] way = [.. road.Select(region.ToContinent)];
                return (i < region.Record.Roads.Count && region.Record.Roads[i].Bridge > 0 ? [(way[0], way[0]), (way[^1], way[^1])] : way.Zip(way.Skip(1)).ToArray(), true);
            }).Concat(region.Record.Places.Select(p => p.At).Concat(region.Record.Sites.Select(s => s.At)).Append(region.Record.Start).Select(region.ToContinent).Select(at => (new[] { (at, at) }, false)))),
    ];

    static double Grown(double one, double other) => Math.Max(one, other) + Math.Pow(Math.Max(0, 20 - Math.Abs(one - other)), 2) / 80;

    public static double Away(WorldPoint point, WorldPoint a, WorldPoint b)
    {
        double length = a.DistanceTo(b), along = length == 0 ? 0 : Math.Clamp(((point.X - a.X) * (b.X - a.X) + (point.Y - a.Y) * (b.Y - a.Y)) / length / length, 0, 1);
        return point.DistanceTo(new(a.X + (b.X - a.X) * along, a.Y + (b.Y - a.Y) * along));
    }

    // Whether a sample of water is one of a scrap that goes: a water of less than 800 square units with a sample within 8 of the dry ground.
    readonly Dictionary<(int, int), bool> _scraps = [];

    bool IsScrap(int column, int row)
    {
        if (_scraps.TryGetValue((column, row), out var known))
            return known;
        var (seen, todo) = (new HashSet<(int, int)> { (column, row) }, new Queue<(int, int)>([(column, row)]));
        while (seen.Count * Step * Step < 800 && todo.TryDequeue(out var at))
            foreach (var beside in Round(at))
                if (Raised(beside.Item1, beside.Item2) <= 0 && seen.Add(beside))
                    todo.Enqueue(beside);
        // (A water walked over in part is a large one, whichever of its samples was asked.)
        var scrap = seen.Count * Step * Step < 800 && seen.Any(s => DryAt(At(s.Item1, s.Item2)) > -8);
        foreach (var at in seen)
            _scraps[at] = scrap;
        return scrap;
    }

    /// <summary>Whether dry ground is made at a sample: the dry ground reaches it, or a scrap that goes lies within two samples.</summary>
    public bool IsMadeDry(int column, int row)
    {
        var point = At(column, row);
        foreach (var (region, ground) in _wet)
            if (Between(ground, ground.InPictures(region.ToLocal(point)), i => ground.Water[i]) / 255 is var water and > 0 && SeenAt(point) == region.Index && 24 - 48 * water is var shore && Grown(shore, DryAt(point)) > shore)
                return true;
        return (from y in Enumerable.Range(-2, 5) from x in Enumerable.Range(-2, 5) select (X: column + x, Y: row + y)).Any(s => Raised(s.X, s.Y) <= 0 && IsScrap(s.X, s.Y));
    }

    /// <summary>Above 0 on land.</summary>
    public double Value(int column, int row) => Raised(column, row) is var value && value <= 0 && IsScrap(column, row) ? 1 : value;

    /// <summary>The regions' heights at a sample, waters aside.</summary>
    public double Raw(int column, int row)
    {
        var point = At(column, row);
        double sum = 0, all = 0;
        foreach (var (weight, region) in Weights(point, _tiling.HeightBlend, false).Zip(_continent.Regions))
        {
            if (weight <= 0)
                continue;
            var height = _tiling.BareHeight;
            if (region.Record.Terrain is { } name && terrain(name) is { } ground)
                height = Between(ground, ground.InPictures(region.ToLocal(point)), i => ground.Heights[Nearest(ground, i)]);
            sum += weight * height;
            all += weight;
        }
        return sum / all;
    }

    // The nearest cell with ground by steps: every one that far is looked at (the tests that need it have ground at hand).
    static int Nearest(WorldTerrain ground, int cell) => ground.Grounds[cell] > 0 ? cell : throw new InvalidOperationException("a test's point lies in a hole of the picture");

    static IEnumerable<(int, int)> Round((int Column, int Row) at) =>
        from y in Enumerable.Range(-1, 3) from x in Enumerable.Range(-1, 3) where (x, y) != (0, 0) select (at.Column + x, at.Row + y);

    /// <summary>The water a sample lies in, all of it walked over; or the sea, where a way over water, 16.8 units a step, goes past the land's picture.</summary>
    public Water WaterAt(int column, int row)
    {
        if (_waters.TryGetValue((column, row), out var known))
            return known;
        var (seen, todo, shore) = (new HashSet<(int, int)> { (column, row) }, new Queue<(int, int)>([(column, row)]), new HashSet<(int, int)>());
        var sea = false;
        while (!sea && todo.TryDequeue(out var at))
        {
            sea = at.Item1 % Large == 0 && at.Item2 % Large == 0 && GoesOut(at.Item1 / Large, at.Item2 / Large) || _waters.TryGetValue(at, out known) && known == _sea;
            foreach (var beside in Round(at))
                if (Value(beside.Item1, beside.Item2) > 0)
                    shore.Add(beside);
                else if (seen.Add(beside))
                    todo.Enqueue(beside);
        }
        var water = sea ? _sea : new Water { Level = shore.Min(s => Raw(s.Item1, s.Item2)), Samples = seen.Count };
        foreach (var at in seen)
            _waters[at] = water;
        return water;
    }

    const int Large = 6;
    readonly Water _sea = new() { IsSea = true };
    readonly Dictionary<(int, int), bool> _out = [];

    bool GoesOut(int column, int row)
    {
        if (_out.TryGetValue((column, row), out var known))
            return known;
        var land = world.Land[world.Continent!.Land];
        var (seen, todo, goes) = (new HashSet<(int, int)> { (column, row) }, new Queue<(int, int)>([(column, row)]), false);
        while (todo.TryDequeue(out var at))
        {
            var place = At(at.Item1 * Large, at.Item2 * Large);
            if (place.X < land.X0 || place.Y < land.Y0 || place.X > land.X0 + (land.Columns - 1) * land.Step || place.Y > land.Y0 + (land.Rows - 1) * land.Step)
            {
                goes = true;
                continue;
            }
            foreach (var beside in Round(at))
                if (_continent.LandAt(At(beside.Item1 * Large, beside.Item2 * Large)) <= 0 && seen.Add(beside))
                    todo.Enqueue(beside);
        }
        foreach (var at in seen)
            _out[at] = goes;
        return goes;
    }

    /// <summary>The distance from a sample to the nearest edge of each water within reach of a tile's telling, in the continent's units.</summary>
    public Dictionary<Water, double> Edges(int column, int row)
    {
        var edges = new Dictionary<Water, double>();
        for (var y = row - Far; y < row + Far; y++)
            for (var x = column - Far; x < column + Far; x++)
            {
                if (Value(x, y) > 0 is var land && land == Value(x + 1, y) > 0 && land == Value(x, y + 1) > 0 && land == Value(x + 1, y + 1) > 0)
                    continue;
                (int, int)[] corners = [(x, y), (x + 1, y), (x + 1, y + 1), (x, y + 1)];
                var values = corners.Select(c => Value(c.Item1, c.Item2)).ToArray();
                // Round the square, each time the edge goes through a side; land's corners are cut off each by itself.
                var ends = new List<(double X, double Y, bool ToLand)>();
                for (var i = 0; i < 4; i++)
                {
                    var next = (i + 1) % 4;
                    if (values[i] > 0 == values[next] > 0)
                        continue;
                    var share = values[i] / (values[i] - values[next]);
                    ends.Add((corners[i].Item1 + (corners[next].Item1 - corners[i].Item1) * share, corners[i].Item2 + (corners[next].Item2 - corners[i].Item2) * share, values[next] > 0));
                }
                var first = ends.FindIndex(e => e.ToLand);
                var wet = corners[Array.FindIndex(values, v => v <= 0)];
                var water = WaterAt(wet.Item1, wet.Item2);
                for (var i = 0; i < ends.Count; i += 2)
                {
                    var (from, to) = (ends[(first + i) % ends.Count], ends[(first + i + 1) % ends.Count]);
                    double dx = to.X - from.X, dy = to.Y - from.Y, length = dx * dx + dy * dy;
                    var along = length > 0 ? Math.Clamp(((column - from.X) * dx + (row - from.Y) * dy) / length, 0, 1) : 0;
                    var distance = Math.Sqrt(Math.Pow(from.X + dx * along - column, 2) + Math.Pow(from.Y + dy * along - row, 2)) * Step;
                    edges[water] = Math.Min(distance, edges.GetValueOrDefault(water, WorldTile.FarthestShore));
                }
            }
        return edges;
    }

    /// <summary>A sample's height without rivers, and its distance to the shore, above 0 on land.</summary>
    public (double Height, double Shore) Sample(int column, int row)
    {
        var edges = Edges(column, row);
        var shore = edges.Count > 0 ? edges.Values.Min() : WorldTile.FarthestShore;
        if (Value(column, row) <= 0)
            return (WaterAt(column, row).Level, -shore);
        double height = Raw(column, row), pull = 0, toward = 0, left = 1;
        foreach (var (water, distance) in edges)
        {
            var t = Math.Clamp(distance / Math.Min(WorldTile.FarthestShore, _tiling.Shore + Math.Abs(height - water.Level) / _tiling.Fall), 0, 1);
            var off = t * t * (3 - 2 * t);
            if (off >= 1)
                continue;
            pull += (1 - off) / off;
            toward += (1 - off) / off * water.Level;
            left *= off;
        }
        return (pull > 0 ? toward / pull + (height - toward / pull) * left : height, shore);
    }
}
