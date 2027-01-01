using Statventure.Game.Data.World;
using Statventure.Packs;

namespace Statventure.Game.Tests;

/// <summary>
/// The baked tiles as they are drawn (GM4 step B5; Docs/Game/World.md, "How it works", "B5"): each level's far edges are the neighbours' first samples, where none
/// is the sea's floor; the smaller levels and the slopes are those of the joined ground, as if there were no tiles; land without a tile gets a plain one.
/// </summary>
public class ContinentTilesTests
{
    const int Size = WorldTile.Size;

    static WorldTileGround Kind(int number, string region = "alder-vale") => new() { Region = region, Cover = "grass", Tone = $"t{number}" };

    /// <summary>A place's height, its distance to the shore, and its grounds with how much of each is seen, in the order of their regions' ids.</summary>
    sealed record Spot(double Height, double Shore, params (WorldTileGround Of, int Part)[] Grounds)
    {
        public Spot(double height, double shore, WorldTileGround ground) : this(height, shore, (ground, 255)) { }

        public string Seen => string.Join(" + ", Grounds.Select(g => $"{g.Part} {g.Of.Region} {g.Of.Tone}"));
    }

    static readonly string[] Regions = ["alder-vale", "gloamfen-marsh", "mirrormere-basin", "sunward-coast"];

    /// <summary>What is seen of the regions, by their shares, worked out plainly: the three greatest, less what the fourth has, in whole 255ths that end where their sums do.</summary>
    static (string Region, int Part)[] Mixed(IEnumerable<(string Region, double Share)> shares)
    {
        var greatest = shares.OrderByDescending(r => r.Share).ToArray();
        var less = greatest.Length > 3 ? greatest[3].Share : 0;
        var three = greatest.Take(3).Select(r => (r.Region, Share: r.Share - less)).ToArray();
        // (One too small for a 255th is none.)
        while (three[^1].Share / three.Sum(r => r.Share) < 0.5 / 255)
            three = three[..^1];
        three = [.. three.OrderBy(r => r.Region, StringComparer.Ordinal)];
        int Until(int count) => (int)Math.Floor(three.Take(count).Sum(r => r.Share) / three.Sum(r => r.Share) * 255 + 0.5);
        return [.. three.Select((r, i) => (r.Region, Part: Until(i + 1) - Until(i))).Where(r => r.Part > 0)];
    }

    /// <summary>Rough ground made up from the place alone, 0 to 900 m, its grounds in patches of 7, with a shore that winds through it, and four regions that go over into each other.</summary>
    static Spot Rough(int column, int row)
    {
        var kind = (int)(ContinentPainting.Noise(column / 7.0, row / 7.0, 6) * 3);
        // Borders that wander: the first region's to the second, theirs to the third, and all three's to the fourth.
        double Over(double size, int seed) => Math.Clamp(ContinentPainting.Noise(column / size, row / size, seed) * 5 - 2, 0, 1);
        double first = Over(60, 8), third = Over(80, 9), fourth = Over(90, 10);
        double[] shares = [first * (1 - third) * (1 - fourth), (1 - first) * (1 - third) * (1 - fourth), third * (1 - fourth), fourth];
        return new(ContinentPainting.Noise(column / 9.0, row / 9.0, 3) * 700 + ContinentPainting.Noise(column / 2.0, row / 2.0, 4) * 200, (ContinentPainting.Noise(column / 40.0, row / 40.0, 5) - 0.4) * 300,
            [.. Mixed(Regions.Zip(shares)).Select(r => (Kind(kind + Array.IndexOf(Regions, r.Region), r.Region), r.Part))]);
    }

