namespace Statventure.Game.Data.World.Weather;

// The borders between climates (GM4-P26).
public sealed partial class WeatherRules
{
    /// <summary>
    /// The answer for a place, blended over the borders within <see cref="BorderReach"/>. Each region near gives its own answer for the
    /// same place; the place has their mean along the easing, each counting the less the farther it is, so nothing changes at once
    /// over a border or a corner, and nothing at all past the reach. A region with a fixed rule keeps its own answer to its very edge: its open
    /// neighbours come up to it, and only others with a rule count beside it.
    /// </summary>
    WeatherSpot Blend(in Question asked, ReadOnlySpan<Over> fronts, Span<WeatherSpot> contenders)
    {
        var ruled = Mean(asked, true, fronts, contenders, out var nearest);
        if (nearest == 1)
            return ruled;
        var open = Mean(asked, false, fronts, contenders, out _);
        return nearest == 0 ? open : _steps.Toward(open, ruled, _steps.Distance(open, ruled) * nearest);
    }

    /// <summary>
    /// The mean of the regions near with a fixed rule or of those without, and how near the nearest of them is. Each counts by the third power of
    /// its nearness: between two weathers of different chains lies the step where they part, and else that would fill most of the reach.
    /// </summary>
    WeatherSpot Mean(in Question asked, bool ruled, ReadOnlySpan<Over> fronts, Span<WeatherSpot> contenders, out double nearest)
    {
        var mean = new WeatherSpot(_steps.Clear, 0, WeatherCause.None);
        double counted = 0;
        nearest = 0;
        foreach (var region in _byId)
        {
            if (_climates[region].Rule is not null != ruled || Nearness(asked, region) is var near && near <= 0)
                continue;
            nearest = Math.Max(nearest, near);
            var counts = near * near * near;
            counted += counts;
            var answer = Sky(asked, region, fronts, contenders);
            mean = _steps.Toward(mean, answer, _steps.Distance(mean, answer) * (counts / counted));
        }
        return mean;
    }

    /// <summary>How near a region is to a place: 1 in it and at its border, 0 from the reach on.</summary>
    double Nearness(in Question asked, int region) =>
        region == asked.Home ? 1 : 1 - Math.Max(0, _world.DistanceTo(region, asked.Home, asked.Place)) / BorderReach;
}
