using System.Globalization;
using Statventure.Game.Data.World;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The bake of the continent's ground (GM4 step B5; Docs/Game/World.md, "How it works", "B5"): over the game's own world at a dozen places, held to the
/// rules, the regions' sources and a slow second reckoning (<see cref="OnePieceGround"/>), and over a small world whose waters and heights are set to what is asked.
/// The whole continent is baked by <c>make-ground-pack.sh --check</c>.
/// </summary>
public class ContinentBakeTests
{
    const int Size = WorldTile.Size;
    const double Step = WorldTile.Step;

    static Continent World => ContinentOracleTests.World;

    /// <summary>The Vale with its river, the Vale's lake country and coast, three borders, the slopes and lakes of the Stoneveil, the marsh, the Basin's lake, the isle's crater and harbour, the desert's oasis.</summary>
    static readonly TilePlace[] Dozen = [new(1, 0), new(1, 1), new(2, 0), new(0, -2), new(1, -4), new(0, -5), new(-5, 3), new(-4, 5), new(-2, 6), new(12, 1), new(-1, 8), new(3, 4)];

    static IEnumerable<(TilePlace Place, WorldTile Tile, TileSamples Samples)> Baked => Dozen.AsParallel().AsOrdered().Select(p => (p, BakeWorld.Tile(p).Tile, BakeWorld.Tile(p).Tile.Samples()));

    static byte[] Bytes(WorldTile tile) => RecordSerializer.ToBinary(typeof(WorldTile), tile);

    static double[] Weights(ContinentPainting painting, WorldPoint point, double blend = 70, bool corridors = true)
    {
        var weights = new double[painting.Regions.Count];
        painting.Over(point.X, point.Y, point.X, point.Y).Weights(point, blend, corridors, weights);
        return weights;
    }

    // ---------------- The game's own ground ----------------

    /// <summary>A sample is land where the rules have land and no picture of its region has water; under the rules' sea there is never land.</summary>
    [Fact]
    public void LandIsWhereTheRulesHaveIt()
    {
        var painting = new ContinentPainting(World);
        int land = 0, sea = 0, own = 0;
        foreach (var (place, _, samples) in Baked)
            for (var row = 0; row < Size; row += 3)
                for (var column = 0; column < Size; column += 3)
                {
                    var point = place.PointOf(column, row);
                    var rules = World.LandAt(point) > 0;
                    if (samples.IsLand(column, row))
                    {
                        Assert.True(rules, $"{place.Name} {column}, {row} is land, and the rules have water");
                        land++;
                    }
                    else if (!rules)
                        sea++;
                    else
                    {
                        // The region's own lake or pool: its picture has some water in the four cells round it.
                        var region = painting.At(point);
                        var ground = BakeWorld.Terrain(region.Record.Terrain!)!;
                        var at = ground.InPictures(region.ToLocal(point));
                        int c = (int)Math.Floor((at.X - ground.X0) / ground.Step), r = (int)Math.Floor((at.Y - ground.Y0) / ground.Step);
                        Assert.Contains(new[] { 0, 1, ground.Columns, ground.Columns + 1 }, i => ground.Water[r * ground.Columns + c + i] >= WorldTerrain.Wet);
                        own++;
                    }
                }
        Assert.True(land > 40_000 && sea > 4_000 && own > 2_000, $"{land} on land, {sea} in the sea, {own} in lakes and pools");
    }

