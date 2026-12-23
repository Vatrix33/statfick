namespace Statventure.Game.Data.World.Weather;

// One region's answer for a place: the fronts as its climate and the ground change them, its standing weather and its spells, then its rule.
public sealed partial class WeatherRules
{
    /// <summary>How deep into its lightest step a fixed rule raises the weather.</summary>
    const double RaisedInto = 0.25;

    /// <summary>From the hour a rule's night begins it takes so many minutes to grow a step heavier, and as many up to the hour it ends to lose it again.</summary>
    const double NightStepMinutes = 30;

    /// <summary>So many kilometres into its zone a spell can be a step deeper; at the zone's edge it is too faint to show.</summary>
    const double ZoneStep = 2;

    /// <summary>What is seen only under a clear sky goes while something else comes near to showing, from the first of these depths to the second; from there to a half the other comes.</summary>
    const double SkyGoes = 0.2, SkyGone = 0.35;

    /// <summary>
    /// Where a climate cuts steps off another region's front, what is left too faint to show goes so many times as fast: else a cloud
    /// that never shows would still keep the clear sky's own weather away.
    /// </summary>
    const double CutEdge = 5;

    /// <summary>A spell is there so many minutes before and after its hours, too faint to show, so that nothing else changes at once where it begins or ends.</summary>
    const double FaintMinutes = 10;

    /// <summary>
    /// A spell gathers in so many minutes and fades in as many, a short one in a third of its hours. Not in parts of its life as a front
    /// does: that has a place's weather pass over it, a night's stays where it is, and what it eases through would fill half the night.
    /// </summary>
    const double SpellMinutes = 90;

    /// <summary>
    /// How quickly one weather takes over from another of another chain: the first step it is past the parting rises so many times as fast
    /// as its lead. At least 2, or what is hardly there would hold something down. The night sky's gather and fade over hours, so they
    /// need a much smaller lead.
    /// </summary>
    const double TakingOver = 3, SkyTakingOver = 20;

    readonly (double Above, int Becomes)[][] _heights;

    /// <summary>
    /// What a region's climate makes of the sky over a place, which can lie a little outside the region. A front from another region loses
    /// the part of its steps the climate doesn't let in, so its thin edges break up first. Whatever is over the place
    /// contends by rank (<see cref="Strongest"/>); weather seen only under a clear sky goes before anything else comes; the fixed rule comes last.
    /// </summary>
    WeatherSpot Sky(in Question asked, int region, ReadOnlySpan<Over> fronts, Span<WeatherSpot> contenders)
    {
        var climate = _climates[region];
        var count = 0;
        var height = double.NaN;
        foreach (ref readonly var front in fronts)
        {
            var steps = _steps.Depth(front.Kind);
            var depth = Math.Min(front.Depth, steps);
            if (front.Region != region && climate.LettingIn[front.Kind] is var part && part < 1)
            {
                depth -= steps * (1 - part);
                if (depth < 0.5)
                    depth = 0.5 - CutEdge * (0.5 - depth);
            }
            Enter(Grounded(region, front.Kind, depth, WeatherCause.Front, front.SnowLine, asked.Place, ref height), contenders, ref count);
        }
        if (climate.Standing is { } standing)
            Enter(Grounded(region, standing.Kind, standing.DepthAt(asked.Seed, asked.Minute), WeatherCause.Standing, 0, asked.Place, ref height), contenders, ref count);
        EnterSpells(asked, region, climate, false, contenders, ref count);
        var spot = Strongest(contenders[..count], TakingOver);
        if (spot.Depth < 0.5 && climate.SkySpells)
        {
            var comes = (spot.Depth - SkyGone) / (0.5 - SkyGone);
            if (comes < 0)
            {
                count = 0;
                EnterSpells(asked, region, climate, true, contenders, ref count);
                var goes = (SkyGone - spot.Depth) / (SkyGone - SkyGoes);
                spot = Strongest(contenders[..count], SkyTakingOver);
                spot = spot with { Depth = spot.Depth * Math.Min(1, goes) };
            }
            else
                spot = spot with { Depth = 0.5 * comes };
        }
        return climate.Rule is { } rule ? Ruled(rule, spot, asked.Minute) : spot;
    }

    void EnterSpells(in Question asked, int region, Climate climate, bool underClearSky, Span<WeatherSpot> contenders, ref int count)
    {
        foreach (var spell in climate.Spells)
        {
            if (spell.ClearSkyOnly != underClearSky)
                continue;
            var depth = spell.DepthAt(asked.Seed, asked.Minute, Year);
            if (depth == 0)
                continue;
            if (spell.Zones.Length > 0)
            {
                var inside = double.NegativeInfinity;
                foreach (var zone in spell.Zones)
                    inside = Math.Max(inside, _world.InsideZone(region, zone, asked.Place));
                depth = Math.Min(depth, 0.5 + inside / ZoneStep);
            }
            Enter(new(spell.Kind, depth, WeatherCause.Spell), contenders, ref count);
        }
    }

