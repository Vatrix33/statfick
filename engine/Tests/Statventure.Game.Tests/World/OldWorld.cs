using System.Text.Json;

namespace Statventure.Game.Tests;

/// <summary>
/// The old game's world, frozen (GM4 step A1; Docs/Game/World.md, "How it works", "A1"): the 20
/// regions, the 15 links between their roads, the continent's constants and its land, as the old modules export them
/// (Reference/old-game/world-regions.json and world-land.json), in the old order and with the points as they are. The
/// port's rules are held to the old answers over this world, whatever the live records have become; nothing here reads
/// the game's own records. A region's points are in its own units (0 to 1600 by 0 to 1000, y down); the continent's are
/// <c>Origin + local × Scale</c>, <c>UnitsPerKm</c> to a kilometre.
/// </summary>
static class OldWorld
{
    public readonly record struct Point(double X, double Y);

    /// <summary>A settlement or a site. <see cref="Radius"/>: a site's own (0 for a settlement).
    /// <see cref="RequiredClass"/>: the class the hero needs to enter. <see cref="Boat"/>: where a port's boat goes.</summary>
    public sealed record Place(string Id, string Name, string Kind, Point At, double Radius, string? RequiredClass, Boat? Boat, JsonElement Raw);
    public sealed record Boat(string Region, string Settlement, double Minutes);
    public sealed record Exit(string Id, string Name, Point At, Point Retreat, string Target, Point TargetPoint, JsonElement Raw);

    /// <summary>A zone's band of enemy levels; safe: no encounters.</summary>
    public sealed record Levels(int Minimum, int Maximum, bool Safe);

    /// <summary>
    /// What the old code keeps by region id, written down as data and compared with it over the whole region
    /// (Tools/OldGameOracle/shared/world-zones.cjs has the exact meaning): how near a road's or the river's line is road or
    /// river (<c>dx² + dy² ≤ reach²</c>), the speed on foot of the open ground, how far "near Town" reaches (null: the region
    /// has none), why the carriage may not leave the road anywhere here (null: it may), and the zones in the order they are asked.
    /// </summary>
    public sealed record Ground(double RoadReach, double RiverReach, double PlaceSpeed, double? NearTown, string? Carriage, IReadOnlyList<Zone> Zones);
    public sealed record Zone(string Name, double Speed, bool Carriage, bool NearTown, IReadOnlyList<Shape> Shapes);
    /// <summary>One part of a zone's ground: an ellipse, a box open where a side is missing, or the river; a zone without
    /// any takes the rest of the region.</summary>
    public abstract record Shape
    {
        public sealed record Ellipse(double X, double Y, double RadiusX, double RadiusY) : Shape;
        public sealed record Box(double? X0, double? Y0, double? X1, double? Y1) : Shape;
        public sealed record River : Shape;
    }

    /// <summary><see cref="Raw"/>: the old module's object whole, for what isn't read here (texts, exits' prompts, the
    /// features of its ground by their old names).</summary>
    public sealed record Region(
        string Id, string Name, Point Origin, Point Start, bool Uncharted, IReadOnlyList<Place> Settlements, IReadOnlyList<Place> Sites, IReadOnlyList<IReadOnlyList<Point>> Roads,
        IReadOnlyList<Point> River, IReadOnlyList<Exit> Exits, IReadOnlyList<KeyValuePair<string, Levels>> Levels, Ground Ground, JsonElement Raw)
    {
        /// <summary>A point of the region on the continent.</summary>
        public Point ToContinent(Point local) => new(Origin.X + local.X * Scale, Origin.Y + local.Y * Scale);
    }

    /// <summary>A crossing between two regions' roads: their exits, its line on the continent, the middle, and each region's
    /// half in its own units.</summary>
    public sealed record Link(string From, string To, string FromExit, string ToExit, IReadOnlyList<Point> Path, Point Middle, IReadOnlyList<Point> FromHalf, IReadOnlyList<Point> ToHalf);

    /// <summary>
    /// The land's cells: how far each is above (land) or below the shore, in units, row by row from the north-west; a
    /// point's value is interpolated between the four round it, and above 0 is land. As the old file keeps it: before the
    /// stamping that raises the ground under roads and places (<c>world-land</c>'s "stamped" case has its measures).
    /// </summary>
    public sealed record LandGrid(double X0, double Y0, double Step, int Columns, int Rows, double Unit, byte[] Bytes, string Digest)
    {
        public double At(int column, int row) => (Bytes[row * Columns + column] - 127) * Unit;
    }

