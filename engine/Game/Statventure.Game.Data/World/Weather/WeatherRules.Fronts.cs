namespace Statventure.Game.Data.World.Weather;

// The fronts: worked out from hashes for each six-hour stretch of the clock, then moved by their age alone.
public sealed partial class WeatherRules
{
    /// <summary>
    /// How far past the first half step a front goes in its middle at its full strength, in parts of its steps (more than it can show, so that
    /// its heaviest step has some width). From there its depth falls with the square of the distance, and its lightest step ends at its radius.
    /// </summary>
    internal const double Fullness = 1.25;

    /// <summary>Past its radius a front is too faint to show but still there, so that nothing else changes at once where it begins: up to this square of the distance, in radii.</summary>
    const double Faint = 1.2;

    /// <summary>Below this strength, at the two ends of its life, a front fades altogether; above it, only its heavier steps shrink.</summary>
    const double Thin = 0.02;

    /// <summary>Fronts and spells without an hour are drawn for each stretch of this many minutes.</summary>
    const double StretchMinutes = 360;

    /// <summary>A front is born so far upwind that it lies where it was drawn, in its region, at this part of its life.</summary>
    const double Lead = 0.35;

    /// <summary>The most fronts of one kind a region can send out in a stretch.</summary>
    const double MostInStretch = 16;

    readonly Birth[] _births;
    readonly double _longestLife;
    readonly Stretch<Front>?[] _born;
    readonly Stretch<Passing>?[] _alive;

    /// <summary>Every front alive at a minute, for the map. <paramref name="into"/> is emptied first; it makes no garbage once it has the room.</summary>
    /// <remarks>These are the clouds as they drift: what a region's climate, its height or a border makes of them only <see cref="WeatherAt"/> says.</remarks>
    public void FrontsAt(ulong seed, double minute, List<WeatherFront> into)
    {
        CheckMinute(minute);
        into.Clear();
        foreach (ref readonly var passing in Alive(seed, minute).AsSpan())
        {
            ref readonly var front = ref passing.Front;
            if (!front.At(minute, out var middle, out var radius, out var strength))
                continue;
            ref readonly var birth = ref _births[front.Birth];
            into.Add(new(_steps[birth.Kind], _regions[birth.Region], middle, radius, strength, _steps.Depth(birth.Kind), front.VelocityX, front.VelocityY, front.Born, front.Life));
        }
    }

    /// <summary>The fronts over a place, each with its depth before the ground changes it.</summary>
    void Collect(ulong seed, WeatherPoint place, double minute, ref OverPlace over)
    {
        foreach (ref readonly var passing in Alive(seed, minute).AsSpan())
        {
            ref readonly var front = ref passing.Front;
            if (!passing.Near(place) || !front.At(minute, out var middle, out var radius, out var strength))
                continue;
            var out2 = Square(place, middle) / (radius * radius);
            if (!(out2 < Faint))
                continue;
            ref readonly var birth = ref _births[front.Birth];
            over.Add(new(birth.Kind, birth.Region, DepthAt(out2, _steps.Depth(birth.Kind), strength), front.SnowLine));
        }
    }

    /// <summary>The depth of a front of so many steps, by the square of the distance from its middle in radii.</summary>
    static double DepthAt(double out2, int steps, double strength) =>
        Math.Min(1, strength / Thin) * (out2 <= 1 ? 0.5 + steps * Fullness * (1 - out2) * strength : 0.5 * (Faint - out2) / (Faint - 1));

    /// <summary>The square of the distance, in radii, up to which a front holds a depth of half a step or more; below 0 when it doesn't.</summary>
    internal static double OutAt(double depth, int steps, double strength) =>
        1 - (depth / Math.Min(1, strength / Thin) - 0.5) / (steps * Fullness * strength);

    /// <summary>
    /// Every front that lives in a minute's stretch, whenever it was born, kept for the next question. Two threads may work the same one
    /// out: they get the same, and either may stay. A place in a table holds one whole stretch or another, never a mixture.
    /// </summary>
    Passing[] Alive(ulong seed, double minute)
    {
        var stretch = (long)Math.Floor(minute / StretchMinutes);
        ref var place = ref _alive[(int)((ulong)stretch % (ulong)_alive.Length)];
        if (Volatile.Read(ref place) is { } known && known.Number == stretch && known.Seed == seed)
            return known.Fronts;
        double from = stretch * StretchMinutes, until = from + StretchMinutes;
        var fronts = new List<Passing>();
        for (var number = (long)Math.Floor((from - _longestLife) / StretchMinutes); number <= stretch; number++)
            foreach (ref readonly var front in Fronts(seed, number).AsSpan())
                if (front.Born < until && front.Born + front.Life > from)
                    fronts.Add(Passing.Between(front, from, until));
        var made = new Stretch<Passing>(seed, stretch, [.. fronts]);
        Volatile.Write(ref place, made);
        return made.Fronts;
    }