    static WorldTile Tile(TilePlace place, Func<int, int, Spot> of)
    {
        var (heights, shore, mixes) = (new ushort[Size * Size], new sbyte[Size * Size], new GroundMix[Size * Size]);
        // Each tile numbers its grounds its own way: in the order it meets them from a sample of its own on.
        var grounds = new List<WorldTileGround>();
        int Number(WorldTileGround ground)
        {
            if (!grounds.Contains(ground))
                grounds.Add(ground);
            return grounds.IndexOf(ground);
        }
        for (var k = 0; k < heights.Length; k++)
        {
            var i = (k + 9_973 * (place.Column * 3 + place.Row + 9)) % heights.Length;
            var spot = of(place.Column * Size + i % Size, place.Row * Size + i / Size);
            (heights[i], shore[i]) = ((ushort)Math.Round(spot.Height * 7), WorldTile.ShoreCode(spot.Shore));
            int[] numbers = [.. spot.Grounds.Select(g => Number(g.Of))];
            mixes[i] = new(numbers[0], numbers[Math.Min(1, numbers.Length - 1)], numbers[^1], (byte)spot.Grounds[0].Part, (byte)(numbers.Length > 2 ? spot.Grounds[2].Part : 0));
        }
        var cells = GroundMixes.Of(mixes);
        return WorldTile.Of(grounds, 0, heights, cells.Cells, shore, cells.Second, cells.Shares, cells.Third, cells.ThirdShares);
    }

    static readonly TilePlace[] Four = [new(-1, -1), new(0, -1), new(-1, 0), new(0, 0)];

    static readonly Lazy<ContinentTiles> RoughValue = new(() => new(Four.Select(p => KeyValuePair.Create(p, Tile(p, Rough)))));

    static ContinentTiles RoughTiles => RoughValue.Value;

    static IEnumerable<int> Levels => Enumerable.Range(0, ContinentTiles.Levels);

    /// <summary>What a drawn sample shows: its grounds and how much of each, as <see cref="Spot.Seen"/> says it.</summary>
    static string Seen(TileLevel tile, int column, int row)
    {
        var i = row * tile.Side + column;
        int share = tile.Shares?[i] ?? 255, third = tile.ThirdShares?[i] ?? 0;
        WorldTileGround first = tile.Grounds[tile.Cells[i]], second = tile.Grounds[(tile.Second ?? tile.Cells)[i]], last = tile.Grounds[(tile.Third ?? tile.Second ?? tile.Cells)[i]];
        Assert.True((share < 255 || second == first) && (third > 0 || last == second), $"{column}, {row}: a ground that isn't seen");
        return new Spot(0, 0, [.. new[] { (first, share), (second, 255 - share - third), (last, third) }.Where(g => g.Item2 > 0)]).Seen;
    }

    /// <summary>At every level the last samples of a tile are the next one's first: height, distance to the shore, the grounds and their shares, at the sides and at the corner.</summary>
    [Fact]
    public void TheEdgesAreTheNeighboursAtEveryLevel()
    {
        Assert.Equal(Four, RoughTiles.Places);
        foreach (var level in Levels)
        {
            var (west, east, south, corner) = (RoughTiles.At(new(-1, -1), level), RoughTiles.At(new(0, -1), level), RoughTiles.At(new(-1, 0), level), RoughTiles.At(new(0, 0), level));
            var side = (Size >> level) + 1;
            Assert.Equal((side, 2.8 * (1 << level)), (west.Side, west.Step));
            static (float, double, string) At(TileLevel tile, int column, int row) => (tile.Heights[row * tile.Side + column], tile.Shore[row * tile.Side + column], Seen(tile, column, row));
            for (var i = 0; i < side; i++)
            {
                // (Where two edges end beside a missing tile, each has the sea's floor and its own last ground.)
                if (i == side - 1)
                    continue;
                Assert.Equal((level, i, At(east, 0, i)), (level, i, At(west, side - 1, i)));
                Assert.Equal((level, i, At(south, i, 0)), (level, i, At(west, i, side - 1)));
                Assert.Equal((level, i, At(corner, 0, i)), (level, i, At(south, side - 1, i)));
            }
            Assert.Equal(At(corner, 0, 0), At(west, side - 1, side - 1));
        }
        Assert.Equal((9, 5), (RoughTiles.At(new(0, 0), 5).Side, Levels.Last()));
    }

