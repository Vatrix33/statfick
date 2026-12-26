namespace Statventure.Game.Data.World;

/// <summary>
/// How the regions' grounds are mixed at a place (the user's choice of 2026-12-24, GM4-75: "C: a soft blend"; Docs/Game/World.md, "B5"): the three with the greatest shares there, in
/// the order of their ids, and how much of each is seen, in 255ths that come to 255 together. Where only two are seen the third is the second again, with nothing of it; where one is, all three are it. The
/// bake asks it for a sample, and <see cref="ContinentTiles"/> for the smaller levels'.
/// </summary>
readonly record struct GroundMix(int First, int Second, int Third, byte Share, byte ThirdShare)
{
    /// <summary>The share of a ground that is seen alone.</summary>
    public const byte Whole = byte.MaxValue;

    /// <summary>The most grounds that are mixed at a place.</summary>
    public const int Most = 3;

    /// <summary>How much of the second is seen: what the others leave.</summary>
    public int SecondShare => Whole - Share - ThirdShare;

    /// <summary>One ground alone.</summary>
    public static GroundMix Alone(int region) => new(region, region, region, Whole, 0);

    /// <summary>
    /// The mix for the regions' <paramref name="shares"/>, whose places are in the order of their ids. With three regions or fewer each is seen as its share is of them all. Where there is a fourth, what it
    /// has is taken from each of the three, so that one goes out evenly before another takes its place, and there is no line where they change. A share too small for a 255th is none.
    /// </summary>
    public static GroundMix Of(ReadOnlySpan<double> shares)
    {
        // The greatest first, the first of two that are alike.
        Span<int> greatest = stackalloc int[Most + 1];
        var known = 0;
        for (var i = 0; i < shares.Length; i++)
        {
            var at = known;
            while (at > 0 && shares[i] > shares[greatest[at - 1]])
                at--;
            if (at > Most)
                continue;
            known = Math.Min(known + 1, Most + 1);
            for (var k = known - 1; k > at; k--)
                greatest[k] = greatest[k - 1];
            greatest[at] = i;
        }
        var less = known > Most ? shares[greatest[Most]] : 0;
        double all = 0;
        foreach (var region in greatest[..Math.Min(known, Most)])
            all += shares[region] - less;
        var seen = greatest[..Math.Min(known, Most)];
        // (Four alike: the three that come first, as much of each.)
        while (all > 0 && (shares[seen[^1]] - less) / all * Whole < 0.5)
        {
            all -= shares[seen[^1]] - less;
            seen = seen[..^1];
        }
        seen.Sort();
        // Rounded by where each ends, so that together they are always the whole. (Divided once, after adding: a smaller level's shares are whole sixteenths, and their halves are rounded as halves.)
        Span<(int Region, int Part)> parts = stackalloc (int, int)[Most];
        var (count, before, sum) = (0, 0, 0.0);
        for (var i = 0; i < seen.Length; i++)
        {
            sum += all > 0 ? shares[seen[i]] - less : 1;
            var end = i == seen.Length - 1 ? Whole : Math.Min(Whole, (int)Math.Floor(sum / (all > 0 ? all : seen.Length) * Whole + 0.5));
            if (end > before)
                parts[count++] = (seen[i], end - before);
            before = end;
        }
        var (first, second) = (parts[0], parts[Math.Min(1, count - 1)]);
        return new(first.Region, second.Region, parts[count - 1].Region, (byte)first.Part, (byte)(count > 2 ? parts[2].Part : 0));
    }
}

/// <summary>
/// The grounds of many samples as a tile keeps them, by their numbers in its list: the second ones and the first ones' shares only where some are mixed, the third ones and theirs only where some have
/// three; so a tile pays only for the regions that meet in it.
/// </summary>
sealed record GroundMixes(byte[] Cells, byte[]? Second, byte[]? Shares, byte[]? Third, byte[]? ThirdShares)
{
    public static GroundMixes Of(ReadOnlySpan<GroundMix> mixes)
    {
        bool two = false, three = false;
        foreach (var mix in mixes)
            (two, three) = (two || mix.Share < GroundMix.Whole, three || mix.ThirdShare > 0);
        byte[]? Bytes(bool wanted, int count) => wanted ? new byte[count] : null;
        var all = new GroundMixes(new byte[mixes.Length], Bytes(two, mixes.Length), Bytes(two, mixes.Length), Bytes(three, mixes.Length), Bytes(three, mixes.Length));
        for (var i = 0; i < mixes.Length; i++)
        {
            var mix = mixes[i];
            all.Cells[i] = (byte)mix.First;
            all.Second?[i] = (byte)mix.Second;
            all.Shares?[i] = mix.Share;
            all.Third?[i] = (byte)mix.Third;
            all.ThirdShares?[i] = mix.ThirdShare;
        }
        return all;
    }

    public GroundMix this[int sample]
    {
        get
        {
            var first = Cells[sample];
            var second = Second?[sample] ?? first;
            return new(first, second, Third?[sample] ?? second, Shares?[sample] ?? GroundMix.Whole, ThirdShares?[sample] ?? 0);
        }
    }
}
