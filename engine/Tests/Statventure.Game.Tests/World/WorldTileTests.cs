using System.Globalization;
using System.Security.Cryptography;
using Statventure.Game.Data.World;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>The baked tile as a record (GM4 step B5; Docs/Assets.md, "The map's tiles"): its place in its name, its samples packed and given back, and its checks as a mod's maker reads them.</summary>
public class WorldTileTests
{
    const int Count = WorldTile.Size * WorldTile.Size;

    static WorldTileGround Grass => new() { Region = "alder-vale", Cover = "grass", Tone = WorldDataTests.Committed.Regions["alder-vale"].Ground!.Tones[0].Name };
    static WorldTileGround Deep => new() { Region = "alder-vale" };

    static WorldTile Tile(Func<int, int>? height = null, Func<int, double>? shore = null, Func<int, int>? cell = null, int lowest = -3) => WorldTile.Of([Grass, Deep], lowest,
        [.. Enumerable.Range(0, Count).Select(i => (ushort)(height?.Invoke(i) ?? 0))], [.. Enumerable.Range(0, Count).Select(i => (byte)(cell?.Invoke(i) ?? 0))], [.. Enumerable.Range(0, Count).Select(i => WorldTile.ShoreCode(shore?.Invoke(i) ?? 200))]);

    [Theory]
    [InlineData(3, 0, "e03-s00")]
    [InlineData(-1, -5, "w01-n05")]
    [InlineData(0, 12, "e00-s12")]
    [InlineData(-104, 9999, "w104-s9999")]
    public void ATilesNameIsItsPlace(int column, int row, string name)
    {
        TilePlace place = new(column, row);
        Assert.Equal((name, place), (place.Name, TilePlace.Of(name)));
        Assert.Equal("world/tiles/" + name, WorldNames.TilePath(place));
        Assert.Equal(name, TileNameRule.Instance.NameOf(WorldNames.TilesFolder, WorldNames.TilePath(place)));
    }

    /// <summary>A place has one name, and what isn't a place's is no tile's.</summary>
    [Fact]
    public void WhatIsntAPlaceIsNoTilesName()
    {
        foreach (var name in new[] { "", "e3-s00", "e003-s00", "w00-s00", "e00-n00", "s00-e00", "e00s00", "E00-s00", "e00-s00 ", "e10000-s00", "e00-s00/a", "+1-s00", "e0١-s00" })
        {
            Assert.Null(TilePlace.Of(name));
            Assert.Null(TileNameRule.Instance.PathOf(WorldNames.TilesFolder, name));
        }
        Assert.Throws<ArgumentException>(() => WorldNames.TilePath(new(10_000, 0)));
    }

    /// <summary>The tiles are counted from (0, 0): a point belongs to one, the one whose first sample is north-west of it.</summary>
    [Fact]
    public void ThePlacesAreCountedFromTheContinentsPoint()
    {
        Assert.Equal((256, 2.8, 716.8), (WorldTile.Size, WorldTile.Step, WorldTile.Side));
        Assert.Equal([new(0, 0), new(-1, -1), new(0, -1), new(1, 0), new(-8, 3)], new WorldPoint[] { new(0, 0), new(-0.01, -0.01), new(716.7, -716.8), new(716.81, 716.7), new(-5050, 2200) }.Select(TilePlace.At));
        Assert.Equal((new WorldPoint(716.8, -1433.6), new WorldPoint(716.8 + 14, -1433.6 + 28)), (new TilePlace(1, -2).PointOf(0, 0), new TilePlace(1, -2).PointOf(5, 10)));
        // From north to south, each row from west to east.
        Assert.Equal(["e00-n01", "w02-s00", "e01-s00", "w01-s01"], new TilePlace[] { new(-1, 1), new(1, 0), new(-2, 0), new(0, -1) }.Order().Select(p => p.Name));
    }

