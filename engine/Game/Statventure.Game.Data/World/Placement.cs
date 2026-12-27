namespace Statventure.Game.Data.World;

/// <summary>
/// The squares a region's things are kept and drawn by (GM4 step D4): <see cref="Samples"/> of the ground's samples each way, counted from the continent's
/// fixed point (0, 0) like the tiles (16 by 16 buckets lie on one).
/// </summary>
public readonly record struct BucketPlace(int Column, int Row) : IComparable<BucketPlace>
{
    /// <summary>How many of the ground's samples a bucket has each way.</summary>
    public const int Samples = 16;

    /// <summary>How far a bucket reaches each way, in the continent's units.</summary>
    public const double Side = Samples * WorldTile.Step;

    /// <summary>The bucket a point of the continent lies in.</summary>
    public static BucketPlace At(WorldPoint point) => new((int)Math.Floor(point.X / Side), (int)Math.Floor(point.Y / Side));

    /// <summary>Its north-western corner on the continent.</summary>
    public WorldPoint Corner => new(Column * Side, Row * Side);

    /// <summary>From north to south, each row from west to east.</summary>
    public int CompareTo(BucketPlace other) => Row != other.Row ? Row.CompareTo(other.Row) : Column.CompareTo(other.Column);
}

/// <summary>
/// One thing on the map, in 8 bytes (GM4 step D4; Docs/Game/World.md, "D4"): where it stands in its bucket (a 4,096th of its side each way, about 0.8 m), which of its
/// region's things it is (<see cref="WorldPlaced.Things"/>), its size between that thing's smallest and largest, its turn in 256ths of a whole one,
/// its rank among those strewn on the same ground, by which they thin out, and a number of its own for what differs from one to the next.
/// </summary>
public readonly record struct Placement(ulong Bits)
{
    /// <summary>How many bytes one takes.</summary>
    public const int Bytes = 8;

    /// <summary>How many places there are across a bucket.</summary>
    internal const int Across = 1 << PlaceBits;

    internal const int PlaceBits = 12;

    internal static Placement Of(int x, int y, byte thing, byte size, byte turn, byte rank, byte tone) =>
        new((ulong)(uint)(x & Across - 1) | (ulong)(uint)(y & Across - 1) << 12 | (ulong)thing << 24 | (ulong)rank << 32 | (ulong)size << 40 | (ulong)turn << 48 | (ulong)tone << 56);

    /// <summary>Where it stands in its bucket, in 4,096ths of its side.</summary>
    internal int X => (int)(Bits & Across - 1);
    internal int Y => (int)(Bits >> 12 & Across - 1);

    /// <summary>Its number among its region's things.</summary>
    public int Thing => (byte)(Bits >> 24);

    /// <summary>How soon it is left out: it is seen while its rank is below 256 times the share that is shown (<see cref="WorldStance.ShareAt"/>), so 0 goes last.</summary>
    public int Rank => (byte)(Bits >> 32);

    /// <summary>A number of the place's own, 0 to 255: its shape (<see cref="ShapeOf"/>), whether it has the colours only some have (<see cref="IsOneOf"/>).</summary>
    public int Tone => (byte)(Bits >> 56);

    /// <summary>How far it is turned, clockwise in degrees, from -180 to below 180.</summary>
    public double Turn => (sbyte)(byte)(Bits >> 48) * TurnStep;

    /// <summary>The least turn there is, in degrees.</summary>
    internal const double TurnStep = 360 / 256.0;

    /// <summary>Where it stands on the continent.</summary>
    public WorldPoint At(BucketPlace bucket) => new((bucket.Column + (Bits & Across - 1) / (double)Across) * BucketPlace.Side, (bucket.Row + (Bits >> 12 & Across - 1) / (double)Across) * BucketPlace.Side);

    /// <summary>Its size, against its model's.</summary>
    public double SizeOf(WorldPlacedThing thing) => thing.Smallest + (thing.Largest - thing.Smallest) * (byte)(Bits >> 40) / byte.MaxValue;

    /// <summary>Which of a thing's shapes it has.</summary>
    public int ShapeOf(int shapes) => Tone % shapes;

    /// <summary>Whether it is the one in so many that has colours of its own (<see cref="WorldSomeColours"/>: a tree in blossom, a blue banner), whichever its shape.</summary>
    public bool IsOneOf(int oneIn) => (Tone * 167 + 13 & byte.MaxValue) * oneIn <= byte.MaxValue;
}
