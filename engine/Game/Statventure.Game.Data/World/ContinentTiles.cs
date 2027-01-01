using Statventure.Packs;

namespace Statventure.Game.Data.World;

/// <summary>
/// The continent's baked ground as it is drawn (GM4 step B5): every tile with its smaller levels, and each with the samples at its
/// eastern and southern edges, which are its neighbours' first ones. Two tiles side by side have the same samples where they
/// meet, at every level, whoever baked them, so there is no crack between them. Level 0 has a sample every
/// <see cref="WorldTile.Step"/>, each level after it half as many each way, down to 8 a side.
/// <para>
/// Where there is no tile lies the sea's floor: <see cref="SeaHeight"/>, <see cref="SeaShore"/> from the shore. It is said here and
/// nowhere else, and the bake keeps every tile's edge beside a missing one at just that.
/// </para>
/// Land that has no tile (a mod's that wasn't baked) gets a plain one while the world is loaded, by the rules alone.
/// </summary>
public sealed class ContinentTiles
{
    /// <summary>How many levels a tile has, from 256 samples a side to 8.</summary>
    public const int Levels = 6;

    /// <summary>The height where there is no tile, in metres.</summary>
    public const float SeaHeight = 0;

    /// <summary>The distance to the shore where there is no tile, in the continent's units.</summary>
    public const double SeaShore = -WorldTile.FarthestShore;

    /// <summary>A level's own samples, without its neighbours'.</summary>
    sealed record Own(int Size, float[] Heights, sbyte[] Shore, GroundMixes Mixes);

    readonly TilePlace[] _places;
    readonly Dictionary<TilePlace, int> _index;
    readonly WorldTileGround[][] _grounds;
    readonly int[][] _regions;
    readonly Own[][] _levels;

    public ContinentTiles(IEnumerable<KeyValuePair<TilePlace, WorldTile>> tiles)
    {
        var ordered = tiles.OrderBy(t => t.Key).ToArray();
        _places = [.. ordered.Select(t => t.Key)];
        _index = _places.Select((p, i) => (p, i)).ToDictionary(p => p.p, p => p.i);
        _grounds = [.. ordered.Select(t => t.Value.Grounds.ToArray())];
        // The regions of the grounds, numbered in the order of their ids, the same in every tile.
        var regions = _grounds.SelectMany(g => g).Select(g => g.Region).Distinct().Order(StringComparer.Ordinal).ToArray();
        _regions = [.. _grounds.Select(g => g.Select(k => Array.BinarySearch(regions, k.Region, StringComparer.Ordinal)).ToArray())];
        _levels = [.. Enumerable.Range(0, Levels).Select(_ => new Own[ordered.Length])];
        Parallel.For(0, ordered.Length, i => _levels[0][i] = First(ordered[i].Value));
        for (var level = 1; level < Levels; level++)
        {
            // (What a level adds to a tile's grounds is seen by the next one: each level looks only at finished ones.)
            var added = new List<(WorldTileGround Ground, int Region)>[ordered.Length];
            Parallel.For(0, ordered.Length, i => (_levels[level][i], added[i]) = Halved(level - 1, i));
            for (var i = 0; i < added.Length; i++)
                if (added[i].Count > 0)
                    (_grounds[i], _regions[i]) = ([.. _grounds[i], .. added[i].Select(a => a.Ground)], [.. _regions[i], .. added[i].Select(a => a.Region)]);
        }
    }

    /// <summary>The tiles of <paramref name="data"/>, and plain ones for land that has none.</summary>
    public static ContinentTiles Load(VirtualFileSystem data, Continent continent, WorldTiling tiling)
    {
        var paths = data.List(WorldNames.TilesFolder).Select(p => (Path: p, Place: TileNameRule.Instance.NameOf(WorldNames.TilesFolder, p) is { } name ? TilePlace.Of(name) : null)).Where(p => p.Place is not null).ToArray();
        var tiles = new KeyValuePair<TilePlace, WorldTile>[paths.Length];
        Parallel.For(0, paths.Length, i => tiles[i] = new(paths[i].Place!.Value, data.Load<WorldTile>(paths[i].Path)));
        var missing = PlacesOf(continent).Except(tiles.Select(t => t.Key)).ToArray();
        if (missing.Length == 0)
            return new(tiles);
        var bake = new ContinentBake(continent, tiling, _ => null);
        return new(tiles.Concat(missing.AsParallel().Select(p => KeyValuePair.Create(p, bake.Tile(p).Tile))));
    }

