using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Statventure.Game.Data.World.Weather;
using static Statventure.Game.Tests.World.Weather.WeatherTestWorld;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>The weather's rules as a whole (<see cref="WeatherRules"/>): worked out from the seed alone, whatever is asked before, beside or around it.</summary>
public class WeatherRulesTests
{
    const ulong Seed = 0xF00DFACE12345678;
    const double Day = 1440;

    static readonly WeatherTestWorld World = new(Regions);

    static WeatherPoint[] Places => [.. Regions.SelectMany(region => new[] { World.At(region.Id, 0.5, 0.5), World.At(region.Id, 0.04, 0.3), World.At(region.Id, 0.7, 0.96) })];

    [Fact]
    public void TheSameSeedGivesTheSameWeatherInAnyOrderAndAfterAReload()
    {
        var asked = (from place in Places from minute in Enumerable.Range(0, 300) select (Place: place, Minute: minute * 211.0)).ToArray();
        var rules = Rules();
        var first = asked.Select(ask => rules.WeatherAt(Seed, ask.Place, ask.Minute)).ToArray();
        Assert.True(first.Select(answer => answer.Kind.Id).Distinct().Count() > 12);

        // the other way round, with other seeds and far-away times asked in between
        for (var i = asked.Length - 1; i >= 0; i--)
        {
            if (i % 7 == 0)
                rules.WeatherAt(Seed + 1, asked[i].Place, asked[i].Minute);
            if (i % 11 == 0)
                rules.WeatherAt(Seed, asked[i].Place, asked[i].Minute + 5000 * Day);
            Assert.Equal(first[i], rules.WeatherAt(Seed, asked[i].Place, asked[i].Minute));
        }
        // rules made anew, as after a reload, asked for one minute only
        for (var i = 0; i < asked.Length; i += 97)
            Assert.Equal(first[i], Rules().WeatherAt(Seed, asked[i].Place, asked[i].Minute));
        // another seed has other weather
        Assert.True(asked.Where((ask, i) => rules.WeatherAt(Seed + 1, ask.Place, ask.Minute).Kind != first[i].Kind).Count() > asked.Length / 4);
    }

    [Fact]
    public void AskedFromManyThreadsAtOnceTheAnswersAreTheSame()
    {
        WeatherRules rules = Rules(), other = Rules();
        // few places in the table of known stretches for so many seeds and times: the threads push out each other's
        var asked = Enumerable.Range(0, 20000).Select(i => (Seed: Seed + (ulong)(i % 5), Place: Places[i % Places.Length], Minute: i * 7919 % 3000 * 360.0)).ToArray();
        var alone = asked.Select(ask => other.WeatherAt(ask.Seed, ask.Place, ask.Minute)).ToArray();
        var together = new WeatherAnswer[asked.Length];
        Parallel.For(0, asked.Length, new() { MaxDegreeOfParallelism = 8 }, i => together[i] = rules.WeatherAt(asked[i].Seed, asked[i].Place, asked[i].Minute));
        Assert.Equal(alone, together);
    }

