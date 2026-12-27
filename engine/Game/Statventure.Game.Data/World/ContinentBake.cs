using System.Collections.Concurrent;
using System.Globalization;

namespace Statventure.Game.Data.World;

/// <summary>
/// The bake of the continent's ground (GM4 step B5; Docs/Game/World.md, "The land and the bake"): out of the rules' land and borders
/// and the regions' sources (<see cref="WorldTerrain"/>) the tiles the map draws (<see cref="WorldTile"/>). Everything is asked by
/// the place on the continent, so a tile comes out the same whichever others are baked, in whatever order and on however many
/// threads, and what one tile has at its edge is what the next goes on from:
/// <list type="bullet">
/// <item>Land is the rules' (<see cref="Continent.LandAt"/>), less the lakes and pools of the regions' own pictures; these leave the settlements, sites, starting points and the roads without a bridge dry ground.</item>
/// <item>Water joined to the sea lies at 0. Every other water is one lake, however many tiles and regions it goes over, and lies at the
/// lowest ground of its shore. The ground comes down to each water near it, to all together where there are several.</item>
/// <item>A river lies in a bed that never rises on its way down.</item>
/// <item>The regions' heights blend over a wide band; at the painted borders (<see cref="ContinentPainting"/>) a place has both regions' grounds, or all three's, and how much of each is seen (<see cref="GroundMix"/>).</item>
/// <item>Where a region's picture has no ground for a place on land, it takes the picture's nearest, and the place is told (<see cref="Bare"/>).</item>
/// </list>
/// A region without sources lies flat at <see cref="WorldTiling.BareHeight"/>: so the game makes the land of a mod that isn't baked.
/// </summary>
public sealed class ContinentBake
{
    const int Size = WorldTile.Size;
    const double Step = WorldTile.Step;

    // The samples round a tile whose waters are looked at: as far as a distance to the shore is told, and the one that ends its last cell.
    const int Margin = 72;

    // The old map's water by its grey: half is the shore, and all of it 24 units of the continent into the water.
    const double WaterReach = 48;

    // The dry ground in a region's own water wanders like any shore, by the place alone: how much farther than it must it goes out along a road and round a place, how
    // large its bays are, and over how much its pieces and the water's own shore grow into each other, so that no corner is left where they meet.
    const double MoreAlong = 8, MoreRound = 20, Bays = 44, SmallBays = 17, Rounded = 20;
    const int BaySeed = 79;

    // The scraps the dry ground leaves of a water go: what is smaller than this (28 by 28 units) and as near to it.
    const double Scrap = 800, ScrapNear = 8;

    // The numbers of the waters: land has none, the sea is one, each lake has its own from there on, from north to south.
    const int Sea = 1;

    /// <summary>Places on land where a region's picture has no ground: how many samples in a tile, and the box round them in the region's units.</summary>
    public readonly record struct Bare(string Region, TilePlace Tile, int Samples, double Left, double Top, double Right, double Bottom);

    /// <summary>A baked tile, and where its regions' pictures had no ground for it.</summary>
    public readonly record struct Baked(WorldTile Tile, IReadOnlyList<Bare> Bare);

    readonly Continent _continent;
    readonly ContinentPainting _painting;
    readonly WorldTiling _tiling;
    readonly WorldBorders _borders;
    readonly ParallelOptions _threads;
    readonly Source?[] _sources;
    readonly List<WorldTileGround> _grounds = [];
    readonly int[] _alone;
    readonly int[] _byId;
    readonly Dry[] _dry;
    readonly TilePlace[] _places;
    readonly Dictionary<TilePlace, int> _index;
    readonly Water[] _water;
    readonly double[] _levels;
    readonly Lazy<Eased>[] _eased;
    readonly Lazy<Bed[]> _beds;

    /// <param name="continent">The rules.</param>
    /// <param name="tiling">The bake's numbers.</param>
    /// <param name="terrain">A region's ground by its source's name (<see cref="WorldRegion.Terrain"/>); null: there is none.</param>
    /// <param name="threads">The most threads it works on; the tiles are the same on any number.</param>
    /// <param name="besides">Places to bake where the continent needs none: they come out as sea.</param>
    public ContinentBake(Continent continent, WorldTiling tiling, Func<string, WorldTerrain?> terrain, int threads = -1, IEnumerable<TilePlace>? besides = null)
    {
        (_continent, _tiling, _painting, _threads) = (continent, tiling, new(continent), new() { MaxDegreeOfParallelism = threads });
        _borders = continent.Record.Borders!;
        var regions = continent.Regions;
        _sources = new Source?[regions.Count];
        Parallel.For(0, regions.Count, _threads, i => _sources[i] = regions[i].Record.Terrain is { } name && terrain(name) is { } ground ? new(ground) : null);
        _alone = new int[regions.Count];
        _byId = [.. Enumerable.Range(0, regions.Count).OrderBy(i => regions[i].Id, StringComparer.Ordinal)];
        var numbers = new Dictionary<WorldTileGround, int>();
        int Number(WorldTileGround ground)
        {
            if (!numbers.TryGetValue(ground, out var number))
            {
                numbers.Add(ground, number = _grounds.Count);
                _grounds.Add(ground);
            }
            return number;
        }
        for (var i = 0; i < regions.Count; i++)
        {
            _alone[i] = Number(new() { Region = regions[i].Id });
            if (_sources[i] is { } source)
                source.Numbers = [.. source.Terrain.Kinds.Select(k => Number(new() { Region = regions[i].Id, Cover = k.Cover, Tone = k.Tone }))];
        }
        _dry = [.. DryGround()];
        _places = [.. ContinentTiles.PlacesOf(continent).Union(besides ?? []).Order()];
        _index = _places.Select((p, i) => (p, i)).ToDictionary(p => p.p, p => p.i);
        _water = new Water[_places.Length];
        Parallel.For(0, _places.Length, _threads, i => _water[i] = ShoresOf(_places[i]));
        var waters = NumberWaters();
        DropScraps(waters);
        _levels = new double[waters + 1];
        FindLevels();
        _eased = [.. _places.Select(p => new Lazy<Eased>(() => Ease(p)))];
        _beds = new(FindBeds);
    }

