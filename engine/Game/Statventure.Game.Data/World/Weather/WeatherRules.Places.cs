namespace Statventure.Game.Data.World.Weather;

// The weather at a place: a region's answer, layer by layer, and the blend over a border.
public sealed partial class WeatherRules
{
    /// <summary>A rule's heavier hours come on over the hour before them and go over the hour after, so they too ease.</summary>
    const double HeavierEase = 60;

    /// <summary>A night's sky comes up and goes over this many minutes of its hours.</summary>
    internal const double SkyEase = 30;

    /// <summary>
    /// How often a strength that moves evenly between even draws lies below 0, 1/16, 2/16 … 1: what turns it into a share of
    /// the time (∫₀¹ P((1 − s)·U + s·V ≤ x) ds). It is the same from 1 down, so the middle and up follow.
    /// </summary>
    internal static readonly double[] WanderShares =
        [0, 0.016607, 0.055256, 0.109276, 0.174822, 0.248988, 0.329334, 0.413683, 0.5, 0.586317, 0.670666, 0.751012, 0.825178, 0.890724, 0.944744, 0.983393, 1];

    /// <summary>A region with its climate worked out against the kinds.</summary>
    sealed class Region
    {
        public readonly string Id;
        public readonly WeatherClimate Climate;
        public readonly double Left, Top, Right, Bottom;
        public readonly ulong Hash;
        public readonly FrontSpec[] Fronts;
        public readonly SpellSpec[] Spells;
        public readonly (int Kind, ulong Hash, ClimateSky Sky)[] Skies;
        public readonly double[] LettingIn;

        /// <summary>What each kind's steps become here, by the height's band and the kind.</summary>
        public readonly Falling[][] Falls;

        public readonly int[] Standing = [];
        public readonly double[] StandingShares = [];
        public readonly int AtLeast = -1;
        public readonly int[] RuleSteps = [];

        public Region(WeatherRules rules, WeatherRegion region)
        {
            Id = region.Id;
            Climate = region.Climate;
            (Left, Top, Right, Bottom) = (region.Left, region.Top, region.Right, region.Bottom);
            Hash = WeatherHash.Of(Id);
            var index = rules._index;
            Fronts = [.. Climate.Fronts.Select(front => new FrontSpec(index[front.Kind], WeatherHash.Of(front.Kind), front.PerThirtyDays, rules._kinds[index[front.Kind]].Front!, front.From, front.Against))];
            Spells = [.. Climate.Spells.Select(spell => new SpellSpec(index[spell.Kind], WeatherHash.Of(spell.Kind), spell))];
            Skies = [.. Climate.Skies.Select(sky => (index[sky.Kind], WeatherHash.Of(sky.Kind), sky))];
            LettingIn = [.. Enumerable.Range(0, rules._kinds.Length).Select(kind =>
            {
                for (var step = kind; step >= 0; step = rules._steps.Parent(step))
                    if (Climate.LettingIn.TryGetValue(rules._kinds[step].Id, out var share))
                        return share;
                return 1;
            })];
            var has = new bool[rules._kinds.Length];
            foreach (var kind in Climate.Kinds)
                has[index[kind]] = true;
            Falls = [.. Enumerable.Range(0, rules._heights.Length + 1).Select(band => Enumerable.Range(0, has.Length)
                .Select(kind => new Falling(rules, has, kind, band == 0 ? double.NegativeInfinity : rules._heights[band - 1])).ToArray())];
            if (Climate.Standing is { } standing)
            {
                Standing = [.. standing.Steps.Select(step => index[step.Kind])];
                var sum = standing.Steps.Sum(step => step.Share);
                StandingShares = [.. standing.Steps.Select(step => step.Share / sum)];
            }
            if (Climate.Rule is { } rule)
            {
                RuleSteps = rules._steps.Chain(index[rule.AtMost]).ToArray();
                AtLeast = Array.IndexOf(RuleSteps, index[rule.AtLeast]);
            }
        }

        /// <summary>How far a point is from the region's rectangle, 0 inside.</summary>
        public double Distance(double x, double y)
        {
            var dx = Math.Max(0, Math.Max(Left - x, x - Right));
            var dy = Math.Max(0, Math.Max(Top - y, y - Bottom));
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }

