using System.Text.Json;
using Statventure.Game.Data.World;
using Statventure.Game.Data.World.Weather;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>
/// The game's climates and weathers as they are committed: the shares of time come out as the user decided them (GM4-62; the table is
/// Tools/ClimateFit/shares.json), and what else was decided about them holds.
/// </summary>
public class ClimateTests
{
    const double Day = 1440;

    static WorldTables World => WorldDataTests.Committed;

    static readonly Lazy<WeatherRules> Made = new(() => WeatherRecords.Rules(World));

    static WeatherRules Rules => Made.Value;

    /// <summary>What the rules can't reach, and why (Docs/Game/World.md, "Climates"): the most a share may come out above and below the table there.</summary>
    static readonly Dictionary<(string Region, string Weather), (double Below, double Above, string Why)> Off = new()
    {
        [("saffron-expanse", "gale")] = (0, 8, "every sandstorm comes and goes through Gale: the user's GM4-74"),
        [("stoneveil-summit", "frost")] = (12, 1, "the Aurora shows before Frost, and the nights that are clear are few: the user's GM4-73"),
    };

    static readonly JsonElement Table = JsonDocument.Parse(File.ReadAllText(Path.Combine(TestPaths.Packs, "..", "..", "Tools", "ClimateFit", "shares.json"))).RootElement;

    static IEnumerable<(string Id, JsonElement Row)> Rows => Table.GetProperty("regions"u8).EnumerateObject().Select(row => (row.Name, row.Value));

    static WeatherPoint[] Places(string id, JsonElement row) =>
        [.. row.GetProperty("at"u8).EnumerateArray().Select(at => World.Regions[id].ToContinent(new(at[0].GetDouble(), at[1].GetDouble()), World.Continent!.Scale)).Select(at => new WeatherPoint(at.X, at.Y))];

    [Fact]
    public void EveryRegionHasEachWeatherAsOftenAsDecided()
    {
        // 20 years, nine times a day at every place
        const int years = 20;
        var rows = Rows.ToArray();
        Assert.Equal(World.Regions.Keys.Where(id => id != "stormwake-hills").Order(), rows.Select(row => row.Id).Order());
        var wrong = new List<string>();
        var most = new Dictionary<(string, string), (double Below, double Above)>();
        Parallel.ForEach(rows, new ParallelOptions { MaxDegreeOfParallelism = 4 }, () => WeatherRecords.Rules(World), (region, _, rules) =>
        {
            var places = Places(region.Id, region.Row);
            var counts = Enumerable.Range(0, 4).Select(_ => new Dictionary<string, int>()).ToArray();
            for (var i = 0; i < years * 120 * 9; i++)
                foreach (var place in places)
                    if (rules.WeatherAt(20261222, place, i * 160 + 20).Kind.Id is var kind)
                        counts[i / 270 % 4][kind] = counts[i / 270 % 4].GetValueOrDefault(kind) + 1;
            var shares = region.Row.GetProperty("shares"u8);
            for (var season = 0; season < 4; season++)
            {
                double Have(params string[] kinds) => kinds.Sum(kind => counts[season].GetValueOrDefault(kind)) * 100.0 / (270 * years * places.Length);
                double Want(params string[] kinds) => kinds.Sum(kind => shares.TryGetProperty(kind, out var share) ? share[season].GetDouble() : 0);
                // overcast is every front's edge, so it counts with the clear sky; nothing else counts together (GM4-P25)
                Check("clear", Have("clear", "overcast"), Want("clear", "overcast"));
                // the table has no share for the Blood Moon and Starfall: they are decided as nights
                foreach (var kind in World.Weather.Keys.Where(kind => kind is not ("clear" or "overcast" or "blood-moon" or "starfall")))
                    Check(kind, Have(kind), Want(kind));

                void Check(string kind, double have, double want)
                {
                    lock (wrong)
                    {
                        var (below, above) = most.GetValueOrDefault((region.Id, kind));
                        most[(region.Id, kind)] = (Math.Max(below, want - have), Math.Max(above, have - want));
                        var room = Math.Max(3, want * 0.3);
                        var (low, high) = Off.TryGetValue((region.Id, kind), out var off) ? (Math.Max(room, off.Below), Math.Max(room, off.Above)) : (room, room);
                        if (have < want - low || have > want + high)
                            wrong.Add($"{region.Id}, {World.Seasons.Keys.ElementAt(season)}: {kind} {have:0.0} % of the time instead of {want:0.0}");
                    }
                }
            }
            return rules;
        }, _ => { });
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        // an exception that is no longer one goes from the list
        foreach (var (key, off) in Off)
            Assert.True(most[key].Below > 3 || most[key].Above > 3, $"{key} comes out as the table says: {off.Why} is no reason any more");
    }

