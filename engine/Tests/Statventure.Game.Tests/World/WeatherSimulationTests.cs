using System.Buffers.Binary;
using System.Security.Cryptography;
using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests;

/// <summary>
/// The weather's rules over the whole made-up world of <see cref="TestWeather"/> and a long time (GM4 step A3;
/// Docs/Game/World.md, "How it is checked"): the same whatever is asked first, by whom and after a reload; each region's own,
/// whatever else is on the map; no step ever skipped, in time or over a border; and the same bits on every machine.
/// </summary>
public class WeatherSimulationTests
{
    const double Day = 1440;

    /// <summary>A place in or about a region, anywhere up to 300 units (22 km) outside it.</summary>
    static (double X, double Y) Place(System.Random random, WeatherRegion region)
        => (region.Left - 300 + random.NextDouble() * (region.Right - region.Left + 600), region.Top - 300 + random.NextDouble() * (region.Bottom - region.Top + 600));

    static WeatherRules Rules(IEnumerable<WeatherRegion> regions, IReadOnlyList<WeatherKind>? kinds = null) => new(TestWeather.World with { Regions = [.. regions] }, kinds ?? TestWeather.Kinds);

    static (string, double, WeatherSource)[] Answers(WeatherRules rules, IEnumerable<(ulong Seed, double X, double Y, double Minute)> questions)
        => [.. questions.Select(ask => rules.WeatherAt(ask.Seed, ask.X, ask.Y, ask.Minute)).Select(now => (now.Kind.Id, now.Intensity, now.Source))];