    /// <summary>The fronts born in a stretch, kept the same way. Those of a source with hours count to the stretch the hours begin in.</summary>
    Front[] Fronts(ulong seed, long stretch)
    {
        ref var place = ref _born[(int)((ulong)stretch % (ulong)_born.Length)];
        if (Volatile.Read(ref place) is { } known && known.Number == stretch && known.Seed == seed)
            return known.Fronts;
        var begins = stretch * StretchMinutes;
        var season = Year.MixAt(begins);
        var fronts = new List<Front>();
        for (var i = 0; i < _births.Length; i++)
        {
            ref readonly var birth = ref _births[i];
            double from = begins, expected;
            if (birth.From is { } hour)
            {
                DayOf(begins, hour, out var since);
                from = since == 0 ? begins : begins + MinutesPerDay - since;
                if (from >= begins + StretchMinutes)
                    continue;
                expected = Year.MixAt(from).Of(birth.Counts);
            }
            else
                expected = season.Of(birth.Counts);
            var draws = Draws(seed, birth.Key, stretch);
            for (var count = Math.Floor(expected + SplitMix64.NextDouble(ref draws)); count >= 1; count--)
                fronts.Add(Born(birth, i, from, ref draws));
        }
        var made = new Stretch<Front>(seed, stretch, [.. fronts]);
        Volatile.Write(ref place, made);
        return made.Fronts;
    }

    Front Born(in Birth birth, int index, double from, ref ulong draws)
    {
        var born = from + SplitMix64.NextDouble(ref draws) * birth.Span;
        var snowLine = Year.MixAt(born).Of(_snowLines);
        var (radius, speed, life) = birth.Form.Drawn(birth.Places is not null, ref draws);
        radius *= _unitsPerKm;
        speed *= _unitsPerKm;
        double turn = 2 * SplitMix64.NextDouble(ref draws) - 1, acrossX = SplitMix64.NextDouble(ref draws), acrossY = SplitMix64.NextDouble(ref draws);
        var place = birth.Places is { } places ? places[Math.Min(places.Length - 1, (int)(acrossX * places.Length))] : null;
        double x = 0, y = 0;
        if ((place?.Wind ?? birth.Wind) is { } wind)
            (x, y) = Blowing(wind.From + turn * wind.Spread);
        x *= speed;
        y *= speed;
        if (place is not null)
            return new(index, place.At.X, place.At.Y, x, y, radius, born, life, snowLine, true);
        var region = _regions[birth.Region];
        return new(index, region.X0 + acrossX * (region.X1 - region.X0) - x * Lead * life, region.Y0 + acrossY * (region.Y1 - region.Y0) - y * Lead * life,
            x, y, radius, born, life, snowLine, false);
    }

    static double Between(double low, double high, ref ulong draws) => low + (high - low) * SplitMix64.NextDouble(ref draws);

    /// <summary>The key of what a region has of one sort: from its id, so that a region added later changes no other's weather.</summary>
    static ulong KeyOf(string sort, string region) => WeatherHash.Key(WeatherHash.Key(0, sort), region);

    /// <summary>The draws of one thing in one stretch or on one day.</summary>
    static ulong Draws(ulong seed, ulong key, long number) => WeatherHash.Mix(WeatherHash.Mix(seed ^ key) + (ulong)number * 0xD1342543DE82EF95);

    /// <summary>The direction a wind from <paramref name="degrees"/> blows in, y to the south: a unit vector, by sums and products alone (its series, to about 1e-13).</summary>
    internal static (double X, double Y) Blowing(double degrees)
    {
        var quarter = Math.Floor(degrees / 90 + 0.5);
        var t = (degrees - quarter * 90) * (Math.PI / 180);
        var tt = t * t;
        var sine = t * (1 - tt / 6 * (1 - tt / 20 * (1 - tt / 42 * (1 - tt / 72 * (1 - tt / 110 * (1 - tt / 156))))));
        var cosine = 1 - tt / 2 * (1 - tt / 12 * (1 - tt / 30 * (1 - tt / 56 * (1 - tt / 90 * (1 - tt / 132 * (1 - tt / 182))))));
        return (int)(quarter - 4 * Math.Floor(quarter / 4)) switch
        {
            0 => (-sine, cosine),
            1 => (-cosine, -sine),
            2 => (sine, -cosine),
            _ => (cosine, sine),
        };
    }

