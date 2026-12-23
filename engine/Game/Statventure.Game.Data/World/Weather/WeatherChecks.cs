using System.Globalization;

namespace Statventure.Game.Data.World.Weather;

/// <summary>
/// What keeps kinds of weather and climates from being used, each in words that name the kind or the region (A5's checks
/// across the data can show them in the editor). With none, every answer of <see cref="WeatherRules"/> is defined and, as
/// the clock runs, no weather can skip a step. (Someone who looks only once in a while can miss one: how long each stays is
/// the data's.)
/// </summary>
public static class WeatherChecks
{
    /// <summary>The most hours a front or a spell may last: every question looks this far back.</summary>
    public const double LongestHours = 720;

    /// <summary>The largest a circle may be, in kilometres.</summary>
    const double Largest = 10_000;

    /// <summary>Each reason <paramref name="kinds"/> over <paramref name="world"/> can't be used; none when they can.</summary>
    public static IReadOnlyList<string> Problems(IWeatherWorld world, IReadOnlyList<WeatherKind> kinds)
    {
        var problems = new List<string>();
        var byId = new Dictionary<string, WeatherKind>();
        foreach (var kind in kinds)
        {
            if (kind.Id.Length == 0)
                problems.Add("a kind of weather has no id");
            if (!byId.TryAdd(kind.Id, kind))
                problems.Add($"two kinds of weather are called \"{kind.Id}\"");
        }
        Kinds(kinds, byId, problems);
        if (problems.Count > 0)
            return problems; // The climates are read against the kinds' steps.
        if (!(world.UnitsPerKilometre > 0) || !double.IsFinite(world.UnitsPerKilometre))
            problems.Add("the units in a kilometre must be a number above 0");
        foreach (var twice in world.Regions.GroupBy(region => region.Id).Where(same => same.Count() > 1))
            problems.Add($"two regions are called \"{twice.Key}\"");
        foreach (var region in world.Regions)
        {
            if (!(region.Left < region.Right && region.Top < region.Bottom && double.IsFinite(region.Right - region.Left) && double.IsFinite(region.Bottom - region.Top)))
                problems.Add($"{region.Id}: its rectangle is empty");
            Climate(region.Climate, byId, problem => problems.Add($"{region.Id}: {problem}"));
        }
        return problems;
    }

    static void Kinds(IReadOnlyList<WeatherKind> kinds, Dictionary<string, WeatherKind> byId, List<string> problems)
    {
        var clear = kinds.Where(kind => kind.EasesTo is null).ToList();
        if (clear.Count != 1)
            problems.Add($"exactly one kind eases to nothing, the clear sky; here {(clear.Count == 0 ? "none does" : string.Join(", ", clear.Select(kind => kind.Id)) + " do")}");
        foreach (var kind in kinds)
        {
            void Report(string problem) => problems.Add($"{kind.Id}: {problem}");
            IEnumerable<(string, string?)> names = [("eases to", kind.EasesTo), ("thaws to", kind.Thaws), .. kind.Freezes.Select(freeze => ("freezes to", (string?)freeze.Kind))];
            foreach (var (what, id) in names)
                if (id is not null && !byId.ContainsKey(id))
                    Report($"it {what} \"{id}\", which isn't a kind of weather");
            if (kind.EasesTo is null && (kind.Freezes.Count > 0 || kind.Thaws is not null))
                Report("the clear sky neither freezes nor thaws");
            Range(kind.Ring, kind.Ring, "its ring", Report, 0.1, 10);
            Within(kind.RoadSpeed, "its speed on roads", Report, above: true);
            Within(kind.OffRoadSpeed, "its speed off the roads", Report, above: true);
            foreach (var freeze in kind.Freezes)
                if (!double.IsFinite(freeze.FromHeight))
                    Report("a height it freezes from must be a number");
            if (kind.Freezes.Select(freeze => freeze.FromHeight).Distinct().Count() < kind.Freezes.Count)
                Report("it freezes twice from the same height");
            if (kind.Front is { } front)
            {
                if (kind.EasesTo is null)
                    Report("the clear sky has no fronts");
                Range(front.MinRadius, front.MaxRadius, "its fronts' radius", Report, 1, Largest, " kilometres");
                Range(front.MinSpeed, front.MaxSpeed, "its fronts' speed", Report, 0, 1000, " kilometres an hour");
                Range(front.MinHours, front.MaxHours, "its fronts' life", Report, 1, LongestHours, " hours");
                if (!(front.Edge > 0 && front.Edge < 1))
                    Report("its fronts' edge must be above 0 and below 1");
            }
        }
        if (problems.Count > 0)
            return;
        foreach (var kind in kinds)
        {
            var steps = 0;
            for (var step = kind; step.EasesTo is { } lighter && steps <= kinds.Count; steps++)
                step = byId[lighter];
            if (steps > kinds.Count)
                problems.Add($"{kind.Id}: it never eases to the clear sky, its steps run in a circle");
        }
        if (problems.Count > 0)
            return;

        // The ground may only turn a step into one its neighbours' forms lead to, or weather would skip steps there.
        foreach (var kind in kinds.Where(kind => kind.EasesTo is not null))
        {
            var below = byId[kind.EasesTo!];
            if (kind.Thaws is { } thaws && byId[thaws].EasesTo != kind.EasesTo)
                problems.Add($"{kind.Id}: it thaws to {thaws}, which eases to {byId[thaws].EasesTo ?? "nothing"} and not to {below.Id} as it does itself");
            foreach (var height in kind.Freezes.Concat(below.Freezes).Select(freeze => freeze.FromHeight).Distinct().Order())
            {
                var (here, lower) = (Frozen(kind, height), Frozen(below, height));
                if (here != lower && byId[here].EasesTo != lower)
                    problems.Add($"{kind.Id}: from the height {Number(height)} it is {here}, but {below.Id}, which it eases to, is {lower} there, not the step below {here}");
            }
        }
    }

