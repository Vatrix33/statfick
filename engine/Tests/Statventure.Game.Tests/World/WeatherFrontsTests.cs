using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests;

/// <summary>
/// The weather's fronts (GM4 step A3; Docs/Game/World.md, "A front" and "How it works", A3): how often and where they form, how
/// they drift, gather and die away, and what a place under one gets, worked out again from the fronts' own numbers
/// (<see cref="WeatherRules.FrontsAt"/>) by the design's words: strength × (1 − (distance / radius)²), then the steps.
/// </summary>
public class WeatherFrontsTests
{
    const double Day = 1440;

    /// <summary>A lone region of the continent's own size with one climate.</summary>
    static WeatherRules Alone(WeatherClimate climate, Func<double, double, double>? height = null)
        => new(new WeatherTestWorld([new("alone", climate, 0, 0, 2240, 1400)]) { Height = height ?? ((_, _) => 0) }, TestWeather.Kinds);

    static WeatherClimate Forming(string kind, double perThirtyDays = 20) => new() { Kinds = TestWeather.Down(kind)[..^1], Fronts = [new(kind, perThirtyDays)] };

    /// <summary>Every front born in the first days, by its first sight at or after its birth.</summary>
    static List<(WeatherFront Front, double Minute)> All(WeatherRules rules, int days, double every = 180, ulong seed = 5)
    {
        var fronts = new Dictionary<ulong, (WeatherFront, double)>();
        for (double minute = 0; minute < days * Day; minute += every)
            foreach (var front in rules.FrontsAt(seed, minute))
                if (front.Born >= 0)
                    fronts.TryAdd(front.Id, (front, minute));
        return [.. fronts.Values];
    }

    static double StrengthAt(WeatherFront front, double x, double y)
        => front.Strength * (1 - ((x - front.X) * (x - front.X) + (y - front.Y) * (y - front.Y)) / (front.Radius * front.Radius));

    /// <summary>
    /// What a front's strength at a place shows by the design's words: nothing under a tenth, then the lighter steps over
    /// the edge's share of the rest, by their rings, then the kind itself. Null within a hair of where two meet.
    /// </summary>
    static string? Shows(string kind, double strength)
    {
        var lighter = TestWeather.Down(kind)[1..^1];
        lighter.Reverse();
        var rings = lighter.Sum(step => TestWeather.Kind(step).Ring);
        var (shown, from) = ("clear", 0.1);
        foreach (var step in lighter)
        {
            if (Math.Abs(strength - from) < 1e-9)
                return null;
            if (strength < from)
                return shown;
            (shown, from) = (step, from + 0.9 * TestWeather.Kind(kind).Front!.Edge * TestWeather.Kind(step).Ring / rings);
        }
        return Math.Abs(strength - from) < 1e-9 ? null : strength < from ? shown : kind;
    }

    [Theory]
    [InlineData("heavy-rain", 6)]
    [InlineData("gale", 45)]
    [InlineData("hail", 118)]
    public void ARegionFormsItsFrontsAsOftenAsItsClimateSays(string kind, double perThirtyDays)
    {
        const int days = 3000;
        var expected = days / 30.0 * perThirtyDays;
        // Each stretch is a draw of its own, so the count strays by its root; four times that.
        Assert.InRange(All(Alone(Forming(kind, perThirtyDays)), days).Count, expected - 4 * Math.Sqrt(expected), expected + 4 * Math.Sqrt(expected));
    }

    [Fact]
    public void AClimateThatFormsNoneHasNone() => Assert.Empty(All(Alone(Forming("gale", 0)), 300));

    [Fact]
    public void FrontsAreBornAllOverTheirRegionAndDriftEvenly()
    {
        var rules = Alone(Forming("light-rain", 60));
        var fronts = All(rules, 1500);
        var births = fronts.Select(front => (X: front.Front.X - front.Front.VelocityX * (front.Minute - front.Front.Born), Y: front.Front.Y - front.Front.VelocityY * (front.Minute - front.Front.Born))).ToList();
        Assert.All(births, birth => Assert.True(birth is { X: >= -1e-6 and <= 2240.000001, Y: >= -1e-6 and <= 1400.000001 }));
        for (var quarter = 0; quarter < 4; quarter++)
        {
            Assert.InRange(births.Count(birth => (int)(birth.X / 560) == quarter) / (double)births.Count, 0.21, 0.29);
            Assert.InRange(births.Count(birth => (int)(birth.Y / 350) == quarter) / (double)births.Count, 0.21, 0.29);
        }
        var (first, minute) = fronts[7];
        var later = rules.FrontsAt(5, minute + 300).Single(front => front.Id == first.Id);
        Assert.Equal(first.X + 300 * first.VelocityX, later.X, 1e-6);
        Assert.Equal(first.Y + 300 * first.VelocityY, later.Y, 1e-6);
    }