    /// <summary>
    /// The flood round Rainford leaves the town (50 units) and its road (6 to each side) dry at least, with the ground that lies beside the water, not its bed; the shore there wanders, and
    /// what is well away from both is under water as the picture has it. No scrap of the flood is left beside them. The road to the Institute has a bridge and goes over the lake to dry ground.
    /// </summary>
    [Fact]
    public void ARegionsOwnWaterLeavesTownsAndRoadsDry()
    {
        var hills = World.Region("stormwake-hills");
        var ground = BakeWorld.Terrain("stormwake-hills")!;
        var town = hills.ToContinent(hills.Record.Places.Single(p => p.Name == "Rainford").At);
        WorldPoint[] road = [.. hills.Record.Roads[0].Points().Select(hills.ToContinent)];
        var place = TilePlace.At(town);
        var samples = BakeWorld.Tile(place).Tile.Samples();
        int dried = 0, left = 0;
        for (var row = 0; row < Size; row++)
            for (var column = 0; column < Size; column++)
            {
                var point = place.PointOf(column, row);
                // From the picture's nearest cell, and only where all round it is as wet.
                var local = hills.ToLocal(point);
                int c = (int)Math.Floor((local.X - ground.X0) / ground.Step + 0.5), r = (int)Math.Floor((local.Y - ground.Y0) / ground.Step + 0.5);
                if (!Enumerable.Range(0, 9).All(k => ground.Water[(r + k / 3 - 1) * ground.Columns + c + k % 3 - 1] >= WorldTerrain.Wet))
                    continue;
                var toRoad = Enumerable.Range(1, road.Length - 1).Min(k => OnePieceGround.Away(point, road[k - 1], road[k]));
                if (point.DistanceTo(town) < 50 || toRoad < 6)
                {
                    Assert.True(samples.IsLand(column, row), $"{column}, {row}");
                    Assert.All(GroundsAt(samples, column, row), g => Assert.NotEqual("water", g.Ground.Cover));
                    dried++;
                }
                else if (point.DistanceTo(town) > 110 && toRoad > 50)
                {
                    Assert.False(samples.IsLand(column, row), $"{column}, {row}");
                    left++;
                }
            }
        Assert.True(dried > 800 && left > 4_000, $"{dried} dry, {left} in the water");

        // How far the water stays from the road's middle, where the road goes through it: another distance from sample to sample, from 6 to 14 and what the joints round.
        var shores = new List<double>();
        for (var step = 4; step < road.Length * 4; step++)
            foreach (var side in new[] { -1, 1 })
            {
                var (i, along) = (step / 4, step % 4 / 4.0);
                double dx = road[i].X - road[i - 1].X, dy = road[i].Y - road[i - 1].Y, length = Math.Sqrt(dx * dx + dy * dy);
                for (var off = 4.0; off < 24; off += 0.5)
                {
                    WorldPoint at = new(road[i - 1].X + dx * along - dy / length * off * side, road[i - 1].Y + dy * along + dx / length * off * side);
                    if (at.DistanceTo(town) < 90 || TilePlace.At(at) != place)
                        break;
                    var (c, r) = ((int)Math.Round((at.X - place.PointOf(0, 0).X) / Step), (int)Math.Round((at.Y - place.PointOf(0, 0).Y) / Step));
                    if (c >= Size || r >= Size || samples.IsLand(c, r))
                        continue;
                    shores.Add(off);
                    break;
                }
            }
        Assert.True(shores.Count > 30 && shores.Min() > 4 && shores.Max() - shores.Min() > 4, string.Join(" ", shores));

        // Each water within reach of them that lies in the tile is a pool of some size.
        var seen = new bool[Size * Size];
        for (var start = 0; start < seen.Length; start++)
        {
            if (seen[start] || samples.IsLand(start % Size, start / Size))
                continue;
            var pool = new List<int> { start };
            seen[start] = true;
            for (var i = 0; i < pool.Count; i++)
                for (var k = 0; k < 9; k++)
                    if ((X: pool[i] % Size + k % 3 - 1, Y: pool[i] / Size + k / 3 - 1) is var at && at.X is >= 0 and < Size && at.Y is >= 0 and < Size && !seen[at.Y * Size + at.X] && !samples.IsLand(at.X, at.Y))
                    {
                        seen[at.Y * Size + at.X] = true;
                        pool.Add(at.Y * Size + at.X);
                    }
            if (pool.Any(p => p % Size is 0 or Size - 1 || p / Size is 0 or Size - 1))
                continue;
            if (pool.Select(p => place.PointOf(p % Size, p / Size)).Any(p => p.DistanceTo(town) < 55 || Enumerable.Range(1, road.Length - 1).Any(k => OnePieceGround.Away(p, road[k - 1], road[k]) < 13)))
                Assert.True(pool.Count * Step * Step >= 800, $"a scrap of {pool.Count} samples at {pool[0] % Size}, {pool[0] / Size}");
        }

        var basin = World.Region("mirrormere-basin");
        Assert.Equal(12, basin.Record.Roads[1].Bridge);
        // (Halfway from the shore to the island, and its end on the island.)
        foreach (var (local, land) in new[] { (new WorldPoint(1000, 420), false), (basin.Record.Roads[1].Points()[^1], true) })
        {
            var bridge = basin.ToContinent(local);
            var over = TilePlace.At(bridge);
            Assert.Equal((local, land), (local, BakeWorld.Tile(over).Tile.Samples().IsLand((int)((bridge.X - over.Column * WorldTile.Side) / Step), (int)((bridge.Y - over.Row * WorldTile.Side) / Step))));
        }
    }

    /// <summary>
    /// Beside and across the tiles' edges, and in their middles, the heights and the distances to the shore are what the slow reckoning without tiles has
    /// there: on the mountains' coast, in the marsh, round the lakes. (The river's bed is left out: it is looked at by itself.)
    /// </summary>
    [Fact]
    public void TheTilesAreTheLandBakedInOnePiece()
    {
        var slow = new OnePieceGround(WorldDataTests.Committed, BakeWorld.Terrain);
        var random = new System.Random(7);
        int inWater = 0, eased = 0, asked = 0;
        foreach (var (place, _, samples) in Baked.Where(b => b.Place != new TilePlace(1, 0) && b.Place != new TilePlace(1, 1) && b.Place != new TilePlace(0, -2)))
            for (var i = 0; i < 12; i++)
            {
                // Two in three at an edge or a corner.
                int column = random.Next(Size), row = random.Next(Size);
                if (i % 3 != 0)
                    (column, row) = (i % 4) switch { 0 => (0, row), 1 => (Size - 1, row), 2 => (column, i % 8 < 4 ? 0 : Size - 1), _ => (i % 8 < 4 ? 0 : Size - 1, row / 8) };
                (double Height, double Shore) expected;
                try
                {
                    expected = slow.Sample(place.Column * Size + column, place.Row * Size + row);
                }
                catch (InvalidOperationException)
                {
                    continue; // (A hole of the picture: another test's.)
                }
                Assert.True(Math.Abs(samples.HeightAt(column, row) - expected.Height) <= 1.01 / WorldTile.PerMetre, $"{place.Name} {column}, {row}: {samples.HeightAt(column, row)} m, {samples.ShoreAt(column, row)} from the shore; in one piece {expected.Height}, {expected.Shore}");
                Assert.True(Math.Abs(samples.ShoreAt(column, row) - expected.Shore) <= (Math.Abs(expected.Shore) < 8 ? 0.26 : 1.01), $"{place.Name} {column}, {row}: {samples.ShoreAt(column, row)} from the shore, in one piece {expected.Shore}");
                asked++;
                inWater += expected.Shore <= 0 ? 1 : 0;
                eased += expected.Shore is > 0 and < 40 ? 1 : 0;
            }
        Assert.True(asked > 90 && inWater > 9 && eased > 5, $"{asked} asked, {inWater} in water, {eased} near a shore");
    }

    /// <summary>Where the Mirrormere Basin, the Starpit Plain and the Stormwake Hills meet.</summary>
    static readonly TilePlace Corner = new(0, 5);

