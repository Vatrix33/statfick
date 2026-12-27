using Statventure.Game.Data.World;
using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>The weather's inputs from the world's records (<see cref="WeatherRecords"/>), and what the weather asks the regions' records (<see cref="WeatherWorld"/>).</summary>
public class WeatherRecordsTests
{
    static WorldTables World => WorldDataTests.Committed;

    static int Region(string id) => World.Regions.Keys.ToList().IndexOf(id);

    /// <summary>A place of a region by the parts of its map's width and height, on the continent.</summary>
    static WeatherPoint At(string id, double x, double y)
    {
        var region = World.Regions[id];
        var at = region.ToContinent(new(region.Width * x, region.Height * y), World.Continent!.Scale);
        return new(at.X, at.Y);
    }

    [Fact]
    public void AWeathersRecordGoesOverFieldByField()
    {
        var kind = WeatherRecords.Kind("squall", new()
        {
            Name = "Squall", Order = 7, Rank = 8, EasesTo = "gale", Elsewhere = "fog", Front = new() { RadiusLow = 1, RadiusHigh = 2, SpeedLow = 3, SpeedHigh = 4, LifeLow = 5, LifeHigh = 6 },
            Lasts = new() { Least = 9, Usual = 10, Most = 11 }, RoadSpeed = 0.5, OffRoadSpeed = 0.25, Heights = [new() { Above = 0.75, Becomes = "hail" }, new() { Above = 0.875, Becomes = "frost" }],
        });
        Assert.Equal(("squall", 7, 8, "gale", "fog", 0.5, 0.25), (kind.Id, kind.Order, kind.Rank, kind.EasesTo, kind.Elsewhere, kind.RoadSpeed, kind.OffRoadSpeed));
        Assert.Equal(new(1, 2, 3, 4, 5, 6), kind.Front);
        Assert.Equal(new(9, 10, 11), kind.Lasts);
        Assert.Equal([new(0.75, "hail"), new(0.875, "frost")], kind.Heights);
        var still = WeatherRecords.Kind("still", new() { Name = "Still" });
        Assert.Equal((null, null, null, null), (still.Front, still.Lasts, still.EasesTo, still.Elsewhere));
    }

    [Fact]
    public void AClimatesRecordGoesOverFieldByFieldAndItsPlacesOntoTheContinent()
    {
        var region = new WorldRegion { Name = "Anywhere", Origin = new(1000, -500), Start = new(0, 0) };
        var climate = WeatherRecords.Climate(new()
        {
            Fronts = new Dictionary<string, double> { ["gale"] = 1.5 },
            Seasons = new Dictionary<string, WorldClimateSeason> { ["winter"] = new() { Fronts = new Dictionary<string, double> { ["gale"] = 3 } } },
            LettingIn = new Dictionary<string, double> { ["hail"] = 0.25 },
            Standing = new() { Shares = new Dictionary<string, double> { ["fog"] = 40 }, Hours = 6 },
            Rule = new() { AtLeast = "light-rain", AtMost = "thunderstorm", NightSteps = 2, NightFrom = 21, NightUntil = 4 },
            Spells =
            [
                new() { Weather = "fog", Per30Days = 5, Seasons = new Dictionary<string, double> { ["autumn"] = 8 }, From = 19, Lasts = new() { Least = 1, Usual = 2, Most = 3 }, Zones = ["fen"], ClearSkyOnly = true },
                new() { Weather = "frost", Always = true, SameEverywhere = true },
            ],
            Sources =
            [
                new()
                {
                    Weather = "fog", Places = [new() { At = new(10, 20) }, new() { At = new(30, 40), Wind = new() { From = 45, Spread = 5 } }], Per30Days = 6, Seasons = new Dictionary<string, double> { ["winter"] = 9 },
                    From = 18, Until = 6, Wind = new() { From = 90, Spread = 15 },
                },
            ],
            Wind = new() { From = 180, Spread = 25 },
        }, region, 2);
        Assert.Equal(1.5, climate.Fronts["gale"]);
        Assert.Equal(3, climate.Seasons["winter"]["gale"]);
        Assert.Equal(0.25, climate.LettingIn["hail"]);
        Assert.Equal((40, 6), (climate.Standing!.Shares["fog"], climate.Standing.Hours));
        Assert.Equal(new("light-rain", "thunderstorm", 2, 21, 4), climate.Rule);
        Assert.Equal(new(180, 25), climate.Wind);
        Assert.Equal(2, climate.Spells.Count);
        Assert.Equal(("fog", 5, 8, false, 19, true, false), (climate.Spells[0].Weather, climate.Spells[0].Per30Days, climate.Spells[0].Seasons["autumn"], climate.Spells[0].Always, climate.Spells[0].From, climate.Spells[0].ClearSkyOnly, climate.Spells[0].SameEverywhere));
        Assert.Equal((new WeatherLasts(1, 2, 3), "fen"), (climate.Spells[0].Lasts, Assert.Single(climate.Spells[0].Zones)));
        Assert.Equal(("frost", true, null, null, false, true), (climate.Spells[1].Weather, climate.Spells[1].Always, climate.Spells[1].From, climate.Spells[1].Lasts, climate.Spells[1].ClearSkyOnly, climate.Spells[1].SameEverywhere));
        var source = Assert.Single(climate.Sources);
        Assert.Equal(("fog", 6, 9, 18, 6, new WeatherWind(90, 15)), (source.Weather, source.Per30Days, source.Seasons["winter"], source.From, source.Until, source.Wind));
        Assert.Equal([new(new(1020, -460)), new(new(1060, -420), new(45, 5))], source.Places);
        var empty = WeatherRecords.Climate(new(), region, 2);
        Assert.Equal((null, null, null), (empty.Standing, empty.Rule, empty.Wind));
    }

