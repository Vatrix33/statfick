using System.Collections.Concurrent;
using System.Text.Json;
using Statventure.Audio;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// The planner over the committed world, held to the old game's own journeys (GM4 step B2; <see cref="WorldOracle"/>): the road
/// graph, the minutes of a given way and the caravans' trips are the old ones to the last bit; a planned way takes at most as
/// long as the old planner's and goes over allowed ground all the way (GM4-53).
/// </summary>
public class WorldRoutesOracleTests
{
    static readonly Lazy<WorldRoutes> Made = new(() => new WorldRoutes(ContinentOracleTests.World));
    internal static WorldRoutes Routes => Made.Value;
    static Continent World => ContinentOracleTests.World;
    static readonly IReadOnlySet<string> Vampire = new HashSet<string> { "vampire" };

    static WorldPoint PointOf(JsonElement p) => new(p[0].GetDouble(), p[1].GetDouble());
    static WorldTraveller Traveller(JsonElement input) => new(BonusOf(input), Entered: EnteredOf(input));
    static TravelBonus BonusOf(JsonElement input) => WorldOracle.Bonus.Read(input.GetProperty("bonus")) is var b ? new(b.All, b.River, b.Carriage) : default;
    static HashSet<string>? EnteredOf(JsonElement input) =>
        input.GetProperty("entered") is { ValueKind: JsonValueKind.Array } entered ? [.. entered.EnumerateArray().Select(r => OldWorldConverter.IdOf(r.GetString()!))] : null;
    static double Exact(JsonElement value) => value.ValueKind == JsonValueKind.String ? double.PositiveInfinity : value.GetDouble();
    static string Digest(WorldRoute way) => WorldOracle.Digest(way.Points.SelectMany(p => new[] { p.X, p.Y }));

    /// <summary>The settlements and sites by their ids, on the continent.</summary>
    internal static IReadOnlyDictionary<string, WorldPoint> Places(Continent world) =>
        world.Regions.SelectMany(r => r.Record.Places.Select(p => (p.Id, r.ToContinent(p.At))).Concat(r.Record.Sites.Select(s => (s.Id, r.ToContinent(s.At))))).ToDictionary(p => p.Id, p => p.Item2);

    sealed record Graph(WorldRoutesRoads Roads, Dictionary<WorldPoint, int> Numbers);
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Continent, Graph> Roads = [];

    /// <summary>
    /// What is wrong with a way, or null: every piece of it over ground the traveller can pass, and, off the roads, over a region they have
    /// entered or that it begins or ends in. Told by the ground's own rules, not by the planner.
    /// </summary>
    internal static string? Fault(Continent world, WorldRoute way, WorldPoint start, WorldPoint end, WorldTraveller traveller)
    {
        if (way.Start != start || way.Points[^1] != end)
            return $"goes from {way.Start} to {way.Points[^1]}";
        var ends = new[] { world.RegionAt(start), world.RegionAt(end) };
        var (roads, numbers) = Roads.GetValue(world, w =>
        {
            var graph = new WorldRoutesRoads(w);
            return new(graph, graph.Points.Select((p, i) => (p, i)).ToDictionary(p => p.p, p => p.i));
        });
        var from = start;
        foreach (var to in way.Points)
        {
            if (to == from && start != end)
                return $"goes to {to} twice";
            var onRoad = numbers.TryGetValue(from, out var a) && numbers.TryGetValue(to, out var b) && roads.Edges[a].Contains(b);
            var length = Math.Sqrt((to.X - from.X) * (to.X - from.X) + (to.Y - from.Y) * (to.Y - from.Y));
            for (var along = 0.0; along < length - 1e-8; along += 5)
            {
                var middle = (along + Math.Min(5, length - along) / 2) / length;
                var ground = world.GroundAt(new(from.X + (to.X - from.X) * middle, from.Y + (to.Y - from.Y) * middle), traveller.Bonus, traveller.Classes);
                if (!ground.Passable || traveller.Bonus.Carriage && ground.CarriageRefusal != null)
                    return $"goes over {ground.Zone} at {ground.Local} in {ground.Region.Id}";
                if (!onRoad && traveller.Entered is { } entered && !entered.Contains(ground.Region.Id) && !ends.Contains(ground.Region))
                    return $"crosses {ground.Region.Id} off the roads at {ground.Local}";
            }
            from = to;
        }
        return null;
    }

