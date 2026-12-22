using Statventure.Game.Data.World.Weather;
using static Statventure.Game.Tests.World.Weather.WeatherTestWorld;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>What a region's climate makes of the sky: the ground, letting in, ranks, standing weather, spells and the fixed rule.</summary>
public class WeatherSkyTests
{
    const ulong Seed = 77;
    const double Day = 1440, Hour = 60;

    static readonly WeatherPoint Middle = new(800, 500);
    static readonly string[] Storm = ["blank", "cloud", "drizzle", "shower", "downpour", "thunder"];

    static string At(WeatherRules rules, WeatherPoint place, double minute, ulong seed = Seed) => rules.WeatherAt(seed, place, minute).Kind.Id;

    /// <summary>Places and minutes with exactly one front of <paramref name="kind"/> over the place, and which step of its chain it holds there.</summary>
    static IEnumerable<(WeatherPoint Place, double Minute, int Step)> Under(WeatherRules rules, string kind, IEnumerable<WeatherPoint> places, double days)
    {
        var now = new List<WeatherFront>();
        for (double minute = 0; minute < days * Day; minute += 170)
        {
            rules.FrontsAt(Seed, minute, now);
            foreach (var place in places)
            {
                var over = now.Where(front => Way(front.Middle, place) < front.Radius).ToList();
                if (over.Count == 1 && over[0].Kind.Id == kind)
                    yield return (place, minute, Enumerable.Range(1, over[0].Steps).Last(step => Way(over[0].Middle, place) < over[0].Reach(step)));
            }
        }
    }