    /// <summary>
    /// A place has the grounds of the three regions with the greatest shares, in the order of their ids, each in the cover and tone its picture has there (or at the picture's nearest ground), and of
    /// each as much as its share is of them all, a fourth's taken from each; one ground where only one is left; under deep water the region with the most, alone. Where the region's own water leaves
    /// dry ground, a ground of the nearest cells that aren't under it.
    /// </summary>
    [Fact]
    public void TheGroundsAreThePicturesOfTheThreeRegionsWithTheGreatestShares()
    {
        var painting = new ContinentPainting(World);
        var slow = new OnePieceGround(WorldDataTests.Committed, BakeWorld.Terrain);
        var seen = new int[4];
        var (deep, dried) = (0, 0);
        // (Beside the dozen the corner of three, and the tile of the town that lies in its flood.)
        var flooded = World.Region("stormwake-hills") is var hills ? TilePlace.At(hills.ToContinent(hills.Record.Places.Single(p => p.Name == "Rainford").At)) : default;
        foreach (var (place, samples) in Baked.Select(b => (b.Place, b.Samples)).Concat(from p in new[] { Corner, flooded } select (p, BakeWorld.Tile(p).Tile.Samples())))
            for (var row = 1; row < Size; row += 5)
                for (var column = 1; column < Size; column += 5)
                {
                    var point = place.PointOf(column, row);
                    var grounds = GroundsAt(samples, column, row);
                    var weights = Weights(painting, point);
                    var shore = samples.ShoreAt(column, row);
                    if (shore < -13)
                    {
                        var (ground, share) = Assert.Single(grounds);
                        Assert.Equal((weights.Max(), null, null, 255), (weights[World.Region(ground.Region).Index], ground.Cover, ground.Tone, share));
                        deep++;
                    }
                    if (shore < -11)
                        continue;
                    var greatest = weights.OrderDescending().Take(4).ToArray();
                    Assert.Equal(grounds.Select(g => g.Ground.Region).Order(StringComparer.Ordinal), grounds.Select(g => g.Ground.Region));
                    Assert.Equal(255, grounds.Sum(g => g.Share));
                    foreach (var region in World.Regions)
                    {
                        var share = grounds.SingleOrDefault(g => g.Ground.Region == region.Id).Share;
                        var wanted = weights[region.Index] < greatest[2] ? 0 : (weights[region.Index] - greatest[3]) / (greatest.Take(3).Sum() - 3 * greatest[3]);
                        // (A share is told by where it and those before it end, so it can be off by half a part at each side.)
                        Assert.True(Math.Abs(wanted * 255 - share) <= 1.0001, $"{place.Name} {column}, {row}: {share} parts of {region.Id}, not {wanted * 255}");
                    }
                    seen[grounds.Length]++;
                    foreach (var (one, _) in grounds)
                    {
                        var region = World.Region(one.Region);
                        if (region.Record.Terrain is null)
                        {
                            Assert.Equal((null, null), (one.Cover, one.Tone));
                            continue;
                        }
                        var source = BakeWorld.Terrain(region.Record.Terrain)!;
                        var at = source.InPictures(region.ToLocal(point));
                        int c = (int)Math.Floor((at.X - source.X0) / source.Step + 0.5), r = (int)Math.Floor((at.Y - source.Y0) / source.Step + 0.5);
                        if (source.At(c, r) is not { } kind)
                            continue;
                        if (shore > 0 && source.Water.Length > 0 && source.Water[r * source.Columns + c] >= WorldTerrain.Wet && slow.IsMadeDry(place.Column * Size + column, place.Row * Size + row))
                        {
                            Assert.Contains((one.Cover, one.Tone), NearestDry(source, c, r));
                            dried++;
                        }
                        else
                            Assert.Equal((kind.Cover, kind.Tone), (one.Cover, one.Tone));
                    }
                }
        Assert.True(seen[1] > 10_000 && seen[2] > 700 && seen[3] > 100 && deep > 1_000 && dried > 100, $"{string.Join(", ", seen)} places of none, one, two and three regions, {deep} under water, {dried} made dry");
    }

    /// <summary>What lies in the cells with ground and no water that are the fewest steps to the side, up or down from a cell.</summary>
    static HashSet<(string?, string?)> NearestDry(WorldTerrain source, int column, int row)
    {
        for (var steps = 1; ; steps++)
        {
            var found = new HashSet<(string?, string?)>();
            for (var x = -steps; x <= steps; x++)
                foreach (var y in new[] { Math.Abs(x) - steps, steps - Math.Abs(x) })
                    if (column + x is var c && row + y is var r && c >= 0 && r >= 0 && c < source.Columns && r < source.Rows && source.Water[r * source.Columns + c] < WorldTerrain.Wet && source.At(c, r) is { } kind)
                        found.Add((kind.Cover, kind.Tone));
            if (found.Count > 0)
                return found;
        }
    }

    /// <summary>A sample's grounds and how many 255ths of each are seen; every other number it has says its last ground again.</summary>
    static (WorldTileGround Ground, int Share)[] GroundsAt(TileSamples samples, int column, int row)
    {
        int first = samples.CellAt(column, row), second = samples.SecondAt(column, row), third = samples.ThirdAt(column, row), share = samples.ShareAt(column, row), last = samples.ThirdShareAt(column, row);
        Assert.True((share < 255) == (second != first) && (last > 0) == (third != second), $"{column}, {row}: {share} of {first}, {last} of {third}, beside {second}");
        return [.. new[] { (samples.Grounds[first], share), (samples.Grounds[second], 255 - share - last), (samples.Grounds[third], last) }.Where(g => g.Item2 > 0)];
    }