    [Fact]
    public void TheRoadsAreTheOldGraph()
    {
        var old = WorldOracle.Cases("world-routes", "graph").Single().Output;
        var roads = new WorldRoutesRoads(World);
        Assert.Equal((old.GetProperty("nodes").GetInt32(), old.GetProperty("edges").GetInt32()), (roads.Points.Count, roads.Edges.Sum(e => e.Count) / 2));
        var first = 0;
        foreach (var region in old.GetProperty("regions").EnumerateArray())
        {
            // The points a region was the first to name stand together.
            var own = Enumerable.Range(first, region[1].GetInt32()).ToList();
            var id = OldWorldConverter.IdOf(region[0].GetString()!);
            Assert.Subset(roads.Of(World.Region(id).Index).ToHashSet(), own.ToHashSet());
            double Length(int a, int b) => JsMath.Hypot(roads.Points[b].X - roads.Points[a].X, roads.Points[b].Y - roads.Points[a].Y);
            Assert.Equal((id, region[2].GetString(), region[3].GetString()),
                (id, WorldOracle.Digest(own.SelectMany(i => new[] { roads.Points[i].X, roads.Points[i].Y })), WorldOracle.Digest(own.SelectMany(i => roads.Edges[i].SelectMany(to => new[] { to, Length(i, to) })))));
            first += own.Count;
        }
        Assert.Equal(first, roads.Points.Count);
    }

    /// <summary>The minutes along straight lines, with every kind of bonus, infinite where the old game's are; with regions entered, over those alone.</summary>
    [Fact]
    public void AStraightLineTakesTheOldMinutes()
    {
        var (count, blocked) = (0, 0);
        foreach (var (input, output) in WorldOracle.Cases("world-routes", "straight"))
        {
            var entered = EnteredOf(input);
            var bonus = BonusOf(input);
            var going = new WorldRoutesGoing(World, Routes.Net, bonus, null);
            var regions = entered == null ? null : World.Regions.Select(r => entered.Contains(r.Id)).ToArray();
            foreach (var (line, old) in input.GetProperty("lines").EnumerateArray().Zip(output.EnumerateArray()))
            {
                WorldPoint a = new(line[0].GetDouble(), line[1].GetDouble()), b = new(line[2].GetDouble(), line[3].GetDouble());
                Assert.Equal((line.ToString(), Exact(old)), (line.ToString(), going.Minutes(a, b, regions)));
                if (entered == null)
                    Assert.Equal((line.ToString(), Exact(old)), (line.ToString(), Routes.Along(a, [b], new(bonus))?.Minutes ?? double.PositiveInfinity));
                count++;
                blocked += double.IsInfinity(Exact(old)) ? 1 : 0;
            }
        }
        Assert.Equal((146, 64), (count, blocked));
    }

    /// <summary>A way whose points are given is as long and takes as long as in the old game: 33 of its own.</summary>
    [Fact]
    public void AGivenWayIsAsLongAsTheOldGameSays()
    {
        static string Key(JsonElement input) => $"{input.GetProperty("from")} {input.GetProperty("to")} {input.GetProperty("bonus")} {input.GetProperty("entered")}";
        var measured = WorldOracle.Cases("world-routes", "wild").Concat(WorldOracle.Cases("world-routes", "edge")).GroupBy(c => Key(c.Input)).ToDictionary(g => g.Key, g => g.First().Output);
        var count = 0;
        foreach (var (input, output) in WorldOracle.Cases("world-routes", "whole"))
        {
            var old = measured[Key(input)] is var both && both.TryGetProperty("route", out var route) ? route : both.GetProperty("repaired");
            var way = Routes.Along(PointOf(input.GetProperty("from")), [.. output.EnumerateArray().Select(PointOf)], new(BonusOf(input)));
            Assert.NotNull(way);
            Assert.Equal(WorldOracle.Route.Read(old), new WorldOracle.Route(way.Points.Count, way.Km, way.Minutes, Digest(way)));
            count++;
        }
        Assert.Equal(33, count);
    }