    void Enter(in WeatherSpot spot, Span<WeatherSpot> contenders, ref int count)
    {
        if (spot.Depth > 0)
            contenders[count++] = spot;
    }

    /// <summary>
    /// A depth on a kind's chain as the ground and the climate have it: each step is what the height makes of it, and where the climate
    /// doesn't have that, what it is elsewhere, else the same of the next step down its chain. Between two steps the spot moves
    /// along the easing from the one's to the other's, so nothing is skipped however far they lie apart. The snow line is the front's
    /// own: were it the minute's, the rain over a place could turn to snow at once.
    /// </summary>
    WeatherSpot Grounded(int region, int kind, double depth, WeatherCause cause, double snowLine, WeatherPoint place, ref double height)
    {
        if (depth <= 0)
            return new(_steps.Clear, 0, cause);
        var n = (int)Math.Ceiling(depth);
        var lighter = _steps.Full(GroundedStep(region, _steps.Step(kind, n - 1), snowLine, place, ref height), cause);
        var heavier = _steps.Full(GroundedStep(region, _steps.Step(kind, n), snowLine, place, ref height), cause);
        return _steps.Toward(lighter, heavier, (depth - (n - 1)) * _steps.Distance(lighter, heavier));
    }

    int GroundedStep(int region, int step, double snowLine, WeatherPoint place, ref double height)
    {
        var heights = _heights[step];
        if (heights.Length > 0)
        {
            if (double.IsNaN(height))
                height = _world.HeightAt(region, place);
            foreach (var (above, becomes) in heights)
                if (height >= above + snowLine)
                    step = becomes;
        }
        return _climates[region].Fits[step];
    }

    /// <summary>
    /// Which of the weathers over a place shows: the one whose step there ranks highest. Every other whose chain parts from its own holds a
    /// weather down while its lead (<see cref="WeatherSteps.Lead"/>) is small, to where the chains part when neither leads: so
    /// when one takes over from another, the first eases down its chain and the second comes up its own, whatever they are. What all of
    /// them leave lies on one chain, and the deepest of it shows; so nothing jumps where two trade places under a third.
    /// </summary>
    WeatherSpot Strongest(ReadOnlySpan<WeatherSpot> contenders, double pace)
    {
        var strongest = new WeatherSpot(_steps.Clear, 0, WeatherCause.None);
        for (var i = 0; i < contenders.Length; i++)
        {
            ref readonly var spot = ref contenders[i];
            var depth = spot.Depth;
            for (var j = 0; j < contenders.Length && depth > strongest.Depth; j++)
            {
                var parting = _steps.Common(spot.Kind, contenders[j].Kind);
                if (spot.Depth > parting && contenders[j].Depth > parting)
                    depth = Math.Min(depth, parting + _steps.Lead(spot, contenders[j]) * (pace + 2 * Math.Max(0, spot.Depth - parting - 1)));
            }
            if (depth > strongest.Depth)
                strongest = spot with { Depth = depth };
        }
        return strongest;
    }

    /// <summary>A fixed rule: the weather as a step of the rule's chain, raised to the lightest, a night's steps heavier, held to the heaviest.</summary>
    WeatherSpot Ruled(FixedRule rule, in WeatherSpot spot, double minute)
    {
        var raised = Held(rule, spot);
        DayOf(minute, rule.NightFrom * 60, out var since);
        var left = rule.NightMinutes - since;
        return left > 0 ? raised with { Depth = Math.Min(raised.Depth + Math.Min(rule.NightSteps, Math.Min(since, left) / NightStepMinutes), rule.Most) } : raised;
    }

    /// <summary>A spot held between a rule's lightest and heaviest step.</summary>
    WeatherSpot Held(FixedRule rule, in WeatherSpot spot)
    {
        var depth = Math.Min(spot.Depth, _steps.Common(spot.Kind, rule.Kind));
        var least = rule.Least - 0.5 + RaisedInto;
        return depth < least ? new(rule.Kind, least, WeatherCause.Rule) : new(rule.Kind, depth, spot.Cause);
    }

    /// <summary>What has just begun shows, however weak.</summary>
    const double Faintest = 1e-6;

    /// <summary>A climate with its names looked up and its keys made.</summary>
    sealed class Climate
    {
        public Climate(WeatherSteps steps, WeatherYear year, WeatherRegion region)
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
            Spells = [.. climate.Spells.Select((spell, i) => new Spell(steps, year, spell,
                WeatherHash.Key(KeyOf("spell", spell.SameEverywhere ? "" : region.Id), spell.Weather) + (ulong)climate.Spells.Take(i).Count(other => other.Weather == spell.Weather), where))];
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
            NightMinutes = rule.NightSteps == 0 ? 0 : (rule.NightUntil - rule.NightFrom + (rule.NightUntil < rule.NightFrom ? 24 : 0)) * 60;
        }

