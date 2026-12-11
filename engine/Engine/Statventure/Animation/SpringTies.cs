namespace Statventure.Animation;

/// <summary>
/// A garment's tied chains (GM3-P66, the user's Q44, 2026-12-11; Docs/Animation.md, "Spring bones", "Ties"): beyond VRM,
/// each tied pair's links at the same place down (joint i's tail of each) are kept within their distance at rest and
/// <see cref="Slack"/> of it, so a knee pushing one chain out lifts the cloth between it and its neighbour instead of
/// parting the two. The chains step together a joint at a time (<see cref="SpringSolver.Begin"/>): each one's joint i
/// advanced as VRM steps it; then the ties held at it (<see cref="Tie"/>): the tails their colliders pushed out lead, and
/// the lift goes out from them through the ties, each neighbour too far from a leader brought to it and leading in turn;
/// then, in at most <see cref="Rounds"/> rounds, any pair still too far moved toward each other (a leader staying, two
/// alike sharing the move); each moved tail held again as the step holds it (its length, its limit, its colliders, the
/// last pass); then joint i of each settled. A pair within the slack is never moved: chains whose ties never stretch step
/// the same bits as untied. Only + − × ÷ and √.
/// </summary>
public sealed class SpringTies
{
    /// <summary>
    /// How much farther apart than at rest two tied links may be (a share of their rest distance; GM3-P66): what the cloth
    /// between two chains gives.
    /// </summary>
    public const double Slack = 0.15;

    /// <summary>
    /// The most rounds of moving the pairs still too far apart (after the lift) and holding the moved tails again, a joint
    /// (GM3-P66): one; three held the kicked garments little nearer (the skirt 1.83 times its rest apart against 1.95, the
    /// cape 3.29 against 3.23) at nearly twice the cost at the kick, and looked the same.
    /// </summary>
    public const int Rounds = 1;

    readonly SpringSolver[] _solvers;
    readonly (int A, int B)[] _pairs;
    readonly (int Pair, int Other)[][] _neighbours;
    readonly double[][] _rest;
    readonly DVector3[] _next;
    readonly bool[] _moved;
    readonly bool[] _leads;
    readonly int[] _queue;

    /// <summary>
    /// The chains of <paramref name="solvers"/> tied in <paramref name="pairs"/> (indices into it, each pair once): an
    /// <see cref="ArgumentException"/> unless every pair is two of them, of the same number of joints. Their rest distances
    /// are taken by <see cref="MeasureRest"/>.
    /// </summary>
    public SpringTies(IReadOnlyList<SpringSolver> solvers, IReadOnlyList<(int A, int B)> pairs)
    {
        _solvers = [.. solvers];
        _pairs = [.. pairs];
        if (_solvers.Length == 0)
            throw new ArgumentException("no chain to tie");
        var count = _solvers[0].Count;
        if (_solvers.Any(s => s.Count != count))
            throw new ArgumentException("tied chains have the same number of joints");
        foreach (var (a, b) in _pairs)
            if (a < 0 || b < 0 || a >= _solvers.Length || b >= _solvers.Length || a == b)
                throw new ArgumentException($"the tie ({a}, {b}) isn't two of the chains");
        if (_pairs.Select(p => (Math.Min(p.A, p.B), Math.Max(p.A, p.B))).Distinct().Count() != _pairs.Length)
            throw new ArgumentException("two chains tied twice");
        _neighbours = [.. Enumerable.Range(0, _solvers.Length).Select(c =>
            _pairs.Select((p, i) => (Pair: i, p.A, p.B)).Where(p => p.A == c || p.B == c).Select(p => (p.Pair, p.A == c ? p.B : p.A)).ToArray())];
        _rest = [.. _pairs.Select(_ => new double[count])];
        _next = new DVector3[_solvers.Length];
        _moved = new bool[_solvers.Length];
        _leads = new bool[_solvers.Length];
        _queue = new int[_solvers.Length];
    }

    /// <summary>Whether the ties hold (on for every use; off only to show what they change: the chains then step as untied).</summary>
    public bool On { get; set; } = true;

    public IReadOnlyList<SpringSolver> Solvers => _solvers;

    public IReadOnlyList<(int A, int B)> Pairs => _pairs;

    /// <summary>The distance at rest between pair <paramref name="pair"/>'s links at joint <paramref name="joint"/>.</summary>
    public double RestDistance(int pair, int joint) => _rest[pair][joint];

    /// <summary>Each pair's links' distances now taken as their rest's (the solvers just reset at the rest pose, GM3-P61).</summary>
    public void MeasureRest()
    {
        for (var p = 0; p < _pairs.Length; p++)
            for (var j = 0; j < _rest[p].Length; j++)
                _rest[p][j] = (_solvers[_pairs[p].B].Tail(j) - _solvers[_pairs[p].A].Tail(j)).Length;
    }