    /// <summary>
    /// The smaller levels are those of the ground as a whole, over the tiles' edges as within them: each height and distance out of the nine round it on the level before; the regions'
    /// shares out of those of the nine on its side of the shore; each region's ground the most frequent it has there, first among the four the sample stands for.
    /// </summary>
    [Fact]
    public void TheSmallerLevelsAreTheJoinedGrounds()
    {
        static bool Inside(int level, int column, int row) => Math.Min(column, row) >= -(Size >> level) && Math.Max(column, row) < Size >> level;
        var known = new Dictionary<(int, int, int), Spot>();
        Spot Slow(int level, int column, int row)
        {
            if (!Inside(level, column, row))
                return new(0, -198, Kind(0));
            if (known.TryGetValue((level, column, row), out var value))
                return value;
            if (level == 0)
                value = Rough(column, row) is var here ? here with { Height = Math.Round(here.Height * 7) / 7, Shore = WorldTile.ShoreOf(WorldTile.ShoreCode(here.Shore)) } : here;
            else
            {
                var nine = (from y in Enumerable.Range(-1, 3) from x in Enumerable.Range(-1, 3) select (Of: Slow(level - 1, column * 2 + x, row * 2 + y), By: (2 - Math.Abs(x)) * (2 - Math.Abs(y)) / 16.0, Four: x >= 0 && y >= 0, There: Inside(level - 1, column * 2 + x, row * 2 + y))).ToArray();
                var shore = WorldTile.ShoreOf(WorldTile.ShoreCode(nine.Sum(n => n.Of.Shore * n.By)));
                var beside = nine.Where(n => n.There && n.Of.Shore > 0 == shore > 0).ToArray();
                if (beside.Length == 0)
                    beside = [.. nine.Where(n => n.There)];
                var seen = beside.SelectMany(n => n.Of.Grounds.Select(g => (g.Of, By: n.By * g.Part, n.Four))).ToArray();
                WorldTileGround Most(string region) => seen.Where(g => g.Of.Region == region).GroupBy(g => g.Four).OrderByDescending(g => g.Key).First().GroupBy(g => g.Of).OrderByDescending(g => g.Count()).First().Key;
                value = new(nine.Sum(n => n.Of.Height * n.By), shore, [.. Mixed(seen.GroupBy(g => g.Of.Region).Select(g => (g.Key, g.Sum(o => o.By)))).Select(r => (Most(r.Region), r.Part))]);
            }
            return known[(level, column, row)] = value;
        }
        var (mixed, three) = (0, 0);
        foreach (var level in Levels)
            foreach (var place in Four)
            {
                var tile = RoughTiles.At(place, level);
                var size = Size >> level;
                for (var i = 0; i < size; i += Math.Max(1, size / 32))
                    foreach (var (column, row) in new[] { (i, 0), (0, i), (size - 1, i), (i, size - 1), (i, i), (i, size / 2), (size / 3, i) })
                    {
                        var slow = Slow(level, place.Column * size + column, place.Row * size + row);
                        var (height, shore) = (slow.Height, slow.Shore);
                        Assert.True(Math.Abs(height - tile.Heights[row * tile.Side + column]) < 0.01, $"level {level}, {place.Name} {column}, {row}: {tile.Heights[row * tile.Side + column]} m, not {height}");
                        Assert.Equal((level, place, column, row, shore), (level, place, column, row, tile.Shore[row * tile.Side + column]));
                        Assert.Equal((level, place, column, row, slow.Seen), (level, place, column, row, Seen(tile, column, row)));
                        (mixed, three) = (mixed + (slow.Grounds.Length == 2 ? 1 : 0), three + (slow.Grounds.Length == 3 ? 1 : 0));
                    }
            }
        Assert.True(mixed > 700 && three > 500, $"{mixed} of two regions, {three} of three");
    }

