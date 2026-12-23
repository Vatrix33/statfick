using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests;

/// <summary>
/// What a region adds to the passing fronts (GM4 step A3; Docs/Game/World.md, "At a place and minute" and "How it works", A3):
/// its spells, its nights' skies, weather that stands over it, a rule that always holds, the blend over a border (GM4-P26)
/// and weather someone set. Each on a world with nothing else in it, against hours and shares worked out by hand.
/// </summary>
public class WeatherPlacesTests
{
    const double Hour = 60, Day = 1440;

    static WeatherRules Alone(WeatherClimate climate, Func<double, double, bool>? land = null, double height = 0)
        => new(new WeatherTestWorld([new("alone", climate, 0, 0, 2240, 1400)]) { Land = land ?? ((_, _) => true), Height = (_, _) => height }, TestWeather.Kinds);

    static string At(WeatherRules rules, double minute, double x = 1000, double y = 700, ulong seed = 5) => rules.WeatherAt(seed, x, y, minute).Kind.Id;

    static WeatherClimate Always(string kind) => new() { Kinds = TestWeather.Down(kind)[..^1], Spells = [new(kind) { EveryHours = 0 }] };

    /// <summary>The stretches of a kind at one place: from the first minute that shows it to the first that doesn't.</summary>
    static List<(double From, double To)> Stretches(WeatherRules rules, string kind, int days, ulong seed = 5)
    {
        var stretches = new List<(double, double)>();
        double from = -1;
        for (double minute = 0; minute < days * Day; minute++)
            if (At(rules, minute, seed: seed) == kind)
                from = from < 0 ? minute : from;
            else if (from >= 0)
            {
                stretches.Add((from, minute));
                from = -1;
            }
        return stretches;
    }

    // Spells

    [Fact]
    public void ASpellComesAtItsHourEasesInLastsAndEasesOut()
    {
        // Every two days from 20:00 for 8 hours, two of them to come in and two to go: it shows from half in, 21:00, and is
        // whole from 22:00 to 02:00.
        var rules = Alone(new() { Kinds = ["fog"], Spells = [new("fog") { EveryHours = 48, FromHour = 20, MinHours = 8, MaxHours = 8, EaseHours = 2 }] });
        // Before the clock's 0 as after it.
        for (var night = -4; night < 6; night++)
        {
            var from = night * 2 * Day + 20 * Hour;
            foreach (var (hours, kind, intensity) in new[]
                {
                    (-20.0, "clear", 0.0), (0, "clear", 0), (0.99, "clear", 0), (1, "fog", 0), (1.5, "fog", 0.5), (2, "fog", 1), (4, "fog", 1),
                    (6, "fog", 1), (6.5, "fog", 0.5), (7, "fog", 0), (7.01, "clear", 0), (8, "clear", 0), (24, "clear", 0), (27, "clear", 0),
                })
            {
                var now = rules.WeatherAt(5, 1000, 700, from + hours * Hour);
                Assert.Equal((kind, kind == "fog" ? WeatherSource.Spell : WeatherSource.None), (now.Kind.Id, now.Source));
                Assert.Equal(intensity, now.Intensity, 1e-9);
            }
        }
    }

    [Fact]
    public void ASpellComesWithItsChanceUpToSoMuchLaterAndLastsBetweenItsHours()
    {
        const int days = 3000;
        var rules = Alone(new() { Kinds = ["fog"], Spells = [new("fog") { FromHour = 12, SpreadHours = 6, Chance = 0.4, MinHours = 3, MaxHours = 5, EaseHours = 1 }] });
        var spells = Stretches(rules, "fog", days);
        Assert.InRange(spells.Count / (double)days, 0.4 - 0.035, 0.4 + 0.035);
        // It shows half an hour in and to half an hour before its end.
        Even(spells.Select(spell => ((spell.From - 30) % Day / Hour - 12) / 6));
        Even(spells.Select(spell => ((spell.To - spell.From + 60) / Hour - 3) / 2));

        static void Even(IEnumerable<double> shares)
        {
            var all = shares.ToList();
            Assert.All(all, share => Assert.InRange(share, -0.02, 1.02));
            for (var quarter = 0; quarter < 4; quarter++)
                Assert.InRange(all.Count(share => (int)(Math.Clamp(share, 0, 0.999) * 4) == quarter) / (double)all.Count, 0.20, 0.30);
        }
    }

    [Fact]
    public void ASpellThatOutlastsItsTurnRunsIntoTheNext()
    {
        // Drawn daily, up to 30 hours late and 60 long: the next one shows before the last is gone (54 + 2 hours against 58),
        // the stronger of the two at every minute.
        var rules = Alone(new() { Kinds = ["drought"], Spells = [new("drought") { SpreadHours = 30, MinHours = 60, MaxHours = 60, EaseHours = 4 }] });
        for (var minute = 3 * Day; minute < 400 * Day; minute += 23)
            Assert.Equal("drought", At(rules, minute));
    }

