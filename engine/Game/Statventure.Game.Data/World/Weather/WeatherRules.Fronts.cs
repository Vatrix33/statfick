namespace Statventure.Game.Data.World.Weather;

// The fronts (GM4-P10): calculated, never kept in the save.
public sealed partial class WeatherRules
{
    /// <summary>Each region draws each kind of front once in a stretch of the clock.</summary>
    const double StretchMinutes = 360;

    /// <summary>The stretches of thirty days.</summary>
    internal const double StretchesPerThirtyDays = 30 * MinutesPerDay / StretchMinutes;

    /// <summary>The share of a front's strength at its very edge that is too faint to show: there spells and skies give way to it.</summary>
    const double Rim = 0.1;

    /// <summary>A front gathers over this share of its life, and is as strong as it gets until <see cref="Dying"/>.</summary>
    const double Gathering = 0.2;

    /// <summary>From this share of its life on a front dies away.</summary>
    const double Dying = 0.6;

    /// <summary>A spreading front's radius at its birth, as a share of what it grows to by the time it dies away.</summary>
    const double BornSpread = 0.2;

    readonly double _longestLife;

    /// <summary>The fronts that can be alive in a stretch, for the last stretches asked for. Each slot is written whole, so a thread sees an old one or a new one.</summary>
    readonly Sky?[] _skies = new Sky?[16];

    sealed record Sky(ulong Seed, long Stretch, Front[] Fronts);

    /// <summary>A front as it was born: everything after is arithmetic on the clock.</summary>
    sealed record Front(ulong Id, int Region, int Kind, double X, double Y, double VelocityX, double VelocityY, double Radius, bool Spreads, double Born, double Life);

    /// <summary>A front's place, radius and strength at a minute.</summary>
    readonly record struct FrontNow(double X, double Y, double Radius, double Strength);

    /// <summary>Every front alive at a minute, in the order they were born.</summary>
    public IReadOnlyList<WeatherFront> FrontsAt(ulong seed, double minute)
    {
        Known(minute);
        var fronts = new List<WeatherFront>();
        foreach (var front in Skies(seed, minute))
            if (At(front, minute) is { Strength: > 0 } now)
                fronts.Add(new()
                {
                    Id = front.Id, Kind = _kinds[front.Kind], Region = _regions[front.Region].Id, X = now.X, Y = now.Y, Radius = now.Radius,
                    Strength = now.Strength, VelocityX = front.VelocityX, VelocityY = front.VelocityY, Born = front.Born, Life = front.Life,
                    Rings = Rings(front.Kind, now),
                });
        return fronts;
    }

    WeatherRing[] Rings(int kind, FrontNow now)
    {
        var rings = new List<WeatherRing>();
        foreach (var step in _steps.Chain(kind))
        {
            var strength = StrengthAt(kind, _steps.Start(step));
            if (now.Strength > strength)
                rings.Add(new(_kinds[step], now.Radius * Math.Sqrt(1 - strength / now.Strength)));
        }
        return [.. rings];
    }

    Front[] Skies(ulong seed, double minute)
    {
        var stretch = (long)Math.Floor(minute / StretchMinutes);
        ref var slot = ref _skies[stretch & (_skies.Length - 1)];
        if (Volatile.Read(ref slot) is { } kept && kept.Seed == seed && kept.Stretch == stretch)
            return kept.Fronts;
        var begins = stretch * StretchMinutes;
        var fronts = new List<Front>();
        for (var born = (long)Math.Floor((begins - _longestLife) / StretchMinutes); born <= stretch; born++)
            for (var region = 0; region < _regions.Length; region++)
                foreach (var spec in _regions[region].Fronts)
                    if (Form(seed, region, spec, born) is { } front && front.Born + front.Life > begins)
                        fronts.Add(front);
        // By birth, then by a number of its own: never by a region's place in the list.
        fronts.Sort((a, b) => a.Born != b.Born ? a.Born.CompareTo(b.Born) : a.Id.CompareTo(b.Id));
        var sky = new Sky(seed, stretch, [.. fronts]);
        Volatile.Write(ref slot, sky);
        return sky.Fronts;
    }

