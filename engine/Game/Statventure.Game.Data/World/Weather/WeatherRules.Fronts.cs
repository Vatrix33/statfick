namespace Statventure.Game.Data.World.Weather;

// The fronts: worked out from hashes for each six-hour stretch of the clock, then moved by their age alone.
public sealed partial class WeatherRules
{
    /// <summary>
    /// How full a front is: its depth is steps × strength × (1 − (distance ÷ radius)²) × this, held to its steps. With two steps the outer
    /// fifth or so of the radius is the lighter one.
    /// </summary>
    internal const double Fullness = 1.25;

    /// <summary>Fronts and spells without an hour are drawn for each stretch of this many minutes.</summary>
    const double StretchMinutes = 360;

    /// <summary>A front is born so far upwind that it lies where it was drawn, in its region, at this part of its life.</summary>
    const double Lead = 0.35;

    /// <summary>The most fronts of one kind a region can send out in a stretch.</summary>
    const double MostInStretch = 16;

    readonly Birth[] _births;
    readonly double _longestLife;
    readonly Stretch?[] _stretches;

    /// <summary>Every front alive at a minute, for the map. <paramref name="into"/> is emptied first; it makes no garbage once it has the room.</summary>
    /// <remarks>These are the clouds as they drift: what a region's climate, its height or a border makes of them only <see cref="WeatherAt"/> says.</remarks>
    public void FrontsAt(ulong seed, double minute, List<WeatherFront> into)
    {
        CheckMinute(minute);
        into.Clear();
        var last = (long)Math.Floor(minute / StretchMinutes);
        for (var stretch = FirstStretch(minute); stretch <= last; stretch++)
            foreach (ref readonly var front in Fronts(seed, stretch).AsSpan())
                if (front.At(minute, out var middle, out var radius, out var strength))
                {
                    var birth = _births[front.Birth];
                    into.Add(new(_steps[birth.Kind], _regions[birth.Region], middle, radius, strength, _steps.Depth(birth.Kind), front.VelocityX, front.VelocityY, front.Born, front.Life));
                }
    }

    /// <summary>The fronts over a place, each with its depth before the ground changes it.</summary>
    void Collect(ulong seed, WeatherPoint place, double minute, ref OverPlace over)
    {
        var last = (long)Math.Floor(minute / StretchMinutes);
        for (var stretch = FirstStretch(minute); stretch <= last; stretch++)
            foreach (ref readonly var front in Fronts(seed, stretch).AsSpan())
            {
                if (!front.At(minute, out var middle, out var radius, out var strength))
                    continue;
                var out2 = Square(place, middle) / (radius * radius);
                if (!(out2 < 1))
                    continue;
                ref readonly var birth = ref _births[front.Birth];
                over.Add(new(birth.Kind, birth.Region, _steps.Depth(birth.Kind) * strength * (1 - out2) * Fullness));
            }
    }

    /// <summary>The first stretch whose fronts can still be alive.</summary>
    long FirstStretch(double minute) => (long)Math.Floor((minute - _longestLife) / StretchMinutes);

    /// <summary>
    /// The fronts born in a stretch, kept for the next question. Two threads may work the same one out: they get the same, and either may
    /// stay. A place in the table holds one whole stretch or another, never a mixture.
    /// </summary>
    Front[] Fronts(ulong seed, long stretch)
    {
        ref var place = ref _stretches[(int)((ulong)stretch % (ulong)_stretches.Length)];
        if (Volatile.Read(ref place) is { } known && known.Number == stretch && known.Seed == seed)
            return known.Fronts;
        var fronts = new List<Front>();
        for (var i = 0; i < _births.Length; i++)
        {
            ref readonly var birth = ref _births[i];
            var draws = Draws(seed, birth.Key, stretch);
            for (var count = Math.Floor(birth.InStretch + SplitMix64.Unit(ref draws)); count >= 1; count--)
                fronts.Add(Born(birth, i, stretch, ref draws));
        }
        var made = new Stretch(seed, stretch, [.. fronts]);
        Volatile.Write(ref place, made);
        return made.Fronts;
    }

