using Statventure.Records;
using Statventure.Render3D;

namespace Statventure.Game.Data.World;

/// <summary>
/// A thing that stands on the map (record <c>world.model</c>, the kind at <c>world/models</c>; GM4 step C7), by the name the
/// regions' scatter, features and places say (tree-broad, lighthouse, castle-city): the models of its shapes, each at its
/// levels from near to far, and what the ground has to know of it. A model stands upright, its foot at its origin and its
/// front to the south, in a region's units (1.4 of the continent's); how it is leaned and drawn is the map's. Version 2
/// (GM4 step D4) adds how it stands.
/// </summary>
[Kind("Map model", WorldNames.ModelsFolder)]
[Help("A thing that stands on the map: a tree, a town, a lighthouse. A region names it where it is strewn or set down.")]
[Record("world.model", 2)]
public sealed record WorldModel
{
    [Field(1)] [Help("Its name, for the makers of the world.")] public required string Name { get; init; }
    [Field(2)] [Help("Its shapes. Of a thing with several, each place on the map has one of them.")] public required IReadOnlyList<WorldModelShape> Shapes { get; init; }

    /// <summary>Where the ground is open under it (a pit, a chasm); null: nowhere.</summary>
    [Field(3)] [Help("Where the ground is open under it, for a pit or a chasm (not set: nowhere).")] public WorldOpening? Opening { get; init; }

    /// <summary>How far apart its copies stand where it is a piece laid again and again (a causeway's, a drowned quarter's); null: it isn't one.</summary>
    [Field(4)] [Help("For a piece that is laid again and again, such as a causeway: how far apart its copies stand (not set: it stands alone).")] public WorldModelTile? Tile { get; init; }

    /// <summary>How it stands on the map; null: anywhere, any way round, all year, seen from however far (<see cref="WorldStance.Plain"/>).</summary>
    [Field(5)] [Help("How it stands on the map: how much room it takes, which way it may turn, in which seasons it is there, from how near it is seen (not set: in no way of its own).")] public WorldStance? Stance { get; init; }

    /// <summary>Version 1 (GM4 step C7): nothing of how it stands.</summary>
    [Record("world.model", 1)]
    public sealed record V1
    {
        [Field(1)] public required string Name { get; init; }
        [Field(2)] public required IReadOnlyList<WorldModelShape> Shapes { get; init; }
        [Field(3)] public WorldOpening? Opening { get; init; }
        [Field(4)] public WorldModelTile? Tile { get; init; }

        public WorldModel Upgrade() => new() { Name = Name, Shapes = Shapes, Opening = Opening, Tile = Tile };
    }

    [Check]
    static void HasShapes(WorldModel model, CheckContext check)
    {
        WorldNames.CheckName(model.Name, check);
        if (model.Shapes.Count == 0)
            check.Report(RecordPath.Root.Field(nameof(Shapes)), "it has no shape: name its models");
    }
}

/// <summary>A shape of a thing on the map (record <c>world.model-shape</c>): its models from near to far.</summary>
[Record("world.model-shape", 1)]
[Help("A shape: its models, from the one seen from near to the one seen from afar.")]
public sealed record WorldModelShape
{
    /// <summary>The models by level; past the last the last is drawn (<see cref="At"/>), so a mod may bring one alone.</summary>
    [Field(1)] [Help("The models (models/map/…), the one for near first, each next one simpler and for farther away. The last is used from there on: one alone is used at every distance.")]
    [References(typeof(ModelData), Folder = "models", Rule = typeof(PathNames))]
    public required IReadOnlyList<string> Levels { get; init; }

    /// <summary>The model at a level, 0 the nearest.</summary>
    public string At(int level) => Levels[Math.Min(level, Levels.Count - 1)];

    [Check]
    static void HasLevels(WorldModelShape shape, CheckContext check)
    {
        if (shape.Levels.Count == 0)
            check.Report(RecordPath.Root.Field(nameof(Levels)), "it has no model");
    }
}

