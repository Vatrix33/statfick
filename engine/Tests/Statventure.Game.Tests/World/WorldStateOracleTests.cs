using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Game.Data.World;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// A saved world as the game opens it, held to the old game's own <c>normalize</c> on every case of <c>world-correction</c> and
/// to its <c>restoreRoute</c> on the loaded journeys of <c>world-hero-clock</c> (GM4 step B3): each old saved world written as the
/// port's record, with the values it had, read, corrected and compared.
/// </summary>
public class WorldStateOracleTests
{
    static Continent World => ContinentOracleTests.World;

    /// <summary>The cases the port answers otherwise on purpose, each with its reason (World.md, "How it works", B3).</summary>
    static readonly Dictionary<string, string> Otherwise = new()
    {
        ["on another region's ground"] = "the hero is in the region whose ground it is at once, not from the first step on",
        ["past what a region's points can be"] = "the same",
        ["past it both ways"] = "the same",
        ["the carriage: a port there isn't"] = "the carriage is back with the hero instead of lost for good",
    };

    /// <summary>
    /// An old saved world in the port's names and nesting; every value stays as it was, right or wrong. What it never holds: the mark of
    /// a save from before the continent, the encounters and the last region with music.
    /// </summary>
    static JsonNode Renamed(JsonElement saved)
    {
        if (saved.ValueKind != JsonValueKind.Object)
            return JsonNode.Parse(saved.GetRawText())!;
        var world = new JsonObject { ["$types"] = new JsonObject { ["world.state"] = 2, ["world.point"] = 1, ["world.carriage"] = 1 } };
        static JsonNode? Node(JsonElement value) => JsonNode.Parse(value.GetRawText());
        static JsonNode? Id(JsonElement value) => value.ValueKind == JsonValueKind.String ? OldWorldConverter.IdOf(value.GetString()!) : Node(value);
        foreach (var field in saved.EnumerateObject())
            switch (field.Name)
            {
                case "minutes": world["minute"] = Node(field.Value); break;
                case "timeSpeed": world["timeSpeed"] = Node(field.Value); break;
                case "distanceTraveledKm": world["km"] = Node(field.Value); break;
                case "lastRestKm": world["lastRestKm"] = Node(field.Value); break;
                case "regionId": world["region"] = Id(field.Value); break;
                case "position" or "destination" or "caravans": world[field.Name] = Node(field.Value); break;
                case "route" when field.Value.ValueKind == JsonValueKind.Object:
                    // [from x, from y, to x, to y, points]: a long straight way.
                    var line = field.Value.GetProperty("line").EnumerateArray().Select(v => v.GetDouble()).ToArray();
                    world["route"] = new JsonArray([.. Enumerable.Range(0, (int)line[4]).Select(i => new JsonObject
                        { ["x"] = line[0] + (line[2] - line[0]) * i / (line[4] - 1), ["y"] = line[1] + (line[3] - line[1]) * i / (line[4] - 1) })]);
                    break;
                case "route": world["route"] = Node(field.Value); break;
                case "visitedRegions":
                    world["entered"] = field.Value.ValueKind == JsonValueKind.Array ? new JsonArray([.. field.Value.EnumerateArray().Select(Id)]) : Node(field.Value);
                    break;
                case "carriage" when field.Value.ValueKind == JsonValueKind.Object:
                    if (field.Value.TryGetProperty("owned", out var owned) && owned.ValueKind != JsonValueKind.False)
                    {
                        var carriage = new JsonObject();
                        if (field.Value.TryGetProperty("active", out var on))
                            carriage["on"] = Node(on);
                        if (field.Value.TryGetProperty("parkedAt", out var parked))
                            carriage["parkedAt"] = Node(parked);
                        world["carriage"] = carriage;
                    }
                    break;
                case "carriage": world["carriage"] = Node(field.Value); break;
                case "continentVersion" or "mapScale" or "encounterTravelMinutes" or "lastChartedRegionId": break;
                default: throw new InvalidDataException($"a field the port's record has no name for: {field.Name}");
            }
        return world;
    }

