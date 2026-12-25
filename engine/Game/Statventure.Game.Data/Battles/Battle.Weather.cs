using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// The weather a battle is fought in (GM5-P9): which kind, and who set it until when, if somebody did (Control Weather, GM7).
/// </summary>
/// <param name="Id">The kind's id (<c>light-rain</c>).</param>
/// <param name="Name">What a player calls it.</param>
/// <param name="Does">What the kind does in a battle.</param>
public sealed record BattleWeather(string Id, string Name, WeatherInBattle Does)
{
    /// <summary>Who set it; none: it is the place's own.</summary>
    public string? By { get; init; }

    /// <summary>The number of that one's own turn at whose start it is over; none: it lasts as long as the battle.</summary>
    public int? Ends { get; init; }
}

// The weather (GM5 step A7; WX4, WX17; the old game put its numbers on each fighter as effects, combat.js 4058–4068, which one
// who came later didn't have and which nothing took away again, fault 14). It belongs to the battle: whoever's numbers are asked
// for gets the weather's part with them, so everybody in it has it, a summon that comes later too, and nothing is left behind when
// it ends. As nobody bears it nothing keeps it off and no cure takes it away.
public sealed partial class Battle
{
    /// <summary>What a weather changes for everybody, in the battle's own terms, worked out once as it comes.</summary>
    sealed record Air(IReadOnlyList<BattleEffect> Parts, TimedTotals Totals)
    {
        public static Air Still { get; } = new([], TimedTotals.None);
    }

    // The place's own, and one somebody set over it.
    BattleWeather? _sky, _set;
    Air _air = Air.Still;

    /// <summary>The weather there is now: what somebody set, else the place's own; none: there is none here (a cave, a house; WX17).</summary>
    public BattleWeather? Weather => _set ?? _sky;

    internal void TakeWeather(BattleWeather? sky, BattleWeather? set)
    {
        (_sky, _set) = (sky, set);
        BattleEffect[] parts = [.. ChangesIn(Weather?.Does.Effects ?? [], null, new("weather", new(CauseKind.Nature, "weather", "")))];
        _air = parts.Length == 0 ? Air.Still : new(parts, TimedTotals.Of(parts.Select(part => new TimedEffect("weather", "", part))));
    }

    /// <summary>
    /// Somebody changes the weather, for so many of their own turns (GM5-16), over the place's own and over any that was set
    /// before.
    /// </summary>
    internal void SetWeather(Fighter by, BattleWeather weather, double turns, Cause cause)
    {
        TakeWeather(_sky, weather with { By = by.Id, Ends = by.Turns + Math.Max(1, JsNumbers.ToInt(JsValues.ToInteger(turns))) + WholeTurns(by) });
        Tell(new WeatherSet(by.Id, Weather!, cause));
    }

    // The weather a fighter set is over, at the start of one of its turns, or since it has fallen or gone (nobody would count its
    // turns): the place's own is back.
    void EndWeatherOf(Fighter fighter, bool gone = false)
    {
        if (_set is not { } over || over.By != fighter.Id || !gone && !(over.Ends <= fighter.Turns))
            return;
        TakeWeather(_sky, null);
        Tell(new WeatherOver(over, Weather));
    }

    /// <summary>What lasts on a fighter adds up to, with what the weather changes for everybody (no points of Accuracy nor Action Points: <see cref="BattleStatus.Kinds"/>).</summary>
    TimedTotals TimedOf(Fighter fighter) => ReferenceEquals(_air.Totals, TimedTotals.None) ? fighter.Timed : fighter.Timed.And(_air.Totals);

    // The factor the weather gives a spell, after everything else (GM5-P10). A share of one that has landed, and one a coat sends
    // back, have it in them.
    double WeatherFactor(Hit hit, IReadOnlyList<string> elements) =>
        hit.Kind == HitKind.Spell && !hit.Settled && !hit.Weathered && Weather is { } weather ? 1 + weather.Does.SpellDamageOf(elements) / 100 : 1;
}
