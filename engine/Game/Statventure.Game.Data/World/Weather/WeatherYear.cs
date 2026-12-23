namespace Statventure.Game.Data.World.Weather;

/// <summary>The season of a minute by its place in the year, and how much of a neighbour it has: nothing, and up to a half at the turn between them.</summary>
public readonly record struct SeasonMix(int Season, int Other, double Part)
{
    /// <summary>What it makes of one number a season.</summary>
    public double Of(ReadOnlySpan<double> numbers) => numbers[Season] + (numbers[Other] - numbers[Season]) * Part;
}

/// <summary>A day in the year: the season, its day from 1 on, the year from 1 on.</summary>
public readonly record struct WeatherDate(WeatherSeason Season, int Day, long Year);

/// <summary>
/// The year (GM4-55, GM4-57): the seasons in their order, over and over from the clock's minute 0, when a new hero's first spring begins.
/// The date is worked out from the minute alone, so nothing of it is saved. What a climate counts by season goes over from one season
/// to the next around the turn (<see cref="MixAt"/>).
/// </summary>
public sealed class WeatherYear
{
    /// <summary>The part of the shorter of two seasons in which their numbers mix, half of it on either side of the turn: 10 of 30 days.</summary>
    const double Mixing = 1 / 3.0;

    const double MinutesPerDay = 1440;

    readonly WeatherSeason[] _seasons;
    readonly double[] _begins;

    /// <exception cref="ArgumentException">There is none, one has no day, or two have the same id.</exception>
    public WeatherYear(IReadOnlyList<WeatherSeason> seasons)
    {
        _seasons = [.. seasons];
        if (_seasons.Length == 0)
            throw new ArgumentException("a year needs a season");
        _begins = new double[_seasons.Length + 1];
        for (var i = 0; i < _seasons.Length; i++)
        {
            if (_seasons[i].Days < 1)
                throw new ArgumentException($"the season \"{_seasons[i].Id}\" needs a day");
            if (_seasons.Take(i).Any(other => other.Id == _seasons[i].Id))
                throw new ArgumentException($"two seasons are called \"{_seasons[i].Id}\"");
            _begins[i + 1] = _begins[i] + _seasons[i].Days;
        }
    }

    public IReadOnlyList<WeatherSeason> Seasons => _seasons;

    /// <summary>The days in a year.</summary>
    public int Days => (int)_begins[^1];

    public WeatherDate DateAt(double minute)
    {
        var season = At(minute, out var day, out var year);
        return new(_seasons[season], (int)Math.Floor(day - _begins[season]) + 1, (long)year + 1);
    }

    /// <summary>
    /// The seasons a minute's numbers come from: the season itself, but around a turn it and its neighbour, half and half at the turn.
    /// So no climate changes from one day to the next.
    /// </summary>
    public SeasonMix MixAt(double minute)
    {
        var season = At(minute, out var day, out _);
        var before = (season + _seasons.Length - 1) % _seasons.Length;
        var after = (season + 1) % _seasons.Length;
        double since = day - _begins[season], left = _begins[season + 1] - day;
        double first = Width(before, season), last = Width(season, after);
        if (since < first / 2)
            return new(season, before, WeatherRules.Smooth(0.5 - since / first));
        return left < last / 2 ? new(season, after, WeatherRules.Smooth(0.5 - left / last)) : new(season, season, 0);
    }

    double Width(int one, int other) => Math.Min(_seasons[one].Days, _seasons[other].Days) * Mixing;

    /// <summary>The season a minute lies in, how many days into the year and in which year, from 0.</summary>
    int At(double minute, out double day, out double year)
    {
        day = minute / MinutesPerDay;
        year = Math.Floor(day / _begins[^1]);
        day = Math.Clamp(day - year * _begins[^1], 0, Math.BitDecrement(_begins[^1]));
        var season = 0;
        while (day >= _begins[season + 1])
            season++;
        return season;
    }

    /// <summary>One number a season out of the year's and what single seasons have in its place.</summary>
    /// <exception cref="ArgumentException">There is no such season.</exception>
    internal double[] Numbers(double all, IEnumerable<KeyValuePair<string, double>> own, string where)
    {
        var numbers = new double[_seasons.Length];
        Array.Fill(numbers, all);
        foreach (var (id, number) in own)
            numbers[Find(id, where)] = number;
        return numbers;
    }

    int Find(string id, string where) => Array.FindIndex(_seasons, season => season.Id == id) is >= 0 and var i ? i : throw new ArgumentException($"{where}: there is no season \"{id}\"");
}
