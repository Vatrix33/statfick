using System.Globalization;

namespace Statventure.Game.Data.World;

/// <summary>A day of the year (<see cref="WorldTime.DateOf"/>).</summary>
/// <param name="Year">The year, from 1.</param>
/// <param name="SeasonId">The season's id.</param>
/// <param name="Season">The season.</param>
/// <param name="Day">The day of the season, from 1.</param>
public readonly record struct WorldDate(int Year, string SeasonId, WorldSeason Season, int Day)
{
    /// <summary>The date as players read it (GM4-63): "Summer 12", from the second year on "Summer 12, Year 2".</summary>
    public override string ToString() =>
        Year == 1 ? string.Create(CultureInfo.InvariantCulture, $"{Season.Name} {Day}") : string.Create(CultureInfo.InvariantCulture, $"{Season.Name} {Day}, Year {Year}");
}

/// <summary>The times of day the light changes with (the old labels).</summary>
public enum WorldDayTime : byte { Night, Dawn, Daylight, Dusk }

/// <summary>The light of a minute (<see cref="WorldTime.LightOf"/>).</summary>
/// <param name="Time">The time of day.</param>
/// <param name="Darkness">How dark it is, from 0 to 0.66 at night.</param>
/// <param name="Warmth">How warm the light is, from 0 to 0.24 in the middle of dusk.</param>
public readonly record struct WorldLight(WorldDayTime Time, double Darkness, double Warmth);

/// <summary>
/// What follows from the hero's minute (GM4 step C1; the old <c>day</c>, <c>time</c>, <c>lighting</c> and <c>realTimeMinutes</c>): the day, the
/// clock, the light, what lies between two minutes, and with the seasons the date. None of it is ever saved. A minute that is no number counts as 0.
/// </summary>
public sealed class WorldTime
{
    /// <summary>The minutes of an hour and of a day.</summary>
    public const double Hour = 60, Day = 1440;

    /// <summary>How long goods last, in minutes: new ones come at 00:00 and 12:00 (GM6-3).</summary>
    public const double StockWindow = 720;

    readonly (string Id, WorldSeason Season)[] _seasons;
    readonly long _year;

    /// <param name="seasons">The seasons in their order (<see cref="WorldTables.Seasons"/>): together a year.</param>
    public WorldTime(IEnumerable<KeyValuePair<string, WorldSeason>> seasons)
    {
        _seasons = [.. seasons.Select(s => (s.Key, s.Value))];
        _year = _seasons.Sum(s => (long)s.Season.Days);
        if (_year <= 0)
            throw new ArgumentException("a year needs a season", nameof(seasons));
    }

    /// <summary>The date of a minute (GM4-55, GM4-57): the first day of the first season is day 1.</summary>
    public WorldDate DateOf(double minute)
    {
        var days = (long)DayOf(minute) - 1;
        var left = days % _year;
        var season = 0;
        for (; left >= _seasons[season].Season.Days; season++)
            left -= _seasons[season].Season.Days;
        return new((int)(days / _year) + 1, _seasons[season].Id, _seasons[season].Season, (int)left + 1);
    }

    /// <summary>The date and the time as players read them: "Summer 12 · 08:00", from the second year on "Summer 12, Year 2 · 08:00" (GM4-63).</summary>
    public string Text(double minute) => $"{DateOf(minute)} · {ClockOf(minute)}";

    /// <summary>The number of a minute's day, from 1 (the old <c>day</c>).</summary>
    public static double DayOf(double minute) => Math.Floor(Math.Max(0, Number(minute)) / Day) + 1;

    /// <summary>The time of day as players read it, "08:00" (the old <c>time</c>): the minute that has begun.</summary>
    public static string ClockOf(double minute)
    {
        var of = (int)InDay(Math.Floor(Number(minute)));
        return string.Create(CultureInfo.InvariantCulture, $"{of / 60:00}:{of % 60:00}");
    }

    /// <summary>The light of a minute (the old <c>lighting</c>): daylight from 06:00 to 18:00, dusk to 20:00, night to 05:00, dawn to 06:00.</summary>
    public static WorldLight LightOf(double minute)
    {
        const double night = 0.66;
        var hour = InDay(Number(minute)) / Hour;
        if (hour is >= 6 and < 18)
            return new(WorldDayTime.Daylight, 0, 0);
        if (hour is >= 18 and < 20)
        {
            var progress = (hour - 18) / 2;
            return new(WorldDayTime.Dusk, progress * night, Math.Sin(progress * Math.PI) * 0.24);
        }
        return hour is >= 5 and < 6 ? new(WorldDayTime.Dawn, (6 - hour) * night, 0.08) : new(WorldDayTime.Night, night, 0);
    }

    /// <summary>How many full hours are struck after a minute, up to a later one and on it.</summary>
    public static double HoursBetween(double from, double until) => Between(from, until, Hour);

    /// <summary>How many days begin after a minute, up to a later one and on it.</summary>
    public static double DaysBetween(double from, double until) => Between(from, until, Day);

    /// <summary>How often new goods come after a minute, up to a later one and on it.</summary>
    /// <param name="from">The minute.</param>
    /// <param name="until">The later one.</param>
    /// <param name="length">How long goods last, in minutes: counted from the first midnight.</param>
    public static double StockWindowsBetween(double from, double until, double length = StockWindow) => Between(from, until, length);

    /// <summary>
    /// The game's minutes in so many real seconds (the old <c>realTimeMinutes</c>): 36 a second while travelling, one in two seconds otherwise,
    /// times the speed time runs at (<see cref="WorldState.TimeSpeeds"/>; any other counts as 1).
    /// </summary>
    public static double MinutesIn(double seconds, double speed, bool travelling) =>
        Math.Max(0, Number(seconds)) * (WorldState.TimeSpeeds.Contains(speed) ? speed : 1) * (travelling ? 36 : 0.5);

    static double Between(double from, double until, double length) => Math.Max(0, Math.Floor(until / length) - Math.Floor(from / length));
    static double InDay(double minute) => (minute % Day + Day) % Day;
    static double Number(double value) => double.IsFinite(value) ? value : 0;
}
