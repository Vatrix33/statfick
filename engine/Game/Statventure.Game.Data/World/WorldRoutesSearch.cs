namespace Statventure.Game.Data.World;

/// <summary>
/// The search for the fastest way over a <see cref="WorldRoutesNet"/> (A*: the ways that would be fastest at the traveller's best
/// speed are followed first), with its working memory, which is kept from one search to the next. Of two ways as fast it
/// takes the one it meets first, and of two points as promising it follows the one with the smaller number first, the
/// more northern or western: the answer is the same every time.
/// </summary>
sealed class WorldRoutesSearch(WorldRoutesNet net)
{
    readonly double[] _cost = new double[net.Points.Length + 1];
    readonly int[] _from = new int[net.Points.Length + 1];
    readonly bool[] _done = new bool[net.Points.Length + 1];

    // The minutes from a point to the end, for those the end is joined to; else infinite.
    readonly double[] _last = NoLast(net.Points.Length);

    // The open points with what a way over them takes at best: a heap, the least first. A point can stand in it more than once.
    double[] _keys = new double[1024];
    int[] _open = new int[1024];
    int _count;

    static double[] NoLast(int count)
    {
        var last = new double[count];
        Array.Fill(last, double.PositiveInfinity);
        return last;
    }

    /// <summary>
    /// The points of the fastest way between two others, or null when there is none. Over the land the minutes are reckoned from the ground at
    /// the cells' middles, along the roads they are exact.
    /// </summary>
    /// <param name="end">Where the way ends.</param>
    /// <param name="starts">The points the way can begin at, with the minutes to them.</param>
    /// <param name="ends">Those it can end from, with the minutes from them.</param>
    /// <param name="going">Who travels.</param>
    /// <param name="regions">Whether each region may be crossed off the roads; null: all.</param>
    /// <param name="overLand">Whether it goes over the cells too, not along the roads alone.</param>
    public List<int>? Find(WorldPoint end, List<(int Point, double Minutes)> starts, List<(int Point, double Minutes)> ends, WorldRoutesGoing going, bool[]? regions, bool overLand)
    {
        var target = net.Points.Length;
        Array.Fill(_cost, double.PositiveInfinity);
        Array.Clear(_done);
        _count = 0;
        foreach (var (point, minutes) in ends)
            _last[point] = minutes;
        foreach (var (point, minutes) in starts)
            Reach(point, minutes, -1);
        var found = false;
        while (_count > 0)
        {
            var at = Take();
            if (at == target)
            {
                found = true;
                break;
            }
            if (_done[at])
                continue;
            _done[at] = true;
            var cost = _cost[at];
            if (_last[at] < double.PositiveInfinity && cost + _last[at] is var whole && whole < _cost[target])
            {
                (_cost[target], _from[target]) = (whole, at);
                Add(whole, target);
            }
            if (at >= net.Cells)
                for (var k = net.FirstLine[at - net.Cells]; k < net.FirstLine[at - net.Cells + 1]; k++)
                    if (!_done[net.Lines[k]])
                        Reach(net.Lines[k], cost + going.Line(at, k), at);
            if (overLand)
                Land(at, cost);
        }
        foreach (var (point, _) in ends)
            _last[point] = double.PositiveInfinity;
        if (!found)
            return null;
        List<int> way = [];
        for (var at = _from[target]; at >= 0; at = _from[at])
            way.Add(at);
        way.Reverse();
        return way;

        void Reach(int point, double cost, int from)
        {
            if (!(cost < _cost[point]))
                return;
            (_cost[point], _from[point]) = (cost, from);
            var at = net.Points[point];
            Add(cost + Math.Sqrt((end.X - at.X) * (end.X - at.X) + (end.Y - at.Y) * (end.Y - at.Y)) * going.Least, point);
        }

        // On from a point over the cells round it: from a cell to those it has steps to and the roads beside it, from a road to those beside it.
        void Land(int at, double cost)
        {
            var by = going.Bonus.Carriage ? 1 : 0;
            var here = net.Points[at];
            var cell = at < net.Cells;
            // At a corner of three regions not all may be crossed, near a settlement for one class not all may be driven: there every step is walked for itself.
            var asked = cell && Asked(at);
            var pace = cell ? going.Pace[net.Ground[at]] : 0;
            if (cell)
            {
                var steps = net.Steps.AsSpan(at * WorldRoutesNet.Ways, WorldRoutesNet.Ways);
                for (var way = 0; way < steps.Length; way++)
                {
                    var step = steps[way];
                    if (step < 0 || (step & by) != by || _done[step >> 1])
                        continue;
                    var to = step >> 1;
                    if (regions != null && !regions[net.Region[to]])
                        continue;
                    double minutes;
                    if (asked)
                        minutes = going.Minutes(here, net.Points[to], regions);
                    else
                    {
                        var mean = (pace + going.Pace[net.Ground[to]]) / 2;
                        if (way >= 8)
                        {
                            var (one, other) = WorldRoutesNet.Between[way - 8];
                            mean = (mean + (going.Pace[net.Ground[steps[one] >> 1]] + going.Pace[net.Ground[steps[other] >> 1]]) / 2) / 2;
                        }
                        minutes = WorldRoutesNet.Lengths[way] * mean;
                    }
                    Reach(to, cost + minutes, at);
                }
            }
            for (var k = net.FirstJoin[at]; k < net.FirstJoin[at + 1]; k++)
            {
                var to = net.Joins[k] >> 1;
                if ((net.Joins[k] & by) != by || _done[to] || regions != null && !regions[net.Region[cell ? at : to]])
                    continue;
                var there = net.Points[to];
                Reach(to, cost + (asked || !cell && Asked(to)
                    ? going.Minutes(here, there, regions)
                    : Math.Sqrt((there.X - here.X) * (there.X - here.X) + (there.Y - here.Y) * (there.Y - here.Y)) * going.Pace[net.Ground[cell ? at : to]]), at);
            }
        }

        bool Asked(int cell) => net.Special[cell] is not 0 and var special && ((special & WorldRoutesNet.Access) != 0 || regions != null);
    }

    void Add(double key, int point)
    {
        if (_count == _keys.Length)
        {
            Array.Resize(ref _keys, _count * 2);
            Array.Resize(ref _open, _count * 2);
        }
        var i = _count++;
        while (i > 0 && (i - 1) / 2 is var above && Before(key, point, _keys[above], _open[above]))
        {
            (_keys[i], _open[i]) = (_keys[above], _open[above]);
            i = above;
        }
        (_keys[i], _open[i]) = (key, point);
    }

    int Take()
    {
        var first = _open[0];
        _count--;
        var (key, point) = (_keys[_count], _open[_count]);
        var i = 0;
        for (var below = 1; below < _count; below = 2 * i + 1)
        {
            if (below + 1 < _count && Before(_keys[below + 1], _open[below + 1], _keys[below], _open[below]))
                below++;
            if (!Before(_keys[below], _open[below], key, point))
                break;
            (_keys[i], _open[i]) = (_keys[below], _open[below]);
            i = below;
        }
        (_keys[i], _open[i]) = (key, point);
        return first;
    }

    static bool Before(double key, int point, double other, int otherPoint) => key < other || key == other && point < otherPoint;
}
