namespace Statventure.Game.Data.World.Weather;

// The borders between climates (GM4-P26).
public sealed partial class WeatherRules
{
    /// <summary>
    /// The answer for a place, blended over the borders within <see cref="BorderReach"/>. Each region near gives its own answer for the
    /// same place. Their mean, each counting the less the farther it is, changes without a jump over every border and corner; the
    /// home region's answer is moved towards it only until it lies within half a step. So the two sides of a border are never more than a
    /// step apart, two answers a step apart or less are left as they are, and nothing changes past the reach. A region with a fixed rule
    /// keeps its own answer to its very edge, and its neighbours come up to within a step of it.
    /// </summary>
    WeatherSpot Blend(in Question asked, ReadOnlySpan<Over> fronts, Span<Contender> contenders)
    {
        var own = Sky(asked, asked.Home, fronts, contenders);
        if (_climates[asked.Home].Rule is not null)
            return own;
        var mean = own;
        double counted = 0;
        var ruled = false;
        var alone = true;
        foreach (var region in _byId)
        {
            var near = Nearness(asked, region);
            if (near <= 0)
                continue;
            if (_climates[region].Rule is not null)
            {
                ruled = true;
                continue;
            }
            alone &= region == asked.Home;
            var answer = region == asked.Home ? own : Sky(asked, region, fronts, contenders);
            counted += near;
            mean = counted == near ? answer : _steps.Toward(mean, answer, _steps.Distance(mean, answer) * (near / counted));
        }
        var spot = own;
        if (!alone && _steps.Distance(own, mean) is var way && way > 0.5)
            spot = _steps.Toward(own, mean, way - 0.5);
        if (ruled)
            foreach (var region in _byId)
            {
                if (_climates[region].Rule is null || Nearness(asked, region) is var near && near <= 0)
                    continue;
                var edge = Sky(asked, region, fronts, contenders);
                var apart = _steps.Distance(spot, edge);
                if (apart > 1)
                    spot = _steps.Toward(spot, edge, (apart - 1) * near);
            }
        return spot;
    }

    /// <summary>How much a region counts at a place: 1 in it and at its border, nothing from the reach on.</summary>
    double Nearness(in Question asked, int region) =>
        region == asked.Home ? 1 : 1 - Math.Max(0, _world.DistanceTo(region, asked.Home, asked.Place)) / BorderReach;
}
