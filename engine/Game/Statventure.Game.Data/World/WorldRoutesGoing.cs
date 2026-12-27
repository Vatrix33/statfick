namespace Statventure.Game.Data.World;

/// <summary>A traveller as the search needs them: how long each ground takes, and the minutes of the roads' lines once they were asked for.</summary>
sealed class WorldRoutesGoing
{
    readonly Continent _continent;
    readonly WorldRoutesNet _net;
    readonly double[] _lines;

    public WorldRoutesGoing(Continent continent, WorldRoutesNet net, TravelBonus bonus, IReadOnlySet<string>? classes)
    {
        (_continent, _net, Bonus, Classes) = (continent, net, bonus, classes);
        Pace = [.. net.Grounds.Select(g => WorldRoute.MinutesOf(1, continent.Record.UnitsPerKm, ContinentRegion.SpeedOn(g.Terrain, g.Speed, bonus, continent.Record)))];
        Least = Pace.Min();
        _lines = new double[net.Lines.Length];
        Array.Fill(_lines, double.NaN);
    }

    public TravelBonus Bonus { get; }
    public IReadOnlySet<string>? Classes { get; }

    /// <summary>Minutes a unit on each of the net's grounds.</summary>
    public double[] Pace { get; }

    /// <summary>The least of them.</summary>
    public double Least { get; }

    /// <summary>The minutes along one of the net's lines, by its number, from the road's point it belongs to; infinite where the traveller can't pass.</summary>
    public double Line(int from, int line)
    {
        ref var minutes = ref _lines[line];
        if (double.IsNaN(minutes))
            minutes = Minutes(_net.Points[from], _net.Points[_net.Lines[line]], null);
        return minutes;
    }

    /// <summary>
    /// The minutes along a straight line; infinite where it goes over ground the traveller can't pass, over a region they may not cross,
    /// or takes <paramref name="limit"/> minutes or more (the old <c>continentTravelMinutes</c>).
    /// </summary>
    public double Minutes(WorldPoint a, WorldPoint b, bool[]? regions, double limit = double.PositiveInfinity)
    {
        var minutes = 0.0;
        var perKm = _continent.Record.UnitsPerKm;
        var pieces = new WorldRoute.Pieces(a, b);
        while (pieces.Next(out var middle, out var length))
        {
            var ground = _continent.GroundAt(middle, Bonus, Classes);
            if (!WorldRoute.Passes(ground, Bonus) || regions != null && !regions[ground.Region.Index])
                return double.PositiveInfinity;
            minutes += WorldRoute.MinutesOf(length, perKm, ground.Speed);
            if (minutes >= limit)
                return double.PositiveInfinity;
        }
        return minutes;
    }

    /// <summary>Whether the traveller can go straight from one point to another.</summary>
    public bool Passes(WorldPoint a, WorldPoint b, bool[]? regions) => Minutes(a, b, regions) < double.PositiveInfinity;

    /// <summary>The minutes of a whole way, infinite where the traveller can't pass; along the roads they may cross any region.</summary>
    public double Minutes(WorldPoint start, WorldRoutesLines way, bool[]? regions)
    {
        var minutes = 0.0;
        for (var i = 0; i < way.Points.Count; i++)
        {
            minutes += Minutes(start, way.Points[i], way.Road[i] ? null : regions);
            start = way.Points[i];
        }
        return minutes;
    }
}