    /// <summary>Up to three are seen as their shares are of each other; where a fourth gives way to another, neither is seen, so nothing jumps there; together they are always the whole; a share too small for a 255th is none.</summary>
    [Fact]
    public void AFourthGoesOutBeforeItTakesAnothersPlace()
    {
        static GroundMix Two(int first, int second, byte share) => new(first, second, second, share, 0);
        Assert.Equal((Two(1, 2, 191), Two(0, 2, 51)), (GroundMix.Of([0, 0.75, 0.25]), GroundMix.Of([0.2, 0, 0.8])));
        Assert.Equal((GroundMix.Alone(1), GroundMix.Alone(0), GroundMix.Alone(0)), (GroundMix.Of([0.0019, 1]), GroundMix.Of([1, 0.0019, 0]), GroundMix.Of([1])));
        Assert.Equal((new(0, 0, 0, 255, 0), Two(0, 1, 1)), (GroundMix.Alone(0), GroundMix.Of([0.002, 0.998])));
        // Three of them, whatever they come to together: 0.2, 0.3 and 0.5 of the whole end at 51, 127.5 and 255.
        Assert.Equal((new(0, 2, 3, 51, 127), 77), (GroundMix.Of([0.1, 0, 0.15, 0.25]), GroundMix.Of([0.1, 0, 0.15, 0.25]).SecondShare));
        // Three alike, and four alike: the three that come first.
        Assert.Equal((new(0, 1, 2, 85, 85), new(0, 1, 2, 85, 85)), (GroundMix.Of([0.4, 0.4, 0.4]), GroundMix.Of([0.4, 0.4, 0.4, 0.4])));
        // Halves that both round up don't come to more than the whole, and one too small beside them is none.
        Assert.Equal((Two(0, 2, 128), Two(0, 2, 128)), (GroundMix.Of([0.5, 0, 0.5]), GroundMix.Of([0.4995, 0.0009, 0.4995])));

        // The first two 0.4 and 0.3 all the way; the third goes out as the fourth comes in, and then takes the second's place.
        foreach (var order in new int[][] { [0, 1, 2, 3], [3, 1, 0, 2], [2, 0, 3, 1] })
        {
            double[]? before = null;
            var (alone, three) = (0, 0);
            for (var i = 0; i <= 600; i++)
            {
                double[] shares = new double[4], seen = new double[4];
                (shares[order[0]], shares[order[1]], shares[order[2]], shares[order[3]]) = (0.4, 0.3, Math.Max(0, 0.2 - i / 1000.0), i / 1000.0);
                var mix = GroundMix.Of(shares);
                foreach (var (region, part) in new[] { (mix.First, (int)mix.Share), (mix.Second, mix.SecondShare), (mix.Third, mix.ThirdShare) })
                    seen[region] += part / 255.0;
                Assert.Equal(1, seen.Sum(), 9);
                if (before is not null)
                    Assert.All(seen.Zip(before), s => Assert.True(Math.Abs(s.First - s.Second) < 0.012, $"{i}: {s.Second} to {s.First}"));
                (alone, three, before) = (alone + (mix.ThirdShare == 0 ? 1 : 0), three + (mix.ThirdShare > 0 ? 1 : 0), seen);
            }
            Assert.True(alone is > 0 and < 5 && three > 590, $"{alone} of two, {three} of three");
        }
    }

    /// <summary>
    /// Where three regions meet, how much of each is seen goes over evenly from sample to sample: there is no line, on land, however near one looks. The limit is the border of two in the same tile, as
    /// the user approved it, at its steepest (the line they meet at wanders, and where it does so quickly the one goes over into the other on a shorter way): three may not change faster than that.
    /// </summary>
    [Fact]
    public void ThereIsNoLineWhereThreeRegionsMeet()
    {
        var samples = BakeWorld.Tile(Corner).Tile.Samples();
        var (most, ofTwo, asked, where) = (0, 0, 0, "");
        for (var row = 0; row < Size - 1; row++)
            for (var column = 0; column < Size - 1; column++)
            {
                if (samples.ShoreAt(column, row) < 8)
                    continue;
                var here = GroundsAt(samples, column, row).ToDictionary(g => g.Ground.Region, g => g.Share);
                foreach (var (x, y) in new[] { (1, 0), (0, 1) })
                {
                    var next = GroundsAt(samples, column + x, row + y).ToDictionary(g => g.Ground.Region, g => g.Share);
                    var (off, region) = here.Keys.Union(next.Keys).Max(r => (Math.Abs(here.GetValueOrDefault(r) - next.GetValueOrDefault(r)), r));
                    if (Math.Max(here.Count, next.Count) < 3)
                        ofTwo = Math.Max(ofTwo, off);
                    else
                    {
                        if (off > most)
                            (most, where) = (off, $"{region} at {column}, {row}");
                        asked++;
                    }
                }
            }
        Assert.True(asked > 5_000, $"{asked} of three");
        Assert.InRange(ofTwo, 30, 40);
        Assert.True(most > 10 && most <= ofTwo, $"{most} parts of {where}, of two at most {ofTwo}");
    }

    /// <summary>Every tile's grounds pass the record's checks, as a mod's would.</summary>
    [Fact]
    public void TheTilesPassTheirChecks()
    {
        using var world = new TestWorld();
        Assert.All(Baked, b => Assert.Equal((b.Place.Name, ""), (b.Place.Name, string.Join("; ", world.Problems(b.Tile)))));
    }

    /// <summary>The River Aster runs down its whole way through the Vale and never up, in a bed that lies lower than the ground on both sides of it, and through the pond it meets.</summary>
    [Fact]
    public void TheRiverRunsDownTheVale()
    {
        var vale = World.Region("alder-vale");
        var points = vale.Record.Rivers[0].Points().Select(vale.ToContinent).ToArray();
        float HeightAt(WorldPoint point, out bool land)
        {
            var place = TilePlace.At(new(point.X + Step / 2, point.Y + Step / 2));
            var samples = BakeWorld.Tile(place).Tile.Samples();
            var (column, row) = ((int)Math.Floor(point.X / Step + 0.5) - place.Column * Size, (int)Math.Floor(point.Y / Step + 0.5) - place.Row * Size);
            land = samples.IsLand(column, row);
            return samples.HeightAt(column, row);
        }
        var (last, sides) = (float.PositiveInfinity, 0);
        for (var i = 1; i < points.Length - 1; i++)
        {
            var height = HeightAt(points[i], out var dry);
            Assert.True(height <= last + (dry ? 1.5 : WorldDataTests.Committed.Tiling!.RiverDepth), $"point {i}: {height} m after {last}");
            last = Math.Min(last, height);
            // 60 units to each side.
            double dx = points[i + 1].X - points[i - 1].X, dy = points[i + 1].Y - points[i - 1].Y, length = Math.Sqrt(dx * dx + dy * dy);
            foreach (var side in new[] { -60, 60 })
                if (HeightAt(new(points[i].X - dy / length * side, points[i].Y + dx / length * side), out var land) is var bank && land && dry)
                    sides += bank > height + 4 ? 1 : 0;
        }
        Assert.True(sides > 200, $"the bed lies lower than {sides} of {2 * points.Length} places beside it");
    }