    /// <summary>
    /// Between all 30 settlements and sites, both ways, on foot and by carriage, with every region entered and with only the two ends': a way
    /// wherever the old planner had one and nowhere else, none slower than its (the carriage's with the right bound), all over allowed ground;
    /// and all together in no more minutes than the planner took when it was made (GM4 step B2), so that it doesn't get worse unseen. On changed
    /// ground that number is measured again.
    /// </summary>
    [Theory]
    [InlineData("foot", false, false, 112, 2_945_655)]
    [InlineData("footEnds", false, true, 112, 3_476_445)]
    [InlineData("carriageRepaired", true, false, 318, 1_018_337)]
    [InlineData("carriageRepairedEnds", true, true, 318, 1_092_720)]
    public void NoJourneyBetweenPlacesIsSlower(string mode, bool carriage, bool ends, int without, int together)
    {
        var places = Places(World);
        var traveller = new WorldTraveller(new(Carriage: carriage), Entered: ends ? new HashSet<string>() : null);
        var minutes = new ConcurrentDictionary<(string From, string To), double>();
        var wrong = new ConcurrentBag<string>();
        var none = 0;
        // Several planners at once, each asked for whatever comes: the answers don't hang on what a planner was asked before.
        var idle = new ConcurrentBag<WorldRoutes>();
        Parallel.ForEach(WorldOracle.Cases("world-routes", "places"), new ParallelOptions { MaxDegreeOfParallelism = 4 }, c =>
        {
            string from = c.Input.GetProperty("from").GetString()!, to = c.Input.GetProperty("to").GetString()!;
            var old = WorldOracle.Route.Read(c.Output.GetProperty(mode));
            if (!idle.TryTake(out var routes))
                routes = new(World);
            var way = routes.Plan(places[from], places[to], traveller);
            idle.Add(routes);
            if (way == null || old == null)
            {
                Interlocked.Increment(ref none);
                if ((way == null) != (old == null))
                    wrong.Add($"{from} to {to}: {(way == null ? "no way" : "a way")}");
                return;
            }
            minutes[(from, to)] = way.Minutes;
            if (way.Minutes > old.Minutes)
                wrong.Add($"{from} to {to}: {way.Minutes} minutes, was {old.Minutes}");
            if (Fault(World, way, places[from], places[to], traveller) is { } fault)
                wrong.Add($"{from} to {to} {fault}");
        });
        Assert.Empty(wrong);
        Assert.Equal((without, 870 - without), (none, minutes.Count));
        Assert.InRange(minutes.Values.Sum(), 0, together);

        // There as fast as back: a way is walked in other pieces from its other end, which is all the difference there should be.
        foreach (var ((from, to), there) in minutes)
            Assert.True(there <= minutes[(to, from)] * 1.015, $"{from} to {to}: {there} minutes, back {minutes[(to, from)]}");
        // And none slower than over a third place, where every region is entered: the net's ways are the fastest to within that much.
        if (!ends)
            foreach (var ((from, to), direct) in minutes)
                foreach (var over in places.Keys)
                    if (minutes.TryGetValue((from, over), out var first) && minutes.TryGetValue((over, to), out var second))
                        Assert.True(direct <= (first + second) * 1.015, $"{from} to {to}: {direct} minutes, over {over} {first + second}");
    }

    /// <summary>To Nocturne Keep the old planner took up to 1,118 minutes more than back (fault 9 of the old game).</summary>
    [Theory]
    [InlineData("dunecross", 4233)]
    [InlineData("miragehold", 4352)]
    [InlineData("amberpost", 2766)]
    public void ToNocturneKeepIsNoLongerThanBack(string from, double old)
    {
        var places = Places(World);
        double there = Routes.Plan(places[from], places["nocturne-keep"])!.Minutes, back = Routes.Plan(places["nocturne-keep"], places[from])!.Minutes;
        Assert.True(there <= back, $"{there} minutes there, {back} back");
        Assert.True(there < old * 0.8, $"{there} minutes, was {old}");
    }