    /// <summary>Every sample comes back as it went in, through the packed form and both forms of the record: steep, flat, and jumping from the lowest to the highest a tile holds.</summary>
    [Fact]
    public void TheSamplesComeBackAsTheyWentIn()
    {
        var random = new System.Random(41);
        int[] heights = [.. Enumerable.Range(0, Count).Select(i => (i % 7) switch { 0 => 0, 1 => ushort.MaxValue, 2 => random.Next(65536), _ => 30_000 + i % 256 * 40 + i / 256 })];
        int[] cells = [.. Enumerable.Range(0, Count).Select(_ => random.Next(2))];
        double[] shore = [.. Enumerable.Range(0, Count).Select(i => i % 5 == 0 ? 198 : i % 5 == 1 ? -198 : random.NextDouble() * 400 - 200)];
        var tile = Tile(i => heights[i], i => shore[i], i => cells[i], -250);
        foreach (var read in new[] { tile, (WorldTile)RecordSerializer.FromBinary(typeof(WorldTile), RecordSerializer.ToBinary(typeof(WorldTile), tile)), (WorldTile)RecordSerializer.FromJson(typeof(WorldTile), RecordSerializer.ToJsonUtf8(typeof(WorldTile), tile)) })
        {
            var samples = read.Samples();
            for (var i = 0; i < Count; i++)
            {
                var (column, row) = (i % 256, i / 256);
                Assert.Equal((i, -250 + heights[i] / 7f, (byte)cells[i], WorldTile.ShoreOf(WorldTile.ShoreCode(shore[i]))), (i, samples.HeightAt(column, row), samples.CellAt(column, row), samples.ShoreAt(column, row)));
                Assert.Same(read.Grounds[cells[i]], samples.GroundAt(column, row));
            }
        }
        // Even ground packs into nothing but its first sample: what a slope is made of is small.
        Assert.Equal(new byte[] { 8 }, Tile(_ => 4).Heights.Where(b => b != 0));
        Assert.Equal(1 + 255 + 255, Tile(i => 1 + i % 256 * 3 + i / 256 * 2).Heights.Count(b => b != 0));
    }

    /// <summary>A distance to the shore is told to a quarter of a unit up to 8 and to two units up to 198; land is never told as water, however near the shore.</summary>
    [Fact]
    public void TheDistancesToTheShoreAreFineNearIt()
    {
        Assert.Equal(198, WorldTile.FarthestShore);
        foreach (var distance in Enumerable.Range(0, 4100).Select(i => i / 20.0))
        {
            double land = WorldTile.ShoreOf(WorldTile.ShoreCode(distance)), water = WorldTile.ShoreOf(WorldTile.ShoreCode(-distance));
            var off = distance <= 8 ? 0.125 : distance <= 199 ? 1 : distance - 198;
            Assert.True(Math.Abs(water + distance) <= off + 1e-9, $"{distance} in water is told as {water}");
            Assert.True(water <= 0);
            if (distance > 0)
                Assert.True(land > 0 && Math.Abs(land - distance) <= (distance < 0.125 ? 0.25 : off) + 1e-9, $"{distance} on land is told as {land}");
        }
        Assert.All(Enumerable.Range(-127, 255), code => Assert.Equal(code, WorldTile.ShoreCode(WorldTile.ShoreOf((sbyte)code))));
    }

    // ---------------- The checks ----------------

    static string[] Problems(WorldTile tile)
    {
        using var world = new TestWorld();
        return [.. world.Problems(tile)];
    }

    static WorldTile Copy(WorldTile from, IReadOnlyList<WorldTileGround>? grounds = null, byte[]? heights = null, byte[]? cells = null, byte[]? shore = null, byte[]? second = null, byte[]? share = null, byte[]? third = null, byte[]? thirdShare = null) =>
        new() { Grounds = grounds ?? from.Grounds, Lowest = from.Lowest, Heights = heights ?? from.Heights, Cells = cells ?? from.Cells, Shore = shore ?? from.Shore, Second = second ?? from.Second, Share = share ?? from.Share, Third = third ?? from.Third, ThirdShare = thirdShare ?? from.ThirdShare };

    static WorldTileGround Marsh => new() { Region = "gloamfen-marsh" };

    /// <summary>Grass, over into the marsh from column 100 to column 150.</summary>
    static WorldTile Mixed(Func<int, byte>? share = null, Func<int, byte>? second = null)
    {
        byte Share(int i) => (byte)Math.Clamp(255 - (i % 256 - 100) * 5, 5, 255);
        return WorldTile.Of([Grass, Deep, Marsh], 0, new ushort[Count], new byte[Count], new sbyte[Count], [.. Enumerable.Range(0, Count).Select(i => second?.Invoke(i) ?? (byte)(Share(i) < 255 ? 2 : 0))], [.. Enumerable.Range(0, Count).Select(i => share?.Invoke(i) ?? Share(i))]);
    }

