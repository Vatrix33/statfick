using Statventure.Audio;

namespace Statventure.Game.Data.World;

/// <summary>
/// The shortest way across country, whatever ground it crosses: the old game's <c>landPath</c> (<c>world-engine.js</c>), on a grid
/// laid by the two points, then pulled straight as far as one can go. The caravans' roads to a city no road leads straight
/// into are its, and with them their length and fare; and the planner weighs it against its own ways, so that no journey
/// takes longer than the old game's. Its queue is the old one, whose order decides between ways as short.
/// </summary>
static class WorldRoutesShortest
{
    // The grid's cells, and how far round the two points it reaches.
    const double Cell = 32, Round = 2400;

    /// <summary>How far apart the old game searched between two points a traveller goes to; farther it kept to the roads.</summary>
    public const double Farthest = Round * 2;

    /// <summary>The points of the way after <paramref name="a"/>, the last <paramref name="b"/>; null when there is none near the two.</summary>
    public static List<WorldPoint>? Find(Continent continent, WorldPoint a, WorldPoint b, WorldRoutesGoing going, bool[]? regions)
    {
        double x0 = Math.Min(a.X, b.X) - Round, y0 = Math.Min(a.Y, b.Y) - Round;
        int columns = (int)Math.Ceiling((Math.Max(a.X, b.X) + Round - x0) / Cell) + 1, rows = (int)Math.Ceiling((Math.Max(a.Y, b.Y) + Round - y0) / Cell) + 1;
        int CellOf(WorldPoint p) => Whole((p.Y - y0) / Cell) * columns + Whole((p.X - x0) / Cell);
        static int Whole(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
        WorldPoint Middle(int cell) => new(x0 + cell % columns * Cell, y0 + cell / columns * Cell);

        int start = CellOf(a), goal = CellOf(b), goalColumn = goal % columns, goalRow = goal / columns;
        var known = new byte[columns * rows];
        bool Open(int column, int row)
        {
            if (column < 0 || row < 0 || column >= columns || row >= rows)
                return false;
            ref var cell = ref known[row * columns + column];
            if (cell == 0)
            {
                var ground = continent.GroundAt(Middle(row * columns + column), going.Bonus, going.Classes);
                cell = WorldRoute.Passes(ground, going.Bonus) && (regions == null || regions[ground.Region.Index]) ? (byte)1 : (byte)2;
            }
            return cell == 1;
        }

        var cost = new double[columns * rows];
        Array.Fill(cost, double.PositiveInfinity);
        var from = new int[columns * rows];
        Array.Fill(from, -1);
        var closed = new bool[columns * rows];
        List<(double Key, int Cell)> heap = [];
        double Left(int cell) => JsMath.Hypot(cell % columns - goalColumn, cell / columns - goalRow);
        cost[start] = 0;
        Push(heap, Left(start), start);
        while (heap.Count > 0)
        {
            var current = Pop(heap);
            if (closed[current])
                continue;
            closed[current] = true;
            if (current == goal)
                break;
            int column = current % columns, row = current / columns;
            for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    int x = column + dx, y = row + dy, next = y * columns + x;
                    if (dx == 0 && dy == 0 || !(next == goal && x >= 0 && y >= 0 && x < columns && y < rows) && !Open(x, y))
                        continue;
                    if (dx != 0 && dy != 0 && !(Open(x, row) && Open(column, y)))
                        continue;
                    var taken = cost[current] + (dx != 0 && dy != 0 ? Diagonal : 1);
                    if (taken < cost[next])
                    {
                        (cost[next], from[next]) = (taken, current);
                        Push(heap, taken + Left(next), next);
                    }
                }
        }
        if (double.IsInfinity(cost[goal]))
            return null;

        List<WorldPoint> points = [];
        for (var cell = from[goal]; cell >= 0 && cell != start; cell = from[cell])
            points.Add(Middle(cell));
        points.Reverse();
        points.Add(b);

        // From each point straight to the farthest one can go straight to.
        List<WorldPoint> way = [];
        var here = a;
        for (var i = 0; i < points.Count; i++)
        {
            for (var far = points.Count - 1; far > i; far--)
                if (going.Passes(here, points[far], regions))
                {
                    i = far;
                    break;
                }
            way.Add(here = points[i]);
        }
        return way;
    }

    // Math.SQRT2.
    const double Diagonal = 1.4142135623730951;

    static void Push(List<(double Key, int Cell)> heap, double key, int cell)
    {
        heap.Add((key, cell));
        for (var i = heap.Count - 1; i > 0;)
        {
            var parent = (i - 1) / 2;
            if (heap[parent].Key <= heap[i].Key)
                break;
            (heap[parent], heap[i]) = (heap[i], heap[parent]);
            i = parent;
        }
    }

    static int Pop(List<(double Key, int Cell)> heap)
    {
        var top = heap[0].Cell;
        heap[0] = heap[^1];
        heap.RemoveAt(heap.Count - 1);
        for (var i = 0; ;)
        {
            int left = 2 * i + 1, right = left + 1, least = i;
            if (left < heap.Count && heap[left].Key < heap[least].Key)
                least = left;
            if (right < heap.Count && heap[right].Key < heap[least].Key)
                least = right;
            if (least == i)
                return top;
            (heap[least], heap[i]) = (heap[i], heap[least]);
            i = least;
        }
    }
}