    /// <summary>
    /// The Stoneveil as one mountain (the user, 2026-12-24, GM4-76: "Joined"): its three regions' pictures lie stretched over the gaps between them, so the slopes go on where they broke off;
    /// and nothing else moves: every sample is land or water, and as far from the shore, as with the pictures as they were painted; roads, towns and sites are the records'.
    /// </summary>
    [Fact]
    public void TheStoneveilIsJoinedAndNothingElseMoves()
    {
        string[] three = ["stoneveil-summit", "high-stoneveil", "stoneveil-foothills"];
        Assert.Equal(three, World.Regions.Where(r => r.Record.Terrain is { } name && BakeWorld.Terrain(name)!.Lies is not null).OrderBy(r => r.Y0).Select(r => r.Id));
        var apart = BakeWorld.Bake(WorldDataTests.Committed, name => Plain(BakeWorld.Terrain(name)!));
        var tiles = apart.Places.Where(p => three.Any(r => World.Region(r) is var box && p.PointOf(Size, Size) is var end && p.PointOf(0, 0) is var start && end.X > box.X0 - 300 && start.X < box.X1 + 300 && end.Y > box.Y0 - 300 && start.Y < box.Y1 + 300)).ToArray();
        Assert.InRange(tiles.Length, 35, 60);
        var (ground, land) = (0, 0);
        foreach (var (place, before, now) in tiles.AsParallel().AsOrdered().Select(p => (p, apart.Tile(p).Tile.Samples(), BakeWorld.Tile(p).Tile.Samples())))
            for (var row = 0; row < Size; row++)
                for (var column = 0; column < Size; column++)
                {
                    if (before.ShoreAt(column, row) != now.ShoreAt(column, row))
                        Assert.Fail($"{place.Name} {column}, {row}: {now.ShoreAt(column, row)} from the shore, not {before.ShoreAt(column, row)}");
                    land += now.IsLand(column, row) ? 1 : 0;
                    ground += Math.Abs(before.HeightAt(column, row) - now.HeightAt(column, row)) > 1 ? 1 : 0;
                }
        Assert.True(land > 500_000 && ground > land / 3, $"{land} on land, {ground} of them at another height");
        // What the two pictures have where their maps' halves of the gap meet: how far apart the heights are, by the middle one of 1,000 places.
        foreach (var (north, south) in new[] { ("stoneveil-summit", "high-stoneveil"), ("high-stoneveil", "stoneveil-foothills") })
        {
            double Apart(Func<WorldTerrain, WorldTerrain> of)
            {
                double? HeightAt(string id, WorldPoint point)
                {
                    var (region, source) = (World.Region(id), of(BakeWorld.Terrain(id)!));
                    var at = source.InPictures(region.ToLocal(point));
                    int column = (int)((at.X - source.X0) / source.Step), row = (int)((at.Y - source.Y0) / source.Step);
                    return column < 0 || row < 0 || column >= source.Columns || row >= source.Rows || source.Grounds[row * source.Columns + column] == 0 ? null : source.Heights[row * source.Columns + column];
                }
                var seam = (World.Region(north).Y1 + World.Region(south).Y0) / 2;
                var steps = Enumerable.Range(0, 1000).Select(i => new WorldPoint(World.Region(south).X0 + i * 2.2, seam)).Where(p => World.LandAt(p) > 0).Select(p => HeightAt(north, p) - HeightAt(south, p)).Where(d => d is not null).Select(d => Math.Abs(d!.Value)).Order().ToArray();
                Assert.True(steps.Length > 300, $"{steps.Length} places on both pictures");
                return steps[steps.Length / 2];
            }
            Assert.True(Apart(Plain) is > 500 and var before && Apart(t => t) is < 300 and var now && before > 3 * now, $"{north} and {south}: {Apart(Plain)} m apart as painted, {Apart(t => t)} joined");
        }
    }

    static WorldTerrain Plain(WorldTerrain of) => new() { X0 = of.X0, Y0 = of.Y0, Step = of.Step, Columns = of.Columns, Rows = of.Rows, Heights = of.Heights, Grounds = of.Grounds, Kinds = of.Kinds, Water = of.Water };

    // ---------------- A small world ----------------

    /// <summary>Land 1,200 units past the maps' middle line, so its rim is sea.</summary>
    static double Shelf(WorldPoint p) => 1000 - Math.Max(Math.Abs(p.X - 1120) - 200, Math.Abs(p.Y - 560));

    static double Lake(WorldPoint p, double x, double y, double rx, double ry) => (Math.Sqrt(Math.Pow((p.X - x) / rx, 2) + Math.Pow((p.Y - y) / ry, 2)) - 1) * Math.Min(rx, ry);

    static ContinentBake Bake(WorldTables world, WorldTerrain west, WorldTerrain east, int threads = -1) => BakeWorld.Bake(world, name => name switch { "west" => west, "east" => east, _ => null }, threads);

    /// <summary>The samples of a bake by their place in the continent's lattice.</summary>
    static Func<int, int, (float Height, double Shore, WorldTileGround Ground, byte Share)> Reader(ContinentBake bake)
    {
        var tiles = new Dictionary<TilePlace, TileSamples>();
        return (column, row) =>
        {
            var place = new TilePlace((int)Math.Floor(column / (double)Size), (int)Math.Floor(row / (double)Size));
            if (!tiles.TryGetValue(place, out var tile))
                tiles.Add(place, tile = bake.Tile(place).Tile.Samples());
            var (x, y) = (column - place.Column * Size, row - place.Row * Size);
            return (tile.HeightAt(x, y), tile.ShoreAt(x, y), tile.GroundAt(x, y), tile.ShareAt(x, y));
        };
    }

