using System.Security.Cryptography;
using System.Text.Json;
using static Statventure.Game.Tests.OldWorld;

namespace Statventure.Game.Tests;

/// <summary>
/// The frozen old world read back (GM4 step A1; <see cref="OldWorld"/>): how many of everything and in what order, and
/// values looked up by hand in the old source (old-game/scripts/world-engine.js, world-region-data.js,
/// continent-engine.js, encounter-engine.js), so a slip in the reading isn't taken for the old world by the rules' tests.
/// </summary>
public class OldWorldTests
{
    [Fact]
    public void TheRegionsStandInTheOldOrderWithAllTheirParts()
    {
        // Settlements, sites, roads, exits and zones of each, in the order of WorldRules.regions.
        string[] expected =
        [
            "alder-vale 4 0 5 2 4", "stoneveil-foothills 3 0 3 3 4", "high-stoneveil 1 0 1 2 5", "stoneveil-summit 0 0 1 1 5", "verdant-reach 2 0 2 2 4", "sunward-coast 3 0 2 1 5", "cinder-isle 1 1 1 0 5",
            "stormwake-hills 3 1 2 3 4", "gloamfen-marsh 2 0 2 2 5", "verdigris-jungle 1 0 1 1 5", "mirrormere-basin 1 1 5 2 5", "saffron-expanse 2 0 3 3 5", "deep-desert 1 0 1 1 5", "crimson-divide 1 0 1 2 6",
            "bloodstone-coast 1 0 1 2 5", "ancient-battlefield 0 0 4 2 6", "duskpine-forest 1 0 1 1 5", "uncharted-highlands 0 0 0 0 1", "uncharted-steppe 0 0 0 0 1", "uncharted-delta 0 0 0 0 1",
        ];
        Assert.Equal(expected, Regions.Select(r => $"{r.Id} {r.Settlements.Count} {r.Sites.Count} {r.Roads.Count} {r.Exits.Count} {r.Ground.Zones.Count}"));
        Assert.Equal(Constants.Order, Regions.Select(r => r.Id));
        Assert.Equal(["uncharted-highlands", "uncharted-steppe", "uncharted-delta"], Regions.Where(r => r.Uncharted).Select(r => r.Id));
        Assert.Equal(["alder-vale", "stoneveil-foothills"], Regions.Where(r => r.River.Count > 0).Select(r => r.Id));
        // A point between two regions goes by another order: the coast and the isle before the Verdant Reach.
        Assert.Equal(["stoneveil-summit", "sunward-coast", "cinder-isle", "verdant-reach"], Constants.TieOrder.Skip(3).Take(4));
        Assert.Equal(Constants.Order.Order(StringComparer.Ordinal), Constants.TieOrder.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void PlacesRoadsAndExitsAreTheOldSources()
    {
        var vale = Get("alder-vale");
        Assert.Equal("The Alder Vale", vale.Name);
        Assert.Equal(new Point(420, 490), vale.Start);
        Assert.Equal(["alderkeep Castle city 420,490", "millhaven Town 1110,225", "willowford Town 1190,795", "briarfield Town 295,835"], vale.Settlements.Select(s => $"{s.Id} {s.Kind} {s.At.X},{s.At.Y}"));
        Assert.Equal(new Point(420, 490), vale.Roads[0][0]);
        var north = vale.Exits[0];
        Assert.Equal(("north-road", "Road to Stoneveil", "stoneveil-foothills"), (north.Id, north.Name, north.Target));
        Assert.Equal((new Point(1120, 20), new Point(1120, 68), new Point(1120, 948)), (north.At, north.Retreat, north.TargetPoint));
        Assert.Equal("Travel north to the Stoneveil Foothills?", north.Raw.GetProperty("prompt").GetString());

        var keep = Assert.Single(Get("bloodstone-coast").Settlements);
        Assert.Equal(("Nocturne Keep", "vampire", new Point(1240, 794)), (keep.Name, keep.RequiredClass, keep.At));
        Assert.Equal(["nocturne-keep"], Regions.SelectMany(r => r.Settlements).Where(s => s.RequiredClass != null).Select(s => s.Id));
        Assert.Equal(["church-of-talos 38", "institute-of-magic 46", "hearth-home 38"], new[] { "stormwake-hills", "mirrormere-basin", "cinder-isle" }.Select(id => Get(id).Sites[0]).Select(s => $"{s.Id} {s.Radius}"));
        Assert.Equal([("seabridge", new Boat("cinder-isle", "emberhaven", 756)), ("emberhaven", new Boat("sunward-coast", "seabridge", 756))],
            Regions.SelectMany(r => r.Settlements).Where(s => s.Boat != null).Select(s => (s.Id, s.Boat!)));
    }

    [Fact]
    public void AZonesGroundIsReadInTheOrderItIsAsked()
    {
        var vale = Get("alder-vale").Ground;
        Assert.Equal((13, 27, 5, 110, null), (vale.RoadReach, vale.RiverReach, vale.PlaceSpeed, vale.NearTown, vale.Carriage));
        Assert.Equal(["River 2 False False", "Deep Forest 5 False False", "Forest 5 False False", "Plains 5 True True"], vale.Zones.Select(z => $"{z.Name} {z.Speed} {z.Carriage} {z.NearTown}"));
        Assert.IsType<Shape.River>(Assert.Single(vale.Zones[0].Shapes));
        Assert.Equal([new Shape.Ellipse(365, 213, 125, 72)], vale.Zones[1].Shapes);
        Assert.Equal([new Shape.Ellipse(365, 213, 270, 155), new Shape.Ellipse(1345, 512, 145, 115)], vale.Zones[2].Shapes);
        Assert.Empty(vale.Zones[3].Shapes);

        // The Foothills' Mountainfoot is all north of y 315 (world-region-data.js, mountainfoot).
        Assert.Contains(new Shape.Box(null, null, null, Get("stoneveil-foothills").Raw.GetProperty("mountainfoot").GetProperty("y").GetDouble()), Get("stoneveil-foothills").Ground.Zones.Single(z => z.Name == "Mountainfoot").Shapes);
        Assert.Equal("The carriage stays on the mainland.", Get("cinder-isle").Ground.Carriage);
        Assert.Null(Get("verdant-reach").Ground.NearTown);

        Assert.Equal(["Town 1-1 True", "Road 1-1 True", "Plains - near Town 1-3 False", "Plains 2-7 False", "River 3-8 False", "Forest 5-11 False", "Deep Forest 10-15 False"],
            Get("alder-vale").Levels.Select(l => $"{l.Key} {l.Value.Minimum}-{l.Value.Maximum} {l.Value.Safe}"));
        Assert.All(Regions.Where(r => !r.Uncharted), r => Assert.NotEmpty(r.Levels));
    }

    [Fact]
    public void EachLinkJoinsTwoExitsThatLeadToEachOther()
    {
        Assert.Equal(15, Links.Count);
        Assert.Equal(("alder-vale", "stoneveil-foothills", "north-road"), (Links[0].From, Links[0].To, Links[0].FromExit));
        var joined = new HashSet<(string, string)>();
        foreach (var link in Links)
        {
            Region from = Get(link.From), to = Get(link.To);
            Exit there = from.Exits.Single(e => e.Id == link.FromExit), back = to.Exits.Single(e => e.Id == link.ToExit);
            Assert.Equal((link.To, link.From), (there.Target, back.Target));
            Assert.True(joined.Add((link.From, link.FromExit)) && joined.Add((link.To, link.ToExit)));
            // Its line runs from one region's half to the other's, over the middle: each half ends there, seen from its region.
            Near(from.ToContinent(link.FromHalf[^1]), link.Middle);
            Near(to.ToContinent(link.ToHalf[^1]), link.Middle);
            Near(from.ToContinent(link.FromHalf[0]), link.Path[0]);
            Near(to.ToContinent(link.ToHalf[0]), link.Path[^1]);
        }
        Assert.Equal(Regions.Sum(r => r.Exits.Count), joined.Count);
    }

    static void Near(Point expected, Point actual) => Assert.True(Math.Abs(expected.X - actual.X) < 1e-9 && Math.Abs(expected.Y - actual.Y) < 1e-9, $"{expected} is not {actual}");

    [Fact]
    public void TheLandIsTheOldFilesCellByCell()
    {
        Assert.Equal((-7200, -6100, 16, 1150, 1069, 2), (Land.X0, Land.Y0, Land.Step, Land.Columns, Land.Rows, Land.Unit));
        // The digest is of the old decoder's own cells (continent-engine.js), so every one is the same.
        Assert.Equal(Land.Digest, Convert.ToHexStringLower(SHA256.HashData(Land.Bytes)));
        var stamped = WorldOracle.Cases("world-land", "stamped").Single().Output;
        Assert.Equal(304216, stamped.GetProperty("landBefore").GetInt32());
        Assert.Equal(304216, Enumerable.Range(0, Land.Rows).Sum(row => Enumerable.Range(0, Land.Columns).Count(column => Land.At(column, row) > 0)));
        // The north-west corner is open sea, as deep as the file goes; Alderkeep (588, 686) is land.
        Assert.Equal(-254, Land.At(0, 0));
        Assert.True(Land.At((588 + 7200) / 16, (686 + 6100) / 16) > 0);
    }

    [Fact]
    public void TheConstantsAreTheOldSources()
    {
        var c = Constants;
        Assert.Equal((1.4, 40 / 3.0, 1600, 1000, 600, 280), (c.Scale, c.UnitsPerKm, c.Width, c.Height, c.Reach, c.RoadGap));
        Assert.Equal([55, 150, 110, 60, 80, 80], new[] { "road", "castle", "town", "site", "exit", "start" }.Select(k => c.Keep[k]));
        Assert.Equal([0.5, 1, 1.5, 2], c.TimeSpeeds);
        Assert.Equal((21, 2, 50000, 2, 1.5), (c.CaravanKmPerHour, c.CaravanSilverPerKm, c.CarriagePrice, c.CarriageOnRoad, c.CarriageOffRoad));
        Assert.Equal(["high-stoneveil", "stoneveil-summit"], c.CarriageMountainRoads);
        Assert.Equal(["cinder-isle"], c.CarriageIslands);
        Assert.Equal((21, "Town"), (c.CarriageOpenZones.Count, c.CarriageOpenZones[0]));
        Assert.Equal((11, "alderkeep"), (c.CastleCities.Count, c.CastleCities[0]));
        Assert.Equal(c.CastleCities.Order(StringComparer.Ordinal), Regions.SelectMany(r => r.Settlements).Where(s => s.Kind == "Castle city").Select(s => s.Id).Order(StringComparer.Ordinal));
        Assert.Equal((480, "alder-vale"), (c.Start.GetProperty("minutes").GetInt32(), c.Start.GetProperty("regionId").GetString()));
        // Each region's place on the continent: Alder Vale is its corner, the Summit the farthest north.
        Assert.Equal((new Point(0, 0), new Point(-406, -5100)), (Get("alder-vale").Origin, Get("stoneveil-summit").Origin));
        Assert.Equal(new Point(588, 686), Get("alder-vale").ToContinent(new(420, 490)));
    }

    [Fact]
    public void APointIsReadInBothItsForms()
    {
        using var json = JsonDocument.Parse("""[{ "x": 1.5, "y": -2, "id": "a" }, [1.5, -2]]""");
        Assert.All(json.RootElement.EnumerateArray(), value => Assert.Equal(new Point(1.5, -2), PointOf(value)));
    }
}
