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
                // a whole year and the turn into the next
                for (double minute = 20; minute < 125 * Day; minute += 20)
                {
                    var now = Kind(minute);
                    changes += now == before ? 0 : 1;
                    Eases(minute - 20, before, minute, now);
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
    public void TheTwoSidesOfABorderHaveTheSameWeather()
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
        Assert.Equal(borders.Count, borders.Count(pair => World.RegionAt(pair.Here) != World.RegionAt(pair.There)));
        var weathers = new HashSet<string>();
        foreach (var (here, there) in borders)
        {
            for (double minute = 0; minute < 500 * Day; minute += 1367)
            {
                WeatherAnswer a = rules.WeatherAt(Seed, here, minute), b = rules.WeatherAt(Seed, there, minute);
                Assert.True(a.Kind == b.Kind && Math.Abs(a.Intensity - b.Intensity) < 1e-6, $"{World.Name(here)} {a.Kind.Id} {a.Intensity}, {World.Name(there)} {b.Kind.Id} {b.Intensity} at the minute {minute}");
                weathers.Add(a.Kind.Id);
            }
        }
        Assert.True(weathers.Count > 9, string.Join(" ", weathers));
    }

    [Fact]
    public void AFewMetresToEitherSideOfABorderNoStepIsSkipped()
    {
        var rules = Rules();
        var random = new System.Random(5);
        var differ = 0;
        for (var i = 0; i < 60_000; i++)
        {
            // the middles of the gaps between the columns and between the rows
            var here = i % 2 == 0 ? new WeatherPoint(1700 + 1800 * random.Next(2), random.NextDouble() * 3400) : new(random.NextDouble() * 5200, 1100 + 1200 * random.Next(2));
            var there = new WeatherPoint(here.X + random.NextDouble() - 0.5, here.Y + random.NextDouble() - 0.5);
            var minute = random.NextDouble() * 500 * Day;
            string a = rules.WeatherAt(Seed, here, minute).Kind.Id, b = rules.WeatherAt(Seed, there, minute).Kind.Id;
            differ += a == b ? 0 : 1;
            Assert.False(Skips(a, b), $"{here} {a}, {there} {b} at the minute {minute}");
        }
        Assert.True(differ > 40, $"{differ}");
    }

    [Fact]
    public void TwoRegionsFiveStepsApartMeetInTheMiddle()
    {
        // one always under thunder (five steps), one always clear: half of them at the border, fading out over 30 km to either side
        var rules = Rules([Region("a", 0, 0, new() { Spells = [new("thunder") { Always = true }] }), Region("b", 1, 0, new())]);
        AssertDepth(rules, 1700 + 0.001, 2.5 - 1e-5, 1e-3);
        AssertDepth(rules, 1700 - 0.001, 2.5 + 1e-5, 1e-3);
        foreach (var km in new[] { 3, 7.5, 12, 15, 21, 28 })
        {
            // the neighbour counts by the third power of its nearness
            var counts = Math.Pow(1 - km / 30, 3);
            AssertDepth(rules, 1700 + km * Unit, 5 * counts / (1 + counts));
            AssertDepth(rules, 1700 - km * Unit, 5 / (1 + counts));
        }
        AssertDepth(rules, 1700 + 300, 0);
        AssertDepth(rules, 1700 - 300, 5);
    }

    [Fact]
    public void TheNeighboursOfAFixedRuleComeUpToIt()
    {
        // always thunder by rule: the region has it to its edge, as deep in the step as a rule raises it
        var rules = Rules([Region("a", 0, 0, new() { Rule = new("thunder", "thunder") }), Region("b", 1, 0, new())]);
        AssertDepth(rules, 1700 - 0.001, 4.75);
        AssertDepth(rules, 1700 - 150.0, 4.75);
        AssertDepth(rules, 1700 + 0.001, 4.75, 1e-3);
        AssertDepth(rules, 1700 + 150.0, 4.75 / 2);
        AssertDepth(rules, 1700 + 240.0, 4.75 / 5);
        AssertDepth(rules, 1700 + 290.0, 0);
    }

    [Fact]
    public void TwoFixedRulesSideBySideMeetInTheMiddleAndAThirdRegionComesUpToBoth()
    {
        var rules = Rules([Region("a", 0, 0, new() { Rule = new("thunder", "thunder") }), Region("b", 1, 0, new() { Rule = new("drizzle", "thunder") }), Region("c", 0, 1, new()), Region("d", 1, 1, new())]);
        AssertDepth(rules, 1700 - 0.001, (4.75 + 1.75) / 2, 1e-3);
        AssertDepth(rules, 1700 + 0.001, (4.75 + 1.75) / 2, 1e-3);
        AssertDepth(rules, 1700 + 150.0, 1.75 + 3 * (0.125 / 1.125));
        AssertDepth(rules, 1700 + 300.0, 1.75);
        // where all four meet, and along the borders of the two without a rule
        foreach (var (x, y) in new[] { (-0.001, -0.001), (0.001, -0.001), (-0.001, 0.001), (0.001, 0.001) })
            AssertDepth(rules, 1700 + x, (4.75 + 1.75) / 2, 1e-3, 1100 + y);
        var weathers = new HashSet<string>();
        for (var x = 1000; x <= 2400; x += 20)
        {
            WeatherAnswer above = rules.WeatherAt(1, new(x, 1100 - 0.001), 1000), below = rules.WeatherAt(1, new(x, 1100 + 0.001), 1000);
            Assert.Equal((above.Kind, Math.Round(above.Intensity, 2)), (below.Kind, Math.Round(below.Intensity, 2)));
            weathers.Add(above.Kind.Id);
        }
        Assert.Equal(["thunder", "downpour", "shower", "drizzle"], weathers);
    }

    /// <summary>The place's weather, as a depth on the thunder's chain: which step holds it, and how far it has come up to its middle.</summary>
    static void AssertDepth(WeatherRules rules, double x, double depth, double tolerance = 1e-4, double y = 500)
    {
        var answer = rules.WeatherAt(1, new(x, y), 1000);
        var step = (int)Math.Ceiling(depth - 0.5);
        Assert.Equal(step == 0 ? "blank" : Chain("thunder")[step - 1], answer.Kind.Id);
        Assert.Equal(step == 0 ? 0 : Math.Min(1, 2 * (depth - step + 0.5)), answer.Intensity, 2 * tolerance);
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
