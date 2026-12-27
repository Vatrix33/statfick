using System.Buffers.Binary;
using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// Where the things of a region stand (record <c>world.placed</c>, the kind at <c>world/placed</c>, each under its region's id;
/// GM4 step D4): worked out from the region's rules and the baked ground (<see cref="ThingPlacer"/>), never by hand. It says what it was worked
/// out from (<see cref="From"/>); where that isn't what the data has now, as under a mod that changes the region, the
/// game works the region out again while it loads (<see cref="ContinentThings"/>) and this entry isn't used.
/// </summary>
[Kind("Placed things", WorldNames.PlacedFolder)]
[Help("Where the trees, rocks and ruins of a region stand on the map. It is worked out from the region's rules, not made by hand: change what is strewn in the region itself.")]
[Record("world.placed", 1)]
public sealed class WorldPlaced
{
    [Field(1)] [Help("A mark of everything it was worked out from. Where it no longer fits, the game works the region out again.")] public required string From { get; init; }
    [Field(2)] [Help("The things that stand there, by the numbers the places name them with.")] public required IReadOnlyList<WorldPlacedThing> Things { get; init; }

    /// <summary>For each bucket with something in it, from north to south and each row from west to east: its column, its row and how many stand in it, each as four bytes with the least first.</summary>
    [Field(3), Bulk("{0:N0} bytes of squares")] [Help("The squares that have something in them and how many things each has, packed.")] public required byte[] Buckets { get; init; }

    /// <summary>The <see cref="Placement"/>s, 8 bytes each with the least first: bucket after bucket, in each by the thing's number, then by rank, so that what is seen of a thing from afar is the first of its row.</summary>
    [Field(4), Bulk("{0:N0} bytes of places")] [Help("Where each thing stands, packed.")] public required byte[] Places { get; init; }

    const int BucketBytes = 12;

    /// <summary>The buckets, and where each one's placements begin and end among <see cref="Placements"/>.</summary>
    internal (BucketPlace Place, int First, int End)[] ReadBuckets()
    {
        var buckets = new (BucketPlace, int, int)[Buckets.Length / BucketBytes];
        var first = 0;
        for (var i = 0; i < buckets.Length; i++)
        {
            int Read(int at) => BinaryPrimitives.ReadInt32LittleEndian(Buckets.AsSpan(i * BucketBytes + at));
            buckets[i] = (new(Read(0), Read(4)), first, first += Read(8));
        }
        return buckets;
    }

    /// <summary>The placements, in the order they are kept in.</summary>
    internal Placement[] ReadPlacements()
    {
        var placements = new Placement[Places.Length / Placement.Bytes];
        for (var i = 0; i < placements.Length; i++)
            placements[i] = new(BinaryPrimitives.ReadUInt64LittleEndian(Places.AsSpan(i * Placement.Bytes)));
        return placements;
    }

    /// <summary>An entry of these things: <paramref name="placed"/> in any order.</summary>
    internal static WorldPlaced Of(string from, IReadOnlyList<WorldPlacedThing> things, IEnumerable<(BucketPlace Bucket, Placement Placement)> placed)
    {
        var ordered = placed.OrderBy(p => p.Bucket).ThenBy(p => p.Placement.Thing).ThenBy(p => p.Placement.Rank).ThenBy(p => p.Placement.Bits).ToArray();
        var (places, buckets) = (new byte[ordered.Length * Placement.Bytes], new List<byte>());
        Span<byte> bucket = stackalloc byte[BucketBytes];
        for (int i = 0, first = 0; i < ordered.Length; i++)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(places.AsSpan(i * Placement.Bytes), ordered[i].Placement.Bits);
            if (i + 1 < ordered.Length && ordered[i + 1].Bucket == ordered[i].Bucket)
                continue;
            BinaryPrimitives.WriteInt32LittleEndian(bucket, ordered[i].Bucket.Column);
            BinaryPrimitives.WriteInt32LittleEndian(bucket[4..], ordered[i].Bucket.Row);
            BinaryPrimitives.WriteInt32LittleEndian(bucket[8..], i + 1 - first);
            buckets.AddRange(bucket);
            first = i + 1;
        }
        return new() { From = from, Things = things, Buckets = [.. buckets], Places = places };
    }

    /// <summary>What is packed fits together: an entry changed by hand would otherwise show nonsense, or stop the game.</summary>
    [Check]
    static void Whole(WorldPlaced placed, CheckContext check)
    {
        if (placed.Buckets.Length % BucketBytes != 0 || placed.Places.Length % Placement.Bytes != 0)
        {
            check.Report(RecordPath.Root.Field(placed.Buckets.Length % BucketBytes != 0 ? nameof(Buckets) : nameof(Places)), "its bytes end in the middle of a place: they aren't what the tool wrote");
            return;
        }
        var buckets = placed.ReadBuckets();
        var count = placed.Places.Length / Placement.Bytes;
        for (var i = 0; i < buckets.Length; i++)
            if (buckets[i].End <= buckets[i].First || i > 0 && buckets[i].Place.CompareTo(buckets[i - 1].Place) <= 0)
            {
                check.Report(RecordPath.Root.Field(nameof(Buckets)), "its squares are empty or out of order: they aren't what the tool wrote");
                return;
            }
        if ((buckets.Length == 0 ? 0 : buckets[^1].End) != count)
            check.Report(RecordPath.Root.Field(nameof(Places)), $"it has {count} places, and its squares count {(buckets.Length == 0 ? 0 : buckets[^1].End)}");
        else if (placed.ReadPlacements().Any(p => p.Thing >= placed.Things.Count))
            check.Report(RecordPath.Root.Field(nameof(Things)), $"a place names a thing past the {placed.Things.Count} there are");
    }
}

/// <summary>One of the things that stand in a region (record <c>world.placed-thing</c>), as the placements name it by its number.</summary>
[Record("world.placed-thing", 1)]
[Help("One of the things that stand in the region, with the sizes the places choose between.")]
public sealed record WorldPlacedThing
{
    [Field(1)] [Help("The thing.")] [References(typeof(WorldModel))] public required string Thing { get; init; }
    [Field(2)] [Help("The smallest one's size, against its model's.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Smallest { get; init; }
    [Field(3)] [Help("The largest one's size, against its model's.")] [Limits(0, double.PositiveInfinity, MinExclusive = true)] public required double Largest { get; init; }

    /// <summary>Whether they are the region's single things (<see cref="WorldRegion.Features"/>), which don't thin out from afar.</summary>
    [Field(4)] [Help("Whether they were set down one by one: then none is left out when the map is seen from afar.")] public bool Single { get; init; }
}
