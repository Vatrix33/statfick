using Statventure.Audio;

namespace Statventure.Game.Data.World;

/// <summary>
/// The points a way is looked for over, with the steps between them, made once from the continent: the land as cells of
/// <see cref="Cell"/> units with 16 steps each (to the 8 cells round it and the 8 a knight's move away), and the roads'
/// points, joined to the cells round them. A step is there only when both ways along it one stands on land all the way;
/// whether the carriage can drive it is marked on it. The points are numbered from north to south and west to
/// east, first the cells, then the roads' points, so no number hangs on the order of the records.
/// </summary>
sealed class WorldRoutesNet
{
    /// <summary>The cells' size, in the continent's units.</summary>
    public const double Cell = 32;

    // Where the middle of the cell of column and row 0 lies: half a unit off, so that none lies on a region's border, where the ground is the first region's in their order.
    const double Middle = 0.5;

    /// <summary>How many steps a cell has room for.</summary>
    public const int Ways = 16;

    // The steps' columns and rows: to the cells round, then the knight's moves; a step and its way back are 4 apart in each.
    static readonly (int X, int Y)[] Offsets =
        [(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1), (2, 1), (1, 2), (-1, 2), (-2, 1), (-2, -1), (-1, -2), (1, -2), (2, -1)];

    /// <summary>The two steps to the cells a knight's move goes between, by its way less 8.</summary>
    public static readonly (int One, int Other)[] Between = [(0, 1), (2, 1), (2, 3), (4, 3), (4, 5), (6, 5), (6, 7), (0, 7)];

    /// <summary>The steps' lengths, by their way.</summary>
    public static readonly double[] Lengths = [.. Offsets.Select(o => Math.Sqrt(o.X * o.X + o.Y * o.Y) * Cell)];

    // The farthest a step reaches.
    static readonly double Longest = Lengths.Max();

    readonly Continent _continent;
    readonly long[] _keys;
    readonly int[] _areaOnFoot, _areaByCarriage;
    readonly int[][] _roadsOf;

    /// <summary>All points: the cells' middles, then the roads'.</summary>
    public readonly WorldPoint[] Points;

    /// <summary>How many of them are cells.</summary>
    public readonly int Cells;

    /// <summary>Each cell's ground, a number of <see cref="Grounds"/>.</summary>
    public readonly ushort[] Ground;

    /// <summary>The different grounds: what they are and how fast one walks there off roads and rivers.</summary>
    public readonly IReadOnlyList<(ContinentTerrain Terrain, double Speed)> Grounds;

    /// <summary>The region each cell lies in, by its place among them.</summary>
    public readonly ushort[] Region;

    /// <summary>Why a cell's steps may be other for one traveller than for another.</summary>
    public readonly byte[] Special;

    /// <summary>A step from it, or a join, goes over a third region's ground, neither its own nor that of the cell it leads to.</summary>
    public const byte Corner = 1;

    /// <summary>A settlement that lets in only one class is within a step.</summary>
    public const byte Access = 2;

    /// <summary>The cells' steps, <see cref="Ways"/> each: twice the number of the cell they lead to, and one more when the carriage can drive them; -1: none.</summary>
    public readonly int[] Steps;

    /// <summary>Where the joins of a cell with roads' points, or of a road's point with cells, begin in <see cref="Joins"/>, one number more than the points.</summary>
    public readonly int[] FirstJoin;
    public readonly int[] Joins;

    /// <summary>Where a road's point's lines to others begin in <see cref="Lines"/>, by its number less <see cref="Cells"/>.</summary>
    public readonly int[] FirstLine;
    public readonly int[] Lines;