    /// <summary>
    /// Where the continent has tiles, from north to south: those with land, and those so near to some that the shore's distance is told in
    /// them. By the land's pictures and the ground kept on them, so a place near a shore may have one that shows only sea.
    /// </summary>
    public static IEnumerable<TilePlace> PlacesOf(Continent continent)
    {
        const double Reach = WorldTile.FarthestShore;
        var (x0, y0, x1, y1) = continent.LandBounds();
        TilePlace first = TilePlace.At(new(x0 - Reach, y0 - Reach)), last = TilePlace.At(new(x1 + Reach, y1 + Reach));
        for (var row = first.Row; row <= last.Row; row++)
            for (var column = first.Column; column <= last.Column; column++)
            {
                var place = new TilePlace(column, row);
                var (from, to) = (place.PointOf(0, 0), place.PointOf(WorldTile.Size, WorldTile.Size));
                if (continent.LandMayLieIn(from.X - Reach, from.Y - Reach, to.X + Reach, to.Y + Reach))
                    yield return place;
            }
    }

    /// <summary>A tile's own samples as they were baked, by its number in <see cref="Places"/> (the smaller levels only add grounds after the tile's own).</summary>
    internal (IReadOnlyList<WorldTileGround> Grounds, float[] Heights, sbyte[] Shore, GroundMixes Mixes) SamplesOf(int tile) => (_grounds[tile], _levels[0][tile].Heights, _levels[0][tile].Shore, _levels[0][tile].Mixes);

    /// <summary>Where there are tiles, from north to south.</summary>
    public IReadOnlyList<TilePlace> Places => _places;

    /// <summary>The distance between a level's samples, in the continent's units.</summary>
    public static double StepOf(int level) => WorldTile.Step * (1 << level);

    /// <summary>A tile at a level, with the samples of its far edges; a <see cref="KeyNotFoundException"/> where there is no tile.</summary>
    public TileLevel At(TilePlace place, int level)
    {
        var index = _index[place];
        var own = _levels[level][index];
        var (size, side) = (own.Size, own.Size + 1);
        var heights = new float[side * side];
        var shore = new double[side * side];
        var mixes = new GroundMix[side * side];
        var grounds = new List<WorldTileGround>(_grounds[index]);
        int Number(WorldTileGround ground)
        {
            var number = grounds.IndexOf(ground);
            if (number < 0 && grounds.Count <= byte.MaxValue)
            {
                number = grounds.Count;
                grounds.Add(ground);
            }
            return number;
        }
        for (var row = 0; row < side; row++)
            for (var column = 0; column < side; column++)
            {
                var at = row * side + column;
                // Its own ground where a neighbour is missing, or has one more than a tile can number.
                var beside = Math.Min(row, size - 1) * size + Math.Min(column, size - 1);
                mixes[at] = own.Mixes[beside];
                (heights[at], shore[at]) = (SeaHeight, SeaShore);
                if (_index.GetValueOrDefault(new(place.Column + column / size, place.Row + row / size), -1) is not (>= 0 and var tile))
                    continue;
                var (from, sample) = (_levels[level][tile], row % size * size + column % size);
                (heights[at], shore[at]) = (from.Heights[sample], WorldTile.ShoreOf(from.Shore[sample]));
                if (tile == index)
                    continue;
                var mix = from.Mixes[sample];
                if (Number(_grounds[tile][mix.First]) is >= 0 and var first && Number(_grounds[tile][mix.Second]) is >= 0 and var second && Number(_grounds[tile][mix.Third]) is >= 0 and var third)
                    mixes[at] = mix with { First = first, Second = second, Third = third };
            }
        return new(side, StepOf(level), heights, shore, GroundMixes.Of(mixes), grounds);
    }

    /// <summary>
    /// How the ground of a tile rises at each sample of a level, its far edges' among them: metres for a unit eastward and southward, by the samples on both
    /// sides, a neighbour's where they lie over the edge, so the light goes over the edges as over any ground.
    /// </summary>
    public (float East, float South)[] SlopesAt(TilePlace place, int level)
    {
        var size = _levels[level][_index[place]].Size;
        var slopes = new (float, float)[(size + 1) * (size + 1)];
        var twice = (float)(2 * StepOf(level));
        for (var row = 0; row <= size; row++)
            for (var column = 0; column <= size; column++)
            {
                float Height(int columns, int rows) => HeightOf(level, place.Column * size + column + columns, place.Row * size + row + rows);
                slopes[row * (size + 1) + column] = ((Height(1, 0) - Height(-1, 0)) / twice, (Height(0, 1) - Height(0, -1)) / twice);
            }
        return slopes;
    }

    /// <summary>The height of a level's sample, counted over the whole continent from its point (0, 0).</summary>
    public float HeightOf(int level, int column, int row) => Find(level, column, row) is (>= 0 and var tile, var sample) ? _levels[level][tile].Heights[sample] : SeaHeight;

