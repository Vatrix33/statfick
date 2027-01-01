using System.Text.Json;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// The hero on their way (GM4 step C1; Docs/Game/World.md, "How it works", C1), held to the 80 journeys the old game's own <c>step</c> walked in
/// uneven steps (<c>world-steps</c>), and to itself: the same places and minutes in steps of any size.
/// </summary>
public class WorldTravelTests
{
    static Continent World => ContinentOracleTests.World;
    static WorldRoutes Routes => WorldRoutesOracleTests.Routes;
    static readonly IReadOnlySet<string> Vampire = new HashSet<string> { "vampire" };
    static readonly Lazy<IReadOnlyDictionary<string, WorldPoint>> Places = new(() => WorldRoutesOracleTests.Places(World));

    static WorldPoint PointOf(JsonElement p) => new(p[0].GetDouble(), p[1].GetDouble());
    static TravelBonus BonusOf(JsonElement value) => WorldOracle.Bonus.Read(value) is var b ? new(b.All, b.River, b.Carriage) : default;
    static string[] Ids(JsonElement ids) => [.. ids.EnumerateArray().Select(id => OldWorldConverter.IdOf(id.GetString()!))];

    /// <summary>A journey of the old game's: the world it begins in, its way's points and its steps, each with the bonus from there on.</summary>
    sealed record Old(string What, WorldState World, List<WorldPoint> Points, WorldTraveller Traveller, IReadOnlyList<(double Minutes, TravelBonus Bonus)> Steps, JsonElement Output)
    {
        public WorldRoute? Way => Routes.Along(World.Standing(), Points, Traveller);
    }

    static IEnumerable<Old> Journeys()
    {
        foreach (var (input, output) in OldGameReference.Load("world-steps").Cases)
        {
            var from = input.GetProperty("from");
            var region = World.Region(OldWorldConverter.IdOf(from.GetProperty("region").GetString()!));
            var local = new WorldPoint(from.GetProperty("x").GetDouble(), from.GetProperty("y").GetDouble());
            var world = new WorldState
            {
                Minute = 1433.5, Region = region.Id, Position = local, OnContinent = region.ToContinent(local), Km = input.GetProperty("km").GetDouble(),
                Entered = Ids(input.GetProperty("entered")), Caravans = [.. input.GetProperty("caravans").EnumerateArray().Select(c => c.GetString()!)],
            };
            // The points as the old game took them: a way that ends elsewhere is none (no save of the port holds one).
            List<WorldPoint> points = [.. input.GetProperty("route").EnumerateArray().Select(PointOf)];
            if (input.GetProperty("to") is not { ValueKind: JsonValueKind.Array } to)
                points = [];
            else if (points.Count == 0 || WorldRoutes.Distance(points[^1], PointOf(to)) > WorldRoutes.Same)
                points = [PointOf(to)];
            var bonus = BonusOf(input.GetProperty("bonus"));
            var traveller = new WorldTraveller(bonus, input.GetProperty("vampire").GetBoolean() ? Vampire : null);
            var steps = input.GetProperty("steps").EnumerateArray().Select(s => s.ValueKind == JsonValueKind.Array ? (s[0].GetDouble(), bonus = BonusOf(s[1])) : (OldGameReference.Number(s), bonus)).ToList();
            yield return new(input.GetProperty("what").GetString()!, world, points, traveller, steps, output);
        }
    }

    // What a step can come through and the old game missed, for it looked only where a step ended: the port looks at every piece's end (World.md, C1).
    static readonly Dictionary<string, string> MoreNoted = new()
    {
        ["one long step over a region's corner"] = "verdant-reach", ["past a castle city between two points"] = "alderkeep",
    };