    static WorldPoint PointOf(JsonElement p) => new(OldGameReference.Number(p.GetProperty("x")), OldGameReference.Number(p.GetProperty("y")));

    /// <summary>What the old game made of a saved world, in the port's record. The place on the continent is worked out from the region's.</summary>
    static WorldState Expected(JsonElement old, WorldState corrected)
    {
        var region = World.Region(OldWorldConverter.IdOf(old.GetProperty("regionId").GetString()!));
        var position = PointOf(old.GetProperty("position"));
        // The rings' sines and cosines may differ from the old game's engine's in the last bit.
        if (corrected.Position is { } at && WorldRoutes.Distance(at, position) < 1e-9)
            position = at;
        var carriage = old.GetProperty("carriage");
        var route = old.GetProperty("route");
        // Who never rested had 0 kilometres at the last rest.
        double? rested = old.GetProperty("lastRestKm").GetDouble();
        if (rested == 0 && corrected.LastRestKm is null)
            rested = null;
        return new WorldState
        {
            LastRestKm = rested, Minute = old.GetProperty("minutes").GetDouble(), TimeSpeed = old.GetProperty("timeSpeed").GetDouble(), Km = old.GetProperty("distanceTraveledKm").GetDouble(),
            Region = region.Id, Position = position, OnContinent = region.ToContinent(position),
            Destination = old.GetProperty("destination") is { ValueKind: JsonValueKind.Object } end ? PointOf(end) : null,
            Route = route.ValueKind == JsonValueKind.Array ? [.. route.EnumerateArray().Select(PointOf)] : corrected.Route,
            Entered = [.. old.GetProperty("visitedRegions").EnumerateArray().Select(v => OldWorldConverter.IdOf(v.GetString()!))],
            Caravans = [.. old.GetProperty("caravans").EnumerateArray().Select(v => v.GetString()!)],
            Carriage = carriage.GetProperty("owned").GetBoolean() ? new() { On = carriage.GetProperty("active").GetBoolean(), ParkedAt = carriage.GetProperty("parkedAt").GetString() is { Length: > 0 } port ? port : null } : null,
        };
    }

    /// <summary>What the old game's lists left out as no id or no point: what a list of the record can't hold.</summary>
    static JsonNode WithoutWrongKinds(JsonNode world)
    {
        foreach (var (list, good) in new (string, Func<JsonNode?, bool>)[]
        {
            ("entered", i => i?.GetValueKind() == JsonValueKind.String), ("caravans", i => i?.GetValueKind() == JsonValueKind.String),
            ("route", i => i is JsonObject point && point.ContainsKey("x") && point.ContainsKey("y")),
        })
            if (world is JsonObject && world[list] is JsonArray items)
                world[list] = new JsonArray([.. items.Where(good).Select(i => i!.DeepClone())]);
        return world;
    }

    static WorldState? Read(JsonNode world)
    {
        try
        {
            return RecordSerializer.FromJson<WorldState>(world.ToJsonString());
        }
        catch (RecordFormatException)
        {
            return null;
        }
    }