    /// <summary>Where the continent has tiles, from north to south.</summary>
    public IReadOnlyList<TilePlace> Places => _places;

    /// <summary>Every tile, with its place, in the places' order.</summary>
    public IReadOnlyList<(TilePlace Place, Baked Baked)> All()
    {
        var baked = new (TilePlace, Baked)[_places.Length];
        Parallel.For(0, baked.Length, _threads, i => baked[i] = (_places[i], Tile(_places[i])));
        return baked;
    }

    /// <summary>The tile at a place of <see cref="Places"/>.</summary>
    public Baked Tile(TilePlace place)
    {
        var index = _index[place];
        var eased = _eased[index].Value;
        var (heights, water) = ((double[])eased.Heights.Clone(), _water[index]);
        LayBeds(place, water, heights);
        var steps = new int[heights.Length];
        var shore = new sbyte[heights.Length];
        for (var i = 0; i < steps.Length; i++)
        {
            steps[i] = (int)Math.Floor(heights[i] * WorldTile.PerMetre + 0.5);
            shore[i] = WorldTile.ShoreCode(eased.Shore[i]);
        }
        var lowest = (int)Math.Floor(steps.Min() / (double)WorldTile.PerMetre);
        if (steps.Max() - lowest * WorldTile.PerMetre > ushort.MaxValue)
            throw new InvalidDataException($"the ground of the tile {place.Name} goes from {lowest} m to {steps.Max() / WorldTile.PerMetre} m: a tile holds {ushort.MaxValue / WorldTile.PerMetre} m");
        var bare = new SortedDictionary<int, Bare>();
        var mixes = Grounds(place, eased.Shore, bare);
        var own = new Dictionary<int, byte>();
        var grounds = new List<WorldTileGround>();
        byte Cell(int number)
        {
            if (!own.TryGetValue(number, out var cell))
            {
                if (grounds.Count == WorldTile.MostGrounds)
                    throw new InvalidDataException($"the tile {place.Name} has more than {WorldTile.MostGrounds} grounds");
                own.Add(number, cell = (byte)grounds.Count);
                grounds.Add(_grounds[number]);
            }
            return cell;
        }
        // (The tile's numbers are in the order its samples meet the grounds.)
        for (var i = 0; i < mixes.Length; i++)
        {
            var (first, second) = (Cell(mixes[i].First), Cell(mixes[i].Second));
            mixes[i] = mixes[i] with { First = first, Second = second, Third = Cell(mixes[i].Third) };
        }
        var cells = GroundMixes.Of(mixes);
        return new(WorldTile.Of(grounds, lowest, [.. steps.Select(s => (ushort)(s - lowest * WorldTile.PerMetre))], cells.Cells, shore, cells.Second, cells.Shares, cells.Third, cells.ThirdShares), [.. bare.Values]);
    }

    // ---------------- The regions' pictures ----------------

    /// <summary>A region's ground with, for every cell, the nearest one that has any (itself where it does).</summary>
    sealed class Source(WorldTerrain terrain)
    {
        public WorldTerrain Terrain => terrain;

        /// <summary>The number of each of its kinds among the bake's grounds.</summary>
        public int[] Numbers { get; set; } = [];

        public int[] Nearest { get; } = Fill(terrain, i => terrain.Grounds[i] > 0);

        /// <summary>For every cell, the nearest with ground that isn't under the region's own water: what lies where the water leaves dry ground.</summary>
        public int[] NearestDry => _dry.Value;

        readonly Lazy<int[]> _dry = new(() => Fill(terrain, i => terrain.Grounds[i] > 0 && terrain.Water[i] < WorldTerrain.Wet));