    public WorldRoutesNet(Continent continent, WorldRoutesRoads roads)
    {
        _continent = continent;

        // The roads' points by their place on the continent.
        int[] order = [.. Enumerable.Range(0, roads.Points.Count).OrderBy(i => roads.Points[i].Y).ThenBy(i => roads.Points[i].X)];
        var number = new int[order.Length];
        for (var i = 0; i < order.Length; i++)
            number[order[i]] = i;

        var rows = RowsOfCells();
        var found = new List<(long Key, WorldPoint At, ContinentTerrain Terrain, double Speed, int Region, byte Special)>[rows.Count];
        Parallel.For(0, rows.Count, i => found[i] = CellsOf(rows[i].Row, rows[i].Columns));
        var cells = found.SelectMany(row => row).ToArray();
        Cells = cells.Length;
        _keys = [.. cells.Select(c => c.Key)];
        Points = [.. cells.Select(c => c.At), .. order.Select(i => roads.Points[i])];
        Region = [.. cells.Select(c => (ushort)c.Region)];
        Special = [.. cells.Select(c => c.Special)];
        List<(ContinentTerrain, double)> grounds = [];
        Dictionary<(ContinentTerrain, double), ushort> numbers = [];
        ushort GroundOf(ContinentTerrain terrain, double speed)
        {
            if (!numbers.TryGetValue((terrain, speed), out var ground))
            {
                numbers.Add((terrain, speed), ground = (ushort)grounds.Count);
                grounds.Add((terrain, speed));
            }
            return ground;
        }
        Ground = [.. cells.Select(c => GroundOf(c.Terrain, c.Speed))];
        // Those no cell's middle lies on too: the fastest of all is what a search counts on at best.
        GroundOf(ContinentTerrain.Road, 0);
        GroundOf(ContinentTerrain.River, 0);
        foreach (var region in continent.Regions)
        {
            GroundOf(ContinentTerrain.Land, region.Record.Speed);
            foreach (var zone in region.Record.Zones)
                GroundOf(ContinentTerrain.Land, zone.Speed);
        }
        Grounds = grounds;

        Steps = StepsOf();
        (FirstJoin, Joins) = JoinsOf();

        FirstLine = new int[order.Length + 1];
        List<int> lines = [];
        for (var i = 0; i < order.Length; i++)
        {
            lines.AddRange(roads.Edges[order[i]].Select(to => Cells + number[to]).Order());
            FirstLine[i + 1] = lines.Count;
        }
        Lines = [.. lines];
        _roadsOf = [.. continent.Regions.Select(r => roads.Of(r.Index).Select(i => Cells + number[i]).Order().ToArray())];
        (_areaOnFoot, _areaByCarriage) = (AreasOf(carriage: false), AreasOf(carriage: true));
    }

    /// <summary>The roads' points of a region.</summary>
    public ReadOnlySpan<int> RoadsOf(ContinentRegion region) => _roadsOf[region.Index];

    /// <summary>The cell whose middle is so many columns and rows from the continent's zero, or -1 where there is no land.</summary>
    public int CellAt(double column, double row) => Math.Max(-1, Array.BinarySearch(_keys, KeyOf(column, row)));

    /// <summary>
    /// The ground that hangs together with a point's, by a number: between two points of different areas there is no way, whoever travels.
    /// (Within one there may be none for a traveller who may not enter a region or a settlement on it.)
    /// </summary>
    public int AreaOf(int point, bool carriage) => (carriage ? _areaByCarriage : _areaOnFoot)[point];

    // A row's cells lie together, from west to east.
    static long KeyOf(double column, double row) => (long)row * (1L << 32) + (long)column;

    // The rows of cells there may be land on, with their columns: under every land's picture and round every region's map.
    List<(double Row, List<(double From, double To)> Columns)> RowsOfCells()
    {
        List<(double X0, double Y0, double X1, double Y1)> boxes = [.. _continent.Lands];
        var reach = _continent.Record.Reach * _continent.Record.Scale;
        boxes.AddRange(_continent.Regions.Select(r => (r.X0 - reach, r.Y0 - reach, r.X1 + reach, r.Y1 + reach)));
        SortedDictionary<double, List<(double, double)>> rows = [];
        foreach (var (x0, y0, x1, y1) in boxes)
            for (var row = Math.Ceiling((y0 - Middle) / Cell); row <= Math.Floor((y1 - Middle) / Cell); row++)
            {
                if (!rows.TryGetValue(row, out var columns))
                    rows.Add(row, columns = []);
                columns.Add((Math.Ceiling((x0 - Middle) / Cell), Math.Floor((x1 - Middle) / Cell)));
            }
        return [.. rows.Select(r => (r.Key, r.Value.Order().ToList()))];
    }

