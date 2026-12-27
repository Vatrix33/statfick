using System.Collections.Concurrent;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// What the three new regions change of the journeys there were (GM4 step C8; the table in World.md, "How it works", A6): between
/// every two of the old game's settlements and sites and between its castle cities, asked of the same planner over the old
/// game's world and over today's.
/// </summary>
public class NewRegionJourneyTests
{
    static Continent World => WorldDataTests.Continent;
    static Continent OldContinent => ContinentOracleTests.World;
    static WorldRoutes Routes => WorldRoutesTests.Routes;
    static WorldRoutes OldRoutes => WorldRoutesOracleTests.Routes;

    /// <summary>The old settlements and sites in the regions' order, as A6 took them.</summary>
    static readonly (string Id, string Region, WorldPoint At, bool City)[] Places =
        [.. OldContinent.Regions.SelectMany(r => r.Record.Places.Select(p => (p.Id, r.Id, r.ToContinent(p.At), p.Kind == WorldNames.CastleCity)).Concat(r.Record.Sites.Select(s => (s.Id, r.Id, r.ToContinent(s.At), false))))];

    static readonly (int From, int To)[] Pairs = [.. Places.SelectMany((_, i) => Enumerable.Range(i + 1, Places.Length - i - 1).Select(j => (i, j)))];

    /// <summary>Whether a way goes over ground one of the three regions holds: the once empty, or theirs.</summary>
    static bool ThroughTheNew(WorldRoute way) => Middles(way).Any(at => NewRegionConverter.Ids.Contains(World.RegionAt(at).Id));

    /// <summary>Whether a way goes anywhere over ground that isn't what it was in the old game: a new region's, or a new road's in an old one.</summary>
    static bool OverChanged(WorldRoute way) => Middles(way).Any(at => World.GroundAt(at) is var now && OldContinent.GroundAt(at) is var was && (now.Speed, now.Terrain, now.Zone.Name) != (was.Speed, was.Terrain, was.Zone.Name));

    static IEnumerable<WorldPoint> Middles(WorldRoute way)
    {
        for (var m = 0.0; m < way.Minutes; m = way.PieceAt(m)!.Value.Until)
            yield return way.PieceAt(m)!.Value.Middle;
    }

    static bool Same(WorldRoute a, WorldRoute b) =>
        Math.Abs(a.Minutes - b.Minutes) < 1e-6 && a.Points.Count == b.Points.Count && a.Points.Zip(b.Points).All(p => p.First.DistanceTo(p.Second) < 1e-6);