        static int[] Fill(WorldTerrain terrain, Func<int, bool> has)
        {
            var (columns, count) = (terrain.Columns, terrain.Columns * terrain.Rows);
            var nearest = new int[count];
            Array.Fill(nearest, -1);
            var todo = new Queue<int>();
            for (var i = 0; i < count; i++)
                if (has(i))
                {
                    nearest[i] = i;
                    todo.Enqueue(i);
                }
            if (todo.Count == 0)
                throw new InvalidDataException("a region's picture has no ground at all");
            while (todo.TryDequeue(out var cell))
            {
                var column = cell % columns;
                if (column > 0) To(cell - 1);
                if (column < columns - 1) To(cell + 1);
                if (cell >= columns) To(cell - columns);
                if (cell < count - columns) To(cell + columns);
                void To(int other)
                {
                    if (nearest[other] >= 0)
                        return;
                    nearest[other] = nearest[cell];
                    todo.Enqueue(other);
                }
            }
            return nearest;
        }

        /// <summary>The height at a place of the region's map, evenly between the cells round it; past the picture its edge's.</summary>
        public double HeightAt(WorldPoint local) => Between(local, i => terrain.Heights[Nearest[i]]);

        /// <summary>How much water of the region's own is there, 0 to 1, the shore at a half; none past the picture.</summary>
        public double WaterAt(WorldPoint local)
        {
            if (terrain.Water.Length == 0)
                return 0;
            var (x, y) = InCells(local);
            return x < 0 || y < 0 || x > terrain.Columns - 1 || y > terrain.Rows - 1 ? 0 : Between(local, i => terrain.Water[i]) / byte.MaxValue;
        }

        /// <summary>The cell a place lies in, the nearest of the picture; whether the picture has ground of its own there.</summary>
        public int CellAt(WorldPoint local, out bool has)
        {
            var (x, y) = InCells(local);
            double column = Math.Floor(x + 0.5), row = Math.Floor(y + 0.5);
            has = column >= 0 && row >= 0 && column < terrain.Columns && row < terrain.Rows;
            var cell = (int)Math.Clamp(row, 0, terrain.Rows - 1) * terrain.Columns + (int)Math.Clamp(column, 0, terrain.Columns - 1);
            has &= terrain.Grounds[cell] > 0;
            return cell;
        }

        (double X, double Y) InCells(WorldPoint local)
        {
            var place = terrain.InPictures(local);
            return ((place.X - terrain.X0) / terrain.Step, (place.Y - terrain.Y0) / terrain.Step);
        }

        double Between(WorldPoint local, Func<int, double> of)
        {
            var (x, y) = InCells(local);
            int column = (int)Math.Clamp(Math.Floor(x), 0, terrain.Columns - 2), row = (int)Math.Clamp(Math.Floor(y), 0, terrain.Rows - 2);
            double fx = Math.Clamp(x - column, 0, 1), fy = Math.Clamp(y - row, 0, 1);
            var i = row * terrain.Columns + column;
            return (of(i) * (1 - fx) + of(i + 1) * fx) * (1 - fy) + (of(i + terrain.Columns) * (1 - fx) + of(i + terrain.Columns + 1) * fx) * fy;
        }
    }

    // ---------------- The waters ----------------

    /// <summary>A tile's land and water: each sample's value, above 0 on land, and the number of its water (0: land).</summary>
    sealed class Water(int samples)
    {
        public float[] Values { get; } = new float[samples];
        public int[] Numbers { get; } = new int[samples];

        /// <summary>Whether the dry ground in the region's own water reaches a sample, or a scrap went there: then the water's bed isn't seen.</summary>
        public bool[] Dried { get; } = new bool[samples];

        /// <summary>Whether a sample is near the dry ground: a scrap of water there goes.</summary>
        public bool[] NearDry { get; } = new bool[samples];
    }

    /// <summary>What a region's own water leaves dry: everything within <paramref name="Radius"/> of a line, here and there up to <paramref name="More"/> farther; the lines of one road have one number.</summary>
    readonly record struct Dry(int Number, WorldPoint A, WorldPoint B, double Radius, double More);

    // Along the roads, and round what a hero comes to. (A road with a bridge goes over the water: only its two ends stand on dry ground.)
    IEnumerable<Dry> DryGround()
    {
        var number = 0;
        foreach (var region in _continent.Regions)
        {
            var record = region.Record;
            for (var i = 0; i < region.Roads.Count; i++, number++)
                if (i < record.Roads.Count && record.Roads[i].Bridge > 0)
                    foreach (var end in new[] { region.Roads[i][0], region.Roads[i][^1] })
                        yield return new(number, region.ToContinent(end), region.ToContinent(end), _tiling.DryRoad, MoreAlong);
                else
                    for (var k = 1; k < region.Roads[i].Count; k++)
                        yield return new(number, region.ToContinent(region.Roads[i][k - 1]), region.ToContinent(region.Roads[i][k]), _tiling.DryRoad, MoreAlong);
            foreach (var at in record.Places.Select(p => p.At).Concat(record.Sites.Select(s => s.At)).Append(record.Start))
                yield return new(number++, region.ToContinent(at), region.ToContinent(at), _tiling.DryRound, MoreRound);
        }
    }

