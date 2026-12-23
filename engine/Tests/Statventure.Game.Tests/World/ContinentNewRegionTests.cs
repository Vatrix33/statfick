using System.Text.Json;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// The three new regions (GM4-48 to GM4-50) by the continent's rules, made into records from step A6's data files
/// (Docs/Game/New-Regions) and put over the committed world, where they are empty until step C8: what the files say of
/// their ground is what the rules answer, with nothing but the records.
/// </summary>
public class ContinentNewRegionTests
{
    static readonly Lazy<(IReadOnlyList<JsonElement> Drafts, Continent World)> Made = new(() =>
    {
        IReadOnlyList<JsonElement> drafts = [.. new[] { "hollow-tors", "starpit-plain", "low-city" }.Select(id =>
            JsonDocument.Parse(File.ReadAllText(Path.Combine(RaceOracle.Engine, "Docs", "Game", "New-Regions", id + ".json"))).RootElement)];
        using var world = new TestWorld();
        PutOver(world, drafts);
        return (drafts, new(WorldTables.Load(world.Data)));
    });

    /// <summary>The continent with the three regions as drafted.</summary>
    internal static Continent Drafted => Made.Value.World;

    static string Text(JsonElement e, string name) => e.GetProperty(name).GetString()!;
    static double Number(JsonElement e, string name) => e.GetProperty(name).GetDouble();
    static WorldPoint At(JsonElement e) => new(Number(e, "x"), Number(e, "y"));
    static WorldPoint Pair(JsonElement e) => new(e[0].GetDouble(), e[1].GetDouble());
    static WorldLevels Levels(JsonElement e) => new(e.GetProperty("minimum").GetInt32(), e.GetProperty("maximum").GetInt32());

    static void PutOver(TestWorld world, IReadOnlyList<JsonElement> drafts)
    {
        var regions = WorldDataTests.Committed.Regions.ToDictionary(r => r.Key, r => r.Value);
        // Every end of a road out: its region, its record, and the region it leads to.
        var ends = new List<(WorldLinkEnd End, string Target)>();
        void Exit(string region, JsonElement exit) =>
            ends.Add((new() { Region = region, Id = Text(exit, "id"), Name = Text(exit, "name"), At = At(exit.GetProperty("point")) }, OldWorldConverter.IdOf(Text(exit, "targetRegionId"))));
        foreach (var draft in drafts)
        {
            var id = Text(draft, "id");
            regions[id] = regions[id] with
            {
                Name = Text(draft, "name"), Uncharted = false, Levels = Levels(draft.GetProperty("levelRange")), Start = At(draft.GetProperty("start")), Retreat = null,
                Places = [.. draft.GetProperty("settlements").EnumerateArray().Select(s => new WorldPlace { Id = Text(s, "id"), Name = Text(s, "name"), At = At(s), Kind = Text(s, "kind") == "Town" ? WorldNames.Town : WorldNames.CastleCity })],
                Roads = [.. draft.GetProperty("roads").EnumerateArray().Select(PathOf)],
                Rivers = [.. draft.GetProperty("rivers").EnumerateArray().Select(PathOf)],
                Zones = [.. draft.GetProperty("zones").EnumerateArray().Select(z => new WorldZone { Id = Text(z, "id"), Name = Text(z, "name"), Speed = Number(z, "speed"), Carriage = z.GetProperty("carriage").GetBoolean(), Levels = Levels(z.GetProperty("levels")),
                    Shapes = z.TryGetProperty("shapes", out var shapes) ? [.. shapes.EnumerateArray().Select(ShapeOf)] : [] })],
            };
            foreach (var exit in draft.GetProperty("exits").EnumerateArray())
                Exit(id, exit);
            foreach (var old in draft.GetProperty("elsewhere").EnumerateArray())
            {
                var neighbour = Text(old, "regionId");
                regions[neighbour] = regions[neighbour] with { Roads = [.. regions[neighbour].Roads, PathOf(old.GetProperty("road"))] };
                Exit(neighbour, old.GetProperty("exit"));
            }
        }
        foreach (var (id, region) in regions)
            if (region != WorldDataTests.Committed.Regions[id])
                world.Write(WorldNames.RegionPath(id), region);
        var order = 1000;
        foreach (var (end, target) in ends.Where(e => string.CompareOrdinal(e.End.Region, e.Target) < 0))
            world.Write($"{WorldNames.LinksFolder}/{end.Region}--{target}", new WorldLink { Order = order++, From = end, To = ends.Single(o => o.End.Region == target && o.Target == end.Region).End });
    }

    static WorldShape ShapeOf(JsonElement shape) => shape.TryGetProperty("ellipse", out var e) ? new WorldShape.Ellipse { At = At(e), Rx = Number(e, "rx"), Ry = Number(e, "ry") }
        : new WorldShape.Box { Left = Number(shape.GetProperty("box"), "x0"), Top = Number(shape.GetProperty("box"), "y0"), Right = Number(shape.GetProperty("box"), "x1"), Bottom = Number(shape.GetProperty("box"), "y1") };

