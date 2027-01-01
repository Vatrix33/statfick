namespace Statventure.Game.Data.World;

/// <summary>A way while it is looked for: the points it goes to one after the other from its start, and of the line to each whether it is one of the roads' own.</summary>
sealed record WorldRoutesLines(List<WorldPoint> Points, List<bool> Road)
{
    /// <summary>A way off the roads.</summary>
    public static WorldRoutesLines Across(List<WorldPoint> points) => new(points, [.. points.Select(_ => false)]);

    /// <summary>
    /// The way without the points it is faster without: first the lines that go on straight are made one, then point after point is left out
    /// where the straight line between its neighbours takes less time, until none is left.
    /// </summary>
    public WorldRoutesLines Pulled(WorldPoint start, WorldRoutesGoing going, bool[]? regions)
    {
        var lines = Shortened(Straightened(start, going, regions), start, going, regions);
        foreach (var far in Moves)
            Moved(lines, far, start, going, regions);
        lines = Shortened(lines, start, going, regions);
        return new WorldRoutesLines([.. lines.Select(l => l.To)], [.. lines.Select(l => l.Road)]).Cleaned(start);
    }

    /// <summary>The way without the points it stands on already, so that it names none twice (a road's point it begins or ends at, one moved onto the next). Its end stays the end.</summary>
    public WorldRoutesLines Cleaned(WorldPoint start)
    {
        WorldRoutesLines way = new([], []);
        for (var i = 0; i < Points.Count; i++)
            if (WorldRoutes.Distance(way.Points.Count == 0 ? start : way.Points[^1], Points[i]) >= WorldRoutes.Same)
            {
                way.Points.Add(Points[i]);
                way.Road.Add(Road[i]);
            }
            else if (i == Points.Count - 1 && way.Points.Count > 0)
                way.Points[^1] = Points[i];
        return way;
    }

    // How far the points are moved, in the continent's units: they stand on the net's cells until then.
    static readonly double[] Moves = [WorldRoutesNet.Cell / 2, WorldRoutesNet.Cell / 8];

    static readonly (int X, int Y)[] Beside = [(1, 0), (0, 1), (-1, 0), (0, -1)];

    // The lines without the points it is faster without.
    static List<Line> Shortened(List<Line> lines, WorldPoint start, WorldRoutesGoing going, bool[]? regions)
    {
        for (var changed = true; changed;)
        {
            changed = false;
            // Every other point in one go, so that the lines grow evenly and none is walked again for every point along it.
            List<Line> next = [];
            var from = start;
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (i + 1 < lines.Count && lines[i + 1] is var on && (line.New || on.New)
                    && going.Minutes(from, on.To, regions, line.Minutes + on.Minutes - 1e-9) is var minutes and < double.PositiveInfinity)
                {
                    line = new(on.To, minutes, Road: false, New: true);
                    changed = true;
                    i++;
                }
                else
                    line = line with { New = false };
                next.Add(line);
                from = line.To;
            }
            lines = next;
        }
        return lines;
    }

    // Each point put where the way is fastest, of the four places so far beside it, as long as it gets faster.
    static void Moved(List<Line> lines, double far, WorldPoint start, WorldRoutesGoing going, bool[]? regions)
    {
        for (var i = 0; i + 1 < lines.Count; i++)
        {
            var from = i == 0 ? start : lines[i - 1].To;
            for (var way = 0; way < Beside.Length; way++)
            {
                var (line, on) = (lines[i], lines[i + 1]);
                var (x, y) = Beside[way];
                var to = new WorldPoint(line.To.X + x * far, line.To.Y + y * far);
                var most = line.Minutes + on.Minutes - 1e-9;
                if (going.Minutes(from, to, regions, most) is var one and < double.PositiveInfinity && going.Minutes(to, on.To, regions, most - one) is var other and < double.PositiveInfinity)
                {
                    lines[i] = new(to, one, Road: false, New: true);
                    lines[i + 1] = new(on.To, other, Road: false, New: true);
                    way = -1;
                }
            }
        }
    }

    // To where a line leads, its minutes, whether it is one of the roads', and whether it is new since the points at its ends were last tried.
    readonly record struct Line(WorldPoint To, double Minutes, bool Road, bool New);

    // The lines, those that go on the same way made one where that can be passed.
    List<Line> Straightened(WorldPoint start, WorldRoutesGoing going, bool[]? regions)
    {
        List<Line> lines = [];
        for (var i = 0; i < Points.Count; i++)
        {
            var from = i == 0 ? start : Points[i - 1];
            var last = i;
            while (last + 1 < Points.Count && !Road[i] && !Road[last + 1] && Points[last + 1].X - Points[last].X == Points[i].X - from.X && Points[last + 1].Y - Points[last].Y == Points[i].Y - from.Y)
                last++;
            if (last > i && going.Minutes(from, Points[last], regions) is var whole and < double.PositiveInfinity)
            {
                lines.Add(new(Points[last], whole, Road: false, New: true));
                i = last;
            }
            else
                lines.Add(new(Points[i], going.Minutes(from, Points[i], Road[i] ? null : regions), Road[i], New: true));
        }
        return lines;
    }
}