    /// <summary>The dry ground that can matter in a tile.</summary>
    Dry[] DryIn(TilePlace place)
    {
        var (from, to) = (place.PointOf(0, 0), place.PointOf(Size, Size));
        return [.. _dry.Where(d => d.Radius + d.More + WaterReach + Rounded is var reach && Math.Max(d.A.X, d.B.X) + reach >= from.X && Math.Min(d.A.X, d.B.X) - reach <= to.X && Math.Max(d.A.Y, d.B.Y) + reach >= from.Y && Math.Min(d.A.Y, d.B.Y) - reach <= to.Y)];
    }

    /// <summary>How far inside the dry ground a point is; below 0, how far from it.</summary>
    static double Inside(Dry[] near, WorldPoint point)
    {
        var bay = ContinentPainting.Noise(point.X / Bays, point.Y / Bays, BaySeed) * 0.6 + ContinentPainting.Noise(point.X / SmallBays, point.Y / SmallBays, BaySeed + 1) * 0.4;
        var more = Math.Clamp((bay - 0.5) * 1.8 + 0.5, 0, 1);
        var inside = double.NegativeInfinity;
        for (var i = 0; i < near.Length;)
        {
            // One road's lines, or one place.
            var (first, own) = (near[i], double.NegativeInfinity);
            for (; i < near.Length && near[i].Number == first.Number; i++)
                own = Math.Max(own, -ToPiece(point, near[i].A, near[i].B).Distance);
            inside = Grown(inside, own + first.Radius + first.More * more);
        }
        return inside;
    }

    /// <summary>The larger of two, and a little more where they are about as large.</summary>
    static double Grown(double one, double other) => Math.Max(one, other) + (Math.Max(0, Rounded - Math.Abs(one - other)) is var near ? near * near / (4 * Rounded) : 0);

    Water ShoresOf(TilePlace place)
    {
        var water = new Water(Size * Size);
        var part = PartOf(place);
        var near = DryIn(place);
        Span<double> weights = stackalloc double[_sources.Length];
        for (var row = 0; row < Size; row++)
            for (var column = 0; column < Size; column++)
            {
                var point = place.PointOf(column, row);
                var value = _continent.LandAt(point);
                if (value > 0 && HasWater(point))
                {
                    part.Weights(point, _borders.Blend, true, weights);
                    var owner = ContinentPainting.Most(weights);
                    if (_sources[owner]?.WaterAt(_continent.Regions[owner].ToLocal(point)) is { } own and > 0)
                    {
                        var (shore, inside) = ((0.5 - own) * WaterReach, near.Length > 0 ? Inside(near, point) : double.NegativeInfinity);
                        value = Math.Min(value, Grown(shore, inside));
                        (water.Dried[row * Size + column], water.NearDry[row * Size + column]) = (Grown(shore, inside) > shore, inside > -ScrapNear);
                    }
                }
                water.Values[row * Size + column] = (float)value;
            }
        return water;
    }

    /// <summary>The scraps of water beside the dry ground become dry too, over all the tiles they go over, and with the bed round them.</summary>
    void DropScraps(int waters)
    {
        var (samples, near) = (new int[waters + 1], new bool[waters + 1]);
        foreach (var water in _water)
            for (var i = 0; i < water.Numbers.Length; i++)
                if (water.Numbers[i] is var number and > Sea)
                {
                    samples[number]++;
                    near[number] |= water.NearDry[i];
                }
        bool IsScrap(int number) => number > Sea && near[number] && samples[number] * Step * Step < Scrap;
        // (First what is beside one, by all the tiles as they are.)
        Parallel.For(0, _places.Length, _threads, i =>
        {
            const int Beside = 2, Side = Size + 2 * Beside;
            var around = Around(_places[i], Beside, w => w.Numbers, Sea);
            for (var at = 0; at < around.Length; at++)
                if (IsScrap(around[at]))
                    for (var row = Math.Max(0, at / Side - 2 * Beside); row <= Math.Min(Size - 1, at / Side); row++)
                        for (var column = Math.Max(0, at % Side - 2 * Beside); column <= Math.Min(Size - 1, at % Side); column++)
                            _water[i].Dried[row * Size + column] = true;
        });
        Parallel.ForEach(_water, _threads, water =>
        {
            for (var i = 0; i < water.Numbers.Length; i++)
                if (IsScrap(water.Numbers[i]))
                    (water.Numbers[i], water.Values[i]) = (0, Math.Max(1, -water.Values[i]));
        });
    }

    /// <summary>Whether any region's picture has water at a point: asking whose ground it is costs far more.</summary>
    bool HasWater(WorldPoint point)
    {
        for (var i = 0; i < _sources.Length; i++)
            if (_sources[i] is { } source && source.WaterAt(_continent.Regions[i].ToLocal(point)) > 0)
                return true;
        return false;
    }