    [Fact]
    public void TheRegionsLieWhereTheirMapsDoInTheirOrder()
    {
        var regions = WeatherRecords.Regions(World);
        Assert.Equal(World.Regions.Keys, regions.Select(region => region.Id));
        foreach (var region in regions)
        {
            var (low, high) = (At(region.Id, 0, 0), At(region.Id, 1, 1));
            Assert.Equal((low.X, low.Y), (region.X0, region.Y0));
            Assert.Equal((high.X, high.Y), (region.X1, region.Y1));
        }
        Assert.Equal(World.Seasons.Select(season => new WeatherSeason(season.Key, season.Value.Days, season.Value.SnowLine)), WeatherRecords.Seasons(World));
    }

    [Fact]
    public void ARegionWhoseClimateIsNotThereIsNamed()
    {
        using var world = new TestWorld();
        world.Write(WorldNames.RegionPath("alder-vale"), World.Regions["alder-vale"] with { Climate = "nowhere" });
        var problem = Assert.Throws<ArgumentException>(() => WeatherRecords.Regions(WorldTables.Load(world.Data)));
        Assert.Contains("\"alder-vale\" has the climate \"nowhere\"", problem.Message);
    }

    [Fact]
    public void APlaceBelongsToTheNearestRegionAndTheWayToAnotherEndsAtTheirBorder()
    {
        var world = new WeatherWorld(World);
        foreach (var id in World.Regions.Keys)
            Assert.Equal(Region(id), world.RegionAt(At(id, 0.5, 0.5)));
        // every step of a walk from each region's middle to each other's: the way to the region ahead never jumps and is 0 where one goes over into it
        var regions = World.Regions.Keys.ToList();
        var borders = 0;
        foreach (var (a, b) in from a in regions from b in regions where a != b select (a, b))
        {
            WeatherPoint from = At(a, 0.5, 0.5), to = At(b, 0.5, 0.5);
            var length = Math.Sqrt((to.X - from.X) * (to.X - from.X) + (to.Y - from.Y) * (to.Y - from.Y));
            var steps = (int)(length / 40) + 1;
            WeatherPoint On(double part) => new(from.X + (to.X - from.X) * part, from.Y + (to.Y - from.Y) * part);
            for (var i = 0; i < steps; i++)
            {
                double early = (double)i / steps, late = (i + 1.0) / steps;
                int here = world.RegionAt(On(early)), there = world.RegionAt(On(late));
                if (here == there)
                {
                    if (here != Region(b))
                        Assert.InRange(Math.Abs(world.DistanceTo(Region(b), here, On(early)) - world.DistanceTo(Region(b), here, On(late))), 0, 2 * 40 / 13.3 + 0.01);
                    continue;
                }
                for (var j = 0; j < 50; j++)
                {
                    var half = (early + late) / 2;
                    if (world.RegionAt(On(half)) == here)
                        early = half;
                    else
                        late = half;
                }
                there = world.RegionAt(On(late));
                Assert.Equal(0, world.DistanceTo(there, here, On(early)), 1e-6);
                Assert.Equal(0, world.DistanceTo(here, there, On(late)), 1e-6);
                borders++;
            }
        }
        Assert.True(borders > 500, $"{borders}");
    }