        /// <summary>The heaviest step, whose chain the rule keeps to.</summary>
        public int Kind { get; }

        public int Least { get; }
        public int Most { get; }
        public int NightSteps { get; }
        public double NightFrom { get; }

        /// <summary>How long the night is, 0 without its steps.</summary>
        public double NightMinutes { get; }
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
                if (_depths[i] != (i > 0 ? _depths[i - 1] + 1 : until > 1e-9 ? 1 : _depths[0]))
                    throw new ArgumentException($"{where}: standing weather leaves out no step, and \"{steps[steps.Step(Kind, _depths[i] - 1)].Id}\" before \"{steps[shares[i].Kind].Id}\" has no share");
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
                return 0.5 * part / from;
            for (var i = 0; i < _until.Length; i++)
            {
                // the heaviest step ends at its middle, the others half a step past it
                var last = i == _until.Length - 1;
                if (part < _until[i] || last)
                    return _depths[i] - 0.5 + (last ? 0.5 : 1) * Math.Clamp((part - from) / (_until[i] - from), Faintest, 1);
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
            var value = (1 - toNext) * SplitMix64.NextDouble(ref here) + toNext * SplitMix64.NextDouble(ref next);
            double small = Math.Min(toNext, 1 - toNext), large = 1 - small;
            if (value < small)
                return value * value / (2 * small * large);
            if (value <= large)
                return (value - small / 2) / large;
            return 1 - (1 - value) * (1 - value) / (2 * small * large);
        }
    }

    /// <summary>A spell: whether one is on at a minute, and how deep.</summary>
    sealed class Spell
    {
        readonly ulong _key;
        readonly double _start, _every, _likeliest;
        readonly double[] _chances;
        readonly WeatherLasts _lasts;
        readonly double _longest;
        readonly int _depth;
        readonly bool _always;

        public Spell(WeatherSteps steps, WeatherYear year, WeatherSpell spell, ulong key, string where)
        {
            Kind = steps.Find(spell.Weather, where);
            Zones = [.. spell.Zones];
            ClearSkyOnly = spell.ClearSkyOnly;
            _key = key;
            _always = spell.Always;
            _every = spell.From is null ? StretchMinutes : MinutesPerDay;
            _start = spell.From * 60 ?? 0;
            Anywhere = spell.From is null;
            _chances = [.. year.Numbers(spell.Per30Days, spell.Seasons, where).Select(count => count * _every / MinutesPer30Days)];
            _likeliest = _chances.Max();
            _lasts = spell.Lasts ?? (_always ? new(0, 0, 0) : throw new ArgumentException($"{where}: the spell of \"{spell.Weather}\" doesn't say how long it lasts"));
            _longest = Math.Min(_lasts.Most * 60, 1000 * _every);
            _depth = steps.Depth(Kind);
        }

        public int Kind { get; }
        public string[] Zones { get; }
        public bool ClearSkyOnly { get; }

        /// <summary>It begins at any minute of its stretch, not at an hour of the day.</summary>
        bool Anywhere { get; }

        /// <summary>
        /// The depth on its chain, of several the deepest. Its lightest step shows from its first minute to its last, however weak; before and
        /// after it is too faint to.
        /// </summary>
        public double DepthAt(ulong seed, double minute, WeatherYear year)
        {
            if (_always)
                return _depth;
            var last = (long)Math.Floor((minute + FaintMinutes - _start) / _every);
            var first = (minute - FaintMinutes - _longest - _start) / _every;
            double deepest = 0;
            for (var number = (long)(Anywhere ? Math.Floor(first) : Math.Ceiling(first)); number <= last; number++)
            {
                var draws = Draws(seed, _key, number);
                var chance = SplitMix64.NextDouble(ref draws);
                if (chance >= _likeliest || chance >= year.MixAt(_start + number * _every).Of(_chances))
                    continue;
                var life = Hours(_lasts, Bell(ref draws)) * 60;
                var began = _start + (number + (Anywhere ? SplitMix64.NextDouble(ref draws) : 0)) * _every;
                var age = minute - began;
                deepest = Math.Max(deepest, age >= 0 && age < life ? Math.Min(_depth, 0.5 + _depth * Math.Max(Faintest, Smooth(Math.Min(age, life - age) / Math.Min(SpellMinutes, life / 3))))
                    : 0.5 * (1 - Math.Max(-age, age - life) / FaintMinutes));
            }
            return deepest;
        }
    }
}