    sealed record FrontSpec(int Kind, ulong Hash, double PerThirtyDays, WeatherFrontShape Shape, WeatherPlace? From, double Against);

    sealed record SpellSpec(int Kind, ulong Hash, ClimateSpell Spell);

    /// <summary>
    /// What a kind's steps turn into over a region's ground: first the height freezes each (rain is snow above the snow
    /// line), unless the climate doesn't have the cold form (rain stays rain where it never snows); then a step the climate
    /// doesn't have thaws or eases until one fits, or nothing is left. Steps that become the same one share its length, so
    /// the level still moves without a jump.
    /// </summary>
    sealed class Falling
    {
        readonly double[] _from;
        readonly double[] _to;
        readonly int _kind;
        readonly bool _nothing;
        readonly bool _same = true;

        public Falling(WeatherRules rules, bool[] has, int kind, double height)
        {
            var steps = rules._steps;
            var from = new List<double> { 0, WeatherSteps.Clear };
            var to = new List<double> { 0, WeatherSteps.Clear };
            _kind = steps.Root;

            // A cold form eases to the cold form below it, so a climate without the first has none of them.
            var cold = false;
            foreach (var step in steps.Chain(kind))
                if (rules.Frozen(step, height) is var frozen && frozen != step)
                {
                    cold = has[frozen];
                    break;
                }
            foreach (var step in steps.Chain(kind))
            {
                var falls = rules.Fitting(cold ? rules.Frozen(step, height) : step, has);
                _same &= falls == step;
                if (falls == _kind)
                    from[^1] = steps.End(step);
                else
                {
                    from.Add(steps.End(step));
                    to.Add(steps.End(falls));
                    _kind = falls;
                }
            }
            (_from, _to, _nothing) = ([.. from], [.. to], _kind == steps.Root);
        }

        public WeatherPoint Of(double level)
        {
            if (_nothing)
                return new(_kind, 0);
            if (_same)
                return new(_kind, level);
            var i = 1;
            while (i < _from.Length - 1 && level > _from[i])
                i++;
            return new(_kind, _to[i - 1] + (level - _from[i - 1]) / (_from[i] - _from[i - 1]) * (_to[i] - _to[i - 1]));
        }
    }

    /// <summary>What a kind is at a height.</summary>
    int Frozen(int kind, double height)
    {
        WeatherFreeze? reached = null;
        foreach (var freeze in _kinds[kind].Freezes)
            if (freeze.FromHeight <= height && (reached is null || freeze.FromHeight > reached.FromHeight))
                reached = freeze;
        return reached is null ? kind : _index[reached.Kind];
    }

    /// <summary>The kind itself where a climate has it, else what it thaws to where it has that, else the next lighter one that fits.</summary>
    int Fitting(int kind, bool[] has)
    {
        for (; kind != _steps.Root; kind = _steps.Parent(kind))
        {
            if (has[kind])
                return kind;
            if (_kinds[kind].Thaws is { } thaws && has[_index[thaws]])
                return _index[thaws];
        }
        return kind;
    }

    /// <summary>What a place is made of: land or sea, and which heights that freeze something it reaches.</summary>
    readonly record struct Ground(bool Land, int Band);

