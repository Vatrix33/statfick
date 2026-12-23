namespace Statventure.Game.Data.World.Weather;

/// <summary>
/// What the weather asks the world, from the regions' records alone: the straight borders between their maps' rectangles (GM4-P15), how
/// high they climb and their zones. A place at sea counts to the nearest region and its zone there, as the land's own rules (GM4
/// step B1) aren't asked.
/// </summary>
public sealed class WeatherWorld : IWeatherWorld
{
    readonly WorldRegion[] _regions;
    readonly WorldBox[] _boxes;
    readonly WorldPoint[][][] _rivers;
    readonly double _scale, _unitsPerKm;

    public WeatherWorld(WorldTables world)
    {
        _scale = world.Continent!.Scale;
        _unitsPerKm = world.Continent.UnitsPerKm;
        _regions = [.. world.Regions.Values];
        _boxes = [.. _regions.Select(region => WorldBox.Of(region, _scale))];
        _rivers = [.. _regions.Select(region => region.Rivers.Select(river => river.Points().ToArray()).ToArray())];
    }

    /// <summary>The nearest region, the first in their order where two are as near.</summary>
    public int RegionAt(WeatherPoint place)
    {
        var (best, nearest) = (0, double.PositiveInfinity);
        for (var i = 0; i < _boxes.Length; i++)
            if (_boxes[i].DistanceTo(place.X, place.Y) is var distance && distance < nearest)
                (best, nearest) = (i, distance);
        return best;
    }

    /// <summary>
    /// The way to the line halfway between two maps: half of how much farther the other's map is than the place's own, the depth inside a map
    /// counted as negative. It goes to 0 at the common border without a jump.
    /// </summary>
    public double DistanceTo(int region, int home, WeatherPoint place)
    {
        double own = _boxes[home].DistanceTo(place.X, place.Y), its = _boxes[region].DistanceTo(place.X, place.Y);
        return Math.Max(0, (its - Inside(_boxes[region], place) - own + Inside(_boxes[home], place)) / 2) / _unitsPerKm;
    }

    /// <summary>How deep inside a map a place lies, 0 outside.</summary>
    static double Inside(WorldBox box, WeatherPoint place) =>
        Math.Max(0, Math.Min(Math.Min(place.X - box.X0, box.X1 - place.X), Math.Min(place.Y - box.Y0, box.Y1 - place.Y)));

    /// <summary>The climb evenly from the region's southern edge to its northern one, eased at the foot and at the top of the whole climb (GM4-P12).</summary>
    public double HeightAt(int region, WeatherPoint place)
    {
        if (_regions[region].Climb is not { } climb)
            return 0;
        var box = _boxes[region];
        return WeatherRules.Smooth(climb.South + (climb.North - climb.South) * (box.Y1 - place.Y) / (box.Y1 - box.Y0));
    }

    /// <summary>The first of the region's zones that holds a place has it, as on the map; but on one of its lakes there is none.</summary>
    public double InsideZone(int region, string zone, WeatherPoint place)
    {
        var record = _regions[region];
        var local = new WorldPoint(Math.Clamp((place.X - record.Origin.X) / _scale, 0, record.Width), Math.Clamp((place.Y - record.Origin.Y) / _scale, 0, record.Height));
        // how far it is from what others take: the water but for its islands, and every zone before
        var free = double.PositiveInfinity;
        foreach (var lake in record.Lakes)
        {
            var water = Inside(local, lake.At, lake.Rx, lake.Ry);
            foreach (var island in lake.Islands)
                water = Math.Min(water, -Inside(local, island.At, island.Rx, island.Ry));
            free = Math.Min(free, -water);
        }
        foreach (var other in record.Zones)
        {
            var inside = other.Shapes.Count == 0 ? double.PositiveInfinity : double.NegativeInfinity;
            foreach (var shape in other.Shapes)
                inside = Math.Max(inside, Inside(region, shape, local));
            if (other.Id == zone)
                return Math.Min(inside, free) * _scale / _unitsPerKm;
            free = Math.Min(free, -inside);
        }
        return double.NegativeInfinity;
    }

    /// <summary>How deep a point lies in a shape, negative outside it.</summary>
    double Inside(int region, WorldShape shape, WorldPoint point)
    {
        switch (shape)
        {
            case WorldShape.Ellipse oval:
                return Inside(point, oval.At, oval.Rx, oval.Ry);
            case WorldShape.Box box:
                return Math.Min(Math.Min(point.X - (box.Left ?? double.NegativeInfinity), (box.Right ?? double.PositiveInfinity) - point.X),
                    Math.Min(point.Y - (box.Top ?? double.NegativeInfinity), (box.Bottom ?? double.PositiveInfinity) - point.Y));
            default:
                var way = double.PositiveInfinity;
                foreach (var river in _rivers[region])
                    way = Math.Min(way, WorldFooting.Distance(river, point));
                return _regions[region].RiverReach - way;
        }
    }

    /// <summary>How deep a point lies in an oval, measured on its shorter half: a little less than the way to its edge.</summary>
    static double Inside(WorldPoint point, WorldPoint at, double rx, double ry)
    {
        double dx = (point.X - at.X) / rx, dy = (point.Y - at.Y) / ry;
        return (1 - Math.Sqrt(dx * dx + dy * dy)) * Math.Min(rx, ry);
    }
}