    /// <summary>The tile and the number in it of a level's sample; a tile below 0: there is none.</summary>
    (int Tile, int Sample) Find(int level, int column, int row)
    {
        var bits = System.Numerics.BitOperations.Log2(WorldTile.Size) - level;
        var size = 1 << bits;
        return (_index.GetValueOrDefault(new(column >> bits, row >> bits), -1), (row & size - 1) * size + (column & size - 1));
    }

    static Own First(WorldTile tile)
    {
        var samples = tile.Samples();
        const int Size = WorldTile.Size;
        var (heights, shore) = (new float[Size * Size], new sbyte[Size * Size]);
        for (var row = 0; row < Size; row++)
            for (var column = 0; column < Size; column++)
                (heights[row * Size + column], shore[row * Size + column]) = (samples.HeightAt(column, row), samples.ShoreCodeAt(column, row));
        return new(Size, heights, shore, samples.Mixes);
    }

    /// <summary>
    /// The next smaller level of a tile: a height and a distance to the shore out of the nine round it, the middle one counted four times, the
    /// sides twice (over the edges the neighbours'). The regions' shares come out of the same nine the same way, of those on its side of the shore, so a border stays where it is and as wide,
    /// and goes over as evenly, from level to level. A region's ground is its most frequent one among the four the sample takes the place of, on its side of the shore; where
    /// they have none of it, among the nine.
    /// </summary>
    (Own Level, List<(WorldTileGround, int)> Added) Halved(int level, int tile)
    {
        var (place, from) = (_places[tile], _levels[level][tile]);
        var size = from.Size / 2;
        var (heights, shore, mixes) = (new float[size * size], new sbyte[size * size], new GroundMix[size * size]);
        var added = new List<(WorldTileGround Ground, int Region)>();
        Span<Child> nine = stackalloc Child[9];
        Span<int> regions = stackalloc int[9 * GroundMix.Most];
        Span<double> parts = stackalloc double[9 * GroundMix.Most];
        for (var row = 0; row < size; row++)
            for (var column = 0; column < size; column++)
            {
                double height = 0, distance = 0;
                var count = 0;
                for (var y = -1; y <= 1; y++)
                    for (var x = -1; x <= 1; x++)
                    {
                        var weight = (x == 0 ? 2 : 1) * (y == 0 ? 2 : 1) / 16.0;
                        int atColumn = column * 2 + x, atRow = row * 2 + y;
                        var (at, sample) = atColumn >= 0 && atRow >= 0 && atColumn < from.Size && atRow < from.Size ? (tile, atRow * from.Size + atColumn) : Find(level, place.Column * from.Size + atColumn, place.Row * from.Size + atRow);
                        height += weight * (at < 0 ? SeaHeight : _levels[level][at].Heights[sample]);
                        distance += weight * (at < 0 ? SeaShore : WorldTile.ShoreOf(_levels[level][at].Shore[sample]));
                        if (at >= 0)
                            nine[count++] = new(at, sample, weight, x >= 0 && y >= 0);
                    }
                var i = row * size + column;
                (heights[i], shore[i]) = ((float)height, WorldTile.ShoreCode(distance));

                // Those on its side of the shore; all where there are none.
                var children = nine[..count];
                var same = 0;
                foreach (var child in children)
                    if (_levels[level][child.Tile].Shore[child.Sample] > 0 == shore[i] > 0)
                        nine[same++] = child;
                if (same > 0)
                    children = nine[..same];
                var known = 0;
                foreach (var child in children)
                {
                    var has = _levels[level][child.Tile].Mixes[child.Sample];
                    Add(regions, parts, ref known, _regions[child.Tile][has.First], child.Weight * has.Share);
                    if (has.SecondShare > 0)
                        Add(regions, parts, ref known, _regions[child.Tile][has.Second], child.Weight * has.SecondShare);
                    if (has.ThirdShare > 0)
                        Add(regions, parts, ref known, _regions[child.Tile][has.Third], child.Weight * has.ThirdShare);
                }
                var mix = GroundMix.Of(parts[..known]);
                var first = GroundIn(level, tile, children, regions[mix.First], added);
                var second = mix.Second == mix.First ? first : GroundIn(level, tile, children, regions[mix.Second], added);
                var third = mix.Third == mix.Second ? second : GroundIn(level, tile, children, regions[mix.Third], added);
                // (A list that is full takes no more: then one that is in it is seen alone, or at last any of its own.)
                mixes[i] = Math.Min(first, Math.Min(second, third)) < 0 ? GroundMix.Alone(Math.Max(0, Math.Max(first, Math.Max(second, third)))) : mix with { First = first, Second = second, Third = third };
            }
        return (new(size, heights, shore, GroundMixes.Of(mixes)), added);
    }