    List<(long, WorldPoint, ContinentTerrain, double, int, byte)> CellsOf(double row, List<(double From, double To)> columns)
    {
        List<(long, WorldPoint, ContinentTerrain, double, int, byte)> cells = [];
        var next = double.NegativeInfinity;
        foreach (var (from, to) in columns)
            for (var column = next = Math.Max(next, from); column <= to; next = ++column)
            {
                var at = new WorldPoint(column * Cell + Middle, row * Cell + Middle);
                var ground = _continent.GroundAt(at);
                if (!ground.Passable)
                    continue;
                cells.Add((KeyOf(column, row), at, ground.Terrain, ground.Terrain == ContinentTerrain.Land ? ground.Zone.Speed : 0, ground.Region.Index, NearAccess(at) ? Access : (byte)0));
            }
        return cells;
    }

    bool NearAccess(WorldPoint at)
    {
        foreach (var region in _continent.Regions)
            foreach (var place in region.Record.Places)
                if (place.Access != null && region.ToContinent(place.At) is var middle && JsMath.Hypot(at.X - middle.X, at.Y - middle.Y) <= place.Radius * _continent.Record.Scale + Longest)
                    return true;
        return false;
    }

    // Whether one can walk, and drive, all along a line, both ways (the pieces a line is walked in lie elsewhere from the other
    // end), and whether it goes over another region's ground than the two given.
    (bool Walk, bool Drive, bool Corner) Open(WorldPoint a, WorldPoint b, int region, int other)
    {
        var (drive, corner) = (true, false);
        foreach (var (from, to) in new[] { (a, b), (b, a) })
        {
            var pieces = new WorldRoute.Pieces(from, to);
            while (pieces.Next(out var middle, out _))
            {
                var ground = _continent.GroundAt(middle);
                if (!ground.Passable)
                    return default;
                drive &= ground.CarriageRefusal == null;
                corner |= ground.Region.Index != region && ground.Region.Index != other;
            }
        }
        return (true, drive, corner);
    }

    int[] StepsOf()
    {
        var steps = new int[Cells * Ways];
        Array.Fill(steps, -1);
        var corners = new bool[Cells];
        // Half the ways, each step with its way back.
        Parallel.For(0, Cells, i =>
        {
            for (var way = 0; way < Ways; way++)
            {
                var (x, y) = Offsets[way];
                if (y < 0 || y == 0 && x < 0 || CellAt((Points[i].X - Middle) / Cell + x, (Points[i].Y - Middle) / Cell + y) is not (>= 0 and var to))
                    continue;
                var (walk, drive, corner) = Open(Points[i], Points[to], Region[i], Region[to]);
                if (!walk)
                    continue;
                if (corner)
                    corners[i] = corners[to] = true;
                // Near a settlement for one class whether the carriage drives there is asked on the way.
                var mark = drive || (Special[i] & Access) != 0 ? 1 : 0;
                steps[i * Ways + way] = 2 * to + mark;
                steps[to * Ways + BackOf(way)] = 2 * i + mark;
            }
        });
        for (var i = 0; i < Cells; i++)
            if (corners[i])
                Special[i] |= Corner;
        // A knight's move goes between two cells, whose ground it counts too: only where one can step to both from both ends.
        for (var i = 0; i < Cells; i++)
            for (var way = 8; way < Ways; way++)
            {
                ref var step = ref steps[i * Ways + way];
                if (step < 0 || step >> 1 < i)
                    continue;
                int to = step >> 1, back = BackOf(way), drive = 1;
                var whole = true;
                foreach (var (from, by) in new[] { (i, Between[way - 8]), (to, Between[back - 8]) })
                    foreach (var side in new[] { steps[from * Ways + by.One], steps[from * Ways + by.Other] })
                    {
                        whole &= side >= 0;
                        drive &= side;
                    }
                if (whole && ((step & 1) == 0 || (drive & 1) == 1))
                    continue;
                ref var other = ref steps[to * Ways + back];
                (step, other) = whole ? (step & ~1, other & ~1) : (-1, -1);
            }
        return steps;
    }

