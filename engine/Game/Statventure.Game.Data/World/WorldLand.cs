using System.Text.Json;
using Brutal.StbApi;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// Land (record <c>world.land</c>, the kind at <c>world/land</c>; the old <c>continent-shape.js</c>): a grid of points every
/// <see cref="Step"/> continent units from (<see cref="X0"/>, <see cref="Y0"/>), row by row, each a byte: above
/// <see cref="Shore"/> on land, below it in water, a step of it <see cref="Unit"/> units of distance to the shore. Between the
/// points it goes evenly. Roads, settlements, sites and the regions' starting points keep their ground whatever it says
/// (<see cref="WorldKeep"/>). Imported from a grey picture (<see cref="WorldLandImporter"/>).
/// </summary>
[Kind("Land", WorldNames.LandFolder)]
[Help("Where the world is land and where water, imported from a description and its grey picture: lighter than the middle grey is land, darker is water, the more the farther from the shore. It changes only by importing again.")]
[Record("world.land", 1)]
public sealed class WorldLand
{
    /// <summary>The byte of the shore itself (value 0).</summary>
    public const byte Shore = 127;

    [Field(1)] [Help("How far east the picture's first column lies, in the continent's units.")] public required double X0 { get; init; }
    [Field(2)] [Help("How far south the picture's first row lies, in the continent's units.")] public required double Y0 { get; init; }
    [Field(3)] [Help("The distance between two points, in the continent's units.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Step { get; init; }
    [Field(4)] [Help("The points in a row: the picture's width.")] [Limits(2, double.PositiveInfinity)] public required int Columns { get; init; }
    [Field(5)] [Help("The rows: the picture's height.")] [Limits(2, double.PositiveInfinity)] public required int Rows { get; init; }
    [Field(6)] [Help("How far from the shore one step of grey is, in the continent's units.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Unit { get; init; }
    [Field(7), Bulk("{0:N0} points")] [Help("Each point's grey, row by row.")] public required byte[] Cells { get; init; }

    /// <summary>The value of the point at a column and row: positive on land, about the distance to the shore.</summary>
    public double At(int column, int row) => (Cells[row * Columns + column] - Shore) * Unit;

    /// <summary>The place of a point, in the continent's units.</summary>
    internal WorldPoint PlaceOf(int column, int row) => new(X0 + column * Step, Y0 + row * Step);

    /// <summary>Whether (<paramref name="x"/>, <paramref name="y"/>), in the continent's units, lies within the picture.</summary>
    internal bool Covers(double x, double y) => x >= X0 && y >= Y0 && x <= X0 + (Columns - 1) * Step && y <= Y0 + (Rows - 1) * Step;

    /// <summary>
    /// Land from its description's bytes (JSON: <c>x0</c>, <c>y0</c>, <c>step</c>, <c>unit</c> and <c>picture</c>, the grey
    /// picture's file name), the picture read by name through <paramref name="read"/>, its size the grid's. An
    /// <see cref="InvalidDataException"/> (a <see cref="JsonException"/> for text that isn't JSON) when it can't be used.
    /// </summary>
    internal static WorldLand FromDescription(byte[] description, Func<string, byte[]> read)
    {
        using var document = JsonDocument.Parse(description);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("the description isn't a JSON object");
        double x0 = Number(root, "x0"), y0 = Number(root, "y0"), step = Number(root, "step"), unit = Number(root, "unit");
        if (!root.TryGetProperty("picture"u8, out var name) || name.ValueKind != JsonValueKind.String)
            throw new InvalidDataException("the description has no string \"picture\"");
        var picture = name.GetString()!;
        var image = Stb.LoadFromMemory(read(picture), 1);
        if (image.IsNull())
            throw new InvalidDataException($"the picture {picture} isn't an image stb_image reads");
        try
        {
            var land = new WorldLand { X0 = x0, Y0 = y0, Step = step, Unit = unit, Columns = image.Width, Rows = image.Height, Cells = image.AsSpan().ToArray() };
            if (RecordChecks.Check(land).FirstOrDefault() is { } problem)
                throw new InvalidDataException(problem.ToString());
            return land;
        }
        finally
        {
            image.Dispose();
        }
    }

    static double Number(JsonElement root, string key) =>
        root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : throw new InvalidDataException($"the description has no number \"{key}\"");

    [Check]
    static void HasEveryPoint(WorldLand land, CheckContext check)
    {
        if (land.Columns > 0 && land.Rows > 0 && land.Cells.Length != (long)land.Columns * land.Rows)
            check.Report(RecordPath.Root.Field(nameof(Cells)), $"{land.Cells.Length} points for {land.Columns} × {land.Rows}");
    }

    /// <summary>No land farther from every region than a region's ground reaches: nobody could stand on it as part of a region.</summary>
    [Check]
    static void InReachOfARegion(WorldLand land, CheckContext check)
    {
        if (check.Data is not { } data || land.Cells.Length != (long)land.Columns * land.Rows)
            return;
        var world = WorldTables.Read(data);
        if (world.Continent is not { } continent || world.Regions.Count == 0)
            return;
        var boxes = world.Regions.Select(r => (Id: r.Key, Box: WorldBox.Of(r.Value, continent.Scale))).ToArray();
        var reach = continent.Reach * continent.Scale;
        var worst = (Distance: reach, X: 0.0, Y: 0.0, Region: "");
        for (var row = 0; row < land.Rows; row++)
            for (var column = 0; column < land.Columns; column++)
            {
                if (land.Cells[row * land.Columns + column] <= Shore)
                    continue;
                var (x, y) = land.PlaceOf(column, row);
                var nearest = (Distance: double.PositiveInfinity, Region: "");
                foreach (var (id, box) in boxes)
                    if (box.DistanceTo(x, y) is var distance && distance < nearest.Distance)
                        nearest = (distance, id);
                if (nearest.Distance > worst.Distance)
                    worst = (nearest.Distance, x, y, nearest.Region);
            }
        if (worst.Region.Length > 0)
            check.Report(RecordPath.Root.Field(nameof(Cells)), $"there is land {worst.Distance:0} units from the nearest region ({worst.Region}), at x {worst.X:0}, y {worst.Y:0} of the continent: " +
                $"a region's ground reaches {reach:0} units past its map, so land must lie nearer to one");
    }
}

/// <summary>
/// The land's importer (Docs/Assets.md, "Importers"): a description <c>&lt;name&gt;.land.json</c> becomes one <see cref="WorldLand"/>
/// at its path without the ending, its grey picture (named relative to the description's folder) taken by it.
/// </summary>
[Importer("land", ".land.json")]
public sealed class WorldLandImporter : IImporter
{
    public void Import(ImportContext context)
    {
        var folder = context.SourcePath[..(context.SourcePath.LastIndexOf('/') + 1)];
        context.AddRecord(context.PathWithoutEnding, WorldLand.FromDescription(context.Read(), name => context.ReadSource(folder + name)));
    }
}
