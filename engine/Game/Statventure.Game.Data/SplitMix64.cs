namespace Statventure.Game.Data;

/// <summary>
/// SplitMix64 (Vigna's <c>splitmix64.c</c>): the game's one mixing function (GM4-P8; Docs/Game/World.md, "A3: the
/// weather's rules"). The run's randomness (<c>GameRandom</c>) fills its state with it; the weather hashes with it and
/// stays apart from the game's draws (GM1-5). Whole numbers only, so it gives the same on every machine.
/// </summary>
public static class SplitMix64
{
    /// <summary>The next output: the state advanced by the golden gamma, then mixed.</summary>
    public static ulong Next(ref ulong state)
    {
        var z = state += 0x9E3779B97F4A7C15;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return z ^ (z >> 31);
    }

    /// <summary>The next output as a double in [0, 1): its top 53 bits times 2⁻⁵³.</summary>
    public static double NextDouble(ref ulong state) => (Next(ref state) >> 11) * (1.0 / (1UL << 53));
}
