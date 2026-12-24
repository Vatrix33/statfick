using Statventure.Core;
using Statventure.Game.Data.World;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The committed ground.pak (GM4 step B5; Docs/Assets.md, "The map's tiles"): a tile wherever the continent has one, each passing its checks and, at a dozen places, just what the bake makes now (all of
/// them: <c>make-ground-pack.sh --check</c>); nothing a hero comes to lies in the water; and beside a missing tile lies the sea's floor.
/// </summary>
public class GroundPackTests
{
    static string Pak => Path.Combine(TestPaths.Packs, "ground.pak");

    static Continent World => ContinentOracleTests.World;

    static readonly Lazy<IReadOnlyDictionary<TilePlace, WorldTile>> TilesValue = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Pack(Pak)]);
        return data.List(WorldNames.TilesFolder).ToDictionary(p => TilePlace.Of(p[(WorldNames.TilesFolder.Length + 1)..])!.Value, p => data.Load<WorldTile>(p));
    });

    static IReadOnlyDictionary<TilePlace, WorldTile> Tiles => TilesValue.Value;

    static readonly Lazy<IReadOnlyDictionary<TilePlace, TileSamples>> SamplesValue = new(() => Tiles.AsParallel().ToDictionary(t => t.Key, t => t.Value.Samples()));

    [Fact]
    public void ItHasATileWhereverTheContinentHasOne()
    {
        using (var pack = PackFile.Open(Pak))
        {
            Assert.Empty(pack.Verify());
            Assert.All(pack.Entries, e => Assert.True(e.IsRecord && e.Path.StartsWith(WorldNames.TilesFolder + "/", StringComparison.Ordinal), e.Path));
            Assert.Equal(Tiles.Count, pack.Entries.Count);
        }
        Assert.Equal(ContinentTiles.PlacesOf(World), Tiles.Keys.Order());
        Assert.Equal(246, Tiles.Count);
        Assert.InRange(new FileInfo(Pak).Length, 1_000_000, 25_000_000);
        // Only where regions meet are there second grounds, and third ones only where three do.
        Assert.Equal((106, 11), (Tiles.Values.Count(t => t.Second is not null), Tiles.Values.Count(t => t.Third is not null)));
    }

    [Fact]
    public void EveryTilePassesItsChecks()
    {
        using var data = new VirtualFileSystem([.. Application.GamePackFiles(TestPaths.Packs).Select(Mount.Pack)]);
        Assert.All(Tiles, t => Assert.Equal((t.Key.Name, ""), (t.Key.Name, string.Join("; ", RecordChecks.Check(t.Value, data)))));
    }

    /// <summary>The bake's rules, the regions' ground and the world's records are those the pack was made with.</summary>
    [Fact]
    public void ItsTilesAreWhatTheBakeMakesNow()
    {
        TilePlace[] some = [new(1, 0), new(2, 0), new(1, -4), new(0, -5), new(-5, 3), new(-1, 8), new(0, 5)];
        Assert.All(some, place => Assert.True(RecordSerializer.ToBinary(typeof(WorldTile), Tiles[place]).AsSpan().SequenceEqual(RecordSerializer.ToBinary(typeof(WorldTile), BakeWorld.Tile(place).Tile)),
            $"{place.Name}: run Tools/Scripts/make-ground-pack.sh"));
    }

    /// <summary>Where a hero starts, every place and site, and the roads' whole way, their ends at the regions' borders among it, lie on land; of a bridge its two ends.</summary>
    [Fact]
    public void NothingAHeroComesToLiesInTheWater()
    {
        var wet = new List<string>();
        var asked = 0;
        void Ask(ContinentRegion region, string what, WorldPoint at)
        {
            var point = region.ToContinent(at);
            // The nearest sample.
            int column = (int)Math.Floor(point.X / WorldTile.Step + 0.5), row = (int)Math.Floor(point.Y / WorldTile.Step + 0.5);
            var place = new TilePlace((int)Math.Floor(column / 256.0), (int)Math.Floor(row / 256.0));
            asked++;
            if (!SamplesValue.Value.TryGetValue(place, out var samples) || !samples.IsLand(column - place.Column * 256, row - place.Row * 256))
                wet.Add($"{region.Id}: {what} at {at.X:0}, {at.Y:0}");
        }
        foreach (var region in World.Regions)
        {
            Ask(region, "the start", region.Record.Start);
            foreach (var place in region.Record.Places)
                Ask(region, place.Name, place.At);
            foreach (var site in region.Record.Sites)
                Ask(region, site.Name, site.At);
            for (var road = 0; road < region.Record.Roads.Count; road++)
                foreach (var (from, to) in region.Record.Roads[road].Points() is var way ? way.Zip(way.Skip(1)) : [])
                    for (var i = 0; i <= 8; i++)
                        // (A road with a bridge goes over its lake; it begins and ends on land.)
                        if (new WorldPoint(from.X + (to.X - from.X) * i / 8, from.Y + (to.Y - from.Y) * i / 8) is var at && (region.Record.Roads[road].Bridge == 0 || at == region.Record.Roads[road].Points()[0] || at == region.Record.Roads[road].Points()[^1]))
                            Ask(region, $"road {road}", at);
        }
        Assert.True(asked > 5_000, $"{asked} asked");
        Assert.True(wet.Count == 0, $"{wet.Count} in the water:\n{string.Join("\n", wet.GroupBy(w => w[..w.LastIndexOf(" at ", StringComparison.Ordinal)]).Select(g => $"{g.Count()} × {g.First()} to {g.Last()}"))}");
    }

    /// <summary>The samples of a tile along a side without a neighbour, and at a corner without one, are the sea's floor, as deep and as far from a shore as is told: what is drawn past them goes on from them without a step.</summary>
    [Fact]
    public void ATileBesideAMissingOneEndsInTheSeasFloor()
    {
        var sides = 0;
        foreach (var (place, samples) in SamplesValue.Value)
            for (var y = -1; y <= 1; y++)
                for (var x = -1; x <= 1; x++)
                {
                    if (Tiles.ContainsKey(new(place.Column + x, place.Row + y)))
                        continue;
                    sides++;
                    for (var i = 0; i < 256; i++)
                    {
                        int column = x < 0 ? 0 : x > 0 ? 255 : i, row = y < 0 ? 0 : y > 0 ? 255 : i;
                        Assert.Equal((place.Name, column, row, ContinentTiles.SeaHeight, ContinentTiles.SeaShore), (place.Name, column, row, samples.HeightAt(column, row), samples.ShoreAt(column, row)));
                    }
                }
        Assert.True(sides > 100, $"{sides} sides");
    }
}
