using Statventure.Audio;

namespace Statventure.Game.Data.World;

/// <summary>
/// A boat's way over the water between two harbours (the old <c>seaPath</c>, map.js 1041): the straight line, or the first gentle curve off
/// it that stays on water but for the harbours' own shores; the straight line again where none does.
/// </summary>
public readonly record struct SeaWay(WorldPoint From, WorldPoint To, double Bend)
{
    static readonly double[] Bends = [0, 0.12, -0.12, 0.24, -0.24, 0.36, -0.36];

    /// <summary>The way between two points of the continent.</summary>
    public static SeaWay Between(Continent continent, WorldPoint from, WorldPoint to)
    {
        foreach (var bend in Bends)
        {
            var way = new SeaWay(from, to, bend);
            var wet = true;
            for (var t = 0.06; t <= 0.94 && wet; t += 0.01)
                wet = continent.LandAt(way.At(t)) < 0;
            if (wet)
                return way;
        }
        return new(from, to, 0);
    }

    /// <summary>The place a share of the way along, 0 to 1.</summary>
    public WorldPoint At(double t)
    {
        double dx = To.X - From.X, dy = To.Y - From.Y, length = JsMath.Hypot(dx, dy) is var l and > 0 ? l : 1;
        var off = 4 * t * (1 - t) * Bend * length;
        return new(From.X + dx * t + -dy / length * off, From.Y + dy * t + dx / length * off);
    }
}
