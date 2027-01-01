using Statventure.Packs;

namespace Statventure.Game.Data.World;

/// <summary>
/// Everything that stands on the continent, ready to be drawn (GM4 step D4; Docs/Game/World.md, "D4"): the places the packs bring
/// (<see cref="WorldPlaced"/>), and those of a region that is no longer as it was when they were worked out, under a mod, worked out again here. Asked for a
/// view it gives <see cref="ThingRun"/>s: the things of one kind in one bucket that are to be seen from so far away in this season.
/// </summary>
public sealed class ContinentThings
{
    ContinentThings(IReadOnlyList<RegionThings> regions, IReadOnlyList<string> workedOut) => (Regions, WorkedOut) = (regions, workedOut);

    /// <summary>The regions' things, in the regions' order.</summary>
    public IReadOnlyList<RegionThings> Regions { get; }

    /// <summary>The regions whose things the packs hadn't, or had for other rules or another ground: worked out while loading.</summary>
    public IReadOnlyList<string> WorkedOut { get; }

    /// <summary>The things of all regions; <paramref name="tiles"/>: the ground they stand on.</summary>
    public static ContinentThings Load(VirtualFileSystem data, WorldTables tables, Continent continent, ContinentTiles tiles)
    {
        var placer = new ThingPlacer(tables, continent, tiles);
        var regions = new (RegionThings Things, bool Anew)[continent.Regions.Count];
        Parallel.For(0, regions.Length, i =>
        {
            var region = continent.Regions[i];
            var packed = Packed(data, region.Id);
            var anew = packed?.From != placer.MarkOf(region.Id);
            regions[i] = (new(region, anew ? placer.Place(region.Id) : packed!, tables, continent.Record.Scale), anew);
        });
        return new([.. regions.Select(r => r.Things)], [.. regions.Where(r => r.Anew).Select(r => r.Things.Region.Id)]);
    }

    /// <summary>What the packs have for a region; null for none, and for one that doesn't read (the mod check names it: the game goes on with its own).</summary>
    static WorldPlaced? Packed(VirtualFileSystem data, string region)
    {
        var path = WorldNames.PlacedPath(region);
        try
        {
            return data.Exists(path) ? data.Load<WorldPlaced>(path) : null;
        }
        catch (DataFileException)
        {
            return null;
        }
    }

    /// <summary>
    /// What is to be seen in a part of the continent (its corners in the continent's units) at a zoom, in pixels for one of its units, in a season: also
    /// of what stands beside it and reaches in.
    /// </summary>
    public IEnumerable<ThingRun> In(double x0, double y0, double x1, double y1, double zoom, string season) => Regions.SelectMany(r => r.In(x0, y0, x1, y1, zoom, season));
}

/// <summary>The things of one region, in the order they are kept in (<see cref="WorldPlaced.Places"/>): bucket after bucket, in each kind after kind, in each by rank.</summary>
public sealed class RegionThings
{
    /// <summary>All of one kind in one bucket.</summary>
    readonly record struct Row(BucketPlace Bucket, byte Thing, int First, int End);

    readonly Placement[] _placements;
    readonly Row[] _rows;
    readonly double[] _reach;
    readonly double _farthest;
    readonly (BucketPlace First, BucketPlace Last) _bounds;

    internal RegionThings(ContinentRegion region, WorldPlaced placed, WorldTables tables, double scale)
    {
        (Region, Things, _placements) = (region, placed.Things, placed.ReadPlacements());
        Models = [.. Things.Select(t => tables.Models[t.Thing])];
        var rows = new List<Row>();
        foreach (var (bucket, first, end) in placed.ReadBuckets())
            for (int i = first, start = first; i < end; i++)
                if (i + 1 == end || _placements[i + 1].Thing != _placements[i].Thing)
                {
                    rows.Add(new(bucket, (byte)_placements[i].Thing, start, i + 1));
                    start = i + 1;
                }
        _rows = [.. rows];
        _reach = [.. Things.Select((t, i) => (Models[i].Stance ?? WorldStance.Plain) is var s ? Math.Max(s.Room, s.Tall) * t.Largest * scale * (s.Covers && !t.Single && s.SeenFrom > 0 ? s.AllFrom / s.SeenFrom : 1) : 0)];
        _farthest = _reach.Append(0).Max();
        if (_rows.Length > 0)
            _bounds = (new(_rows.Min(r => r.Bucket.Column), _rows[0].Bucket.Row), new(_rows.Max(r => r.Bucket.Column), _rows[^1].Bucket.Row));
    }