    /// <summary>Gives every water its number, over all tiles: what touches, by a side or a corner, is one; what reaches a place without a tile is the sea.</summary>
    int NumberWaters()
    {
        // Each tile's own first, one after another; then those that touch over the tiles' edges are joined.
        var counts = new int[_places.Length];
        Parallel.For(0, _places.Length, _threads, i => counts[i] = Flood(_water[i]));
        var first = new int[_places.Length];
        var all = Sea + 1;
        for (var i = 0; i < first.Length; i++)
            (first[i], all) = (all, all + counts[i]);
        var joined = Enumerable.Range(0, all).ToArray();
        int Root(int number)
        {
            while (joined[number] != number)
                number = joined[number] = joined[joined[number]];
            return number;
        }
        void Join(int one, int other)
        {
            (one, other) = (Root(one), Root(other));
            joined[Math.Max(one, other)] = Math.Min(one, other);
        }
        int NumberAt(int tile, int column, int row) => _water[tile].Numbers[row * Size + column] is var own and > 0 ? first[tile] + own - 1 : 0;
        for (var i = 0; i < _places.Length; i++)
        {
            var place = _places[i];
            void Side(int columns, int rows, Func<int, (int Column, int Row)> of, Func<int, (int Column, int Row)> across)
            {
                var other = _index.GetValueOrDefault(new(place.Column + columns, place.Row + rows), -1);
                for (var k = 0; k < Size; k++)
                {
                    var (column, row) = of(k);
                    if (NumberAt(i, column, row) is not (var own and > 0))
                        continue;
                    if (other < 0)
                        Join(Sea, own);
                    else
                        for (var beside = Math.Max(0, k - 1); beside <= Math.Min(Size - 1, k + 1); beside++)
                        {
                            (column, row) = across(beside);
                            if (NumberAt(other, column, row) is var there and > 0)
                                Join(own, there);
                        }
                }
            }
            Side(1, 0, k => (Size - 1, k), k => (0, k));
            Side(0, 1, k => (k, Size - 1), k => (k, 0));
            Side(-1, 0, k => (0, k), k => (Size - 1, k));
            Side(0, -1, k => (k, 0), k => (k, Size - 1));
            foreach (var columns in (ReadOnlySpan<int>)[-1, 1])
                if (_index.TryGetValue(new(place.Column + columns, place.Row + 1), out var corner) &&
                    NumberAt(i, columns < 0 ? 0 : Size - 1, Size - 1) is var own and > 0 && NumberAt(corner, columns < 0 ? Size - 1 : 0, 0) is var there and > 0)
                    Join(own, there);
        }
        var last = Sea;
        var numbers = new int[all];
        for (var i = Sea; i < all; i++)
            numbers[i] = Root(i) == i ? i == Sea ? Sea : ++last : numbers[Root(i)];
        Parallel.For(0, _places.Length, _threads, i =>
        {
            var own = _water[i].Numbers;
            for (var k = 0; k < own.Length; k++)
                if (own[k] > 0)
                    own[k] = numbers[first[i] + own[k] - 1];
        });
        return last;
    }

    /// <summary>Numbers a tile's waters by themselves, from 1; how many there are.</summary>
    static int Flood(Water water)
    {
        var (values, numbers) = (water.Values, water.Numbers);
        var count = 0;
        var todo = new Stack<int>();
        for (var start = 0; start < values.Length; start++)
        {
            if (values[start] > 0 || numbers[start] > 0)
                continue;
            numbers[start] = ++count;
            todo.Push(start);
            while (todo.TryPop(out var at))
            {
                int column = at % Size, row = at / Size;
                for (var y = Math.Max(0, row - 1); y <= Math.Min(Size - 1, row + 1); y++)
                    for (var x = Math.Max(0, column - 1); x <= Math.Min(Size - 1, column + 1); x++)
                        if (y * Size + x is var next && values[next] <= 0 && numbers[next] == 0)
                        {
                            numbers[next] = count;
                            todo.Push(next);
                        }
            }
        }
        return count;
    }

    /// <summary>How high each water lies: the sea at 0, a lake at the lowest ground beside it, over all the tiles it goes over.</summary>
    void FindLevels()
    {
        Array.Fill(_levels, double.PositiveInfinity);
        _levels[Sea] = 0;
        var guard = new Lock();
        Parallel.For(0, _places.Length, _threads, i =>
        {
            const int Side = Size + 2;
            var around = Around(_places[i], 1, w => w.Numbers, Sea);
            if (!around.Any(n => n > Sea))
                return;
            var part = PartOf(_places[i]);
            var found = new Dictionary<int, double>();
            for (var row = 0; row < Size; row++)
                for (var column = 0; column < Size; column++)
                {
                    var at = (row + 1) * Side + column + 1;
                    if (around[at] != 0)
                        continue;
                    double? height = null;
                    foreach (var beside in (ReadOnlySpan<int>)[at - Side - 1, at - Side, at - Side + 1, at - 1, at + 1, at + Side - 1, at + Side, at + Side + 1])
                        if (around[beside] is var lake and > Sea)
                        {
                            height ??= Blended(part, _places[i].PointOf(column, row));
                            found[lake] = Math.Min(found.GetValueOrDefault(lake, double.PositiveInfinity), height.Value);
                        }
                }
            lock (guard)
                foreach (var (lake, height) in found)
                    _levels[lake] = Math.Min(_levels[lake], height);
        });
    }