    /// <summary>
    /// A lake over the line between two regions, of which one lies 200 m higher, and over six tiles: one height all over, the lowest ground of its whole shore; the sea stays
    /// at 0. Its shore is the lake's height all round, and at and across the tiles' edges the ground is what it is in one piece.
    /// </summary>
    [Fact]
    public void ALakeOverRegionsAndTilesHasOneHeight()
    {
        using var folder = new ScratchFolder();
        double Land(WorldPoint p) => Math.Min(Shelf(p), Lake(p, 1100, 716.8, 420, 110));
        var world = BakeWorld.Small(folder, Land);
        WorldTerrain west = BakeWorld.Ground((x, y) => 90 + x / 20), east = BakeWorld.Ground((x, y) => 330 - y / 40);
        var bake = Bake(world, west, east);
        var at = Reader(bake);
        var slow = new OnePieceGround(world, name => name == "west" ? west : east);
        var lake = slow.WaterAt((int)(1100 / Step), 256);
        Assert.True(lake is { IsSea: false, Samples: > 15_000, Level: > 100 and < 160 }, $"{lake.Samples} samples at {lake.Level} m");
        var level = (float)(Math.Floor(lake.Level * 7 + 0.5) / 7);
        var (tiles, regions, wet, edge) = (new HashSet<TilePlace>(), new HashSet<string>(), 0, 0);
        for (var row = (int)(560 / Step); row < 880 / Step; row++)
            for (var column = (int)(640 / Step); column < 1560 / Step; column++)
            {
                var sample = at(column, row);
                if (sample.Shore > 0)
                {
                    // Nothing on its shore lies lower than the lake.
                    if (sample.Shore < 3)
                    {
                        Assert.InRange(sample.Height, level - 0.2, level + 4);
                        edge++;
                    }
                    continue;
                }
                Assert.True(Math.Abs(sample.Height - level) < 0.001, $"{column}, {row}: {sample.Height} m in a lake at {level} m");
                Assert.Same(lake, slow.WaterAt(column, row));
                tiles.Add(new(column / Size, row / Size));
                if (sample.Ground.Cover is not null)
                    regions.Add(sample.Ground.Region);
                wet++;
            }
        Assert.Equal((lake.Samples, 6, 2), (wet, tiles.Count, regions.Count));
        Assert.True(edge > 300, $"{edge} at the shore");
        // Beside the edges x 716.8 and 1433.6 and y 716.8, as far off the lake as it pulls and farther.
        foreach (var (column, row) in from line in new[] { 254, 255, 256, 257, 511, 512 } from along in Enumerable.Range(0, 14) from turned in new[] { false, true } select turned ? (230 + along * 25, Math.Min(line, 257)) : (line, 170 + along * 13))
        {
            var (height, shore) = slow.Sample(column, row);
            var sample = at(column, row);
            Assert.True(Math.Abs(sample.Height - height) <= 1.01 / 7 && Math.Abs(sample.Shore - shore) <= (Math.Abs(shore) < 8 ? 0.26 : 1.01), $"{column}, {row}: {sample.Height} m, {sample.Shore} from the shore; in one piece {height}, {shore}");
        }
        // The sea at the land's rim.
        Assert.Equal((0f, true), (at((int)(1120 / Step), (int)(-470 / Step)).Height, at((int)(1120 / Step), (int)(-470 / Step)).Shore < 0));
    }

