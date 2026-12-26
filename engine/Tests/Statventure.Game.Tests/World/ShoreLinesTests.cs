using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>The waters' edges and the distances to them (GM4 step B5), held to a slow second reckoning that asks every piece of an edge for every sample.</summary>
public class ShoreLinesTests
{
    const int Side = 60;

    /// <summary>Four samples and the edges between them, in turn.</summary>
    static readonly (int X, int Y)[] Round = [(0, 0), (1, 0), (1, 1), (0, 1)];

    /// <summary>
    /// The edge's pieces of a square of values, each with the number of its water: between two samples it lies where the value goes through 0. A corner alone on its side is cut off by a piece round it,
    /// two land corners across from each other each by its own; two beside each other by one piece between them and the others.
    /// </summary>
    static List<(int Water, double X0, double Y0, double X1, double Y1)> Pieces(float[] values, int[] waters)
    {
        var pieces = new List<(int, double, double, double, double)>();
        for (var y = 0; y < Side - 1; y++)
            for (var x = 0; x < Side - 1; x++)
            {
                (int X, int Y) Corner(int k) => (x + Round[k % 4].X, y + Round[k % 4].Y);
                double Value(int k) => values[Corner(k).Y * Side + Corner(k).X];
                bool Land(int k) => Value(k) > 0;
                (double X, double Y) Between(int k, int l)
                {
                    var along = Value(k) / (Value(k) - Value(l));
                    return (Corner(k).X + (Corner(l).X - Corner(k).X) * along, Corner(k).Y + (Corner(l).Y - Corner(k).Y) * along);
                }
                var land = Enumerable.Range(0, 4).Count(Land);
                if (land is 0 or 4)
                    continue;
                var water = Enumerable.Range(0, 4).Where(k => !Land(k)).Select(k => waters[Corner(k).Y * Side + Corner(k).X]).Distinct().Single();
                void Add((double X, double Y) a, (double X, double Y) b) => pieces.Add((water, a.X, a.Y, b.X, b.Y));
                for (var k = 0; k < 4; k++)
                {
                    var alone = Land(k) != Land(k + 1) && Land(k) != Land(k + 3);
                    if (alone && (Land(k) || land == 3))
                        Add(Between(k, k + 1), Between(k, k + 3));
                    if (land == 2 && Land(k) && Land(k + 1))
                        Add(Between(k + 1, k + 2), Between(k, k + 3));
                }
            }
        return pieces;
    }

    static double Away(double x, double y, (int Water, double X0, double Y0, double X1, double Y1) piece)
    {
        double ax = piece.X1 - piece.X0, ay = piece.Y1 - piece.Y0, bx = x - piece.X0, by = y - piece.Y0, length = Math.Sqrt(ax * ax + ay * ay);
        var along = length == 0 ? 0 : (ax * bx + ay * by) / length;
        return along <= 0 ? Math.Sqrt(bx * bx + by * by) : along >= length ? Math.Sqrt((x - piece.X1) * (x - piece.X1) + (y - piece.Y1) * (y - piece.Y1)) : Math.Abs(ax * by - ay * bx) / length;
    }

    /// <summary>Each water's number: the samples of water that touch, corner to corner too.</summary>
    static int[] Waters(float[] values)
    {
        var waters = new int[values.Length];
        var next = 0;
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] > 0 || waters[i] != 0)
                continue;
            var todo = new Queue<int>([i]);
            waters[i] = ++next;
            while (todo.TryDequeue(out var at))
                for (var y = Math.Max(0, at / Side - 1); y <= Math.Min(Side - 1, at / Side + 1); y++)
                    for (var x = Math.Max(0, at % Side - 1); x <= Math.Min(Side - 1, at % Side + 1); x++)
                        if (values[y * Side + x] <= 0 && waters[y * Side + x] == 0)
                        {
                            waters[y * Side + x] = next;
                            todo.Enqueue(y * Side + x);
                        }
        }
        return waters;
    }

    /// <summary>Every distance is the one to the nearest piece of its water's edge, for fine and coarse shores, near ones and ones past the farthest that is told.</summary>
    [Theory]
    [InlineData(2.5, 0.5, 8, 30)]
    [InlineData(9, 0.45, 8, 30)]
    [InlineData(14, 0.72, 5, 6)]
    [InlineData(20, 0.35, 0, 100)]
    public void TheDistancesAreThoseToTheNearestPieceOfTheEdge(double grain, double level, int margin, double farthest)
    {
        var (near, far, waters) = (0, 0, 0);
        for (var seed = 1; seed <= 4; seed++)
        {
            float[] values = [.. Enumerable.Range(0, Side * Side).Select(i => (float)(ContinentPainting.Noise(i % Side / grain, i / Side / grain, seed) - level))];
            var numbers = Waters(values);
            var lines = new ShoreLines(Side, values, numbers);
            var pieces = Pieces(values, numbers);
            Assert.Equal(pieces.Select(p => p.Water).Distinct().Order(), lines.Waters);
            // (Not a whole number of the blocks the pieces are looked up by.)
            const int Size = 43;
            foreach (var water in lines.Waters)
            {
                waters++;
                var distances = lines.Distances(water, margin, Size, farthest);
                var own = pieces.Where(p => p.Water == water).ToArray();
                for (var i = 0; i < distances.Length; i += waters % 3 + 1)
                {
                    var slow = Math.Min(farthest, own.Min(p => Away(margin + i % Size, margin + i / Size, p)));
                    Assert.True(Math.Abs(distances[i] - slow) < 1e-4, $"water {water} of seed {seed}, {i % Size}, {i / Size}: {distances[i]}, not {slow}");
                    (near, far) = (near + (slow < farthest ? 1 : 0), far + (slow < farthest ? 0 : 1));
                }
            }
        }
        Assert.True(near > 2000 && waters >= 4 && (far > 500 || farthest > 50), $"{near} distances to {waters} waters, {far} too far");
    }
}
