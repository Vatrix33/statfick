using System.Text.Json;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>Whose ground is seen where (GM4 step B5): the old pictures' own rule, held to the old game's answers (<c>world-borders</c>).</summary>
public class ContinentPaintingTests
{
    static readonly ContinentPainting Painting = new(ContinentOracleTests.World);

    /// <summary>At 25,920 points of the old land's grid every region has the weight the old <c>cover</c> gives it, and the one seen is the one with the most.</summary>
    [Fact]
    public void EveryRegionHasTheOldWeight()
    {
        var land = WorldDataTests.Committed.Land["continent"];
        var borders = WorldDataTests.Committed.Continent!.Borders!;
        Assert.Equal((70.0, 480.0, 340.0, 70.0), (borders.Blend, borders.Bend, borders.Inside, borders.Corridor));
        var index = OldWorld.Constants.TieOrder.Select(id => ContinentOracleTests.World.Region(OldWorldConverter.IdOf(id)).Index).ToArray();
        int points = 0, mixed = 0;
        foreach (var (input, output) in WorldOracle.Cases("world-borders", "row"))
        {
            var most = WorldOracle.Runs(output.GetProperty("most").GetString()!);
            var shares = output.GetProperty("shares").EnumerateArray().ToDictionary(s => s[0].GetInt32());
            var y = land.Y0 + input.GetProperty("row").GetInt32() * land.Step;
            for (var i = 0; i < most.Length; i++)
            {
                WorldPoint point = new(land.X0 + i * 4 * land.Step, y);
                var expected = new double[index.Length];
                if (shares.TryGetValue(i, out var share))
                    for (var k = 1; k < share.GetArrayLength(); k += 2)
                        expected[index[share[k].GetString()![0] - 'a']] = share[k + 1].GetDouble();
                else
                    expected[index[most[i] - 'a']] = 1;
                var weights = new double[index.Length];
                Painting.Over(point.X, point.Y, point.X, point.Y).Weights(point, borders.Blend, true, weights);
                for (var k = 0; k < weights.Length; k++)
                    Assert.True(Math.Abs(weights[k] - expected[k]) < 2e-5, $"{point}: {Painting.Regions[k].Id} has {weights[k]}, the old {expected[k]}");
                // (Where two weigh nearly as much the old one's rounded distances can choose the other.)
                if (weights.OrderDescending().Take(2).ToArray() is var top && top[0] - top[1] > 1e-4)
                    Assert.Equal((point, index[most[i] - 'a']), (point, Painting.At(point).Index));
                points++;
                mixed += shares.ContainsKey(i) ? 1 : 0;
            }
        }
        Assert.Equal((25_920, 2_350), (points, mixed));
    }

    /// <summary>What is worked out for a part of the continent is what holds at each of its points, the roads and places round it among it.</summary>
    [Fact]
    public void APartOfTheContinentHasTheSameWeights()
    {
        var part = Painting.Over(-400, -400, 400, 400);
        double[] together = new double[Painting.Regions.Count], alone = new double[Painting.Regions.Count];
        for (var y = -400; y <= 400; y += 25)
            for (var x = -400; x <= 400; x += 25)
            {
                part.Weights(new(x, y), 70, true, together);
                Painting.Over(x, y, x, y).Weights(new(x, y), 70, true, alone);
                Assert.Equal(alone, together);
            }
    }
}
