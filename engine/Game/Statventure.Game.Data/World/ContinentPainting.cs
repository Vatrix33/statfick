using Statventure.Audio;

namespace Statventure.Game.Data.World;

/// <summary>
/// Whose ground is seen where (GM4 step B5; the old <c>cover</c>, continent-engine.js): the painted borders, which wander round
/// the rules' straight ones (GM4-P15), by the numbers of <see cref="WorldBorders"/>. A region keeps its ground deep in its own
/// map and round its own roads, rivers, settlements and sites. Everything is read by the place on the continent, never by a
/// grid, so more land or another region far off changes nothing here. The bake and the parchment ask the same rule.
/// </summary>
public sealed class ContinentPainting
{
    // What the old game marked round a settlement or a site besides the corridor.
    const double RoundPlaces = 60;

    readonly ContinentRegion[] _regions;
    readonly WorldBorders _borders;
    readonly Line[] _kept;

    internal readonly record struct Line(WorldPoint A, WorldPoint B, double Radius, int Owner);

    public ContinentPainting(Continent continent)
    {
        _regions = [.. continent.Regions];
        _borders = continent.Record.Borders ?? throw new InvalidDataException("the continent has no borders (world/continent)");
        var kept = new List<Line>();
        foreach (var region in _regions)
        {
            var record = region.Record;
            foreach (var points in record.Roads.Concat(record.Rivers).Select(p => p.Points()))
                for (var i = 1; i < points.Count; i++)
                    kept.Add(new(region.ToContinent(points[i - 1]), region.ToContinent(points[i]), 0, region.Index));
            foreach (var at in record.Places.Select(p => p.At).Concat(record.Sites.Select(s => s.At)))
                kept.Add(new(region.ToContinent(at), region.ToContinent(at), RoundPlaces, region.Index));
        }
        _kept = [.. kept];
    }

    /// <summary>The regions, by the index the weights have.</summary>
    public IReadOnlyList<ContinentRegion> Regions => _regions;

    /// <summary>The rule over a part of the continent, for many points there: what lies too far off to matter is left out.</summary>
    public Part Over(double x0, double y0, double x1, double y1)
    {
        var reach = _borders.Corridor + RoundPlaces;
        return new(this, [.. _kept.Where(l => Math.Max(l.A.X, l.B.X) >= x0 - reach && Math.Min(l.A.X, l.B.X) <= x1 + reach && Math.Max(l.A.Y, l.B.Y) >= y0 - reach && Math.Min(l.A.Y, l.B.Y) <= y1 + reach)]);
    }

    /// <summary>The region whose ground is seen at a point: the one with the most weight, the first where two have as much.</summary>
    public ContinentRegion At(WorldPoint point)
    {
        Span<double> weights = stackalloc double[_regions.Length];
        Over(point.X, point.Y, point.X, point.Y).Weights(point, _borders.Blend, true, weights);
        return _regions[Most(weights)];
    }

    internal static int Most(ReadOnlySpan<double> weights)
    {
        var most = 0;
        for (var i = 1; i < weights.Length; i++)
            if (weights[i] > weights[most])
                most = i;
        return most;
    }

    public sealed class Part
    {
        readonly ContinentPainting _all;
        readonly Line[] _kept;

        internal Part(ContinentPainting all, Line[] kept) => (_all, _kept) = (all, kept);

        /// <summary>
        /// How much of each region's ground is at a point, 0 to 1, by region index: 1 for one alone deep in its own ground, evenly over from one
        /// to the other within <paramref name="blend"/> of the wandering line they meet at.
        /// </summary>
        /// <param name="point">The point, in the continent's units.</param>
        /// <param name="blend">How wide the two go over into each other, to each side of the line.</param>
        /// <param name="corridors">Whether roads, rivers and places keep their region's ground round them.</param>
        /// <param name="weights">One for each region.</param>
        public void Weights(WorldPoint point, double blend, bool corridors, Span<double> weights)
        {
            var (regions, borders) = (_all._regions, _all._borders);
            var bent = new WorldPoint(point.X + Wander(point.X, point.Y, 71) * 2 * borders.Bend, point.Y + Wander(point.X, point.Y, 73) * 2 * borders.Bend);
            Span<double> away = stackalloc double[regions.Length];
            int nearest = -1, second = -1;
            for (var i = 0; i < regions.Length; i++)
            {
                away[i] = regions[i].Outside(bent);
                if (nearest < 0 || away[i] < away[nearest])
                    (second, nearest) = (nearest, i);
                else if (second < 0 || away[i] < away[second])
                    second = i;
            }
            for (var i = 0; i < regions.Length; i++)
                weights[i] = second < 0 ? 1 : Smooth((away[i == nearest ? second : nearest] - away[i] + blend) / (2 * blend));
            for (var i = 0; i < regions.Length; i++)
                if (regions[i].Outside(point) == 0)
                    Keep(weights, i, Smooth(-regions[i].FromEdge(point) / borders.Inside));
            if (!corridors)
                return;
            var (near, owner) = (double.PositiveInfinity, -1);
            foreach (var line in _kept)
                if (Distance(point, line.A, line.B) - line.Radius is var distance && distance < near)
                    (near, owner) = (distance, line.Owner);
            if (near < borders.Corridor)
                Keep(weights, owner, Smooth(1 - near / borders.Corridor));
        }

        static void Keep(Span<double> weights, int owner, double kept)
        {
            for (var i = 0; i < weights.Length; i++)
                weights[i] = i == owner ? Math.Max(weights[i], kept) : Math.Min(weights[i], 1 - kept);
        }
    }

    static double Smooth(double t)
    {
        var v = Math.Max(0, Math.Min(1, t));
        return v * v * (3 - 2 * v);
    }

    static double Distance(WorldPoint point, WorldPoint a, WorldPoint b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, length = dx * dx + dy * dy;
        var t = length > 0 ? Math.Max(0, Math.Min(1, ((point.X - a.X) * dx + (point.Y - a.Y) * dy) / length)) : 0;
        return JsMath.Hypot(point.X - (a.X + dx * t), point.Y - (a.Y + dy * t));
    }

    // The line's way: two sizes of the old value noise, by the place alone.
    static double Wander(double x, double y, int seed) => Math.Max(-0.5, Math.Min(0.5, (Noise(x / 800, y / 800, seed) * 0.7 + Noise(x / 300, y / 300, seed + 1) * 0.3 - 0.5) * 1.6));

    /// <summary>Even noise between 0 and 1 by the place (the old <c>noise</c>): whole numbers and products only, so it is the same on every machine.</summary>
    internal static double Noise(double x, double y, int seed)
    {
        double left = Math.Floor(x), top = Math.Floor(y), fx = x - left, fy = y - top, u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
        int column = (int)left, row = (int)top;
        double a = Hash(column, row, seed), b = Hash(column + 1, row, seed), c = Hash(column, row + 1, seed), d = Hash(column + 1, row + 1, seed);
        return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }

    static double Hash(int x, int y, int seed)
    {
        unchecked
        {
            var h = x * 374761393 ^ y * 668265263 ^ seed * 2147483647;
            h = (h ^ (int)((uint)h >> 13)) * 1274126177;
            return ((uint)h ^ ((uint)h >> 16)) / 4294967296.0;
        }
    }
}