    [Fact]
    public void AQuestionMakesNoGarbage()
    {
        var rules = Rules();
        var places = Places;
        double Ask()
        {
            double sum = 0;
            for (var i = 0; i < 3000; i++)
                sum += rules.WeatherAt(Seed, places[i % places.Length], 40 * Day + i % 300).Intensity;
            return sum;
        }
        Ask();
        var before = GC.GetAllocatedBytesForCurrentThread();
        Ask();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void ARegionAddedLeavesTheOthersWeatherAlone()
    {
        // a mod's region with weather of its own, first in the list, far out at sea
        var added = Region("added", 9, 0, new() { Fronts = Counts(("cloud", 9), ("thunder", 9)), Spells = [new("haze") { Per30Days = 9, Lasts = new(5, 7, 9) }], Standing = new(Counts(("wind", 50))) });
        WeatherRules before = Rules(), after = Rules([added, .. Regions]);
        var own = new HashSet<string>();
        List<WeatherFront> was = [], now = [];
        for (double minute = 0; minute < 60 * Day; minute += 307)
        {
            foreach (var place in Places)
                Assert.Equal(before.WeatherAt(Seed, place, minute), after.WeatherAt(Seed, place, minute));
            own.Add(after.WeatherAt(Seed, new((added.X0 + added.X1) / 2, 500), minute).Kind.Id);
            before.FrontsAt(Seed, minute, was);
            after.FrontsAt(Seed, minute, now);
            Assert.Equal(was, now.Where(front => front.Region.Id != "added"));
        }
        Assert.Superset(new HashSet<string> { "cloud", "thunder", "haze", "wind" }, own);
    }

    [Fact]
    public void AWeatherAddedTakesItsPlaceByItsDataAlone()
    {
        // a mod's weather with its lighter step, in one region's climate: the others' fronts stay as they were
        WeatherKind[] kinds = [.. Kinds, new("pollen") { Rank = 65, Front = new(60, 110, 15, 25, 20, 40), RoadSpeed = 0.75, Heights = [new(0.5, "snow")] }, new("petals") { EasesTo = "pollen", Rank = 66, Front = new(60, 110, SpeedHigh: 45), Lasts = new(4, 9, 16) }];
        WeatherRegion[] regions = [.. Regions.Select(region => region.Id == "far" ? region with { Climate = region.Climate! with { Fronts = Counts(("cloud", 2), ("wind", 1), ("ash", 0), ("cinders", 0), ("pollen", 2), ("petals", 9)) } } : region)];
        WeatherRules before = Rules(), after = Rules(regions, kinds);
        var place = World.At("far", 0.4, 0.5);
        var seen = new HashSet<string>();
        List<WeatherFront> was = [], now = [];
        var last = after.WeatherAt(Seed, place, 0).Kind.Id;
        for (double minute = 1; minute < 40 * Day; minute += 1)
        {
            var kind = after.WeatherAt(Seed, place, minute).Kind.Id;
            seen.Add(kind);
            Assert.True(Apart(last, kind, kinds) <= 1, $"from {last} to {kind} at the minute {minute}");
            last = kind;
            if (minute % 360 != 1)
                continue;
            before.FrontsAt(Seed, minute, was);
            after.FrontsAt(Seed, minute, now);
            Assert.Equal(was.Select(Drift), now.Where(front => front.Kind.Id is not ("pollen" or "petals")).Select(Drift));
        }
        Assert.Superset(new HashSet<string> { "pollen", "petals" }, seen);
        Assert.Equal(0.75, WeatherRules.Slowdown(kinds[^2], true));

        // the region's record is another one here, so without it
        static (string, string, WeatherPoint, double, double) Drift(WeatherFront front) => (front.Region.Id, front.Kind.Id, front.Middle, front.Radius, front.Strength);
    }

    [Fact]
    public void TheWeatherOfALongTimeIsAlwaysAndEverywhereTheSame()
    {
        // every answer to its last bit, and the fronts: the same on every machine and system
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> number = stackalloc byte[8];
        var rules = Rules();
        var fronts = new List<WeatherFront>();
        foreach (var start in new[] { 0, 1e6, 1e9 })
            for (var i = 0; i < 1500; i++)
            {
                var minute = start + i * 233;
                foreach (var place in Places)
                {
                    var answer = rules.WeatherAt(Seed, place, minute);
                    hash.AppendData(Encoding.UTF8.GetBytes(answer.Kind.Id));
                    BinaryPrimitives.WriteDoubleLittleEndian(number, answer.Intensity);
                    hash.AppendData(number);
                    number[0] = (byte)answer.Cause;
                    hash.AppendData(number[..1]);
                }
                rules.FrontsAt(Seed, minute, fronts);
                foreach (var front in fronts)
                    foreach (var value in new[] { front.Middle.X, front.Middle.Y, front.Radius, front.Strength, front.Born })
                    {
                        BinaryPrimitives.WriteDoubleLittleEndian(number, value);
                        hash.AppendData(number);
                    }
            }
        var digest = Convert.ToHexStringLower(hash.GetHashAndReset());
        Assert.True(digest == "6896cdf7174ed805e8921e8d8b9e1f815a3ac124d943be3d1a721e6e25847c9d", $"the weather's digest is {digest}");
    }

    [Fact]
    public void AfterABillionMinutesTheWeatherStillEasesByTheMinute()
    {
        var rules = Rules();
        var changes = 0;
        foreach (var place in new[] { World.At("wet", 0.5, 0.5), World.At("ruled", 0.5, 0.5) })
        {
            var before = rules.WeatherAt(Seed, place, 1e9);
            for (var minute = 1e9 + 1; minute < 1e9 + 60 * Day; minute++)
            {
                var now = rules.WeatherAt(Seed, place, minute);
                Assert.False(Skips(before.Kind.Id, now.Kind.Id), $"from {before.Kind.Id} to {now.Kind.Id} at the minute {minute}");
                changes += now.Kind == before.Kind ? 0 : 1;
                before = now;
            }
        }
        Assert.True(changes > 200, $"{changes}");
    }

    [Fact]
    public void AnOverrideLiesOverEverythingInItsPlaceAndTimeAndTheLaterOneOnTop()
    {
        var rules = Rules();
        WeatherPoint middle = World.At("ruled", 0.5, 0.5), edge = new(middle.X + 120, middle.Y - 160), outside = new(middle.X + 120.1, middle.Y - 160);
        // 20 km, from the minute 1000 up to 2000
        WeatherOverride storm = new(middle, 20, Kinds[5], 1000, 2000), clear = new(middle, 5, Blank, 1500, 1600);
        Assert.Equal(new(Kinds[5], 1, WeatherCause.Override), At(middle, 1000));
        Assert.Equal(new(Kinds[5], 1, WeatherCause.Override), At(edge, 1999.9));
        Assert.Equal(new(Blank, 0, WeatherCause.Override), At(middle, 1500));
        Assert.Equal(new(Kinds[5], 1, WeatherCause.Override), At(middle, 1600));
        Assert.Equal(new(Kinds[5], 1, WeatherCause.Override), rules.WeatherAt(Seed, middle, 1500, [clear, storm]));
        foreach (var (place, minute) in new[] { (middle, 999.9), (middle, 2000), (outside, 1500) })
            Assert.Equal(rules.WeatherAt(Seed, place, minute), At(place, minute));

        WeatherAnswer At(WeatherPoint place, double minute) => rules.WeatherAt(Seed, place, minute, [storm, clear]);
    }

    [Fact]
    public void TheSlowdownIsTheWeathersOwnOnTheRoadAndOffIt()
    {
        var snow = Kinds.Single(kind => kind.Id == "snow");
        Assert.Equal((0.9, 0.7), (WeatherRules.Slowdown(snow, true), WeatherRules.Slowdown(snow, false)));
        Assert.Equal((1.0, 1.0), (WeatherRules.Slowdown(Blank, true), WeatherRules.Slowdown(Blank, false)));
    }

    [Fact]
    public void ARegionWithoutAClimateHasTheClearSkyAndLosesWhatDriftsIn()
    {
        var rules = Rules([Regions.Single(region => region.Id == "wet"), Region("plain", 1, 1, null)]);
        for (double minute = 0; minute < 60 * Day; minute += 100)
            Assert.Equal(new(Blank, 0, WeatherCause.None), rules.WeatherAt(Seed, World.At("plain", 0.5, 0.5), minute));
    }

    [Fact]
    public void AMinuteTheClockCannotShowIsRefused()
    {
        var rules = Rules();
        foreach (var minute in new[] { double.NaN, double.PositiveInfinity, 1.1e10, -1.1e10 })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.WeatherAt(Seed, default, minute));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.FrontsAt(Seed, minute, []));
        }
        rules.WeatherAt(Seed, default, 1e10);
    }

    [Fact]
    public void AMistakeInTheDataIsNamed()
    {
        Refused("there is no weather \"slush\"", new() { Fronts = Counts(("slush", 1)) });
        Refused("there is no weather \"slush\"", new() { LettingIn = Counts(("slush", 1)) });
        Refused("there is no weather \"slush\"", new() { Standing = new(Counts(("slush", 1))) });
        Refused("there is no weather \"slush\"", new() { Spells = [new("slush")] });
        Refused("there is no weather \"slush\"", new() { Sources = [new("slush", [new(default)], 1)] });
        Refused("there is no weather \"slush\"", new() { Rule = new("cloud", "slush") });
        Refused("\"thunder\" doesn't ease through \"snow\"", new() { Rule = new("snow", "thunder") });
        Refused("doesn't ease through \"wind\"", new() { Standing = new(Counts(("wind", 10), ("thunder", 10))) });
        Refused("there is no season \"thaw\"", new() { Fronts = Counts(("cloud", 1)), Seasons = By(("thaw", Counts(("cloud", 1)))) });
        Refused("there is no season \"thaw\"", new() { Spells = [new("haze") { Always = true, Seasons = Counts(("thaw", 1)) }] });
        Refused("there is no season \"thaw\"", new() { Sources = [new("ash", [new(default)], 1) { Seasons = Counts(("thaw", 1)) }] });
        Refused("\"wind\" in the season \"ice\" isn't among the year's", new() { Fronts = Counts(("cloud", 1)), Seasons = By(("ice", Counts(("wind", 1)))) });
        Refused("needs a place", new() { Sources = [new("ash", [], 1)] });
        Refused("needs both its hours or none", new() { Sources = [new("ash", [new(default)], 1) { From = 18 }] });
        Refused("needs both its hours or none", new() { Sources = [new("ash", [new(default)], 1) { Until = 18 }] });
        Refused("\"haze\" doesn't say how long it lasts", new() { Spells = [new("haze") { Per30Days = 1 }] });
        Refused("needs hours", new() { Standing = new(Counts(("wind", 10)), 0) });
        Refused("\"drizzle\" before \"shower\" has no share", new() { Standing = new(Counts(("cloud", 10), ("shower", 10))) });
        Refused("\"drizzle\" before \"shower\" has no share", new() { Standing = new(Counts(("cloud", 50), ("shower", 50))) });
        // only what fills the whole time may begin above the lightest step
        Refused("\"cloud\" before \"drizzle\" has no share", new() { Standing = new(Counts(("drizzle", 90))) });
        _ = Alone(new() { Standing = new(Counts(("drizzle", 90), ("shower", 10))) });
        Wrong("two kinds of weather are called \"cloud\"", Blank, new("cloud"), new("cloud"));
        Wrong("eases in a circle", Blank, new("a") { EasesTo = "b" }, new("b") { EasesTo = "a" });
        Wrong("\"b\"", Blank, new("a") { EasesTo = "b" });
        Wrong("\"b\"", Blank, new("a") { Elsewhere = "b" });
        Wrong("\"b\"", Blank, new("a") { Heights = [new(0.5, "b")] });
        Wrong("\"a\" doesn't say how fast it goes at most", Blank, new("a") { Lasts = new(1, 2, 3), Front = new(50, 100) });
        Wrong("\"a\" stays for a time, so it has to move", Blank, new("a") { Lasts = new(1, 2, 3), Front = new(50, 100, SpeedHigh: 0) });
        Wrong("\"a\" doesn't say how fast it goes at least", Blank, new("a") { Front = new(50, 100, null, 20, 10, 20) });
        Wrong("\"a\" doesn't say how fast it goes at most", Blank, new("a") { Front = new(50, 100, 10, null, 10, 20) });
        Wrong("\"a\" doesn't say how long it lives at least", Blank, new("a") { Front = new(50, 100, 10, 20, null, 20) });
        Wrong("\"a\" doesn't say how long it lives at most", Blank, new("a") { Front = new(50, 100, 10, 20, 10, null) });
        Wrong("the clear sky", new WeatherKind("a"));
        Wrong("can't ease", new("blank") { EasesTo = "a" }, new("a"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WeatherRules(Kinds, "blank", Seasons, Regions, West, 0, World));

        static void Refused(string names, WeatherClimate climate)
        {
            var message = Assert.Throws<ArgumentException>(() => Alone(climate)).Message;
            Assert.Contains(names, message);
            Assert.Contains("\"plain\"", message);
        }
        static void Wrong(string names, params WeatherKind[] kinds) => Assert.Contains(names, Assert.Throws<ArgumentException>(() => Alone(new(), kinds: kinds)).Message);
    }
}
