namespace Statventure.Game.Data.World.Weather;

/// <summary>
/// SplitMix64 (Vigna's <c>splitmix64.c</c>; GM4-P8), the hash the weather is worked out with: whole-number arithmetic, so the same
/// everywhere. The game's randomness (<c>GameRandom</c>) seeds itself with the same steps; the weather never draws from it (GM1-5).
/// </summary>
public static class SplitMix64
{
    const ulong Golden = 0x9E3779B97F4A7C15;

    /// <summary>The next output: the state advanced by the golden gamma, then mixed.</summary>
    public static ulong Next(ref ulong state) => Mix(state += Golden);

    /// <summary>The generator's mixing alone: every bit of <paramref name="z"/> stirs every bit of the result.</summary>
    public static ulong Mix(ulong z)
    {
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return z ^ (z >> 31);
    }

    /// <summary>A number in [0, 1) from the next output's top 53 bits.</summary>
    public static double Unit(ref ulong state) => (Next(ref state) >> 11) * (1.0 / (1UL << 53));

    /// <summary>A key for a name: FNV-1a over its UTF-16 units after <paramref name="key"/>, then mixed. The same name gives the same key in every run.</summary>
    public static ulong Key(ulong key, string name)
    {
        var hash = key ^ 0xCBF29CE484222325;
        foreach (var unit in name)
            hash = (hash ^ unit) * 0x100000001B3;
        return Mix(hash);
    }
}