    /// <summary>What the caravan and the carriage cost and where the carriage may not go; how much ground the stamping
    /// raises round each thing; the time speeds; where a new game starts.</summary>
    public sealed record Continent(
        IReadOnlyList<string> Order, IReadOnlyList<string> TieOrder, double Scale, double UnitsPerKm, double Width, double Height, double Reach, double RoadGap,
        IReadOnlyDictionary<string, double> Keep, IReadOnlyList<double> TimeSpeeds, double CaravanKmPerHour, double CaravanSilverPerKm, double CarriagePrice, double CarriageOnRoad,
        double CarriageOffRoad, IReadOnlyList<string> CarriageMountainRoads, IReadOnlyList<string> CarriageIslands, IReadOnlyList<string> CarriageOpenZones, IReadOnlyList<string> CastleCities, JsonElement Start);

    public static Continent Constants => ConstantsValue.Value;
    static readonly Lazy<Continent> ConstantsValue = new(() =>
    {
        var c = WorldOracle.Cases("world-regions", "continent").Single().Output;
        JsonElement caravan = c.GetProperty("caravan"), carriage = c.GetProperty("carriage");
        return new(Texts(c.GetProperty("regions")), Texts(c.GetProperty("tieOrder")), Number(c, "scale"), Number(c, "unitsPerKm"), Number(c, "width"), Number(c, "height"), Number(c, "reach"), Number(c, "roadGap"),
            c.GetProperty("keep").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDouble()), [.. c.GetProperty("timeSpeeds").EnumerateArray().Select(s => s.GetDouble())],
            Number(caravan, "KM_PER_HOUR"), Number(caravan, "SILVER_PER_KM"), Number(carriage, "price"), Number(carriage, "road"), Number(carriage, "offRoad"),
            Texts(carriage.GetProperty("mountainRoads")), Texts(carriage.GetProperty("islands")), Texts(carriage.GetProperty("openZones")), Texts(c.GetProperty("castleCities")), c.GetProperty("start"));
    });

    public static double Scale => Constants.Scale;

    /// <summary>The regions in the old order (<c>WorldRules.regions</c>): it numbers the road graph's nodes and the links.
    /// A point as near to two regions goes to the first in <see cref="Continent.TieOrder"/>, another order.</summary>
    public static IReadOnlyList<Region> Regions => RegionsValue.Value;
    static readonly Lazy<IReadOnlyList<Region>> RegionsValue = new(() => [.. WorldOracle.Cases("world-regions", "region").Select(c => ReadRegion(c.Output))]);

    public static Region Get(string id) => Regions.Single(region => region.Id == id);

    /// <summary>The links in the order the old game makes them.</summary>
    public static IReadOnlyList<Link> Links => LinksValue.Value;
    static readonly Lazy<IReadOnlyList<Link>> LinksValue = new(() => [.. WorldOracle.Cases("world-regions", "link").Select(c =>
    {
        IReadOnlyList<string> regions = Texts(c.Output.GetProperty("regions")), exits = Texts(c.Output.GetProperty("exits"));
        var halves = c.Output.GetProperty("halves");
        return new Link(regions[0], regions[1], exits[0], exits[1], Points(c.Output.GetProperty("path")), PointOf(c.Output.GetProperty("middle")), Points(halves.GetProperty(regions[0])), Points(halves.GetProperty(regions[1])));
    })]);

    public static LandGrid Land => LandValue.Value;
    static readonly Lazy<LandGrid> LandValue = new(() =>
    {
        var shape = WorldOracle.Cases("world-land", "shape").Single().Output;
        int columns = shape.GetProperty("COLS").GetInt32(), rows = shape.GetProperty("ROWS").GetInt32();
        return new(Number(shape, "X0"), Number(shape, "Y0"), Number(shape, "STEP"), columns, rows, Number(shape, "UNIT"), Cells(shape.GetProperty("DATA").GetBytesFromBase64(), columns * rows), shape.GetProperty("digest").GetString()!);
    });

    /// <summary>The land's cells from the old file's bytes: a byte a cell, but 255 is followed by a value and how many cells
    /// have it.</summary>
    static byte[] Cells(byte[] packed, int count)
    {
        var cells = new byte[count];
        var at = 0;
        for (var i = 0; i < packed.Length; i++)
        {
            if (packed[i] != 255) { cells[at++] = packed[i]; continue; }
            cells.AsSpan(at, packed[i + 2]).Fill(packed[i + 1]);
            at += packed[i + 2];
            i += 2;
        }
        return at == count ? cells : throw new FormatException($"the land has {at} cells, not {count}");
    }

    static Region ReadRegion(JsonElement output)
    {
        JsonElement raw = output.GetProperty("region"), rules = output.GetProperty("rules");
        return new(
            Text(raw, "id"), Text(raw, "name"), PointOf(output.GetProperty("origin")), PointOf(raw.GetProperty("start")), raw.TryGetProperty("uncharted", out var uncharted) && uncharted.GetBoolean(),
            [.. raw.GetProperty("settlements").EnumerateArray().Select(ReadPlace)], raw.TryGetProperty("sites", out var sites) ? [.. sites.EnumerateArray().Select(ReadPlace)] : [],
            [.. raw.GetProperty("roads").EnumerateArray().Select(Points)], raw.GetProperty("river") is { ValueKind: JsonValueKind.Array } river ? Points(river) : [],
            [.. raw.GetProperty("exits").EnumerateArray().Select(e => new Exit(Text(e, "id"), Text(e, "name"), PointOf(e.GetProperty("point")), PointOf(e.GetProperty("retreat")), Text(e, "targetRegionId"), PointOf(e.GetProperty("targetPoint")), e))],
            [.. output.GetProperty("levels").EnumerateObject().Select(p => KeyValuePair.Create(p.Name, new Levels(p.Value.GetProperty("minimum").GetInt32(), p.Value.GetProperty("maximum").GetInt32(), p.Value.TryGetProperty("safe", out var safe) && safe.GetBoolean())))],
            new(Number(rules, "roadReach"), Number(rules, "riverReach"), Number(rules, "placeSpeed"), rules.GetProperty("nearTown") is { ValueKind: JsonValueKind.Number } near ? near.GetDouble() : null, rules.GetProperty("carriage").GetString(),
                [.. rules.GetProperty("zones").EnumerateArray().Select(z => new Zone(Text(z, "name"), Number(z, "speed"), z.GetProperty("carriage").GetBoolean(), z.GetProperty("nearTown").GetBoolean(), [.. z.GetProperty("shapes").EnumerateArray().Select(ReadShape)]))]),
            raw);
    }

    static Place ReadPlace(JsonElement place) => new(
        Text(place, "id"), Text(place, "name"), Text(place, "kind"), PointOf(place), place.TryGetProperty("radius", out var radius) ? radius.GetDouble() : 0, place.TryGetProperty("requiresClass", out var needs) ? needs.GetString() : null,
        place.TryGetProperty("boat", out var boat) ? new(Text(boat, "regionId"), Text(boat, "settlementId"), Number(boat, "minutes")) : null, place);

    static Shape ReadShape(JsonElement shape)
    {
        if (shape.TryGetProperty("ellipse", out var e)) return new Shape.Ellipse(e[0].GetDouble(), e[1].GetDouble(), e[2].GetDouble(), e[3].GetDouble());
        if (shape.TryGetProperty("box", out var box))
        {
            double? Side(string name) => box.TryGetProperty(name, out var side) ? side.GetDouble() : null;
            return new Shape.Box(Side("x0"), Side("y0"), Side("x1"), Side("y1"));
        }
        return shape.GetProperty("river").GetBoolean() ? new Shape.River() : throw new FormatException($"not a shape: {shape}");
    }

    static string Text(JsonElement of, string name) => of.GetProperty(name).GetString()!;
    static double Number(JsonElement of, string name) => of.GetProperty(name).GetDouble();
    static IReadOnlyList<string> Texts(JsonElement list) => [.. list.EnumerateArray().Select(t => t.GetString()!)];
    static IReadOnlyList<Point> Points(JsonElement list) => [.. list.EnumerateArray().Select(PointOf)];

    /// <summary>A point as the old data writes it ({ x, y }, whatever else is with it) or a case list does ([x, y]).</summary>
    public static Point PointOf(JsonElement value) => value.ValueKind == JsonValueKind.Array
        ? new(value[0].GetDouble(), value[1].GetDouble())
        : new(value.GetProperty("x").GetDouble(), value.GetProperty("y").GetDouble());
}