    static string Frozen(WeatherKind kind, double height)
        => kind.Freezes.Where(freeze => freeze.FromHeight <= height).MaxBy(freeze => freeze.FromHeight)?.Kind ?? kind.Id;

    static void Climate(WeatherClimate climate, Dictionary<string, WeatherKind> kinds, Action<string> report)
    {
        // Every kind the climate names must exist and be among its own; false when it can't be looked at further.
        bool Known(string id, string what, bool own = true)
        {
            if (!kinds.TryGetValue(id, out var kind))
                report($"{what} \"{id}\" isn't a kind of weather");
            else if (kind.EasesTo is null)
                report($"{what} is {id}, the clear sky, which is there by itself");
            else if (own && !climate.Kinds.Contains(id))
                report($"{what} is {id}, which isn't among the kinds it has");
            else
                return true;
            return false;
        }
        foreach (var kind in climate.Kinds)
            if (Known(kind, "one of its kinds") && kinds[kind].EasesTo is { } lighter && kinds[lighter].EasesTo is not null && !climate.Kinds.Contains(lighter))
                report($"it has {kind} but not {lighter}, the step {kind} eases to");
        Twice(climate.Kinds, "it has", report);
        Twice(climate.Fronts.Select(front => front.Kind), "it forms fronts of", report);
        Twice(climate.Spells.Select(spell => spell.Kind), "it has spells of", report);
        Twice(climate.Skies.Select(sky => sky.Kind), "it has skies of", report);
        foreach (var front in climate.Fronts)
        {
            if (Known(front.Kind, "a front's kind") && kinds[front.Kind].Front is null)
                report($"it forms fronts of {front.Kind}, which doesn't move");
            if (!(front.PerThirtyDays >= 0 && front.PerThirtyDays <= WeatherRules.StretchesPerThirtyDays))
                report($"its fronts of {front.Kind} in 30 days must be 0 to {Number(WeatherRules.StretchesPerThirtyDays)}");
            Within(front.Against, $"the share of its {front.Kind} against the wind", report);
            Place(front.From, $"where its {front.Kind} is born", report);
        }
        foreach (var spell in climate.Spells)
        {
            Known(spell.Kind, "a spell's kind");
            Place(spell.Within, $"where its {spell.Kind} is found", report);
            if (spell.EveryHours == 0)
                continue;
            if (!(spell.EveryHours >= 1 && spell.EveryHours <= LongestHours))
                report($"its {spell.Kind} is drawn every 1 to {Number(LongestHours)} hours, or 0 for always");
            Hour(spell.FromHour, $"the hour its {spell.Kind} counts from", report);
            Within(spell.Chance, $"the chance of its {spell.Kind}", report);
            if (!(spell.SpreadHours >= 0 && spell.SpreadHours <= LongestHours))
                report($"its {spell.Kind} begins 0 to {Number(LongestHours)} hours late");
            Range(spell.MinHours, spell.MaxHours, $"how long its {spell.Kind} lasts", report, 1, LongestHours, " hours");
            if (!(spell.EaseHours >= WeatherRules.SkyEase / 60 && spell.EaseHours * 2 <= spell.MinHours))
                report($"its {spell.Kind} must take half an hour or more to come, and as long to go, within the shortest it lasts");
        }
        foreach (var sky in climate.Skies)
        {
            Known(sky.Kind, "a sky's kind");
            Within(sky.Chance, $"the chance of its {sky.Kind}", report);
            if (Hour(sky.FromHour, $"the hour its {sky.Kind} begins", report) & Hour(sky.ToHour, $"the hour its {sky.Kind} ends", report) && (sky.ToHour - sky.FromHour + 24) % 24 * 60 < WeatherRules.SkyEase * 2)
                report($"its {sky.Kind} must last an hour or more: it takes half of one to come and half to go");
        }
        if (climate.Standing is { } standing)
        {
            if (!(standing.EveryHours >= 1 && standing.EveryHours <= LongestHours))
                report($"its standing weather is drawn every 1 to {Number(LongestHours)} hours");
            if (standing.Steps.Count == 0)
                report("its standing weather has no step");
            foreach (var step in standing.Steps)
                Range(step.Share, step.Share, $"the share of its standing {step.Kind}", report, 0.001, 1000);
            if (standing.Steps.Count(step => !Known(step.Kind, "a step of its standing weather")) == 0)
                foreach (var (lighter, heavier) in standing.Steps.Zip(standing.Steps.Skip(1)))
                    if (kinds[heavier.Kind].EasesTo != lighter.Kind)
                        report($"its standing weather goes from {lighter.Kind} to {heavier.Kind}, which eases to {kinds[heavier.Kind].EasesTo}");
        }
        if (climate.Rule is { } rule)
        {
            if (Known(rule.AtLeast, "the least its rule allows") & Known(rule.AtMost, "the most its rule allows"))
            {
                var step = rule.AtMost;
                while (step != rule.AtLeast && kinds[step].EasesTo is { } lighter)
                    step = lighter;
                if (step != rule.AtLeast)
                    report($"its rule goes from {rule.AtLeast} to {rule.AtMost}, which never eases to {rule.AtLeast}");
            }
            Hour(rule.HeavierFromHour, "the hour its rule grows heavier", report);
            Hour(rule.HeavierToHour, "the hour its rule grows lighter", report);
        }
        foreach (var (kind, share) in climate.LettingIn)
        {
            Known(kind, "a kind it lets in", own: false);
            Within(share, $"how much {kind} it lets in", report);
        }
        var wind = climate.Wind;
        if (!(Math.Max(Math.Abs(wind.X), Math.Abs(wind.Y)) is >= 0.001 and <= 1000))
            report("its wind's direction must be two numbers of at most 1000, one of them at least 0.001 from 0");
        Range(wind.Sideways, wind.Sideways, "how far its wind turns aside", report, 0, 10);
    }

