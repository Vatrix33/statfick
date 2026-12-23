namespace Statventure.Game.Data.World.Weather;

/// <summary>
/// A point on the tree of steps: on the way from the clear sky to <paramref name="Kind"/> (its index), <paramref name="Level"/>
/// along it.
/// </summary>
readonly record struct WeatherPoint(int Kind, double Level)
{
    /// <summary>Whether there is any weather at all here, though it may be too faint to show.</summary>
    public bool Any => Level > 0;
}

/// <summary>
/// The kinds as a tree: each hangs on the step it eases to, the clear sky is the root. A state of the weather is a point
/// on it, and every rule moves that point without a jump, so weather can only ease through the steps between (WX8). A point
/// within the steps two kinds have in common is the same point whichever of them it is named by.
/// <para>
/// A step is a stretch of the way, as long as its <see cref="WeatherKind.Ring"/>, after the clear sky's own half unit;
/// ways part in the middle of the step they have in common (at 0 for the clear sky), so from one kind to another that step
/// always shows in between. A kind is at full strength in the middle of its step, which is as far as its way goes.
/// </para>
/// </summary>
sealed class WeatherSteps
{
    /// <summary>The length the clear sky takes of every way: weather below it is there but doesn't show.</summary>
    public const double Clear = 0.5;

    /// <summary>A front is held down by one of another way that is less than this share of its strength weaker (<see cref="Together"/>).</summary>
    const double Against = 0.3;

    readonly int[] _parent;
    readonly int[][] _chain;
    readonly int[][] _children;
    readonly double[] _start;
    readonly double[] _end;
    readonly double[,] _shared;

    /// <summary>The tree of <paramref name="kinds"/> (already checked: one root, no circles).</summary>
    public WeatherSteps(IReadOnlyList<WeatherKind> kinds, IReadOnlyDictionary<string, int> index)
    {
        var n = kinds.Count;
        _parent = new int[n];
        for (var k = 0; k < n; k++)
        {
            _parent[k] = kinds[k].EasesTo is { } lighter ? index[lighter] : -1;
            if (_parent[k] < 0)
                Root = k;
        }
        _chain = new int[n][];
        _start = new double[n];
        _end = new double[n];
        for (var k = 0; k < n; k++)
        {
            var chain = new List<int>();
            for (var step = k; step != Root; step = _parent[step])
                chain.Add(step);
            chain.Reverse();
            _chain[k] = [.. chain];
            if (k == Root)
            {
                _end[k] = Clear;
                continue;
            }
            _start[k] = Clear;
            foreach (var step in chain[..^1])
                _start[k] += kinds[step].Ring;
            _end[k] = _start[k] + kinds[k].Ring;
        }
        _children = new int[n][];
        for (var k = 0; k < n; k++)
            _children[k] = [.. Enumerable.Range(0, n).Where(child => _parent[child] == k)];
        _shared = new double[n, n];
        for (var a = 0; a < n; a++)
            for (var b = 0; b < n; b++)
            {
                var last = Root;
                for (var i = 0; i < Math.Min(_chain[a].Length, _chain[b].Length) && _chain[a][i] == _chain[b][i]; i++)
                    last = _chain[a][i];
                _shared[a, b] = Full(last);
            }
    }

    /// <summary>The clear sky.</summary>
    public int Root { get; }

    /// <summary>The steps from the lightest up to <paramref name="kind"/>, the clear sky left out.</summary>
    public ReadOnlySpan<int> Chain(int kind) => _chain[kind];

    /// <summary>The step below <paramref name="kind"/>, −1 for the clear sky.</summary>
    public int Parent(int kind) => _parent[kind];

    /// <summary>Where <paramref name="kind"/> begins on its way.</summary>
    public double Start(int kind) => _start[kind];

    /// <summary>Where the next step after <paramref name="kind"/> begins.</summary>
    public double End(int kind) => _end[kind];

    /// <summary>The level of <paramref name="kind"/> at full strength, the middle of its step (0 for the clear sky).</summary>
    public double Full(int kind) => kind == Root ? 0 : (_start[kind] + _end[kind]) / 2;

    /// <summary>The clear sky with nothing in it.</summary>
    public WeatherPoint Nothing => new(Root, 0);

    /// <summary>The kind that shows at a point.</summary>
    public int Shown(WeatherPoint point)
    {
        if (point.Level < Clear)
            return Root;
        foreach (var step in _chain[point.Kind])
            if (point.Level < _end[step])
                return step;
        return point.Kind;
    }

