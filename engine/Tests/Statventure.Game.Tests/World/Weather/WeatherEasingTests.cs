using Statventure.Game.Data.World.Weather;
using static Statventure.Game.Tests.World.Weather.WeatherTestWorld;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>
/// Nothing in the weather changes at once, whatever the data: worlds made at random, with trees of kinds of any shape and every part of a
/// climate at any hour. The way of asking is the cloud session's of step A3 (its <c>NothingJumpsInAnyWorldTheChecksAllow</c>): where two
/// answers lie apart, halving the way between them always closes the gap.
/// </summary>
public class WeatherEasingTests
{
    [Fact]
    public void NothingJumpsInAnyWorld()
    {
        long asked = 0, closed = 0, changes = 0;
        Parallel.For(0, 200, number =>
        {
            var random = new System.Random(number);
            var (kinds, regions, seasons) = RandomWorld(random);
            var rules = Rules(regions, kinds, new(random.Next(360), random.Next(90)), seasons);
            var chains = kinds.ToDictionary(kind => kind.Id, kind => Chain(kind.Id, kinds));
            WeatherPoint Where() => regions[random.Next(regions.Count)] is var region ? new(region.X0 - 200 + random.NextDouble() * 2000, region.Y0 - 200 + random.NextDouble() * 1400) : default;
            double When() => random.Next(4) == 0 ? 1e9 - random.NextDouble() * 1e5 : random.NextDouble() * 1e6;
            for (var i = 0; i < 4; i++)
            {
                var (place, begin) = (Where(), When());
                Along(1500, part => rules.WeatherAt(7, place, begin + part * 3000), part => $"{place} at the minute {begin + part * 3000:R}");
                var (from, to, minute) = (Where(), Where(), When());
                WeatherPoint At(double part) => new(from.X + (to.X - from.X) * part, from.Y + (to.Y - from.Y) * part);
                Along(500, part => rules.WeatherAt(7, At(part), minute), part => $"{At(part)} at the minute {minute:R}");
            }

            void Along(int parts, Func<double, WeatherAnswer> ask, Func<double, string> where)
            {
                var before = ask(0);
                for (var part = 1; part <= parts; part++)
                {
                    var after = ask(part / (double)parts);
                    var (low, high, first, last) = ((part - 1) / (double)parts, part / (double)parts, before, after);
                    for (var half = 0; half < 34 && Apart(first, last); half++)
                    {
                        var middle = (low + high) / 2;
                        var there = ask(middle);
                        if (Apart(first, there))
                            (high, last) = (middle, there);
                        else
                            (low, first) = (middle, there);
                        Interlocked.Increment(ref closed);
                    }
                    Assert.False(Apart(first, last), $"world {number}: {first.Kind.Id} {first.Intensity} and {last.Kind.Id} {last.Intensity} at {where(low)}");
                    if (before.Kind != after.Kind)
                        Interlocked.Increment(ref changes);
                    before = after;
                }
                Interlocked.Add(ref asked, parts);
            }

            // two answers next to each other: one weather about as strong, or a step just begun and what it eases into, whole
            bool Apart(WeatherAnswer a, WeatherAnswer b)
            {
                if (a.Kind == b.Kind)
                    return Math.Abs(a.Intensity - b.Intensity) > 0.1;
                if (chains[a.Kind.Id].Count > chains[b.Kind.Id].Count)
                    (a, b) = (b, a);
                return (b.Kind.EasesTo ?? "blank") != a.Kind.Id || b.Intensity > 0.1 || (a.Kind.Id != "blank" && a.Intensity < 1);
            }
        });
        Assert.Equal(200 * 4 * 2000, asked);
        Assert.True(closed > 1000 && changes > 3000, $"{closed} gaps halved, {changes} changes");
    }