    /// <summary>A tile's samples with <paramref name="margin"/> more on every side, out of its neighbours; <paramref name="missing"/> where there is no tile.</summary>
    T[] Around<T>(TilePlace place, int margin, Func<Water, T[]> of, T missing)
    {
        var side = Size + 2 * margin;
        var around = new T[side * side];
        for (var rows = -1; rows <= 1; rows++)
            for (var columns = -1; columns <= 1; columns++)
            {
                var from = _index.TryGetValue(new(place.Column + columns, place.Row + rows), out var tile) ? of(_water[tile]) : null;
                int left = Math.Max(0, margin + columns * Size), right = Math.Min(side, margin + (columns + 1) * Size);
                for (var row = Math.Max(0, margin + rows * Size); row < Math.Min(side, margin + (rows + 1) * Size); row++)
                    if (from is null)
                        around.AsSpan(row * side + left, right - left).Fill(missing);
                    else
                        from.AsSpan((row - margin - rows * Size) * Size + left - margin - columns * Size, right - left).CopyTo(around.AsSpan(row * side + left));
            }
        return around;
    }

    // ---------------- The heights ----------------

    /// <summary>A tile's heights down to its waters, before the rivers' beds, in metres; and each sample's distance to the nearest shore, above 0 on land.</summary>
    sealed record Eased(double[] Heights, double[] Shore);

    ContinentPainting.Part PartOf(TilePlace place)
    {
        var (first, last) = (place.PointOf(0, 0), place.PointOf(Size, Size));
        return _painting.Over(first.X, first.Y, last.X, last.Y);
    }

    /// <summary>The regions' heights at a point as they blend into each other, waters aside.</summary>
    double Blended(ContinentPainting.Part part, WorldPoint point)
    {
        Span<double> weights = stackalloc double[_sources.Length];
        part.Weights(point, _tiling.HeightBlend, false, weights);
        double height = 0, all = 0;
        for (var i = 0; i < weights.Length; i++)
            if (weights[i] > 0)
            {
                height += (_sources[i]?.HeightAt(_continent.Regions[i].ToLocal(point)) ?? _tiling.BareHeight) * weights[i];
                all += weights[i];
            }
        return height / all;
    }

    static double Smooth(double t)
    {
        var v = Math.Clamp(t, 0, 1);
        return v * v * (3 - 2 * v);
    }

    /// <summary>How far ground is let off a water's pull, 0 at its edge to 1: the farther the higher the ground lies over it.</summary>
    double LetOff(double distance, double least, double rise) => Smooth(distance / Math.Min(WorldTile.FarthestShore, least + Math.Abs(rise) / _tiling.Fall));

    Eased Ease(TilePlace place)
    {
        const int Side = Size + 2 * Margin;
        var own = _water[_index[place]];
        var heights = new double[Size * Size];
        var shore = new double[heights.Length];
        var part = PartOf(place);
        for (var i = 0; i < heights.Length; i++)
            heights[i] = own.Numbers[i] > 0 ? _levels[own.Numbers[i]] : Blended(part, place.PointOf(i % Size, i / Size));
        var waters = Around(place, Margin, w => w.Numbers, Sea);
        var lines = new ShoreLines(Side, Around(place, Margin, w => w.Values, (float)-WorldTile.FarthestShore), waters);
        // Each water near a place pulls the ground to its own height, all together, the nearer the more: no line where the nearest changes.
        Array.Fill(shore, WorldTile.FarthestShore);
        double[] pull = new double[heights.Length], toward = new double[heights.Length], left = new double[heights.Length];
        Array.Fill(left, 1);
        foreach (var water in lines.Waters)
        {
            var distances = lines.Distances(water, Margin, Size, WorldTile.FarthestShore / Step);
            for (var i = 0; i < heights.Length; i++)
            {
                var distance = distances[i] * Step;
                shore[i] = Math.Min(shore[i], distance);
                if (own.Numbers[i] > 0 || LetOff(distance, _tiling.Shore, heights[i] - _levels[water]) is not (var off and < 1))
                    continue;
                var by = (1 - off) / Math.Max(off, 1e-9);
                pull[i] += by;
                toward[i] += by * _levels[water];
                left[i] *= off;
            }
        }
        for (var i = 0; i < heights.Length; i++)
            if (own.Numbers[i] > 0)
                shore[i] = -shore[i];
            else
            {
                // (Land the edge goes right through is land still.)
                shore[i] = Math.Max(shore[i], double.Epsilon);
                if (pull[i] > 0)
                    heights[i] = toward[i] / pull[i] + (heights[i] - toward[i] / pull[i]) * left[i];
            }
        return new(heights, shore);
    }

    // ---------------- The rivers' beds ----------------

    /// <summary>A river's bed between two waters, or its ends: its points on the continent, how high the bed lies at each, and half its width.</summary>
    sealed record Bed(WorldPoint[] Points, double[] Heights, double HalfWidth);

