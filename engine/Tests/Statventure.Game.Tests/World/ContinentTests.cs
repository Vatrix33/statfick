using System.Text.Json;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// The continent's rules where the old game has no answer to hold them to (GM4 step B1): regions it never had, ground past its
/// map, the order of regions a mod changes, where a beaten hero goes, and the distances the weather and the wild ask for.
/// </summary>
public class ContinentTests
{
    static WorldTables Game => WorldDataTests.Committed;
    static Continent World => WorldDataTests.Continent;

    static Continent With(Action<TestWorld> change)
    {
        using var world = new TestWorld();
        change(world);
        return new(WorldTables.Load(world.Data));
    }

    // ---------------- Whose ground ----------------

    /// <summary>A map's edges and corners are the region's own; a point as near to two maps is the first one's in their order, whichever that is.</summary>
    [Fact]
    public void AMapsEdgesAndCornersAreItsOwn()
    {
        foreach (var region in World.Regions)
        {
            foreach (var (x, y) in new[] { (region.X0, region.Y0), (region.X1, region.Y0), (region.X0, region.Y1), (region.X1, region.Y1), ((region.X0 + region.X1) / 2, region.Y0), (region.X1, (region.Y0 + region.Y1) / 2) })
            {
                Assert.Same(region, World.RegionAt(new(x, y)));
                Assert.Equal(0, region.Outside(new(x, y)));
            }
            Assert.Equal((region.X0, region.Y0), (region.ToContinent(default).X, region.ToContinent(default).Y));
        }
    }

    [Fact]
    public void GroundAsNearToTwoRegionsIsTheFirstOnes()
    {
        // Half way between the Vale (its map's top at y 0) and the Foothills (their map's bottom at y -300).
        WorldPoint between = new(800, -150);
        Assert.Equal("alder-vale", World.RegionAt(between).Id);
        var turned = With(w => w.Write(WorldNames.RegionPath("alder-vale"), Game.Regions["alder-vale"] with { Order = 1000 }));
        Assert.Equal("stoneveil-foothills", turned.RegionAt(between).Id);
        Assert.Equal("alder-vale", turned.RegionAt(between with { Y = -149.999 }).Id);
        Assert.Equal(["alder-vale"], turned.Regions.TakeLast(1).Select(r => r.Id));
    }

    [Theory]
    [InlineData(-1e7, 0)]
    [InlineData(1e7, 1e7)]
    [InlineData(0, 1e300)]
    [InlineData(0, -1e7)]
    public void FarPastTheMapIsWaterOfTheNearestRegion(double x, double y)
    {
        var ground = World.GroundAt(new(x, y));
        Assert.Equal((ContinentTerrain.Water, ContinentZoneKind.Water, 0.1, ground.Region.Record.CarriageBarred ?? "The carriage cannot cross water."), (ground.Terrain, ground.Zone.Kind, ground.Speed, ground.CarriageRefusal));
        Assert.True(World.LandAt(new(x, y)) < 0);
        Assert.Same(World.RegionAt(new(x, y)), ground.Region);
    }

    // ---------------- What the ground says ----------------

    [Fact]
    public void TheGroundTellsItsLevelsItsPlaceAndItsNames()
    {
        ContinentGround At(string region, double x, double y, params string[] classes) => World.GroundAt(World.Region(region), new(x, y), default, classes.ToHashSet());
        var town = At("alder-vale", 420, 490);
        Assert.Equal((ContinentZoneKind.Town, "alderkeep", true, null, null), (town.Zone.Kind, town.Place!.Id, town.Zone.Safe, town.Zone.Levels, town.Zone.Id));
        var road = World.GroundAt(World.Region("alder-vale"), Game.Regions["alder-vale"].Roads[0].Points()[20]);
        Assert.Equal((ContinentTerrain.Road, "Road", true), (road.Terrain, road.Zone.Name, road.Zone.Safe));

        // Every zone of every region is met at a point of its own shapes with its levels, or its near-town ones.
        var met = 0;
        foreach (var region in World.Regions)
            foreach (var zone in region.Record.Zones)
                foreach (var ellipse in zone.Shapes.OfType<WorldShape.Ellipse>())
                {
                    var ground = World.GroundAt(region, ellipse.At);
                    if (ground.Zone.Wild != zone)
                        continue;
                    Assert.Equal((zone.Id, zone.Speed, ground.Zone.Name == zone.Name ? zone.Levels : zone.NearTown!.Levels, false), (ground.Zone.Id, ground.Zone.Speed, ground.Zone.Levels, ground.Zone.Safe));
                    Assert.Same(ellipse, ground.Shape);
                    met++;
                }
        Assert.True(met >= 20, $"only {met} zones met");

        // Near a town a zone has its own levels there, up to and with 110 from the town's middle.
        var near = new HashSet<string>();
        foreach (var region in World.Regions.Where(r => r.Record.Zones.Any(z => z.NearTown is not null)))
            foreach (var place in region.Record.Places)
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    ContinentGround On(double away) => World.GroundAt(region, new(place.At.X + dx * away, place.At.Y + dy * away));
                    var reach = region.Record.NearTown;
                    if (On(reach) is not { Zone: { Kind: ContinentZoneKind.Wild, Wild.NearTown: { } own } zone } || On(reach + 0.001).Zone is not { Kind: ContinentZoneKind.Wild } beyond || beyond.Wild != zone.Wild)
                        continue;
                    Assert.Equal((zone.Wild!.Name + " - near Town", own.Levels, zone.Wild.Id), (zone.Name, zone.Levels, zone.Id));
                    Assert.Equal((zone.Wild.Name, zone.Wild.Levels), (beyond.Name, beyond.Levels));
                    near.Add($"{region.Id} {zone.Name}");
                }
        Assert.True(near.Count >= 3, string.Join(", ", near));

