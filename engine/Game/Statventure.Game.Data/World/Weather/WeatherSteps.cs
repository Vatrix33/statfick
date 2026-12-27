namespace Statventure.Game.Data.World.Weather;

/// <summary>
/// How heavy the weather is, as a place on the tree the kinds' easing makes: the clear sky is its root at depth 0, and the n-th step of a
/// kind's chain has its middle at the depth n and holds the depths from just above n − ½ up to n + ½; the last ends at its middle, where the
/// kind is whole. Two chains part in the middle of the last step they share, so that step always shows in between. What moves without
/// a jump on this tree never skips a step.
/// </summary>
readonly record struct WeatherSpot(int Kind, double Depth, WeatherCause Cause);

/// <summary>The kinds of weather and the tree their easing makes. Kinds go by their place in the list.</summary>
sealed class WeatherSteps
{
    const double Sliver = 1e-9;

    readonly WeatherKind[] _kinds;
    readonly int[] _depth, _rank, _step, _common;
    readonly int _width;

    /// <exception cref="ArgumentException">A name stands for no kind or for two, or an easing goes round in a circle.</exception>
    public WeatherSteps(IReadOnlyList<WeatherKind> kinds, string clear)
    {
        _kinds = [.. kinds];
        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < _kinds.Length; i++)
            if (!index.TryAdd(_kinds[i].Id, i))
                throw new ArgumentException($"two kinds of weather are called \"{_kinds[i].Id}\"");
        Index = index;
        Clear = Find(clear, "the clear sky");
        if (_kinds[Clear].EasesTo is not null)
            throw new ArgumentException($"the clear sky \"{clear}\" can't ease into anything");

        var chains = Enumerable.Range(0, _kinds.Length).Select(Chain).ToArray();
        _depth = [.. chains.Select(chain => chain.Length - 1)];
        _width = _depth.Max() + 1;
        _step = new int[_kinds.Length * _width];
        _common = new int[_kinds.Length * _kinds.Length];
        for (var i = 0; i < _kinds.Length; i++)
        {
            chains[i].CopyTo(_step, i * _width);
            for (var j = 0; j < _kinds.Length; j++)
                _common[i * _kinds.Length + j] = chains[i].Zip(chains[j]).TakeWhile(pair => pair.First == pair.Second).Count() - 1;
        }

        // Every kind above what it eases to, then by the numbers given, then by name: no two alike, so two weathers never cancel for good.
        _rank = new int[_kinds.Length];
        var next = 1;
        foreach (var i in Enumerable.Range(0, _kinds.Length).Where(i => i != Clear)
            .OrderBy(i => chains[i].Max(step => step == Clear ? int.MinValue : _kinds[step].Rank)).ThenBy(i => _depth[i])
            .ThenBy(i => _kinds[i].Order).ThenBy(i => _kinds[i].Id, StringComparer.Ordinal))
            _rank[i] = next++;
    }

    public IReadOnlyDictionary<string, int> Index { get; }

    /// <summary>The clear sky's place in the list.</summary>
    public int Clear { get; }

    public int Count => _kinds.Length;

    public WeatherKind this[int kind] => _kinds[kind];

    /// <summary>How many steps a kind's chain has.</summary>
    public int Depth(int kind) => _depth[kind];

    /// <summary>The <paramref name="n"/>-th step of a kind's chain (0: the clear sky).</summary>
    public int Step(int kind, int n) => _step[kind * _width + n];

    /// <summary>Which step of its chain a spot lies on, 0 for the clear sky. A spot at a step's very end stays on it when the last digits of a sum lift it a little.</summary>
    public static int NumberAt(in WeatherSpot spot) => Math.Max(0, (int)Math.Ceiling(spot.Depth - 0.5 - Sliver));

    /// <summary>How far a spot has come up the step it lies on: 1 from the step's middle on.</summary>
    public static double IntensityAt(in WeatherSpot spot, int number) => Math.Min(1, 2 * (spot.Depth - (number - 0.5)));

    /// <summary>How many steps two kinds' chains share.</summary>
    public int Common(int a, int b) => _common[a * _kinds.Length + b];

    /// <summary>A kind at its full strength.</summary>
    public WeatherSpot Full(int kind, WeatherCause cause) => new(kind, _depth[kind], cause);

    /// <summary>
    /// How far one spot leads another whose chain parts from its own, 0 when it doesn't, half a step at most: the depth the one could lose
    /// and the other gain before the other's step ranked above the one's (within the step they share the deeper leads). It never
    /// changes faster than the depths do, and is the same by whatever kind on its chain a spot is called: one that isn't past the
    /// middle of its step is half a step or more from the next, whichever that is, or from none.
    /// </summary>
    public double Lead(in WeatherSpot a, in WeatherSpot b)
    {
        double lead = 0, own = a.Depth, others = b.Depth;
        int n = NumberAt(a), k = NumberAt(b), shared = Common(a.Kind, b.Kind);
        while (lead < 0.5 && (n > shared || k > shared))
        {
            if (_rank[Step(a.Kind, n)] < _rank[Step(b.Kind, k)])
                return lead;
            double down = own - (n - 0.5), up = k + 0.5 - others, way = Math.Min(down, up);
            lead += way;
            own -= way;
            others += way;
            if (down <= up)
                n--;
            if (up <= down && ++k > _depth[b.Kind])
                return 0.5;
        }
        return Math.Min(0.5, lead + Math.Max(0, (own - others) / 2));
    }

    /// <summary>The way between two spots along the tree, in steps.</summary>
    public double Distance(in WeatherSpot a, in WeatherSpot b) => a.Depth + b.Depth - 2 * Meeting(a, b);

    /// <summary>The spot <paramref name="way"/> steps from <paramref name="a"/> on the way to <paramref name="b"/>.</summary>
    public WeatherSpot Toward(in WeatherSpot a, in WeatherSpot b, double way)
    {
        var meeting = Meeting(a, b);
        var down = a.Depth - meeting;
        return way <= down ? a with { Depth = a.Depth - way } : b with { Depth = Math.Min(b.Depth, meeting + (way - down)) };
    }

    /// <summary>The depth at which the ways of two spots to the clear sky meet.</summary>
    double Meeting(in WeatherSpot a, in WeatherSpot b) => Math.Min(Common(a.Kind, b.Kind), Math.Min(a.Depth, b.Depth));

    /// <exception cref="ArgumentException">There is no such kind.</exception>
    public int Find(string id, string where) =>
        Index.TryGetValue(id, out var kind) ? kind : throw new ArgumentException($"{where}: there is no weather \"{id}\"");

    int[] Chain(int kind)
    {
        var chain = new List<int>();
        for (int? at = kind; at is { } step; at = step == Clear ? null : _kinds[step].EasesTo is { } id ? Find(id, $"what \"{_kinds[step].Id}\" eases into") : Clear)
        {
            if (chain.Contains(step))
                throw new ArgumentException($"the weather \"{_kinds[kind].Id}\" eases in a circle");
            chain.Add(step);
        }
        chain.Reverse();
        return [.. chain];
    }
}
