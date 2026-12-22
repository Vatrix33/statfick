namespace Statventure.Game.Data.World.Weather;

// One region's answer for a place: the fronts as its climate and the ground change them, its standing weather and its spells, then its rule.
public sealed partial class WeatherRules
{
    /// <summary>How deep into its lightest step a fixed rule raises the weather.</summary>
    const double RaisedInto = 0.25;

    readonly (double Above, int Becomes)[][] _heights;

    /// <summary>
    /// What a region's climate makes of the sky over a place, which can lie a little outside the region. A front from another region loses
    /// the part of its steps the climate doesn't let in, so its thin edges break up first. Whatever is over the place
    /// contends by weight (<see cref="Strongest"/>); weather seen only under a clear sky comes when nothing is; the fixed rule comes last.
    /// </summary>
    WeatherSpot Sky(in Question asked, int region, ReadOnlySpan<Over> fronts, Span<Contender> contenders)
    {
        var climate = _climates[region];
        var count = 0;
        var height = double.NaN;
        foreach (ref readonly var front in fronts)
        {
            var steps = _steps.Depth(front.Kind);
            var kept = front.Region == region ? steps : steps * climate.LettingIn[front.Kind];
            Enter(Grounded(region, front.Kind, Math.Min(front.Depth, steps) - (steps - kept), WeatherCause.Front, asked.Place, ref height), contenders, ref count);
        }
        if (climate.Standing is { } standing)
            Enter(Grounded(region, standing.Kind, standing.DepthAt(asked.Seed, asked.Minute), WeatherCause.Standing, asked.Place, ref height), contenders, ref count);
        string? zone = null;
        var zoneKnown = false;
        EnterSpells(asked, region, climate, false, ref zone, ref zoneKnown, contenders, ref count);
        var spot = Strongest(contenders[..count]);
        if (spot.Depth == 0 && climate.SkySpells)
        {
            count = 0;
            EnterSpells(asked, region, climate, true, ref zone, ref zoneKnown, contenders, ref count);
            spot = Strongest(contenders[..count]);
        }
        return climate.Rule is { } rule ? Ruled(rule, spot, asked.Minute) : spot;
    }

    void EnterSpells(in Question asked, int region, Climate climate, bool underClearSky, ref string? zone, ref bool zoneKnown, Span<Contender> contenders, ref int count)
    {
        foreach (var spell in climate.Spells)
        {
            if (spell.ClearSkyOnly != underClearSky)
                continue;
            var strength = spell.StrengthAt(asked.Seed, asked.Minute);
            if (strength == 0)
                continue;
            if (spell.Zones.Length > 0)
            {
                if (!zoneKnown)
                    zone = _world.ZoneAt(region, asked.Place);
                zoneKnown = true;
                if (zone is null || !spell.Zones.AsSpan().Contains(zone))
                    continue;
            }
            Enter(new(spell.Kind, _steps.Depth(spell.Kind) * strength, WeatherCause.Spell), contenders, ref count);
        }
    }

    void Enter(in WeatherSpot spot, Span<Contender> contenders, ref int count)
    {
        if (spot.Depth > 0)
            contenders[count++] = new(spot, _steps.Weight(spot));
    }

    /// <summary>
    /// A depth on a kind's chain as the ground and the climate have it: each step is what the height makes of it, and where the climate
    /// doesn't have that, what it is elsewhere, else the same of the next step down its chain. Between two steps the spot moves
    /// along the easing from the one's to the other's, so nothing is skipped however far they lie apart.
    /// </summary>
    WeatherSpot Grounded(int region, int kind, double depth, WeatherCause cause, WeatherPoint place, ref double height)
    {
        if (depth <= 0)
            return new(_steps.Clear, 0, cause);
        var n = (int)Math.Ceiling(depth);
        var lighter = _steps.Full(GroundedStep(region, _steps.Step(kind, n - 1), place, ref height), cause);
        var heavier = _steps.Full(GroundedStep(region, _steps.Step(kind, n), place, ref height), cause);
        return _steps.Toward(lighter, heavier, (depth - (n - 1)) * _steps.Distance(lighter, heavier));
    }

    int GroundedStep(int region, int step, WeatherPoint place, ref double height)
    {
        var heights = _heights[step];
        if (heights.Length > 0)
        {
            if (double.IsNaN(height))
                height = _world.HeightAt(region, place);
            foreach (var (above, becomes) in heights)
                if (height >= above)
                    step = becomes;
        }
        return _climates[region].Fits[step];
    }