    static WorldPath PathOf(JsonElement path)
    {
        var pieces = path.GetProperty("pieces").EnumerateArray().ToList();
        return new()
        {
            Name = path.TryGetProperty("name", out var name) ? name.GetString()! : "", Start = Pair(pieces[0].GetProperty("points")[0]),
            Pieces = [.. pieces.Select(p => (Text(p, "curve"), P: p.GetProperty("points")) switch
            {
                ("line", var points) => (WorldPathPiece)new WorldPathPiece.Line { To = Pair(points[1]) },
                ("quadratic", var points) => new WorldPathPiece.Quadratic { Control = Pair(points[1]), To = Pair(points[2]) },
                ("cubic", var points) => new WorldPathPiece.Cubic { First = Pair(points[1]), Second = Pair(points[2]), To = Pair(points[3]) },
                var (curve, _) => throw new FormatException(curve),
            })],
        };
    }

    static IEnumerable<(JsonElement Draft, ContinentRegion Region)> Regions => Made.Value.Drafts.Select(d => (d, Made.Value.World.Region(Text(d, "id"))));

    /// <summary>Every 20 units over the three maps: the first zone of the file whose shape holds the point, with the file's speed, levels and carriage.</summary>
    [Fact]
    public void EveryZoneIsWhereTheFileDrawsIt()
    {
        static bool Holds(JsonElement shape, double x, double y) => shape.TryGetProperty("ellipse", out var e)
            ? Math.Pow((x - Number(e, "x")) / Number(e, "rx"), 2) + Math.Pow((y - Number(e, "y")) / Number(e, "ry"), 2) <= 1
            : shape.GetProperty("box") is var b && x >= Number(b, "x0") && x <= Number(b, "x1") && y >= Number(b, "y0") && y <= Number(b, "y1");
        var met = new HashSet<string>();
        foreach (var (draft, region) in Regions)
        {
            var zones = draft.GetProperty("zones").EnumerateArray().ToList();
            for (var y = 3; y < 1000; y += 20)
                for (var x = 3; x < 1600; x += 20)
                {
                    var zone = zones.SkipLast(1).Cast<JsonElement?>().FirstOrDefault(z => z!.Value.GetProperty("shapes").EnumerateArray().Any(s => Holds(s, x, y))) ?? zones[^1];
                    var wild = region.WildAt(new(x, y));
                    Assert.Equal((x, y, Text(zone, "name"), Text(zone, "id"), Number(zone, "speed"), Levels(zone.GetProperty("levels")), zone.GetProperty("carriage").GetBoolean()),
                        (x, y, wild.Name, wild.Id, wild.Speed, wild.Levels, wild.CarriageRefusal is null));
                    met.Add($"{region.Id} {wild.Name}");
                }
        }
        Assert.Equal(12, met.Count);
    }

    [Fact]
    public void TheTownsRoadsAndRiversAreThere()
    {
        var world = Made.Value.World;
        foreach (var (draft, region) in Regions)
        {
            foreach (var place in region.Record.Places)
            {
                var ground = world.GroundAt(region.ToContinent(place.At));
                Assert.Equal((region, ContinentZoneKind.Town, place, null), (ground.Region, ground.Zone.Kind, ground.Place, ground.CarriageRefusal));
                Assert.Same(place, region.NearestPlace(place.At with { X = place.At.X + 40 }));
            }
            foreach (var at in region.Roads.SelectMany(r => r))
                Assert.Equal((ContinentTerrain.Road, 14.0, null), (world.GroundAt(region, at).Terrain, world.GroundAt(region, at, new(Carriage: true)).Speed, world.GroundAt(region, at).CarriageRefusal));
            foreach (var river in region.Record.Rivers)
                Assert.Contains(river.Points(), at => world.GroundAt(region, at) is { Terrain: ContinentTerrain.River, CarriageRefusal: "The carriage cannot ford a river." } ground && ground.River == river.Name);
        }
        // Each road out goes on in the neighbour as far as its own road.
        Assert.Equal(5, world.Regions.Sum(r => r.Roads.Count - r.Record.Roads.Count) / 2 - WorldDataTests.Committed.Links.Count);
    }

    /// <summary>The ways the files say the carriage can take without a road.</summary>
    [Fact]
    public void TheCarriagesOpenWaysAreOpen()
    {
        var asked = 0;
        foreach (var (draft, region) in Regions)
            foreach (var way in draft.GetProperty("openWay").EnumerateArray())
            {
                var points = way.EnumerateArray().Select(Pair).ToList();
                for (var i = 1; i < points.Count; i++)
                    for (var k = 0; k <= 40; k++)
                    {
                        WorldPoint at = new(points[i - 1].X + (points[i].X - points[i - 1].X) * k / 40, points[i - 1].Y + (points[i].Y - points[i - 1].Y) * k / 40);
                        var ground = Made.Value.World.GroundAt(region, at);
                        Assert.True(ground is { Passable: true, CarriageRefusal: null } && region.WildAt(at).CarriageRefusal is null, $"{region.Id} {at}: {ground.Terrain}, {ground.Zone.Name}");
                        asked++;
                    }
            }
        Assert.True(asked > 800, $"only {asked} points");
    }
}