    [Fact]
    public void BetweenTwoMapsTheWayIsToTheMiddleOfTheGapAndThatBelongsToTheFirst()
    {
        var world = new WeatherWorld(World);
        var (regions, units) = (WeatherRecords.Regions(World), World.Continent!.UnitsPerKm);
        int gaps = 0, ties = 0;
        for (var a = 0; a < regions.Count; a++)
            for (var b = 0; b < regions.Count; b++)
            {
                WeatherRegion west = regions[a], east = regions[b];
                double gap = east.X0 - west.X1, top = Math.Max(west.Y0, east.Y0), bottom = Math.Min(west.Y1, east.Y1);
                if (gap <= 0 || gap > 60 * units || top >= bottom)
                    continue;
                WeatherPoint In(double part) => new(west.X1 + gap * part, (top + bottom) / 2);
                if (world.RegionAt(In(0.1)) != a || world.RegionAt(In(0.9)) != b)
                    continue;
                foreach (var part in new[] { 0.1, 0.25, 0.4 })
                {
                    Assert.Equal(gap * (0.5 - part) / units, world.DistanceTo(b, a, In(part)), 1e-9);
                    Assert.Equal(gap * (0.5 - part) / units, world.DistanceTo(a, b, In(1 - part)), 1e-9);
                }
                // inside its own map too, 20 km from the edge
                var inside = new WeatherPoint(west.X1 - 20 * units, (top + bottom) / 2);
                if (Math.Min(inside.Y - west.Y0, west.Y1 - inside.Y) > 20 * units)
                    Assert.Equal(gap / units / 2 + 20, world.DistanceTo(b, a, inside), 1e-9);
                gaps++;
                var middle = In(0.5);
                if (middle.X - west.X1 != east.X0 - middle.X)
                    continue;
                Assert.Equal(Math.Min(a, b), world.RegionAt(middle));
                ties++;
            }
        Assert.True(gaps > 5 && ties > 2, $"{gaps} gaps, {ties} with a place as near to both");
    }

    [Fact]
    public void TheMountainsClimbFromTheFoothillsToTheSummitWithoutAStep()
    {
        var world = new WeatherWorld(World);
        // the numbers of the design (Docs/Game/World.md, "Which events move")
        Assert.Equal(0.206, world.HeightAt(Region("stoneveil-foothills"), At("stoneveil-foothills", 0.5, 0)), 0.001);
        Assert.Equal(0.287, world.HeightAt(Region("high-stoneveil"), At("high-stoneveil", 0.5, 1)), 0.001);
        Assert.Equal(0.713, world.HeightAt(Region("high-stoneveil"), At("high-stoneveil", 0.2, 0)), 0.001);
        Assert.Equal(1, world.HeightAt(Region("stoneveil-summit"), At("stoneveil-summit", 0.5, 0)), 0.01);
        Assert.Equal(0, world.HeightAt(Region("alder-vale"), At("alder-vale", 0.5, 0)));
        // from one region into the next, each asked a little outside its map
        foreach (var (lower, upper) in new[] { ("stoneveil-foothills", "high-stoneveil"), ("high-stoneveil", "stoneveil-summit") })
        {
            var between = new WeatherPoint(At(upper, 0.5, 1).X, (At(upper, 0.5, 1).Y + At(lower, 0.5, 0).Y) / 2);
            Assert.Equal(world.HeightAt(Region(lower), between), world.HeightAt(Region(upper), between), 0.005);
        }
    }