    /// <summary>
    /// Which of the weathers over a place shows: the one that weighs most. Another whose chain parts from its own holds it down while the
    /// two weigh nearly alike (less than one rank apart), to the step where the chains part when they weigh the same: so when one takes over
    /// from another, the first eases down its chain and the second comes up its own, whatever they are.
    /// </summary>
    WeatherSpot Strongest(ReadOnlySpan<Contender> contenders)
    {
        if (contenders.IsEmpty)
            return new(_steps.Clear, 0, WeatherCause.None);
        var best = contenders[0];
        foreach (ref readonly var other in contenders[1..])
            if (other.Weight > best.Weight || other.Weight == best.Weight && other.Spot.Kind < best.Spot.Kind)
                best = other;
        var depth = best.Spot.Depth;
        foreach (ref readonly var other in contenders)
        {
            var parting = _steps.Common(best.Spot.Kind, other.Spot.Kind);
            if (best.Spot.Depth > parting && other.Spot.Depth > parting)
                depth = Math.Min(depth, parting + (_steps.Depth(best.Spot.Kind) - parting) * (best.Weight - other.Weight));
        }
        return best.Spot with { Depth = depth };
    }

    /// <summary>A fixed rule: the weather as a step of the rule's chain, raised to the lightest, a night's steps heavier, held to the heaviest.</summary>
    WeatherSpot Ruled(FixedRule rule, in WeatherSpot spot, double minute)
    {
        var raised = Held(rule, spot);
        DayOf(minute, 0, out var since);
        var hour = since / 60;
        var night = rule.NightFrom <= rule.NightUntil ? hour >= rule.NightFrom && hour < rule.NightUntil : hour >= rule.NightFrom || hour < rule.NightUntil;
        return night ? raised with { Depth = Math.Min(raised.Depth + rule.NightSteps, rule.Most) } : raised;
    }

    /// <summary>A spot held between a rule's lightest and heaviest step.</summary>
    WeatherSpot Held(FixedRule rule, in WeatherSpot spot)
    {
        var depth = Math.Min(spot.Depth, _steps.Common(spot.Kind, rule.Kind));
        var least = rule.Least - 1 + RaisedInto;
        return depth < least ? new(rule.Kind, least, WeatherCause.Rule) : new(rule.Kind, depth, spot.Cause);
    }

    readonly record struct Contender(WeatherSpot Spot, double Weight);

    /// <summary>A climate with its names looked up and its keys made.</summary>
    sealed class Climate
    {
        public Climate(WeatherSteps steps, WeatherRegion region)
        {
            var climate = region.Climate ?? new();
            var where = $"the climate of \"{region.Id}\"";
            LettingIn = new double[steps.Count];
            Array.Fill(LettingIn, 1);
            foreach (var (id, part) in climate.LettingIn)
                LettingIn[steps.Find(id, where)] = part;

            if (climate.Standing is { } standing)
                Standing = new(steps, standing, KeyOf("standing", region.Id), where);
            if (climate.Rule is { } rule)
                Rule = new(steps, rule, where);
            Spells = [.. climate.Spells.Select((spell, i) => new Spell(steps, spell,
                SplitMix64.Key(KeyOf("spell", spell.SameEverywhere ? "" : region.Id), spell.Weather) + (ulong)climate.Spells.Take(i).Count(other => other.Weather == spell.Weather), where))];
            SkySpells = Spells.Any(spell => spell.ClearSkyOnly);

            var has = new bool[steps.Count];
            has[steps.Clear] = true;
            foreach (var id in climate.Fronts.Keys.Concat(climate.Standing?.Shares.Keys ?? []))
                has[steps.Find(id, where)] = true;
            Fits = [.. Enumerable.Range(0, steps.Count).Select(Fitting)];

            int Fitting(int kind)
            {
                if (has[kind])
                    return kind;
                if (steps[kind].Elsewhere is { } id && steps.Find(id, $"what \"{steps[kind].Id}\" is elsewhere") is var elsewhere && has[elsewhere])
                    return elsewhere;
                return Fitting(steps.Step(kind, steps.Depth(kind) - 1));
            }
        }

        /// <summary>For each kind, how much of its fronts gets in from another region.</summary>
        public double[] LettingIn { get; }

        /// <summary>For each kind, what the climate has of it.</summary>
        public int[] Fits { get; }

        public Wandering? Standing { get; }
        public FixedRule? Rule { get; }
        public Spell[] Spells { get; }

        /// <summary>Some of its spells are only seen under a clear sky.</summary>
        public bool SkySpells { get; }
    }

    sealed class FixedRule
    {
        public FixedRule(WeatherSteps steps, WeatherFixedRule rule, string where)
        {
            Kind = steps.Find(rule.AtMost, where);
            var least = steps.Find(rule.AtLeast, where);
            Most = steps.Depth(Kind);
            Least = steps.Depth(least);
            if (Least == 0 || steps.Common(Kind, least) != Least)
                throw new ArgumentException($"{where}: \"{rule.AtMost}\" doesn't ease through \"{rule.AtLeast}\"");
            NightSteps = rule.NightSteps;
            NightFrom = rule.NightFrom;
            NightUntil = rule.NightUntil;
        }

        /// <summary>The heaviest step, whose chain the rule keeps to.</summary>
        public int Kind { get; }

        public int Least { get; }
        public int Most { get; }
        public int NightSteps { get; }
        public double NightFrom { get; }
        public double NightUntil { get; }
    }