    [Fact]
    public void EverySavedWorldOpensAsInTheOldGame()
    {
        List<string> refused = [], mended = [], otherwise = [], wrong = [];
        var same = 0;
        foreach (var (input, old) in OldGameReference.Load("world-correction").Cases)
        {
            var (what, saved) = (input.GetProperty("what").GetString()!, input.GetProperty("saved"));
            var read = saved.ValueKind == JsonValueKind.Null ? WorldState.New(World, 0) : Read(Renamed(saved));
            if (read == null)
            {
                refused.Add(what);
                if ((read = Read(WithoutWrongKinds(Renamed(saved)))) == null)
                    continue;
                mended.Add(what);
            }
            var corrected = read.Corrected(World);
            var expected = Expected(old, corrected);
            if (corrected == expected)
                same++;
            else if (what == "the carriage" && corrected == expected with { Carriage = new() })
                otherwise.Add("the carriage: a port there isn't");
            else if (Otherwise.ContainsKey(what) && WorldRoutes.Distance(corrected.Standing(), expected.Standing()) < 1e-9 && corrected.Region == World.RegionAt(expected.Standing()).Id
                     && corrected == expected with { Region = corrected.Region, Position = corrected.Position, OnContinent = corrected.OnContinent, Entered = [corrected.Region], Caravans = [] })
                otherwise.Add(what);
            else
                wrong.Add($"{what}: {saved.GetRawText()}\n  the port {RecordSerializer.ToJson(corrected)}\n  the old game {RecordSerializer.ToJson(expected)}");
            // Correcting again changes nothing: the very same world.
            Assert.Same(corrected, corrected.Corrected(World));
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} of them:\n{string.Join("\n", wrong)}");
        Assert.Equal(Otherwise.Keys.Order(), otherwise.Order());
        // A value of another kind (text for a number, a list for a point) is the record's form's refusal, as it is for the sheet: a file with
        // it isn't a character save. The old game took a new hero's value for it.
        Assert.Equal(["a list for a world", "a text for a world", "minutes 600", "minutes null", "minutes true", "time speed 2", "time speed null", "kilometres 12", "region null", "region 7",
            .. Enumerable.Repeat("a place without its numbers", 5), .. Enumerable.Repeat("regions entered", 3), .. Enumerable.Repeat("caravans open", 3), "the carriage", "the carriage",
            "broken points in the way"], refused);
        // Three of them hold it only within a list, which the old game kept without it.
        Assert.Equal(["regions entered", "caravans open", "broken points in the way"], mended);
        Assert.Equal(91, same);
    }

    /// <summary>
    /// The journeys as the old map took them up: a way that can still be walked is kept as it was saved, also over a region never entered
    /// and through a forest; one that can't is planned again, never slower than the old game's; where no way leads the journey ends.
    /// </summary>
    [Fact]
    public void ASavedJourneyIsTakenUpAsInTheOldGame()
    {
        var routes = WorldRoutesOracleTests.Routes;
        var kept = 0;
        List<string> planned = [], ended = [];
        foreach (var (input, old) in WorldOracle.Cases("world-hero-clock", "route"))
        {
            var what = input.GetProperty("what").GetString()!;
            var world = RecordSerializer.FromJson<WorldState>(Renamed(input.GetProperty("saved")).ToJsonString()).Corrected(World);
            var resumed = world.Resumed(routes);
            var way = routes.Along(resumed.Standing(), resumed.Route, new(new(Carriage: resumed.Carriage is { On: true })))!;
            if (old.GetProperty("kept").GetBoolean())
            {
                Assert.Same(world, resumed);
                Assert.Equal((what, old.GetProperty("points").GetInt32(), old.GetProperty("minutes").GetDouble()), (what, resumed.Route.Count, way.Minutes));
                kept++;
            }
            else if (old.GetProperty("points").GetInt32() == 0)
            {
                // The old game kept the destination, and went straight for it until the shore stopped it.
                Assert.Equal(world with { Destination = null, Route = [] }, resumed);
                ended.Add(what);
            }
            else
            {
                Assert.Equal(world with { Route = resumed.Route }, resumed);
                Assert.NotEqual(world.Route, resumed.Route);
                Assert.Equal(world.Destination, resumed.Route[^1]);
                Assert.True(way.Minutes <= old.GetProperty("minutes").GetDouble() + 1e-6, $"{what}: {way.Minutes} minutes, the old game {old.GetProperty("minutes")}");
                planned.Add(what);
            }
        }
        Assert.Equal(9, kept);
        Assert.Equal(["over the sea", "through the lake", "one leg in water", "through the forest with the carriage: planned again", "over the river with the carriage: planned again"], planned);
        Assert.Equal(["to a place no way leads to"], ended);
    }
}
