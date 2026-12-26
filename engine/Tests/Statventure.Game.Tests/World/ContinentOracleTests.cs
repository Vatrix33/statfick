using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// The continent's rules over the old game's world (<see cref="OldWorldConverter.World"/>: today's records without what step C8 added),
/// held to the old game's own answers (GM4 step B1; <see cref="WorldOracle"/>): every point of its grids, either side of every
/// line, and its places, to the last bit. What the live world answers otherwise is <see cref="NewRegionTests"/>' to say.
/// </summary>
public class ContinentOracleTests
{
    static readonly Lazy<Continent> Made = new(() => new Continent(OldWorldConverter.World));
    internal static Continent World => Made.Value;
    static ContinentRegion Region(string old) => World.Region(OldWorldConverter.IdOf(old));
    static WorldPoint PointOf(OldWorld.Point p) => new(p.X, p.Y);
    static WorldPoint PointOf(JsonElement p) => new(p[0].GetDouble(), p[1].GetDouble());
    static string Terrain(ContinentTerrain terrain) => terrain switch { ContinentTerrain.Water => "sea", ContinentTerrain.Road => "road", ContinentTerrain.River => "river", _ => "land" };
    static readonly IReadOnlySet<string> Vampire = new HashSet<string> { "vampire" };

    /// <summary>The land with the ground kept under roads and places: the old game's float for float.</summary>
    [Fact]
    public void TheStampedLandIsTheOldGames()
    {
        var old = WorldOracle.Cases("world-land", "stamped").Single().Output;
        var rows = old.GetProperty("rows").GetString()!.Split(' ');
        var (grid, columns) = (OldWorld.Land, OldWorld.Land.Columns);
        Assert.Equal(grid.Rows, rows.Length);
        // On a grid point the land is that point's value alone. (The last row and column are read a thousandth before them: open sea all along.)
        var land = new float[columns * grid.Rows];
        for (var i = 0; i < land.Length; i++)
            land[i] = (float)World.LandAt(new(grid.X0 + i % columns * grid.Step, grid.Y0 + i / columns * grid.Step));
        var wrong = new List<int>();
        for (var row = 0; row < rows.Length; row++)
            if (Digest(land.AsSpan(row * columns, columns))[..8] != rows[row])
                wrong.Add(row);
        Assert.Empty(wrong);
        Assert.Equal(old.GetProperty("digest").GetString(), Digest(land));
        var positive = 0;
        foreach (var value in land)
            positive += value > 0 ? 1 : 0;
        Assert.Equal(old.GetProperty("landAfter").GetInt32(), positive);
    }

