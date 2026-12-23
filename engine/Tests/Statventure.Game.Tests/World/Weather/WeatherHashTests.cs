using Statventure.Game.Data;
using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>The weather's keys (<see cref="WeatherHash"/>, GM4-P8); the generator itself is held to the published one in <see cref="GameRandomTests"/>.</summary>
public class WeatherHashTests
{
    [Fact]
    public void TheMixingIsTheGeneratorsOwnWithoutItsStep()
    {
        // the first published output from the state 0 is the golden gamma, mixed
        Assert.Equal(0xE220A8397B1DCDAFUL, WeatherHash.Mix(0x9E3779B97F4A7C15));
        ulong state = 1477776061723855037;
        Assert.Equal(1985237415132408290UL, WeatherHash.Mix(unchecked(state + 0x9E3779B97F4A7C15)));
        Assert.Equal(1985237415132408290UL, SplitMix64.Next(ref state));
    }

    [Fact]
    public void AKeyIsTheNamesHashAndStaysTheSame()
    {
        // FNV-1a of "a" is the published 0xAF63DC4C8601EC8C; the rest is the mixing above
        Assert.Equal(WeatherHash.Mix(0xAF63DC4C8601EC8C), WeatherHash.Key(0, "a"));
        Assert.NotEqual(WeatherHash.Key(0, "ab"), WeatherHash.Key(0, "ba"));
        Assert.NotEqual(WeatherHash.Key(0, "a"), WeatherHash.Key(1, "a"));
    }
}