    [Fact]
    public void FrontsAreBornAtAnyMinuteOfTheirSixHours()
    {
        var births = All(Alone(Forming("light-rain", 60)), 1500).Select(front => front.Front.Born / 360 % 1).ToList();
        for (var quarter = 0; quarter < 4; quarter++)
            Assert.InRange(births.Count(birth => (int)(birth * 4) == quarter) / (double)births.Count, 0.21, 0.29);
    }

    [Fact]
    public void AKindsFrontsAndSpellsAreDrawnApart()
    {
        // The rain's fronts form far off, its spells here, both in half of the same six hours: one says nothing of the other.
        var rules = Alone(new()
        {
            Kinds = ["overcast", "light-rain"], Fronts = [new("light-rain", 60) { From = new(1e6, 1e6, 10) }],
            Spells = [new("light-rain") { EveryHours = 6, Chance = 0.5, MinHours = 6, MaxHours = 6 }],
        });
        var formed = All(rules, 1000).Select(front => (int)Math.Floor(front.Front.Born / 360)).ToHashSet();
        var alike = Enumerable.Range(0, 4000).Count(stretch => formed.Contains(stretch) == (rules.WeatherAt(5, 1000, 700, stretch * 360 + 180).Kind.Id == "light-rain"));
        Assert.InRange(alike / 4000.0, 0.46, 0.54);
    }

    [Fact]
    public void RainIsTheFrontsOnlyWhereItReachesThatFar()
    {
        // Heavy rain that is always there, under fronts of heavy rain whose edges are clouds and light rain.
        var climate = Forming("heavy-rain", 100);
        var rules = Alone(climate with { Spells = [new("heavy-rain") { EveryHours = 0 }] });
        var (front, spell) = (0, 0);
        for (var step = 0; step < 6000; step++)
        {
            var minute = step * 100 + 0.5;
            var steps = rules.FrontsAt(5, minute).Select(now => Shows("heavy-rain", StrengthAt(now, 1000, 700))).ToList();
            var now = rules.WeatherAt(5, 1000, 700, minute);
            Assert.Equal(("heavy-rain", steps.Contains("heavy-rain") ? WeatherSource.Front : WeatherSource.Spell), (now.Kind.Id, now.Source));
            (front, spell) = steps.Contains("heavy-rain") ? (front + 1, spell) : (front, spell + (steps.Contains("light-rain") ? 1 : 0));
        }
        Assert.True(front > 100 && spell > 100, $"{front} {spell}");
    }

    [Fact]
    public void SizeSpeedAndLifeAreDrawnFromTheKindsRanges()
    {
        var fronts = All(Alone(Forming("light-rain", 60)), 1500).Select(front => front.Front).ToList();
        Even(fronts.Select(front => front.Radius / TestWeather.Units), 90, 165);
        Even(fronts.Select(front => Math.Sqrt(front.VelocityX * front.VelocityX + front.VelocityY * front.VelocityY) * 60 / TestWeather.Units), 13, 22);
        Even(fronts.Select(front => front.Life / 60), 24, 51);

        static void Even(IEnumerable<double> values, double least, double most)
        {
            var shares = values.Select(value => (value - least) / (most - least)).ToList();
            Assert.All(shares, share => Assert.InRange(share, -1e-9, 1 + 1e-9));
            for (var quarter = 0; quarter < 4; quarter++)
                Assert.InRange(shares.Count(share => (int)(share * 4) == quarter) / (double)shares.Count, 0.21, 0.29);
        }
    }