    static string Digest(ReadOnlySpan<float> values)
    {
        var bytes = new byte[values.Length * 4];
        for (var i = 0; i < values.Length; i++)
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(i * 4), values[i] + 0f);
        return Convert.ToHexStringLower(SHA256.HashData(bytes));
    }

    [Fact]
    public void EveryPointBelongsToTheOldRegionAndIsPassableAsThere()
    {
        var points = WorldOracle.Territory().ToList();
        Assert.Equal(270 * 290, points.Count);
        var wrong = points.Where(p => World.GroundAt(PointOf(p.At)) is var ground && (ground.Region.Id != OldWorldConverter.IdOf(p.Region) || ground.Passable != p.Passable)).ToList();
        Assert.True(wrong.Count == 0, $"{wrong.Count} points, the first {wrong.FirstOrDefault()}");
    }

    /// <summary>On the very border, where two maps are as near, the first in the old order has the ground.</summary>
    [Fact]
    public void TheBordersPointsBelongToTheOldRegion()
    {
        var asked = 0;
        foreach (var (input, output) in WorldOracle.Cases("world-land", "border"))
            foreach (var (point, region) in input.GetProperty("points").EnumerateArray().Zip(output.EnumerateArray()))
            {
                Assert.Equal((OldWorldConverter.IdOf(region.GetString()!), point.ToString()), (World.RegionAt(PointOf(point)).Id, point.ToString()));
                asked++;
            }
        Assert.Equal(276, asked);
    }

    /// <summary>The land's value, the region and the point in the region's own units, to the last bit, past the coast and the picture's edge too.</summary>
    [Fact]
    public void ThePointsLandAndLocalPlaceAreTheOldGames()
    {
        var asked = 0;
        foreach (var (input, output) in WorldOracle.Cases("world-land", "points"))
            foreach (var (at, old) in input.GetProperty("points").EnumerateArray().Zip(output.EnumerateArray()))
            {
                var point = PointOf(at);
                var ground = World.GroundAt(point);
                Assert.Equal((old.GetProperty("land").GetDouble(), OldWorldConverter.IdOf(old.GetProperty("region").GetString()!), PointOf(old.GetProperty("local")), old.GetProperty("passable").GetBoolean()),
                    (World.LandAt(point), ground.Region.Id, ground.Local, ground.Passable));
                asked++;
            }
        Assert.Equal(265, asked);
    }

    [Fact]
    public void EveryPointOfTheGridsHasTheOldGround() => Held(WorldOracle.Grids(), 143_420);

    [Fact]
    public void BothSidesOfEveryLineHaveTheOldGround() => Held(WorldOracle.Lines(), 4_652);

    static void Held(IEnumerable<(string Region, OldWorld.Point At, WorldOracle.Spot Spot)> points, int count)
    {
        var wrong = new List<string>();
        var asked = 0;
        foreach (var group in points.GroupBy(p => p.Region))
        {
            var region = Region(group.Key);
            foreach (var (_, at, old) in group)
            {
                var ground = World.GroundAt(region, PointOf(at));
                var now = new WorldOracle.Spot(Terrain(ground.Terrain), ground.Zone.Name, ground.Speed, ground.CarriageRefusal is null);
                if (now != old)
                    wrong.Add($"{group.Key} {at}: {now}, the old game {old}");
                asked++;
            }
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} of {asked} points, the first {wrong.FirstOrDefault()}");
        Assert.Equal(count, asked);
    }

    /// <summary>Speeds with bonuses on foot and with the carriage on each kind of ground, and the carriage's refusals in the old words.</summary>
    [Fact]
    public void BonusesAndTheCarriageAreTheOldGames()
    {
        var asked = 0;
        foreach (var (input, output) in WorldOracle.Cases("world-zones", "bonuses"))
        {
            var region = Region(input.GetProperty("region").GetString()!);
            var bonuses = input.GetProperty("bonuses").EnumerateArray().Select(WorldOracle.Bonus.Read).ToList();
            foreach (var (at, old) in input.GetProperty("points").EnumerateArray().Zip(output.EnumerateArray()))
            {
                var local = PointOf(at);
                var ground = World.GroundAt(region, local);
                Assert.Equal((old.GetProperty("terrain").GetString(), old.GetProperty("zone").GetString(), old.GetProperty("carriage").GetString()), (Terrain(ground.Terrain), ground.Zone.Name, ground.CarriageRefusal ?? ""));
                Assert.Equal(old.GetProperty("speeds").EnumerateArray().Select(s => s.GetDouble()), bonuses.Select(b => World.GroundAt(region, local, new(b.All, b.River, b.Carriage)).Speed));
                asked++;
            }
        }
        Assert.Equal(160, asked);
    }

    /// <summary>
    /// Settlement, site, the settlement one is let into, the nearest one and the zone round every place, for a vampire and for others.
    /// Exactly on a box's edge the zone can be the other side's: the edge is the box's in the records, where the old code took it
    /// now in and now out (Docs/Game/World.md, "How it works", B1).
    /// </summary>
    [Fact]
    public void ThePlacesAreTheOldGames()
    {
        var (asked, onEdges) = (0, 0);
        foreach (var (input, output) in WorldOracle.Cases("world-zones", "places"))
        {
            var region = Region(input.GetProperty("region").GetString()!);
            var classes = input.GetProperty("vampire").GetBoolean() ? Vampire : null;
            foreach (var (at, old) in input.GetProperty("points").EnumerateArray().Zip(output.EnumerateArray()))
            {
                var local = PointOf(at);
                var ground = World.GroundAt(region, local, default, classes);
                // The old game told the settlement and the site there on water too, where nobody stands.
                string? place = ground.Place?.Id, let = ground.Zone.Kind == ContinentZoneKind.Town ? place : null;
                string?[] now = ground.Passable ? [place, let, ground.Site?.Id, region.NearestPlace(local, classes)?.Id, ground.Zone.Name] : [region.NearestPlace(local, classes)?.Id, ground.Zone.Name];
                var then = old.EnumerateArray().Select(o => o.GetString()).ToArray();
                if (now[^1] != then[^1] && region.Record.Zones.SelectMany(z => z.Shapes).OfType<WorldShape.Box>().Any(b => b.Left == local.X || b.Right == local.X || b.Top == local.Y || b.Bottom == local.Y))
                {
                    Assert.Contains(then[^1], new[] { (1e-6, 0.0), (-1e-6, 0), (0, 1e-6), (0, -1e-6) }.Select(d => World.GroundAt(region, new(local.X + d.Item1, local.Y + d.Item2), default, classes).Zone.Name));
                    now[^1] = then[^1];
                    onEdges++;
                }
                Assert.Equal((at.ToString(), string.Join(", ", ground.Passable ? then : then[3..])), (at.ToString(), string.Join(", ", now)));
                asked++;
            }
        }
        Assert.Equal((609, 1), (asked, onEdges));
    }

    /// <summary>The halves of the roads between regions: from each end to the middle, in the old game's numbers.</summary>
    [Fact]
    public void TheRoadsHalvesAreTheOldGames()
    {
        foreach (var link in OldWorld.Links)
            foreach (var (id, half) in new[] { (link.From, link.FromHalf), (link.To, link.ToHalf) })
                Assert.Contains(half.Select(PointOf).ToArray(), Region(id).Roads.Select(r => r.ToArray()));
        Assert.Equal(OldWorld.Links.Count * 2, World.Regions.Sum(r => r.Roads.Count - r.Record.Roads.Count));
    }
}