    static double Way(WeatherPoint a, WeatherPoint b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    [Fact]
    public void RainIsSnowAboveTheSnowLineAndAWhiteoutHigherUp()
    {
        // the region called "high" climbs from 0 at y 1000 to 1 at y 0; the snow line is at 0.3, the whiteouts' at 0.6
        var rules = Alone(new() { Fronts = Counts(("cloud", 0), ("drizzle", 0), ("shower", 0), ("downpour", 0), ("thunder", 3), ("snow", 0), ("whiteout", 0)) }, "high");
        string[] low = Storm, snowy = ["", "cloud", "snow", "snow", "snow", "snow"], high = ["", "cloud", "snow", "snow", "whiteout", "whiteout"];
        var seen = new HashSet<string>();
        foreach (var (y, steps) in new[] { (900.0, low), (701.0, low), (700.0, snowy), (401.0, snowy), (400.0, high), (100.0, high) })
            foreach (var (place, minute, step) in Under(rules, "thunder", [new(800, y)], 300))
            {
                Assert.Equal(steps[step], At(rules, place, minute));
                seen.Add($"{y} {step}");
            }
        Assert.Equal(30, seen.Count);
    }

    [Fact]
    public void ARegionWithoutAWeatherHasWhatItIsElsewhereElseTheNextStepItHas()
    {
        Check("whiteout", Counts(("cloud", 0), ("drizzle", 0), ("shower", 0)), "cloud", "drizzle", "shower");
        Check("whiteout", Counts(("cloud", 0), ("drizzle", 0)), "cloud", "drizzle", "drizzle");
        Check("whiteout", Counts(("cloud", 0)), "cloud", "cloud", "cloud");
        Check("whiteout", Counts(("cloud", 0), ("snow", 0)), "cloud", "snow", "snow");
        Check("whiteout", Counts(("wind", 0)), "blank", "blank", "blank");
        Check("thunder", Counts(("cloud", 0), ("drizzle", 0), ("shower", 0)), "cloud", "drizzle", "shower", "shower", "shower");
        Check("sand", Counts(("wind", 0)), "wind", "wind");

        static void Check(string kind, Dictionary<string, double> sky, params string[] steps)
        {
            var rules = Rules([Region("sends", 0, 0, new() { Fronts = Counts((kind, 6)) }), Region("plain", 1, 0, new() { Fronts = sky })]);
            var seen = new HashSet<int>();
            foreach (var (place, minute, step) in Under(rules, kind, [new(2600, 500), new(2700, 400)], 300))
            {
                Assert.Equal(steps[step - 1], At(rules, place, minute));
                seen.Add(step);
            }
            Assert.Equal(steps.Length, seen.Count);
        }
    }

    [Fact]
    public void ARegionLetsInSoManyOfAFrontsSteps()
    {
        var all = Counts(("cloud", 0), ("drizzle", 0), ("shower", 0), ("downpour", 0), ("thunder", 0));
        foreach (var (part, lost) in new[] { (0.0, 5), (0.2, 4), (0.6, 2), (1.0, 0) })
        {
            var rules = Rules([Region("sends", 0, 0, new() { Fronts = Counts(("thunder", 6)) }), Region("plain", 1, 0, new() { Fronts = all, LettingIn = Counts(("thunder", part)) })]);
            var seen = new HashSet<int>();
            foreach (var (place, minute, step) in Under(rules, "thunder", [new(2600, 500), new(2700, 400)], 200))
            {
                Assert.Equal(Storm[Math.Max(0, step - lost)], At(rules, place, minute));
                seen.Add(step);
            }
            Assert.Equal(5, seen.Count);
        }
        // its own fronts it has whole
        var own = Alone(new() { Fronts = Counts(("cloud", 0), ("drizzle", 0), ("shower", 0), ("downpour", 0), ("thunder", 3)), LettingIn = Counts(("thunder", 0)) });
        Assert.All(Under(own, "thunder", [Middle], 100), under => Assert.Equal(Storm[under.Step], At(own, under.Place, under.Minute)));
    }

    [Fact]
    public void TheHigherRankShowsThenTheLaterInTheListAndAStepAlwaysOutranksWhatItEasesTo()
    {
        Assert.Equal("b", Shown(new("a") { Rank = 1 }, new("b") { Rank = 2 }));
        Assert.Equal("a", Shown(new("a") { Rank = 3 }, new("b") { Rank = 2 }));
        Assert.Equal("a", Shown(new("a") { Order = 2 }, new("b") { Order = 1 }));
        Assert.Equal("b", Shown(new("a"), new("b")));
        Assert.Equal("b", Shown(new("a") { Rank = 9 }, new("b") { Rank = 1, EasesTo = "a" }));
        // a chain ranks by the highest number on it: b stands on a's
        Assert.Equal("b", Shown(new("a") { Rank = 9 }, new("b") { Rank = 1, EasesTo = "a" }, new("c") { Rank = 5 }));

        static string Shown(params WeatherKind[] kinds)
        {
            var rules = Alone(new() { Spells = [.. kinds.Select(kind => new WeatherSpell(kind.Id) { Always = true })] }, kinds: [Blank, .. kinds]);
            var answer = rules.WeatherAt(1, Middle, 1000);
            // one rank apart is enough to show whole
            Assert.Equal((1, WeatherCause.Spell), (answer.Intensity, answer.Cause));
            return answer.Kind.Id;
        }
    }

    [Fact]
    public void OfManyFrontsOverAPlaceTheHeaviestShows()
    {
        // far more than a question has room for at first
        var rules = Alone(new() { Fronts = Counts(("cloud", 1900), ("drizzle", 60), ("shower", 30), ("downpour", 20), ("thunder", 15)) });
        var now = new List<WeatherFront>();
        var (many, seen) = (0, new HashSet<string>());
        for (double minute = 0; minute < 100 * Day; minute += 95)
        {
            rules.FrontsAt(Seed, minute, now);
            var over = now.Where(front => Way(front.Middle, Middle) < front.Radius).ToList();
            var heaviest = over.Max(front => Enumerable.Range(1, front.Steps).Last(step => Way(front.Middle, Middle) < front.Reach(step)));
            Assert.Equal(Storm[heaviest], At(rules, Middle, minute));
            many += over.Count > 24 ? 1 : 0;
            seen.Add(Storm[heaviest]);
        }
        Assert.True(many > 300 && seen.Count == 5, $"{many} times more than 24, {seen.Count} weathers");
    }

    [Fact]
    public void ASpellOfAHighRankShowsOverEveryFront()
    {
        var world = new WeatherTestWorld(Regions);
        var rules = Rules();
        for (double minute = 0; minute < 200 * Day; minute += 391)
            Assert.Equal("gloom", At(rules, world.At("marsh", 0.2, 0.5), minute));
    }

    [Fact]
    public void StandingWeatherHoldsItsSharesAtEveryMomentAndIsOneOverTheRegion()
    {
        var rules = Alone(new() { Standing = new(Counts(("cloud", 25), ("drizzle", 30), ("shower", 25)), 8) });
        // as often in the middle between two drawn values as at one, and at any part between
        foreach (var part in new[] { 0.0, 0.25, 0.5, 0.8 })
        {
            const int count = 20000;
            var steps = Enumerable.Range(0, count).Select(i => At(rules, Middle, (i + part) * 8 * Hour)).GroupBy(id => id).ToDictionary(step => step.Key, step => step.Count() * 100.0 / count);
            Assert.Equal(20, steps["blank"], 1.2);
            Assert.Equal(25, steps["cloud"], 1.2);
            Assert.Equal(30, steps["drizzle"], 1.2);
            Assert.Equal(25, steps["shower"], 1.2);
        }
        for (var i = 0; i < 300; i++)
            Assert.Equal(rules.WeatherAt(Seed, Middle, i * 97), rules.WeatherAt(Seed, new(10, 990), i * 97));
        Assert.Contains(Enumerable.Range(0, 100), i => rules.WeatherAt(Seed, Middle, i * 97).Cause == WeatherCause.Standing);
    }

    [Fact]
    public void StandingWeatherWandersBetweenValuesDrawnEverySoManyHours()
    {
        double Changes(double hours)
        {
            var rules = Alone(new() { Standing = new(Counts(("cloud", 25), ("drizzle", 25), ("shower", 25), ("downpour", 25)), hours) });
            var (changes, before) = (0, At(rules, Middle, 0));
            for (double minute = 5; minute < 400 * Day; minute += 5)
            {
                var now = At(rules, Middle, minute);
                Assert.False(Skips(before, now));
                changes += now == before ? 0 : 1;
                before = now;
            }
            return changes;
        }
        Assert.InRange(Changes(8) / Changes(24), 2.6, 3.4);
    }

    [Fact]
    public void SharesOfMoreThanTheWholeTimeAreTakenAsParts()
    {
        var rules = Alone(new() { Standing = new(Counts(("cloud", 300), ("drizzle", 100))) });
        var steps = Enumerable.Range(0, 20000).Select(i => At(rules, Middle, i * 8 * Hour)).GroupBy(id => id).ToDictionary(step => step.Key, step => step.Count() / 200.0);
        Assert.Equal(75, steps["cloud"], 1.2);
        Assert.Equal(25, steps["drizzle"], 1.2);
    }

    [Fact]
    public void TheFixedRuleHoldsAtEveryHour()
    {
        var climate = Regions.Single(region => region.Id == "ruled").Climate!;
        var sky = climate with { Fronts = Counts(("cloud", 0), ("drizzle", 0), ("shower", 2), ("downpour", 0), ("thunder", 6)), Standing = new(Counts(("cloud", 20), ("drizzle", 30), ("shower", 20), ("downpour", 10))) };
        WeatherRules free = Alone(sky with { Rule = null }), day = Alone(sky with { Rule = new("drizzle", "downpour") }), night = Alone(sky with { Rule = new("drizzle", "downpour", 1) }),
            two = Alone(sky with { Rule = new("drizzle", "thunder", 2, 1, 5) });
        var seen = new HashSet<(int, int)>();
        for (double minute = 0; minute < 120 * Day; minute += 30)
        {
            var hour = minute / Hour % 24;
            int Step(WeatherRules rules) => Array.IndexOf(Storm, At(rules, Middle, minute));
            var own = Step(free);
            var held = Math.Clamp(own, 2, 4);
            Assert.Equal(held, Step(day));
            Assert.Equal(hour is >= 20 or < 5 ? Math.Min(held + 1, 4) : held, Step(night));
            Assert.Equal(hour is >= 1 and < 5 ? Math.Min(Math.Clamp(own, 2, 5) + 2, 5) : Math.Clamp(own, 2, 5), Step(two));
            seen.Add((own, held));
        }
        Assert.Equal(6, seen.Count);
    }

    [Fact]
    public void AFixedRuleHoldsOverAnEmptySkyAndOverWeatherOfAnotherChain()
    {
        var rules = Alone(new() { Rule = new("drizzle", "thunder", 1) });
        Assert.Equal((Kinds[2], 0.25, WeatherCause.Rule), Parts(rules.WeatherAt(1, Middle, 12 * Hour)));
        Assert.Equal((Kinds[3], 0.25, WeatherCause.Rule), Parts(rules.WeatherAt(1, Middle, 20 * Hour)));
        Assert.Equal("drizzle", At(rules, Middle, 20 * Hour - 0.01));
        Assert.Equal("shower", At(rules, Middle, 5 * Hour - 0.01));
        Assert.Equal("drizzle", At(rules, Middle, 5 * Hour));
        var other = Alone(new() { Rule = new("drizzle", "thunder"), Spells = [new("whiteout") { Always = true }] });
        Assert.Equal("drizzle", At(other, Middle, 12 * Hour));

        static (WeatherKind, double, WeatherCause) Parts(WeatherAnswer answer) => (answer.Kind, answer.Intensity, answer.Cause);
    }

    [Fact]
    public void ASpellBeginsAtItsHourAndEndsWhenItsHoursAreOver()
    {
        var rules = Alone(new() { Spells = [new("haze") { Per30Days = 12, From = 20, HoursLow = 9, HoursHigh = 9 }] });
        var on = 0;
        for (var day = 0; day < 2000; day++)
        {
            var begins = day * Day + 20 * Hour;
            var comes = At(rules, Middle, begins) == "haze";
            on += comes ? 1 : 0;
            Assert.Equal("blank", At(rules, Middle, begins - 0.01));
            foreach (var hours in new[] { 0.01, 1, 4.5, 8.99 })
                Assert.Equal(comes ? "haze" : "blank", At(rules, Middle, begins + hours * Hour));
            Assert.Equal("blank", At(rules, Middle, begins + 9 * Hour));
        }
        Assert.InRange(on, 740, 860);
    }

    [Fact]
    public void ASpellsLengthLiesBetweenItsHoursAndMayBeDays()
    {
        var rules = Alone(new() { Spells = [new("heat") { Per30Days = 2, HoursLow = 50, HoursHigh = 100 }] });
        var lengths = new List<double>();
        var begins = new HashSet<double>();
        double? began = null;
        for (double minute = 0; minute < 3000 * Day; minute += 30)
        {
            var on = At(rules, Middle, minute) == "heat";
            if (on && began is null)
                begins.Add((began = minute).Value % 360);
            else if (!on && began is { } from)
            {
                lengths.Add((minute - from) / Hour);
                began = null;
            }
        }
        // 2 in 30 days, a few run into each other
        Assert.InRange(lengths.Count, 130, 215);
        Assert.InRange(lengths.Min(), 49.4, 56);
        Assert.InRange(lengths.Where(length => length <= 100.5).Max(), 92, 100.5);
        // at any time of the day
        Assert.Equal(12, begins.Count);
    }

    [Fact]
    public void ASpellAtAnyTimeLastsToItsEnd()
    {
        // ten stretches of six hours exactly: one begun late in its stretch still shows in the eleventh
        var rules = Alone(new() { Spells = [new("heat") { Per30Days = 2, HoursLow = 60, HoursHigh = 60 }] });
        var (count, on) = (0, 0);
        var first = 60 * Day;
        while (At(rules, Middle, first) == "heat")
            first += 10;
        for (var minute = first; minute < 1500 * Day; minute += 10)
        {
            if (At(rules, Middle, minute) == "heat")
                on++;
            else if (on > 0)
            {
                Assert.True(on >= 360, $"{on * 10} minutes until the minute {minute}");
                (count, on) = (count + 1, 0);
            }
        }
        Assert.InRange(count, 60, 120);
    }

    [Fact]
    public void ASpellWithAnHourCanLastForDays()
    {
        var rules = Alone(new() { Spells = [new("haze") { Per30Days = 1, From = 6, HoursLow = 60, HoursHigh = 60 }] });
        var day = Enumerable.Range(3, 500).First(day => At(rules, Middle, day * Day + 7 * Hour) == "haze" && At(rules, Middle, day * Day + 5.9 * Hour) == "blank");
        Assert.Equal("haze", At(rules, Middle, day * Day + 65.9 * Hour));
        Assert.Equal("blank", At(rules, Middle, day * Day + 66 * Hour));
    }

    [Fact]
    public void ASpellComesUpItsChainAndGoesDownItAgain()
    {
        var rules = Alone(new() { Spells = [new("reek") { Per30Days = 30, From = 20, HoursLow = 10, HoursHigh = 10 }] });
        var begins = 5 * Day + 20 * Hour;
        // it gathers over the first fifth and fades from two fifths on: past a half of its strength it is the reek
        Assert.Equal(["haze", "haze", "reek", "reek", "reek", "haze", "haze"], new[] { 0.0, 0.99, 1.01, 3, 6.99, 7.01, 9.99 }.Select(hours => At(rules, Middle, begins + hours * Hour)));
        Assert.Equal(1, rules.WeatherAt(Seed, Middle, begins + 3 * Hour).Intensity, 1e-9);
    }

    [Fact]
    public void ASpellKeepsToItsZonesAndOffTheWater()
    {
        var world = new WeatherTestWorld(Regions);
        var rules = Rules([Region("marsh", 0, 2, new() { Spells = [new("gloom") { Always = true, Zones = ["pit", "heath"] }] })]);
        WeatherPoint Place(double x, double y) => new(x, 2400 + y);
        Assert.Equal("gloom", At(rules, Place(300, 500), 100));
        Assert.Equal("gloom", At(rules, Place(900, 500), 100));
        Assert.Equal("blank", At(rules, Place(500, 500), 100));
        Assert.Equal("blank", At(rules, Place(300, 50), 100));
        var everywhere = Rules([Region("marsh", 0, 2, new() { Spells = [new("gloom") { Always = true }] })]);
        Assert.Equal("gloom", At(everywhere, Place(300, 50), 100));
    }

    [Fact]
    public void TwoSpellsOfOneWeatherComeEachInItsOwnTime()
    {
        WeatherSpell Haze(string zone) => new("haze") { Per30Days = 15, From = 20, HoursLow = 8, HoursHigh = 8, Zones = [zone] };
        var rules = Rules([Region("marsh", 0, 2, new() { Spells = [Haze("fen"), Haze("heath")] })]);
        var nights = Enumerable.Range(0, 400).Select(day => (Fen: At(rules, new(600, 2900), day * Day + 22 * Hour), Heath: At(rules, new(1200, 2900), day * Day + 22 * Hour))).ToList();
        Assert.InRange(nights.Count(night => night.Fen == night.Heath), 150, 250);
    }

    [Fact]
    public void AClearSkysSpellIsSeenOnlyWhereTheSkyWouldBeClear()
    {
        var sky = new WeatherClimate { Fronts = Counts(("cloud", 6), ("drizzle", 6)), Spells = [new("haze") { Per30Days = 10, From = 22, HoursLow = 4, HoursHigh = 4 }] };
        // above every other rank, and still behind any cloud
        var lights = new WeatherSpell("gloom") { Per30Days = 20, From = 20, HoursLow = 9, HoursHigh = 9, ClearSkyOnly = true };
        WeatherRules without = Alone(sky), with = Alone(sky with { Spells = [.. sky.Spells, lights] });
        var (seen, hidden) = (0, 0);
        for (double minute = 0; minute < 200 * Day; minute += 31)
        {
            var (before, after) = (At(without, Middle, minute), At(with, Middle, minute));
            if (before != "blank")
                Assert.Equal(before, after);
            seen += after == "gloom" ? 1 : 0;
            hidden += before != "blank" && minute / Hour % 24 is >= 20 or < 5 ? 1 : 0;
        }
        Assert.True(seen > 500 && hidden > 500, $"{seen} seen, {hidden} hidden");
    }

    [Fact]
    public void AWeatherOfTheSameNightEverywhereComesInEachRegionOnSomeOfTheOthersNights()
    {
        WeatherSpell Lights(double count, bool same) => new("lights") { Per30Days = count, From = 20, HoursLow = 9, HoursHigh = 9, SameEverywhere = same };
        List<int> Nights(WeatherRules rules, double x) => [.. Enumerable.Range(0, 1500).Where(day => At(rules, new(x, 500), day * Day + 23 * Hour) == "lights")];
        WeatherRules Three(bool same) => Rules([Region("a", 0, 0, new() { Spells = [Lights(3, same)] }), Region("b", 1, 0, new() { Spells = [Lights(3, same)] }), Region("c", 2, 0, new() { Spells = [Lights(12, same)] })]);
        List<int> a = Nights(Three(true), 800), b = Nights(Three(true), 2600), c = Nights(Three(true), 4400);
        Assert.Equal(a, b);
        Assert.Subset(c.ToHashSet(), a.ToHashSet());
        Assert.InRange(a.Count, 115, 185);
        Assert.InRange(c.Count, 540, 660);
        Assert.InRange(Nights(Three(false), 800).Intersect(Nights(Three(false), 2600)).Count(), 5, 30);
    }
}
