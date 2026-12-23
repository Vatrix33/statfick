namespace Statventure.Game.Data.World.Weather;

/// <summary>
/// The weather's rules (GM4 step A3; Docs/Game/World.md, "The weather"): the weather at a place and minute is worked out from the save's
/// seed alone, never stepped, so it is the same after a reload, in any order of questions and for any minute ahead. Fronts drift with the
/// wind and ease; standing weather wanders; spells come and go; borders blend. What the seasons change follows the minute a front or a
/// spell begins at, and stays with it for its life. No kind of weather, no region and no season is named here.
/// Safe to ask from several threads; a question makes no garbage once the fronts of its stretch of time are known.
/// Only arithmetic every machine does alike: sums, products, quotients, square roots, rounding to whole numbers and hashes.
/// </summary>
public sealed partial class WeatherRules
{
    /// <summary>How far to either side of a border the two climates blend, in km (GM4-P26).</summary>
    public const double BorderReach = 30;

    const double MinutesPerDay = 1440, MinutesPer30Days = 30 * MinutesPerDay;

    /// <summary>The parts of its life a front or a spell gathers in, and from which on it fades.</summary>
    const double Gathered = 0.2, Fading = 0.4;

    /// <summary>The longest the clock runs, with room: past it a double no longer holds a minute's small parts.</summary>
    const double LastMinute = 1e10;

    readonly WeatherSteps _steps;
    readonly IWeatherWorld _world;
    readonly double[] _snowLines;
    readonly WeatherRegion[] _regions;
    readonly Climate[] _climates;
    readonly int[] _byId;
    readonly double _unitsPerKm;
    readonly int _mostSpells;

    /// <param name="kinds">Every kind of weather there is, the clear sky among them.</param>
    /// <param name="clear">The clear sky's id.</param>
    /// <param name="seasons">The year's seasons in their order.</param>
    /// <param name="regions">The regions, in the order the world numbers them.</param>
    /// <param name="wind">The continent's wind, for the climates without one; null: their fronts stay where they are born.</param>
    /// <param name="unitsPerKm">The continent's units in a kilometre.</param>
    /// <exception cref="ArgumentException">A name stands for nothing, a front or a spell lacks a number it needs, or a climate's standing weather or rule isn't on one chain.</exception>
    public WeatherRules(IReadOnlyList<WeatherKind> kinds, string clear, IReadOnlyList<WeatherSeason> seasons, IReadOnlyList<WeatherRegion> regions, WeatherWind? wind, double unitsPerKm, IWeatherWorld world)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unitsPerKm);
        _steps = new(kinds, clear);
        Year = new(seasons);
        _snowLines = [.. seasons.Select(season => season.SnowLine)];
        _world = world;
        _unitsPerKm = unitsPerKm;
        _regions = [.. regions];
        _climates = [.. _regions.Select(region => new Climate(_steps, Year, region))];
        _byId = [.. Enumerable.Range(0, _regions.Length).OrderBy(i => _regions[i].Id, StringComparer.Ordinal)];
        _mostSpells = _climates.Select(climate => climate.Spells.Length).DefaultIfEmpty(0).Max();
        _heights = [.. kinds.Select(kind => kind.Heights.Select(height => (height.Above, _steps.Find(height.Becomes, $"what \"{kind.Id}\" becomes"))).ToArray())];
        _births = Births(wind);
        _longestLife = _births.Select(birth => birth.Span + birth.Form.LongestLife).DefaultIfEmpty(0).Max();
        _born = new Stretch<Front>?[Math.Max(64, 4 * ((int)Math.Min(_longestLife / StretchMinutes, 1e6) + 2))];
        _alive = new Stretch<Passing>?[64];
    }

    /// <summary>The year its climates follow: the date of a minute.</summary>
    public WeatherYear Year { get; }

    /// <summary>The clear sky.</summary>
    public WeatherKind Clear => _steps[_steps.Clear];

    /// <summary>The kinds a kind eases through, the lightest first and itself last.</summary>
    public IEnumerable<WeatherKind> Chain(WeatherKind kind)
    {
        var index = _steps.Find(kind.Id, "a chain");
        return Enumerable.Range(1, _steps.Depth(index)).Select(n => _steps[_steps.Step(index, n)]);
    }

    /// <summary>The factor on travel speed under a weather (GM4-P11).</summary>
    public static double Slowdown(WeatherKind kind, bool onRoad) => onRoad ? kind.RoadSpeed : kind.OffRoadSpeed;

    /// <summary>
    /// The weather at a place and minute of a save: the last override that covers it, else the region's own answer (<see cref="Sky"/>)
    /// blended over the borders near it, its fixed rule last.
    /// </summary>
    /// <param name="overrides">Weather laid over places (Control Weather, GM7); a later one covers an earlier one.</param>
    /// <exception cref="ArgumentOutOfRangeException">The minute isn't a number the clock can show.</exception>
    public WeatherAnswer WeatherAt(ulong seed, WeatherPoint place, double minute, ReadOnlySpan<WeatherOverride> overrides = default)
    {
        CheckMinute(minute);
        for (var i = overrides.Length - 1; i >= 0; i--)
        {
            ref readonly var laid = ref overrides[i];
            var reach = laid.Radius * _unitsPerKm;
            if (minute >= laid.FromMinute && minute < laid.UntilMinute && Square(place, laid.Middle) <= reach * reach)
                return new(laid.Kind, laid.Kind.Id == Clear.Id ? 0 : 1, WeatherCause.Override);
        }

        Span<Over> room = stackalloc Over[24];
        var over = new OverPlace(room);
        Collect(seed, place, minute, ref over);
        var most = over.Count + 1 + _mostSpells;
        Span<WeatherSpot> contenders = most <= 32 ? stackalloc WeatherSpot[most] : new WeatherSpot[most];

        var asked = new Question(seed, place, minute, _world.RegionAt(place));
        var spot = Blend(asked, over.Fronts, contenders);
        var number = WeatherSteps.NumberAt(spot);
        return number == 0
            ? new(Clear, 0, WeatherCause.None)
            : new(_steps[_steps.Step(spot.Kind, number)], WeatherSteps.IntensityAt(spot, number), spot.Cause);
    }

    static void CheckMinute(double minute)
    {
        if (!(Math.Abs(minute) <= LastMinute))
            throw new ArgumentOutOfRangeException(nameof(minute), minute, "the clock can't show this minute");
    }

    static double Square(WeatherPoint a, WeatherPoint b)
    {
        double x = a.X - b.X, y = a.Y - b.Y;
        return x * x + y * y;
    }

    /// <summary>From 0 to 1 without a corner at either end.</summary>
    internal static double Smooth(double part)
    {
        var t = Math.Clamp(part, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>How strong a front or a spell is at a part of its life: it gathers over the first fifth, holds, then fades to nothing.</summary>
    static double StrengthAt(double part) => Smooth(part / Gathered) * (1 - Smooth((part - Fading) / (1 - Fading)));

    /// <summary>The day a minute lies in, counted from <paramref name="start"/> minutes after midnight, and the minutes since.</summary>
    static double DayOf(double minute, double start, out double since)
    {
        var day = Math.Floor((minute - start) / MinutesPerDay);
        since = minute - start - day * MinutesPerDay;
        if (since < 0)
        {
            day--;
            since += MinutesPerDay;
        }
        return day;
    }

    /// <summary>What a question asks, and the region the place belongs to.</summary>
    readonly record struct Question(ulong Seed, WeatherPoint Place, double Minute, int Home);
}