    /// <summary>A second ground and its share come back as they went in, and a tile without a border has neither: each of its samples has its one ground, whole.</summary>
    [Fact]
    public void ASecondGroundIsOnlyInTilesWithABorder()
    {
        var random = new System.Random(7);
        byte[] shares = [.. Enumerable.Range(0, Count).Select(_ => (byte)random.Next(1, 256))];
        var tile = Mixed(i => shares[i], i => (byte)(shares[i] < 255 ? 2 : 0));
        foreach (var read in new[] { tile, (WorldTile)RecordSerializer.FromBinary(typeof(WorldTile), RecordSerializer.ToBinary(typeof(WorldTile), tile)), (WorldTile)RecordSerializer.FromJson(typeof(WorldTile), RecordSerializer.ToJsonUtf8(typeof(WorldTile), tile)) })
        {
            var samples = read.Samples();
            for (var i = 0; i < Count; i++)
                Assert.Equal((i, shares[i], shares[i] < 255 ? 2 : 0), (i, samples.ShareAt(i % 256, i / 256), samples.SecondAt(i % 256, i / 256)));
        }
        Assert.Equal((null, null, null, null), (Tile().Second, Tile().Share, tile.Third, tile.ThirdShare));
        var plain = Tile(cell: i => i % 2).Samples();
        Assert.All(Enumerable.Range(0, 256), i => Assert.Equal((i % 2, 255), (plain.SecondAt(i, 9), plain.ShareAt(i, 9))));
        // What is even packs into nothing: only the first sample and the 50 steps of each row say something.
        Assert.Equal(1 + 50 * 256, Mixed().Share!.Count(b => b != 0));
    }

    static WorldTileGround Coast => new() { Region = "sunward-coast" };

    /// <summary>The same with the coast coming in from row 100 to row 125, 5 parts a row, out of the first ground's share.</summary>
    static WorldTile WithAThird(Func<int, (byte Second, byte Share, byte Third, byte ThirdShare)?>? but = null)
    {
        (byte Second, byte Share, byte Third, byte ThirdShare) At(int i)
        {
            var (share, coast) = (Math.Clamp(255 - (i % 256 - 100) * 5, 5, 255), Math.Clamp((i / 256 - 100) * 5, 0, 125));
            return share is 255 or <= 130 || coast == 0 ? ((byte)(share < 255 ? 2 : 0), (byte)share, (byte)(share < 255 ? 2 : 0), (byte)0) : ((byte)2, (byte)(share - coast), (byte)3, (byte)coast);
        }
        var all = Enumerable.Range(0, Count).Select(i => but?.Invoke(i) ?? At(i)).ToArray();
        return WorldTile.Of([Grass, Deep, Marsh, Coast], 0, new ushort[Count], new byte[Count], new sbyte[Count], [.. all.Select(a => a.Second)], [.. all.Select(a => a.Share)], [.. all.Select(a => a.Third)], [.. all.Select(a => a.ThirdShare)]);
    }

    /// <summary>A third ground and its share come back as they went in; what they and the first leave is the second's; a sample without a third says its last ground again.</summary>
    [Fact]
    public void AThirdGroundIsOnlyInTilesWhereThreeRegionsMeet()
    {
        var tile = WithAThird();
        Assert.Empty(Problems(tile));
        foreach (var read in new[] { tile, (WorldTile)RecordSerializer.FromBinary(typeof(WorldTile), RecordSerializer.ToBinary(typeof(WorldTile), tile)), (WorldTile)RecordSerializer.FromJson(typeof(WorldTile), RecordSerializer.ToJsonUtf8(typeof(WorldTile), tile)) })
        {
            var samples = read.Samples();
            (int, int, int, int, int) At(int column, int row) => (samples.CellAt(column, row), samples.SecondAt(column, row), samples.ShareAt(column, row), samples.ThirdAt(column, row), samples.ThirdShareAt(column, row));
            Assert.Equal(((0, 0, 255, 0, 0), (0, 2, 205, 2, 0), (0, 2, 155, 3, 50), (0, 2, 80, 3, 125), (0, 2, 5, 2, 0)), (At(50, 110), At(110, 100), At(110, 110), At(110, 200), At(200, 200)));
            for (var i = 0; i < Count; i++)
            {
                var mix = samples.MixAt(i % 256, i / 256);
                Assert.Equal(255, mix.Share + mix.SecondShare + mix.ThirdShare);
            }
        }
        // Without a third a tile says its second for it.
        Assert.Equal((2, 0), (Mixed().Samples().ThirdAt(120, 7), Mixed().Samples().ThirdShareAt(120, 7)));
        Assert.Equal((1, 0), (Tile(cell: i => i % 2).Samples().ThirdAt(1, 7), Tile(cell: i => i % 2).Samples().ThirdShareAt(1, 7)));
    }

