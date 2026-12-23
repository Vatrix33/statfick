using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests;

/// <summary>
/// Kinds and climates made at random for the weather's tests (GM4 step A3), as odd as <see cref="WeatherChecks"/> allows:
/// trees of any shape, thin and wide steps, things that freeze and thaw, regions that touch, overlap or lie apart, with
/// every part of a climate at any hour, two fixed rules among them.
/// </summary>
static class RandomWeather
{
    public static (WeatherKind[] Kinds, WeatherTestWorld World) World(System.Random random)
    {
        double Any(double from, double to) => from + random.NextDouble() * (to - from);
        bool One(int times) => random.Next(times) == 0;

        var kinds = new List<WeatherKind> { new() { Id = "k0", Name = "Clear" } };
        var count = random.Next(2, 10);
        for (var i = 1; i < count; i++)
            kinds.Add(new()
            {
                Id = $"k{i}", Name = $"Kind {i}", EasesTo = $"k{Math.Max(0, i - random.Next(1, 4))}", Ring = One(3) ? Any(0.1, 10) : 1,
                Front = One(4) ? null : new(Any(5, 60), Any(60, 200), Any(0, 20), Any(20, 60), Any(1, 20), One(6) ? Any(200, 720) : Any(20, 40)) { Edge = One(2) ? 0.4 : Any(0.05, 0.95), Spreads = One(4) },
            });
        // What the checks don't allow of this isn't there.
        for (var tries = 0; tries < 30; tries++)
        {
            var (i, was) = (random.Next(1, count), kinds[^1]);
            was = kinds[i];
            kinds[i] = One(3) ? was with { Thaws = $"k{random.Next(1, count)}" } : was with { Freezes = [.. was.Freezes, new(random.Next(1, 4) * 0.1, $"k{random.Next(0, count)}")] };
            if (WeatherChecks.Problems(new WeatherTestWorld([]), kinds).Count > 0)
                kinds[i] = was;
        }

        var byId = kinds.ToDictionary(kind => kind.Id);
        var regions = new List<WeatherRegion>();
        for (int region = 0, many = random.Next(1, 6); region < many; region++)
        {
            // Some kinds with all they ease to.
            var has = new HashSet<string>();
            for (var i = random.Next(1, 6); i > 0; i--)
                for (var kind = byId[$"k{random.Next(1, count)}"]; kind.EasesTo is not null; kind = byId[kind.EasesTo])
                    has.Add(kind.Id);
            string[] own = [.. has];
            string Own() => own[random.Next(own.Length)];
            IEnumerable<string> Some(int times) => own.OrderBy(_ => random.Next()).Where(_ => One(times)).ToArray();
            WeatherPlace? Where() => One(3) ? new(Any(0, 3000), Any(0, 3000), Any(1, 80)) : null;
            List<string> Steps()
            {
                var steps = new List<string> { Own() };
                while (byId[steps[0]].EasesTo is { } lighter && byId[lighter].EasesTo is not null && !One(4))
                    steps.Insert(0, lighter);
                return steps;
            }
            ClimateSpell Spell(string kind)
            {
                var (least, ease) = (Any(1, 30), 0.5);
                if (One(2))
                    ease = Any(0.5, least / 2 + 0.5) is var longer && longer * 2 <= least ? longer : 0.5;
                return new(kind)
                {
                    EveryHours = One(4) ? 0 : Any(1, 80), FromHour = Any(0, 24), SpreadHours = One(2) ? 0 : Any(0, 100), Chance = random.NextDouble(),
                    MinHours = least, MaxHours = Any(30, 100), EaseHours = ease, Within = Where(), OverFronts = One(3),
                };
            }
            ClimateSky Sky(string kind)
            {
                var from = Any(0, 24);
                return new(kind, random.NextDouble()) { FromHour = from, ToHour = (from + Any(1, 23.9)) % 24 };
            }
            var rule = Steps();
            var climate = new WeatherClimate
            {
                Kinds = own,
                Fronts = [.. Some(2).Where(kind => byId[kind].Front is not null).Select(kind => new ClimateFront(kind, One(3) ? 120 : Any(0, 40)) { From = Where(), Against = random.NextDouble() })],
                Spells = [.. Some(2).Select(Spell)],
                Skies = [.. Some(2).Select(Sky)],
                Standing = One(4) ? new(Any(1, 24), [.. Steps().Select(kind => new StandingStep(kind, Any(0.01, 5)))]) : null,
                Rule = One(3) ? new(rule[0], rule[^1]) { HeavierFromHour = Any(0, 24), HeavierToHour = One(3) ? 0 : Any(0, 24) } : null,
                Wind = new(Any(0.1, 1), Any(-1, 1), Any(0, 2)),
                LettingIn = kinds.Skip(1).Where(_ => One(4)).ToDictionary(kind => kind.Id, _ => One(3) ? 0 : random.NextDouble()),
            };
            var (left, top) = (random.Next(4) * 800 + (One(2) ? Any(-300, 300) : 0), random.Next(4) * 800 + (One(2) ? Any(-300, 300) : 0));
            regions.Add(new($"r{region}", climate, left, top, left + 800, top + 800));
        }
        // One height for the whole world: the snow line is the one place where the weather may change at once.
        var height = random.Next(8) * 0.05;
        return ([.. kinds], new(regions) { Height = (_, _) => height });
    }

    /// <summary>Where a kind is whole, the middle of its own step, worked out from the kinds alone.</summary>
    public static double Whole(WeatherKind[] kinds, int kind)
    {
        if (kinds[kind].EasesTo is not { } lighter)
            return 0;
        var whole = 0.5 + kinds[kind].Ring / 2;
        for (var step = kinds.Single(other => other.Id == lighter); step.EasesTo is { } next; step = kinds.Single(other => other.Id == next))
            whole += step.Ring;
        return whole;
    }

    /// <summary>The way between two points of the tree of <paramref name="kinds"/>, worked out from the kinds alone.</summary>
    public static double Between(WeatherKind[] kinds, WeatherPoint a, WeatherPoint b)
    {
        // Ways part in the middle of the last step they share; the clear sky is the first half unit of each.
        List<WeatherKind> Way(int kind)
        {
            var way = new List<WeatherKind>();
            for (var step = kinds[kind]; step.EasesTo is { } lighter; step = kinds.Single(other => other.Id == lighter))
                way.Insert(0, step);
            return way;
        }
        if (a.Kind == b.Kind)
            return Math.Abs(a.Level - b.Level);
        var (parting, from) = (0.0, 0.5);
        foreach (var (one, other) in Way(a.Kind).Zip(Way(b.Kind)))
        {
            if (one != other)
                break;
            parting = from + one.Ring / 2;
            from += one.Ring;
        }
        return a.Level + b.Level - 2 * Math.Min(Math.Min(a.Level, b.Level), parting);
    }
}