    [Fact]
    public void FrontsGoWithTheWindTurningAsideAsFarAsItSays()
    {
        // The wind's length is nothing; it blows to the south-west here.
        var climate = Forming("light-rain", 60) with { Wind = new(-3, 4, 0.4) };
        var turns = All(Alone(climate), 1500).Select(front => front.Front).Select(front =>
        {
            var along = (-3 * front.VelocityX + 4 * front.VelocityY) / 5;
            Assert.True(along > 0);
            return (-4 * front.VelocityX + -3 * front.VelocityY) / 5 / along;
        }).ToList();
        Assert.All(turns, turn => Assert.InRange(turn, -0.4 - 1e-9, 0.4 + 1e-9));
        for (var quarter = 0; quarter < 4; quarter++)
            Assert.InRange(turns.Count(turn => (int)((turn + 0.4) / 0.2) == quarter) / (double)turns.Count, 0.21, 0.29);
    }

    [Fact]
    public void SomeAreBornAtOnePlaceAndRunAgainstTheWind()
    {
        var climate = new WeatherClimate { Kinds = ["ashfall"], Fronts = [new("ashfall", 60) { From = new(3000, -200, 5), Against = 0.25 }] };
        var fronts = All(Alone(climate), 1500);
        var from = fronts.Select(front => (X: (front.Front.X - front.Front.VelocityX * (front.Minute - front.Front.Born) - 3000) / (5 * TestWeather.Units),
            Y: (front.Front.Y - front.Front.VelocityY * (front.Minute - front.Front.Born) + 200) / (5 * TestWeather.Units))).ToList();
        Assert.All(from, at => Assert.True(at.X * at.X + at.Y * at.Y <= 1 + 1e-6));
        // Evenly over the circle: half of it lies within √½ of its radius, and as much on each side of its middle.
        Assert.InRange(from.Count(at => at.X * at.X + at.Y * at.Y < 0.5) / (double)from.Count, 0.46, 0.54);
        Assert.InRange(from.Count(at => at.X < 0) / (double)from.Count, 0.46, 0.54);
        Assert.InRange(from.Count(at => at.Y < 0) / (double)from.Count, 0.46, 0.54);
        Assert.InRange(fronts.Count(front => front.Front.VelocityX < 0) / (double)fronts.Count, 0.22, 0.28);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.05, 0.25)]
    [InlineData(0.1, 0.5)]
    [InlineData(0.2, 1)]
    [InlineData(0.4, 1)]
    [InlineData(0.6, 1)]
    [InlineData(0.8, 0.5)]
    [InlineData(0.95, 0.125)]
    [InlineData(1, 0)]
    public void AFrontGathersOverAFifthOfItsLifeHoldsAndDiesAwayOverTheLastTwoFifths(double share, double strength)
    {
        var rules = Alone(Forming("light-rain"));
        foreach (var (front, _) in All(rules, 60))
        {
            var now = rules.FrontsAt(5, front.Born + front.Life * share).SingleOrDefault(same => same.Id == front.Id);
            // A tenth of the last digits may lie either side of the ends, where there is nothing to see.
            Assert.Equal(strength, now?.Strength ?? 0, 1e-9);
            if (now is not null)
                Assert.Equal((front.Radius, front.Born, front.Life, front.Kind, front.Region), (now.Radius, now.Born, now.Life, now.Kind, "alone"));
        }
    }

    [Theory]
    [InlineData(0.15, 0.4)]
    [InlineData(0.3, 0.6)]
    [InlineData(0.6, 1)]
    [InlineData(0.9, 1)]
    public void ASpreadingFrontGrowsFromAFifthOfItsSizeUntilItDiesAway(double share, double radius)
    {
        var rules = Alone(Forming("heavy-ash", 10));
        var fronts = All(rules, 90);
        Assert.NotEmpty(fronts);
        foreach (var (front, _) in fronts)
        {
            var whole = rules.FrontsAt(5, front.Born + front.Life * 0.7).Single(same => same.Id == front.Id).Radius;
            Assert.InRange(whole / TestWeather.Units, 480, 500);
            Assert.Equal(whole * radius, rules.FrontsAt(5, front.Born + front.Life * share).Single(same => same.Id == front.Id).Radius, 1e-6);
        }
    }

    [Theory]
    [InlineData("overcast")]
    [InlineData("heavy-rain")]
    [InlineData("thunderstorm")]
    [InlineData("sandstorm")]
    [InlineData("hail")]
    public void APlaceGetsTheStepItsStrongestFrontReachesThere(string kind)
    {
        var rules = Alone(Forming(kind, 60));
        var random = new System.Random(1);
        var seen = new HashSet<string>();
        for (var i = 0; i < 4000; i++)
        {
            var (x, y, minute) = (random.NextDouble() * 2240, random.NextDouble() * 1400, random.Next(0, 400_000));
            var strength = rules.FrontsAt(5, minute).Select(front => StrengthAt(front, x, y)).Append(0).Max();
            if (Shows(kind, strength) is not { } shown)
                continue;
            var now = rules.WeatherAt(5, x, y, minute);
            Assert.Equal((shown, shown == "clear" ? WeatherSource.None : WeatherSource.Front), (now.Kind.Id, now.Source));
            seen.Add(shown);
            // Its own step: from 0 where it begins to 1 halfway to the front's full strength.
            if (shown == kind)
            {
                var from = kind == "overcast" ? 0.1 : 0.1 + 0.9 * 0.4;
                Assert.Equal(Math.Min(1, 2 * (strength - from) / (1 - from)), now.Intensity, 1e-9);
            }
        }
        Assert.Equal(TestWeather.Down(kind).ToHashSet(), seen);
    }

    [Fact]
    public void ARingEndsWhereItsStepDoes()
    {
        var rules = Alone(Forming("thunderstorm", 4));
        int rings = 0, whole = 0;
        for (double minute = 0; minute < 600 * Day; minute += 200)
        {
            var fronts = rules.FrontsAt(5, minute);
            if (fronts.Count != 1)
                continue; // One alone: no other covers its rings.
            var front = fronts[0];
            var steps = TestWeather.Down("thunderstorm")[..^1];
            steps.Reverse();
            Assert.Equal(steps[..front.Rings.Count], front.Rings.Select(ring => ring.Kind.Id));
            if (front.Rings.Count == steps.Count)
                whole++;
            // A front too weak for a step doesn't show it at its middle either.
            if (front.Strength is > 0.11 and < 0.99)
                Assert.Equal(front.Rings.Count == 0 ? "clear" : front.Rings[^1].Kind.Id, rules.WeatherAt(5, front.X, front.Y, minute).Kind.Id);
            for (var i = 0; i < front.Rings.Count; i++)
            {
                Assert.True(front.Rings[i].Radius <= (i == 0 ? front.Radius : front.Rings[i - 1].Radius));
                if (front.Rings[i].Radius < 1)
                    continue;
                Assert.Equal(front.Rings[i].Kind, rules.WeatherAt(5, front.X, front.Y - front.Rings[i].Radius * (1 - 1e-6), minute).Kind);
                Assert.Equal(i == 0 ? rules.Clear : front.Rings[i - 1].Kind, rules.WeatherAt(5, front.X, front.Y - front.Rings[i].Radius * (1 + 1e-6), minute).Kind);
                rings++;
            }
        }
        Assert.True(rings > 200 && whole > 20, $"{rings} rings, {whole} whole fronts");
    }

    [Fact]
    public void FrontsComeInTheOrderTheyWereBornAndOnlyWhileTheyLive()
    {
        for (double minute = 0; minute < 200 * Day; minute += 777)
        {
            var fronts = TestWeather.Rules.FrontsAt(3, minute);
            Assert.Equal(fronts.OrderBy(front => front.Born).Select(front => front.Id), fronts.Select(front => front.Id));
            Assert.All(fronts, front => Assert.True(front.Born < minute && minute < front.Born + front.Life && front.Strength is > 0 and <= 1));
            Assert.Equal(fronts.Count, fronts.Select(front => front.Id).Distinct().Count());
        }
    }

    [Fact]
    public void RainIsSnowAboveTheSnowLine()
    {
        // The same storms over the same places; only the height differs.
        var climate = new WeatherClimate { Kinds = ["overcast", "light-rain", "heavy-rain", "torrential-rain", "thunderstorm", "snowfall", "blizzard"], Fronts = [new("thunderstorm", 60)] };
        Dictionary<string, string> snow = new() { ["light-rain"] = "snowfall", ["heavy-rain"] = "snowfall", ["torrential-rain"] = "snowfall", ["thunderstorm"] = "snowfall" };
        Dictionary<string, string> blizzard = new(snow) { ["torrential-rain"] = "blizzard", ["thunderstorm"] = "blizzard" };
        foreach (var (height, falls) in new[] { (0.0999, []), (0.10, snow), (0.2499, snow), (0.25, blizzard), (0.7, blizzard) })
            Assert.True(Turns("thunderstorm", Alone(climate), Alone(climate, (_, _) => height), falls) == 5);

        // Where it snows but never storms, and where it never snows: the storm is what it is below.
        var mild = climate with { Kinds = [.. climate.Kinds.Where(kind => kind != "blizzard")] };
        Assert.True(Turns("thunderstorm", Alone(mild), Alone(mild, (_, _) => 0.7), snow) == 5);
        var warm = climate with { Kinds = [.. mild.Kinds.Where(kind => kind != "snowfall")] };
        Assert.True(Turns("thunderstorm", Alone(warm), Alone(warm, (_, _) => 0.7), []) == 5);
    }

    [Fact]
    public void WhereFrontsOverlapTheStrongestShowsThere()
    {
        // Rain of two kinds and gales. Wherever the gales' strengths and the rains' lie well apart (three tenths and more),
        // the stronger side shows whole, and of two rains the further step, whichever of them is the stronger.
        var rules = Alone(new() { Kinds = ["overcast", "light-rain", "heavy-rain", "gale"], Fronts = [new("light-rain", 60), new("heavy-rain", 60), new("gale", 120)] });
        var random = new System.Random(4);
        int gales = 0, rains = 0, rainOverRain = 0;
        for (var i = 0; i < 60_000; i++)
        {
            var (x, y, minute) = (random.NextDouble() * 2240, random.NextDouble() * 1400, random.Next(0, 4_000_000));
            var here = rules.FrontsAt(5, minute).Select(front => (Kind: front.Kind.Id, Strength: StrengthAt(front, x, y))).Where(front => front.Strength > 0).ToList();
            var (wind, wet) = (here.Where(front => front.Kind == "gale").ToList(), here.Where(front => front.Kind != "gale").ToList());
            if (wind.Count == 0 || wet.Count == 0)
                continue;
            var windy = wet.Max(front => front.Strength) <= 0.699 * wind.Min(front => front.Strength);
            if (!windy && !(wind.Max(front => front.Strength) <= 0.699 * wet.Min(front => front.Strength)))
                continue;
            var steps = (windy ? wind : wet).Select(front => Shows(front.Kind, front.Strength)).ToList();
            if (steps.Contains(null))
                continue;
            Assert.Equal(steps.MaxBy(step => TestWeather.Down(step!).Count), rules.WeatherAt(5, x, y, minute).Kind.Id);
            (gales, rains) = (gales + (windy ? 1 : 0), rains + (windy ? 0 : 1));
            rainOverRain += !windy && wet.MaxBy(front => front.Strength).Kind == "light-rain" && steps.Contains("heavy-rain") ? 1 : 0;
        }
        Assert.True(gales > 300 && rains > 300 && rainOverRain > 20, $"{gales} gales, {rains} rains, {rainOverRain} heavier rains under a stronger light one");
    }

    [Fact]
    public void AFrontIsThereFromItsBirthToItsEnd()
    {
        // On both sides of the clock's 0: what lives on is there the next time too, and what is there was there before.
        var most = 0;
        for (double minute = -150 * Day; minute < 150 * Day; minute += 333)
        {
            var (now, then) = (TestWeather.Rules.FrontsAt(3, minute), TestWeather.Rules.FrontsAt(3, minute + 333));
            Assert.Equal(now.Where(front => front.Born + front.Life > minute + 333).Select(front => front.Id), then.Where(front => front.Born < minute).Select(front => front.Id));
            most = Math.Max(most, now.Count);
        }
        Assert.InRange(most, 6, 60);
    }

    [Theory]
    // It never rains in a desert: a storm is its clouds, and nothing at all where there are none (the rain shadow, W5).
    [InlineData("thunderstorm", "overcast gale", "light-rain>overcast heavy-rain>overcast torrential-rain>overcast thunderstorm>overcast")]
    [InlineData("thunderstorm", "gale", "overcast>clear light-rain>clear heavy-rain>clear torrential-rain>clear thunderstorm>clear")]
    [InlineData("thunderstorm", "overcast light-rain heavy-rain", "torrential-rain>heavy-rain thunderstorm>heavy-rain")]
    [InlineData("sandstorm", "gale", "sandstorm>gale")]
    // Snow is rain where it never snows, and clouds where it doesn't rain either.
    [InlineData("blizzard", "overcast light-rain", "snowfall>light-rain blizzard>light-rain")]
    [InlineData("blizzard", "overcast light-rain snowfall", "blizzard>snowfall")]
    [InlineData("blizzard", "overcast", "snowfall>overcast blizzard>overcast")]
    public void AStepAClimateDoesNotHaveEasesUntilOneFits(string kind, string has, string falls)
    {
        // The front forms in the region beside, which has them all.
        WeatherRules Beside(string[] kinds) => new(new WeatherTestWorld(
            [new("home", Forming(kind, 60), 0, 0, 2240, 1400), new("beside", new() { Kinds = kinds }, 2240, 0, 4480, 1400)]), TestWeather.Kinds, blendKilometres: 0);
        var map = falls.Split(' ').Select(fall => fall.Split('>')).ToDictionary(fall => fall[0], fall => fall[1]);
        Assert.Equal(TestWeather.Down(kind).Count - 1, Turns(kind, Beside([.. TestWeather.Down(kind)[..^1]]), Beside(has.Split(' ')), map, 2240));
    }

    /// <summary>Asks both rules at the same places and minutes: what the first shows, the second shows as <paramref name="falls"/> says. How many steps of the kind were seen.</summary>
    static int Turns(string kind, WeatherRules all, WeatherRules changed, Dictionary<string, string> falls, double left = 0)
    {
        var random = new System.Random(2);
        var seen = new HashSet<string>();
        for (var i = 0; i < 4000; i++)
        {
            var (x, y, minute) = (left + 1 + random.NextDouble() * 1000, random.NextDouble() * 1400, random.Next(0, 400_000));
            var was = all.WeatherAt(5, x, y, minute).Kind.Id;
            Assert.Equal(falls.GetValueOrDefault(was, was), changed.WeatherAt(5, x, y, minute).Kind.Id);
            if (was != "clear")
                seen.Add(was);
        }
        Assert.Subset(TestWeather.Down(kind).ToHashSet(), seen);
        return seen.Count;
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("overcast=0.5", 0.5)]
    [InlineData("light-rain=0.3", 0.3)]
    [InlineData("overcast=0.5 light-rain=0.8", 0.8)]
    [InlineData("overcast=0 heavy-rain=0.6", 0.6)]
    [InlineData("overcast=0", 0)]
    [InlineData("gale=0 thunderstorm=0", 1)]
    public void ARegionLetsInAsMuchOfTheOthersFrontsAsItsClimateSays(string lettingIn, double share)
    {
        var letting = lettingIn.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(kind => kind.Split('=')).ToDictionary(kind => kind[0], kind => double.Parse(kind[1], System.Globalization.CultureInfo.InvariantCulture));
        // Both let as much in; the fronts are the first one's own, which come over it whole.
        var home = Forming("heavy-rain", 60) with { LettingIn = letting };
        var rules = new WeatherRules(new WeatherTestWorld([new("home", home, 0, 0, 2240, 1400), new("beside", new() { Kinds = home.Kinds, LettingIn = letting }, 2240, 0, 4480, 1400)]), TestWeather.Kinds, blendKilometres: 0);
        var random = new System.Random(3);
        var seen = new HashSet<string>[] { [], [] };
        for (var i = 0; i < 4000; i++)
        {
            var (x, y, minute) = (random.NextDouble() * 4480, random.NextDouble() * 1400, random.Next(0, 400_000));
            var strength = rules.FrontsAt(5, minute).Select(front => StrengthAt(front, x, y)).Append(0).Max() * (x < 2240 ? 1 : share);
            if (Shows("heavy-rain", strength) is not { } shown)
                continue;
            Assert.Equal(shown, rules.WeatherAt(5, x, y, minute).Kind.Id);
            seen[x < 2240 ? 0 : 1].Add(shown);
        }
        Assert.Equal(4, seen[0].Count);
        Assert.Equal(share == 0 ? 1 : share < 0.46 ? 3 : 4, seen[1].Count);
    }
}