    /// <summary>The weather's point at a place: its region's answer, or the mean of the near regions' by how near each is.</summary>
    internal WeatherPoint PointAt(ulong seed, double x, double y, double minute, out WeatherSource source)
    {
        var count = _regions.Length;
        Span<double> weights = count <= 64 ? stackalloc double[count] : new double[count];
        var home = Weigh(x, y, weights);
        source = WeatherSource.None;
        if (home < 0)
            return _steps.Nothing;

        var ground = new Ground(_world.LandAt(x, y), Band(_world.HeightAt(x, y)));

        // The fronts over the place, before any region's ground and climate change them.
        var alive = Skies(seed, minute);
        Span<double> strengths = alive.Length <= 256 ? stackalloc double[alive.Length] : new double[alive.Length];
        for (var i = 0; i < alive.Length; i++)
            strengths[i] = At(alive[i], minute) is { Strength: > 0 } now ? Over(now, x, y) : 0;

        if (weights[home] == 1)
            return Answer(seed, home, x, y, ground, minute, alive, strengths, out source);
        Span<WeatherPoint> points = count <= 64 ? stackalloc WeatherPoint[count] : new WeatherPoint[count];
        Span<double> shares = count <= 64 ? stackalloc double[count] : new double[count];
        Span<WeatherSource> sources = count <= 64 ? stackalloc WeatherSource[count] : new WeatherSource[count];
        var near = 0;
        for (var region = 0; region < count; region++)
            if (weights[region] > 0)
            {
                shares[near] = weights[region];
                points[near] = Answer(seed, region, x, y, ground, minute, alive, strengths, out sources[near]);
                near++;
            }
        var mean = _steps.Mean(points[..near], shares[..near]);

        // It comes from the nearest region's weather that goes through the step shown.
        var shown = _steps.Shown(mean);
        double most = 0;
        for (var i = 0; i < near; i++)
            if (shares[i] > most && _steps.Reaches(points[i], shown))
                (most, source) = (shares[i], sources[i]);
        return mean;
    }

    /// <summary>
    /// How much each region's climate counts at a point (the sum is 1) and the region the point belongs to. On a border both
    /// sides count alike; a region whose rectangle is <see cref="_blend"/> further off than the nearest doesn't count. A
    /// region with a fixed rule isn't blended with those without one inside it (the rule holds at every point of it), and
    /// beside it counts up to wholly, so its weather runs out over the border and not into it. Two with rules blend with
    /// each other, as those without do.
    /// </summary>
    int Weigh(double x, double y, Span<double> weights)
    {
        var home = -1;
        for (var i = 0; i < _regions.Length; i++)
        {
            weights[i] = _regions[i].Distance(x, y);
            if (home < 0 || weights[i] < weights[home])
                home = i;
        }
        if (home < 0)
            return home;
        if (_blend == 0)
        {
            weights.Clear();
            weights[home] = 1;
            return home;
        }
        var nearest = weights[home];
        double open = 0, ruled = 0, rest = 1;
        for (var i = 0; i < weights.Length; i++)
        {
            weights[i] = Math.Max(0, 1 - (weights[i] - nearest) / _blend);
            if (_regions[i].AtLeast < 0)
                open += weights[i];
            else
            {
                ruled += weights[i];
                rest *= 1 - weights[i];
            }
        }
        for (var i = 0; i < weights.Length; i++)
            if (weights[i] > 0)
                weights[i] *= _regions[i].AtLeast < 0 ? rest / open : (1 - rest) / ruled;
        return home;
    }

    /// <summary>What the weather would be if the place were <paramref name="which"/> region's (Docs/Game/World.md, "At a place and minute").</summary>
    WeatherPoint Answer(ulong seed, int which, double x, double y, Ground ground, double minute, Front[] alive, ReadOnlySpan<double> strengths, out WeatherSource source)
    {
        var region = _regions[which];
        var over = Spells(seed, region, x, y, ground, minute, overFronts: true);
        var fronts = Moving(seed, which, ground, minute, alive, strengths, out var standing);
        var under = Spells(seed, region, x, y, ground, minute, overFronts: false);
        var sky = SkyOf(seed, region, minute);

        // The lowest layer first; the source is the topmost layer that goes through the step shown.
        var point = _steps.Over(over, _steps.Over(fronts, _steps.Over(under, sky)));
        var shown = _steps.Shown(point);
        source = shown == _steps.Root ? WeatherSource.None
            : _steps.Reaches(over, shown) ? WeatherSource.Spell
            : _steps.Reaches(fronts, shown) ? (standing ? WeatherSource.Standing : WeatherSource.Front)
            : _steps.Reaches(under, shown) ? WeatherSource.Spell : WeatherSource.Sky;
        if (region.AtLeast < 0)
            return point;
        var ruled = Ruled(region, point, minute);
        if (_steps.Shown(ruled) != shown)
            source = WeatherSource.Standing;
        return ruled;
    }