    /// <summary>
    /// A border stays where it is from level to level, and so does the place where three meet: how much of each region is seen at a place changes by little from
    /// one level to the next as long as a level's step is small beside the border, and all together not at all; so nothing jumps where the map goes from one to the other. (The limits are what was
    /// measured, a little rounded up. The last two levels' steps, 45 and 90 units, are as wide as the border's steep middle, and a corner is finer still than a border: there a place can change much,
    /// so the map goes over from one level's shares to the next's as it does with the heights.)
    /// </summary>
    [Theory]
    [InlineData("the whole width of a border", -420, 1778, "verdant-reach stormwake-hills", new[] { 0.04, 0.08, 0.16, 0.24, 0.28 })]
    [InlineData("a corner of three", 526, 4054, "mirrormere-basin starpit-plain stormwake-hills", new[] { 0.04, 0.08, 0.16, 0.24, 0.4 })]
    public void ABorderStaysWhereItIsFromLevelToLevel(string what, double x, double y, string regions, double[] most)
    {
        // Round the place, all land: 1,320 by 660 units, as the map shows them close up.
        var points = (from down in Enumerable.Range(0, 120) from over in Enumerable.Range(0, 240) select new WorldPoint(x - 660 + over * 5.5, y - 330 + down * 5.5)).ToArray();
        var (first, last) = (TilePlace.At(new(x - 660 - 100, y - 330 - 100)), TilePlace.At(new(x + 660 + 100, y + 330 + 100)));
        var places = (from row in Enumerable.Range(first.Row, last.Row - first.Row + 1) from column in Enumerable.Range(first.Column, last.Column - first.Column + 1) select new TilePlace(column, row)).ToArray();
        var tiles = new ContinentTiles(places.AsParallel().Select(p => KeyValuePair.Create(p, BakeWorld.Tile(p).Tile)).ToArray());
        var drawn = new Dictionary<(TilePlace, int), TileLevel>();
        // A region's share, evenly between the four samples round a place.
        double Share(string region, int level, WorldPoint point)
        {
            var step = ContinentTiles.StepOf(level);
            var size = Size >> level;
            int left = (int)Math.Floor(point.X / step), top = (int)Math.Floor(point.Y / step);
            double fx = point.X / step - left, fy = point.Y / step - top, sum = 0;
            for (var down = 0; down <= 1; down++)
                for (var over = 0; over <= 1; over++)
                {
                    int column = left + over, row = top + down;
                    var place = new TilePlace((int)Math.Floor(column / (double)size), (int)Math.Floor(row / (double)size));
                    if (!drawn.TryGetValue((place, level), out var tile))
                        drawn.Add((place, level), tile = tiles.At(place, level));
                    var mix = tile.MixAt(column - place.Column * size, row - place.Row * size);
                    foreach (var (ground, part) in new[] { (mix.First, (int)mix.Share), (mix.Second, mix.SecondShare), (mix.Third, mix.ThirdShare) })
                        if (tile.Grounds[ground].Region == region)
                            sum += part / 255.0 * (over == 0 ? 1 - fx : fx) * (down == 0 ? 1 - fy : fy);
                }
            return sum;
        }
        var each = regions.Split(' ');
        var before = each.Select(r => points.Select(p => Share(r, 0, p)).ToArray()).ToArray();
        var whole = before.Select(b => b.Average()).ToArray();
        Assert.All(whole, w => Assert.InRange(w, 0.05, 0.7));
        Assert.True(before[0].Count(s => s is > 0.02 and < 0.98) > 2000, what);
        if (each.Length == 3)
            Assert.True(Enumerable.Range(0, points.Length).Count(i => before.All(b => b[i] > 0.02)) > 800, what);
        var told = new List<string>();
        for (var level = 1; level < ContinentTiles.Levels; level++)
            for (var region = 0; region < each.Length; region++)
            {
                var now = points.Select(p => Share(each[region], level, p)).ToArray();
                var off = now.Zip(before[region]).Max(s => Math.Abs(s.First - s.Second));
                if (off >= most[level - 1] || Math.Abs(now.Average() - whole[region]) >= (each.Length == 3 ? 0.003 : 0.002))
                    told.Add($"level {level}: {each[region]} off by {off}, {now.Average()} of it, {whole[region]} before");
                before[region] = now;
            }
        Assert.True(told.Count == 0, what + "\n" + string.Join("\n", told));
    }

