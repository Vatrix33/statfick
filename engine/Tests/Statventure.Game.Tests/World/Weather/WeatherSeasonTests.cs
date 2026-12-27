using Statventure.Game.Data.World.Weather;
using static Statventure.Game.Tests.World.Weather.WeatherTestWorld;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>What the seasons change in the weather (GM4-55): how much of it is born, and the snow line, both by the minute it begins at.</summary>
public class WeatherSeasonTests
{
    const ulong Seed = 5;
    const double Day = 1440, Hour = 60;

    static readonly WeatherPoint Middle = new(800, 500);

    /// <summary>Two seasons of 30 days.</summary>
    static readonly WeatherSeason[] Halves = [new("warm", 30, 0.35), new("cold", 30, -0.15)];

    /// <summary>The fronts born in so many days, once each.</summary>
    static List<WeatherFront> Born(WeatherRules rules, double days)
    {
        var known = new Dictionary<(string, double), WeatherFront>();
        var now = new List<WeatherFront>();
        for (double minute = 0; minute < (days + 1) * Day; minute += 60)
        {
            rules.FrontsAt(Seed, minute, now);
            foreach (var front in now)
                known.TryAdd((front.Kind.Id, front.Born), front);
        }
        return [.. known.Values.Where(front => front.Born >= 0 && front.Born < days * Day)];
    }

    /// <summary>How much of the season "cold" a day of the year of two halves has: all of it from its fifth day to its twenty-fifth.</summary>
    static double Cold(double day)
    {
        var into = ((day - 30) % 60 + 60) % 60;
        var part = Math.Clamp(into < 45 ? into > 15 ? (35 - into) / 10 : (into + 5) / 10 : (into - 55) / 10, 0, 1);
        return part * part * (3 - 2 * part);
    }

    [Fact]
    public void ASeasonsNumberOfFrontsIsBornInItAndMixesWithTheNextOnes()
    {
        const int years = 60;
        // the clouds only in the cold, the wind the other way round, the sand all year as no season says otherwise
        var rules = Alone(new() { Fronts = Counts(("cloud", 9), ("wind", 60), ("sand", 30)), Seasons = By(("warm", Counts(("cloud", 0))), ("cold", Counts(("cloud", 90), ("wind", 0)))) }, seasons: Halves);
        var fronts = Born(rules, years * 60);
        foreach (var (kind, warm, cold) in new[] { ("cloud", 0, 90), ("wind", 60, 0), ("sand", 30, 30) })
        {
            var days = new int[60];
            foreach (var front in fronts.Where(front => front.Kind.Id == kind))
                days[(int)(front.Born / Day) % 60]++;
            // by pairs of days, against the number the season and its neighbour make there
            for (var day = 0; day < 60; day += 2)
            {
                var expected = Enumerable.Range(day * 4, 8).Sum(stretch => warm + (cold - warm) * Cold(stretch / 4.0)) * years / 120;
                Assert.InRange(days[day] + days[day + 1], expected - 4 * Math.Sqrt(expected), expected + 4 * Math.Sqrt(expected));
            }
        }
    }

    [Fact]
    public void ASourcesNumberFollowsTheSeasonToo()
    {
        const int years = 60;
        var rules = Alone(new() { Fronts = Counts(("haze", 0)), Sources = [new("haze", [new(Middle)], 5) { Seasons = Counts(("cold", 60)), From = 18, Until = 6 }] }, seasons: Halves);
        var days = Born(rules, years * 60).GroupBy(front => (int)(front.Born / Day + 0.25) % 60 / 10).ToDictionary(part => part.Key, part => part.Count());
        Assert.InRange(days[1], 60, 140);
        Assert.InRange(days[4], 1100, 1300);
        Assert.InRange(days[3], 900, 1200);
    }

    [Fact]
    public void AFrontKeepsTheSnowLineOfTheMinuteItWasBornAt()
    {
        // from 0 at y 1000 to 1 at y 0: rain below the kinds' 0.3 and the season's 0.35 or -0.15
        var rules = Alone(new() { Fronts = Counts(("cloud", 0), ("drizzle", 12), ("snow", 0)) }, "high", seasons: Halves);
        var now = new List<WeatherFront>();
        var (rain, snow, across) = (0, 0, 0);
        for (double minute = 0; minute < 900 * Day; minute += 97)
        {
            rules.FrontsAt(Seed, minute, now);
            if (now.Count != 1 || now[0].Reach(2) == 0)
                continue;
            var line = 0.3 + 0.35 - 0.5 * Cold(now[0].Born / Day);
            var today = 0.3 + 0.35 - 0.5 * Cold(minute / Day);
            foreach (var height in new[] { 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7 })
            {
                WeatherPoint place = new(now[0].Middle.X, 1000 - 1000 * height);
                if (Math.Abs(place.Y - now[0].Middle.Y) >= now[0].Reach(2) || Math.Abs(height - line) < 1e-6)
                    continue;
                var kind = rules.WeatherAt(Seed, place, minute).Kind.Id;
                Assert.Equal(height > line ? "snow" : "drizzle", kind);
                rain += kind == "drizzle" ? 1 : 0;
                snow += kind == "snow" ? 1 : 0;
                // where the minute's own line would have said the other
                across += height > line != height > today ? 1 : 0;
            }
        }
        Assert.True(rain > 300 && snow > 300 && across > 5, $"{rain} rain, {snow} snow, {across} by the line of the birth alone");
    }