        var closed = Game.Regions["bloodstone-coast"].Places.Single(p => p.Access is not null);
        var outside = At("bloodstone-coast", closed.At.X, closed.At.Y);
        Assert.Equal((ContinentZoneKind.Closed, closed.Access!.Zone, closed.Access.Levels, false, closed.Id), (outside.Zone.Kind, outside.Zone.Id, outside.Zone.Levels, outside.Zone.Safe, outside.Place!.Id));
        Assert.Equal(ContinentZoneKind.Town, At("bloodstone-coast", closed.At.X, closed.At.Y, closed.Access.Class).Zone.Kind);
        Assert.Equal(ContinentZoneKind.Closed, At("bloodstone-coast", closed.At.X, closed.At.Y, "bard").Zone.Kind);

        var river = Game.Regions["alder-vale"].Rivers[0];
        var ford = river.Points().First(p => World.GroundAt(World.Region("alder-vale"), p).Terrain == ContinentTerrain.River);
        Assert.Equal(river.Name, World.GroundAt(World.Region("alder-vale"), ford).River);
        // The ground's speed, the bonus everywhere, the river's: added in this order, which shows in the last bit.
        Assert.Equal((2 + 0.1) + 0.2, World.GroundAt(World.Region("alder-vale"), ford, new(0.1, 0.2)).Speed);
        Assert.NotEqual((2 + 0.1) + 0.2, 2 + (0.1 + 0.2));
    }

    /// <summary>The zone under a road or a town is the ground's own: what the weather and the wild are of.</summary>
    [Fact]
    public void TheWildsZoneIsUnderRoadsAndTownsToo()
    {
        var vale = World.Region("alder-vale");
        WorldPoint town = new(420, 490);
        Assert.Equal(("Town", "Plains"), (World.GroundAt(vale, town).Zone.Name, vale.WildAt(town).Name));
        var hidden = 0;
        foreach (var region in World.Regions)
            foreach (var at in region.Roads.SelectMany(r => r))
                if (World.GroundAt(region, at) is { Zone.Kind: ContinentZoneKind.Road })
                {
                    Assert.Equal(ContinentZoneKind.Wild, region.WildAt(at).Kind);
                    hidden++;
                }
        Assert.True(hidden > 500, $"only {hidden} points of roads");
        // On a river it is the river's, where the region has such a zone.
        var hills = World.Region("stoneveil-foothills");
        Assert.All(hills.Record.Rivers.SelectMany(r => r.Points()).Where(p => p is { X: >= 0 and <= 1600, Y: >= 0 and <= 1000 }), p => Assert.Equal("River", hills.WildAt(p).Name));
        // Past the map it is the edge's.
        foreach (var region in World.Regions)
            for (var k = 0; k <= 1600; k += 40)
                foreach (var (past, edge) in new (WorldPoint, WorldPoint)[] { (new(k, -300), new(k, 0)), (new(k, 1300), new(k, 1000)), (new(-300, k / 1.6), new(0, k / 1.6)), (new(1900, k / 1.6), new(1600, k / 1.6)) })
                    if (region.WildAt(edge).Name != "River" && region.WildAt(past).Name != "River")
                        Assert.Equal((region.Id, past, region.WildAt(edge).Name), (region.Id, past, region.WildAt(past).Name));
    }

    /// <summary>Exactly on a box's edge the zone is the one that comes first in the region's list of the two that meet there: the edge is the box's own.</summary>
    [Fact]
    public void ABoxsEdgeBelongsToTheFirstZoneThere()
    {
        var turns = 0;
        foreach (var region in World.Regions)
        {
            int Of(double x, double y) => region.Record.Zones.ToList().IndexOf(region.WildAt(new(x, y)).Wild!);
            void Edge(double x, double y, double dx, double dy)
            {
                int on = Of(x, y), before = Of(x - dx, y - dy), after = Of(x + dx, y + dy);
                Assert.Equal((region.Id, x, y, Math.Min(before, after)), (region.Id, x, y, on));
                turns += before != after ? 1 : 0;
            }
            foreach (var box in region.Record.Zones.SelectMany(z => z.Shapes).OfType<WorldShape.Box>())
                for (var k = 0; k < 20; k++)
                {
                    foreach (var x in new[] { box.Left, box.Right }.OfType<double>())
                        Edge(x, k * 50 + 13, 1e-6, 0);
                    foreach (var y in new[] { box.Top, box.Bottom }.OfType<double>())
                        Edge(k * 80 + 13, y, 0, 1e-6);
                }
        }
        Assert.True(turns > 300, $"only {turns} points where two zones meet");
    }

    // ---------------- A region of a mod's ----------------

    /// <summary>
    /// A region far past the continent's picture, on land of its own and by nothing but its records: its ground, zones, levels,
    /// speeds and names, and the road there, which carries over the open sea between the two lands.
    /// </summary>
    [Fact]
    public void AModsRegionFollowsTheSameRules()
    {
        var world = With(WorldModTests.PutOver);
        var isles = world.Region("ember-isles");
        ContinentGround At(double x, double y, TravelBonus bonus = default) => world.GroundAt(isles.ToContinent(new(x, y)), bonus);
        Assert.Equal((isles, ContinentTerrain.Road, "Town", "emberport", 7.0, null), (At(400, 300).Region, At(400, 300).Terrain, At(400, 300).Zone.Name, At(400, 300).Place!.Id, At(400, 300).Speed, At(400, 300).CarriageRefusal));
        Assert.Equal(("Ember Woods", 4.0, new WorldLevels(24, 30), "Rough ground for a carriage: Ember Woods."), (At(620, 420).Zone.Name, At(620, 420).Speed, At(620, 420).Zone.Levels, At(620, 420).CarriageRefusal));
        Assert.Equal(("Warm Sands", 7.5, new WorldLevels(20, 25), null), (At(250, 450).Zone.Name, At(250, 450, new(Carriage: true)).Speed, At(250, 450).Zone.Levels, At(250, 450).CarriageRefusal));

        // A zone's own article is a small one in that sentence (GM4-134), and stays as it is alone.
        var named = With(made =>
        {
            WorldModTests.PutOver(made);
            made.Write(WorldNames.RegionPath("ember-isles"), isles.Record with { Zones = [.. isles.Record.Zones.Select(z => z.Name == "Ember Woods" ? z with { Name = "The Ember Woods" } : z)] });
        });
        var woods = named.GroundAt(named.Region("ember-isles").ToContinent(new(620, 420)));
        Assert.Equal(("The Ember Woods", "Rough ground for a carriage: the Ember Woods."), (woods.Zone.Name, woods.CarriageRefusal));

        // The causeway, from end to end on a road, Bloodstone's to where the isles' ground begins; the two maps lie askew, so that
        // isn't in the middle. Beside it is the sea.
        var coast = world.Region("bloodstone-coast");
        WorldPoint from = coast.ToContinent(new(900, 830)), to = isles.ToContinent(new(400, 20));
        var sides = new List<string>();
        for (var i = 0; i <= 200; i++)
        {
            WorldPoint at = new(from.X + (to.X - from.X) * i / 200, from.Y + (to.Y - from.Y) * i / 200);
            var ground = world.GroundAt(at);
            Assert.True(ground is { Terrain: ContinentTerrain.Road, CarriageRefusal: null }, $"{i}: {ground.Terrain} at {at}");
            if (sides.LastOrDefault() != ground.Region.Id)
                sides.Add(ground.Region.Id);
        }
        Assert.Equal(["bloodstone-coast", "ember-isles"], sides);
        // The ground kept beside it is as wide as a road's anywhere, 55 to each side.
        double length = Math.Sqrt((to.X - from.X) * (to.X - from.X) + (to.Y - from.Y) * (to.Y - from.Y));
        foreach (var (aside, land) in new[] { (0.0, 55.0), (30, 25), (-54, 1), (56, -1), (-100, -45) })
            Assert.Equal(land, world.LandAt(new((from.X + to.X) / 2 - (to.Y - from.Y) / length * aside, (from.Y + to.Y) / 2 + (to.X - from.X) / length * aside)), 9);
        WorldPoint sea = new((from.X + to.X) / 2 + 200, (from.Y + to.Y) / 2);
        Assert.Equal((ContinentTerrain.Water, "Open Sea"), (world.GroundAt(sea).Terrain, world.GroundAt(sea).Zone.Name));

        // Each part of it begins at the link's end, and the two meet on the border.
        Assert.Equal((new WorldPoint(900, 830), new WorldPoint(400, 20), 2, 2), (coast.Roads[^1][0], isles.Roads[^1][0], coast.Roads[^1].Count, isles.Roads[^1].Count));
        WorldPoint left = coast.ToContinent(coast.Roads[^1][1]), entered = isles.ToContinent(isles.Roads[^1][1]);
        Assert.Equal((entered.X, entered.Y), (left.X, left.Y), new Near(1e-6));
        Assert.Equal(0, world.DepthAt(left), 6);
        // The game's own ground is what it was.
        foreach (var (region, at, _) in WorldOracle.Lines())
        {
            var id = OldWorldConverter.IdOf(region);
            var (now, before) = (world.GroundAt(world.Region(id), new(at.X, at.Y)), World.GroundAt(World.Region(id), new(at.X, at.Y)));
            Assert.Equal((before.Terrain, before.Zone.Name, before.Speed), (now.Terrain, now.Zone.Name, now.Speed));
        }
    }

    /// <summary>
    /// Settlements, sites, roads' ends and the start stand on land wherever they are: Cinder Isle moved out into the open sea, with one
    /// of each far from the others. A start nobody can come to yet keeps none.
    /// </summary>
    [Fact]
    public void PlacesEndsAndStartsKeepTheirGround()
    {
        // On the picture's own points, 16 apart, so the values are the kept ground's exactly.
        static WorldPoint Local(int column, int row) => new(column * 16 / 1.4, row * 16 / 1.4);
        static WorldPoint Sea(int column, int row) => new(-6992 + column * 16, -5892 + row * 16);
        var isle = Game.Regions["cinder-isle"] with { Origin = Sea(0, 0), Roads = [], Rivers = [], Lakes = [], Places = [], Sites = [], Start = Local(60, 60) };
        Continent Moved(WorldRegion region) => With(w =>
        {
            w.Write(WorldNames.RegionPath("cinder-isle"), region);
            w.Write($"{WorldNames.LinksFolder}/cinder-isle--gloamfen-marsh", new WorldLink
            {
                Order = 999, From = new() { Region = "cinder-isle", Id = "out", Name = "Out", At = Local(130, 70) },
                To = new() { Region = "gloamfen-marsh", Id = "in", Name = "In", At = new(100, 100) },
            });
        });
        var world = Moved(isle with
        {
            Places = [new() { Id = "a-city", Name = "City", Kind = WorldNames.CastleCity, At = Local(20, 20) }, new() { Id = "a-town", Name = "Town", Kind = WorldNames.Town, At = Local(60, 20) }],
            Sites = [new() { Id = "a-site", Name = "Site", Kind = "site", At = Local(20, 60), Radius = 30 }],
        });
        foreach (var (what, column, row, radius) in new[] { ("city", 20, 20, 150), ("town", 60, 20, 110), ("site", 20, 60, 102), ("start", 60, 60, 80), ("road's end", 130, 70, 80) })
        {
            Assert.Equal((what, -254.0), (what, World.LandAt(Sea(column, row))));
            Assert.Equal(radius, world.LandAt(Sea(column, row)), 3);
            Assert.Equal(radius - 48, world.LandAt(Sea(column - 3, row)), 3);
            Assert.True(world.LandAt(Sea(column, row - 10)) < 0, what);
        }
        var uncharted = Moved(isle with { Uncharted = true });
        Assert.Equal((-254.0, 80), (uncharted.LandAt(Sea(60, 60)), Math.Round(uncharted.LandAt(Sea(130, 70)), 3)));
    }

    /// <summary>
    /// A road's end within 280 of another road's point, end or not, keeps the ground between: to the nearest one that isn't the same
    /// point, to the first where two are as near.
    /// </summary>
    [Fact]
    public void GapsInTheRoadsAreClosed()
    {
        static WorldPoint Local(int column, int row) => new(column * 16, row * 16);
        static WorldPath Road(params (int Column, int Row)[] points) =>
            new() { Start = Local(points[0].Column, points[0].Row), Pieces = [.. points.Skip(1).Select(p => new WorldPathPiece.Line { To = Local(p.Column, p.Row), Steps = 1 })] };
        WorldPoint origin = new(-6992, -5892);
        var world = With(w =>
        {
            // At a scale of 1 the distances are whole numbers.
            w.Write(WorldNames.Continent, Game.Continent! with { Scale = 1 });
            w.Write(WorldNames.RegionPath("cinder-isle"), Game.Regions["cinder-isle"] with
            {
                Origin = origin, Height = 3000, Rivers = [], Lakes = [], Places = [], Sites = [], Start = Local(90, 180),
                Roads =
                [
                    Road((2, 0), (10, 0)), Road((20, 0), (28, 0)), Road((46, 0), (54, 0)),
                    Road((70, 45), (70, 30)), Road((50, 20), (70, 20), (90, 20)), Road((30, 30), (30, 45)), Road((10, 20), (30, 20), (48, 20)),
                    Road((10, 80), (20, 80)), Road((20, 80), (20, 110)), Road((30, 64), (30, 80), (30, 100)),
                    Road((60, 160), (60, 100)), Road((50, 70), (50, 100), (50, 130)), Road((70, 70), (70, 100), (70, 130)),
                ],
            });
        });
        foreach (var (what, column, row, kept) in new[]
        {
            ("end to end", 15, 0, true), ("288 apart", 37, 0, false), ("a last end to a road's middle", 70, 25, true), ("a first end to a road's middle", 30, 25, true),
            ("past the same point", 25, 80, true), ("the first of two as near", 55, 100, true), ("the second", 65, 100, false),
        })
        {
            WorldPoint at = new(origin.X + column * 16, origin.Y + row * 16);
            Assert.Equal((what, -254.0), (what, World.LandAt(at)));
            Assert.Equal((what, kept ? 55.0 : -1), (what, Math.Max(-1, world.LandAt(at))));
        }
    }

    /// <summary>Between a picture's points the land is even; its last row and column are read a thousandth of a step before them, as in the old game, and past them there is no such land.</summary>
    [Fact]
    public void TheLandIsReadBetweenItsPoints()
    {
        const double x0 = -6000, y0 = -5000;
        sbyte[] values = [10, 20, 30, 0, 5, 40, 60, 50, -20];
        var world = With(w =>
        {
            w.Write("world/land/bank", new WorldLand { X0 = x0, Y0 = y0, Step = 10, Unit = 1, Columns = 3, Rows = 3, Cells = [.. values.Select(v => (byte)(WorldLand.Shore + v))] });
            w.Write(WorldNames.RegionPath("cinder-isle"), Game.Regions["cinder-isle"] with { Land = "bank" });
        });
        foreach (var (x, y, value) in new[] { (0.0, 0.0, 10.0), (10, 0, 20), (10, 10, 5), (5, 0, 15), (0, 7.5, 2.5), (5, 5, 8.75), (12.5, 2.5, 20.3125), (20, 0, 29.99), (0, 20, 59.94), (20, 10, 39.965) })
            Assert.Equal(value, world.LandAt(new(x0 + x, y0 + y)), 9);
        foreach (var (x, y) in new[] { (20.001, 0.0), (0, 20.001), (-0.001, 0), (0, -0.001) })
            Assert.Equal(World.LandAt(new(x0 + x, y0 + y)), world.LandAt(new(x0 + x, y0 + y)));
        Assert.Equal(-254, World.LandAt(new(x0, y0)));
    }

    /// <summary>A region's own land over the continent's picture: the higher of the two holds, whichever that is, and past the smaller one the continent's alone.</summary>
    [Fact]
    public void WhereTwoLandsReachTheHigherHolds()
    {
        // An even 80 above the shore, 640 by 480 round a point of the Alder Vale's shore side, and 80 below it further on.
        const double x0 = -1200, y0 = 200, step = 16;
        var cells = new byte[41 * 31];
        for (var i = 0; i < cells.Length; i++)
            cells[i] = (byte)(i % 41 < 20 ? WorldLand.Shore + 40 : WorldLand.Shore - 40);
        var world = With(w =>
        {
            w.Write("world/land/shoal", new WorldLand { X0 = x0, Y0 = y0, Step = step, Unit = 2, Columns = 41, Rows = 31, Cells = cells });
            w.Write(WorldNames.RegionPath("cinder-isle"), Game.Regions["cinder-isle"] with { Land = "shoal" });
        });
        var (raised, kept, asked) = (0, 0, 0);
        for (var row = -5; row < 36; row++)
            for (var column = -5; column < 46; column++)
            {
                WorldPoint at = new(x0 + column * step + 3, y0 + row * step + 5);
                double before = World.LandAt(at), now = world.LandAt(at);
                var own = row is >= 0 and < 30 && column is >= 0 and < 40 ? column < 19 ? 80 : column > 19 ? -80 : double.NaN : double.NegativeInfinity;
                if (double.IsNaN(own))
                    continue;
                Assert.Equal((at, Math.Max(before, own)), (at, now));
                raised += now > before ? 1 : 0;
                kept += own < before && double.IsFinite(own) ? 1 : 0;
                asked++;
            }
        Assert.True(raised > 100 && kept > 100, $"{raised} raised and {kept} kept of {asked}");
    }

    /// <summary>A road that crosses a third region's ground is a road there too, in three parts end to end.</summary>
    [Fact]
    public void ARoadOverAThirdRegionsGroundIsOneThereToo()
    {
        var world = With(w => w.Write($"{WorldNames.LinksFolder}/stoneveil-foothills--starpit-plain", new WorldLink
        {
            Order = 999, From = new() { Region = "stoneveil-foothills", Id = "down", Name = "Down", At = new(700, 990) }, To = new() { Region = "starpit-plain", Id = "up", Name = "Up", At = new(200, 10) },
        }));
        ContinentRegion first = world.Region("stoneveil-foothills"), last = world.Region("starpit-plain");
        WorldPoint from = first.ToContinent(new(700, 990)), to = last.ToContinent(new(200, 10));
        var over = new List<string>();
        for (var i = 0; i <= 2000; i++)
        {
            var ground = world.GroundAt(new(from.X + (to.X - from.X) * i / 2000, from.Y + (to.Y - from.Y) * i / 2000));
            Assert.True(ground.Terrain == ContinentTerrain.Road, $"{i}: {ground.Terrain} in {ground.Region.Id}");
            if (over.LastOrDefault() != ground.Region.Id)
                over.Add(ground.Region.Id);
        }
        Assert.Equal(["stoneveil-foothills", "alder-vale", "starpit-plain"], over);
        var vale = world.Region("alder-vale");
        Assert.Equal(World.Region("alder-vale").Roads.Count + 1, vale.Roads.Count);
        Assert.Equal((new WorldPoint(700, 990), new WorldPoint(200, 10)), (first.Roads[^1][0], last.Roads[^1][0]));
        foreach (var (a, b) in new[] { (first.ToContinent(first.Roads[^1][1]), vale.ToContinent(vale.Roads[^1][0])), (vale.ToContinent(vale.Roads[^1][1]), last.ToContinent(last.Roads[^1][1])) })
            Assert.Equal((a.X, a.Y), (b.X, b.Y), new Near(1e-6));
    }

    sealed class Near(double within) : IEqualityComparer<(double X, double Y)>
    {
        public bool Equals((double X, double Y) a, (double X, double Y) b) => Math.Abs(a.X - b.X) <= within && Math.Abs(a.Y - b.Y) <= within;
        public int GetHashCode((double X, double Y) value) => 0;
    }

    /// <summary>Nothing is slower than water, also where the carriage is slow; and a road is the carriage's way right up to a settlement that shuts its gates.</summary>
    [Fact]
    public void TheLeastSpeedAndTheRoadToAClosedGate()
    {
        var keep = Game.Regions["bloodstone-coast"].Places.Single(p => p.Access is not null);
        var world = With(w =>
        {
            w.Write(WorldNames.Continent, Game.Continent! with { CarriageOffRoad = 0.02 });
            w.Write(WorldNames.RegionPath("bloodstone-coast"), Game.Regions["bloodstone-coast"] with { Roads = [new() { Start = new(keep.At.X - 200, keep.At.Y), Pieces = [new WorldPathPiece.Line { To = keep.At }] }] });
        });
        var coast = world.Region("bloodstone-coast");
        ContinentGround On(double x) => world.GroundAt(coast, new(x, keep.At.Y), new(Carriage: true));
        Assert.Equal((ContinentTerrain.Road, ContinentZoneKind.Closed, null, 14.0), (On(keep.At.X - 10).Terrain, On(keep.At.X - 10).Zone.Kind, On(keep.At.X - 10).CarriageRefusal, On(keep.At.X - 10).Speed));
        Assert.Equal((ContinentTerrain.Land, ContinentZoneKind.Closed, "Rough ground for a carriage: Vampire Citadel.", 0.1), (On(keep.At.X + 20).Terrain, On(keep.At.X + 20).Zone.Kind, On(keep.At.X + 20).CarriageRefusal, On(keep.At.X + 20).Speed));
        var sea = world.GroundAt(new WorldPoint(-6000, -5000), new(Carriage: true));
        Assert.Equal((ContinentTerrain.Water, 0.1), (sea.Terrain, sea.Speed));
    }

    /// <summary>What the game's own regions never have: a lake over a map's edge, which ends there; a site at a settlement, which is the settlement's.</summary>
    [Fact]
    public void ALakeEndsAtTheMapsEdgeAndASettlementGoesBeforeASite()
    {
        var vale = Game.Regions["alder-vale"];
        var world = With(w => w.Write(WorldNames.RegionPath("alder-vale"), vale with
        {
            Lakes = [new() { At = new(0, 700), Rx = 60, Ry = 40 }], Sites = [new() { Id = "a-site", Name = "Site", Kind = "site", At = vale.Places[0].At, Radius = 50 }],
        }));
        ContinentGround Now(double x, double y) => world.GroundAt(world.Region("alder-vale"), new(x, y));
        Assert.Equal((ContinentTerrain.Land, ContinentTerrain.Land), (World.GroundAt(World.Region("alder-vale"), new(10, 700)).Terrain, World.GroundAt(World.Region("alder-vale"), new(-10, 700)).Terrain));
        Assert.Equal((ContinentTerrain.Water, ContinentTerrain.Water, ContinentTerrain.Land), (Now(10, 700).Terrain, Now(0, 700).Terrain, Now(-0.001, 700).Terrain));
        var at = vale.Places[0].At;
        Assert.Equal(("Town", null), (Now(at.X, at.Y).Zone.Name, Now(at.X, at.Y).Site));
        Assert.Equal(("Site", null), (Now(at.X, at.Y + 45).Zone.Name, Now(at.X, at.Y + 45).Place));
    }

    // ---------------- The nearest settlement, and a beaten hero's ----------------

    [Fact]
    public void ABeatenHeroIsBroughtToTheNearestSettlementOrTheRetreats()
    {
        var vale = World.Region("alder-vale");
        // Far off, the point is first held within 600 of the map: from the middle of the east Millhaven is nearer, though Willowford lies further east.
        Assert.Equal(("millhaven", "willowford"), (vale.NearestPlace(new(1e6, 300))!.Id, vale.NearestPlace(new(1e6, 900))!.Id));
        Assert.Equal((vale, "millhaven"), World.RetreatFrom(vale, new(1100, 100)) is { } near ? (near.Region, near.Place.Id) : default);
        foreach (var region in World.Regions)
        {
            var found = World.RetreatFrom(region, region.Record.Start);
            Assert.NotNull(found);
            Assert.True(found.Value.Region.Record.Places.Contains(found.Value.Place) && found.Value.Place.Access is null);
            var at = region;
            while (at.NearestPlace(at.Record.Start) is null)
                at = World.Region(at.Record.Retreat!);
            Assert.Equal((at, at.NearestPlace(at.Record.Start)), (found.Value.Region, found.Value.Place));
        }
        // The Battlefield has no settlement and the Bloodstone Coast's lets in only vampires: the others go on to the Crimson Divide.
        var battlefield = World.Region("ancient-battlefield");
        Assert.Equal(("crimson-divide", "amberpost"), World.RetreatFrom(battlefield, battlefield.Record.Start) is { } mortal ? (mortal.Region.Id, mortal.Place.Id) : default);
        Assert.Equal(("bloodstone-coast", "nocturne-keep"), World.RetreatFrom(battlefield, battlefield.Record.Start, new HashSet<string> { "vampire" }) is { } vampire ? (vampire.Region.Id, vampire.Place.Id) : default);
        // In the retreat's region it is the settlement nearest to that region's start, wherever the hero fell: here the Starpit Plain's as the old game had it, empty.
        var empty = With(w => w.Write(WorldNames.RegionPath("starpit-plain"), OldWorldConverter.World.Regions["starpit-plain"]));
        Assert.Equal(("alder-vale", "alderkeep"), empty.RetreatFrom(empty.Region("starpit-plain"), new(1190, 795)) is { } vales ? (vales.Region.Id, vales.Place.Id) : default);
        // The new regions bring one to the nearer of their own two towns.
        Assert.Equal(["rimwatch", "ironfall"], new WorldPoint[] { new(300, 300), new(1190, 795) }.Select(p => World.RetreatFrom(World.Region("starpit-plain"), p)!.Value.Place.Id));
        Assert.Equal("willowford", vale.NearestPlace(new(1190, 795))!.Id);
        // From retreat to retreat; a ring of them without a settlement (which the checks name) ends in none, not in a loop.
        WorldRegion summit = Game.Regions["stoneveil-summit"], high = Game.Regions["high-stoneveil"];
        var on = With(w => w.Write(WorldNames.RegionPath("high-stoneveil"), high with { Places = [], Retreat = "stoneveil-foothills" }));
        Assert.Equal("stoneveil-foothills", on.RetreatFrom(on.Region("stoneveil-summit"), summit.Start)?.Region.Id);
        var ring = With(w => w.Write(WorldNames.RegionPath("high-stoneveil"), high with { Places = [], Retreat = "stoneveil-summit" }));
        Assert.Null(ring.RetreatFrom(ring.Region("stoneveil-summit"), summit.Start));
    }

    // ---------------- Distances and heights ----------------

    /// <summary>
    /// The distance to another region's ground is 0 on the border, goes there without a jump, is never above the true one, and
    /// how deep a point lies in its region is the least of them.
    /// </summary>
    [Fact]
    public void TheDistanceToAnotherRegionFallsToNothingAtTheBorder()
    {
        var crossed = 0;
        for (var line = 0; line < 60; line++)
        {
            WorldPoint from = new(-4400 + line * 150, -5200 + line * 40), step = new(3.1, 11.7);
            var (at, home) = (from, World.RegionAt(from));
            for (var i = 0; i < 1000; i++, at = new(at.X + step.X, at.Y + step.Y))
            {
                var now = World.RegionAt(at);
                foreach (var other in World.Regions)
                    if (other != now)
                        Assert.InRange(World.DistanceTo(other, now, at), 0, other.Outside(at) / 13.3);
                Assert.Equal(World.Regions.Where(r => r != now).Min(r => World.DistanceTo(r, now, at)), World.DepthAt(at));
                if (now != home)
                {
                    // One step over the border: both sides are nearer to it than the step is long (12.1 units, 0.91 km).
                    Assert.InRange(World.DepthAt(at), 0, 0.91);
                    Assert.InRange(World.DistanceTo(home, now, at), 0, 0.91);
                    crossed++;
                }
                home = now;
            }
        }
        Assert.True(crossed > 100, $"only {crossed} borders crossed");
        // Never above the true distance: no point of the other's ground is nearer than it says.
        var random = new System.Random(4);
        var pairs = 0;
        for (var i = 0; i < 60_000; i++)
        {
            var (length, turn) = (Math.Pow(10, random.NextDouble() * 4), random.NextDouble() * Math.Tau);
            WorldPoint here = new(-7000 + random.NextDouble() * 18000, -6000 + random.NextDouble() * 16800), there = new(here.X + length * Math.Cos(turn), here.Y + length * Math.Sin(turn));
            ContinentRegion mine = World.RegionAt(here), its = World.RegionAt(there);
            if (mine == its)
                continue;
            Assert.InRange(World.DistanceTo(its, mine, here), 0, length / (40 / 3.0) + 1e-9);
            Assert.Equal(0, World.DistanceTo(mine, its, here));
            pairs++;
        }
        Assert.True(pairs > 10_000, $"only {pairs} pairs");
        // On the Vale's northern edge the Foothills' ground begins half way over the 300 units between the two maps: 11.25 km.
        Assert.Equal(150 / (40 / 3.0), World.DepthAt(new(800, 0)), 9);
        Assert.Equal(0, World.DepthAt(new(800, -150)), 9);
        // From the middle of its map the nearest border is the Starpit Plain's, 122 past the southern edge.
        Assert.Equal(822 / (40 / 3.0), World.DepthAt(new(800, 700)), 9);
        Assert.Equal(850 / (40 / 3.0), World.DistanceTo(World.Region("stoneveil-foothills"), World.Region("alder-vale"), new(800, 700)), 9);
    }

    /// <summary>The climb goes evenly from a region's southern edge to its northern one, from region to region without a step.</summary>
    [Fact]
    public void TheHeightGoesUpTheMountain()
    {
        Assert.Equal(0, World.Region("alder-vale").HeightAt(new(100, 100)));
        var climbing = World.Regions.Where(r => r.Record.Climb is not null).OrderByDescending(r => r.Y0).ToList();
        Assert.Equal(["stoneveil-foothills", "high-stoneveil", "stoneveil-summit"], climbing.Select(r => r.Id));
        static double Smooth(double t) => t * t * (3 - 2 * t);
        foreach (var region in climbing)
        {
            var climb = region.Record.Climb!;
            Assert.Equal(Smooth(climb.South), region.HeightAt(new(0, region.Record.Height)), 12);
            Assert.Equal(Smooth(climb.North), region.HeightAt(new(1600, 0)), 12);
            Assert.Equal(Smooth((climb.South + climb.North) / 2), region.HeightAt(new(5, region.Record.Height / 2)), 12);
        }
        Assert.Equal(1, climbing[^1].HeightAt(new(0, -600)));
        Assert.Equal(0, climbing[0].HeightAt(new(0, 1600)));
        // The old map's one line, from the Foothills' southern edge to the Summit's northern one (without its painted wobble).
        double foot = climbing[0].Y1, top = climbing[^1].Y0;
        foreach (var region in climbing)
            for (var y = 0; y <= 1000; y += 50)
                Assert.Equal(Smooth((foot - region.ToContinent(new(700, y)).Y) / (foot - top)), region.HeightAt(new(700, y)), 9);
        // Where two regions' ground meets, half way between their maps, both give the height as the one line.
        foreach (var (low, high) in climbing.Zip(climbing.Skip(1)))
        {
            WorldPoint middle = new(500, (low.Y0 + high.Y1) / 2);
            Assert.Equal(low.HeightAt(low.ToLocal(middle)), high.HeightAt(high.ToLocal(middle)), 9);
        }
    }

    // ---------------- Memory ----------------

    [Fact]
    public void AskingTakesNoMemory()
    {
        var world = World;
        IReadOnlySet<string> classes = new HashSet<string> { "vampire" };
        // Each question by itself, so a failure says which one took memory.
        foreach (var (name, ask) in new (string, Func<WorldPoint, ContinentRegion, WorldPoint, double>)[]
        {
            ("GroundAt", (at, _, _) => world.GroundAt(at, new(1, 2, true), classes).Speed),
            ("LandAt", (at, _, _) => world.LandAt(at)),
            ("DepthAt", (at, _, _) => world.DepthAt(at)),
            ("HeightAt", (_, region, local) => region.HeightAt(local)),
            ("WildAt", (_, region, local) => region.WildAt(local).Speed),
            ("NearestPlace", (_, region, local) => region.NearestPlace(local, classes)?.Radius ?? 0),
            ("RetreatFrom", (_, region, local) => world.RetreatFrom(region, local, classes)?.Place.Radius ?? 0),
        })
        {
            double Ask()
            {
                var sum = 0.0;
                for (var y = -5000.0; y < 10000; y += 311)
                    for (var x = -4300.0; x < 9000; x += 407)
                    {
                        WorldPoint at = new(x, y);
                        var region = world.RegionAt(at);
                        sum += ask(at, region, region.ToLocal(at));
                    }
                return sum;
            }
            Ask();
            // The smallest of up to ten goes: a background collection that another test sets off counts the unused rest of
            // this thread's allocation block (under 8 KB) as taken. What a question takes itself, it takes in every go.
            var least = long.MaxValue;
            for (var go = 0; go < 10 && least != 0; go++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                var answer = Ask();
                least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
                Assert.True(double.IsFinite(answer), name);
            }
            Assert.Equal((name, 0), (name, least));
        }
    }
}