    static (ulong Seed, double X, double Y, double Minute)[] Questions(int count, int seeds = 3)
    {
        var random = new System.Random(6);
        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var (x, y) = Place(random, TestWeather.World.Regions[i % 7]);
            return ((ulong)random.Next(seeds), x, y, random.NextDouble() * 1000 * Day);
        })];
    }

    [Fact]
    public void TheSameSeedGivesTheSameWeatherInAnyOrderAndAfterAReload()
    {
        var questions = Questions(20_000);
        var answers = Answers(TestWeather.Rules, questions);
        // Other rules made from the same data, asked by the clock, then backwards.
        var order = Enumerable.Range(0, questions.Length).OrderBy(i => questions[i].Minute).ToArray();
        var reloaded = Rules(TestWeather.World.Regions);
        Assert.Equal(order.Select(i => answers[i]), Answers(reloaded, order.Select(i => questions[i])));
        Assert.Equal(order.Reverse().Select(i => answers[i]), Answers(reloaded, order.Reverse().Select(i => questions[i])));
    }

    [Fact]
    public void ManyThreadsMayAskAtOnce()
    {
        var questions = Questions(4000, seeds: 2);
        var answers = Answers(Rules(TestWeather.World.Regions), questions);
        var shared = Rules(TestWeather.World.Regions);
        Parallel.For(0, 16, new ParallelOptions { MaxDegreeOfParallelism = 8 }, thread =>
        {
            var from = thread * 250;
            Assert.Equal([.. answers[from..], .. answers[..from]], Answers(shared, [.. questions[from..], .. questions[..from]]));
        });
    }

    [Fact]
    public void AnotherSeedGivesOtherWeather()
    {
        // Two seeds agree as often as chance has it by how often each shows each kind.
        string[][] weather = [.. Enumerable.Range(0, 7).Select(seed => Enumerable.Range(0, 4000).Select(step => TestWeather.Rules.WeatherAt((ulong)seed, 1000, 700, step * 3 * Day).Kind.Id).ToArray())];
        foreach (var (one, other) in weather.Zip(weather.Skip(1)))
        {
            var chance = one.CountBy(kind => kind).Sum(kind => kind.Value / 4000.0 * other.Count(same => same == kind.Key) / 4000.0);
            Assert.InRange(one.Zip(other).Count(both => both.First == both.Second) / 4000.0, chance - 0.035, chance + 0.035);
        }
    }

    [Fact]
    public void EveryRegionAndEveryKindHasItsOwnDraws()
    {
        // The same climate in two regions gives each its own fronts and spells; two kinds of front don't come together.
        static WeatherRules Twins(WeatherClimate climate) => new(new WeatherTestWorld([new("one", climate, 0, 0, 2240, 1400), new("two", climate, 20_000, 0, 22_240, 1400)]), TestWeather.Kinds);
        var twins = Twins(TestWeather.Vale);
        var fronts = Enumerable.Range(0, 2000).SelectMany(step => twins.FrontsAt(1, step * 360)).DistinctBy(front => front.Id).ToList();
        foreach (var by in new Func<WeatherFront, string>[] { front => front.Region, front => front.Kind.Id })
            Assert.DoesNotContain(fronts.GroupBy(front => front.Born), same => same.Select(by).Distinct().Count() > 1);
        var fogs = new[] { 1000, 21_000 }.Select(x => Enumerable.Range(0, 1000).Select(day => twins.WeatherAt(1, x, 700, day * Day + 26 * 60).Kind.Id == "fog").ToArray()).ToArray();
        var both = fogs[0].Count(night => night) * fogs[1].Count(night => night) / 1000.0;
        Assert.InRange(fogs[0].Zip(fogs[1]).Count(night => night.First && night.Second), both * 0.6, both * 1.4);
        // The strengths of weather that stands over them, too.
        var standing = Twins(TestWeather.Rainlands with { Fronts = [], Rule = null });
        Assert.InRange(Enumerable.Range(0, 1000).Count(stretch => standing.WeatherAt(1, 1000, 700, stretch * 480).Kind == standing.WeatherAt(1, 21_000, 700, stretch * 480).Kind), 200, 500);
    }

    [Fact]
    public void ARegionOrAKindAddedLeavesTheOthersWeatherAlone()
    {
        // Before the others in the list and far off: seventy of them, storms day and night, more than the rules keep on the stack.
        var questions = Questions(6000);
        var answers = Answers(TestWeather.Rules, questions);
        var storms = new WeatherClimate { Kinds = TestWeather.Vale.Kinds, Fronts = [new("heavy-rain", 120), new("light-rain", 120), new("gale", 120)] };
        var many = Rules([.. Enumerable.Range(0, 70).Select(i => new WeatherRegion($"far-{i}", storms, 60_000 + i * 2500, 0, 62_240 + i * 2500, 1400)), .. TestWeather.World.Regions]);
        Assert.Equal(answers, Answers(many, questions));
        Assert.True(many.FrontsAt(0, 5000).Count > 256);

        // One among them: its fronts come over, the others' stay what they were.
        var near = Rules([new("added", TestWeather.Vale, 2484, 0, 4724, 1400), .. TestWeather.World.Regions]);
        for (double minute = 0; minute < 300 * Day; minute += 2000)
            Assert.Equal(TestWeather.Rules.FrontsAt(1, minute).Select(front => front with { Rings = [] }), near.FrontsAt(1, minute).Where(front => front.Region != "added").Select(front => front with { Rings = [] }));

        // A kind of a mod's, first in the list, and the kinds turned round.
        WeatherKind[] kinds = [new() { Id = "frogs", Name = "Rain of Frogs", EasesTo = "light-rain", Freezes = [new(0.10, "snowfall")], Front = new(10, 20, 10, 20, 5, 10) }, .. TestWeather.Kinds.Reverse()];
        Assert.Equal(answers, Answers(Rules(TestWeather.World.Regions, kinds), questions));

        // The regions turned round: the same but for a last bit where several blend, their weights added up in that order.
        foreach (var (was, now) in answers.Zip(Answers(Rules(TestWeather.World.Regions.Reverse()), questions)))
        {
            Assert.Equal((was.Item1, was.Item3), (now.Item1, now.Item3));
            Assert.Equal(was.Item2, now.Item2, 1e-9);
        }
    }

    [Fact]
    public void WeatherNeverSkipsAStepInTime()
    {
        // Ten days, minute by minute, at 210 places in and about the regions: every change is to the next step (WX8, WX9).
        long changes = 0;
        Parallel.For(0, 210, i =>
        {
            var random = new System.Random(i);
            var (x, y) = Place(random, TestWeather.World.Regions[i % 7]);
            var (seed, from) = ((ulong)(i / 20), random.Next(0, 2000) * Day);
            var was = TestWeather.Rules.WeatherAt(seed, x, y, from).Kind;
            for (var minute = 1; minute < 10 * Day; minute++)
            {
                var now = TestWeather.Rules.WeatherAt(seed, x, y, from + minute).Kind;
                if (now == was)
                    continue;
                Assert.True(TestWeather.StepsBetween(was.Id, now.Id) == 1, $"{was.Id} became {now.Id} at {x}, {y}, minute {from + minute}, seed {seed}");
                Interlocked.Increment(ref changes);
                was = now;
            }
        });
        Assert.True(changes > 4000, $"{changes} changes");
    }

    [Fact]
    public void NothingJumpsInAnyWorldTheChecksAllow()
    {
        // Worlds made at random, each with the oddest climates the checks let pass. Along a few days and across the land the
        // weather moves on its tree without a jump: where it is two readings apart, halving the way always closes the gap.
        var asked = 0;
        Parallel.For(0, 240, seed =>
        {
            var random = new System.Random(seed);
            var (kinds, world) = RandomWeather.World(random);
            Assert.Empty(WeatherChecks.Problems(world, kinds));
            var rules = new WeatherRules(world, kinds, seed % 4 == 0 ? random.NextDouble() * 60 : 30);
            (double X, double Y) Where() => Place(random, world.Regions[random.Next(world.Regions.Count)]);
            double When() => random.Next(4) switch { 0 => -random.NextDouble() * 1e6, 1 => 1e9 + random.NextDouble() * 1e5, _ => random.NextDouble() * 1e6 };
            for (var i = 0; i < 4; i++)
            {
                var ((x, y), from) = (Where(), When());
                Even(1500, share => (x, y, from + share * 3000));
                var ((x1, y1), (x2, y2), minute) = (Where(), Where(), When());
                Even(500, share => (x1 + (x2 - x1) * share, y1 + (y2 - y1) * share, minute));
            }

            void Even(int parts, Func<double, (double X, double Y, double Minute)> at)
            {
                WeatherPoint Point(double share)
                {
                    var (x, y, minute) = at(share);
                    var point = rules.PointAt(1, x, y, minute, out var source);
                    // Never past the middle of its last step: a border would take the rest for more than whole.
                    Assert.InRange(point.Level, 0, RandomWeather.Whole(kinds, point.Kind) + 1e-9);
                    var now = rules.WeatherAt(1, x, y, minute);
                    Assert.InRange(now.Intensity, 0, 1);
                    Assert.Equal(now.Kind == rules.Clear, now.Source == WeatherSource.None);
                    return point;
                }
                var was = Point(0);
                for (var part = 1; part <= parts; part++)
                {
                    var now = Point(part / (double)parts);
                    var (low, high, before, after) = ((part - 1) / (double)parts, part / (double)parts, was, now);
                    for (var half = 0; half < 30 && RandomWeather.Between(kinds, before, after) > 0.05; half++)
                    {
                        // The half that holds the greater part of the gap.
                        var middle = (low + high) / 2;
                        var there = Point(middle);
                        if (RandomWeather.Between(kinds, before, there) >= RandomWeather.Between(kinds, there, after))
                            (high, after) = (middle, there);
                        else
                            (low, before) = (middle, there);
                    }
                    Assert.True(RandomWeather.Between(kinds, before, after) <= 0.05, $"world {seed}: {kinds[before.Kind].Id} {before.Level} beside {kinds[after.Kind].Id} {after.Level} at {at(low)}");
                    was = now;
                }
                Interlocked.Add(ref asked, parts);
            }
        });
        Assert.Equal(240 * 4 * 2000, asked);
    }

    [Fact]
    public void WeatherNeverSkipsAStepOverABorder()
    {
        // Two points a few metres apart, over a border or not: at most a step between them, but where the ground itself is
        // another (snow's height, the coast). Half of the pairs lie on the line between two regions, the ruled one's too.
        long borders = 0, differ = 0;
        Parallel.For(0, 8, part =>
        {
            var random = new System.Random(part);
            for (var i = 0; i < 40_000; i++)
            {
                var region = TestWeather.World.Regions[random.Next(7)];
                var (x, y) = Place(random, region);
                if (i % 2 == 0)
                    // The middles of the gaps between the columns and the rows (244 and 300 units).
                    (x, y) = i % 4 == 0 ? (random.Next(2) * 2484.0 - 122, y) : (x, random.Next(2) * 1700.0 - 150);
                var (x2, y2) = (x + random.NextDouble() - 0.5, y + random.NextDouble() - 0.5);
                if (TestWeather.World.LandAt(x, y) != TestWeather.World.LandAt(x2, y2) || Band(y) != Band(y2))
                    continue;
                double minute = random.Next(0, 1_000_000);
                var (one, other) = (TestWeather.Rules.WeatherAt(1, x, y, minute).Kind.Id, TestWeather.Rules.WeatherAt(1, x2, y2, minute).Kind.Id);
                var steps = TestWeather.StepsBetween(one, other);
                Assert.True(steps <= 1, $"{one} beside {other} at {x}, {y} and {x2}, {y2}, minute {minute}");
                Interlocked.Add(ref differ, steps);
                if (i % 2 == 0)
                    Interlocked.Increment(ref borders);
            }
        });
        Assert.True(borders > 100_000 && differ > 50, $"{borders} pairs over borders, {differ} differ");

        static int Band(double y) => TestWeather.World.HeightAt(0, y) switch { < 0.10 => 0, < 0.25 => 1, _ => 2 };
    }

    [Fact]
    public void BlendingLetsTwoStepsLieFiveKilometresApartSeldomEvenAtABorder()
    {
        // The prototype's measure (Docs/Game/World.md, "The weather"): without it 9 % at a border and 98 % at the ruled one's.
        var (blended, bare) = (Skips(TestWeather.Rules), Skips(new(TestWeather.World, TestWeather.Kinds, 0)));
        Assert.InRange(blended.Border, 0, 0.01);
        Assert.InRange(blended.Ruled, 0, 0.02);
        Assert.InRange(bare.Border, 0.05, 0.15);
        Assert.InRange(bare.Ruled, 0.9, 1);

        static (double Border, double Ruled) Skips(WeatherRules rules)
        {
            var random = new System.Random(8);
            int open = 0, ruled = 0;
            const int pairs = 6000;
            for (var i = 0; i < pairs; i++)
            {
                double minute = random.Next(0, 1_000_000);
                // The vale and the dunes lie over each other, the rainlands beside the vale; 5 km are 66.7 units.
                double x = random.NextDouble() * 2240, y = random.NextDouble() * 1400, at = random.NextDouble() * 66.7;
                open += Two(rules.WeatherAt(1, x, 1550 - at, minute), rules.WeatherAt(1, x, 1550 - at + 66.7, minute));
                ruled += Two(rules.WeatherAt(1, -122 - at, y, minute), rules.WeatherAt(1, -122 - at + 66.7, y, minute));
            }
            return (open / (double)pairs, ruled / (double)pairs);
        }

        static int Two(WeatherNow one, WeatherNow other) => TestWeather.StepsBetween(one.Kind.Id, other.Kind.Id) > 1 ? 1 : 0;
    }

    [Fact]
    public void EveryKindIsSeenWhereItBelongsAndNowhereElse()
    {
        // Well inside the regions, past the blend: only the climate's own kinds; and among all of them every kind there is.
        var seen = new HashSet<string>();
        foreach (var region in TestWeather.World.Regions)
            for (var i = 0; i < 40_000; i++)
            {
                var (x, y) = (region.Left + 200 + i * 0.618034 % 1 * 1840, region.Top + 200 + i * 0.754878 % 1 * 1000);
                var now = TestWeather.Rules.WeatherAt(2, x, y, i * 97.0);
                if (now.Kind.Id != "clear")
                    Assert.Contains(now.Kind.Id, region.Climate.Kinds);
                Assert.InRange(now.Intensity, 0, 1);
                Assert.Equal(now.Kind.Id == "clear", now.Source == WeatherSource.None);
                seen.Add(now.Kind.Id);
            }
        Assert.Equal(TestWeather.Kinds.Select(kind => kind.Id).ToHashSet(), seen);
    }

    [Fact]
    public void TheClockRunsAsFarAsTheSaveKeepsIt()
    {
        // The save's clock ends at 10⁹ minutes; nothing is asked beyond 2⁴⁰ or before minus that.
        Assert.Contains(Enumerable.Range(0, 200), step => TestWeather.Rules.WeatherAt(1, 1000, 700, 1e9 + step * 500).Source == WeatherSource.Front);
        Assert.Equal(TestWeather.Rules.WeatherAt(1, 1000, 700, -5000.5), Rules(TestWeather.World.Regions).WeatherAt(1, 1000, 700, -5000.5));
        TestWeather.Rules.WeatherAt(1, 1000, 700, 1L << 40);
        foreach (var minute in new[] { (1L << 40) * 1.001, (1L << 40) * -1.001, double.NaN, double.PositiveInfinity })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TestWeather.Rules.WeatherAt(1, 1000, 700, minute));
            Assert.Throws<ArgumentOutOfRangeException>(() => TestWeather.Rules.FrontsAt(1, minute));
        }
    }

    /// <summary>
    /// The digest of 1,200 days: each region's weather every two hours at five places (kind, intensity to the last bit,
    /// source), and every front's numbers once a day. The same on Linux and Windows, or a save's weather would differ between
    /// them. A changed rule or a change to <see cref="TestWeather"/> changes it: look at what changed, then take the new one
    /// from the message.
    /// </summary>
    [Theory]
    [InlineData("vale", "5D6CCA298975718C")]
    [InlineData("peaks", "1D3620F599B03282")]
    [InlineData("rainlands", "2D1D4ECD42FCF0D6")]
    [InlineData("fen", "1C196BAD6EC1ABEA")]
    [InlineData("dunes", "B6D83B55E0180B8C")]
    [InlineData("wood", "210B575EBF46679D")]
    [InlineData("isle", "C767EEED4F09C93C")]
    [InlineData("fronts", "A24B0DABEFEA08F2")]
    public void ALongSimulationGivesTheSameBitsEverywhere(string what, string digest)
    {
        const int days = 1200;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> bytes = stackalloc byte[8];
        void Add(Span<byte> into, double value)
        {
            BinaryPrimitives.WriteInt64LittleEndian(into, BitConverter.DoubleToInt64Bits(value));
            hash.AppendData(into);
        }
        if (what == "fronts")
            for (var day = 0; day < days; day++)
                foreach (var front in TestWeather.Rules.FrontsAt(2026, day * Day))
                {
                    foreach (var value in new[] { front.X, front.Y, front.Radius, front.Strength, front.VelocityX, front.VelocityY, front.Born, front.Life, front.Id >> 11 })
                        Add(bytes, value);
                    foreach (var ring in front.Rings)
                        Add(bytes, ring.Radius);
                }
        else
        {
            var region = TestWeather.World.Regions.Single(region => region.Id == what);
            for (var hour = 0; hour < days * 24; hour += 2)
                for (var place = 0; place < 5; place++)
                {
                    var (across, down) = (0.05 + 0.225 * place, place % 2 == 0 ? 0.1 : 0.7);
                    var now = TestWeather.Rules.WeatherAt(2026, region.Left + across * 2240, region.Top + down * 1400, hour * 60);
                    bytes[0] = (byte)now.Source;
                    hash.AppendData(bytes[..1]);
                    hash.AppendData(System.Text.Encoding.UTF8.GetBytes(now.Kind.Id));
                    Add(bytes, now.Intensity);
                }
        }
        Assert.Equal(digest, Convert.ToHexString(hash.GetHashAndReset())[..16]);
    }
}