    /// <summary>Takes the rest distances of <paramref name="other"/>, the same chains tied the same way.</summary>
    public void CopyRestFrom(SpringTies other)
    {
        if (other._pairs.Length != _pairs.Length || other._solvers.Length != _solvers.Length)
            throw new ArgumentException("the ties differ");
        for (var p = 0; p < _pairs.Length; p++)
            Array.Copy(other._rest[p], _rest[p], _rest[p].Length);
    }

    /// <summary>The most two tied links are apart now against their rest (1 at rest; the ties keep it within 1 + <see cref="Slack"/>, a collider allowing).</summary>
    public double Stretch()
    {
        var most = 0.0;
        for (var p = 0; p < _pairs.Length; p++)
            for (var j = 0; j < _rest[p].Length; j++)
                if (_rest[p][j] > 0)
                    most = Math.Max(most, (_solvers[_pairs[p].B].Tail(j) - _solvers[_pairs[p].A].Tail(j)).Length / _rest[p][j]);
        return most;
    }

    /// <summary>One step (or part of one, <see cref="SpringSolver.Step(ReadOnlySpan{DAffine}, double, int)"/>) of every chain, a joint at a time across them, the ties held at each.</summary>
    public void Step(ReadOnlySpan<DAffine> slots, double seconds, int parts)
    {
        foreach (var solver in _solvers)
            solver.Begin(slots, parts);
        for (var j = 0; j < _solvers[0].Count; j++)
        {
            for (var c = 0; c < _solvers.Length; c++)
                _next[c] = _solvers[c].Advance(j, slots, seconds, parts);
            if (On)
                Tie(j, slots);
            for (var c = 0; c < _solvers.Length; c++)
                _solvers[c].Settle(j, _next[c]);
        }
    }

    /// <summary>
    /// The pairs' links at joint <paramref name="j"/> brought within their rest distance and the slack (<see cref="SpringTies"/>):
    /// the lift from the pushed tails, then the rounds.
    /// </summary>
    void Tie(int j, ReadOnlySpan<DAffine> slots)
    {
        // The lift: the tails pushed out lead; a neighbour too far from a leader comes to it (the whole move its own),
        // held again, and leads in turn; breadth first from the leaders in the chains' order.
        var (head, end) = (0, 0);
        for (var c = 0; c < _solvers.Length; c++)
        {
            _leads[c] = _solvers[c].Pushed(j);
            if (_leads[c])
                _queue[end++] = c;
        }
        while (head < end)
        {
            var c = _queue[head++];
            foreach (var (p, o) in _neighbours[c])
            {
                if (_leads[o] || !TooFar(p, j, c, o, out var move))
                    continue;
                _next[o] = _solvers[o].Hold(j, slots, _next[o] - move);
                _leads[o] = true;
                _queue[end++] = o;
            }
        }
        // The rounds: a pair still too far moved toward each other, a leader staying where it is, two alike halving the move.
        for (var round = 0; round < Rounds; round++)
        {
            Array.Clear(_moved);
            var any = false;
            for (var p = 0; p < _pairs.Length; p++)
            {
                var (a, b) = _pairs[p];
                if (!TooFar(p, j, a, b, out var move))
                    continue;
                // The share of the move a takes: none when only a leads, all when only b does, else half.
                var share = _leads[a] == _leads[b] ? 0.5 : _leads[a] ? 0 : 1;
                if (share > 0)
                {
                    _next[a] += move * share;
                    _moved[a] = true;
                }
                if (share < 1)
                {
                    _next[b] -= move * (1 - share);
                    _moved[b] = true;
                }
                any = true;
            }
            if (!any)
                return;
            for (var c = 0; c < _solvers.Length; c++)
                if (_moved[c])
                    _next[c] = _solvers[c].Hold(j, slots, _next[c]);
        }
    }

    /// <summary>
    /// Whether pair <paramref name="p"/>'s tails at joint <paramref name="j"/> (<paramref name="a"/>'s, <paramref name="b"/>'s,
    /// as placed now) are farther apart than their rest distance and the slack; if so, <paramref name="move"/> is the way
    /// from a toward b that brings them to it.
    /// </summary>
    bool TooFar(int p, int j, int a, int b, out DVector3 move)
    {
        var apart = _next[b] - _next[a];
        var distance = apart.Length;
        var most = _rest[p][j] * (1 + Slack);
        move = distance > most ? apart * ((distance - most) / distance) : default;
        return distance > most;
    }
}