    /// <summary>A smaller level's ground is the most frequent of the four it takes the place of, but land's is never water's nor water's land's.</summary>
    [Fact]
    public void TheGroundOfASmallerLevelIsTheMostFrequentOnItsSideOfTheShore()
    {
        // Four samples each: the kinds 1, 2, 2, 3; land only the first and the last; and three of water with one of land.
        var tiles = new ContinentTiles([KeyValuePair.Create(new TilePlace(0, 0), Tile(new(0, 0), (column, row) => ((column / 2 % 3), row / 2 % 2) switch
        {
            (0, 0) => new(10, 50, Kind(new[] { 1, 2, 2, 3 }[column % 2 + row % 2 * 2])),
            (1, 0) => new(10, 50, Kind(new[] { 4, 5, 6, 5 }[column % 2 + row % 2 * 2])),
            (2, 0) => new(10, 50, Kind(new[] { 7, 1, 1, 7 }[column % 2 + row % 2 * 2])),
            _ => new(10, column % 2 == 0 && row % 2 == 0 ? 190 : -10, Kind(column % 2 == 0 && row % 2 == 0 ? 6 : 2)),
        }))]);
        var level = tiles.At(new(0, 0), 1);
        Assert.Equal([Kind(2), Kind(5), Kind(7)], Enumerable.Range(0, 3).Select(c => level.Grounds[level.Cells[2 * level.Side + 3 + c]]));
        Assert.Equal((true, Kind(6)), (level.Shore[3 * level.Side + 3] > 0, level.Grounds[level.Cells[3 * level.Side + 3]]));
        // No region meets another, so there is no second ground to draw.
        Assert.Equal((null, null, null, null), (level.Second, level.Shares, level.Third, level.ThirdShares));
    }

    /// <summary>Beside a missing neighbour the far edge is the sea's floor, at every level, with the tile's own last ground; the slopes there go down to it.</summary>
    [Fact]
    public void BesideAMissingTileLiesTheSeasFloor()
    {
        Assert.Equal((0f, -198.0), (ContinentTiles.SeaHeight, ContinentTiles.SeaShore));
        foreach (var level in Levels)
        {
            var tile = RoughTiles.At(new(0, -1), level);
            var south = RoughTiles.At(new(0, 0), level);
            for (var i = 0; i < tile.Side; i++)
            {
                var (east, below) = (i * tile.Side + tile.Side - 1, (tile.Side - 1) * tile.Side + i);
                Assert.Equal((ContinentTiles.SeaHeight, ContinentTiles.SeaShore), (tile.Heights[east], tile.Shore[east]));
                Assert.Equal((ContinentTiles.SeaHeight, ContinentTiles.SeaShore), (south.Heights[below], south.Shore[below]));
                if (i < tile.Side - 1)
                    Assert.Equal((tile.Grounds[tile.Cells[east - 1]], south.Grounds[south.Cells[below - tile.Side]]), (tile.Grounds[tile.Cells[east]], south.Grounds[south.Cells[below]]));
            }
            var slopes = RoughTiles.SlopesAt(new(0, -1), level);
            Assert.Equal(-tile.Heights[3 * tile.Side + tile.Side - 2] / (float)(2 * tile.Step), slopes[3 * tile.Side + tile.Side - 1].East);
        }
        Assert.Throws<KeyNotFoundException>(() => RoughTiles.At(new(1, 0), 0));
    }