    [Fact]
    public void TheBloodMoonAndStarfallHaveTheNightsDecided()
    {
        // one night in 12 in three regions and one in 60 elsewhere; one in 30, over the Starpit Plain one in 6 (GM4-51); the Stormwake Hills have neither
        foreach (var region in World.Regions.Keys)
        {
            double Nights(string kind) => World.Climates[World.Regions[region].Climate!].Spells.Where(spell => spell.Weather == kind).Sum(spell => spell.Per30Days);
            var (moon, stars) = region switch
            {
                "stormwake-hills" => (0, 0),
                "bloodstone-coast" or "crimson-divide" or "ancient-battlefield" => (2.5, 1),
                "starpit-plain" => (0.5, 5),
                _ => (0.5, 1.0),
            };
            Assert.Equal((region, moon, stars), (region, Nights("blood-moon"), Nights("starfall")));
        }
    }

    [Fact]
    public void TheFitAimsNowhereOutsideWhatWasDecided()
    {
        var aims = 0;
        foreach (var (id, row) in Rows.Where(row => row.Row.TryGetProperty("aims"u8, out _)))
            foreach (var aim in row.GetProperty("aims"u8).EnumerateObject())
                for (var season = 0; season < 4; season++, aims++)
                {
                    var (decided, aimed) = (row.GetProperty("shares"u8).GetProperty(aim.Name)[season].GetDouble(), aim.Value[season].GetDouble());
                    Assert.True(Math.Abs(aimed - decided) <= Math.Max(3, decided * 0.3), $"{id}: {aim.Name} at {aimed} instead of {decided}");
                }
        Assert.Equal(20, aims);
    }

    [Fact]
    public void TheYearIsFourSeasonsOfThirtyDaysAndAHeroBeginsOnSpringsFirst()
    {
        Assert.Equal(["spring", "summer", "autumn", "winter"], Rules.Year.Seasons.Select(season => season.Id));
        Assert.All(Rules.Year.Seasons, season => Assert.Equal(30, season.Days));
        var date = Rules.Year.DateAt(World.Continent!.StartMinute);
        Assert.Equal(("spring", 1, 1), (date.Season.Id, date.Day, date.Year));
    }

    [Fact]
    public void TheLengthsAreTheOnesDecided()
    {
        // GM4-56: thunder half an hour to three hours, light rain 1 to 10 hours, clouds up to 2 days, a blizzard 3 to 24 hours, a drought days
        var kinds = WeatherRecords.Kinds(World).ToDictionary(kind => kind.Id);
        foreach (var (id, least, most) in new[] { ("thunderstorm", 0.5, 3.0), ("light-rain", 1, 10), ("overcast", 3, 48), ("blizzard", 3, 24) })
            Assert.Equal((least, most), (kinds[id].Lasts!.Least, kinds[id].Lasts!.Most));
        Assert.All(World.Climates.Values.SelectMany(climate => climate.Spells).Where(spell => spell.Weather == "drought"), spell => Assert.Equal((48, 480), (spell.Lasts!.Least, spell.Lasts.Most)));
        // GM4-26: the Heavy Ash and the Ashfall round it reach 400 km
        Assert.Equal((400, 400), (kinds["heavy-ash"].Front!.RadiusLow, kinds["heavy-ash"].Front!.RadiusHigh));
        // GM4-23, on roads and off them
        foreach (var (id, road, off) in new[] { ("heavy-rain", 1, 0.85), ("torrential-rain", 1, 0.7), ("thunderstorm", 1, 0.7), ("snowfall", 0.85, 0.75), ("sandstorm", 0.75, 0.65), ("blizzard", 0.6, 0.5), ("fog", 1, 1), ("clear", 1, 1) })
            Assert.Equal((road, off), (WeatherRules.Slowdown(kinds[id], true), WeatherRules.Slowdown(kinds[id], false)));
    }

