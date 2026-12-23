using Statventure.Game.Data;

namespace Statventure.Game.Tests;

/// <summary>
/// The data library's SplitMix64 as a number from 0 to 1 (GM4-P8). Its whole outputs are held to the published ones through
/// the game's randomness, which calls it (<see cref="GameRandomTests"/>).
/// </summary>
public class SplitMix64Tests
{
    [Fact]
    public void ADoubleIsTheNextOutputsTopFiftyThreeBits()
    {
        ulong whole = 1477776061723855037, asDouble = whole;
        for (var i = 0; i < 1000; i++)
        {
            var expected = Math.ScaleB(SplitMix64.Next(ref whole) >> 11, -53);
            Assert.Equal(expected, SplitMix64.NextDouble(ref asDouble));
            Assert.InRange(expected, 0, 1 - Math.ScaleB(1, -53));
        }
        Assert.Equal(whole, asDouble);
    }
}