    /// <summary>One of the nine samples a smaller level's sample comes out of; whether it is of the four it takes the place of.</summary>
    readonly record struct Child(int Tile, int Sample, double Weight, bool Under);

    /// <summary>Adds to a region's part, in the order of the regions' numbers.</summary>
    static void Add(Span<int> regions, Span<double> parts, ref int known, int region, double part)
    {
        var at = 0;
        while (at < known && regions[at] < region)
            at++;
        if (at == known || regions[at] != region)
        {
            regions[at..known].CopyTo(regions[(at + 1)..]);
            parts[at..known].CopyTo(parts[(at + 1)..]);
            (regions[at], parts[at]) = (region, 0);
            known++;
        }
        parts[at] += part;
    }

    /// <summary>The most frequent ground of a region among samples, by its number in the tile's list; below 0: the list is full.</summary>
    int GroundIn(int level, int tile, ReadOnlySpan<Child> children, int region, List<(WorldTileGround Ground, int Region)> added)
    {
        Span<(int Tile, int Cell, int Times)> found = stackalloc (int, int, int)[9];
        foreach (var under in (ReadOnlySpan<bool>)[true, false])
        {
            var count = 0;
            foreach (var child in children)
            {
                if (under && !child.Under)
                    continue;
                var (mix, of) = (_levels[level][child.Tile].Mixes[child.Sample], _regions[child.Tile]);
                var cell = of[mix.First] == region ? mix.First : of[mix.Second] == region ? mix.Second : of[mix.Third] == region ? mix.Third : -1;
                if (cell < 0)
                    continue;
                var at = 0;
                while (at < count && _grounds[found[at].Tile][found[at].Cell] != _grounds[child.Tile][cell])
                    at++;
                if (at == count)
                    found[count++] = (child.Tile, cell, 0);
                found[at].Times++;
            }
            var best = -1;
            for (var i = 0; i < count; i++)
                if (best < 0 || found[i].Times > found[best].Times)
                    best = i;
            if (best < 0)
                continue;
            if (found[best].Tile == tile)
                return found[best].Cell;
            var ground = _grounds[found[best].Tile][found[best].Cell];
            var number = Array.IndexOf(_grounds[tile], ground);
            if (number >= 0)
                return number;
            number = added.FindIndex(a => a.Ground == ground);
            if (number < 0 && _grounds[tile].Length + added.Count <= byte.MaxValue)
            {
                number = added.Count;
                added.Add((ground, region));
            }
            return number < 0 ? -1 : _grounds[tile].Length + number;
        }
        return -1;
    }
}

/// <summary>A tile's samples at a level, <see cref="Side"/> each way, the last column and row its neighbours' first (<see cref="ContinentTiles.At"/>).</summary>
public sealed class TileLevel
{
    readonly GroundMixes _mixes;

    internal TileLevel(int side, double step, float[] heights, double[] shore, GroundMixes mixes, IReadOnlyList<WorldTileGround> grounds) =>
        (Side, Step, Heights, Shore, _mixes, Grounds) = (side, step, heights, shore, mixes, grounds);

    /// <summary>How many samples it has each way.</summary>
    public int Side { get; }

    /// <summary>The distance between two, in the continent's units.</summary>
    public double Step { get; }

    /// <summary>The heights in metres, row by row.</summary>
    public IReadOnlyList<float> Heights { get; }

    /// <summary>The distances to the nearest water's edge in the continent's units, above 0 on land.</summary>
    public IReadOnlyList<double> Shore { get; }

    /// <summary>Each sample's ground, by its number in <see cref="Grounds"/>.</summary>
    public IReadOnlyList<byte> Cells => _mixes.Cells;

    /// <summary>Each sample's second ground, another region's beside a painted border, else its ground again; null: none here is mixed.</summary>
    public IReadOnlyList<byte>? Second => _mixes.Second;

    /// <summary>How much of each sample's first ground is seen, in 255ths; what it and the third's leave is the second's. Null with <see cref="Second"/>.</summary>
    public IReadOnlyList<byte>? Shares => _mixes.Shares;

    /// <summary>Each sample's third ground where three regions meet, else its second again; null: no three meet here.</summary>
    public IReadOnlyList<byte>? Third => _mixes.Third;

    /// <summary>How much of each sample's third ground is seen, in 255ths; null with <see cref="Third"/>.</summary>
    public IReadOnlyList<byte>? ThirdShares => _mixes.ThirdShares;

    /// <summary>A sample's grounds and how much of each is seen.</summary>
    internal GroundMix MixAt(int column, int row) => _mixes[row * Side + column];

    /// <summary>The grounds: the tile's own, then those its neighbours' samples add.</summary>
    public IReadOnlyList<WorldTileGround> Grounds { get; }
}