    /// <summary>Two ponds that touch by a corner only, just where four tiles meet or 30 samples on in the middle of one, are one water; two samples of land between them make them two.</summary>
    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0, 2, false)]
    [InlineData(30, 0, true)]
    [InlineData(30, 2, false)]
    public void PondsThatTouchByACornerAreOneWater(int on, int apart, bool one)
    {
        using var folder = new ScratchFolder();
        var world = BakeWorld.Small(folder, Shelf);
        // A cell of the picture is a sample; (512, 512) of the region is the first sample of the tile e01-s01.
        double Pond(double x, double y) => x - on * 2 is >= 490 and < 512 && y - on * 2 is >= 490 and < 512 || x - (on + apart) * 2 is >= 512 and < 540 && y - (on + apart) * 2 is >= 512 and < 540 ? 1 : 0;
        var at = Reader(Bake(world, BakeWorld.Ground((x, y) => 100 + (y - on * 2) / 4, water: Pond), BakeWorld.Ground((_, _) => 60)));
        var (first, second) = (at(on + 250, on + 250), at(on + 262, on + 262));
        Assert.True(first.Shore <= 0 && second.Shore <= 0);
        Assert.Equal(one, first.Height == second.Height);
        Assert.InRange(first.Height, 220, 224);
        if (!one)
            Assert.InRange(second.Height, 226, 232);
    }

    /// <summary>A river that runs through a pond comes out of it at the pond's height and gets as deep as elsewhere (8 m) a bank's width on: its bed has no step at the shore.</summary>
    [Fact]
    public void ABedIsShallowWhereItMeetsALake()
    {
        using var folder = new ScratchFolder();
        var river = new WorldPath { Name = "Rill", Start = new(400, 700), Pieces = [new WorldPathPiece.Line { To = new(400, -500) }] };
        var world = BakeWorld.Small(folder, Shelf, west: r => r with { Rivers = [river] });
        static double Height(double y) => 100 + y / 8;
        var at = Reader(Bake(world, BakeWorld.Ground((_, y) => Height(y), water: (x, y) => x is >= 340 and <= 460 && y is >= 180 and <= 240 ? 1 : 0), BakeWorld.Ground((_, _) => 60)));
        var level = at(200, 105).Height;
        Assert.True(at(200, 105).Shore < 0 && level > Height(170) && level < Height(180), $"{level} m in the pond");
        var shore = Enumerable.Range(0, 20).Select(i => 95 - i).First(row => at(200, row).Shore > 0);
        Assert.InRange(at(200, shore).Height, level - 1, level);
        Assert.InRange(at(200, 60).Height, Height(120) - 8.3, Height(120) - 7);
        for (var row = shore; row > 60; row--)
            Assert.InRange(at(200, row).Height - at(200, row - 1).Height, 0, 2);
    }

    /// <summary>A river runs down from its higher end, whichever end of its path that is; hills on its way are cut through, and where it reaches the sea its bed does.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARiversBedNeverRisesOnItsWayDown(bool drawnUphill)
    {
        using var folder = new ScratchFolder();
        WorldPoint top = new(400, 700), mouth = new(400, -500);
        var river = new WorldPath { Name = "Rill", Start = drawnUphill ? mouth : top, Pieces = [new WorldPathPiece.Line { To = drawnUphill ? top : mouth }] };
        var world = BakeWorld.Small(folder, Shelf, west: r => r with { Rivers = [river] });
        // Down from 180 m in the south to the northern coast, with a ridge 60 m high across.
        double Height(double x, double y) => 100 + y / 8 + 60 * Math.Exp(-Math.Pow((y - 300) / 60, 2));
        var at = Reader(Bake(world, BakeWorld.Ground(Height), BakeWorld.Ground((_, _) => 60)));
        var (last, reached) = (float.PositiveInfinity, false);
        for (var row = 340; row > -400 * 1.4 / Step; row--)
        {
            var here = at(200, row);
            if (here.Shore <= 0)
            {
                reached = true;
                Assert.Equal(0, here.Height);
                break;
            }
            Assert.True(here.Height <= last + 0.15f && here.Height >= 0, $"row {row}: {here.Height} m after {last}");
            last = here.Height;
        }
        Assert.True(reached && last < 3, $"{last} m at the mouth");
        // Before the ridge 8 m under its own ground; in it far lower than the ridge, which stands a little way off as it was.
        Assert.InRange(at(200, 330).Height, Height(400, 660) - 8.3, Height(400, 660) - 7);
        Assert.InRange(at(200, 150).Height, 110, Height(400, 480) - 7);
        Assert.InRange(at(200 + 40, 150).Height, Height(0, 300) - 0.2, Height(0, 300) + 0.2);
        // Flat across the river's width, 7 of the region's units.
        Assert.Equal(at(200, 330).Height, at(201, 330).Height);
    }

    /// <summary>A hole in a region's picture takes the nearest ground of the picture, its height too, and is told with its region, its count and its box; the same place under water isn't one.</summary>
    [Fact]
    public void AHoleTakesTheNearestGroundAndIsTold()
    {
        using var folder = new ScratchFolder();
        var world = BakeWorld.Small(folder, Shelf);
        static bool Hole(double x, double y) => x is >= 300 and <= 340 && y is >= 200 and <= 220;
        // (And one under a pond, up to its shore.)
        static bool Pond(double x, double y) => x is >= 500 and <= 560 && y is >= 200 and <= 260;
        var west = BakeWorld.Ground((x, y) => Hole(x, y) ? 5000 : 100, sand: (x, _) => x < 320, none: (x, y) => Hole(x, y) || Pond(x, y), water: (x, y) => Pond(x, y) ? 1 : 0);
        var bake = Bake(world, west, BakeWorld.Ground((_, _) => 60));
        var at = Reader(bake);
        Assert.Equal((100f, "sand", 100f, "grass"), (at(151, 105).Height, at(151, 105).Ground.Cover, at(169, 105).Height, at(169, 105).Ground.Cover));
        Assert.True(at(252, 115).Shore is < 0 and > -12 && at(252, 115).Ground.Cover == "grass", $"{at(252, 115)}");
        var told = bake.All().SelectMany(b => b.Baked.Bare).ToArray();
        Assert.Equal(new ContinentBake.Bare("west", new(0, 0), 21 * 11, 300, 200, 340, 220), Assert.Single(told));
        Assert.Equal(["west: 231 places on land have no ground in the region's picture and take its nearest, x 300 to 340, y 200 to 220 of the region (e00-s00)"], ContinentBake.Tell(told));
    }

    /// <summary>A region without a source lies flat at the bake's height for it, on land and all alone; its neighbour's heights go over to it, wider than the grounds do.</summary>
    [Fact]
    public void ARegionWithoutASourceLiesFlat()
    {
        using var folder = new ScratchFolder();
        var world = BakeWorld.Small(folder, Shelf, east: r => r with { Terrain = null });
        var at = Reader(BakeWorld.Bake(world, name => name == "west" ? BakeWorld.Ground((_, _) => 260) : null));
        Assert.Equal((60f, new() { Region = "east" }), (at(700, 200).Height, at(700, 200).Ground));
        Assert.Equal((260f, "west"), (at(100, 200).Height, at(100, 200).Ground.Region));
        int heights = 0, grounds = 0, steepest = 0;
        for (var column = 100; column < 700; column++)
        {
            heights += at(column, 200).Height is > 60 and < 260 ? 1 : 0;
            grounds += at(column, 200).Share is > 0 and < 255 ? 1 : 0;
            steepest = Math.Max(steepest, (int)Math.Abs(at(column + 1, 200).Height - at(column, 200).Height));
        }
        Assert.True(heights > 80 && grounds is > 10 and < 60 && steepest < 8, $"{heights} samples between, {grounds} with both grounds, at most {steepest} m a step");
    }

    /// <summary>Pictures laid in another frame are taken from the place that lies there, heights, grounds and water alike.</summary>
    [Fact]
    public void PicturesCanLieInAnotherFrame()
    {
        using var folder = new ScratchFolder();
        var world = BakeWorld.Small(folder, Shelf);
        var plain = BakeWorld.Ground((_, y) => 500 + y / 2, sand: (_, y) => y < 400, water: (x, y) => x is > 100 and < 140 && y is > 500 and < 540 ? 1 : 0);
        var laid = new WorldTerrain { X0 = plain.X0, Y0 = plain.Y0, Step = 2, Columns = plain.Columns, Rows = plain.Rows, Heights = plain.Heights, Grounds = plain.Grounds, Kinds = plain.Kinds, Water = plain.Water, Lies = (new(0, 200), new(800, 600)) };
        Assert.Equal((new WorldPoint(7, 400), new WorldPoint(7, 100), new WorldPoint(7, 650)), (laid.InPictures(new(7, 400)), laid.InPictures(new(7, -200)), laid.InPictures(new(7, 900))));
        var at = Reader(Bake(world, laid, BakeWorld.Ground((_, _) => 60)));
        // (y 300 of the region shows the pictures' 350, y 500 their 450; the pond's 500 to 540 lies from 600 to 680.)
        Assert.Equal((675f, "sand", 725f, "grass"), (at(150, 150).Height, at(150, 150).Ground.Cover, at(150, 250).Height, at(150, 250).Ground.Cover));
        Assert.True(at(60, 320).Shore <= 0 && at(60, 338).Shore <= 0 && at(60, 270).Shore > 0 && at(60, 345).Shore > 0);
    }

    /// <summary>Where its two frames meet at a place of the map that is the pictures' own, the pictures go on from there as they are.</summary>
    [Fact]
    public void AFrameCanEndWhereThePicturesAreAsTheyLie()
    {
        var terrain = new WorldTerrain { X0 = 0, Y0 = 0, Step = 2, Columns = 2, Rows = 2, Heights = new float[4], Grounds = [1, 1, 1, 1], Kinds = [new("#ffffff", "grass", "g")], Water = [], Lies = (new(-100, 0), new(300, 300)) };
        Assert.Equal([-75, 0, 150, 300, 301, 900], new double[] { -200, -100, 100, 300, 301, 900 }.Select(y => terrain.InPictures(new(1, y)).Y));
        Assert.Equal(new WorldPoint(1, 900), new WorldTerrain { X0 = 0, Y0 = 0, Step = 2, Columns = 2, Rows = 2, Heights = new float[4], Grounds = [1, 1, 1, 1], Kinds = terrain.Kinds, Water = [] }.InPictures(new(1, 900)));
    }

    // ---------------- The same everywhere ----------------

    /// <summary>The same bytes on one thread and on eight, in whatever order the tiles are asked for, and under a culture that writes numbers its own way.</summary>
    [Fact]
    public void TheTilesAreTheSameBytesEveryTime()
    {
        TilePlace[] some = [new(1, 0), new(-5, 3), new(12, 1)];
        var before = CultureInfo.CurrentCulture;
        try
        {
            // (The tests run without the system's cultures: one made up here, with a comma for the point.)
            var other = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            (other.NumberFormat.NumberDecimalSeparator, other.NumberFormat.NumberGroupSeparator, other.NumberFormat.NegativeSign) = (",", ".", "~");
            CultureInfo.CurrentCulture = other;
            var bake = BakeWorld.Bake(WorldDataTests.Committed, threads: 1);
            Assert.All(some.Reverse(), p => Assert.True(Bytes(bake.Tile(p).Tile).AsSpan().SequenceEqual(Bytes(BakeWorld.Tile(p).Tile)), p.Name));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
        using var folder = new ScratchFolder();
        var world = BakeWorld.Small(folder, p => Math.Min(Shelf(p), Lake(p, 1100, 716.8, 420, 110)), west: r => r with { Rivers = [new() { Name = "Rill", Start = new(400, 700), Pieces = [new WorldPathPiece.Line { To = new(400, -500) }] }] });
        WorldTerrain west = BakeWorld.Ground((x, y) => 90 + x / 20 + y / 30), east = BakeWorld.Ground((x, y) => 330 - y / 40);
        var one = Bake(world, west, east, 1).All();
        var eight = Bake(world, west, east, 8).All();
        Assert.Equal(one.Select(b => b.Place), eight.Select(b => b.Place));
        Assert.All(one.Zip(eight), pair => Assert.True(Bytes(pair.First.Baked.Tile).AsSpan().SequenceEqual(Bytes(pair.Second.Baked.Tile)), pair.First.Place.Name));
    }

    /// <summary>The tiles are where land is or can be seen from: every other place is sea as far as a distance to the shore is told, and each tile beside one ends in just the sea's floor.</summary>
    [Fact]
    public void WhereThereIsNoTileIsOnlySea()
    {
        using var folder = new ScratchFolder();
        // (The coast 150 units off a tile's edge in the west, so the tile past it is needed, and 230 off one in the north, so it isn't.)
        var world = BakeWorld.Small(folder, p => Math.Min(Math.Min(p.X + 566.8, 1500 - p.X), Math.Min(p.Y + 486.8, 1200 - p.Y)));
        var bake = Bake(world, BakeWorld.Ground((_, _) => 100), BakeWorld.Ground((_, _) => 100));
        var continent = new Continent(world);
        Assert.Contains(new TilePlace(-2, 0), bake.Places);
        Assert.DoesNotContain(new TilePlace(0, -2), bake.Places);
        Assert.Equal(bake.Places, bake.Places.Distinct().Order());
        var tiles = bake.All().ToDictionary(b => b.Place, b => b.Baked.Tile.Samples());
        var beside = 0;
        for (var row = -4; row <= 4; row++)
            for (var column = -4; column <= 6; column++)
            {
                TilePlace place = new(column, row);
                if (tiles.ContainsKey(place))
                    continue;
                for (var i = 0; i < Size; i += 15)
                    for (var k = 0; k < Size; k += 15)
                        Assert.True(continent.LandAt(place.PointOf(i, k)) <= 0);
                foreach (var (next, at) in new (TilePlace, Func<int, (int, int)>)[] { (new(column - 1, row), k => (Size - 1, k)), (new(column + 1, row), k => (0, k)), (new(column, row - 1), k => (k, Size - 1)), (new(column, row + 1), k => (k, 0)) })
                    if (tiles.TryGetValue(next, out var tile))
                        for (var k = 0; k < Size; k++, beside++)
                            Assert.Equal((next, k, ContinentTiles.SeaHeight, ContinentTiles.SeaShore), (next, k, tile.HeightAt(at(k).Item1, at(k).Item2), tile.ShoreAt(at(k).Item1, at(k).Item2)));
            }
        Assert.True(beside >= 12 * Size, $"{beside} samples beside a missing tile");
    }
}