    /// <summary>
    /// Every step of the old journeys from where the one before ended, as a save in between would have it: as many minutes, to the same place, as many km,
    /// as many points left, arrived or not.
    /// </summary>
    [Fact]
    public void EveryStepIsTheOldGames()
    {
        var (steps, blocked) = (0, 0);
        double minutesOff = 0, placeOff = 0, kmOff = 0;
        foreach (var old in Journeys())
        {
            if (old.Points.Count == 0)
            {
                Assert.Equal("no destination", old.What);
                continue;
            }
            var (world, points) = (old.World, old.Points);
            var arrived = false;
            foreach (var ((minutes, bonus), then) in old.Steps.Zip(old.Output.GetProperty("steps").EnumerateArray()))
            {
                if (arrived)
                    break;
                var at = $"{old.What}, {minutes} minutes";
                // The old game let the points go the hero stands on.
                points = [.. points.SkipWhile(p => WorldRoutes.Distance(world.Standing(), p) < WorldRoutes.Same)];
                if (Routes.Along(world.Standing(), points, old.Traveller with { Bonus = bonus }) is not { } way)
                {
                    // It walked until the water was before it; there is no such journey now.
                    Assert.True(old.Output.GetProperty("steps").EnumerateArray().Any(s => s[2].GetBoolean()), at);
                    blocked++;
                    break;
                }
                var before = world.Minute;
                var travel = new WorldTravel(World, world, way, old.Traveller.Classes);
                // No end of minutes was none there.
                var entered = travel.GoTo(double.IsInfinity(minutes) ? 0 : minutes);
                (world, points, arrived) = (travel.World, [.. travel.World.Route], travel.Arrived);
                var region = OldWorldConverter.IdOf(then[3].GetString()!);
                Assert.Equal((at, then[1].GetBoolean(), region, then[7].GetInt32()), (at, arrived, world.Region, points.Count));
                Assert.Equal((at, arrived ? null : old.Points[^1]), (at, world.Destination));
                Assert.Equal((at, world.Region), (at, entered.LastOrDefault(world.Region)));
                Assert.Equal(before + travel.Minutes, world.Minute);
                minutesOff = Math.Max(minutesOff, Math.Abs(travel.Minutes - then[0].GetDouble()));
                placeOff = Math.Max(placeOff, WorldRoutes.Distance(world.Standing(), World.Region(region).ToContinent(new(then[4].GetDouble(), then[5].GetDouble()))));
                kmOff = Math.Max(kmOff, Math.Abs(world.Km - then[6].GetDouble()));
                steps++;
            }
            if (arrived)
            {
                Assert.False(old.Output.GetProperty("travelling").GetBoolean());
                // A hero in a castle city whose caravan isn't open is only the oracle's: it is opened by coming there.
                var home = World.GroundAt(old.World.Standing(), default, old.Traveller.Classes) is { Zone.Kind: ContinentZoneKind.Town, Place: { Kind: WorldNames.CastleCity } city } ? city.Id : null;
                string? more = MoreNoted.GetValueOrDefault(old.What);
                Assert.Equal((old.What, string.Join(' ', Ids(old.Output.GetProperty("entered")))), (old.What, string.Join(' ', world.Entered.Where(id => id != more))));
                string[] caravans = [.. old.Output.GetProperty("caravans").EnumerateArray().Select(c => c.GetString()!)];
                Assert.Equal((old.What, string.Join(' ', caravans)), (old.What, string.Join(' ', world.Caravans.Where(id => id != more && (id != home || caravans.Contains(id))))));
                Assert.Equal(more != null, more != null && world.Entered.Concat(world.Caravans).Contains(more));
            }
        }
        Assert.Equal((974, 3), (steps, blocked));
        // The old game let less than a hundred-millionth of a minute or of a unit go; so near they are.
        Assert.InRange(minutesOff, 0, 1e-8);
        Assert.InRange(placeOff, 0, 1e-8);
        Assert.InRange(kmOff, 0, 1e-8);
    }

    // The weather of a made-up day: heavy off the roads everywhere, and in the evening on them too.
    static double Storm(WorldPoint place, double minute, bool onRoad) => (onRoad ? 1 : 0.7) * (minute is > 1600 and < 1900 ? 0.6 : 1);

