using Statventure.Game.Data.World.Weather;
using static Statventure.Game.Tests.World.Weather.WeatherTestWorld;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>The weather's easing (WX8, WX9) in time and over borders (GM4-P26): what is certain, asked in every way the small world offers.</summary>
public class WeatherBorderTests
{
    const ulong Seed = 4711;
    const double Day = 1440;

    static readonly WeatherTestWorld World = new(Regions);

    /// <summary>The two places on either side of the border between two places of different regions, a hair apart.</summary>
    static (WeatherPoint Here, WeatherPoint There) Border(WeatherPoint from, WeatherPoint to)
    {
        var home = World.RegionAt(from);
        for (var i = 0; i < 60; i++)
        {
            var half = new WeatherPoint((from.X + to.X) / 2, (from.Y + to.Y) / 2);
            if (World.RegionAt(half) == home)
                from = half;
            else
                to = half;
        }
        return (from, to);
    }

    [Fact]
    public void AtAPlaceTheWeatherNeverSkipsAStep()
    {
        var rules = Rules();
        var (changes, looked) = (0, 0);
        foreach (var region in Regions)
            foreach (var (x, y) in new[] { (0.5, 0.5), (0.02, 0.6), (0.97, 0.03) })
            {
                var place = World.At(region.Id, x, y);
                var before = Kind(0);
                for (double minute = 7; minute < 90 * Day; minute += 7)
                {
                    var now = Kind(minute);
                    changes += now == before ? 0 : 1;
                    Eases(minute - 7, before, minute, now);
                    before = now;
                }

                string Kind(double minute) => rules.WeatherAt(Seed, place, minute).Kind.Id;

                // where two answers lie more than a step apart, the steps between are found in the time between
                void Eases(double from, string first, double to, string last)
                {
                    if (!Skips(first, last))
                        return;
                    looked++;
                    Assert.True(to - from > 1e-5, $"{region.Id} {x} {y}: from {first} to {last} at the minute {from:R}");
                    var half = (from + to) / 2;
                    var between = Kind(half);
                    Eases(from, first, half, between);
                    Eases(half, between, to, last);
                }
            }
        Assert.True(changes > 5000 && looked > 5, $"{changes} changes, {looked} looked at closer");
    }

    [Fact]
    public void TheTwoSidesOfABorderAreNeverMoreThanAStepApart()
    {
        var rules = Rules();
        List<(WeatherPoint Here, WeatherPoint There)> borders = [];
        foreach (var (a, b) in new[] { ("high", "peak"), ("high", "wet"), ("peak", "plain"), ("wet", "plain"), ("wet", "marsh"), ("plain", "ruled"), ("plain", "dry"), ("marsh", "dry"), ("dry", "ruled"), ("ruled", "far") })
            foreach (var part in new[] { 0.03, 0.3, 0.55, 0.98 })
                borders.Add(Border(World.At(a, part, part), World.At(b, part, part)));
        // the corners where three and four regions meet
        foreach (var (x, y) in new[] { (1700.0, 1100.0), (1700.0, 2300.0), (3500.0, 2300.0), (3500.0, 1100.0) })
            for (var i = 0; i < 8; i++)
                borders.Add(Border(new(x + 3, y + i - 4), new(x - 3, y - i + 4)));
        var differ = 0;
        foreach (var (here, there) in borders)
        {
            Assert.NotEqual(World.RegionAt(here), World.RegionAt(there));
            for (double minute = 0; minute < 500 * Day; minute += 1367)
            {
                string a = rules.WeatherAt(Seed, here, minute).Kind.Id, b = rules.WeatherAt(Seed, there, minute).Kind.Id;
                differ += a == b ? 0 : 1;
                Assert.False(Skips(a, b), $"{World.Name(here)} {a}, {World.Name(there)} {b} at the minute {minute}");
            }
        }
        Assert.True(differ > 1000, $"{differ}");
    }

