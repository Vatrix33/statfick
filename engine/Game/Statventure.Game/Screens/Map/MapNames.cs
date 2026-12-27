using System.Runtime.CompilerServices;

namespace Statventure.Game.Screens.Map;

/// <summary>A box on the map, in px.</summary>
readonly record struct MapBox(double X0, double Y0, double X1, double Y1)
{
    /// <summary>The box of a name round a point, with a px beside it.</summary>
    public static MapBox Around(double x, double y, double wide, double high) => new(x - wide / 2 - 1, y - high / 2, x + wide / 2 + 1, y + high / 2);

    public bool Meets(MapBox other) => X0 < other.X1 && other.X0 < X1 && Y0 < other.Y1 && other.Y0 < Y1;

    public bool Holds(MapBox other) => X0 <= other.X0 && Y0 <= other.Y0 && X1 >= other.X1 && Y1 >= other.Y1;

    public double Shares(MapBox other) => Meets(other) ? (Math.Min(X1, other.X1) - Math.Max(X0, other.X0)) * (Math.Min(Y1, other.Y1) - Math.Max(Y0, other.Y0)) : 0;
}

/// <summary>A place a name could stand in.</summary>
/// <param name="Box">The room it takes there.</param>
/// <param name="Cost">How much worse it is than the best one.</param>
/// <param name="X">How far it is from the name's usual place, in px.</param>
/// <param name="Y"><inheritdoc cref="X" path="/summary"/></param>
/// <param name="Line">Whether a region's name stands in one line there, not in two.</param>
readonly record struct MapSpot(MapBox Box, double Cost, double X = 0, double Y = 0, bool Line = false);

/// <summary>
/// Where the names go far out (GM4 step C2; GM4-61: the old map's cities had tiny names there, and the regions' lay over them). Over the whole continent a
/// region takes 73 × 48 px in the first window and its city stands in the middle, so names move aside until none lies on another.
/// </summary>
static class MapNames
{
    // A name that lies on another costs more than the farthest free place, and more each round.
    const double Clash = 30, Harder = 15, Area = 0.2;
    const int Rounds = 24;

    /// <summary>
    /// The spot of each name, by its number, -1 for one without room. Each name in turn takes the spot that is cheapest beside the others' until none moves
    /// any more; then those that still lie on an earlier one are left out.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static int[] Choose(IReadOnlyList<List<MapSpot>> names)
    {
        var chosen = new int[names.Count];
        for (var i = 0; i < chosen.Length; i++)
        {
            chosen[i] = -1;
            for (var k = 0; k < names[i].Count; k++)
                if (chosen[i] < 0 || names[i][k].Cost < names[i][chosen[i]].Cost)
                    chosen[i] = k;
        }
        for (var round = 0; round < Rounds; round++)
        {
            var moved = false;
            for (var i = 0; i < names.Count; i++)
            {
                var best = chosen[i];
                var least = double.PositiveInfinity;
                for (var k = 0; k < names[i].Count; k++)
                {
                    var spot = names[i][k];
                    var cost = spot.Cost;
                    for (var j = 0; j < names.Count && cost < least; j++)
                        if (j != i && chosen[j] >= 0 && names[j][chosen[j]].Box is var other && spot.Box.Meets(other))
                            cost += Clash + Harder * round + Area * spot.Box.Shares(other);
                    if (cost < least)
                        (best, least) = (k, cost);
                }
                moved |= best != chosen[i];
                chosen[i] = best;
            }
            if (!moved)
                break;
        }
        for (var i = 0; i < names.Count; i++)
            if (chosen[i] >= 0 && Enumerable.Range(0, i).Any(j => chosen[j] >= 0 && names[j][chosen[j]].Box.Meets(names[i][chosen[i]].Box)))
                chosen[i] = -1;
        return chosen;
    }
}