    public ContinentRegion Region { get; }

    /// <summary>The kinds of things that stand here, by the number a placement names them with.</summary>
    public IReadOnlyList<WorldPlacedThing> Things { get; }

    /// <summary>Their models, by the same numbers.</summary>
    public IReadOnlyList<WorldModel> Models { get; }

    /// <summary>All placements, as a drawing takes them over at once: a <see cref="ThingRun"/> names a part of them.</summary>
    public ReadOnlySpan<Placement> Placements => _placements;

    /// <summary>What of this region is to be seen in a part of the continent (<see cref="ContinentThings.In"/>).</summary>
    public IEnumerable<ThingRun> In(double x0, double y0, double x1, double y1, double zoom, string season)
    {
        if (_rows.Length == 0 || !Meets(_bounds.First, _bounds.Last, x0, y0, x1, y1, _farthest))
            yield break;
        // How many of each kind are seen: all of a rank below this. (A single thing's is 0, so it is there with the first.)
        var ranks = Models.Select(model => (model.Stance ?? WorldStance.Plain) is var stance && (stance.Seasons.Count == 0 || stance.Seasons.Contains(season))
            ? stance.RanksAt(zoom) : 0).ToArray();
        // (The rows of the buckets lie from north to south.)
        var top = Math.Floor((y0 - _farthest) / BucketPlace.Side);
        for (var i = FirstFrom(top); i < _rows.Length && _rows[i].Bucket.Row * BucketPlace.Side <= y1 + _farthest; i++)
        {
            var row = _rows[i];
            if (ranks[row.Thing] == 0 || !Meets(row.Bucket, row.Bucket, x0, y0, x1, y1, _reach[row.Thing]))
                continue;
            var end = ranks[row.Thing] == 256 ? row.End : EndBelow(row, ranks[row.Thing]);
            if (end > row.First)
                yield return new(this, row.Bucket, row.Thing, row.First, end - row.First);
        }
    }

    /// <summary>Whether the buckets from one to another reach into a part of the continent, with something so large in them.</summary>
    static bool Meets(BucketPlace first, BucketPlace last, double x0, double y0, double x1, double y1, double reach) =>
        first.Corner.X - reach <= x1 && last.Corner.X + BucketPlace.Side + reach >= x0 && first.Corner.Y - reach <= y1 && last.Corner.Y + BucketPlace.Side + reach >= y0;

    int FirstFrom(double bucketRow)
    {
        int low = 0, high = _rows.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_rows[middle].Bucket.Row < bucketRow)
                low = middle + 1;
            else
                high = middle;
        }
        return low;
    }

    int EndBelow(Row row, int rank)
    {
        int low = row.First, high = row.End;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_placements[middle].Rank < rank)
                low = middle + 1;
            else
                high = middle;
        }
        return low;
    }
}

/// <summary>
/// Things of one kind in one bucket, one after another in their region's <see cref="RegionThings.Placements"/>: one drawing of <paramref name="Count"/>
/// copies (of each of the model's shapes: <see cref="Placement.ShapeOf"/>), each as large as its size (<see cref="Placement.SizeOf"/>) times <see cref="WorldStance.SizeAt"/> says.
/// </summary>
/// <param name="Bucket">Where the placements count their places from.</param>
/// <param name="Thing">The kind's number in the region.</param>
/// <param name="First">Where they begin.</param>
public readonly record struct ThingRun(RegionThings Region, BucketPlace Bucket, int Thing, int First, int Count)
{
    public WorldModel Model => Region.Models[Thing];

    /// <summary>The kind and the sizes a placement chooses between (<see cref="Placement.SizeOf"/>).</summary>
    public WorldPlacedThing Kind => Region.Things[Thing];

    public ReadOnlySpan<Placement> Placements => Region.Placements.Slice(First, Count);
}
