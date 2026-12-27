using System.Globalization;
using System.Text.RegularExpressions;
using Statventure.Records;

namespace Statventure.Game.Data.World;

// The continent's ground as the map draws it (GM4 step B5; Docs/Game/World.md, "The land and the bake"): baked from the
// regions' sources (ContinentBake) into square tiles in a pack of their own (GM4-P14). A tile's place is counted from the
// continent's fixed point (0, 0), so the continent grows by whole tiles in any direction and no tile moves. A tile holds
// its own samples only: what lies past its eastern and southern edge is its neighbours' (ContinentTiles), so two tiles are
// never at odds, a mod's single tile among them.

/// <summary>A tile's place: how many tiles east (below 0: west) and south (below 0: north) of the continent's point (0, 0) it begins.</summary>
public readonly partial record struct TilePlace(int Column, int Row) : IComparable<TilePlace>
{
    /// <summary>Past this many tiles from (0, 0) no place has a name.</summary>
    const int Farthest = 9_999;

    /// <summary>Its entry's name: e03-s00, w01-n05 (w01 is the first column west of the point, n01 the first row north of it).</summary>
    public string Name => string.Create(CultureInfo.InvariantCulture, $"{(Column < 0 ? 'w' : 'e')}{(Column < 0 ? -Column : Column):00}-{(Row < 0 ? 'n' : 's')}{(Row < 0 ? -Row : Row):00}");

    /// <summary>The place a name stands for; null: it is none's (each place has one name).</summary>
    public static TilePlace? Of(string name)
    {
        if (Pattern().Match(name) is not { Success: true } match)
            return null;
        int Count(string letter, string number, char below) => int.Parse(match.Groups[number].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture) * (match.Groups[letter].ValueSpan[0] == below ? -1 : 1);
        var place = new TilePlace(Count("x", "column", 'w'), Count("y", "row", 'n'));
        return Math.Abs(place.Column) <= Farthest && Math.Abs(place.Row) <= Farthest && place.Name == name ? place : null;
    }

    /// <summary>The place whose tile has a point of the continent.</summary>
    public static TilePlace At(WorldPoint point) => new((int)Math.Floor(point.X / WorldTile.Side), (int)Math.Floor(point.Y / WorldTile.Side));

    /// <summary>Where a sample of the tile lies on the continent.</summary>
    public WorldPoint PointOf(int column, int row) => new((Column * WorldTile.Size + column) * WorldTile.Step, (Row * WorldTile.Size + row) * WorldTile.Step);

    /// <summary>From north to south, each row from west to east.</summary>
    public int CompareTo(TilePlace other) => Row != other.Row ? Row.CompareTo(other.Row) : Column.CompareTo(other.Column);

    [GeneratedRegex("^(?<x>[ew])(?<column>[0-9]{2,5})-(?<y>[ns])(?<row>[0-9]{2,5})$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}

/// <summary>The tiles' names: their places (<see cref="TilePlace.Name"/>), one segment.</summary>
public sealed class TileNameRule : NameRule
{
    public override string Names => "is a tile's place, as \"e03-s00\"";

    public override string? PathOf(string folder, string name) => TilePlace.Of(name) is null ? null : Plain.PathOf(folder, name);

    public override string? NameOf(string folder, string path) => Plain.NameOf(folder, path) is { } name && TilePlace.Of(name) is not null ? name : null;

    /// <summary>The rule for the code's own paths.</summary>
    public static TileNameRule Instance { get; } = new();
}

/// <summary>
/// A tile of the continent's ground (record <c>world.tile</c>, the kind at <c>world/tiles</c>): <see cref="Size"/> × <see cref="Size"/>
/// samples, row by row from its north-western corner, one every <see cref="Step"/> of the continent's units. Each has its
/// height, its ground and its distance to the nearest water's edge; beside a painted border a second ground too, where three regions meet a third, and how much of each is seen. Made by the bake, never by hand; <see cref="Samples"/>
/// gives what it holds.
/// </summary>
[Kind("Map tile", WorldNames.TilesFolder, Rule = typeof(TileNameRule))]
[Help("A square of the map's ground: its heights, what covers it and how far its shores are. It is baked from the regions' sources, not made by hand.")]
[Record("world.tile", 1)]
public sealed class WorldTile
{
    /// <summary>How many samples a tile has each way.</summary>
    public const int Size = 256;

    /// <summary>The distance between two samples, in the continent's units (the old map's grid: 2 of a region's).</summary>
    public const double Step = 2.8;

    /// <summary>How far a tile reaches each way, in the continent's units.</summary>
    public const double Side = Size * Step;

    /// <summary>How many steps of height a metre has.</summary>
    public const int PerMetre = 7;

    /// <summary>The most grounds a tile can name (a sample names one by a byte).</summary>
    public const int MostGrounds = 255;

    const int Count = Size * Size;

    [Field(1)] [Help("The grounds its samples have.")] public required IReadOnlyList<WorldTileGround> Grounds { get; init; }
    [Field(2)] [Help("The height its samples count from.")] [Unit("m")] public required int Lowest { get; init; }

    /// <summary>
    /// Each sample's height above <see cref="Lowest"/> in sevenths of a metre, as what it is off the sample left of it plus the one above it
    /// less the one before that (the first column: the one above; the first row: the one left), turned so that small ones of
    /// either sign are small numbers; all their low bytes, then all their high ones.
    /// </summary>
    [Field(3), Bulk("{0:N0} bytes of heights")] [Help("Each sample's height, packed.")] public required byte[] Heights { get; init; }
    [Field(4), Bulk("{0:N0} samples")] [Help("Each sample's ground, by its number in the list.")] public required byte[] Cells { get; init; }

    /// <summary>Each sample's <see cref="ShoreCode"/> less the one left of it (a row's first: the one above).</summary>
    [Field(5), Bulk("{0:N0} samples")] [Help("How far each sample is from the nearest water's edge, packed.")] public required byte[] Shore { get; init; }

    /// <summary>Each sample's second ground, the one of the region across a painted border; where there is none, its ground again. Null: the tile has no border.</summary>
    [Field(6), Bulk("{0:N0} samples")] [Help("Where two regions' grounds are mixed: each sample's second ground, by its number in the list (not set: no border goes through the tile).")] public byte[]? Second { get; init; }

    /// <summary>How much of <see cref="Cells"/>' ground is seen, in 255ths; as what it is off the sample left of it (a row's first: the one above). What this and <see cref="ThirdShare"/> leave is <see cref="Second"/>'s. Null with it.</summary>
    [Field(7), Bulk("{0:N0} samples")] [Help("Where two regions' grounds are mixed: how much of each sample's first ground is seen, packed.")] public byte[]? Share { get; init; }

    /// <summary>Each sample's third ground, where three regions meet; where there is none, its second again. Null: no three meet in the tile.</summary>
    [Field(8), Bulk("{0:N0} samples")] [Help("Where three regions' grounds are mixed: each sample's third ground, by its number in the list (not set: no three regions meet in the tile).")] public byte[]? Third { get; init; }

    /// <summary>How much of <see cref="Third"/>'s ground is seen, in 255ths, packed as <see cref="Share"/>. Null with it.</summary>
    [Field(9), Bulk("{0:N0} samples")] [Help("Where three regions' grounds are mixed: how much of each sample's third ground is seen, packed.")] public byte[]? ThirdShare { get; init; }

    /// <summary>The farthest a sample's distance to the shore is told, in the continent's units.</summary>
    public const double FarthestShore = 8 + 2 * (127 - 32);

    /// <summary>
    /// A distance to the shore as a tile keeps it: above 0 on land, 0 and below in water, a quarter of a unit exact up to 8, two units
    /// farther off, at most <see cref="FarthestShore"/>. Land right at the shore stays land.
    /// </summary>
    internal static sbyte ShoreCode(double distance)
    {
        var far = Math.Abs(distance);
        var code = (int)(far <= 8 ? Math.Floor(far * 4 + 0.5) : Math.Min(127, 32 + Math.Floor((far - 8) / 2 + 0.5)));
        return (sbyte)(distance > 0 ? Math.Max(1, code) : -code);
    }

    /// <summary>The distance a code stands for, in the continent's units.</summary>
    internal static double ShoreOf(sbyte code) => code == 0 ? 0 : Math.Sign(code) * (Math.Abs((int)code) <= 32 ? Math.Abs((int)code) / 4.0 : 8 + (Math.Abs((int)code) - 32) * 2);

    /// <summary>The tile that holds these samples.</summary>
    internal static WorldTile Of(IReadOnlyList<WorldTileGround> grounds, int lowest, ReadOnlySpan<ushort> heights, byte[] cells, ReadOnlySpan<sbyte> shore, byte[]? second = null, byte[]? share = null, byte[]? third = null, byte[]? thirdShare = null)
    {
        if (heights.Length != Count || cells.Length != Count || shore.Length != Count || (second?.Length ?? Count) != Count || share?.Length != second?.Length || (third?.Length ?? Count) != Count || thirdShare?.Length != third?.Length)
            throw new ArgumentException($"a tile has {Count} samples");
        var packedHeights = new byte[Count * 2];
        var packedShore = new byte[Count];
        for (var i = 0; i < Count; i++)
        {
            var off = (short)(heights[i] - Expected(heights, i));
            var turned = (ushort)(off << 1 ^ off >> 15);
            packedHeights[i] = (byte)turned;
            packedHeights[Count + i] = (byte)(turned >> 8);
            packedShore[i] = (byte)(shore[i] - Before<sbyte>(shore, i));
        }
        return new() { Grounds = grounds, Lowest = lowest, Heights = packedHeights, Cells = cells, Shore = packedShore, Second = second, Share = Packed(share), Third = third, ThirdShare = Packed(thirdShare) };
    }

    /// <summary>What the tile holds, sample by sample. The tile must be sound (its checks).</summary>
    public TileSamples Samples()
    {
        var heights = new ushort[Count];
        var shore = new sbyte[Count];
        for (var i = 0; i < Count; i++)
        {
            var turned = Heights[i] | Heights[Count + i] << 8;
            heights[i] = (ushort)((turned >> 1 ^ -(turned & 1)) + Expected(heights, i));
            shore[i] = (sbyte)(Shore[i] + Before<sbyte>(shore, i));
        }
        return new(this, heights, shore, new(Cells, Second, Unpacked(Share), Third, Unpacked(ThirdShare)));
    }

    static byte[]? Packed(byte[]? shares)
    {
        if (shares is null)
            return null;
        var packed = new byte[Count];
        for (var i = 0; i < Count; i++)
            packed[i] = (byte)(shares[i] - Before<byte>(shares, i));
        return packed;
    }

    static byte[]? Unpacked(byte[]? packed)
    {
        if (packed is null)
            return null;
        var shares = new byte[Count];
        for (var i = 0; i < Count; i++)
            shares[i] = (byte)(packed[i] + Before<byte>(shares, i));
        return shares;
    }

    static int Expected(ReadOnlySpan<ushort> heights, int i) =>
        i % Size > 0 ? i >= Size ? heights[i - 1] + heights[i - Size] - heights[i - Size - 1] : heights[i - 1] : i > 0 ? heights[i - Size] : 0;

    static T Before<T>(ReadOnlySpan<T> values, int i) where T : struct => i % Size > 0 ? values[i - 1] : i > 0 ? values[i - Size] : default;

    [Check]
    static void HasEverySample(WorldTile tile, CheckContext check)
    {
        void Has(byte[]? bytes, int wanted, string field)
        {
            if (bytes is not null && bytes.Length != wanted)
                check.Report(RecordPath.Root.Field(field), string.Create(CultureInfo.InvariantCulture, $"{bytes.Length} bytes: a tile has {wanted}"));
        }
        Has(tile.Heights, Count * 2, nameof(Heights));
        Has(tile.Cells, Count, nameof(Cells));
        Has(tile.Shore, Count, nameof(Shore));
        if (tile.Second is null != tile.Share is null)
            check.Report(RecordPath.Root.Field(tile.Second is null ? nameof(Second) : nameof(Share)), "not set: the second ground and the share of the first go together");
        if (tile.Third is null != tile.ThirdShare is null)
            check.Report(RecordPath.Root.Field(tile.Third is null ? nameof(Third) : nameof(ThirdShare)), "not set: the third ground and its share go together");
        else if (tile.Third is not null && tile.Second is null)
            check.Report(RecordPath.Root.Field(nameof(Second)), "not set, and there is a third ground");
        Has(tile.Second, Count, nameof(Second));
        Has(tile.Share, Count, nameof(Share));
        Has(tile.Third, Count, nameof(Third));
        Has(tile.ThirdShare, Count, nameof(ThirdShare));
    }

    /// <summary>What is mixed are the grounds of two or three regions, as much of them together as there is, and what isn't has its last ground again.</summary>
    [Check]
    static void MixesRegions(WorldTile tile, CheckContext check)
    {
        if (tile.Cells.Length != Count || tile.Second?.Length != Count || tile.Share?.Length != Count || (tile.Third?.Length ?? Count) != Count || tile.ThirdShare?.Length != tile.Third?.Length)
            return;
        byte[] shares = Unpacked(tile.Share)!, thirds = tile.Third ?? tile.Second;
        var thirdShares = Unpacked(tile.ThirdShare);
        for (var i = 0; i < Count; i++)
        {
            byte first = tile.Cells[i], second = tile.Second[i], third = thirds[i];
            if (first >= tile.Grounds.Count || second >= tile.Grounds.Count || third >= tile.Grounds.Count)
                return;
            int share = shares[i], thirdShare = thirdShares?[i] ?? 0, secondShare = GroundMix.Whole - share - thirdShare;
            string RegionOf(byte ground) => tile.Grounds[ground].Region;
            (string, string)? problem = share == 0 ? (nameof(Share), "shows nothing of its first ground")
                : secondShare < 0 ? (nameof(ThirdShare), $"shows {share} and {thirdShare} parts of {GroundMix.Whole}")
                : secondShare == 0 && second != first ? (nameof(Second), $"shows ground number {first} alone and has {second} beside it")
                : thirdShare == 0 && third != second ? (nameof(Third), $"shows nothing of its third ground, number {third}")
                : secondShare == 0 && thirdShare > 0 ? (nameof(ThirdShare), "shows a third ground and nothing of its second")
                : secondShare > 0 && RegionOf(first) == RegionOf(second) ? (nameof(Second), $"mixes two grounds of {RegionOf(first)}")
                : thirdShare > 0 && (RegionOf(third) == RegionOf(first) || RegionOf(third) == RegionOf(second)) ? (nameof(Third), $"mixes two grounds of {RegionOf(third)}")
                : null;
            if (problem is not var (field, what))
                continue;
            check.Report(RecordPath.Root.Field(field), string.Create(CultureInfo.InvariantCulture, $"the sample {i % Size}, {i / Size} {what}"));
            return;
        }
    }

    [Check]
    static void EverySampleHasAGround(WorldTile tile, CheckContext check)
    {
        if (tile.Grounds.Count > MostGrounds)
            check.Report(RecordPath.Root.Field(nameof(Grounds)), $"{tile.Grounds.Count} grounds, at most {MostGrounds}");
        void InTheList(byte[]? cells, string field)
        {
            if (cells is { Length: > 0 } && cells.Max() is var most && most >= tile.Grounds.Count)
                check.Report(RecordPath.Root.Field(field), $"a sample has ground number {most}, and the list ends with {tile.Grounds.Count - 1}");
        }
        InTheList(tile.Cells, nameof(Cells));
        InTheList(tile.Second, nameof(Second));
        InTheList(tile.Third, nameof(Third));
        var seen = new HashSet<WorldTileGround>();
        for (var i = 0; i < tile.Grounds.Count; i++)
            if (!seen.Add(tile.Grounds[i]))
                check.Report(RecordPath.Root.Field(nameof(Grounds)).Index(i), "the list has this ground already");
    }

    /// <summary>Each ground's tone is one of its region's. Asks only for the regions the tile names, so a change to another needs no new check of it.</summary>
    [Check]
    static void TonesAreTheRegions(WorldTile tile, CheckContext check)
    {
        if (check.Data is not { } data)
            return;
        var tones = new Dictionary<string, HashSet<string>?>(StringComparer.Ordinal);
        for (var i = 0; i < tile.Grounds.Count; i++)
        {
            if (tile.Grounds[i] is not { Tone: { } tone, Region: var region })
                continue;
            if (!tones.TryGetValue(region, out var known))
                tones.Add(region, known = WorldTables.RegionOf(data, region)?.Ground?.Tones.Select(t => t.Name).ToHashSet(StringComparer.Ordinal) ?? (WorldTables.RegionOf(data, region) is null ? null : []));
            if (known?.Contains(tone) == false)
                check.Report(RecordPath.Root.Field(nameof(Grounds)).Index(i).Field(nameof(WorldTileGround.Tone)), $"{region} has no colour \"{tone}\"");
        }
    }
}

/// <summary>A ground of a tile's samples (record <c>world.tile-ground</c>): whose region it is, what covers it and in which of the region's tones.</summary>
[Record("world.tile-ground", 1)]
[Help("A ground of the tile: its region, its cover and the region's colour for it.")]
public sealed record WorldTileGround
{
    [Field(1)] [Help("The region whose ground it is.")] [References(typeof(WorldRegion))] public required string Region { get; init; }

    /// <summary>What covers it; null: nothing is known of it (deep water, a region without ground of its own).</summary>
    [Field(2)] [Help("What covers it (not set: nothing of its own, as in deep water).")] [References(typeof(WorldCover))] public string? Cover { get; init; }

    /// <summary>The name of the region's colour for it (<see cref="WorldGround.Tones"/>); null with no cover.</summary>
    [Field(3)] [Help("The name of the region's colour it has (not set: the region's plain one).")] public string? Tone { get; init; }
}

/// <summary>A tile's samples, unpacked.</summary>
public sealed class TileSamples
{
    readonly WorldTile _tile;
    readonly ushort[] _heights;
    readonly sbyte[] _shore;

    internal TileSamples(WorldTile tile, ushort[] heights, sbyte[] shore, GroundMixes mixes) => (_tile, _heights, _shore, Mixes) = (tile, heights, shore, mixes);

    /// <summary>The grounds, as the cells number them.</summary>
    public IReadOnlyList<WorldTileGround> Grounds => _tile.Grounds;

    /// <summary>A sample's height in metres.</summary>
    public float HeightAt(int column, int row) => _tile.Lowest + _heights[row * WorldTile.Size + column] / (float)WorldTile.PerMetre;

    /// <summary>A sample's height in whole steps of a seventh of a metre from the continent's 0.</summary>
    internal int StepsAt(int column, int row) => _tile.Lowest * WorldTile.PerMetre + _heights[row * WorldTile.Size + column];

    /// <summary>A sample's ground, by its number among <see cref="Grounds"/>.</summary>
    public byte CellAt(int column, int row) => (byte)MixAt(column, row).First;

    /// <summary>A sample's ground.</summary>
    public WorldTileGround GroundAt(int column, int row) => Grounds[CellAt(column, row)];

    /// <summary>A sample's second ground, by its number: another region's beside a painted border; its ground again where it has only one.</summary>
    public byte SecondAt(int column, int row) => (byte)MixAt(column, row).Second;

    /// <summary>A sample's third ground, by its number: another region's where three meet; its second again where it has none.</summary>
    public byte ThirdAt(int column, int row) => (byte)MixAt(column, row).Third;

    /// <summary>How much of a sample's first ground is seen, in 255ths; what it and the third's leave is the second's.</summary>
    public byte ShareAt(int column, int row) => MixAt(column, row).Share;

    /// <summary>How much of a sample's third ground is seen, in 255ths.</summary>
    public byte ThirdShareAt(int column, int row) => MixAt(column, row).ThirdShare;

    /// <summary>A sample's grounds and how much of each is seen.</summary>
    internal GroundMix MixAt(int column, int row) => Mixes[row * WorldTile.Size + column];

    /// <summary>All of them, row by row.</summary>
    internal GroundMixes Mixes { get; }

    /// <summary>A sample's distance to the nearest water's edge in the continent's units: above 0 on land.</summary>
    public double ShoreAt(int column, int row) => WorldTile.ShoreOf(_shore[row * WorldTile.Size + column]);

    /// <summary>The same as the tile keeps it.</summary>
    internal sbyte ShoreCodeAt(int column, int row) => _shore[row * WorldTile.Size + column];

    /// <summary>Whether a sample is land.</summary>
    public bool IsLand(int column, int row) => _shore[row * WorldTile.Size + column] > 0;
}