    static void Twice(IEnumerable<string> kinds, string what, Action<string> report)
    {
        foreach (var twice in kinds.GroupBy(kind => kind).Where(same => same.Count() > 1))
            report($"{what} {twice.Key} twice");
    }

    static void Within(double value, string what, Action<string> report, bool above = false)
    {
        if (!(value <= 1 && (above ? value > 0 : value >= 0)))
            report($"{what} must be {(above ? "above 0 and at most 1" : "0 to 1")}");
    }

    static bool Hour(double hour, string what, Action<string> report)
    {
        if (hour >= 0 && hour < 24)
            return true;
        report($"{what} must be from 0 to before 24");
        return false;
    }

    static void Range(double least, double most, string what, Action<string> report, double from, double to, string unit = "")
    {
        if (!(least >= from && least <= most && most <= to))
            report($"{what} must be {Number(from)} to {Number(to)}{unit}{(least > most ? ", the least first" : "")}");
    }

    static void Place(WeatherPlace? place, string what, Action<string> report)
    {
        if (place is not null && !(double.IsFinite(place.X) && double.IsFinite(place.Y) && place.Radius is >= 0.1 and <= Largest))
            report($"{what} must be a circle with a radius of 0.1 to {Number(Largest)} kilometres");
    }

    static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);
}