    [Fact]
    public void InTheStormwakeHillsItAlwaysRainsAndThundersInAThirdOfTheNightsHours()
    {
        var region = World.Regions["stormwake-hills"];
        var middle = region.ToContinent(new(region.Width / 2, region.Height / 2), World.Continent!.Scale);
        var counts = new Dictionary<(bool Night, string Kind), int>();
        for (double minute = 30; minute < 2400 * Day; minute += 60)
        {
            var key = ((minute / 60 % 24) is >= 20 or < 5, Rules.WeatherAt(3, new(middle.X, middle.Y), minute).Kind.Id);
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }
        Assert.Equal(["heavy-rain", "light-rain", "thunderstorm", "torrential-rain"], counts.Keys.Select(key => key.Kind).Distinct().Order());
        Assert.False(counts.ContainsKey((true, "light-rain")));
        Assert.InRange(counts[(true, "thunderstorm")] / (2400 * 9.0), 0.28, 0.38);
        Assert.InRange(counts[(false, "thunderstorm")] / (2400 * 15.0), 0.06, 0.12);
    }

    [Fact]
    public void TheRiftHasItsGloomAlwaysAndNoOtherPlaceEver()
    {
        var beside = World.Regions["gloamfen-marsh"].ToContinent(new(100, 100), World.Continent!.Scale);
        for (double minute = 0; minute < 240 * Day; minute += 500)
        {
            Assert.Equal("abyssal-gloom", Rules.WeatherAt(3, WeatherRecordsTests.Rift, minute).Kind.Id);
            Assert.NotEqual("abyssal-gloom", Rules.WeatherAt(3, new(beside.X, beside.Y), minute).Kind.Id);
        }
    }

    [Fact]
    public void BanksOfFogComeOffTheWaterInTheNight()
    {
        // GM4-20: born at a shore between 18:00 and 06:00, slow, gone within some hours
        var fronts = new List<WeatherFront>();
        var banks = new Dictionary<(string, double), WeatherFront>();
        for (double minute = 0; minute < 360 * Day; minute += 60)
        {
            Rules.FrontsAt(3, minute, fronts);
            foreach (var front in fronts.Where(front => front.Kind.Id == "fog"))
                banks.TryAdd((front.Region.Id, front.Born), front);
        }
        Assert.True(banks.Count > 500, $"{banks.Count}");
        foreach (var front in banks.Values)
        {
            Assert.True((front.Born / 60 % 24) is >= 18 or < 6);
            Assert.InRange(front.Life, 2 * 60, 15 * 60);
            Assert.InRange(Math.Sqrt(front.VelocityX * front.VelocityX + front.VelocityY * front.VelocityY) * 60 / World.Continent!.UnitsPerKm, 3, 12.001);
        }
    }