    /// <summary>
    /// Standing weather. A value is drawn every so many hours and the strength goes smoothly from one to the next. Such a mixture of two
    /// even draws lies in the middle more often than at the ends; its own distribution, worked out exactly, makes it even again, so each step
    /// holds its share of the time at every moment.
    /// </summary>
    sealed class Wandering
    {
        readonly ulong _key;
        readonly double _minutes;
        readonly double[] _until;
        readonly int[] _depths;

        public Wandering(WeatherSteps steps, WeatherStanding standing, ulong key, string where)
        {
            _key = key;
            _minutes = standing.Hours * 60;
            if (!(_minutes > 0))
                throw new ArgumentException($"{where}: standing weather needs hours to wander in");
            var shares = standing.Shares.Where(share => share.Value > 0).Select(share => (Kind: steps.Find(share.Key, where), share.Value)).OrderBy(share => steps.Depth(share.Kind)).ToArray();
            Kind = shares.Length == 0 ? steps.Clear : shares[^1].Kind;
            var whole = Math.Max(100, shares.Sum(share => share.Value));
            var until = 1 - shares.Sum(share => share.Value) / whole;
            Without = until;
            _until = new double[shares.Length];
            _depths = new int[shares.Length];
            for (var i = 0; i < shares.Length; i++)
            {
                _depths[i] = steps.Depth(shares[i].Kind);
                if (_depths[i] == 0 || steps.Common(Kind, shares[i].Kind) != _depths[i])
                    throw new ArgumentException($"{where}: standing weather keeps to one chain, and \"{steps[Kind].Id}\" doesn't ease through \"{steps[shares[i].Kind].Id}\"");
                _until[i] = until += shares[i].Value / whole;
            }
        }

        /// <summary>The heaviest step it has.</summary>
        public int Kind { get; }

        /// <summary>The part of the time without it.</summary>
        double Without { get; }

        public double DepthAt(ulong seed, double minute)
        {
            var part = EvenAt(seed, minute);
            var from = Without;
            if (part < from)
                return 0;
            for (var i = 0; i < _until.Length; i++)
            {
                if (part < _until[i] || i == _until.Length - 1)
                    return _depths[i] - 1 + Math.Clamp((part - from) / (_until[i] - from), 0, 1);
                from = _until[i];
            }
            return 0;
        }

        /// <summary>A value that wanders without a jump and is at every moment as likely to be anywhere in 0–1.</summary>
        double EvenAt(ulong seed, double minute)
        {
            var number = Math.Floor(minute / _minutes);
            var toNext = Smooth(minute / _minutes - number);
            ulong here = Draws(seed, _key, (long)number), next = Draws(seed, _key, (long)number + 1);
            var value = (1 - toNext) * SplitMix64.Unit(ref here) + toNext * SplitMix64.Unit(ref next);
            double small = Math.Min(toNext, 1 - toNext), large = 1 - small;
            if (value < small)
                return value * value / (2 * small * large);
            if (value <= large)
                return (value - small / 2) / large;
            return 1 - (1 - value) * (1 - value) / (2 * small * large);
        }
    }

    /// <summary>A spell: whether one is on at a minute, and how strong.</summary>
    sealed class Spell
    {
        /// <summary>A spell shows from its first minute, however weak.</summary>
        const double Faintest = 1.0 / 1024;

        readonly ulong _key;
        readonly double _start, _every, _chance, _shortest, _longest;
        readonly int _back;
        readonly bool _always;

        public Spell(WeatherSteps steps, WeatherSpell spell, ulong key, string where)
        {
            Kind = steps.Find(spell.Weather, where);
            Zones = [.. spell.Zones];
            ClearSkyOnly = spell.ClearSkyOnly;
            _key = key;
            _always = spell.Always;
            _every = spell.From is null ? StretchMinutes : MinutesPerDay;
            _start = spell.From * 60 ?? 0;
            Anywhere = spell.From is null;
            _chance = spell.Per30Days * _every / MinutesPer30Days;
            _shortest = spell.HoursLow * 60;
            _longest = spell.HoursHigh * 60;
            _back = (int)Math.Min(Math.Ceiling(_longest / _every), 1000) + (Anywhere ? 1 : 0);
        }

        public int Kind { get; }
        public string[] Zones { get; }
        public bool ClearSkyOnly { get; }

        /// <summary>It begins at any minute of its stretch, not at an hour of the day.</summary>
        bool Anywhere { get; }

        /// <summary>0 when none is on, 1 at its height; of several the strongest.</summary>
        public double StrengthAt(ulong seed, double minute)
        {
            if (_always)
                return 1;
            var last = (long)Math.Floor((minute - _start) / _every);
            double strongest = 0;
            for (var number = last - _back + 1; number <= last; number++)
            {
                var draws = Draws(seed, _key, number);
                if (SplitMix64.Unit(ref draws) >= _chance)
                    continue;
                var life = Between(_shortest, _longest, ref draws);
                var began = _start + (number + (Anywhere ? SplitMix64.Unit(ref draws) : 0)) * _every;
                var age = minute - began;
                if (age >= 0 && age < life)
                    strongest = Math.Max(strongest, Math.Max(Faintest, WeatherRules.StrengthAt(age / life)));
            }
            return strongest;
        }
    }
}
