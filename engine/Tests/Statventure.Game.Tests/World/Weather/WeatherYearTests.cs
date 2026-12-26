using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>The year (<see cref="WeatherYear"/>, GM4-55, GM4-57): the date from the minute alone, and how the seasons' numbers go over into each other.</summary>
public class WeatherYearTests
{
    const double Day = 1440;

    static WeatherYear Year(params int[] days) => new([.. days.Select((count, i) => new WeatherSeason($"season {i + 1}", count))]);

    [Fact]
    public void ANewHerosFirstMinuteIsTheFirstDayOfTheFirstSeason()
    {
        WeatherSeason spring = new("spring"), summer = new("summer", 30, 0.4), autumn = new("autumn"), winter = new("winter");
        var year = new WeatherYear([spring, summer, autumn, winter]);
        Assert.Equal(120, year.Days);
        Assert.Equal([spring, summer, autumn, winter], year.Seasons);
        foreach (var (minute, date) in new (double, WeatherDate)[]
            {
                (0, new(spring, 1, 1)), (Day - 0.01, new(spring, 1, 1)), (Day, new(spring, 2, 1)), (30 * Day - 0.01, new(spring, 30, 1)), (30 * Day, new(summer, 1, 1)),
                (75.5 * Day, new(autumn, 16, 1)), (120 * Day - 0.01, new(winter, 30, 1)), (120 * Day, new(spring, 1, 2)), (1230 * Day, new(summer, 1, 11)), (-0.01, new(winter, 30, 0)),
            })
            Assert.Equal(date, year.DateAt(minute));
    }

    [Fact]
    public void SeasonsMayBeOfAnyNumberAndLength()
    {
        var year = Year(1, 40, 7, 30, 2);
        Assert.Equal(80, year.Days);
        // walked day by day, beside the clock's far end too
        foreach (var start in new[] { 0, -160, 8000, 640000 })
            for (var day = 0; day < 240; day++)
            {
                var (left, season) = (day % 80, 0);
                for (; left >= year.Seasons[season].Days; season++)
                    left -= year.Seasons[season].Days;
                var date = year.DateAt((start + day + 0.5) * Day);
                Assert.Equal((year.Seasons[season], left + 1, start / 80 + day / 80 + 1), (date.Season, date.Day, date.Year));
                Assert.Equal(season, year.MixAt((start + day + 0.5) * Day).Season);
            }
    }

    [Fact]
    public void TheNumbersOfTwoSeasonsMixInTheFiveDaysOnEitherSideOfTheirTurn()
    {
        var year = Year(30, 30, 30, 30);
        double[] numbers = [10, 20, 40, 0];
        // half and half at the turn, the season's own from five days on, and between them without a corner
        foreach (var (day, number) in new[] { (0, 5), (2.5, 10 - 10 * 0.15625), (5, 10), (15, 10), (25, 10), (27.5, 10 + 10 * 0.15625), (30, 15), (32.5, 20 - 10 * 0.15625), (35, 20), (60, 30), (90, 20), (100, 0), (119.9999, 5), (120, 5) })
            Assert.Equal(number, year.MixAt(day * Day).Of(numbers), 1e-3);
        // never a jump, never outside the two
        for (double minute = 0; minute < 120 * Day; minute += 10)
        {
            double now = year.MixAt(minute).Of(numbers), next = year.MixAt(minute + 10).Of(numbers);
            Assert.True(Math.Abs(next - now) < 0.05, $"from {now} to {next} at the minute {minute}");
            Assert.InRange(year.MixAt(minute).Part, 0, 0.5);
        }
    }

    [Fact]
    public void TheMixingTakesAThirdOfTheShorterSeason()
    {
        var year = Year(30, 12, 60);
        double[] numbers = [0, 100, 300];
        double At(double day) => year.MixAt(day * Day).Of(numbers);
        // 4 days around the turns of the season of 12, 10 around the one of the seasons of 30 and 60
        Assert.Equal((0, 50, 100), (At(27.99), At(30), At(32.01)));
        Assert.True(At(28.1) > 0 && At(31.9) < 100);
        Assert.Equal((100, 200, 300), (At(39.99), At(42), At(44.01)));
        Assert.True(At(40.1) > 100 && At(43.9) < 300);
        Assert.Equal((300, 150, 0), (At(96.99), At(102), At(5.01)));
        Assert.True(At(97.1) < 300 && At(4.9) > 0);
    }

    [Fact]
    public void AYearOfOneSeasonIsTheSameAllYear()
    {
        var year = Year(9);
        for (double minute = 0; minute < 30 * Day; minute += 97)
        {
            Assert.Equal(7, year.MixAt(minute).Of([7]));
            Assert.Equal((int)(minute / Day) % 9 + 1, year.DateAt(minute).Day);
        }
    }

    [Fact]
    public void AMistakeInTheSeasonsIsNamed()
    {
        Assert.Contains("needs a season", Assert.Throws<ArgumentException>(() => Year()).Message);
        Assert.Contains("\"season 2\" needs a day", Assert.Throws<ArgumentException>(() => Year(30, 0)).Message);
        Assert.Contains("two seasons are called \"a\"", Assert.Throws<ArgumentException>(() => new WeatherYear([new("a"), new("b"), new("a")])).Message);
    }
}