    /// <summary>The world and the regions entered at some minutes of a journey, gone in steps that also end there.</summary>
    static List<(WorldState World, string Entered, double Minutes, double Walked)> Gone(Func<WorldTravel> journey, IEnumerable<double> steps, IReadOnlyList<double> stops)
    {
        var (travel, at, stop) = (journey(), 0.0, 0);
        List<(WorldState, string, double, double)> seen = [];
        List<string> entered = [];
        using var size = steps.GetEnumerator();
        while (stop < stops.Count)
        {
            var next = size.MoveNext() ? at + size.Current : double.PositiveInfinity;
            for (; stop < stops.Count && stops[stop] <= next; stop++)
            {
                entered.AddRange(travel.GoTo(stops[stop]));
                seen.Add((travel.World, string.Join(' ', entered), travel.Minutes, travel.Walked));
            }
            entered.AddRange(travel.GoTo(at = next));
        }
        return seen;
    }

    static IEnumerable<double> Uneven(int seed)
    {
        var random = new System.Random(seed);
        while (true)
            yield return random.Next(4) switch { 0 => 0.3 * random.NextDouble(), 1 => 1.2, 2 => 14.4 * random.NextDouble(), _ => 90 * random.NextDouble() };
    }

    /// <summary>
    /// The same journey in one step, at 144, 60 and 5 pictures a second and in uneven steps, in clear and in bad weather: the same world to the last
    /// bit wherever they all look, and the same regions in the same order.
    /// </summary>
    [Fact]
    public void StepsOfAnySizeLeadToTheSame()
    {
        List<(string What, WorldState World, WorldRoute Way, IReadOnlySet<string>? Classes)> journeys =
            [.. Journeys().Where(j => j.Points.Count > 0).Select(j => (j.What, j.World, j.Way!, j.Traveller.Classes)).Where(j => j.Item3 != null)];
        foreach (var (from, to, carriage) in new[] { ("alderkeep", "ravenwatch", false), ("westport", "lakespire", true), ("cairnrest", "nocturne-keep", false) })
        {
            var start = new WorldState { Minute = 1433.7 }.At(World, Places.Value[from]);
            journeys.Add(($"{from} to {to}", start, Routes.Plan(start.Standing(), Places.Value[to], new(new(Carriage: carriage)))!, null));
        }
        Assert.Equal(79, journeys.Count);
        var differ = new List<string>();
        foreach (var (what, world, way, classes) in journeys)
            foreach (var weather in new WorldSlowdown?[] { null, Storm })
            {
                WorldTravel Journey() => new(World, world, way, classes, weather);
                double[] stops = [.. Enumerable.Range(1, 9).Select(k => way.Minutes * k / 7.3), way.Minutes * 3];
                var whole = Gone(Journey, [], stops);
                Assert.True(whole[^1].World.Destination == null && whole[^1].World.OnContinent is { } end && WorldRoutes.Distance(end, way.Points[^1]) < 1e-9, what);
                foreach (var steps in new[] { Enumerable.Repeat(36.0 / 144, int.MaxValue), Enumerable.Repeat(0.6, int.MaxValue), Enumerable.Repeat(7.2, int.MaxValue), Uneven(1), Uneven(2) })
                    foreach (var (one, other) in whole.Zip(Gone(Journey, steps, stops)))
                        if (one != other)
                            differ.Add($"{what}, {(weather == null ? "clear" : "a storm")}:\n  {one}\n  {other}");
            }
        Assert.Empty(differ);
    }
    static WorldState InTown(string place, double minute = 1433.7) => new WorldState { Minute = minute, Km = 12.5, Entered = [], TimeSpeed = 1.5 }.At(World, Places.Value[place]);
    static WorldRoute Planned(WorldState world, string to) => Routes.Plan(world.Standing(), Places.Value[to])!;