    [Fact]
    public void WithTheGamesClimatesNoStepIsSkippedInAYearNorOverABorder()
    {
        var kinds = WeatherRecords.Kinds(World).ToDictionary(kind => kind.Id);
        var chains = kinds.Keys.ToDictionary(id => id, id => Rules.Chain(kinds[id]).Select(kind => kind.Id).ToList());
        chains["clear"] = [];
        bool Skips(string a, string b) => a != b && chains[a].Zip(chains[b]).TakeWhile(pair => pair.First == pair.Second).Count() is var shared && chains[a].Count + chains[b].Count - 2 * shared > 1;
        var changes = 0;
        Parallel.ForEach(World.Regions, new ParallelOptions { MaxDegreeOfParallelism = 4 }, () => WeatherRecords.Rules(World), (region, _, rules) =>
        {
            var at = region.Value.ToContinent(new(region.Value.Width * 0.45, region.Value.Height * 0.55), World.Continent!.Scale);
            var place = new WeatherPoint(at.X, at.Y);
            string Kind(double minute) => rules.WeatherAt(11, place, minute).Kind.Id;
            var before = Kind(0);
            for (double minute = 5; minute < 125 * Day; minute += 5)
            {
                var now = Kind(minute);
                if (now != before)
                    Interlocked.Increment(ref changes);
                Eases(minute - 5, before, minute, now);
                before = now;
            }
            return rules;

            void Eases(double from, string first, double to, string last)
            {
                if (!Skips(first, last))
                    return;
                Assert.True(to - from > 1e-5, $"{region.Key}: from {first} to {last} at the minute {from:R}");
                var half = (from + to) / 2;
                var between = Kind(half);
                Eases(from, first, half, between);
                Eases(half, between, to, last);
            }
        }, _ => { });
        Assert.True(changes > 5000, $"{changes}");

        // over the borders between two regions' middles, a hair to either side
        var world = new WeatherWorld(World);
        var pairs = 0;
        foreach (var link in World.Links.Values)
        {
            var ends = link.Ends.Select(end => end.Region).ToArray();
            WeatherPoint End(int i) => World.Regions[ends[i]] is var region && region.ToContinent(new(region.Width / 2, region.Height / 2), World.Continent!.Scale) is var at ? new(at.X, at.Y) : default;
            WeatherPoint here = End(0), there = End(1);
            var home = world.RegionAt(here);
            for (var i = 0; i < 60; i++)
                if (new WeatherPoint((here.X + there.X) / 2, (here.Y + there.Y) / 2) is var half && world.RegionAt(half) == home)
                    here = half;
                else
                    there = half;
            for (double minute = 0; minute < 480 * Day; minute += 997)
            {
                WeatherAnswer a = Rules.WeatherAt(11, here, minute), b = Rules.WeatherAt(11, there, minute);
                Assert.True(a.Kind == b.Kind && Math.Abs(a.Intensity - b.Intensity) < 1e-6, $"{ends[0]} {a.Kind.Id} {a.Intensity}, {ends[1]} {b.Kind.Id} {b.Intensity} at the minute {minute}");
                pairs++;
            }
        }
        Assert.True(pairs > 9000);
    }

    [Fact]
    public void TheTablesPlacesLieWellInsideTheirRegions()
    {
        // the shares hold more than 30 km from another region (GM4-P29); the mountains and Cinder Isle's neighbours by their whole land
        var world = new WeatherWorld(World);
        foreach (var (id, row) in Rows)
        {
            var home = World.Regions.Keys.ToList().IndexOf(id);
            var places = Places(id, row);
            Assert.InRange(places.Length, 6, 12);
            foreach (var place in places)
            {
                Assert.Equal(home, world.RegionAt(place));
                Assert.True(id != "gloamfen-marsh" || world.InsideZone(home, "abyssal-rift", place) < -1);
                if (!row.TryGetProperty("mountain"u8, out _))
                    Assert.All(Enumerable.Range(0, World.Regions.Count).Where(other => other != home), other => Assert.True(world.DistanceTo(other, home, place) > WeatherRules.BorderReach, $"{id}: {place}"));
            }
            // the shares of every season are the whole time
            for (var season = 0; season < 4; season++)
                Assert.Equal(100, row.GetProperty("shares"u8).EnumerateObject().Sum(share => share.Value[season].GetDouble()), 0.6);
        }
    }
}