    [Fact]
    public void ASpellAtOnePlaceFadesAtItsCirclesEdge()
    {
        // Ten kilometres about (1000, 700), whole up to nine of them and gone at eleven; it shows to the circle itself.
        var gloom = new ClimateSpell("abyssal-gloom") { EveryHours = 0, Within = new(1000, 700, 10) };
        var rules = Alone(new() { Kinds = ["abyssal-gloom"], Spells = [gloom] });
        foreach (var (km, intensity) in new[] { (0.0, 1.0), (8.9, 1), (9.5, 0.5), (9.999, 0.001), (10.001, -1), (12, -1), (60, -1) })
            foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0.6, -0.8) })
            {
                var now = rules.WeatherAt(5, 1000 + x * km * TestWeather.Units, 700 + y * km * TestWeather.Units, 12345);
                Assert.Equal(intensity < 0 ? "clear" : "abyssal-gloom", now.Kind.Id);
                Assert.Equal(Math.Max(0, intensity), now.Intensity, 1e-9);
            }
    }

    [Fact]
    public void ASpellOfSeveralStepsEndsAtItsCirclesEdgeToo()
    {
        // Miasma thins to fog, which ends at the edge as the gloom does: from nine tenths out its level falls evenly from 2,
        // the middle of its step, to 0.5; its own step ends at 1.5.
        var rules = Alone(new() { Kinds = ["fog", "marsh-miasma"], Spells = [new("marsh-miasma") { EveryHours = 0, Within = new(1000, 700, 30) }] });
        foreach (var (km, kind) in new[] { (0.0, "marsh-miasma"), (27.99, "marsh-miasma"), (28.01, "fog"), (29.99, "fog"), (30.01, "clear") })
            Assert.Equal(kind, At(rules, 0, x: 1000 + km * TestWeather.Units));
    }

    [Fact]
    public void EachSpellHasItsOwnDraws()
    {
        // Two on every other day, the first over the other: drawn apart, the other shows alone on a quarter of the days.
        var rules = Alone(new() { Kinds = ["fog", "frost"], Spells = [new("frost") { Chance = 0.5, MinHours = 24, MaxHours = 24 }, new("fog") { Chance = 0.5, MinHours = 24, MaxHours = 24 }] });
        var days = Enumerable.Range(0, 4000).Select(day => At(rules, day * Day + 12 * Hour)).ToList();
        Assert.InRange(days.Count(day => day == "frost") / 4000.0, 0.47, 0.53);
        Assert.InRange(days.Count(day => day == "fog") / 4000.0, 0.22, 0.28);
    }

    [Fact]
    public void SpellsAreTheLandsUnlessTheyLieOverTheSeaToo()
    {
        var gloom = Alone(new() { Kinds = ["abyssal-gloom"], Spells = [new("abyssal-gloom") { EveryHours = 0, OverFronts = true }] }, (x, _) => x < 1000);
        Assert.Equal(("abyssal-gloom", "clear"), (At(gloom, 0, x: 999), At(gloom, 0, x: 1000)));
        var rules = Alone(new() { Kinds = ["fog", "frost"], Spells = [new("frost") { EveryHours = 0 }, new("fog") { EveryHours = 0, AtSea = true }] }, (x, _) => x < 1000);
        Assert.Equal("frost", At(rules, 0, x: 999));
        Assert.Equal("fog", At(rules, 0, x: 1000));
    }

    [Fact]
    public void TheFirstSpellLiesOverTheOthers()
    {
        // The frost comes and goes over the fog that is always there: past half in it alone shows, before it the fog fades.
        var climate = new WeatherClimate { Kinds = ["fog", "frost"], Spells = [new("frost") { MinHours = 10, MaxHours = 10, EaseHours = 4 }, new("fog") { EveryHours = 0 }] };
        var rules = Alone(climate);
        foreach (var (hours, kind) in new[] { (0.0, "fog"), (0.4, "fog"), (0.6, "clear"), (1.9, "clear"), (2.1, "frost"), (7.9, "frost"), (8.1, "clear"), (9.6, "fog"), (12, "fog") })
            Assert.Equal(kind, At(rules, 3 * Day + hours * Hour));
        Assert.All(Enumerable.Range(0, 48), hour => Assert.Equal("fog", At(Alone(climate with { Spells = [climate.Spells[1], climate.Spells[0]] }), hour * Hour)));
    }

    [Fact]
    public void AFrontTakesASpellsPlaceUnlessItLiesOverFronts()
    {
        WeatherClimate With(bool over) => new() { Kinds = ["overcast", "light-rain", "fog"], Fronts = [new("light-rain", 60)], Spells = [new("fog") { EveryHours = 0, OverFronts = over }] };
        var (under, over, none) = (Alone(With(false)), Alone(With(true)), Alone(With(false) with { Spells = [] }));
        var counts = new Dictionary<string, int>();
        for (double minute = 0; minute < 200 * Day; minute += 97)
        {
            Assert.Equal("fog", At(over, minute));
            var front = At(none, minute);
            var shown = At(under, minute);
            // Where the front shows it alone does; where it is still too faint the fog may have given way already.
            Assert.True(front == "clear" ? shown is "fog" or "clear" : shown == front, $"{shown} under {front} at {minute}");
            counts[$"{front}, {shown}"] = counts.GetValueOrDefault($"{front}, {shown}") + 1;
        }
        Assert.True(counts["clear, fog"] > 5 * counts["clear, clear"] && counts["clear, clear"] > 0 && counts["light-rain, light-rain"] > 100);
    }

    // The nights' skies

    [Fact]
    public void ANightsSkyEasesInAndOutWithItsHours()
    {
        var rules = Alone(new() { Kinds = ["starfall"], Skies = [new("starfall", 1)] });
        // From 20 to 5, each over half an hour, so it shows from a quarter past eight to a quarter to five.
        foreach (var (hour, kind, intensity) in new[] { (12.0, "clear", 0.0), (20, "clear", 0), (20.24, "clear", 0), (20.25, "starfall", 0), (20.375, "starfall", 0.5), (20.5, "starfall", 1),
            (23.99, "starfall", 1), (24, "starfall", 1), (28.5, "starfall", 1), (28.625, "starfall", 0.5), (28.75, "starfall", 0), (28.76, "clear", 0), (29, "clear", 0), (30, "clear", 0) })
        {
            var now = rules.WeatherAt(5, 1000, 700, 9 * Day + hour * Hour);
            Assert.Equal((kind, kind == "clear" ? WeatherSource.None : WeatherSource.Sky), (now.Kind.Id, now.Source));
            Assert.Equal(intensity, now.Intensity, 1e-9);
        }
        // The night before the clock's 0 and the one it falls in.
        Assert.Equal(["clear", "starfall", "starfall", "starfall", "clear"], new[] { -28.1, -28 + 0.5, -19.5, -1, 4.9 }.Select(hour => At(rules, hour * Hour)));
        var byDay = Alone(new() { Kinds = ["starfall"], Skies = [new("starfall", 1) { FromHour = 9, ToHour = 11 }] });
        Assert.Equal(["clear", "starfall", "clear"], new[] { 8.9, 10, 11.1 }.Select(hour => At(byDay, hour * Hour)));
    }

    [Fact]
    public void ANightIsTheSameForEveryRegion()
    {
        // Three regions far apart: one sees a tenth of the nights, two a third; the third one's comes from another list and place.
        WeatherClimate Night(params ClimateSky[] skies) => new() { Kinds = ["starfall", "blood-moon"], Skies = skies };
        var world = new WeatherTestWorld([
            new("seldom", Night(new ClimateSky("starfall", 0.1)), 0, 0, 2240, 1400),
            new("often", Night(new ClimateSky("starfall", 1 / 3.0)), 10_000, 0, 12_240, 1400),
            new("both", Night(new("blood-moon", 0.1), new("starfall", 1 / 3.0)), 20_000, 0, 22_240, 1400)]);
        var rules = new WeatherRules(world, TestWeather.Kinds);
        int seldom = 0, often = 0, moons = 0, under = 0;
        const int nights = 6000;
        for (var night = 0; night < nights; night++)
        {
            var evening = night * Day + 22 * Hour;
            var (first, second, third) = (At(rules, evening), At(rules, evening, x: 11_000), At(rules, evening, x: 21_000));
            if (first == "starfall")
                Assert.Equal("starfall", second);
            Assert.Equal(third == "blood-moon" ? "blood-moon" : second, third);
            Assert.Equal((first, second, third), (At(rules, evening + 5 * Hour), At(rules, evening + 5 * Hour, x: 11_000), At(rules, evening + 5 * Hour, x: 21_000)));
            (seldom, often, moons) = (seldom + (first == "starfall" ? 1 : 0), often + (second == "starfall" ? 1 : 0), moons + (third == "blood-moon" ? 1 : 0));
            under += third == "blood-moon" && second == "starfall" ? 1 : 0;
        }
        Assert.InRange(seldom / (double)nights, 0.085, 0.115);
        Assert.InRange(often / (double)nights, 0.31, 0.357);
        Assert.InRange(moons / (double)nights, 0.085, 0.115);
        // The moon's nights are its own: a third of them are starry ones as of all.
        Assert.InRange(under / (double)moons, 0.27, 0.40);
    }

    [Fact]
    public void ANightIsTheSameWhateverHoursItsSkyHas()
    {
        // Seldom, from the evening on; often, one only after midnight and one from noon on (a day's length less an hour).
        WeatherRegion Night(string id, double left, ClimateSky sky) => new(id, new() { Kinds = ["starfall"], Skies = [sky] }, left, 0, left + 2240, 1400);
        var rules = new WeatherRules(new WeatherTestWorld([
            Night("evening", 0, new("starfall", 0.1)), Night("late", 10_000, new("starfall", 0.3) { FromHour = 0, ToHour = 4 }), Night("noon", 20_000, new("starfall", 0.3) { FromHour = 12, ToHour = 11 })]), TestWeather.Kinds);
        var nights = Enumerable.Range(-1500, 3000).Select(night => new[] { 1000, 11_000, 21_000 }.Select(x => At(rules, night * Day + 26 * Hour, x) == "starfall").ToArray()).ToList();
        Assert.InRange(nights.Count(night => night[0]), 240, 360);
        Assert.InRange(nights.Count(night => night[1]), 830, 970);
        Assert.All(nights, night => Assert.True((!night[0] || night[1]) && night[1] == night[2]));
    }

    [Fact]
    public void TheFirstSkyLiesOverTheOthersAndEasesInOverThem()
    {
        // Starfall from 20 to 5, an aurora over it from 22 to 2: each gives way and comes back within half an hour.
        var rules = Alone(new() { Kinds = ["aurora", "starfall"], Skies = [new("aurora", 1) { FromHour = 22, ToHour = 2 }, new("starfall", 1)] });
        foreach (var (hour, kind) in new[] { (21.0, "starfall"), (22, "starfall"), (22.05, "starfall"), (22.1, "clear"), (22.2, "clear"), (22.3, "aurora"), (24, "aurora"), (25.7, "aurora"), (25.8, "clear"), (25.97, "starfall"), (26, "starfall"), (28, "starfall") })
            Assert.Equal(kind, At(rules, 3 * Day + hour * Hour));
        Assert.All(Enumerable.Range(0, 240), minute => Assert.InRange(rules.WeatherAt(5, 1, 1, 22 * Hour + minute + 1).Intensity - rules.WeatherAt(5, 1, 1, 22 * Hour + minute).Intensity, -0.3, 0.3));
    }

    [Fact]
    public void ASkyShowsOnlyWhereTheNightWouldBeClear()
    {
        var climate = new WeatherClimate { Kinds = ["overcast", "light-rain", "fog", "starfall"], Fronts = [new("light-rain", 40)], Spells = [new("fog") { FromHour = 22, Chance = 0.5, MinHours = 4, MaxHours = 4 }], Skies = [new("starfall", 1)] };
        var (with, without) = (Alone(climate), Alone(climate with { Skies = [] }));
        var seen = new HashSet<string>();
        for (var night = 0; night < 2000; night++)
        {
            var (shown, bare) = (At(with, night * Day + 24 * Hour), At(without, night * Day + 24 * Hour));
            Assert.True(bare == "clear" ? shown is "starfall" or "clear" : shown == bare);
            seen.Add(shown);
        }
        Assert.Superset(new HashSet<string> { "overcast", "light-rain", "fog", "starfall" }, seen);
    }

    // Standing weather and the rule

    [Fact]
    public void AWanderingStrengthTakesTheSharesOfTheTimeItIsTurnedInto()
    {
        // The strength moves evenly from one even draw to the next: how often it lies below x, by adding up over the way.
        var table = WeatherRules.WanderShares;
        const int parts = 200_000;
        for (var i = 0; i < table.Length; i++)
        {
            var x = i / (double)(table.Length - 1);
            double sum = 0;
            for (var part = 0; part < parts; part++)
            {
                // Two even draws, stretched by a and b: how often their sum is at most x.
                var b = (part + 0.5) / parts;
                var a = 1 - b;
                double Square(double value) => value > 0 ? value * value : 0;
                sum += (x * x - Square(x - a) - Square(x - b) + Square(x - 1)) / (2 * a * b);
            }
            Assert.Equal(sum / parts, table[i], 2e-6);
        }
    }

    [Fact]
    public void WeatherThatStandsOverARegionTakesItsStepsSharesOfTheTime()
    {
        // 40 : 30 : 22 : 8 given as other numbers of the same proportion.
        var rules = Alone(new() { Kinds = ["overcast", "light-rain", "heavy-rain", "torrential-rain", "thunderstorm"], Standing = new(8, [new("light-rain", 20), new("heavy-rain", 15), new("torrential-rain", 11), new("thunderstorm", 4)]) });
        var counts = new Dictionary<string, int>();
        const int hours = 200_000;
        for (var hour = 0; hour < hours; hour++)
        {
            var now = rules.WeatherAt(5, 1000, 700, hour * Hour);
            Assert.Equal(WeatherSource.Standing, now.Source);
            counts[now.Kind.Id] = counts.GetValueOrDefault(now.Kind.Id) + 1;
        }
        foreach (var (kind, share) in new[] { ("light-rain", 0.40), ("heavy-rain", 0.30), ("torrential-rain", 0.22), ("thunderstorm", 0.08) })
            Assert.InRange(counts[kind] / (double)hours, share - 0.01, share + 0.01);
        // The whole region has one weather, which moves one way from each eighth hour to the next. Of three draws the middle
        // one is the greatest or the least two times in three: so often it turns there, and nowhere else.
        Assert.Equal(rules.WeatherAt(5, 1, 1, 777), rules.WeatherAt(5, 2000, 1300, 777));
        double Level(double minute) => rules.PointAt(5, 1000, 700, minute, out _).Level;
        var turns = 0;
        for (var stretch = -1500; stretch < 1500; stretch++)
        {
            var levels = Enumerable.Range(0, 9).Select(hour => Level((stretch * 8 + hour) * Hour)).ToArray();
            Assert.True(levels.SequenceEqual(levels.Order()) || levels.SequenceEqual(levels.OrderDescending()), $"turns within stretch {stretch}");
            turns += Math.Sign(levels[8] - levels[0]) != Math.Sign(Level((stretch * 8 + 16) * Hour) - levels[8]) ? 1 : 0;
        }
        Assert.InRange(turns / 3000.0, 0.62, 0.71);
    }

    [Fact]
    public void StandingRainAndASpellOfRainAreSnowAboveTheSnowLine()
    {
        string[] kinds = ["overcast", "light-rain", "heavy-rain", "torrential-rain", "thunderstorm", "snowfall", "blizzard"];
        var standing = new WeatherClimate { Kinds = kinds, Standing = new(8, [new("overcast", 1), new("light-rain", 1), new("heavy-rain", 1), new("torrential-rain", 1)]) };
        var spell = new WeatherClimate { Kinds = kinds, Spells = [new("heavy-rain") { EveryHours = 0 }] };
        string[] Seen(WeatherClimate climate, double height) => [.. Enumerable.Range(0, 2000).Select(hour => At(Alone(climate, height: height), hour * Hour)).Distinct().Order()];
        Assert.Equal(["heavy-rain", "light-rain", "overcast", "torrential-rain"], Seen(standing, 0.09));
        Assert.Equal(["overcast", "snowfall"], Seen(standing, 0.1));
        Assert.Equal(["blizzard", "overcast", "snowfall"], Seen(standing, 0.25));
        Assert.Equal(["heavy-rain"], Seen(spell, 0.09));
        Assert.Equal(["snowfall"], Seen(spell, 0.1));
        Assert.Equal(1, Alone(spell, height: 0.1).WeatherAt(5, 1000, 700, 0).Intensity);
        // A rule holds up there too.
        Assert.Equal(["light-rain"], Seen(new() { Kinds = kinds, Rule = new("light-rain", "light-rain") }, 0.3));
    }

    [Theory]
    // Standing rain is at least as strong as half a front: a faint gale doesn't clear it away, a whole one takes its place.
    [InlineData(0.3, "light-rain")]
    [InlineData(1, "gale")]
    public void AFrontTakesStandingWeathersPlaceWhereItIsTheStronger(double lettingIn, string kind)
    {
        // The least it can be, light rain at a strength near nothing, under gales let in so much from beside it.
        var climate = new WeatherClimate { Kinds = ["overcast", "light-rain", "gale"], Standing = new(8, [new("light-rain", 1)]), LettingIn = new Dictionary<string, double> { ["gale"] = lettingIn } };
        var rules = new WeatherRules(new WeatherTestWorld([new("rain", climate, 0, 0, 2240, 1400), new("gales", new() { Kinds = ["gale"], Fronts = [new("gale", 120)] }, -2240, 0, 0, 1400)]), TestWeather.Kinds, blendKilometres: 0);
        var seen = Enumerable.Range(0, 8000).Select(step => rules.WeatherAt(5, 100, 700, step * 97)).ToList();
        Assert.Contains(seen, now => now.Kind.Id == kind);
        Assert.All(seen, now => Assert.Equal(now.Kind.Id switch { "clear" => WeatherSource.None, "gale" => WeatherSource.Front, _ => WeatherSource.Standing }, now.Source));
        if (lettingIn < 0.35)
            Assert.All(seen, now => Assert.Equal("light-rain", now.Kind.Id));
    }

    [Fact]
    public void ARuleHoldsAtEveryHourAndIsAStepHeavierByNight()
    {
        // The rainlands of the made-up world: storms of its own and its neighbours' gales, sand and snow about it (WX15).
        var climate = TestWeather.Rainlands;
        WeatherRules With(ClimateRule rule) => new(TestWeather.World with { Regions = [.. TestWeather.World.Regions.Select(region => region.Id == "rainlands" ? region with { Climate = climate with { Rule = rule } } : region)] }, TestWeather.Kinds);
        string[] steps = ["light-rain", "heavy-rain", "torrential-rain", "thunderstorm"];
        var (ruled, even) = (TestWeather.Rules, With(climate.Rule! with { HeavierFromHour = 0, HeavierToHour = 0 }));
        var seen = new HashSet<string>();
        var random = new System.Random(4);
        for (var i = 0; i < 40_000; i++)
        {
            var (x, y, hour) = (-2484 + random.NextDouble() * 2240, random.NextDouble() * 1400, i % 24);
            var minute = random.Next(0, 3000) * Day + hour * Hour + random.Next(0, 60);
            var (now, bare) = (Array.IndexOf(steps, At(ruled, minute, x, y)), Array.IndexOf(steps, At(even, minute, x, y)));
            Assert.True(now >= 0 && bare >= 0, $"{At(ruled, minute, x, y)} at {x}, {y}, {minute}");
            // From 18 to 6 a step heavier, coming on in the hour before and going in the hour after.
            Assert.InRange(now, hour is >= 18 or < 6 ? Math.Min(3, bare + 1) : bare, hour is > 6 and < 17 ? bare : Math.Min(3, bare + 1));
            seen.Add($"{hour is >= 18 or < 6} {steps[now]}");
        }
        Assert.Equal(7, seen.Count); // Every step by day, all but the lightest by night.
    }

    [Fact]
    public void ARulesHeavierHoursEaseInAndOutOverAnHour()
    {
        var rules = Alone(new() { Kinds = ["overcast", "light-rain", "heavy-rain", "torrential-rain"], Rule = new("light-rain", "torrential-rain") { HeavierFromHour = 18, HeavierToHour = 6 } });
        // With nothing else in it: the least, and the next step's beginning by night. Light Rain's step is whole halfway.
        foreach (var (hour, kind, intensity) in new[] { (12.0, "light-rain", 0.0), (17, "light-rain", 0), (17.25, "light-rain", 0.5), (17.5, "light-rain", 1), (17.99, "light-rain", 1), (18, "heavy-rain", 0),
            (23, "heavy-rain", 0), (0, "heavy-rain", 0), (5.99, "heavy-rain", 0), (6.01, "light-rain", 1), (6.75, "light-rain", 0.5), (7, "light-rain", 0) })
        {
            var now = rules.WeatherAt(5, 1000, 700, 4 * Day + hour * Hour);
            Assert.Equal((kind, WeatherSource.Standing), (now.Kind.Id, now.Source));
            Assert.Equal(intensity, now.Intensity, 1e-6);
        }
    }

    [Fact]
    public void ARuleLeavesNothingBesideItsSteps()
    {
        // Gales, fog and snow all over it: only its own steps' weather counts, and nothing past the most it allows.
        var climate = new WeatherClimate
        {
            Kinds = ["overcast", "light-rain", "heavy-rain", "torrential-rain", "thunderstorm", "gale", "fog", "starfall"],
            Fronts = [new("gale", 60), new("thunderstorm", 60)], Spells = [new("fog") { MinHours = 12, MaxHours = 12 }], Skies = [new("starfall", 1)], Rule = new("light-rain", "heavy-rain"),
        };
        var rules = Alone(climate);
        var bare = Alone(climate with { Rule = null });
        var seen = new HashSet<(string, string)>();
        for (double minute = 0; minute < 300 * Day; minute += 37)
        {
            var (now, was) = (rules.WeatherAt(5, 1000, 700, minute), At(bare, minute));
            Assert.Equal(was is "heavy-rain" or "torrential-rain" or "thunderstorm" ? "heavy-rain" : "light-rain", now.Kind.Id);
            Assert.Equal(was == now.Kind.Id ? WeatherSource.Front : WeatherSource.Standing, now.Source);
            seen.Add((was, now.Kind.Id));
        }
        Assert.Equal(9, seen.Count);
    }

    [Fact]
    public void ARuleLeavesWhatItAllowsAsItIs()
    {
        // Between its least and its most, with no heavier hours: the same rain, as far up its step.
        var climate = new WeatherClimate { Kinds = TestWeather.Down("thunderstorm")[..^1], Fronts = [new("light-rain", 40), new("torrential-rain", 60), new("thunderstorm", 60)] };
        var (bare, ruled) = (Alone(climate), Alone(climate with { Rule = new("light-rain", "torrential-rain") }));
        var seen = new Dictionary<string, int>();
        for (var step = 0; step < 20_000; step++)
        {
            var (was, now) = (bare.WeatherAt(5, 1000, 700, step * 61), ruled.WeatherAt(5, 1000, 700, step * 61));
            if (was.Kind.Id is "clear" or "overcast" or "thunderstorm")
                continue;
            Assert.Equal((was.Kind.Id, was.Source), (now.Kind.Id, now.Source));
            Assert.Equal(was.Intensity, now.Intensity, 1e-9);
            seen[now.Kind.Id] = seen.GetValueOrDefault(now.Kind.Id) + (now.Intensity < 1 ? 1 : 0);
        }
        Assert.All(new[] { "light-rain", "heavy-rain", "torrential-rain" }, kind => Assert.True(seen[kind] > 50, $"{kind} {seen[kind]}"));
    }

    [Theory]
    // Hail eases to light rain: under the rule it is the light rain it eases to, a step heavier by night.
    [InlineData("hail", "light-rain", "light-rain", "heavy-rain")]
    [InlineData("light-rain", "light-rain", "light-rain", "heavy-rain")]
    // A mana storm eases to clouds, which the second rule allows and the first doesn't.
    [InlineData("mana-storm", "overcast", "overcast", "light-rain")]
    [InlineData("mana-storm", "light-rain", "light-rain", "heavy-rain")]
    [InlineData("thunderstorm", "light-rain", "torrential-rain", "torrential-rain")]
    public void UnderARuleAKindBesideItsStepsIsTheLastOneTheyShare(string kind, string least, string day, string night)
    {
        var climate = Always(kind) with { Rule = new(least, "torrential-rain") { HeavierFromHour = 18, HeavierToHour = 6 } };
        var rules = Alone(climate with { Kinds = [.. climate.Kinds, .. TestWeather.Down("torrential-rain")[..^1].Except(climate.Kinds)] });
        Assert.Equal((day, night), (At(rules, 12 * Hour), At(rules, 0)));
        // It is whole where the step is the kind's own or on its way, not just begun.
        if (day != least || kind is not "mana-storm" || least == "overcast")
            Assert.Equal((1, 1), (rules.WeatherAt(5, 1, 1, 12 * Hour).Intensity, rules.WeatherAt(5, 1, 1, 0).Intensity));
    }

    // Where it comes from

    [Fact]
    public void TheSourceIsTheTopmostLayerThatHasTheStepShown()
    {
        // Light rain that is always there under fronts of clouds: they lie on its way, so what falls is the spell's.
        var drizzle = Alone(new() { Kinds = ["overcast", "light-rain"], Fronts = [new("overcast", 60)], Spells = [new("light-rain") { EveryHours = 0 }] });
        Assert.All(Enumerable.Range(0, 3000), step => Assert.Equal(("light-rain", WeatherSource.Spell), (drizzle.WeatherAt(5, 1000, 700, step * 100).Kind.Id, drizzle.WeatherAt(5, 1000, 700, step * 100).Source)));
        // Clouds that are always there under fronts of rain: the front's rain and its clouds are the front's.
        var clouds = Alone(new() { Kinds = ["overcast", "light-rain"], Fronts = [new("light-rain", 60)], Spells = [new("overcast") { EveryHours = 0 }] });
        var seen = Enumerable.Range(0, 3000).Select(step => clouds.WeatherAt(5, 1000, 700, step * 100)).Select(now => (now.Kind.Id, now.Source)).ToHashSet();
        Assert.Equal([("light-rain", WeatherSource.Front), ("overcast", WeatherSource.Spell), ("overcast", WeatherSource.Front)], seen.Order());
        // The same clouds over the fronts: the rain is still the front's. And under a night's sky of rain, the sky's.
        var above = Alone(new() { Kinds = ["overcast", "light-rain"], Fronts = [new("light-rain", 60)], Spells = [new("overcast") { EveryHours = 0, OverFronts = true }] });
        seen = Enumerable.Range(0, 3000).Select(step => above.WeatherAt(5, 1000, 700, step * 100)).Select(now => (now.Kind.Id, now.Source)).ToHashSet();
        Assert.Equal([("light-rain", WeatherSource.Front), ("overcast", WeatherSource.Spell)], seen.Order());
        var night = Alone(new() { Kinds = ["overcast", "light-rain"], Skies = [new("light-rain", 1)], Spells = [new("overcast") { EveryHours = 0 }] });
        Assert.Equal([("overcast", WeatherSource.Spell), ("light-rain", WeatherSource.Sky)], new[] { 12, 24 }.Select(hour => night.WeatherAt(5, 1000, 700, hour * Hour)).Select(now => (now.Kind.Id, now.Source)));
    }

    [Fact]
    public void OverABorderTheSourceIsTheNearestRegionsThatHasTheStepShown()
    {
        // Heavy rain on both sides, always there on the left and standing on the right.
        var standing = new WeatherClimate { Kinds = ["overcast", "light-rain", "heavy-rain"], Standing = new(8, [new("heavy-rain", 1)]) };
        WeatherRules Beside(WeatherClimate left) => new(new WeatherTestWorld([new("left", left, 0, 0, 2240, 1400), new("right", standing, 2240, 0, 4480, 1400)]), TestWeather.Kinds);
        var rain = Beside(Always("heavy-rain"));
        for (var x = 1800; x < 2700; x += 7)
            Assert.Equal(("heavy-rain", x < 2240 ? WeatherSource.Spell : WeatherSource.Standing), (rain.WeatherAt(5, x, 700, x * 91).Kind.Id, rain.WeatherAt(5, x, 700, x * 91).Source));

        // Fog on the left out to 3 km before the border: where the rain reaches in over the fog's last steps, it is the right's.
        var fog = Beside(new() { Kinds = ["fog"], Spells = [new("fog") { EveryHours = 0, Within = new(2200 - 100 * TestWeather.Units, 700, 100) }] });
        var overFog = 0;
        for (var x = 1800; x < 2700; x++)
        {
            var now = fog.WeatherAt(5, x, 700, x * 91);
            Assert.Equal(now.Kind.Id switch { "clear" => WeatherSource.None, "fog" => WeatherSource.Spell, _ => WeatherSource.Standing }, now.Source);
            overFog += x < 2200 && now.Source == WeatherSource.Standing ? 1 : 0;
        }
        Assert.True(overFog > 5, $"{overFog}");
    }

    // Borders

    /// <summary>Two regions that touch at x = 1000, each with one weather of its own all the time.</summary>
    static WeatherRules Border(WeatherClimate left, WeatherClimate right, double blend = 30)
        => new(new WeatherTestWorld([new("left", left, 0, 0, 1000, 1400), new("right", right, 1000, 0, 2000, 1400)]), TestWeather.Kinds, blend);

    [Theory]
    // On the border both count alike: fog and frost meet at the clear sky. At d km one counts 1 / (2 − d / 30), so it shows
    // (three quarters) from 20 km on, and is whole from 30 on.
    [InlineData(30, 0, "clear", 0)]
    [InlineData(30, 19.99, "clear", 0)]
    [InlineData(30, 20.01, "fog", 0.0007)]
    [InlineData(30, 25, "fog", 0.4286)]
    [InlineData(30, 30, "fog", 1)]
    [InlineData(30, 60, "fog", 1)]
    [InlineData(15, 10.01, "fog", 0.0015)]
    [InlineData(15, 9.99, "clear", 0)]
    [InlineData(0, 0.01, "fog", 1)]
    public void ClimatesBlendOverABorder(double blend, double kilometres, string kind, double intensity)
    {
        var rules = Border(Always("fog"), Always("frost"), blend);
        var (left, right) = (rules.WeatherAt(5, 1000 - kilometres * TestWeather.Units, 700, 0), rules.WeatherAt(5, 1000 + kilometres * TestWeather.Units, 700, 0));
        Assert.Equal((kind, kind == "clear" ? "clear" : "frost"), (left.Kind.Id, right.Kind.Id));
        Assert.Equal(intensity, left.Intensity, 1e-4);
        Assert.Equal(intensity, right.Intensity, 1e-4);
        Assert.Equal(kind == "clear" ? WeatherSource.None : WeatherSource.Spell, left.Source);
    }

    [Fact]
    public void ThirtyKilometresIsWhatTheyBlendOverUnlessSaidOtherwise()
    {
        var world = new WeatherTestWorld([new("left", Always("fog"), 0, 0, 1000, 1400), new("right", Always("frost"), 1000, 0, 2000, 1400)]);
        var (plain, thirty) = (new WeatherRules(world, TestWeather.Kinds), new WeatherRules(world, TestWeather.Kinds, 30));
        Assert.All(Enumerable.Range(0, 200), step => Assert.Equal(thirty.WeatherAt(5, step * 10, 700, 0), plain.WeatherAt(5, step * 10, 700, 0)));
        Assert.Equal(30, WeatherRules.DefaultBlend);
    }

    [Fact]
    public void WhereTwoRegionsShareAStepTheBorderShowsIt()
    {
        // Miasma thins to fog: beside fog it is a faint miasma up to the border and no more than fog past it.
        var rules = Border(Always("marsh-miasma"), Always("fog"));
        Assert.Equal(["marsh-miasma", "marsh-miasma", "fog", "fog"], new[] { 40, 0.1, -0.1, -40 }.Select(km => At(rules, 0, 1000 - km * TestWeather.Units)));
        // The source is that of the region whose weather it is.
        var rain = Border(new() { Kinds = ["overcast", "light-rain"], Standing = new(8, [new("light-rain", 1)]) }, new() { Kinds = [] });
        Assert.All(Enumerable.Range(-40, 80), km => Assert.Equal(At(rain, 0, 1000 + km * TestWeather.Units) == "clear" ? WeatherSource.None : WeatherSource.Standing, rain.WeatherAt(5, 1000 + km * TestWeather.Units, 700, 0).Source));
        Assert.Equal(["light-rain", "overcast", "clear"], Enumerable.Range(-30, 60).Select(km => At(rain, 0, 1000 + km * TestWeather.Units)).Distinct());
    }

    [Fact]
    public void ARuledRegionsWeatherRunsOutOverItsBorderAndNothingRunsIn()
    {
        var rules = Border(new() { Kinds = ["overcast", "light-rain"], Rule = new("light-rain", "light-rain") }, Always("fog"));
        Assert.All(Enumerable.Range(0, 75), step => Assert.Equal("light-rain", At(rules, 0, step * TestWeather.Units)));
        Assert.Equal("light-rain", At(rules, 0, 1000 - 1e-6));
        // It counts 1 − d / 30 beyond, against the fog's d / 30: overcast from there (0.9 = Light Rain's beginning, less the
        // fog's pull), the clear sky between, fog once 1.9 · d / 30 passes 1.4.
        Assert.Equal(["overcast", "clear", "clear", "fog", "fog"], new[] { 0.1, 8, 22, 22.2, 31 }.Select(km => At(rules, 0, 1000 + km * TestWeather.Units)));
    }

    [Fact]
    public void TwoRegionsWithRulesEaseIntoEachOther()
    {
        // The same rule on both sides of a gap, their standing storms each its own: never two steps apart on the line between.
        var climate = TestWeather.Rainlands with { Fronts = [] };
        var rules = new WeatherRules(new WeatherTestWorld([new("one", climate, 0, 0, 2240, 1400), new("two", climate, 2484, 0, 4724, 1400)]), TestWeather.Kinds);
        var far = 0;
        for (var stretch = 0; stretch < 4000; stretch++)
        {
            var minute = stretch * 480 + 720;
            var (left, right) = (At(rules, minute, 2361.99), At(rules, minute, 2362.01));
            Assert.InRange(TestWeather.StepsBetween(left, right), 0, 1);
            Assert.All(new[] { left, right }, kind => Assert.InRange(TestWeather.Down(kind).Count, 3, 6));
            far += TestWeather.StepsBetween(At(rules, minute, 1000), At(rules, minute, 3700)) > 1 ? 1 : 0;
        }
        Assert.True(far > 400, $"{far}");
    }

    [Fact]
    public void APointBelongsToTheNearestRegionTheFirstOfEquals()
    {
        // A gap from 1000 to 1200, as the continent's rectangles have.
        var (fog, frost) = (new WeatherRegion("fog", Always("fog"), 0, 0, 1000, 1400), new WeatherRegion("frost", Always("frost"), 1200, 0, 2200, 1400));
        var (one, other) = (new WeatherRules(new WeatherTestWorld([fog, frost]), TestWeather.Kinds, 0), new WeatherRules(new WeatherTestWorld([frost, fog]), TestWeather.Kinds, 0));
        Assert.Equal(("fog", "frost"), (At(one, 0, 1100), At(other, 0, 1100)));
        foreach (var rules in new[] { one, other })
        {
            Assert.Equal(["fog", "fog", "frost", "frost"], new[] { -5000.0, 1099, 1101, 9000 }.Select(x => At(rules, 0, x)));
            // By the way to the rectangle, not to its middle: past a corner the nearer side counts.
            Assert.Equal(["fog", "frost"], new[] { 1099.0, 1101 }.Select(x => At(rules, 0, x, y: 5000)));
        }
        Assert.Equal("clear", At(new WeatherRules(new WeatherTestWorld([]), TestWeather.Kinds), 0));
    }

    // What someone set

    [Fact]
    public void WeatherSomeoneSetHoldsOverEverything()
    {
        WeatherOverride[] set =
        [
            new("gale", new(-1000, 700, 20), 1000, 2000),
            new("clear", new(-1000, 700, 5), 1500, 1600),
            new("snowfall", new(5000, 5000, 1), 0, 9000),
        ];
        WeatherNow At(double km, double minute) => TestWeather.Rules.WeatherAt(5, -1000 + km * TestWeather.Units, 700, minute, set);
        Assert.Equal(new(TestWeather.Kind("gale"), 1, WeatherSource.Override), At(19.99, 1000));
        Assert.Equal(new(TestWeather.Kind("gale"), 1, WeatherSource.Override), At(0, 1999.9));
        // The last one given, even the clear sky, and even where it always rains.
        Assert.Equal(new(TestWeather.Kind("clear"), 0, WeatherSource.Override), At(4, 1500));
        Assert.Equal("gale", At(6, 1550).Kind.Id);
        Assert.Equal("gale", At(4, 1600).Kind.Id);
        foreach (var (km, minute) in new[] { (20.01, 1500.0), (0, 999.9), (0, 2000) })
            Assert.Equal(TestWeather.Rules.WeatherAt(5, -1000 + km * TestWeather.Units, 700, minute), At(km, minute));
        // A kind that isn't there any more (its mod is gone) counts for nothing; what was set before it still holds.
        set = [set[0], new("rain-of-frogs", new(-1000, 700, 20), 1000, 2000)];
        Assert.Equal("gale", At(0, 1500).Kind.Id);
        set = [set[1]];
        Assert.Equal(TestWeather.Rules.WeatherAt(5, -1000, 700, 1500), At(0, 1500));
    }

    [Fact]
    public void TheWeatherSlowsATravellerByItsKindAndTheRoad()
    {
        var blizzard = TestWeather.Kind("blizzard");
        Assert.Equal((0.6, 0.5), (WeatherRules.Slowdown(blizzard, onRoad: true), WeatherRules.Slowdown(blizzard, onRoad: false)));
        var speeds = new HashSet<double>();
        for (double minute = 0; minute < 60 * Day; minute += 60)
            foreach (var y in new[] { -1200.0, 700 })
            {
                var kind = TestWeather.Rules.WeatherAt(5, 1000, y, minute).Kind;
                Assert.Equal(kind.RoadSpeed, TestWeather.Rules.SlowdownAt(5, 1000, y, minute, onRoad: true));
                Assert.Equal(kind.OffRoadSpeed, TestWeather.Rules.SlowdownAt(5, 1000, y, minute, onRoad: false));
                speeds.Add(kind.OffRoadSpeed);
            }
        Assert.Superset(new HashSet<double> { 1, 0.85, 0.75, 0.5 }, speeds);
        Assert.Equal(0.5, TestWeather.Rules.SlowdownAt(5, 1000, 700, 0, onRoad: false, [new("blizzard", new(1000, 700, 1), 0, 1)]));
    }
}