    [Fact]
    public void TwoRegionsFiveStepsApartMeetInTheMiddle()
    {
        // one always under thunder (five steps), one always clear: 3 and 2 steps at the border, fading out over 30 km
        var rules = Rules([Region("a", 0, 0, new() { Spells = [new("thunder") { Always = true }] }), Region("b", 1, 0, new())]);
        AssertDepths(rules, 1700 + 0.001, 2);
        AssertDepths(rules, 1700 + 75.0, 5 * (0.75 / 1.75) - 0.5);
        AssertDepths(rules, 1700 + 150.0, 5 / 3.0 - 0.5);
        AssertDepths(rules, 1700 + 280.0, 0);
        AssertDepths(rules, 1700 - 0.001, 3);
        AssertDepths(rules, 1700 - 150.0, 5 - (5 / 3.0 - 0.5));
        AssertDepths(rules, 1700 - 280.0, 5);
    }

    [Fact]
    public void TheNeighboursOfAFixedRuleComeUpToAStepBelowIt()
    {
        // always thunder by rule: the region has it to its edge, a quarter into the step
        var rules = Rules([Region("a", 0, 0, new() { Rule = new("thunder", "thunder") }), Region("b", 1, 0, new())]);
        AssertDepths(rules, 1700 - 0.001, 4.25);
        AssertDepths(rules, 1700 - 150.0, 4.25);
        AssertDepths(rules, 1700 + 0.001, 3.25, 1e-3);
        AssertDepths(rules, 1700 + 150.0, 3.25 / 2);
        AssertDepths(rules, 1700 + 299.0, 3.25 / 300);
        AssertDepths(rules, 1700 + 300.0, 0);
    }

    /// <summary>The place's weather as steps up the thunder's chain.</summary>
    static void AssertDepths(WeatherRules rules, double x, double depth, double tolerance = 1e-4)
    {
        var answer = rules.WeatherAt(1, new(x, 500), 1000);
        var chain = Chain("thunder");
        Assert.Equal(depth, answer.Kind.Id == "blank" ? 0 : chain.IndexOf(answer.Kind.Id) + answer.Intensity, tolerance);
    }

    [Fact]
    public void ADifferenceOfOneStepIsLeftAsItIs()
    {
        // a haze doesn't spread into a region without: only what is more than a step apart is moved
        var rules = Rules([Region("a", 0, 0, new() { Spells = [new("haze") { Always = true }] }), Region("b", 1, 0, new())]);
        Assert.Equal(("haze", 1.0), (rules.WeatherAt(1, new(1699.999, 500), 0).Kind.Id, rules.WeatherAt(1, new(1699.999, 500), 0).Intensity));
        Assert.Equal("blank", rules.WeatherAt(1, new(1700.001, 500), 0).Kind.Id);
    }

    [Fact]
    public void PastTheReachANeighboursClimateChangesNothing()
    {
        // the same fronts; what the neighbours make of them, their spells, rules and standing weather are others
        var changed = Regions.Select(region => region.Id == "plain" ? region : region with
        {
            Climate = region.Climate! with { Rule = new("downpour", "thunder"), Standing = null, LettingIn = Counts(), Spells = [new("gloom") { Always = true }] },
        }).ToArray();
        WeatherRules before = Rules(), after = Rules(changed);
        var (inside, near) = (0, 0);
        for (double minute = 0; minute < 60 * Day; minute += 373)
            foreach (var (x, y) in new[] { (0.5, 0.5), (0.2, 0.3), (0.8, 0.7), (0.05, 0.5), (0.5, 0.02) })
            {
                var place = World.At("plain", x, y);
                var same = before.WeatherAt(Seed, place, minute) == after.WeatherAt(Seed, place, minute);
                if (x is 0.05 || y is 0.02)
                    near += same ? 0 : 1;
                else
                {
                    Assert.True(same, $"{x} {y} at the minute {minute}");
                    inside++;
                }
            }
        Assert.True(inside > 600 && near > 100, $"{inside} inside, {near} changed near the border");
    }
}