    /// <summary>The fronts over the place and the region's standing weather together.</summary>
    WeatherPoint Moving(ulong seed, int which, Ground ground, double minute, Front[] alive, ReadOnlySpan<double> strengths, out bool standing)
    {
        var region = _regions[which];
        var falls = region.Falls[ground.Band];
        Span<WeatherPoint> points = alive.Length < 256 ? stackalloc WeatherPoint[alive.Length + 1] : new WeatherPoint[alive.Length + 1];
        Span<double> here = alive.Length < 256 ? stackalloc double[alive.Length + 1] : new double[alive.Length + 1];
        var count = 0;
        if (region.Standing.Length > 0)
        {
            var stands = StandingOf(seed, region, minute, out here[0]);
            points[count++] = falls[stands.Kind].Of(stands.Level);
        }
        var fronts = count;
        for (var i = 0; i < alive.Length; i++)
        {
            var strength = alive[i].Region == which ? strengths[i] : strengths[i] * region.LettingIn[alive[i].Kind];
            if (strength <= 0)
                continue;
            here[count] = strength;
            points[count++] = falls[alive[i].Kind].Of(LevelOf(alive[i].Kind, strength));
        }
        var together = _steps.Together(points[..count], here[..count], out var winner);
        standing = winner >= 0 && winner < fronts;
        return together;
    }

    int Band(double height)
    {
        var band = 0;
        while (band < _heights.Length && _heights[band] <= height)
            band++;
        return band;
    }

    /// <summary>
    /// The region's standing weather. Beside fronts it is as strong as its drawn strength makes it, from half a front's to a
    /// whole one's: it is always there.
    /// </summary>
    WeatherPoint StandingOf(ulong seed, Region region, double minute, out double beside)
    {
        var stretch = minute / (region.Climate.Standing!.EveryHours * MinutesPerHour);
        var whole = Math.Floor(stretch);
        var from = Drawn((long)whole);
        var strength = from + (Drawn((long)whole + 1) - from) * (stretch - whole);

        beside = (1 + strength) / 2;

        // The strength as a share of the time, then the step that share falls in.
        var place = strength * (WanderShares.Length - 1);
        var i = Math.Min((int)place, WanderShares.Length - 2);
        var share = WanderShares[i] + (WanderShares[i + 1] - WanderShares[i]) * (place - i);
        var step = 0;
        while (step < region.Standing.Length - 1 && share >= region.StandingShares[step])
            share -= region.StandingShares[step++];
        var kind = region.Standing[step];
        return new(region.Standing[^1], _steps.Start(kind) + Clamp01(share / region.StandingShares[step]) * (_steps.End(kind) - _steps.Start(kind)));

        double Drawn(long at)
        {
            var state = WeatherHash.State(seed, WeatherHash.Standing, region.Hash, 0, at);
            return SplitMix64.NextDouble(ref state);
        }
    }

    WeatherPoint Spells(ulong seed, Region region, double x, double y, Ground ground, double minute, bool overFronts)
    {
        // From the last to the first: the first one given lies over the others.
        var point = _steps.Nothing;
        for (var i = region.Spells.Length - 1; i >= 0; i--)
        {
            var (kind, spell) = (region.Spells[i].Kind, region.Spells[i].Spell);
            if (spell.OverFronts != overFronts || !(ground.Land || spell.AtSea))
                continue;
            var level = spell.Within is { } within ? InCircle(kind, Reach(within, x, y)) : _steps.Full(kind);
            if (level > 0 && spell.EveryHours > 0)
                level *= Lasting(seed, region, region.Spells[i], minute);
            var falls = region.Falls[ground.Band][kind].Of(level);
            point = _steps.Over(falls with { Level = Math.Min(_steps.Full(falls.Kind), falls.Level) }, point);
        }
        return point;
    }

    /// <summary>
    /// A kind's level by how far from its circle's middle a place is (1: its edge): whole within nine tenths, down through its
    /// steps to the clear sky at the edge, and nothing is left of it a tenth further out.
    /// </summary>
    double InCircle(int kind, double reach)
        => reach <= 1 ? WeatherSteps.Clear + (_steps.Full(kind) - WeatherSteps.Clear) * Math.Min(1, (1 - reach) * 10)
            : WeatherSteps.Clear * Math.Max(0, 1 - (reach - 1) * 10);