/// <summary>How far apart the copies of a piece stand (record <c>world.model-tile</c>), in the region's units, before the piece is turned.</summary>
[Record("world.model-tile", 1)]
[Help("How far apart the copies of a piece are laid, in the region's units.")]
public sealed record WorldModelTile
{
    [Field(1)] [Help("From west to east.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Across { get; init; }
    [Field(2)] [Help("From north to south (not set: it is laid in one row).")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public double? Down { get; init; }
}

/// <summary>
/// Where the ground is open under a model (record union <c>world.opening</c>), round the model's origin in its own units, x
/// east and y south, its edge included: the ground is left out there, so that the model's pit is seen. The game's are the
/// ones the approved pictures cut (GM4-68 to GM4-70).
/// </summary>
[Record("world.opening", 1)]
[Help("Where the ground is open under the model: round, or along a chasm.")]
[Subtype(1, typeof(WorldOpening.Round))]
[Subtype(2, typeof(WorldOpening.Chasm))]
public abstract record WorldOpening
{
    WorldOpening() { }

    /// <summary>Whether the ground is open at a point, from the model's origin in its units, under its model of a level (0 the nearest).</summary>
    public abstract bool Holds(WorldPoint point, int level = 0);

    /// <summary>A round one, flattened from north to south.</summary>
    [Record("world.opening-round", 1)]
    [Help("A round opening.")]
    public sealed record Round : WorldOpening
    {
        [Field(1)] [Help("How far it reaches east and west, in the model's units.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Radius { get; init; }
        [Field(2)] [Help("How far it reaches north and south, against east and west (1: a circle).")] [Limits(0, 10, MinExclusive = true)] public double Squash { get; init; } = 1;

        public override bool Holds(WorldPoint point, int level = 0) => WorldOval.Holds(point, default, Radius, Radius * Squash);
    }

    /// <summary>A chasm along a line from west to east, as wide to the north and to the south as each of its points says, evenly between two.</summary>
    [Record("world.opening-chasm", 1)]
    [Help("An opening along a line from west to east.")]
    public sealed record Chasm : WorldOpening
    {
        [Field(1)] [Help("The line's points from west to east, each with how far the ground is open on both sides.")] public required IReadOnlyList<WorldChasmPoint> Points { get; init; }

        /// <summary>Of how many points a level's simpler model keeps one: its edge runs straight between those, and the ground opens with it. Past the last level its number holds on.</summary>
        [Field(2)] [Help("Which of the points the model of each level keeps, from near to far: every so many, the first always (nothing listed: all, at every level).")] [Limits(1, double.PositiveInfinity)] public IReadOnlyList<int> Every { get; init; } = [];

        public override bool Holds(WorldPoint point, int level = 0)
        {
            var step = Every.Count == 0 ? 1 : Every[Math.Min(level, Every.Count - 1)];
            for (var i = step; i < Points.Count; i += step)
            {
                WorldChasmPoint a = Points[i - step], b = Points[i];
                if (!(point.X >= a.At.X && point.X <= b.At.X))
                    continue;
                var t = (point.X - a.At.X) / (b.At.X - a.At.X);
                double Between(double from, double to) => from + (to - from) * t;
                var south = point.Y - Between(a.At.Y, b.At.Y);
                return -Between(a.North, b.North) <= south && south <= Between(a.South, b.South);
            }
            return false;
        }

        [Check]
        static void GoesEast(Chasm chasm, CheckContext check)
        {
            var at = RecordPath.Root.Field(nameof(Points));
            if (chasm.Points.Count < 2)
                check.Report(at, "a chasm needs two points at least");
            for (var i = 1; i < chasm.Points.Count; i++)
                if (!(chasm.Points[i].At.X > chasm.Points[i - 1].At.X))
                    check.Report(at.Index(i).Field(nameof(WorldChasmPoint.At)), "it isn't east of the point before it: the line goes from west to east");
            for (var i = 0; i < chasm.Every.Count; i++)
                if (chasm.Every[i] > 0 && chasm.Points.Count > 1 && (chasm.Points.Count - 1) % chasm.Every[i] != 0)
                    check.Report(RecordPath.Root.Field(nameof(Every)).Index(i), $"every {chasm.Every[i]} of {chasm.Points.Count} points leaves the last one out: the chasm would end before it");
        }
    }
}

/// <summary>A point of a chasm's line (record <c>world.chasm-point</c>): how far the ground is open to its north and its south.</summary>
[Record("world.chasm-point", 1)]
[Help("A point of the chasm's line, and how far the ground is open on both sides of it.")]
public sealed record WorldChasmPoint
{
    [Field(1)] [Help("Where, from the model's middle, in its units.")] public required WorldPoint At { get; init; }
    [Field(2)] [Help("How far the ground is open to the north of it.")] [Limits(0, double.PositiveInfinity)] public double North { get; init; }
    [Field(3)] [Help("How far the ground is open to the south of it.")] [Limits(0, double.PositiveInfinity)] public double South { get; init; }
}