    /// <summary>
    /// The 435 pairs of old places, asked before and after. With only the two ends' regions entered none is slower and exactly as many are quicker as
    /// A6 found with the old planner, all of them through a new region; a few besides gain less than a thousandth where they cross one of the new
    /// roads in the regions round about ("beside"). With everything entered today's planner finds more ways than the old one did (GM4-53), so its
    /// numbers are its own; there some are slower, every one a way that went over the once empty ground, flat and open then. (On changed ground the last number is measured again.)
    /// </summary>
    [Theory]
    [InlineData(false, true, 391, 18, 26, 0, 0, 1_641_779)]
    [InlineData(true, true, 396, 15, 24, 0, 0, 629_180)]
    [InlineData(false, false, 340, 13, 58, 24, 0.026, 1_454_607)]
    [InlineData(true, false, 369, 18, 46, 2, 0.014, 576_400)]
    public void TheOldJourneysAreTheSameButWhereTheyCrossNewGround(bool carriage, bool ends, int same, int beside, int quicker, int slower, double most, int together)
    {
        var idle = new ConcurrentBag<(WorldRoutes Old, WorldRoutes New)>();
        var wrong = new ConcurrentBag<string>();
        int[] counts = [0, 0, 0, 0];
        var minutes = new ConcurrentBag<double>();
        var traveller = new WorldTraveller(new(Carriage: carriage), Entered: ends ? new HashSet<string>() : null);
        Parallel.ForEach(Pairs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, p =>
        {
            if (!idle.TryTake(out var both))
                both = (new(OldContinent), new(World));
            var (a, b) = (Places[p.From], Places[p.To]);
            WorldRoute? was = both.Old.Plan(a.At, b.At, traveller), now = both.New.Plan(a.At, b.At, traveller);
            idle.Add(both);
            if (now is not null)
                minutes.Add(now.Minutes);
            if (was is null || now is null)
            {
                // Where no carriage came: the Low City's road opens Ravenwatch to it, and nothing else is opened or shut.
                if ((now is not null) != (was is not null) && !(was is null && (a.Id == "ravenwatch" || b.Id == "ravenwatch") && Middles(now!).Any(at => World.RegionAt(at).Id == "low-city")))
                    wrong.Add($"{a.Id} to {b.Id}: {(now is null ? "no way any more" : "a way now")}");
                Interlocked.Increment(ref counts[now is null ? 0 : 2]);
                return;
            }
            if (WorldRoutesOracleTests.Fault(World, now, a.At, b.At, traveller) is { } fault)
                wrong.Add($"{a.Id} to {b.Id} {fault}");
            if (Same(was, now))
            {
                Interlocked.Increment(ref counts[0]);
                return;
            }
            var change = now.Minutes / was.Minutes - 1;
            var kind = change is < 0 and > -0.001 ? 1 : change < 0 ? 2 : 3;
            Interlocked.Increment(ref counts[kind]);
            if (!OverChanged(kind == 3 ? was : now) || kind == 2 && ends && !ThroughTheNew(now) || kind == 3 && !ThroughTheNew(was) || change > most)
                wrong.Add($"{a.Id} to {b.Id}: {was.Minutes} minutes, now {now.Minutes} ({change:0.0000}), {(ThroughTheNew(was) ? "" : "not ")}through before, {(ThroughTheNew(now) ? "" : "not ")}through now");
        });
        Assert.Empty(wrong.Order());
        Assert.Equal((same, beside, quicker, slower), (counts[0], counts[1], counts[2], counts[3]));
        // All together in no more minutes than when the regions came (GM4 step C8), so that the planner doesn't get worse on today's ground unseen.
        Assert.InRange(minutes.Order().Sum(), 0, together);
    }

    /// <summary>Ten of the 55 trips between the old castle cities are shorter, all through the Low City, and cost as much less; the others are the same to the point.</summary>
    [Fact]
    public void TenCaravanTripsAreShorterAndTheRestTheSame()
    {
        var shorter = new List<string>();
        var cities = Places.Where(p => p.City).Select(p => p.Id).ToList();
        foreach (var (from, i) in cities.Select((c, i) => (c, i)))
            foreach (var to in cities.Skip(i + 1))
            {
                WorldCaravanTrip was = OldRoutes.Caravan(from, to)!, now = Routes.Caravan(from, to)!;
                if (Same(was.Way, now.Way))
                {
                    Assert.Equal((was.Km, was.Fare, was.Minutes), (now.Km, now.Fare, now.Minutes));
                    continue;
                }
                Assert.True(now.Km < was.Km && Middles(now.Way).Any(at => World.RegionAt(at).Id == "low-city"));
                shorter.Add($"{from} {to} {was.Km:0} {now.Km:0} {was.Fare} {now.Fare}");
            }
        Assert.Equal(11, cities.Count);
        Assert.Equal(
        [
            "alderkeep ravenwatch 1239 791 2479 1582", "canopyhold nocturne-keep 1014 712 2028 1423", "canopyhold ravenwatch 1302 264 2603 528", "crownspire ravenwatch 1413 965 2826 1929",
            "greenwatch ravenwatch 1120 671 2239 1342", "lakespire ravenwatch 811 761 1623 1522", "mirewatch nocturne-keep 937 890 1874 1779", "mirewatch ravenwatch 1225 442 2450 884",
            "stormhold ravenwatch 1007 559 2014 1117", "westport ravenwatch 1549 1101 3099 2202",
        ], shorter.Order(StringComparer.Ordinal));
    }