    /// <summary>The front of one kind a region forms in one stretch, or null. Its draws are taken in this order.</summary>
    Front? Form(ulong seed, int region, FrontSpec spec, long stretch)
    {
        var id = WeatherHash.State(seed, WeatherHash.Fronts, _regions[region].Hash, spec.Hash, stretch);
        var state = id;
        if (SplitMix64.NextDouble(ref state) * StretchesPerThirtyDays >= spec.PerThirtyDays)
            return null;
        var born = (stretch + SplitMix64.NextDouble(ref state)) * StretchMinutes;
        var shape = spec.Shape;
        var units = _world.UnitsPerKilometre;
        var radius = Between(ref state, shape.MinRadius, shape.MaxRadius) * units;
        var speed = Between(ref state, shape.MinSpeed, shape.MaxSpeed) * units / MinutesPerHour;
        var life = Between(ref state, shape.MinHours, shape.MaxHours) * MinutesPerHour;
        var wind = _regions[region].Climate.Wind;
        var side = (SplitMix64.NextDouble(ref state) * 2 - 1) * wind.Sideways;
        var against = SplitMix64.NextDouble(ref state) < spec.Against ? -1 : 1;
        var (alongX, alongY) = (wind.X - wind.Y * side, wind.Y + wind.X * side);
        var length = Math.Sqrt(alongX * alongX + alongY * alongY);
        double x, y;
        if (spec.From is { } from)
        {
            // A point of the circle, evenly: one of the square about it until it lies inside.
            do
                (x, y) = (SplitMix64.NextDouble(ref state) * 2 - 1, SplitMix64.NextDouble(ref state) * 2 - 1);
            while (x * x + y * y > 1);
            (x, y) = (from.X + x * from.Radius * units, from.Y + y * from.Radius * units);
        }
        else
        {
            var home = _regions[region];
            x = Between(ref state, home.Left, home.Right);
            y = Between(ref state, home.Top, home.Bottom);
        }
        return new(id, region, spec.Kind, x, y, alongX / length * speed * against, alongY / length * speed * against, radius, shape.Spreads, born, life);
    }

    static double Between(ref ulong state, double least, double most) => least + SplitMix64.NextDouble(ref state) * (most - least);

    static FrontNow At(Front front, double minute)
    {
        var age = minute - front.Born;
        if (age < 0 || age >= front.Life)
            return default;
        var share = age / front.Life;
        var strength = Clamp01(share < Dying ? share / Gathering : (1 - share) / (1 - Dying));
        var radius = front.Spreads ? front.Radius * (BornSpread + (1 - BornSpread) * Math.Min(1, share / Dying)) : front.Radius;
        return new(front.X + front.VelocityX * age, front.Y + front.VelocityY * age, radius, strength);
    }

    /// <summary>A front's strength at a place: its own, less the square of the distance from its middle.</summary>
    static double Over(FrontNow front, double x, double y)
    {
        var dx = x - front.X;
        var dy = y - front.Y;
        return front.Strength * (1 - (dx * dx + dy * dy) / (front.Radius * front.Radius));
    }

    /// <summary>
    /// How far up its kind's steps a front's strength brings it: the rim is too faint to show, the edge goes through the
    /// lighter steps, and from there on it is the kind itself.
    /// </summary>
    double LevelOf(int kind, double strength)
    {
        if (strength <= 0)
            return 0;
        if (strength < Rim)
            return WeatherSteps.Clear * (strength / Rim);
        var (start, end, middle) = (_steps.Start(kind), _steps.End(kind), Middle(kind));
        return strength < middle
            ? WeatherSteps.Clear + (strength - Rim) / (middle - Rim) * (start - WeatherSteps.Clear)
            : start + (strength - middle) / (1 - middle) * (end - start);
    }

    /// <summary>The strength at which a front of <paramref name="kind"/> reaches the step beginning at <paramref name="level"/> (<see cref="LevelOf"/> the other way).</summary>
    double StrengthAt(int kind, double level)
        => level >= _steps.Start(kind) ? Middle(kind)
            : Rim + (level - WeatherSteps.Clear) / (_steps.Start(kind) - WeatherSteps.Clear) * (Middle(kind) - Rim);

    /// <summary>The strength from which a front is its own kind.</summary>
    double Middle(int kind) => _steps.Chain(kind).Length < 2 ? Rim : Rim + (1 - Rim) * _kinds[kind].Front!.Edge;
}
