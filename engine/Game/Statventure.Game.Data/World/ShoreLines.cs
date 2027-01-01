namespace Statventure.Game.Data.World;

/// <summary>
/// The waters' edges in a square of samples and how far each sample is from them (GM4 step B5). Between two samples the edge lies
/// where the value, above 0 on land, goes through 0; within four samples it runs straight between two such places. The
/// distances are exact, from the edge of each water by itself, so what lies past the square changes none that is nearer than
/// the square's rim.
/// </summary>
sealed class ShoreLines
{
    /// <summary>A side of the blocks of samples that share the edge's pieces they are measured to.</summary>
    const int Block = 8;

    readonly record struct Piece(float X0, float Y0, float X1, float Y1);

    readonly SortedDictionary<int, List<Piece>> _of = [];

    /// <summary>The waters with an edge in the square, by number.</summary>
    public IEnumerable<int> Waters => _of.Keys;

    /// <param name="side">How many samples the square has each way.</param>
    /// <param name="values">Each sample's value, above 0 on land.</param>
    /// <param name="waters">Each sample's water by number; anything on land.</param>
    public ShoreLines(int side, ReadOnlySpan<float> values, ReadOnlySpan<int> waters)
    {
        Span<(float X, float Y)> ends = stackalloc (float, float)[4];
        for (var row = 0; row < side - 1; row++)
            for (var column = 0; column < side - 1; column++)
            {
                int a = row * side + column, b = a + 1, c = a + side, d = c + 1;
                float va = values[a], vb = values[b], vc = values[c], vd = values[d];
                bool la = va > 0, lb = vb > 0, lc = vc > 0, ld = vd > 0;
                if (la == lb && la == lc && la == ld)
                    continue;
                var count = 0;
                // Round the four: with land at two corners across from each other, each is cut off by itself (their waters are one).
                if (la != lb) ends[count++] = (column + va / (va - vb), row);
                if (lb != ld) ends[count++] = (column + 1, row + vb / (vb - vd));
                if (lc != ld) ends[count++] = (column + vc / (vc - vd), row + 1);
                if (la != lc) ends[count++] = (column, row + va / (va - vc));
                var water = waters[!la ? a : !lb ? b : !lc ? c : d];
                if (!_of.TryGetValue(water, out var pieces))
                    _of.Add(water, pieces = []);
                if (count == 2)
                    pieces.Add(new(ends[0].X, ends[0].Y, ends[1].X, ends[1].Y));
                else if (lb)
                {
                    pieces.Add(new(ends[0].X, ends[0].Y, ends[1].X, ends[1].Y));
                    pieces.Add(new(ends[2].X, ends[2].Y, ends[3].X, ends[3].Y));
                }
                else
                {
                    pieces.Add(new(ends[3].X, ends[3].Y, ends[0].X, ends[0].Y));
                    pieces.Add(new(ends[1].X, ends[1].Y, ends[2].X, ends[2].Y));
                }
            }
    }

    /// <summary>
    /// How far the samples of the square's middle are from a water's edge, in samples: row by row, <paramref name="size"/> each way from
    /// (<paramref name="margin"/>, <paramref name="margin"/>); <paramref name="farthest"/> where it is as far or farther.
    /// </summary>
    public float[] Distances(int water, int margin, int size, double farthest)
    {
        var distances = new float[size * size];
        Array.Fill(distances, (float)farthest);
        var pieces = _of[water].ToArray();
        var away = new double[pieces.Length];
        var near = new List<Piece>();
        for (var top = 0; top < size; top += Block)
            for (var left = 0; left < size; left += Block)
            {
                // A block's samples are at most `round` from its middle, so none has a nearest piece farther from the middle than the middle's own and twice that.
                const double middle = (Block - 1) / 2.0;
                var round = middle * Math.Sqrt(2);
                double x = margin + left + middle, y = margin + top + middle, nearest = farthest + round;
                for (var i = 0; i < pieces.Length; i++)
                {
                    away[i] = Math.Sqrt(Squared(pieces[i], x, y));
                    nearest = Math.Min(nearest, away[i] + 2 * round);
                }
                near.Clear();
                for (var i = 0; i < pieces.Length; i++)
                    if (away[i] <= nearest)
                        near.Add(pieces[i]);
                if (near.Count == 0)
                    continue;
                for (var row = top; row < Math.Min(size, top + Block); row++)
                    for (var column = left; column < Math.Min(size, left + Block); column++)
                    {
                        var least = farthest * farthest;
                        foreach (var piece in near)
                            least = Math.Min(least, Squared(piece, margin + column, margin + row));
                        distances[row * size + column] = (float)Math.Sqrt(least);
                    }
            }
        return distances;
    }

    static double Squared(in Piece piece, double x, double y)
    {
        double dx = piece.X1 - piece.X0, dy = piece.Y1 - piece.Y0, length = dx * dx + dy * dy;
        var along = length > 0 ? Math.Clamp(((x - piece.X0) * dx + (y - piece.Y0) * dy) / length, 0, 1) : 0;
        double ex = x - piece.X0 - dx * along, ey = y - piece.Y0 - dy * along;
        return ex * ex + ey * ey;
    }
}