    /// <summary>Everything that sends out fronts: each kind a climate gives a number of, and each source. Its key comes from the names, never from a place in a list.</summary>
    Birth[] Births(WeatherWind? wind)
    {
        var forms = Enumerable.Range(0, _steps.Count).Select(kind => _steps[kind].Front is { } form ? new FrontForm(_steps[kind], form, _steps.Depth(kind)) : null).ToArray();
        var births = new List<Birth>();
        for (var r = 0; r < _regions.Length; r++)
        {
            if (_regions[r].Climate is not { } climate)
                continue;
            ulong born = KeyOf("front", _regions[r].Id), sent = KeyOf("source", _regions[r].Id);
            string fronts = $"the fronts of \"{_regions[r].Id}\"", sources = $"a source of \"{_regions[r].Id}\"";
            foreach (var (season, counts) in climate.Seasons)
                foreach (var id in counts.Keys)
                    if (!climate.Fronts.ContainsKey(id))
                        throw new ArgumentException($"{fronts}: \"{id}\" in the season \"{season}\" isn't among the year's");
            foreach (var (id, count) in climate.Fronts.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                var own = climate.Seasons.Where(season => season.Value.ContainsKey(id)).Select(season => KeyValuePair.Create(season.Key, season.Value[id]));
                Add(WeatherHash.Key(born, id), r, _steps.Find(id, fronts), Year.Numbers(count, own, fronts), climate.Wind ?? wind);
            }
            for (var s = 0; s < climate.Sources.Count; s++)
            {
                var source = climate.Sources[s];
                var kind = _steps.Find(source.Weather, sources);
                var before = climate.Sources.Take(s).Count(other => other.Weather == source.Weather);
                if (source.Places.Count == 0)
                    throw new ArgumentException($"{sources} needs a place");
                if (source.From is null != source.Until is null)
                    throw new ArgumentException($"{sources} needs both its hours or none");
                var hours = source.Until - source.From is { } span ? span > 0 ? span : span + 24 : StretchMinutes / 60;
                Add(WeatherHash.Key(sent, source.Weather) + (ulong)before, r, kind, Year.Numbers(source.Per30Days, source.Seasons, sources),
                    source.Wind ?? climate.Wind ?? wind, [.. source.Places], source.From * 60, hours * 60);
            }
        }
        return [.. births];

        void Add(ulong key, int region, int kind, double[] counts, WeatherWind? wind, WeatherPlace[]? places = null, double? from = null, double span = StretchMinutes)
        {
            if (forms[kind] is not { } form || counts.Max() <= 0)
                return;
            var every = from is null ? StretchMinutes : MinutesPerDay;
            births.Add(new(key, region, kind, form, [.. counts.Select(count => Math.Min(count * every / MinutesPer30Days, MostInStretch))], wind, places, from, span));
        }
    }

    /// <summary>
    /// What sends out fronts of one kind: how many on average by season, a stretch or a day, the places a source has, and the
    /// minutes it takes for them, a day's from the minute <paramref name="From"/> on or a whole stretch.
    /// </summary>
    readonly record struct Birth(ulong Key, int Region, int Kind, FrontForm Form, double[] Counts, WeatherWind? Wind, WeatherPlace[]? Places, double? From, double Span);

    /// <summary>What a front of a kind is drawn from: a speed and a life of its own, or both from how long its heaviest step stays.</summary>
    sealed class FrontForm
    {
        /// <summary>
        /// The life of a front that stays so long, by how often its whole width passes a place in it: one born over its region, and one
        /// that a source sends out and that has to be gone soon after it came.
        /// </summary>
        const double PassesLow = 1.2, PassesHigh = 1.9, SentLow = 1, SentHigh = 1.5;

        /// <summary>How much of a front that stays long is large rather than slow.</summary>
        const double Larger = 0.6;

        readonly double _radiusLow, _radiusHigh, _speedLow, _speedHigh, _lifeLow, _lifeHigh, _core;
        readonly WeatherLasts? _lasts;

        public FrontForm(WeatherKind kind, WeatherFrontForm form, int steps)
        {
            (_radiusLow, _radiusHigh) = (form.RadiusLow, form.RadiusHigh);
            _speedHigh = Needed(form.SpeedHigh, "how fast it goes at most");
            _lasts = kind.Lasts;
            if (_lasts is not null)
            {
                if (!(_speedHigh > 0))
                    throw new ArgumentException($"the front of \"{kind.Id}\" stays for a time, so it has to move");
                // the part of its width its heaviest step has at its full strength
                _core = Math.Sqrt(OutAt(steps - 0.5, steps, 1));
                LongestLife = _lasts.Most * 60 / _core * Math.Max(PassesHigh, SentHigh);
                return;
            }
            _speedLow = Needed(form.SpeedLow, "how fast it goes at least, or how long the weather lasts");
            _lifeLow = Needed(form.LifeLow, "how long it lives at least, or how long the weather lasts");
            _lifeHigh = Needed(form.LifeHigh, "how long it lives at most, or how long the weather lasts");
            LongestLife = _lifeHigh * 60;

            double Needed(double? number, string what) => number ?? throw new ArgumentException($"the front of \"{kind.Id}\" doesn't say {what}");
        }

