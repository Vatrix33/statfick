using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>The weather's hash (<see cref="SplitMix64"/>, GM4-P8) against the published generator.</summary>
public class SplitMix64Tests
{
    [Fact]
    public void ItGivesThePublishedOutputs()
    {
        // rand_xoshiro's splitmix64.rs, reference(): from 1477776061723855037 on; and the first output from 0.
        ulong state = 1477776061723855037, zero = 0;
        ulong[] first = [1985237415132408290, 2979275885539914483, 13511426838097143398];
        Assert.Equal(first, first.Select(_ => SplitMix64.Next(ref state)));
        Assert.Equal(0xE220A8397B1DCDAFUL, SplitMix64.Next(ref zero));
    }

    [Fact]
    public void AUnitIsTheTop53Bits()
    {
        ulong state = 0;
        Assert.Equal((0xE220A8397B1DCDAFUL >> 11) / 9007199254740992.0, SplitMix64.Unit(ref state));
    }

    [Fact]
    public void AKeyIsTheNamesHashAndStaysTheSame()
    {
        // FNV-1a of "a" is the published 0xAF63DC4C8601EC8C; the rest is the mixing above.
        Assert.Equal(SplitMix64.Mix(0xAF63DC4C8601EC8C), SplitMix64.Key(0, "a"));
        Assert.NotEqual(SplitMix64.Key(0, "ab"), SplitMix64.Key(0, "ba"));
        Assert.NotEqual(SplitMix64.Key(0, "a"), SplitMix64.Key(1, "a"));
    }
}
