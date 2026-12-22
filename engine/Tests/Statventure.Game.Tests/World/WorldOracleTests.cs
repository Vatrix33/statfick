using System.Text.Json;
using Point = Statventure.Game.Tests.OldWorld.Point;

namespace Statventure.Game.Tests;

/// <summary>
/// The old world's results read back (GM4 step A1; <see cref="WorldOracle"/>): how many cases of each part there are, the
/// forms that keep them small, and the results held against each other where two say the same thing, so a slip in the
/// reading (a row or a column off, a route's points in another order) is found here and not in the port's rules.
/// </summary>
public class WorldOracleTests
{
    [Theory]
    [InlineData("world-regions", "continent 1, link 15, region 20")]
    [InlineData("world-land", "border 23, points 23, row 270, shape 1, stamped 1")]
    [InlineData("world-zones", "bonuses 20, grid 20, lines 17, places 18")]
    [InlineData("world-routes", "edge 35, graph 1, places 870, straight 6, whole 33, wild 300")]
    [InlineData("world-caravans", "list 21, spend 16, trip 115")]
    [InlineData("world-clock", "at 42, hour 24, real 65, speed 12")]
    [InlineData("world-hero-clock", "advance 110, boat 9, caravan 15, route 15")]
    public void EveryPartHasItsCases(string module, string parts) => Assert.Equal(parts, string.Join(", ",
        OldGameReference.Load(module).Cases.GroupBy(c => c.Input.GetProperty("part").GetString()!).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key} {WorldOracle.Cases(module, g.Key).Count()}")));

    [Theory]
    [InlineData("world-steps", 80)]
    [InlineData("world-correction", 116)]
    public void AModuleOfOnePartHasItsCases(string module, int count) => Assert.Equal(count, OldGameReference.Load(module).Cases.Count);

    [Theory]
    [InlineData("a3Bc2", "aaaBcc")]
    [InlineData("a12b", "aaaaaaaaaaaab")]
    [InlineData("", "")]
    public void ARunLengthTextIsReadWhole(string text, string whole) => Assert.Equal(whole, WorldOracle.Runs(text));

    [Fact]
    public void ADigestIsOfTheDoublesBytes()
    {
        // The value made outside the port and the oracle (Python's struct and hashlib): 1.5, −2.25 and 0 as "<d".
        Assert.Equal("9162abfac94939c0", WorldOracle.Digest([1.5, -2.25, 0.0]));
        Assert.Equal("9162abfac94939c0", WorldOracle.Digest([1.5, -2.25, -0.0]));
        Assert.NotEqual("9162abfac94939c0", WorldOracle.Digest([1.5, Math.BitIncrement(-2.25), 0.0]));
        Assert.Equal(WorldOracle.Digest([1, 2, 3, 4]), WorldOracle.Digest([new Point(1, 2), new Point(3, 4)]));
    }

    [Fact]
    public void ARouteIsReadWithItsMeasuresAndNoneIsNull()
    {
        using var json = JsonDocument.Parse("""[[2, 1.25, 30, "ab"], [1, 0, "Infinity", "cd"], null]""");
        Assert.Equal([new(2, 1.25, 30, "ab"), new(1, 0, double.PositiveInfinity, "cd"), null], json.RootElement.EnumerateArray().Select(WorldOracle.Route.Read));
        Assert.Equal(new(2, 7, 9, WorldOracle.Digest([1, 2, 3, 4])), WorldOracle.Route.Of([new(1, 2), new(3, 4)], 7, 9));
        Assert.Null(WorldOracle.Route.Of([], 0, 0));
    }

    [Fact]
    public void TheWaysGivenWholeAreTheOnesToldByTheirDigest()
    {
        // "whole" repeats a named or a wild case with all its points: the same start, end, bonus and regions entered.
        static string Key(JsonElement input) => string.Join(" ", new[] { "from", "to", "bonus", "entered" }.Select(name => input.GetProperty(name).GetRawText()));
        var told = WorldOracle.Cases("world-routes", "edge").Concat(WorldOracle.Cases("world-routes", "wild")).ToLookup(c => Key(c.Input), c => c.Output);
        foreach (var (input, output) in WorldOracle.Cases("world-routes", "whole"))
        {
            var route = told[Key(input)].First();
            var measures = WorldOracle.Route.Read(route.TryGetProperty("repaired", out var repaired) ? repaired : route.GetProperty("route"));
            Point[] points = [.. output.EnumerateArray().Select(OldWorld.PointOf)];
            Assert.Equal((measures!.Points, measures.Digest), (points.Length, WorldOracle.Digest(points)));
            Assert.Equal(OldWorld.PointOf(input.GetProperty("to")), points[^1]);
        }
    }

    [Fact]
    public void ABonusIsReadInBothItsForms()
    {
        using var json = JsonDocument.Parse("""[1, { "all": 3, "river": 4, "carriage": 1 }, { "all": -2, "river": 0, "carriage": 0 }]""");
        Assert.Equal([new(1, 0, false), new(3, 4, true), new(-2, 0, false)], json.RootElement.EnumerateArray().Select(WorldOracle.Bonus.Read));
    }

    [Fact]
    public void TheGridsPointsAreWhereTheirGroundIs()
    {
        var grid = WorldOracle.Grids().ToList();
        Assert.Equal(20 * 101 * 71, grid.Count);
        Assert.Equal(OldWorld.Constants.Order, grid.Select(g => g.Region).Distinct());
        // "bonuses" asks one point of the grid of each kind of ground again: at a bonus of 0 its speed is the grid's.
        var spots = grid.ToDictionary(g => (g.Region, g.At), g => g.Spot);
        var kinds = 0;
        foreach (var (input, output) in WorldOracle.Cases("world-zones", "bonuses"))
            foreach (var (point, answer) in input.GetProperty("points").EnumerateArray().Zip(output.EnumerateArray()))
            {
                var spot = spots[(input.GetProperty("region").GetString()!, OldWorld.PointOf(point))];
                Assert.Equal((answer.GetProperty("terrain").GetString(), answer.GetProperty("zone").GetString(), answer.GetProperty("speeds")[0].GetDouble()), (spot.Terrain, spot.Zone, spot.Speed));
                Assert.Equal(answer.GetProperty("carriage").GetString() == "", spot.Carriage);
                kinds++;
            }
        Assert.Equal(160, kinds);
        // The road through Alderkeep (7 km/h) and the middle of the Great Alderwood, from the old source.
        Assert.Equal(new("road", "Town", 7, true), Nearest(grid, "alder-vale", 420, 490));
        Assert.Equal(new("land", "Deep Forest", 5, false), Nearest(grid, "alder-vale", 365, 213));
    }

    static WorldOracle.Spot Nearest(IEnumerable<(string Region, Point At, WorldOracle.Spot Spot)> grid, string region, double x, double y) =>
        grid.Where(g => g.Region == region).MinBy(g => Math.Pow(g.At.X - x, 2) + Math.Pow(g.At.Y - y, 2)).Spot;

    [Fact]
    public void ALinesTwoSidesAreCloseTogetherAndDiffer()
    {
        var lines = WorldOracle.Lines().ToList();
        Assert.Equal(17, lines.Select(l => l.Region).Distinct().Count());
        Assert.True(lines.Count > 2000, $"only {lines.Count} points");
        foreach (var pair in lines.Chunk(2))
        {
            Assert.Equal(pair[0].Region, pair[1].Region);
            Assert.NotEqual(pair[0].Spot, pair[1].Spot);
            Assert.InRange(Math.Abs(pair[0].At.X - pair[1].At.X) + Math.Abs(pair[0].At.Y - pair[1].At.Y), 0.0001, 0.003);
        }
        // Each point has its own answer: open ground in a zone made of ellipses is inside one of them (a point past the
        // region's edge is asked at the nearest one on it).
        var inside = 0;
        foreach (var (region, at, spot) in lines.Where(l => l.Spot.Terrain == "land"))
        {
            var shapes = OldWorld.Get(region).Ground.Zones.FirstOrDefault(z => z.Name == spot.Zone)?.Shapes.OfType<OldWorld.Shape.Ellipse>().ToList();
            if (shapes is not { Count: > 0 }) continue;
            double x = Math.Clamp(at.X, 0, 1600), y = Math.Clamp(at.Y, 0, 1000);
            Assert.True(shapes.Any(e => Math.Pow((x - e.X) / e.RadiusX, 2) + Math.Pow((y - e.Y) / e.RadiusY, 2) <= 1), $"{region} {at}: {spot}");
            inside++;
        }
        Assert.True(inside > 500, $"only {inside} points");
    }

    [Fact]
    public void TheTerritorysPointsAreWhereTheirRegionsAre()
    {
        var points = WorldOracle.Territory().ToList();
        Assert.Equal(270 * 290, points.Count);
        // The region whose rectangle is nearest, the first in the old order that settles it (continent-engine.js, regionAt).
        var rectangles = OldWorld.Constants.TieOrder.Select(id => (Id: id, OldWorld.Get(id).Origin)).ToList();
        double width = OldWorld.Constants.Width * OldWorld.Scale, height = OldWorld.Constants.Height * OldWorld.Scale;
        double Away((string Id, Point Origin) region, Point at) =>
            Math.Pow(Math.Max(0, Math.Max(region.Origin.X - at.X, at.X - region.Origin.X - width)), 2) + Math.Pow(Math.Max(0, Math.Max(region.Origin.Y - at.Y, at.Y - region.Origin.Y - height)), 2);
        var elsewhere = points.Where(p => rectangles.MinBy(r => Away(r, p.At)).Id != p.Region).ToList();
        Assert.True(elsewhere.Count == 0, $"{elsewhere.Count} points, the first {elsewhere.FirstOrDefault()}");
        // Ground is where the land's four cells round the point are land, but for Mirrormere's lake; open sea never is.
        var land = OldWorld.Land;
        var wrong = points.Where(p =>
        {
            int column = (int)Math.Floor((p.At.X - land.X0) / land.Step), row = (int)Math.Floor((p.At.Y - land.Y0) / land.Step);
            if (column < 0 || row < 0 || column + 1 >= land.Columns || row + 1 >= land.Rows) return false;
            double[] cells = [land.At(column, row), land.At(column + 1, row), land.At(column, row + 1), land.At(column + 1, row + 1)];
            return p.Passable ? cells.All(c => c <= -170) : cells.All(c => c > 0) && p.Region != "mirrormere-basin";
        }).ToList();
        Assert.True(wrong.Count == 0, $"{wrong.Count} points, the first {wrong.FirstOrDefault()}");
    }
}