        /// <summary>In minutes.</summary>
        public double LongestLife { get; }

        /// <summary>The radius in km, the speed in km a minute and the life in minutes.</summary>
        public (double Radius, double Speed, double Life) Drawn(bool sent, ref ulong draws)
        {
            if (_lasts is null)
            {
                var life = WeatherRules.Between(_lifeLow, _lifeHigh, ref draws) * 60;
                var size = WeatherRules.Between(_radiusLow, _radiusHigh, ref draws);
                return (size, WeatherRules.Between(_speedLow, _speedHigh, ref draws) / 60, life);
            }
            var bell = Bell(ref draws);
            var pass = Hours(_lasts, bell) * 60 / _core;
            var radius = _radiusLow + (_radiusHigh - _radiusLow) * (Larger * bell + (1 - Larger) * SplitMix64.NextDouble(ref draws));
            // what would have to go faster than it may is smaller instead, so that it still stays as long
            var speed = Math.Min(2 * radius / pass, _speedHigh / 60);
            radius = Math.Min(radius, speed * pass / 2);
            return (radius, speed, pass * (sent ? WeatherRules.Between(SentLow, SentHigh, ref draws) : WeatherRules.Between(PassesLow, PassesHigh, ref draws)));
        }
    }

    /// <summary>A draw that is mostly near a half: the mean of two.</summary>
    static double Bell(ref ulong draws) => (SplitMix64.NextDouble(ref draws) + SplitMix64.NextDouble(ref draws)) / 2;

    /// <summary>How long something lasts for a draw of <see cref="Bell"/>: the usual for a half, and towards the longest ever more seldom, as real weather does.</summary>
    static double Hours(WeatherLasts lasts, double bell)
    {
        var off = 2 * bell - 1;
        return off < 0 ? lasts.Usual + (lasts.Usual - lasts.Least) * off : lasts.Usual + (lasts.Most - lasts.Usual) * off * (0.2 + 0.8 * off);
    }

    /// <summary>
    /// A front for its whole life: where it is born, how it moves, how far it reaches, the snow line of the season it was born in; one from a
    /// source spreads as it gathers.
    /// </summary>
    readonly record struct Front(int Birth, double X, double Y, double VelocityX, double VelocityY, double Radius, double Born, double Life, double SnowLine, bool Spreads)
    {
        public bool At(double minute, out WeatherPoint middle, out double radius, out double strength)
        {
            var age = minute - Born;
            var part = age / Life;
            if (!(part > 0 && part < 1))
            {
                (middle, radius, strength) = (default, 0, 0);
                return false;
            }
            middle = new(X + VelocityX * age, Y + VelocityY * age);
            strength = StrengthAt(part);
            radius = Spreads ? Radius * Smooth(part / Gathered) : Radius;
            return strength > 0 && radius > 0;
        }
    }

    /// <summary>A front with the box it keeps to in one stretch, so that most questions needn't look closer at it.</summary>
    readonly struct Passing(in Front front, double x0, double y0, double x1, double y1)
    {
        /// <summary>Not less than the root of <see cref="Faint"/>.</summary>
        const double FaintReach = 1.0955;

        public readonly Front Front = front;

        public static Passing Between(in Front front, double from, double until)
        {
            double early = Math.Max(from - front.Born, 0), late = Math.Min(until - front.Born, front.Life);
            double xa = front.X + front.VelocityX * early, xb = front.X + front.VelocityX * late, ya = front.Y + front.VelocityY * early, yb = front.Y + front.VelocityY * late;
            var reach = front.Radius * FaintReach;
            return new(front, Math.Min(xa, xb) - reach, Math.Min(ya, yb) - reach, Math.Max(xa, xb) + reach, Math.Max(ya, yb) + reach);
        }

        public bool Near(WeatherPoint place) => place.X >= x0 && place.X <= x1 && place.Y >= y0 && place.Y <= y1;
    }

    sealed record Stretch<T>(ulong Seed, long Number, T[] Fronts);

    /// <summary>A front over the place asked about: its kind, where it was born, its depth on its own chain and the snow line it keeps.</summary>
    readonly record struct Over(int Kind, int Region, double Depth, double SnowLine);

    /// <summary>The fronts over a place, in the caller's room as long as it lasts.</summary>
    ref struct OverPlace(Span<Over> room)
    {
        Span<Over> _room = room;

        public int Count { get; private set; }

        public readonly ReadOnlySpan<Over> Fronts => _room[..Count];

        public void Add(in Over front)
        {
            if (Count == _room.Length)
            {
                var more = new Over[_room.Length * 2];
                _room.CopyTo(more);
                _room = more;
            }
            _room[Count++] = front;
        }
    }
}