    [Fact]
    public void StandingWeatherKeepsTheKindsOwnSnowLineAllYear()
    {
        var rules = Alone(new() { Fronts = Counts(("snow", 0)), Standing = new(Counts(("drizzle", 100))) }, "high", seasons: Halves);
        for (double minute = 0; minute < 120 * Day; minute += 500)
        {
            Assert.NotEqual("snow", At(701, minute));
            Assert.NotEqual("drizzle", At(699, minute));
        }
        // seen in both seasons on either side of the line
        foreach (var from in new[] { 5, 35 })
        {
            Assert.Contains(Enumerable.Range(0, 40), i => At(701, from * Day + i * 500) == "drizzle");
            Assert.Contains(Enumerable.Range(0, 40), i => At(699, from * Day + i * 500) == "snow");
        }

        string At(double y, double minute) => rules.WeatherAt(Seed, new(800, y), minute).Kind.Id;
    }

    [Fact]
    public void ASpellsNumberFollowsTheSeasonItBeginsIn()
    {
        const int years = 100;
        var rules = Alone(new()
        {
            Spells =
            [
                new("haze") { Per30Days = 9, Seasons = Counts(("cold", 24)), From = 22, Lasts = new(5, 5, 5) },
                new("gloom") { Per30Days = 12, Seasons = Counts(("warm", 0)), From = 12, Lasts = new(2, 2, 2) },
            ],
        }, seasons: Halves);
        var (haze, gloom) = (new int[60], new int[60]);
        for (var day = 0; day < years * 60; day++)
        {
            haze[day % 60] += rules.WeatherAt(Seed, Middle, day * Day + 24 * Hour).Kind.Id == "haze" ? 1 : 0;
            gloom[day % 60] += rules.WeatherAt(Seed, Middle, day * Day + 13 * Hour).Kind.Id == "gloom" ? 1 : 0;
        }
        for (var day = 0; day < 60; day += 3)
        {
            Near(haze, 9 + 15 * ((Cold(day + 22 / 24.0) + Cold(day + 1 + 22 / 24.0) + Cold(day + 2 + 22 / 24.0)) / 3));
            Near(gloom, 12 * ((Cold(day + 0.5) + Cold(day + 1.5) + Cold(day + 2.5)) / 3));

            void Near(int[] days, double count)
            {
                var expected = count / 30 * 3 * years;
                Assert.InRange(days[day] + days[day + 1] + days[day + 2], expected - 4 * Math.Sqrt(expected), expected + 4 * Math.Sqrt(expected));
            }
        }
    }

    [Fact]
    public void ASpellMostlyLastsAsLongAsUsual()
    {
        var rules = Alone(new() { Spells = [new("haze") { Per30Days = 30, From = 6, Lasts = new(2, 6, 20) }] });
        var lengths = new List<double>();
        for (var day = 0; day < 3000; day++)
        {
            double low = 0, high = 24;
            while (high - low > 0.01)
                (low, high) = rules.WeatherAt(Seed, Middle, day * Day + (6 + (low + high) / 2) * Hour).Kind.Id == "haze" ? ((low + high) / 2, high) : (low, (low + high) / 2);
            lengths.Add(low);
        }
        lengths.Sort();
        Assert.InRange(lengths[0], 1.98, 2.3);
        Assert.Equal(6 - 4 * 0.2929, lengths[750], 0.2);
        Assert.Equal(6, lengths[1500], 0.2);
        Assert.Equal(6 + 14 * 0.1272, lengths[2250], 0.2);
        Assert.InRange(lengths[^1], 18, 20);
    }

    [Fact]
    public void ASeasonAClimateDoesNotKnowKeepsTheYearsNumbers()
    {
        // a mod's fifth season: the seasons before it stay as they were, the climates' own numbers for the year hold in it
        var added = Rules(seasons: [.. Seasons, new("mist", 40, 0.1)]);
        var before = Rules();
        var world = new WeatherTestWorld(Regions);
        for (double minute = 7 * Day; minute < 100 * Day; minute += 311)
            foreach (var region in Regions)
                Assert.Equal(before.WeatherAt(Seed, world.At(region.Id, 0.4, 0.5), minute), added.WeatherAt(Seed, world.At(region.Id, 0.4, 0.5), minute));
        Assert.Equal("mist", added.Year.DateAt(120 * Day).Season.Id);
        var born = Born(Alone(new() { Fronts = Counts(("cloud", 30)), Seasons = By([.. Seasons.Select(season => (season.Id, (IReadOnlyDictionary<string, double>)Counts(("cloud", 0))))]) }, seasons: added.Year.Seasons), 3000);
        Assert.InRange(born.Count, 700, 850);
        Assert.All(born, front => Assert.InRange(front.Born / Day % 150, front.Born / Day % 150 < 10 ? 0 : 104, 150));
    }
}