    /// <summary>The weather is asked once for every piece, with its middle, the minute the hero comes to it and whether it is a road; it takes that much longer.</summary>
    [Fact]
    public void BadWeatherCostsTime()
    {
        var world = InTown("alderkeep");
        var way = Planned(world, "lakespire");
        List<(WorldPoint, double, bool)> asked = [], due = [];
        var travel = new WorldTravel(World, world, way, null, (place, minute, onRoad) =>
        {
            asked.Add((place, minute, onRoad));
            return Storm(place, minute, onRoad);
        });
        // The pieces one after the other, each as long as it takes in the weather it begins in.
        var (gone, half) = (0.0, (Minutes: 0.0, Walked: 0.0));
        for (var at = 0.0; at < way.Minutes;)
        {
            var piece = way.PieceAt(at)!.Value;
            due.Add((piece.Middle, world.Minute + gone, piece.OnRoad));
            var takes = (piece.Until - piece.From) / Storm(piece.Middle, world.Minute + gone, piece.OnRoad);
            if (due.Count == 200)
                half = (gone + takes / 4, piece.From + (piece.Until - piece.From) / 4);
            (gone, at) = (gone + takes, piece.Until);
        }
        travel.GoTo(half.Minutes);
        Assert.Equal((half.Minutes, half.Walked), (travel.Minutes, travel.Walked), new Near(1e-7));
        Assert.Equal(way.At(travel.Walked).Point, World.Region(travel.World.Region).ToContinent(travel.World.Position!.Value), new NearPoint(1e-7));
        Assert.Equal(200, asked.Count);
        travel.GoTo(1e6);
        Assert.True(travel.Arrived);
        Assert.Equal((gone, way.Minutes), (travel.Minutes, travel.Walked), new Near(1e-6));
        Assert.InRange(travel.Minutes, way.Minutes * 1.05, way.Minutes * 1.6);
        Assert.Equal(world.Minute + travel.Minutes, travel.World.Minute);
        Assert.Equal(due.Count, asked.Count);
        Assert.Contains(asked, a => a.Item3);
        foreach (var (one, other) in due.Zip(asked))
        {
            Assert.Equal((one.Item1, one.Item3), (other.Item1, other.Item3));
            Assert.Equal(one.Item2, other.Item2, 1e-6);
        }
        // As far as in clear weather, however long it took.
        Assert.Equal(world.Km + way.Km, travel.World.Km);

        foreach (var none in new[] { 0, -1, double.NaN })
            Assert.Throws<InvalidOperationException>(() => new WorldTravel(World, world, way, null, (_, _, _) => none));
    }

    sealed class Near(double within) : IEqualityComparer<(double, double)>
    {
        public bool Equals((double, double) a, (double, double) b) => Math.Abs(a.Item1 - b.Item1) <= within && Math.Abs(a.Item2 - b.Item2) <= within;
        public int GetHashCode((double, double) value) => 0;
    }

    sealed class NearPoint(double within) : IEqualityComparer<WorldPoint>
    {
        public bool Equals(WorldPoint a, WorldPoint b) => WorldRoutes.Distance(a, b) <= within;
        public int GetHashCode(WorldPoint value) => 0;
    }

    /// <summary>At the end the clock shows the very minute the way takes, however long the last step was, and nothing goes on after it.</summary>
    [Fact]
    public void TheJourneyEndsExactlyAtItsEnd()
    {
        var world = InTown("alderkeep");
        var way = Planned(world, "greenwatch");
        var travel = new WorldTravel(World, world, way);
        Assert.Equal(world with { Destination = way.Points[^1], Route = way.Points }, travel.World);
        Assert.Equal((0.0, 0.0, false), (travel.Minutes, travel.Walked, travel.Arrived));

        Assert.Equal([], travel.GoTo(way.Minutes * 0.2));
        var there = travel.World;
        Assert.Equal((world.Minute + way.Minutes * 0.2, way.Points[^1]), (there.Minute, there.Destination));
        foreach (var no in new[] { way.Minutes * 0.2, 3, 0, -4, double.NaN })
            Assert.Equal([], travel.GoTo(no));
        Assert.Same(there, travel.World);

        Assert.Equal(["verdant-reach"], travel.GoTo(way.Minutes + 500));
        Assert.True(travel.Arrived);
        Assert.Equal((way.Minutes, way.Minutes), (travel.Minutes, travel.Walked));
        var end = World.Place("greenwatch")!;
        Assert.Equal(world with
        {
            Minute = world.Minute + way.Minutes, Region = "verdant-reach", Position = travel.World.Position, OnContinent = travel.World.OnContinent,
            Entered = ["alder-vale", "verdant-reach"], Caravans = ["alderkeep", "greenwatch"], Km = 12.5 + way.Km,
        }, travel.World);
        Assert.Equal(Places.Value["greenwatch"], travel.World.Standing(), new NearPoint(1e-9));
        Assert.Equal(end.At, travel.World.Position!.Value, new NearPoint(1e-9));
        var last = travel.World;
        Assert.Equal([], travel.GoTo(way.Minutes + 900));
        Assert.Same(last, travel.World);
    }