    static (WeatherKind[] Kinds, List<WeatherRegion> Regions, WeatherSeason[] Seasons) RandomWorld(System.Random random)
    {
        double Any(double from, double to) => from + random.NextDouble() * (to - from);
        bool One(int times) => random.Next(times) == 0;

        var count = random.Next(3, 11);
        var kinds = new WeatherKind[count];
        kinds[0] = Blank;
        for (var i = 1; i < count; i++)
        {
            var lighter = Math.Max(0, i - random.Next(1, 4));
            kinds[i] = new($"k{i}")
            {
                EasesTo = lighter == 0 ? null : $"k{lighter}", Rank = random.Next(6), Order = random.Next(3), Lasts = One(2) ? new(Any(1, 4), Any(4, 10), Any(10, 40)) : null,
                Front = One(5) ? null : new(Any(5, 60), Any(60, 200), Any(0, 20), Any(20, 60), Any(1, 20), Any(20, 60)),
                Heights = One(3) ? [new(Any(0.1, 0.9), $"k{random.Next(1, count)}")] : [], Elsewhere = One(3) ? $"k{random.Next(1, count)}" : null,
            };
        }

        WeatherSeason[] seasons = [.. Enumerable.Range(0, random.Next(1, 5)).Select(i => new WeatherSeason($"s{i}", random.Next(6, 40), Any(-0.5, 0.5)))];
        Dictionary<string, double> BySeason(double most) => seasons.Where(_ => One(2)).ToDictionary(season => season.Id, _ => One(3) ? 0 : Any(0, most));
        var regions = new List<WeatherRegion>();
        foreach (var place in Enumerable.Range(0, 9).OrderBy(_ => random.Next()).Take(random.Next(1, 7)))
        {
            // some kinds with all they ease into
            var own = new HashSet<string>();
            for (var i = random.Next(1, 6); i > 0; i--)
                own.UnionWith(Chain($"k{random.Next(1, count)}", kinds));
            string[] has = [.. own.Order(StringComparer.Ordinal)];
            List<string> Steps() => Chain(has[random.Next(has.Length)], kinds);
            string[] drift = [.. has.Where(id => kinds.Single(kind => kind.Id == id).Front is not null)];
            WeatherSpell Spell(string id)
            {
                var clear = One(3);
                var always = One(6);
                double least = Any(0.5, 20), most = Any(20, 60);
                return new(id)
                {
                    Always = always, Per30Days = Any(0, 30), Seasons = BySeason(30), From = One(2) ? Any(0, 24) : null, Lasts = always ? null : new(least, Any(least, most), most),
                    ClearSkyOnly = clear, SameEverywhere = One(3), Zones = One(4) ? [new[] { "pit", "fen", "heath" }[random.Next(3)]] : [],
                };
            }
            WeatherOrigin Source(string id)
            {
                var hours = One(2);
                WeatherPlace[] places = [.. Enumerable.Range(0, random.Next(1, 4)).Select(_ => new WeatherPlace(new(Any(0, 5400), Any(0, 3600)), One(2) ? new(Any(0, 360), Any(0, 60)) : null))];
                return new(id, places, Any(0, 30)) { Seasons = BySeason(30), From = hours ? Any(0, 12) : null, Until = hours ? Any(12.1, 24) : null };
            }
            var standing = Steps();
            var rule = Steps();
            // the marsh is the region with zones
            regions.Add(Region(place == 0 ? "marsh" : $"r{place}", place % 3, place / 3, One(12) ? null : new()
            {
                Fronts = has.ToDictionary(id => id, id => drift.Contains(id) && !One(3) ? Any(0, 25) : 0),
                LettingIn = has.Where(_ => One(3)).ToDictionary(id => id, _ => One(3) ? 0 : random.NextDouble()),
                Standing = One(4) ? new(standing.ToDictionary(id => id, _ => Any(1, 60)), Any(2, 24)) : null,
                Rule = One(3) ? new(rule[random.Next(rule.Count)], rule[^1], random.Next(3), Any(0, 24), Any(0, 24)) : null,
                Spells = [.. has.Where(_ => One(2)).Select(Spell)], Sources = [.. drift.Where(_ => One(4)).Select(Source)], Wind = One(3) ? new(Any(0, 360), Any(0, 60)) : null,
            }));
        }
        return (kinds, regions, seasons);
    }
}
