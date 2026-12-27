using Statventure.Records;

namespace Statventure.Game.Data.World;

// The small forms the world's records share: a point, an oval, a band of levels, and the shapes a zone is made of.

/// <summary>A point (record <c>world.point</c>), x east and y south, in the units its field says.</summary>
[Record("world.point", 1)]
[Help("A point: x to the east, y to the south.")]
public readonly record struct WorldPoint(
    [property: Field(1), Help("How far east.")] double X,
    [property: Field(2), Help("How far south.")] double Y)
{
    /// <summary>The distance to <paramref name="other"/>, as the old game's <c>Math.hypot</c> of small whole numbers' squares (the checks' use; the rules have their own).</summary>
    internal double DistanceTo(WorldPoint other) => Math.Sqrt((X - other.X) * (X - other.X) + (Y - other.Y) * (Y - other.Y));

    internal bool IsFinite => double.IsFinite(X) && double.IsFinite(Y);
}

/// <summary>An oval (record <c>world.oval</c>): its middle and its half width and height; its edge belongs to it.</summary>
[Record("world.oval", 1)]
[Help("An oval: its middle and how far it reaches from there.")]
public sealed record WorldOval
{
    [Field(1)] [Help("The oval's middle.")] public required WorldPoint At { get; init; }
    [Field(2)] [Help("How far it reaches east and west of its middle.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Rx { get; init; }
    [Field(3)] [Help("How far it reaches north and south of its middle.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Ry { get; init; }

    /// <summary>Whether <paramref name="point"/> is in it (the old <c>insideEllipse</c>).</summary>
    public bool Holds(WorldPoint point) => Holds(point, At, Rx, Ry);

    internal static bool Holds(WorldPoint point, WorldPoint at, double rx, double ry)
    {
        double dx = (point.X - at.X) / rx, dy = (point.Y - at.Y) / ry;
        return dx * dx + dy * dy <= 1;
    }
}

/// <summary>A band of levels (record <c>world.levels</c>; the old <c>levelRange</c> and the encounter profiles' <c>minimum</c> and <c>maximum</c>).</summary>
[Record("world.levels", 1)]
[Help("The levels of the enemies met here, from the lowest to the highest.")]
public sealed record WorldLevels(
    [property: Field(1), Help("The lowest level."), Limits(1, double.PositiveInfinity)] int Minimum,
    [property: Field(2), Help("The highest level."), Limits(1, double.PositiveInfinity)] int Maximum)
{
    [Check]
    static void InOrder(WorldLevels levels, CheckContext check)
    {
        if (levels.Maximum < levels.Minimum)
            check.Report(RecordPath.Root.Field(nameof(Maximum)), $"the highest level ({levels.Maximum}) is below the lowest ({levels.Minimum})");
    }
}

/// <summary>
/// A part of a region a zone covers (record union <c>world.shape</c>), in the region's own units, its edges included. A
/// shape may have a name of its own (Foxglove Copse) that the map's location line says instead of the zone's.
/// </summary>
[Record("world.shape", 1)]
[Help("A part of the region the zone covers: an oval, a box, or the region's rivers.")]
[Subtype(1, typeof(WorldShape.Ellipse))]
[Subtype(2, typeof(WorldShape.Box))]
[Subtype(3, typeof(WorldShape.River))]
public abstract record WorldShape
{
    WorldShape() { }

    /// <summary>The place's own name on the location line, or null.</summary>
    public abstract string? PlaceName { get; init; }

    /// <summary>Whether the shape holds <paramref name="point"/>, <paramref name="onRiver"/> saying whether a river is there.</summary>
    public abstract bool Holds(WorldPoint point, bool onRiver);

    /// <summary>An oval.</summary>
    [Record("world.ellipse", 1)]
    [Help("An oval.")]
    public sealed record Ellipse : WorldShape
    {
        [Field(1)] [Help("The oval's middle.")] public required WorldPoint At { get; init; }
        [Field(2)] [Help("How far it reaches east and west of its middle.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Rx { get; init; }
        [Field(3)] [Help("How far it reaches north and south of its middle.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Ry { get; init; }
        [Field(4)] [Help("The place's own name, which the map's location line shows instead of the zone's (not set: the zone's).")] public override string? PlaceName { get; init; }

        public override bool Holds(WorldPoint point, bool onRiver) => WorldOval.Holds(point, At, Rx, Ry);
    }

    /// <summary>A box; an edge that isn't set lies open.</summary>
    [Record("world.box", 1)]
    [Help("A box. An edge that isn't set is open: the box goes on past the region's border there.")]
    public sealed record Box : WorldShape
    {
        [Field(1)] [Help("Its western edge (not set: open).")] public double? Left { get; init; }
        [Field(2)] [Help("Its northern edge (not set: open).")] public double? Top { get; init; }
        [Field(3)] [Help("Its eastern edge (not set: open).")] public double? Right { get; init; }
        [Field(4)] [Help("Its southern edge (not set: open).")] public double? Bottom { get; init; }
        [Field(5)] [Help("The place's own name, which the map's location line shows instead of the zone's (not set: the zone's).")] public override string? PlaceName { get; init; }

        public override bool Holds(WorldPoint point, bool onRiver) =>
            !(point.X < Left) && !(point.Y < Top) && !(point.X > Right) && !(point.Y > Bottom);

        [Check]
        static void EdgesInOrder(Box box, CheckContext check)
        {
            if (box.Right <= box.Left)
                check.Report(RecordPath.Root.Field(nameof(Right)), "the eastern edge isn't east of the western one");
            if (box.Bottom <= box.Top)
                check.Report(RecordPath.Root.Field(nameof(Bottom)), "the southern edge isn't south of the northern one");
            if (box is { Left: null, Top: null, Right: null, Bottom: null })
                check.Report("a box with no edge holds everything: a zone that takes the rest of its region has no shapes");
        }
    }

    /// <summary>Wherever a river of the region is near enough (<see cref="WorldRegion.RiverReach"/>).</summary>
    [Record("world.on-river", 1)]
    [Help("Wherever one of the region's rivers runs.")]
    public sealed record River : WorldShape
    {
        [Field(1)] [Help("The place's own name, which the map's location line shows instead of the zone's (not set: the zone's).")] public override string? PlaceName { get; init; }

        public override bool Holds(WorldPoint point, bool onRiver) => onRiver;
    }
}