    Bed[] FindBeds()
    {
        var beds = new List<Bed>();
        foreach (var region in _continent.Regions)
            foreach (var river in region.Record.Rivers)
            {
                // Its points close enough together that none passes over a sample.
                var points = new List<WorldPoint>();
                WorldPoint? last = null;
                foreach (var at in river.Points().Select(region.ToContinent))
                {
                    if (last is { } from)
                    {
                        var parts = Math.Max(1, (int)Math.Ceiling(from.DistanceTo(at) / Step));
                        for (var k = 1; k < parts; k++)
                            points.Add(new(from.X + (at.X - from.X) * k / parts, from.Y + (at.Y - from.Y) * k / parts));
                    }
                    points.Add(at);
                    last = at;
                }
                var half = (region.Record.Ground?.RiverWidth ?? 0) * _continent.Record.Scale / 2;
                // A water it meets ends it; what goes on past the water leaves it or runs into it from the other side.
                for (var start = 0; start < points.Count;)
                {
                    if (WaterAt(points[start]) > 0)
                    {
                        start++;
                        continue;
                    }
                    var end = start;
                    while (end + 1 < points.Count && WaterAt(points[end + 1]) == 0)
                        end++;
                    if (end > start)
                        beds.Add(BedOf([.. points[start..(end + 1)]], start > 0 ? _levels[WaterAt(points[start - 1])] : null, end + 1 < points.Count ? _levels[WaterAt(points[end + 1])] : null, half));
                    start = end + 1;
                }
            }
        return [.. beds];
    }

    /// <summary>The bed along dry ground, from its higher end down and never up, <see cref="WorldTiling.RiverDepth"/> below the ground, less near a water at an end.</summary>
    Bed BedOf(WorldPoint[] points, double? startWater, double? endWater, double half)
    {
        var heights = points.Select(EasedAt).ToArray();
        var length = new double[points.Length];
        for (var i = 1; i < length.Length; i++)
            length[i] = length[i - 1] + points[i - 1].DistanceTo(points[i]);
        heights[0] = startWater ?? heights[0];
        heights[^1] = endWater ?? heights[^1];
        if (heights[0] < heights[^1])
        {
            Array.Reverse(points);
            Array.Reverse(heights);
            length = [.. length.Reverse().Select(l => length[^1] - l)];
            (startWater, endWater) = (endWater, startWater);
        }
        for (var i = 1; i < heights.Length; i++)
            heights[i] = Math.Min(heights[i], heights[i - 1]);
        for (var i = 0; i < heights.Length; i++)
        {
            var toWater = Math.Min(startWater is null ? double.PositiveInfinity : length[i], endWater is null ? double.PositiveInfinity : length[^1] - length[i]);
            heights[i] = Math.Max(endWater ?? double.NegativeInfinity, heights[i] - _tiling.RiverDepth * Smooth(toWater / _tiling.Bank));
        }
        return new(points, heights, half);
    }

    /// <summary>The nearest sample's tile and number at a point; a tile below 0: there is none.</summary>
    (int Tile, int Sample) SampleAt(WorldPoint point)
    {
        int column = (int)Math.Floor(point.X / Step + 0.5), row = (int)Math.Floor(point.Y / Step + 0.5);
        int left = (int)Math.Floor(column / (double)Size), top = (int)Math.Floor(row / (double)Size);
        return (_index.GetValueOrDefault(new(left, top), -1), (row - top * Size) * Size + column - left * Size);
    }

    int WaterAt(WorldPoint point) => SampleAt(point) is ( >= 0 and var tile, var sample) ? _water[tile].Numbers[sample] : Sea;

    double EasedAt(WorldPoint point) => SampleAt(point) is ( >= 0 and var tile, var sample) ? _eased[tile].Value.Heights[sample] : 0;

    void LayBeds(TilePlace place, Water water, double[] heights)
    {
        const int Block = 8;
        var (first, last) = (place.PointOf(0, 0), place.PointOf(Size - 1, Size - 1));
        foreach (var bed in _beds.Value)
        {
            // No ground of the tile is pulled from farther off than the one that lies farthest above or below the bed.
            var rise = Math.Max(heights.Max() - bed.Heights.Min(), bed.Heights.Max() - heights.Min());
            var reach = bed.HalfWidth + Math.Min(WorldTile.FarthestShore, _tiling.Bank + Math.Max(0, rise) / _tiling.Fall);
            bool Near(int k) => Math.Max(bed.Points[k - 1].X, bed.Points[k].X) >= first.X - reach && Math.Min(bed.Points[k - 1].X, bed.Points[k].X) <= last.X + reach &&
                Math.Max(bed.Points[k - 1].Y, bed.Points[k].Y) >= first.Y - reach && Math.Min(bed.Points[k - 1].Y, bed.Points[k].Y) <= last.Y + reach;
            var pieces = Enumerable.Range(1, bed.Points.Length - 1).Where(Near).ToArray();
            if (pieces.Length == 0)
                continue;
            for (var top = 0; top < Size; top += Block)
                for (var left = 0; left < Size; left += Block)
                {
                    var middle = place.PointOf(left + Block / 2, top + Block / 2);
                    if (pieces.Min(k => ToPiece(middle, bed.Points[k - 1], bed.Points[k]).Distance) > reach + Block * Step)
                        continue;
                    for (var row = top; row < top + Block; row++)
                        for (var column = left; column < left + Block; column++)
                        {
                            if (water.Numbers[row * Size + column] > 0)
                                continue;
                            // The bed's height beside a place: of all its parts, the nearer ones' by far the most, so it goes over evenly within a bend.
                            var point = place.PointOf(column, row);
                            double nearest = double.PositiveInfinity, all = 0, height = 0;
                            foreach (var k in pieces)
                            {
                                var (distance, along) = ToPiece(point, bed.Points[k - 1], bed.Points[k]);
                                nearest = Math.Min(nearest, distance);
                                var by = 1 / ((distance * distance + 1) * (distance * distance + 1));
                                all += by;
                                height += by * (bed.Heights[k - 1] + (bed.Heights[k] - bed.Heights[k - 1]) * along);
                            }
                            height /= all;
                            ref var here = ref heights[row * Size + column];
                            here = height + (here - height) * LetOff(Math.Max(0, nearest - bed.HalfWidth), _tiling.Bank, here - height);
                        }
                }
        }
    }

