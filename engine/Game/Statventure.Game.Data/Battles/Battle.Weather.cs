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
    /// <summary>What a sentence calls it, with its article; none: "the" and its name. Only for a name that isn't a thing ("Clear": "the Clear Weather").</summary>
    public string? Called { get; init; }

    /// <summary>
    /// Whose own turns count it down: who set it, and once that one has fallen or gone another of its side (GM5-153); none: it is the
    /// place's own.
    /// </summary>
    public string? By { get; init; }

    /// <summary>The number of that one's turn at whose start it is over; none: it lasts as long as the battle.</summary>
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
        TakeWeather(_sky, weather with { By = by.Id, Ends = TurnIn(by, Math.Max(1L, JsNumbers.ToInt(JsValues.ToInteger(turns))) + WholeTurns(by)) });
        Tell(new WeatherSet(by.Id, Weather!, cause));
    }

    // The weather whose turns a fighter counts is over as the one after the last of them begins: the place's own is back.
    void EndWeatherOf(Fighter fighter)
    {
        if (_set is not { } over || over.By != fighter.Id || !(over.Ends <= fighter.Turns))
            return;
        TakeWeather(_sky, null);
        Tell(new WeatherOver(over, Weather));
    }

    // Who fell or went home no longer counts the turns of the weather they set: it lasts for those it has left (GM5-153), as many whole turns
    // of the first of their side who stands, of one who can act before a thing that can't. With nobody left there the battle is over. One
    // that this very turn's start would have ended has none left.
    void HandOnWeather(Fighter gone)
    {
        EndWeatherOf(gone);
        if (_set is { } weather && weather.By == gone.Id && WeatherTurnsLeft is { } left
            && _fighters.Where(other => other.Alive && other.Side == gone.Side).MinBy(other => other.Traits.Inert) is { } next)
            _set = weather with { By = next.Id, Ends = TurnIn(next, (long)left + WholeTurns(next)) };
    }

    /// <summary>
    /// How many whole turns a weather somebody set still lasts, the one that is now counted, as an effect's are (GM5-16); 0: it is over
    /// as the next one begins; none: it is the place's own.
    /// </summary>
    public int? WeatherTurnsLeft => _set is { By: { } by, Ends: { } ends } && Find(by) is { } counts ? Math.Max(0, ends - counts.Turns - WholeTurns(counts)) : null;

    /// <summary>What lasts on a fighter adds up to, with what the weather changes for everybody and what those who were called hold for it (no points of Accuracy nor Action Points: <see cref="BattleStatus.Kinds"/>).</summary>
    TimedTotals TimedOf(Fighter fighter)
    {
        var totals = ReferenceEquals(_air.Totals, TimedTotals.None) ? fighter.Timed : fighter.Timed.And(_air.Totals);
        return HeldFor(fighter).Select(held => held.Timed).ToList() is { Count: > 0 } held ? totals.And(TimedTotals.Of(held)) : totals;
    }

    // The factor the weather gives a spell, after everything else (GM5-P10). A share of one that has landed, and one a coat sends
    // back, have it in them.
    double WeatherFactor(Hit hit, IReadOnlyList<string> elements) =>
        hit.Kind == HitKind.Spell && !hit.Settled && !hit.Weathered && Weather is { } weather ? 1 + weather.Does.SpellDamageOf(elements) / 100 : 1;
}
