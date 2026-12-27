using Statventure.Audio;
using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// A road or a river (record <c>world.path</c>), in its region's own units: a start and pieces, each going on from where the
/// one before it ended, so a path has no gaps (the old modules' <c>join</c>). <see cref="Points"/> gives the points the old
/// modules made, to the last bit.
/// </summary>
[Record("world.path", 1)]
[Help("A road or a river: where it starts, and the pieces it goes on by.")]
public sealed record WorldPath
{
    [Field(1)] [Help("Its name as players read it. A river needs one (\"Crossing River Aster\"); a road's isn't shown.")] public string Name { get; init; } = "";
    [Field(2)] [Help("Where it starts.")] public required WorldPoint Start { get; init; }
    [Field(3)] [Help("Its pieces in order, each going on from the end of the one before.")] public required IReadOnlyList<WorldPathPiece> Pieces { get; init; }
    [Field(4)] [Help("How far to each side of its middle a road over water carries dry ground: a bridge (0: no bridge, it can't cross a lake).")]
    [Limits(0, double.PositiveInfinity)]
    public double Bridge { get; init; }

    /// <summary>The path's points in order: the start, then each piece's (the joints once).</summary>
    public IReadOnlyList<WorldPoint> Points()
    {
        var points = new List<WorldPoint> { Start };
        foreach (var piece in Pieces)
            piece.AddTo(points);
        return points;
    }

    [Check]
    static void GoesSomewhere(WorldPath path, CheckContext check)
    {
        if (path.Pieces.Count == 0)
            check.Report(RecordPath.Root.Field(nameof(Pieces)), "the path has no pieces: it needs at least one");
    }
}

/// <summary>
/// A piece of a path (record union <c>world.path-piece</c>), from the end of the one before: a straight line, a curve with one
/// or two control points in a number of steps, or the points themselves. Point k of n is the old game's formula at k / n,
/// its powers V8's (<see cref="JsMath.Pow"/>).
/// </summary>
[Record("world.path-piece", 1)]
[Help("A piece of a road or river: a straight line, a curve, or a list of points.")]
[Subtype(1, typeof(WorldPathPiece.Line))]
[Subtype(2, typeof(WorldPathPiece.Quadratic))]
[Subtype(3, typeof(WorldPathPiece.Cubic))]
[Subtype(4, typeof(WorldPathPiece.Through))]
public abstract record WorldPathPiece
{
    /// <summary>The most steps a piece may have: past this a path costs more than it can show.</summary>
    const int MostSteps = 1000;

    WorldPathPiece() { }

    /// <summary>Adds the piece's points after the last one there (its own start).</summary>
    internal abstract void AddTo(List<WorldPoint> points);

    /// <summary>A straight line (the old <c>line</c>).</summary>
    [Record("world.path-line", 1)]
    [Help("A straight line.")]
    public sealed record Line : WorldPathPiece
    {
        [Field(1)] [Help("Where it ends.")] public required WorldPoint To { get; init; }
        [Field(2)] [Help("How many steps it is cut into.")] [Limits(1, MostSteps)] public int Steps { get; init; } = 12;

        internal override void AddTo(List<WorldPoint> points)
        {
            var from = points[^1];
            for (var i = 1; i <= Steps; i++)
                points.Add(new(from.X + (To.X - from.X) * i / Steps, from.Y + (To.Y - from.Y) * i / Steps));
        }
    }

    /// <summary>A curve with one control point (the old <c>quadratic</c>).</summary>
    [Record("world.path-quadratic", 1)]
    [Help("A curve that bends toward one point.")]
    public sealed record Quadratic : WorldPathPiece
    {
        [Field(1)] [Help("The point it bends toward.")] public required WorldPoint Control { get; init; }
        [Field(2)] [Help("Where it ends.")] public required WorldPoint To { get; init; }
        [Field(3)] [Help("How many steps it is cut into.")] [Limits(1, MostSteps)] public int Steps { get; init; } = 28;

        internal override void AddTo(List<WorldPoint> points)
        {
            var from = points[^1];
            for (var i = 1; i <= Steps; i++)
            {
                double t = (double)i / Steps, u = 1 - t;
                points.Add(new(
                    u * u * from.X + 2 * u * t * Control.X + t * t * To.X,
                    u * u * from.Y + 2 * u * t * Control.Y + t * t * To.Y));
            }
        }
    }

    /// <summary>A curve with two control points (the old <c>cubic</c>).</summary>
    [Record("world.path-cubic", 1)]
    [Help("A curve that leaves toward one point and arrives from another.")]
    public sealed record Cubic : WorldPathPiece
    {
        [Field(1)] [Help("The point it leaves toward.")] public required WorldPoint First { get; init; }
        [Field(2)] [Help("The point it arrives from.")] public required WorldPoint Second { get; init; }
        [Field(3)] [Help("Where it ends.")] public required WorldPoint To { get; init; }
        [Field(4)] [Help("How many steps it is cut into.")] [Limits(1, MostSteps)] public int Steps { get; init; } = 42;

        internal override void AddTo(List<WorldPoint> points)
        {
            var from = points[^1];
            for (var i = 1; i <= Steps; i++)
            {
                double t = (double)i / Steps, u = 1 - t, uuu = JsMath.Pow(u, 3), ttt = JsMath.Pow(t, 3);
                points.Add(new(
                    uuu * from.X + 3 * u * u * t * First.X + 3 * u * t * t * Second.X + ttt * To.X,
                    uuu * from.Y + 3 * u * u * t * First.Y + 3 * u * t * t * Second.Y + ttt * To.Y));
            }
        }
    }

    /// <summary>Points as they are (Mirrormere's ring road, whose points come from sines .NET needn't give the same).</summary>
    [Record("world.path-points", 1)]
    [Help("Straight from point to point.")]
    public sealed record Through : WorldPathPiece
    {
        [Field(1)] [Help("The points it goes through, in order.")] public required IReadOnlyList<WorldPoint> Points { get; init; }

        internal override void AddTo(List<WorldPoint> points) => points.AddRange(Points);

        [Check]
        static void HasPoints(Through piece, CheckContext check)
        {
            if (piece.Points.Count == 0)
                check.Report(RecordPath.Root.Field(nameof(Points)), "the piece has no points: it needs at least one");
        }
    }
}