    static int BackOf(int way) => way < 8 ? (way + 4) % 8 : 8 + (way - 8 + 4) % 8;

    (int[], int[]) JoinsOf()
    {
        List<int>[] joins = [.. Points.Select(_ => (List<int>?)null!)];
        for (var road = Cells; road < Points.Length; road++)
            foreach (var cell in CellsRound(Points[road], 1))
            {
                var (walk, drive, corner) = Open(Points[cell], Points[road], Region[cell], Region[cell]);
                if (!walk)
                    continue;
                if (corner)
                    Special[cell] |= Corner;
                var mark = drive || (Special[cell] & Access) != 0 ? 1 : 0;
                (joins[cell] ??= []).Add(2 * road + mark);
                (joins[road] ??= []).Add(2 * cell + mark);
            }
        var first = new int[Points.Length + 1];
        for (var i = 0; i < Points.Length; i++)
            first[i + 1] = first[i] + (joins[i]?.Count ?? 0);
        return (first, [.. joins.Where(j => j != null).SelectMany(j => j)]);
    }

    /// <summary>The cells round a point, so many to each side of the one it lies in, from north to south.</summary>
    public IEnumerable<int> CellsRound(WorldPoint point, int far)
    {
        double column = Math.Round((point.X - Middle) / Cell), row = Math.Round((point.Y - Middle) / Cell);
        for (var y = -far; y <= far; y++)
            for (var x = -far; x <= far; x++)
                if (CellAt(column + x, row + y) is >= 0 and var cell)
                    yield return cell;
    }

    /// <summary>Both ends of every line of the roads a point lies within <paramref name="reach"/> units of.</summary>
    public IEnumerable<int> LinesAt(WorldPoint point, double reach)
    {
        for (var road = Cells; road < Points.Length; road++)
            for (var k = FirstLine[road - Cells]; k < FirstLine[road - Cells + 1]; k++)
            {
                var to = Lines[k];
                if (to < road)
                    continue;
                WorldPoint a = Points[road], b = Points[to];
                double dx = b.X - a.X, dy = b.Y - a.Y, share = Math.Clamp(((point.X - a.X) * dx + (point.Y - a.Y) * dy) / (dx * dx + dy * dy), 0, 1);
                if (JsMath.Hypot(point.X - (a.X + dx * share), point.Y - (a.Y + dy * share)) > reach)
                    continue;
                yield return road;
                yield return to;
            }
    }

    int[] AreasOf(bool carriage)
    {
        var areas = new int[Points.Length];
        var last = 0;
        Stack<int> open = [];
        void Reach(int point)
        {
            if (areas[point] != 0)
                return;
            areas[point] = last;
            open.Push(point);
        }
        for (var i = 0; i < Points.Length; i++)
        {
            if (areas[i] != 0)
                continue;
            last++;
            Reach(i);
            while (open.TryPop(out var point))
            {
                if (point < Cells)
                    for (var way = 0; way < Ways; way++)
                        if (Steps[point * Ways + way] is >= 0 and var step && (!carriage || (step & 1) == 1))
                            Reach(step >> 1);
                for (var k = FirstJoin[point]; k < FirstJoin[point + 1]; k++)
                    if (!carriage || (Joins[k] & 1) == 1)
                        Reach(Joins[k] >> 1);
                if (point >= Cells)
                    for (var k = FirstLine[point - Cells]; k < FirstLine[point - Cells + 1]; k++)
                        if (!carriage || Open(Points[point], Points[Lines[k]], 0, 0).Drive || Near(point) || Near(Lines[k]))
                            Reach(Lines[k]);
            }
        }
        return areas;
        bool Near(int road) => NearAccess(Points[road]);
    }
}