    /// <summary>
    /// The slopes at and beside the tiles' edges are those of the joined grid, at every level: made-up rough ground, and a real bake with a lake
    /// over two regions and six tiles. The two tiles at an edge have the same ones.
    /// </summary>
    [Fact]
    public void TheSlopesGoOverTheEdges()
    {
        using var folder = new ScratchFolder();
        var world = BakeWorld.Small(folder, p => Math.Min(900 - Math.Max(Math.Abs(p.X - 1120) - 200, Math.Abs(p.Y - 560)), (Math.Sqrt(Math.Pow((p.X - 1100) / 420, 2) + Math.Pow((p.Y - 716.8) / 110, 2)) - 1) * 110));
        WorldTerrain west = BakeWorld.Ground((x, y) => 90 + x / 20 + 30 * ContinentPainting.Noise(x / 30, y / 30, 1)), east = BakeWorld.Ground((x, y) => 330 - y / 40 + 30 * ContinentPainting.Noise(x / 30, y / 30, 2));
        var bake = BakeWorld.Bake(world, name => name == "west" ? west : east);
        var lake = new ContinentTiles(bake.All().Select(b => KeyValuePair.Create(b.Place, b.Baked.Tile)));
        foreach (var (tiles, places) in new[] { (RoughTiles, Four), (lake, [new(0, 0), new(1, 0), new(2, 0), new(0, 1), new(1, 1), new(2, 1)]) })
            foreach (var level in Levels)
            {
                // The joined grid: every tile's own samples side by side.
                var size = Size >> level;
                int left = places.Min(p => p.Column), top = places.Min(p => p.Row), columns = (places.Max(p => p.Column) - left + 1) * size, rows = (places.Max(p => p.Row) - top + 1) * size;
                var joined = new float[columns * rows];
                foreach (var place in places)
                    if (tiles.At(place, level) is var tile)
                        for (var row = 0; row < size; row++)
                            for (var column = 0; column < size; column++)
                                joined[((place.Row - top) * size + row) * columns + (place.Column - left) * size + column] = tile.Heights[row * tile.Side + column];
                var (asked, across) = (0, 0);
                foreach (var place in places)
                {
                    var slopes = tiles.SlopesAt(place, level);
                    for (var row = 0; row <= size; row++)
                        for (var column = 0; column <= size; column++)
                        {
                            int x = (place.Column - left) * size + column, y = (place.Row - top) * size + row;
                            if (x < 1 || y < 1 || x >= columns - 1 || y >= rows - 1)
                                continue;
                            var twice = (float)(2 * WorldTile.Step * (1 << level));
                            Assert.Equal((place, level, column, row, (joined[y * columns + x + 1] - joined[y * columns + x - 1]) / twice, (joined[(y + 1) * columns + x] - joined[(y - 1) * columns + x]) / twice),
                                (place, level, column, row, slopes[row * (size + 1) + column].East, slopes[row * (size + 1) + column].South));
                            asked++;
                            across += column % size == 0 || row % size == 0 ? 1 : 0;
                        }
                }
                Assert.True(asked >= (columns - 2) * (rows - 2) && across > 2 * size);
            }
        // The lake lies level across the edges: no slope on it anywhere.
        var middle = lake.SlopesAt(new(1, 0), 0);
        Assert.All(Enumerable.Range(0, 100), i => Assert.Equal((0f, 0f), middle[Size * (Size + 1) + 60 + i]));
    }

    /// <summary>A tile whose list is full takes one more ground from its neighbours; past that the sample shows the tile's own ground beside it.</summary>
    [Fact]
    public void AFullListTakesNoMoreGrounds()
    {
        static WorldTile Full(int first, int count, string region = "alder-vale") => WorldTile.Of([.. Enumerable.Range(first, count).Select(i => Kind(i, region))], 0, new ushort[Size * Size], [.. Enumerable.Range(0, Size * Size).Select(i => (byte)(i / Size % count))], new sbyte[Size * Size]);
        var tiles = new ContinentTiles([KeyValuePair.Create(new TilePlace(0, 0), Full(0, 255)), KeyValuePair.Create(new TilePlace(1, 0), Full(500, 100))]);
        var level = tiles.At(new(0, 0), 0);
        Assert.Equal(256, level.Grounds.Count);
        Assert.Equal([Kind(500), Kind(1), Kind(2)], Enumerable.Range(0, 3).Select(r => level.Grounds[level.Cells[r * level.Side + Size]]));
        Assert.Equal(Kind(500), level.Grounds[level.Cells[100 * level.Side + Size]]);
    }