    /// <summary>Where the caravans of the three new castle cities go first, with the km and the fare A6 reckoned.</summary>
    [Theory]
    [InlineData("deepgarden", "westport 132 265, ironfall 184 368, crownspire 269 537")]
    [InlineData("ironfall", "deepgarden 184 368, alderkeep 201 401, westport 316 633")]
    [InlineData("ebbgate", "ravenwatch 122 243, canopyhold 142 285, mirewatch 320 640")]
    public void TheNewCitiesCaravansGoToTheirNeighbours(string from, string first)
    {
        var open = World.Regions.SelectMany(r => r.Record.Places).Where(p => p.Kind == WorldNames.CastleCity).Select(p => p.Id).ToHashSet();
        var trips = Routes.Caravans(open, from, new HashSet<string> { "vampire" });
        Assert.Equal((14, 13), (open.Count, trips.Count));
        Assert.Equal(first, string.Join(", ", trips.Take(3).Select(t => $"{t.To} {t.Km:0} {t.Fare}")));
    }

    /// <summary>To each of the six new settlements and back, from every settlement and site there is: on foot and by carriage a way over allowed ground, there about as fast as back; and from Alderkeep to a hero who has entered no region.</summary>
    [Fact]
    public void TheNewTownsAreReachedFromEverywhere()
    {
        var all = World.Regions.SelectMany(r => r.Record.Places.Select(p => (p.Id, At: r.ToContinent(p.At), Vampires: p.Access is not null)).Concat(r.Record.Sites.Select(s => (s.Id, At: r.ToContinent(s.At), Vampires: false)))).ToArray();
        var towns = all.Where(p => Places.All(o => o.Id != p.Id)).ToArray();
        Assert.Equal(["deepgarden", "skywell", "ironfall", "rimwatch", "ebbgate", "saltstair"], towns.Select(t => t.Id));
        var home = all.Single(p => p.Id == "alderkeep").At;
        // To a hero who knows none of the regions, too (that the road alone leads there: NewRegionTests).
        foreach (var town in towns)
            foreach (var stranger in new[] { new WorldTraveller(Entered: new HashSet<string>()), new(new(Carriage: true), Entered: new HashSet<string>()) })
                Assert.Null(WorldRoutesOracleTests.Fault(World, Routes.Plan(home, town.At, stranger)!, home, town.At, stranger));

        var idle = new ConcurrentBag<WorldRoutes>();
        var wrong = new ConcurrentBag<string>();
        var none = new ConcurrentBag<string>();
        Parallel.ForEach(towns.SelectMany(t => all.Where(o => o.Id != t.Id).SelectMany(o => new[] { (t, o, Carriage: false), (t, o, Carriage: true) })), new ParallelOptions { MaxDegreeOfParallelism = 4 }, asked =>
        {
            var (town, other, carriage) = asked;
            var traveller = new WorldTraveller(new(Carriage: carriage));
            if (!idle.TryTake(out var routes))
                routes = new(World);
            WorldRoute? there = routes.Plan(other.At, town.At, traveller), back = routes.Plan(town.At, other.At, traveller);
            idle.Add(routes);
            if (there is null || back is null)
            {
                if (there != back)
                    wrong.Add($"{other.Id} and {town.Id}: {(there is null ? "no way there" : "no way back")}");
                none.Add($"{(carriage ? "driving" : "on foot")}: {other.Id}");
                return;
            }
            if (Math.Abs(there.Minutes / back.Minutes - 1) > 0.015)
                wrong.Add($"{other.Id} and {town.Id}, {(carriage ? "driving" : "on foot")}: {there.Minutes} minutes there, {back.Minutes} back");
            foreach (var fault in new[] { WorldRoutesOracleTests.Fault(World, there, other.At, town.At, traveller), WorldRoutesOracleTests.Fault(World, back, town.At, other.At, traveller) })
                if (fault is not null)
                    wrong.Add($"{other.Id} and {town.Id} {fault}");
        });
        Assert.Empty(wrong.Order());
        // Each six times: only a boat goes to Cinder Isle, and no carriage to where none ever went (to Nocturne Keep a vampire's alone).
        Assert.Equal(["driving: cairnrest 6", "driving: church-of-talos 6", "driving: emberhaven 6", "driving: hearth-home 6", "driving: nocturne-keep 6", "on foot: emberhaven 6", "on foot: hearth-home 6"], none.GroupBy(n => n).Select(g => $"{g.Key} {g.Count()}").Order(StringComparer.Ordinal).ToArray());
    }
}