    /// <summary>How far a point has come up its step, 1 from the middle on; 0 for the clear sky.</summary>
    public double Intensity(WeatherPoint point)
    {
        var shown = Shown(point);
        return shown == Root ? 0 : Math.Min(1, (point.Level - _start[shown]) / (Full(shown) - _start[shown]));
    }

    /// <summary>How far the ways to two kinds are the same: to the middle of the last step they have in common.</summary>
    public double Shared(int a, int b) => _shared[a, b];

    /// <summary>Whether a point has come as far as <paramref name="step"/> on a way that leads through it.</summary>
    public bool Reaches(WeatherPoint point, int step) => point.Level >= _start[step] && _chain[point.Kind].Contains(step);

    /// <summary>
    /// What several fronts over one place come to, by how strong each is there. Of those on one way the furthest shows. Of
    /// two on different ways the stronger shows: whole while the other has at most seven tenths of its strength, then less,
    /// and where they are as strong as each other both are back at the step they have in common, so nothing jumps where one
    /// overtakes the other.
    /// <paramref name="winner"/> is the shown one's index (the first of equals), −1 for none.
    /// </summary>
    public WeatherPoint Together(ReadOnlySpan<WeatherPoint> points, ReadOnlySpan<double> strengths, out int winner)
    {
        // Of two on different ways the weaker is held within the common steps, so all that is left lies on one way.
        winner = -1;
        var furthest = Nothing;
        for (var i = 0; i < points.Length; i++)
        {
            var (kind, level) = points[i];
            var most = Math.Min(Full(kind), level);
            level = most;
            for (var j = 0; j < points.Length; j++)
            {
                var shared = _shared[kind, points[j].Kind];
                if (most > shared && shared < Full(points[j].Kind))
                    level = Math.Min(level, shared + (most - shared) * Math.Max(0, (strengths[i] - strengths[j]) / (Against * strengths[i])));
            }
            if (level > furthest.Level)
                (furthest, winner) = (new(kind, level), i);
        }
        return furthest;
    }

    /// <summary>
    /// One layer over another. As far as the two go the same way, the further one counts; past that the upper one alone
    /// shows, and while it is still within the common step (the clear sky, mostly) the lower one first gives way to it, back
    /// to where the ways part, then the upper one goes on.
    /// </summary>
    public WeatherPoint Over(WeatherPoint upper, WeatherPoint lower)
    {
        var common = _shared[upper.Kind, lower.Kind];
        if (upper.Level <= common)
            return upper.Level >= lower.Level ? upper : lower;
        // A lower one within what they share has nothing to give way with: the upper one shows at once.
        var into = upper.Level - common;
        var gone = Math.Min((EndOfCommon(upper.Kind, common) - common) / 2, lower.Level - common);
        return into < gone ? lower with { Level = common + (lower.Level - common) * (1 - into / gone) }
            : into < 2 * gone ? upper with { Level = common + (into - gone) * 2 }
            : upper;
    }

    /// <summary>Where the step ends whose middle is <paramref name="middle"/> on the way to <paramref name="kind"/>.</summary>
    double EndOfCommon(int kind, double middle)
    {
        if (middle > 0)
            foreach (var step in _chain[kind])
                if (Full(step) == middle)
                    return _end[step];
        return Clear;
    }

    /// <summary>
    /// The mean of points on the tree by their weights (which sum to 1): the point whose squared distances along the tree
    /// weigh least. It moves without a jump as the weights and the points do, so climates blend over a border (GM4-P26).
    /// </summary>
    public WeatherPoint Mean(ReadOnlySpan<WeatherPoint> points, ReadOnlySpan<double> weights)
    {
        var node = Root;
        while (true)
        {
            // At most one way pulls; its pull falls by 1 for each unit walked, the weights summing to 1.
            var level = Full(node);
            var next = -1;
            double pull = 0;
            foreach (var child in _children[node])
                if ((pull = Pull(child, level, points, weights)) > 0)
                {
                    next = child;
                    break;
                }
            if (next < 0)
                return new(node, level);
            if (level + pull <= Full(next))
                return new(next, level + pull);
            node = next;
        }
    }

    /// <summary>How strongly the points draw one standing at <paramref name="level"/> further along the way to <paramref name="along"/>, the next step.</summary>
    double Pull(int along, double level, ReadOnlySpan<WeatherPoint> points, ReadOnlySpan<double> weights)
    {
        double pull = 0;
        for (var i = 0; i < points.Length; i++)
        {
            var point = points[i];
            var shared = _shared[along, point.Kind];
            if (point.Level > level && shared > level)
                pull += weights[i] * (point.Level - level);
            else
                pull -= weights[i] * (level + point.Level - 2 * Math.Min(Math.Min(level, point.Level), shared));
        }
        return pull;
    }
}
