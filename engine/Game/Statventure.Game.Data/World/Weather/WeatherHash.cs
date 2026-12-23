namespace Statventure.Game.Data.World.Weather;

/// <summary>
/// The weather's draws (GM4-P8, GM4-P10): each front, spell, sky and standing strength hashes what it is, never where it
/// stands in a list, so a region or a kind added later leaves every other one's weather alone.
/// </summary>
static class WeatherHash
{
    /// <summary>What a draw is for: fronts, spells, skies and standing strengths never share one.</summary>
    public const ulong Fronts = 1, Spells = 2, Skies = 3, Standing = 4;

    /// <summary>An id as a number (FNV-1a over its UTF-16 code units, the low byte first).</summary>
    public static ulong Of(string id)
    {
        var hash = 0xCBF29CE484222325;
        foreach (var unit in id)
        {
            hash = (hash ^ (byte)unit) * 0x100000001B3;
            hash = (hash ^ (byte)(unit >> 8)) * 0x100000001B3;
        }
        return hash;
    }

    /// <summary>The state the draws of one thing start from.</summary>
    public static ulong State(ulong seed, ulong what, ulong region, ulong kind, long stretch)
    {
        var state = SplitMix64.Next(ref seed) ^ what;
        state = SplitMix64.Next(ref state) ^ region;
        state = SplitMix64.Next(ref state) ^ kind;
        return SplitMix64.Next(ref state) ^ (ulong)stretch;
    }
}
