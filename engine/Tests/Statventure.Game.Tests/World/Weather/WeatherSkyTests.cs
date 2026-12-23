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
                // past its radius a front is too faint to show, and still there
                var over = now.Where(front => Way(front.Middle, place) < 1.1 * front.Radius).ToList();
                if (over.Count == 1 && over[0].Kind.Id == kind && Step(over[0], place) is > 0 and var step)
                    yield return (place, minute, step);
            }
        }
    }

    /// <summary>Which of its steps a front holds at a place; 0 outside it.</summary>
    static int Step(WeatherFront front, WeatherPoint place) => Enumerable.Range(1, front.Steps).LastOrDefault(step => Way(front.Middle, place) < front.Reach(step));

    static double Way(WeatherPoint a, WeatherPoint b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    [Fact]
    public void RainIsSnowAboveTheSnowLineAndAWhiteoutHigherUp()
    {
        // the region called "high" climbs from 0 at y 1000 to 1 at y 0; the snow line is at 0.3, the whiteouts' at 0.6
        var rules = Alone(new() { Fronts = Counts(("cloud", 0), ("drizzle", 0), ("shower", 0), ("downpour", 0), ("thunder", 9), ("snow", 0), ("whiteout", 0)) }, "high", seasons: Same);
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
            foreach (var (place, minute, step) in Under(rules, kind, [new(2010, 500), new(2100, 400)], 900))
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
            foreach (var (place, minute, step) in Under(rules, "thunder", [new(2010, 500), new(2100, 400)], 900))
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
            var heaviest = over.Max(front => Step(front, Middle));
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
            // a step more half an hour after the night begins, and until half an hour before it ends
            Assert.Equal(hour is >= 20.5 or <= 4.5 ? Math.Min(held + 1, 4) : held, Step(night));
            Assert.Equal(Math.Min(Math.Clamp(own, 2, 5) + (hour is >= 2 and <= 4 ? 2 : hour is 1.5 or 4.5 ? 1 : 0), 5), Step(two));
            seen.Add((own, held));
        }
        Assert.Equal(6, seen.Count);
    }

    [Fact]
    public void AFixedRuleHoldsOverAnEmptySkyAndOverWeatherOfAnotherChain()
    {
        var rules = Alone(new() { Rule = new("drizzle", "thunder", 1) });
        Assert.Equal((Kinds[2], 0.5, WeatherCause.Rule), Parts(rules.WeatherAt(1, Middle, 12 * Hour)));
        Assert.Equal((Kinds[2], 0.5, WeatherCause.Rule), Parts(rules.WeatherAt(1, Middle, 20 * Hour)));
        Assert.Equal((Kinds[3], 0.5, WeatherCause.Rule), Parts(rules.WeatherAt(1, Middle, 20.5 * Hour)));
        Assert.Equal((Kinds[3], 0.5, WeatherCause.Rule), Parts(rules.WeatherAt(1, Middle, 4.5 * Hour)));
        Assert.Equal((Kinds[2], 0.5, WeatherCause.Rule), Parts(rules.WeatherAt(1, Middle, 5 * Hour)));
        // three quarters of the way there it is three quarters of a step deeper: the shower begins
        Assert.Equal("drizzle", At(rules, Middle, 20 * Hour + 22.4));
        Assert.Equal("shower", At(rules, Middle, 20 * Hour + 22.6));
        Assert.Equal("shower", At(rules, Middle, 5 * Hour - 22.6));
        Assert.Equal("drizzle", At(rules, Middle, 5 * Hour - 22.4));
        var other = Alone(new() { Rule = new("drizzle", "thunder"), Spells = [new("whiteout") { Always = true }] });
        Assert.Equal("drizzle", At(other, Middle, 12 * Hour));

        static (WeatherKind, double, WeatherCause) Parts(WeatherAnswer answer) => (answer.Kind, answer.Intensity, answer.Cause);
    }

    [Fact]
    public void ASpellBeginsAtItsHourAndEndsWhenItsHoursAreOver()
    {
        var rules = Alone(new() { Spells = [new("haze") { Per30Days = 12, From = 20, Lasts = new(9, 9, 9) }] });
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
        var rules = Alone(new() { Spells = [new("heat") { Per30Days = 2, Lasts = new(50, 75, 100) }] });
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
        var rules = Alone(new() { Spells = [new("heat") { Per30Days = 2, Lasts = new(60, 60, 60) }] });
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
        var rules = Alone(new() { Spells = [new("haze") { Per30Days = 1, From = 6, Lasts = new(60, 60, 60) }] });
        var day = Enumerable.Range(3, 500).First(day => At(rules, Middle, day * Day + 7 * Hour) == "haze" && At(rules, Middle, day * Day + 5.9 * Hour) == "blank");
        Assert.Equal("haze", At(rules, Middle, day * Day + 65.9 * Hour));
        Assert.Equal("blank", At(rules, Middle, day * Day + 66 * Hour));
    }

    [Fact]
    public void ASpellComesUpItsChainAndGoesDownItAgain()
    {
        var rules = Alone(new() { Spells = [new("reek") { Per30Days = 30, From = 20, Lasts = new(10, 10, 10) }] });
        var begins = 5 * Day + 20 * Hour;
        // it gathers over an hour and a half and fades over its last one and a half: past a half of its strength it is the reek
        Assert.Equal(["haze", "haze", "reek", "reek", "reek", "haze", "haze"], new[] { 0.0, 0.74, 0.76, 5, 9.24, 9.26, 9.99 }.Select(hours => At(rules, Middle, begins + hours * Hour)));
        Assert.Equal(1, rules.WeatherAt(Seed, Middle, begins + 1.5 * Hour).Intensity, 1e-9);
        // a short one over a third of its hours each
        rules = Alone(new() { Spells = [new("reek") { Per30Days = 30, From = 20, Lasts = new(3, 3, 3) }] });
        Assert.Equal(["haze", "reek", "reek", "haze"], new[] { 0.49, 0.51, 2.49, 2.51 }.Select(hours => At(rules, Middle, begins + hours * Hour)));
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
    public void ASpellComesUpAStepInEveryTwoKilometresFromTheEdgeOfItsZone()
    {
        // the fen ends 80 km from the marsh's western edge, and the heath begins
        var rules = Rules([Region("marsh", 0, 2, new() { Spells = [new("reek") { Always = true, Zones = ["fen"] }] })]);
        WeatherAnswer At(double inside) => rules.WeatherAt(Seed, new(800 - inside * Unit, 2700), 100);
        Assert.Equal(["blank", "haze", "haze", "reek", "reek"], new[] { -0.01, 0.01, 1.99, 2.01, 3 }.Select(km => At(km).Kind.Id));
        Assert.Equal(0.5, At(0.5).Intensity, 1e-9);
        Assert.Equal(0.5, At(2.5).Intensity, 1e-9);
        Assert.Equal(1, At(3).Intensity, 1e-9);
        // two of them: the one that has more of its zone here
        var two = Rules([Region("marsh", 0, 2, new() { Spells = [new("reek") { Always = true, Zones = ["fen", "heath"] }] })]);
        Assert.Equal("reek", two.WeatherAt(Seed, new(900, 2700), 100).Kind.Id);
    }

    [Fact]
    public void TwoSpellsOfOneWeatherComeEachInItsOwnTime()
    {
        WeatherSpell Haze(string zone) => new("haze") { Per30Days = 15, From = 20, Lasts = new(8, 8, 8), Zones = [zone] };
        var rules = Rules([Region("marsh", 0, 2, new() { Spells = [Haze("fen"), Haze("heath")] })]);
        var nights = Enumerable.Range(0, 400).Select(day => (Fen: At(rules, new(600, 2900), day * Day + 22 * Hour), Heath: At(rules, new(1200, 2900), day * Day + 22 * Hour))).ToList();
        Assert.InRange(nights.Count(night => night.Fen == night.Heath), 150, 250);
    }

    [Fact]
    public void AClearSkysSpellIsSeenOnlyWhereTheSkyWouldBeClear()
    {
        var sky = new WeatherClimate { Fronts = Counts(("cloud", 6), ("drizzle", 6)), Spells = [new("haze") { Per30Days = 10, From = 22, Lasts = new(4, 4, 4) }] };
        // above every other rank, and still behind any cloud
        var lights = new WeatherSpell("gloom") { Per30Days = 20, From = 20, Lasts = new(9, 9, 9), ClearSkyOnly = true };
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
    public void AClearSkysSpellIsGoneShortlyBeforeACloudShows()
    {
        // at the edge of a cloud the sky is clear for a stretch; a little further out, where the cloud is there but too faint to matter, the lights are seen
        var rules = Alone(new() { Fronts = Counts(("cloud", 3)), Spells = [new("gloom") { Always = true, ClearSkyOnly = true }] });
        var now = new List<WeatherFront>();
        var seen = 0;
        for (double minute = 0; minute < 3000 * Day; minute += 300)
        {
            rules.FrontsAt(Seed, minute, now);
            if (now.Count != 1 || now[0].Strength < 0.1)
                continue;
            foreach (var (part, shown) in new[] { (0.9, "cloud"), (1.02, "blank"), (1.03, "blank"), (1.056, "gloom"), (1.08, "gloom") })
                if (part > 1 || now[0].Strength == 1)
                    Assert.Equal(shown, At(rules, new(now[0].Middle.X, now[0].Middle.Y + part * now[0].Radius), minute));
            seen++;
        }
        Assert.True(seen > 100, $"{seen}");
    }

    [Fact]
    public void OfTwoWeathersOfTheClearNightTheHigherRankComesUpSoon()
    {
        // both gather over an hour and a half from eight on; waiting for a lead as large as by day it would come up only a quarter of an hour later
        var rules = Alone(new() { Spells = [.. new[] { "rime", "lights" }.Select(id => new WeatherSpell(id) { Per30Days = 30, From = 20, Lasts = new(8, 8, 8), ClearSkyOnly = true })] });
        for (var day = 0; day < 40; day++)
        {
            Assert.Equal("blank", At(rules, Middle, day * Day + 20 * Hour + 5));
            Assert.Equal("lights", At(rules, Middle, day * Day + 20 * Hour + 14));
        }
    }

    [Fact]
    public void WhatAClimateCutsOffAFrontHardlyHidesTheClearSkysWeather()
    {
        // of a neighbour's thunder only the middle gets in, as cloud: the lights go shortly before that cloud, not while the thunder's lost edge is overhead
        var lights = new WeatherSpell("gloom") { Always = true, ClearSkyOnly = true };
        var rules = Rules([Region("sends", 0, 0, new() { Fronts = Counts(("thunder", 9)) }), Region("plain", 1, 0, new() { Fronts = Counts(("cloud", 0), ("drizzle", 0), ("shower", 0), ("downpour", 0), ("thunder", 0)), LettingIn = Counts(("thunder", 0.2)), Spells = [lights] })]);
        var seen = new Dictionary<string, int>();
        for (double minute = 0; minute < 2000 * Day; minute += 10)
            if (At(rules, new(2100, 400), minute) is var id)
                seen[id] = seen.GetValueOrDefault(id) + 1;
        Assert.Equal(["blank", "cloud", "gloom"], seen.Keys.Order());
        Assert.True(seen["cloud"] > 500 && seen["blank"] < seen["cloud"] / 10, string.Join(", ", seen));
    }

    [Fact]
    public void AWeatherOfTheSameNightEverywhereComesInEachRegionOnSomeOfTheOthersNights()
    {
        WeatherSpell Lights(double count, bool same) => new("lights") { Per30Days = count, From = 20, Lasts = new(9, 9, 9), SameEverywhere = same };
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