    /// <summary>
    /// A smaller level can bring a neighbour's ground into a tile whose own samples have none of it: its list takes it up; a list that is full takes no more, and the tile's own ground is seen
    /// alone.
    /// </summary>
    [Fact]
    public void ASmallerLevelBringsANeighboursGroundOverTheEdge()
    {
        static WorldTile Striped(string region, int grounds) => WorldTile.Of([.. Enumerable.Range(0, grounds).Select(i => Kind(i, region))], 0, new ushort[Size * Size], [.. Enumerable.Range(0, Size * Size).Select(i => (byte)(i / Size / 2 % grounds))], [.. Enumerable.Repeat((sbyte)90, Size * Size)]);
        foreach (var (own, more) in new[] { (100, true), (255, false) })
        {
            var level = new ContinentTiles([KeyValuePair.Create(new TilePlace(0, 0), Striped("gloamfen-marsh", 9)), KeyValuePair.Create(new TilePlace(1, 0), Striped("alder-vale", own))]).At(new(1, 0), 1);
            // The first column's nine have three of the neighbour's, a quarter of it all.
            Assert.Equal("191 alder-vale t0 + 64 gloamfen-marsh t0", Seen(level, 0, 0));
            Assert.Equal(more ? "191 alder-vale t1 + 64 gloamfen-marsh t1" : "255 alder-vale t1", Seen(level, 0, 1));
            Assert.Equal("255 alder-vale t0", Seen(level, 1, 0));
        }
    }

    /// <summary>
    /// A mod with a region on land of its own that wasn't baked: the game's tiles are read as they are, and the new land gets plain ones by the rules, flat but for its shores, all its
    /// region's own; they end at the game's as the sea does.
    /// </summary>
    [Fact]
    public void LandWithoutATileGetsAPlainOne()
    {
        using var folder = new ScratchFolder();
        var small = BakeWorld.Small(folder, p => 700 - Math.Max(Math.Abs(p.X - 1120) - 200, Math.Abs(p.Y - 560)));
        void Write(string path, object record) => BakeWorld.Write(folder, path, record);
        var ground = BakeWorld.Ground((_, _) => 200);
        var game = BakeWorld.Bake(small, _ => ground);
        foreach (var (place, baked) in game.All())
            Write(WorldNames.TilePath(place), baked.Tile);
        const int Side = 60;
        Write("world/land/isle", new WorldLand { X0 = 4000, Y0 = 0, Step = 16, Unit = 2, Columns = Side, Rows = Side, Cells = [.. Enumerable.Range(0, Side * Side).Select(i => (byte)Math.Clamp(127 + (300 - Math.Sqrt(Math.Pow(i % Side - 30, 2) + Math.Pow(i / Side - 30, 2)) * 16) / 2, 0, 254))] });
        using (var before = new VirtualFileSystem([Mount.Folder(folder.Root)]))
        {
            var world = WorldTables.Load(before);
            Assert.Equal(game.Places, ContinentTiles.Load(before, new(world), world.Tiling!).Places);
        }
        Write(WorldNames.RegionPath("isle"), small.Regions["east"] with { Name = "Isle", Order = 30, Origin = new(4200, 200), Width = 300, Height = 300, Start = new(150, 150), Land = "isle", Terrain = null });
        using var data = new VirtualFileSystem([Mount.Folder(folder.Root)]);
        var tables = WorldTables.Load(data);
        var tiles = ContinentTiles.Load(data, new(tables), tables.Tiling!);
        Assert.Equal(ContinentTiles.PlacesOf(new(tables)), tiles.Places);
        Assert.True(tiles.Places.Count >= game.Places.Count + 4 && game.Places.All(tiles.Places.Contains));
        // Its middle, at 4,480, 480.
        var middle = tiles.At(TilePlace.At(new(4480, 480)), 0);
        var at = (int)((480 - 0) / WorldTile.Step) * middle.Side + (int)((4480 - 6 * WorldTile.Side) / WorldTile.Step);
        Assert.Equal((60f, new WorldTileGround { Region = "isle" }), (middle.Heights[at], middle.Grounds[middle.Cells[at]]));
        Assert.True(middle.Shore[at] > 150);
        Assert.Equal(200f, tiles.At(new(0, 0), 0).Heights[200 * (Size + 1) + 200]);
    }
}
