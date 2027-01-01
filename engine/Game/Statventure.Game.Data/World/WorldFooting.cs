namespace Statventure.Game.Data.World;

/// <summary>A region's map on the continent, in the continent's units.</summary>
internal readonly record struct WorldBox(double X0, double Y0, double X1, double Y1)
{
    public static WorldBox Of(WorldRegion region, double scale) =>
        new(region.Origin.X, region.Origin.Y, region.Origin.X + region.Width * scale, region.Origin.Y + region.Height * scale);

    /// <summary>The distance to a point outside it, 0 inside (the old <c>rectDistance</c>).</summary>
    public double DistanceTo(double x, double y)
    {
        double dx = Math.Max(Math.Max(X0 - x, 0), x - X1), dy = Math.Max(Math.Max(Y0 - y, 0), y - Y1);
        return Math.Sqrt(dx * dx + dy * dy);
    }

    public bool Overlaps(WorldBox other) => X0 < other.X1 && other.X0 < X1 && Y0 < other.Y1 && other.Y0 < Y1;
}

/// <summary>
/// The checks' question whether a point of a region can be stood on (survey 1, 4.1: "on land after stamping"). Roads, places,
/// sites, links' ends and starts keep their ground whatever the land's picture says (<see cref="WorldKeep"/>), so what can be
/// wrong is a point off the region's map, one no land's picture covers (there is no ground to keep), and one in a lake.
/// </summary>
internal static class WorldFooting
{
    /// <summary>
    /// What is wrong with the ground at <paramref name="point"/>, as the end of a sentence, or null. A road may run past the
    /// region's map (into the ground between regions). Without the world only the region itself is looked at.
    /// </summary>
    public static string? Problem(WorldTables? world, WorldRegion region, WorldPoint point, bool road = false)
    {
        var here = FormattableString.Invariant($"x {point.X:0.##}, y {point.Y:0.##}");
        if (!point.IsFinite)
            return $"is nowhere ({here})";
        if (!road && !region.Maps(point))
            return FormattableString.Invariant($"is off the region's map ({here}; the map is {region.Width:0.##} × {region.Height:0.##})");
        if (region.InLake(point))
            return road ? $"runs into a lake ({here}): give it a bridge" : $"is in a lake ({here}), on no island and no bridge";
        if (world?.Continent is not { } continent)
            return null;
        var lands = Lands(world, region, continent).ToList();
        var c = region.ToContinent(point, continent.Scale);
        if (lands.Count == 0 || lands.Any(l => l.Value.Covers(c.X, c.Y)))
            return null;
        return FormattableString.Invariant($"is where no land's picture reaches ({here}; x {c.X:0.##}, y {c.Y:0.##} of the continent, and {lands[0].Key}'s land ends at x {lands[0].Value.X0:0.##} to {lands[0].Value.X0 + (lands[0].Value.Columns - 1) * lands[0].Value.Step:0.##}, y {lands[0].Value.Y0:0.##} to {lands[0].Value.Y0 + (lands[0].Value.Rows - 1) * lands[0].Value.Step:0.##}): move the region, or give it land of its own");
    }

    /// <summary>The lands that count in a region: the continent's and its own.</summary>
    static IEnumerable<KeyValuePair<string, WorldLand>> Lands(WorldTables world, WorldRegion region, WorldContinent continent)
    {
        foreach (var name in new[] { continent.Land, region.Land })
            if (name is not null && world.Land.TryGetValue(name, out var land))
                yield return new(name, land);
    }

    /// <summary>The distance from a point to a line of points.</summary>
    public static double Distance(IReadOnlyList<WorldPoint> path, WorldPoint point)
    {
        var best = path.Count > 0 ? path[0].DistanceTo(point) : double.PositiveInfinity;
        for (var i = 1; i < path.Count; i++)
            best = Math.Min(best, Distance(path[i - 1], path[i], point));
        return best;
    }

    /// <summary>The distance from a point to the straight line between two.</summary>
    public static double Distance(WorldPoint a, WorldPoint b, WorldPoint point)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, length = dx * dx + dy * dy;
        var t = length > 0 ? Math.Clamp(((point.X - a.X) * dx + (point.Y - a.Y) * dy) / length, 0, 1) : 0;
        return new WorldPoint(a.X + dx * t, a.Y + dy * t).DistanceTo(point);
    }
}