    [Fact]
    public void WhatIsMixedAreRegions()
    {
        Assert.Empty(Problems(Mixed()));
        Assert.Equal(["the sample 120, 0 shows nothing of its first ground (at $.share)"], Problems(Mixed(share: i => (byte)(i % 256 == 120 ? 0 : 255), second: i => (byte)(i % 256 == 120 ? 2 : 0))));
        Assert.Equal(["the sample 7, 3 shows ground number 0 alone and has 2 beside it (at $.second)"], Problems(Mixed(_ => 255, i => (byte)(i == 3 * 256 + 7 ? 2 : 0))));
        Assert.Equal(["the sample 101, 0 mixes two grounds of alder-vale (at $.second)"], Problems(Copy(Mixed(), grounds: [Grass, Marsh, Deep])));
        Assert.Equal(["a sample has ground number 3, and the list ends with 2 (at $.second)"], Problems(Mixed(second: i => (byte)(i % 256 > 100 ? 3 : 0))));
        var tile = Mixed();
        Assert.Equal(["65535 bytes: a tile has 65536 (at $.second)"], Problems(Copy(tile, second: tile.Second![1..])));
        Assert.Equal(["65535 bytes: a tile has 65536 (at $.share)"], Problems(Copy(tile, share: tile.Share![1..])));
        Assert.Equal(["not set: the second ground and the share of the first go together (at $.share)"], Problems(Copy(Tile(), second: new byte[Count])));
        Assert.Equal(["not set: the second ground and the share of the first go together (at $.second)"], Problems(Copy(Tile(), share: new byte[Count])));
    }

    [Fact]
    public void AThirdIsAnotherRegionsAndWithinTheWhole()
    {
        string[] With(byte second, byte share, byte third, byte thirdShare) => Problems(WithAThird(i => i == 9 * 256 + 4 ? (second, share, third, thirdShare) : null));
        Assert.Equal(["the sample 4, 9 shows 200 and 60 parts of 255 (at $.thirdShare)"], With(2, 200, 3, 60));
        Assert.Equal(["the sample 4, 9 shows nothing of its third ground, number 3 (at $.third)"], With(2, 200, 3, 0));
        Assert.Equal(["the sample 4, 9 shows nothing of its third ground, number 3 (at $.third)"], With(0, 255, 3, 0));
        Assert.Equal(["the sample 4, 9 shows a third ground and nothing of its second (at $.thirdShare)"], With(0, 200, 3, 55));
        Assert.Equal(["the sample 4, 9 mixes two grounds of alder-vale (at $.third)"], With(2, 200, 1, 20));
        Assert.Equal(["the sample 4, 9 mixes two grounds of gloamfen-marsh (at $.third)"], With(2, 200, 2, 20));
        var tile = WithAThird();
        Assert.Equal(["a sample has ground number 3, and the list ends with 2 (at $.third)"], Problems(Copy(tile, grounds: [Grass, Deep, Marsh])));
        Assert.Equal(["65535 bytes: a tile has 65536 (at $.third)"], Problems(Copy(tile, third: tile.Third![1..])));
        Assert.Equal(["65535 bytes: a tile has 65536 (at $.thirdShare)"], Problems(Copy(tile, thirdShare: tile.ThirdShare![1..])));
        Assert.Equal(["not set: the third ground and its share go together (at $.thirdShare)"], Problems(Copy(Mixed(), third: Mixed().Second)));
        Assert.Equal(["not set: the third ground and its share go together (at $.third)"], Problems(Copy(Mixed(), thirdShare: new byte[Count])));
        Assert.Equal(["not set, and there is a third ground (at $.second)"], Problems(Copy(Tile(), third: new byte[Count], thirdShare: new byte[Count])));
    }