    [Fact]
    public void APlaceLiesInsideTheFirstZoneThatHoldsItAndInNoneOnALake()
    {
        var world = new WeatherWorld(World);
        var scale = World.Continent!.Scale;
        var zones = 0;
        foreach (var (id, region) in World.Regions)
        {
            for (var y = 0.02; y < 1; y += 0.06)
                for (var x = 0.02; x < 1; x += 0.06)
                {
                    var local = new WorldPoint(x * region.Width, y * region.Height);
                    var on = region.ToContinent(local, scale);
                    var river = region.Rivers.Any(river => Way(river.Points(), local) <= region.RiverReach);
                    var expected = region.Lakes.Any(lake => lake.Holds(local)) ? null : region.Zones.First(zone => zone.Shapes.Count == 0 || zone.Shapes.Any(shape => shape.Holds(local, river))).Id;
                    foreach (var zone in region.Zones)
                    {
                        var inside = world.InsideZone(Region(id), zone.Id, new(on.X, on.Y));
                        Assert.True(zone.Id == expected ? inside > -1e-9 : inside < 1e-9, $"{id} {local}: {zone.Id} {inside}, {expected}");
                    }
                    zones++;
                }
            // past the map's edge as at the edge, and nowhere a zone the region doesn't have
            Assert.All(region.Zones, zone => Assert.Equal(world.InsideZone(Region(id), zone.Id, At(id, 0, 0.5)), world.InsideZone(Region(id), zone.Id, At(id, -0.3, 0.5))));
            Assert.Equal(double.NegativeInfinity, world.InsideZone(Region(id), "nowhere", At(id, 0.5, 0.5)));
        }
        Assert.True(zones > 5000);
        // the Rift's oval is 88 of the region's units high to either side of its middle, at 1.4 of the continent's each
        Assert.Equal(88 * scale / World.Continent.UnitsPerKm, world.InsideZone(Region("gloamfen-marsh"), "abyssal-rift", Rift), 1e-9);
        // a lake with an island: water, shore, land
        var (at, lake) = World.Regions.SelectMany(region => region.Value.Lakes.Select(lake => (region.Key, lake))).First(entry => entry.lake.Islands.Count > 0);
        double Highest(WorldPoint point) => World.Regions[at].ToContinent(point, scale) is var on ? World.Regions[at].Zones.Max(zone => world.InsideZone(Region(at), zone.Id, new(on.X, on.Y))) : 0;
        Assert.True(Highest(lake.Islands[0].At) > 0);
        Assert.True(Highest(new(lake.At.X, lake.At.Y - lake.Ry * 1.05)) > 0);
        Assert.Contains(Enumerable.Range(0, 40), i => Highest(new(lake.At.X + lake.Rx * 0.9 * Math.Cos(i * 0.157), lake.At.Y + lake.Ry * 0.9 * Math.Sin(i * 0.157))) < 0);
    }

    [Fact]
    public void AZonesDepthChangesNowhereWithoutTheWay()
    {
        // no quicker than one walks, along two lines across each region
        var world = new WeatherWorld(World);
        var (inside, outside) = (0, 0);
        foreach (var (id, region) in World.Regions)
            foreach (var zone in region.Zones)
                foreach (var (from, to) in new[] { (At(id, 0.05, 0.1), At(id, 0.95, 0.9)), (At(id, 0.1, 0.95), At(id, 0.9, 0.05)) })
                {
                    var length = Math.Sqrt(Math.Pow(to.X - from.X, 2) + Math.Pow(to.Y - from.Y, 2)) / World.Continent!.UnitsPerKm;
                    double At(double part) => world.InsideZone(Region(id), zone.Id, new(from.X + (to.X - from.X) * part, from.Y + (to.Y - from.Y) * part));
                    var before = At(0);
                    for (var i = 1; i <= 400; i++)
                    {
                        var now = At(i / 400.0);
                        if (!double.IsInfinity(now) || !double.IsInfinity(before))
                            Assert.InRange(Math.Abs(now - before), 0, length / 400 * 1.0001);
                        inside += now > 0 ? 1 : 0;
                        outside += now < 0 ? 1 : 0;
                        before = now;
                    }
                }
        Assert.True(inside > 5000 && outside > 5000, $"{inside} inside, {outside} outside");
    }

    static double Way(IReadOnlyList<WorldPoint> path, WorldPoint point) => Enumerable.Range(1, path.Count - 1).Min(i =>
    {
        double dx = path[i].X - path[i - 1].X, dy = path[i].Y - path[i - 1].Y, length = dx * dx + dy * dy;
        var part = length == 0 ? 0 : Math.Clamp(((point.X - path[i - 1].X) * dx + (point.Y - path[i - 1].Y) * dy) / length, 0, 1);
        return Math.Sqrt(Math.Pow(path[i - 1].X + dx * part - point.X, 2) + Math.Pow(path[i - 1].Y + dy * part - point.Y, 2));
    });

    /// <summary>The middle of the Rift's own zone.</summary>
    internal static WeatherPoint Rift
    {
        get
        {
            var region = World.Regions["gloamfen-marsh"];
            var shape = (WorldShape.Ellipse)region.Zones.Single(zone => zone.Id == "abyssal-rift").Shapes[0];
            var at = region.ToContinent(shape.At, World.Continent!.Scale);
            return new(at.X, at.Y);
        }
    }
}