    Front Born(in Birth birth, int index, long stretch, ref ulong draws)
    {
        var form = birth.Form;
        var born = (stretch + SplitMix64.Unit(ref draws)) * StretchMinutes;
        var life = Between(form.LifeLow, form.LifeHigh, ref draws) * 60;
        var radius = Between(form.RadiusLow, form.RadiusHigh, ref draws) * _unitsPerKm;
        var speed = Between(form.SpeedLow, form.SpeedHigh, ref draws) * _unitsPerKm / 60;
        double x = 0, y = 0;
        var turn = 2 * SplitMix64.Unit(ref draws) - 1;
        if (birth.Wind is { } wind)
            (x, y) = Blowing(wind.From + turn * wind.Spread);
        x *= speed;
        y *= speed;
        double acrossX = SplitMix64.Unit(ref draws), acrossY = SplitMix64.Unit(ref draws);
        if (birth.Source is { } source)
            return new(index, source.X, source.Y, x, y, radius, born, life, true);
        var region = _regions[birth.Region];
        return new(index, region.X0 + acrossX * (region.X1 - region.X0) - x * Lead * life, region.Y0 + acrossY * (region.Y1 - region.Y0) - y * Lead * life,
            x, y, radius, born, life, false);
    }

    static double Between(double low, double high, ref ulong draws) => low + (high - low) * SplitMix64.Unit(ref draws);

    /// <summary>The key of what a region has of one sort: from its id, so that a region added later changes no other's weather.</summary>
    static ulong KeyOf(string sort, string region) => SplitMix64.Key(SplitMix64.Key(0, sort), region);

    /// <summary>The draws of one thing in one stretch or on one day.</summary>
    static ulong Draws(ulong seed, ulong key, long number) => SplitMix64.Mix(SplitMix64.Mix(seed ^ key) + (ulong)number * 0xD1342543DE82EF95);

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
        var births = new List<Birth>();
        for (var r = 0; r < _regions.Length; r++)
        {
            if (_regions[r].Climate is not { } climate)
                continue;
            ulong born = KeyOf("front", _regions[r].Id), sent = KeyOf("source", _regions[r].Id);
            foreach (var (id, count) in climate.Fronts.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                var kind = _steps.Find(id, $"the fronts of \"{_regions[r].Id}\"");
                if (count > 0 && _steps[kind].Front is { } form)
                    births.Add(new(SplitMix64.Key(born, id), r, kind, form, InStretch(count), climate.Wind ?? wind, null));
            }
            for (var s = 0; s < climate.Sources.Count; s++)
            {
                var source = climate.Sources[s];
                var kind = _steps.Find(source.Weather, $"a source of \"{_regions[r].Id}\"");
                var before = climate.Sources.Take(s).Count(other => other.Weather == source.Weather);
                if (source.Per30Days > 0 && _steps[kind].Front is { } form)
                    births.Add(new(SplitMix64.Key(sent, source.Weather) + (ulong)before, r, kind, form, InStretch(source.Per30Days), source.Wind ?? climate.Wind ?? wind, source.At));
            }
        }
        return [.. births];
    }

    static double InStretch(double per30Days) => Math.Min(per30Days * StretchMinutes / MinutesPer30Days, MostInStretch);

    /// <summary>What sends out fronts of one kind: how many a stretch on average, and where from.</summary>
    readonly record struct Birth(ulong Key, int Region, int Kind, WeatherFrontForm Form, double InStretch, WeatherWind? Wind, WeatherPoint? Source);

    /// <summary>A front for its whole life: where it is born, how it moves, how far it reaches; one from a source spreads as it gathers.</summary>
    readonly record struct Front(int Birth, double X, double Y, double VelocityX, double VelocityY, double Radius, double Born, double Life, bool Spreads)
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

    sealed record Stretch(ulong Seed, long Number, Front[] Fronts);

    /// <summary>A front over the place asked about: its kind, where it was born and its depth on its own chain.</summary>
    readonly record struct Over(int Kind, int Region, double Depth);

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
