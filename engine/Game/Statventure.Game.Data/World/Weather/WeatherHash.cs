namespace Statventure.Game.Data.World.Weather;

/// <summary>Keys and draws for what the weather brings, from the data library's <see cref="SplitMix64"/>: whole-number arithmetic, so the same everywhere (GM4-P8).</summary>
public static class WeatherHash
{
    /// <summary>The generator's mixing alone: every bit of <paramref name="z"/> stirs every bit of the result.</summary>
    public static ulong Mix(ulong z)
    {
        // it adds the golden gamma first
        z -= 0x9E3779B97F4A7C15;
        return SplitMix64.Next(ref z);
    }

    /// <summary>A key for a name: FNV-1a over its UTF-16 units after <paramref name="key"/>, then mixed. The same name gives the same key in every run.</summary>
    public static ulong Key(ulong key, string name)
    {
        var hash = key ^ 0xCBF29CE484222325;
        foreach (var unit in name)
            hash = (hash ^ unit) * 0x100000001B3;
        return Mix(hash);
    }
}