    [Fact]
    public void ATileHasEverySample()
    {
        var tile = Tile();
        Assert.Empty(Problems(tile));
        Assert.Equal(["131071 bytes: a tile has 131072 (at $.heights)"], Problems(Copy(tile, heights: tile.Heights[1..])));
        Assert.Equal(["65535 bytes: a tile has 65536 (at $.cells)"], Problems(Copy(tile, cells: tile.Cells[1..])));
        Assert.Equal(["0 bytes: a tile has 65536 (at $.shore)"], Problems(Copy(tile, shore: [])));
    }

    [Fact]
    public void EverySampleHasAGroundOfTheList()
    {
        Assert.Equal(["a sample has ground number 2, and the list ends with 1 (at $.cells)"], Problems(Tile(cell: i => i == 40_000 ? 2 : 1)));
        Assert.Equal(["the list has this ground already (at $.grounds[2])"], Problems(Copy(Tile(), grounds: [Grass, Deep, Grass])));
        var many = Enumerable.Range(0, 256).Select(_ => Deep).ToArray();
        Assert.Contains("256 grounds, at most 255 (at $.grounds)", Problems(Copy(Tile(), grounds: many)));
        Assert.DoesNotContain(Problems(Copy(Tile(), grounds: many[1..])), p => p.Contains("at most", StringComparison.Ordinal));
    }

    [Fact]
    public void AGroundNamesARegionACoverAndOneOfTheRegionsColours()
    {
        Assert.Equal(["no region \"nowhere\" (world/regions/nowhere) (at $.grounds[1].region)"], Problems(Copy(Tile(), grounds: [Grass, Deep with { Region = "nowhere" }])));
        Assert.Equal(["no ground cover \"velvet\" (world/covers/velvet) (at $.grounds[0].cover)"], Problems(Copy(Tile(), grounds: [Grass with { Cover = "velvet" }, Deep])));
        Assert.Equal(["alder-vale has no colour \"mauve\" (at $.grounds[0].tone)"], Problems(Copy(Tile(), grounds: [Grass with { Tone = "mauve" }, Deep])));
        // A region without colours has none (the three new ones until their ground is painted, step D9).
        Assert.Equal(["low-city has no colour \"mauve\" (at $.grounds[1].tone)"], Problems(Copy(Tile(), grounds: [Grass, new() { Region = "low-city", Cover = "grass", Tone = "mauve" }])));
    }

    /// <summary>The check of a tile's colours reads the regions it names and nothing else: so a mod that changes another region needs none of the game's tiles checked again.</summary>
    [Fact]
    public void ATilesCheckReadsOnlyTheRegionsItNames()
    {
        using var world = new TestWorld();
        var data = world.Data;
        Assert.Empty(Packs.DataReads.During(() => RecordChecks.Check(Tile(), data), out var asked));
        Assert.Equal(["world/regions/alder-vale"], asked.Paths);
        Assert.Empty(asked.Folders);
    }

    // ---------------- The bake's numbers ----------------

    [Fact]
    public void TheBakesNumbersHaveTheirLimits()
    {
        var tiling = WorldDataTests.Committed.Tiling!;
        Assert.Equal(new WorldTiling { HeightBlend = 300, Shore = 40, Bank = 30, Fall = 25, RiverDepth = 8, UnderWater = 12, BareHeight = 60, DryRound = 50, DryRoad = 6 }, tiling);
        using var world = new TestWorld();
        Assert.Empty(world.Problems(tiling));
        Assert.Equal(["must be above 0 (it is 0) (at $.heightBlend)", "must be above 0 (it is -1) (at $.shore)", "must be above 0 (it is 0) (at $.bank)", "must be above 0 (it is 0) (at $.fall)", "must be 0 or more (it is -2) (at $.riverDepth)", "must be 0 or more (it is -3) (at $.underWater)", "must be 0 or more (it is -4) (at $.dryRound)", "must be 0 or more (it is -6) (at $.dryRoad)"],
            world.Problems(new WorldTiling { HeightBlend = 0, Shore = -1, Bank = 0, Fall = 0, RiverDepth = -2, UnderWater = -3, BareHeight = -5, DryRound = -4, DryRoad = -6 }));
    }
}
