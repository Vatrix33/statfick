namespace Statventure.Game.Data.World.Weather;

/// <summary>
/// The weather of a world (GM4 step A3; Docs/Game/World.md, "The weather" and "How it works", A3): what it is at any place
/// and minute, where the fronts are and how it slows travel, each a function of the save's seed and the clock alone
/// (WX2, GM4-P10). Fronts form from the regions' climates, drift with the wind and ease as they age and pass (WX8, WX9).
/// <para>
/// Only sums, products, quotients, square roots and whole-number hashes: the same bits on every machine. The fronts of the
/// last stretches asked for are kept, which changes no answer; every member can be used from any thread.
/// </para>
/// </summary>
public sealed partial class WeatherRules
{
    /// <summary>Climates blend this far over a border, in kilometres (GM4-P26).</summary>
    public const double DefaultBlend = 30;

    const double MinutesPerHour = 60;
    const double MinutesPerDay = 1440;

    readonly IWeatherWorld _world;
    readonly WeatherKind[] _kinds;
    readonly Dictionary<string, int> _index;
    readonly WeatherSteps _steps;
    readonly Region[] _regions;
    readonly double[] _heights;
    readonly double _blend;

    /// <summary>The rules for <paramref name="kinds"/> over <paramref name="world"/>, climates blending <paramref name="blendKilometres"/> over a border (0: not at all).</summary>
    /// <exception cref="ArgumentException">The kinds or a climate can't be used; the message says each reason (<see cref="WeatherChecks.Problems"/>).</exception>
    public WeatherRules(IWeatherWorld world, IReadOnlyList<WeatherKind> kinds, double blendKilometres = DefaultBlend)
    {
        var problems = WeatherChecks.Problems(world, kinds);
        if (problems.Count > 0)
            throw new ArgumentException(string.Join("\n", problems));
        if (!(blendKilometres >= 0) || !double.IsFinite(blendKilometres))
            throw new ArgumentOutOfRangeException(nameof(blendKilometres));
        _world = world;
        _kinds = [.. kinds];
        _index = _kinds.Index().ToDictionary(kind => kind.Item.Id, kind => kind.Index);
        _steps = new(_kinds, _index);
        _heights = [.. _kinds.SelectMany(kind => kind.Freezes).Select(freeze => freeze.FromHeight).Distinct().Order()];
        _blend = blendKilometres * world.UnitsPerKilometre;
        _regions = [.. world.Regions.Select(region => new Region(this, region))];
        _longestLife = _regions.SelectMany(region => region.Fronts).Select(front => front.Shape.MaxHours * MinutesPerHour).DefaultIfEmpty(0).Max();
    }

    /// <summary>The clear sky's kind.</summary>
    public WeatherKind Clear => _kinds[_steps.Root];

    /// <summary>
    /// The weather at a place (continent units) and minute: what someone set there (the last one given holds), else the
    /// region's, blended with its neighbours' near a border. Something set of a kind that isn't there (its mod is gone from
    /// the save's game) counts for nothing.
    /// </summary>
    public WeatherNow WeatherAt(ulong seed, double x, double y, double minute, IReadOnlyList<WeatherOverride>? overrides = null)
    {
        Known(minute);
        if (overrides is not null)
            for (var i = overrides.Count - 1; i >= 0; i--)
            {
                var set = overrides[i];
                if (_index.TryGetValue(set.Kind, out var kind) && minute >= set.FromMinute && minute < set.ToMinute && Reach(set.Place, x, y) <= 1)
                    return new(_kinds[kind], kind == _steps.Root ? 0 : 1, WeatherSource.Override);
            }
        var point = PointAt(seed, x, y, minute, out var source);
        return new(_kinds[_steps.Shown(point)], _steps.Intensity(point), source);
    }

    /// <summary>The speed under a kind of weather as a share of the usual one (WX5, WX14).</summary>
    public static double Slowdown(WeatherKind kind, bool onRoad) => onRoad ? kind.RoadSpeed : kind.OffRoadSpeed;

    /// <summary>The speed the weather leaves a traveller at a place and minute, as a share of the usual one (GM4-P11).</summary>
    public double SlowdownAt(ulong seed, double x, double y, double minute, bool onRoad, IReadOnlyList<WeatherOverride>? overrides = null)
        => Slowdown(WeatherAt(seed, x, y, minute, overrides).Kind, onRoad);

    /// <summary>A place's distance from a circle's middle as a share of its radius.</summary>
    double Reach(WeatherPlace place, double x, double y)
    {
        var dx = x - place.X;
        var dy = y - place.Y;
        return Math.Sqrt(dx * dx + dy * dy) / (place.Radius * _world.UnitsPerKilometre);
    }

    static void Known(double minute)
    {
        // Past 10⁹ minutes the save holds the clock (World.md, "The save"); the hashes take any minute a double holds exactly.
        if (!(Math.Abs(minute) <= 1L << 40))
            throw new ArgumentOutOfRangeException(nameof(minute), minute, "the minute isn't on the clock");
    }

    static double Clamp01(double value) => Math.Max(0, Math.Min(1, value));

    /// <summary>
    /// How far into the hours from <paramref name="from"/> to <paramref name="to"/> (past midnight when they end earlier
    /// than they begin) a minute lies, in minutes; negative outside them.
    /// </summary>
    static double Into(double minute, double from, double to)
    {
        var into = Wrap(minute - from * MinutesPerHour);
        return into < Wrap((to - from) * MinutesPerHour) ? into : -1;
    }

    static double Wrap(double minutes) => minutes - Math.Floor(minutes / MinutesPerDay) * MinutesPerDay;
}
