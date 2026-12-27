using Statventure.Audio;

namespace Statventure.Game.Data.World;

/// <summary>
/// Every region's roads and the roads between regions as one graph (the old <c>continentRoadGraph</c>), from the records alone. A
/// road's end is joined to the nearest point of another road of its region when there is one within
/// <see cref="WorldContinent.RoadGap"/>: a road between regions meets the road it carries on, and broken roads (the
/// Ancient Battlefield's) are walked across their gaps. The points stand in the regions' order as their roads name them, and
/// no answer hangs on that order (<see cref="WorldRoutesNet"/> puts them in one of its own).
/// </summary>
sealed class WorldRoutesRoads
{
    readonly List<WorldPoint> _points = [];
    readonly List<List<int>> _edges = [];
    readonly List<int[]> _ofRegion = [];

    public WorldRoutesRoads(Continent continent)
    {
        Dictionary<(double, double), int> known = [];
        int Point(WorldPoint at)
        {
            // Two roads meet where their points are the same to a thousandth of a unit.
            var key = (Math.Round(at.X, 3), Math.Round(at.Y, 3));
            if (known.TryGetValue(key, out var point))
                return point;
            known.Add(key, point = _points.Count);
            _points.Add(at);
            _edges.Add([]);
            return point;
        }
        foreach (var region in continent.Regions)
        {
            int[][] paths = [.. region.Roads.Select(path => path.Select(p => Point(region.ToContinent(p))).ToArray())];
            foreach (var path in paths)
                for (var i = 1; i < path.Length; i++)
                    Join(path[i - 1], path[i]);
            foreach (var (from, to) in region.Gaps)
                Join(paths[from.Road][from.Point], paths[to.Road][to.Point]);
            _ofRegion.Add([.. paths.SelectMany(p => p).Distinct()]);
        }
    }

    /// <summary>The roads' points, in the continent's units.</summary>
    public IReadOnlyList<WorldPoint> Points => _points;

    /// <summary>The points a point leads to in one straight line, there and back.</summary>
    public IReadOnlyList<IReadOnlyList<int>> Edges => _edges;

    /// <summary>The points on the roads of a region, by its place among the regions; one on the border is both regions'.</summary>
    public IReadOnlyList<int> Of(int region) => _ofRegion[region];

    void Join(int a, int b)
    {
        if (a == b || _edges[a].Contains(b))
            return;
        _edges[a].Add(b);
        _edges[b].Add(a);
    }
}