    /// <summary>
    /// A journey saved on the way and taken up again goes on from there to the same end. It isn't the same to the last bit: the pieces its ground is taken by
    /// begin anew where the hero stands.
    /// </summary>
    [Fact]
    public void AJourneyIsTakenUpWhereItWasSaved()
    {
        var world = InTown("alderkeep");
        var way = Planned(world, "lakespire");
        var whole = new WorldTravel(World, world, way);
        whole.GoTo(1e6);
        foreach (var share in new[] { 0.001, 0.31, 0.5, 0.92 })
        {
            var travel = new WorldTravel(World, world, way);
            travel.GoTo(way.Minutes * share);
            var saved = travel.World;
            Assert.Empty(Records.RecordChecks.Check(saved));
            Assert.Same(saved, saved.Corrected(World));
            Assert.Same(saved, saved.Resumed(Routes));
            Assert.Equal(way.Points.Skip(way.At(way.Minutes * share).Next), saved.Route);
            var again = new WorldTravel(World, saved, Routes.Along(saved.Standing(), saved.Route)!);
            again.GoTo(1e6);
            Assert.Equal((whole.World.Region, whole.World.Position), (again.World.Region, again.World.Position));
            Assert.Equal(whole.World.Minute, again.World.Minute, 2.0);
            Assert.Equal(whole.World.Km, again.World.Km, 1e-6);
        }
    }

    [Fact]
    public void AWayToWhereTheHeroStandsIsNoWay()
    {
        var world = InTown("alderkeep") with { Destination = new(1, 2), Route = [new(1, 2)] };
        foreach (WorldPoint[] points in new WorldPoint[][] { [], [world.Standing()], [world.Standing(), world.Standing()] })
        {
            var travel = new WorldTravel(World, world, Routes.Along(world.Standing(), points)!);
            Assert.True(travel.Arrived);
            Assert.Equal(world with { Destination = null, Route = [] }, travel.World);
            Assert.Equal([], travel.GoTo(5));
        }
        // From elsewhere it can't be gone.
        Assert.Throws<ArgumentException>(() => new WorldTravel(World, world, Routes.Along(Places.Value["millhaven"], [world.Standing()])!));
    }

    /// <summary>The points to go are listed anew only when one is passed: a step makes little.</summary>
    [Fact]
    public void ThePointsToGoAreKeptBetweenTwoOfThem()
    {
        var world = InTown("alderkeep");
        var way = Planned(world, "lakespire");
        var travel = new WorldTravel(World, world, way);
        var lists = new HashSet<object>(ReferenceEqualityComparer.Instance) { travel.World.Route };
        for (var at = 0.6; at < way.Minutes + 1; at += 0.6)
        {
            travel.GoTo(at);
            lists.Add(travel.World.Route);
            Assert.Equal(way.Points.Count - way.At(travel.Walked).Next, travel.World.Route.Count);
        }
        Assert.InRange(lists.Count, way.Points.Count / 2, way.Points.Count + 1);
    }

    /// <summary>At the end of all time the hero still arrives.</summary>
    [Fact]
    public void NoMinuteComesAfterTheLast()
    {
        var world = InTown("alderkeep", WorldState.LastMinute - 5);
        var travel = new WorldTravel(World, world, Planned(world, "millhaven"));
        travel.GoTo(4);
        Assert.Equal(WorldState.LastMinute - 1, travel.World.Minute);
        travel.GoTo(1e6);
        Assert.Equal((WorldState.LastMinute, true), (travel.World.Minute, travel.Arrived));
        Assert.Empty(Records.RecordChecks.Check(travel.World));
    }
}