    /// <summary>
    /// Between points of the open country and at the planner's edges, with every kind of bonus and set of regions: none slower than the old
    /// way, all over allowed ground. Where the old one searched only so far it now finds more; the one way it had over ground the carriage can't cross is no way.
    /// </summary>
    [Theory]
    [InlineData("wild", 300, 26, 27, 1)]
    [InlineData("edge", 35, 12, 0, 0)]
    public void NoJourneyOverTheCountryIsSlower(string part, int count, int without, int more, int refused)
    {
        var (all, none, found, blocked) = (0, 0, 0, 0);
        foreach (var (input, output) in WorldOracle.Cases("world-routes", part))
        {
            all++;
            var old = output.TryGetProperty("route", out var route) ? route : output.GetProperty("repaired");
            WorldPoint from = PointOf(input.GetProperty("from")), to = PointOf(input.GetProperty("to"));
            var traveller = Traveller(input);
            var way = Routes.Plan(from, to, traveller);
            if (way != null)
                Assert.Null(Fault(World, way, from, to, traveller));
            if (old.ValueKind == JsonValueKind.Null)
                _ = way == null ? none++ : found++;
            else if (double.IsInfinity(Exact(old[2])))
                blocked += way == null ? 1 : 0;
            else
                Assert.True(way?.Minutes <= Exact(old[2]), $"{input}: {way?.Minutes} minutes, was {old[2]}");
        }
        Assert.Equal((count, without, more, refused), (all, none, found, blocked));
    }

    /// <summary>Every trip of the old caravans: its km of road, hours, fare and way, point for point.</summary>
    [Fact]
    public void TheCaravansTripsAreTheOldOnes()
    {
        var (trips, none) = (0, 0);
        foreach (var (input, output) in WorldOracle.Cases("world-caravans", "trip"))
        {
            var trip = Routes.Caravan(input.GetProperty("from").GetString(), input.GetProperty("to").GetString());
            if (output.ValueKind == JsonValueKind.Null)
            {
                Assert.Null(trip);
                none++;
                continue;
            }
            Assert.NotNull(trip);
            Assert.Equal((input.GetProperty("from").GetString(), input.GetProperty("to").GetString(), OldWorldConverter.IdOf(output.GetProperty("region").GetString()!), output.GetProperty("name").GetString()), (trip.From, trip.To, trip.Region.Id, trip.Place.Name));
            Assert.Equal((output.GetProperty("km").GetDouble(), output.GetProperty("minutes").GetDouble(), output.GetProperty("fare").GetDouble()), (trip.Km, trip.Minutes, trip.Fare));
            Assert.Equal(WorldOracle.Route.Read(output.GetProperty("way")), new WorldOracle.Route(trip.Way.Points.Count, trip.Way.Km, trip.Way.Minutes, Digest(trip.Way)));
            trips++;
        }
        Assert.Equal((110, 5), (trips, none));
    }

    /// <summary>What the caravan offers, nearest first: to open cities that let the hero in, from an open one.</summary>
    [Fact]
    public void TheCaravansListsAreTheOldOnes()
    {
        var count = 0;
        foreach (var (input, output) in WorldOracle.Cases("world-caravans", "list"))
        {
            string[] open = input.GetProperty("caravans") is { ValueKind: JsonValueKind.Array } list ? [.. list.EnumerateArray().Select(c => c.GetString()!)] : [];
            var offered = Routes.Caravans(open, input.GetProperty("from").GetString(), input.GetProperty("vampire").GetBoolean() ? Vampire : null);
            Assert.Equal((input.ToString(), string.Join(' ', output.EnumerateArray().Select(c => c.GetString()))), (input.ToString(), string.Join(' ', offered.Select(t => t.To))));
            count++;
        }
        Assert.Equal(21, count);
    }
}