    /// <summary>How far in a spell is at a minute, 0 to 1: the strongest of the draws it can still come from.</summary>
    static double Lasting(ulong seed, Region region, SpellSpec spec, double minute)
    {
        var spell = spec.Spell;
        var every = spell.EveryHours * MinutesPerHour;
        var since = minute - spell.FromHour * MinutesPerHour;
        double strongest = 0;
        for (var at = (long)Math.Floor((since - (spell.SpreadHours + spell.MaxHours) * MinutesPerHour) / every); at <= (long)Math.Floor(since / every); at++)
        {
            var state = WeatherHash.State(seed, WeatherHash.Spells, region.Hash, spec.Hash, at);
            if (SplitMix64.NextDouble(ref state) >= spell.Chance)
                continue;
            var into = since - at * every - SplitMix64.NextDouble(ref state) * spell.SpreadHours * MinutesPerHour;
            var left = Between(ref state, spell.MinHours, spell.MaxHours) * MinutesPerHour - into;
            if (into > 0 && left > 0)
                strongest = Math.Max(strongest, Math.Min(1, Math.Min(into, left) / (spell.EaseHours * MinutesPerHour)));
        }
        return strongest;
    }

    WeatherPoint SkyOf(ulong seed, Region region, double minute)
    {
        // From the last to the first, as the spells.
        var point = _steps.Nothing;
        for (var i = region.Skies.Length - 1; i >= 0; i--)
        {
            var (kind, hash, sky) = region.Skies[i];
            var into = Into(minute, sky.FromHour, sky.ToHour);
            if (into < 0)
                continue;

            // The night's number and no region: a night belongs to the whole continent. It is the day the night began on, so
            // hours that begin after midnight are still the night before's.
            var night = (long)Math.Floor((minute - sky.FromHour * MinutesPerHour) / MinutesPerDay) - (sky.FromHour < 12 ? 1 : 0);
            var state = WeatherHash.State(seed, WeatherHash.Skies, 0, hash, night);
            if (SplitMix64.NextDouble(ref state) < sky.Chance)
                point = _steps.Over(new(kind, _steps.Full(kind) * Math.Min(1, Math.Min(into, Wrap((sky.ToHour - sky.FromHour) * MinutesPerHour) - into) / SkyEase)), point);
        }
        return point;
    }

    /// <summary>A point brought under the region's rule: on the rule's own steps, heavier by its hours, no lighter than its least.</summary>
    WeatherPoint Ruled(Region region, WeatherPoint point, double minute)
    {
        var steps = region.RuleSteps;
        var level = Math.Min(point.Level, _steps.Shared(point.Kind, steps[^1]));

        // How many of the rule's steps up that is, a part of one included.
        var step = 0;
        while (step < steps.Length - 1 && level >= _steps.End(steps[step]))
            step++;
        var up = step + Clamp01((level - _steps.Start(steps[step])) / (_steps.End(steps[step]) - _steps.Start(steps[step])));
        up = Math.Min(steps.Length, Math.Max(up, region.AtLeast) + Heavier(region.Climate.Rule!, minute));
        var whole = Math.Min((int)up, steps.Length - 1);
        return new(steps[^1], Math.Min(_steps.Full(steps[^1]), _steps.Start(steps[whole]) + (up - whole) * (_steps.End(steps[whole]) - _steps.Start(steps[whole]))));
    }

    /// <summary>How much of a step heavier the rule's hours make it: 1 in them, coming on before and going after.</summary>
    static double Heavier(ClimateRule rule, double minute)
    {
        if (rule.HeavierFromHour == rule.HeavierToHour)
            return 0;
        if (Into(minute, rule.HeavierFromHour, rule.HeavierToHour) >= 0)
            return 1;
        var before = Wrap(rule.HeavierFromHour * MinutesPerHour - minute);
        var after = Wrap(minute - rule.HeavierToHour * MinutesPerHour);
        return Math.Max(0, 1 - Math.Min(before, after) / HeavierEase);
    }
}