    static (double Distance, double Along) ToPiece(WorldPoint point, WorldPoint a, WorldPoint b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, length = dx * dx + dy * dy;
        var along = length > 0 ? Math.Clamp(((point.X - a.X) * dx + (point.Y - a.Y) * dy) / length, 0, 1) : 0;
        return (point.DistanceTo(new(a.X + dx * along, a.Y + dy * along)), along);
    }

    // ---------------- The grounds ----------------

    /// <summary>
    /// Each sample's grounds, by their numbers among the bake's, and how much of each is seen. Where the ground's cover doesn't go on (deep under water) it is that of a region alone.
    /// </summary>
    GroundMix[] Grounds(TilePlace place, double[] shore, SortedDictionary<int, Bare> bare)
    {
        var mixes = new GroundMix[Size * Size];
        var (part, dried) = (PartOf(place), _water[_index[place]].Dried);
        Span<double> weights = stackalloc double[_sources.Length], byId = stackalloc double[_sources.Length];
        for (var i = 0; i < mixes.Length; i++)
        {
            var point = place.PointOf(i % Size, i / Size);
            part.Weights(point, _borders.Blend, true, weights);
            if (shore[i] < -_tiling.UnderWater)
            {
                mixes[i] = GroundMix.Alone(_alone[ContinentPainting.Most(weights)]);
                continue;
            }
            for (var k = 0; k < _byId.Length; k++)
                byId[k] = weights[_byId[k]];
            var mix = GroundMix.Of(byId);
            var (onLand, dry) = (shore[i] > 0, shore[i] > 0 && dried[i]);
            var first = GroundAt(_byId[mix.First], point, place, onLand, dry, bare);
            var second = mix.Second == mix.First ? first : GroundAt(_byId[mix.Second], point, place, onLand, dry, bare);
            var third = mix.Third == mix.Second ? second : GroundAt(_byId[mix.Third], point, place, onLand, dry, bare);
            mixes[i] = mix with { First = first, Second = second, Third = third };
        }
        return mixes;
    }

    /// <summary>
    /// A region's ground at a point, by its number; told among <paramref name="bare"/> where its picture has none for a place on land. Where its water leaves the place <paramref name="dry"/>, not
    /// the water's bed but the nearest ground beside it.
    /// </summary>
    int GroundAt(int region, WorldPoint point, TilePlace place, bool onLand, bool dry, SortedDictionary<int, Bare> bare)
    {
        if (_sources[region] is not { } source)
            return _alone[region];
        var local = _continent.Regions[region].ToLocal(point);
        var cell = source.CellAt(local, out var has);
        if (!has && onLand)
            bare[region] = bare.TryGetValue(region, out var known)
                ? known with { Samples = known.Samples + 1, Left = Math.Min(known.Left, local.X), Top = Math.Min(known.Top, local.Y), Right = Math.Max(known.Right, local.X), Bottom = Math.Max(known.Bottom, local.Y) }
                : new(_continent.Regions[region].Id, place, 1, local.X, local.Y, local.X, local.Y);
        var bed = dry && source.Terrain.Water.Length > 0 && source.Terrain.Water[cell] >= WorldTerrain.Wet;
        return source.Numbers[source.Terrain.Grounds[(bed ? source.NearestDry : source.Nearest)[cell]] - 1];
    }

    // ---------------- What is told of it ----------------

    /// <summary>The places on land the regions' pictures had no ground for, a line a region, for whoever bakes.</summary>
    public static IReadOnlyList<string> Tell(IEnumerable<Bare> bare) =>
    [
        .. bare.GroupBy(b => b.Region).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => string.Create(CultureInfo.InvariantCulture,
            $"{g.Key}: {g.Sum(b => b.Samples)} places on land have no ground in the region's picture and take its nearest, x {g.Min(b => b.Left):0} to {g.Max(b => b.Right):0}, y {g.Min(b => b.Top):0} to {g.Max(b => b.Bottom):0} of the region ({string.Join(", ", g.OrderBy(b => b.Tile).Select(b => b.Tile.Name))})")),
    ];
}
