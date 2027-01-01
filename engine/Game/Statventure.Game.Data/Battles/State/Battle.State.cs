using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Classes;

namespace Statventure.Game.Data.Battles;

// A battle as a save holds it, and back (GM5 step A11, GM5-2; BattleState.cs). Whatever a Battle or a Fighter holds from one action to
// the next is written here and put back here: a new field of theirs must be too, or BattleStateTests names it.
public sealed partial class Battle
{
    /// <summary>The battle as it stands now, between two actions.</summary>
    /// <param name="elsewhere">The ids of those whose sheets the save has already (the hero's): theirs aren't written.</param>
    /// <param name="page">What the battle's page shows, for the next time.</param>
    public BattleState ToState(IReadOnlyCollection<string>? elsewhere = null, BattlePage? page = null) => new()
    {
        Fighters = [.. _fighters.Select(fighter => StateOf(fighter) with { Sheet = elsewhere?.Contains(fighter.Id) == true ? null : fighter.Sheet })],
        Current = _current,
        ActionPoints = ActionPoints,
        Banners = new Dictionary<BattleSide, DefenseBanner>(_banners),
        Plumes = new Dictionary<string, Plume>(_plumes),
        Answers = [.. _reactions],
        Summoned = _summoned,
        ArmorBreaks = _armorBreaks,
        Outcome = Outcome,
        Spoils = Spoils,
        Weather = _sky is null && _set is null ? null : new() { Place = _sky?.Id, Set = _set is { } set ? new(set.Id, set.By!, set.Ends!.Value) : null },
        Fields = _fields,
        Page = page ?? BattlePage.Empty,
    };

    /// <summary>
    /// The battle of a save again, whatever is broken or no longer known in it put right (<see cref="BattleState.Corrected"/>); none
    /// if there is no going on with it. It goes on where it was: nothing starts anew, and nobody is filled up.
    /// </summary>
    /// <param name="sheets">The sheets the state doesn't have itself, by the fighters' ids.</param>
    /// <param name="random">Every draw from now on: the state holds none (GM1-5).</param>
    public static Battle? Open(BattleRules rules, BattleState state, IReadOnlyDictionary<string, ActorSheet>? sheets = null, Func<double>? random = null)
    {
        if (state.Corrected(rules, sheets) is not { } good)
            return null;
        var battle = new Battle(rules, good, random);
        // Known only now where the state had no maximum; a sheet handed in stays as it is.
        foreach (var fighter in battle._fighters.Where(fighter => sheets?.ContainsKey(fighter.Id) != true))
            HoldToMaxima(fighter);
        return battle;
    }

    // Who stands goes on standing: a sheet without attributes has a maximum of 0.
    static void HoldToMaxima(Fighter fighter)
    {
        var (hp, mana) = MaximaOf(fighter);
        if (fighter.Sheet.Hp > hp || fighter.Sheet.Mana > mana)
            fighter.Sheet = fighter.Sheet with { Hp = JsNumbers.ToInt(Math.Min(fighter.Sheet.Hp, Math.Max(1, hp))), Mana = JsNumbers.ToInt(Math.Min(fighter.Sheet.Mana, mana)) };
    }

    // Of a state with nothing wrong in it and a sheet for everybody.
    internal Battle(BattleRules rules, BattleState state, Func<double>? random)
    {
        Rules = rules;
        _random = random ?? NoDraws;
        _fighters = [.. state.Fighters.Select(fighter => FighterOf(fighter, rules))];
        _banners = new(state.Banners);
        _plumes = new(state.Plumes, StringComparer.Ordinal);
        _reactions = [.. state.Answers];
        (_current, ActionPoints) = (state.Current, state.ActionPoints);
        (_summoned, _armorBreaks) = (state.Summoned, state.ArmorBreaks);
        (Outcome, Spoils) = (state.Outcome, state.Spoils);
        if (state.Weather is { } weather)
            TakeWeather(weather.Place is { } place ? rules.Weather(place) : null, weather.Set is { } set ? rules.Weather(set.Kind)! with { By = set.By, Ends = set.Ends } : null);
        _fields = state.Fields;
        // Statuses last: each is made anew for its bearer.
        foreach (var (fighter, kept) in _fighters.Zip(state.Fighters))
            fighter.Effects = [.. kept.Effects.Select(timed => timed.Effect is BattleEffect.SavedStatus saved ? timed with { Effect = StatusOf(saved, fighter) } : timed)];
        // Those that are fixed stay.
        _fighters.ForEach(FixMaxima);
    }

    static FighterState StateOf(Fighter fighter) => new()
    {
        Id = fighter.Id,
        Name = fighter.PlainName,
        Number = fighter.Number,
        Side = fighter.Side,
        Traits = fighter.Traits,
        SummonedBy = fighter.SummonedBy,
        CalledAs = fighter.CalledAs,
        CalledWith = fighter.CalledWith,
        MaxHp = fighter.FixedMaxHp,
        MaxMana = fighter.MaxMana,
        NaturalArmor = fighter.NaturalArmor,
        Meter = fighter.Meter,
        Turns = fighter.Turns,
        LastLostTurn = fighter.LastLostTurn,
        Effects = [.. fighter.Effects.Select(timed => timed.Effect is BattleEffect.Status status ? timed with { Effect = new BattleEffect.SavedStatus(status.Id, status.Stacks, status.Strength, status.Amount) { Turns = status.Turns, Strengthened = status.Strengthened } } : timed)],
        Barrier = fighter.Barrier,
        Waiting = fighter.Waiting,
        Classes = fighter.Classes,
        Passives = fighter.CalledAs == StandardId ? fighter.Classes.Kit.Passives : [],
        Tally = fighter.Tally,
        Memory = fighter.Memory,
        DamageSum = fighter.DamageSum,
        DamageHistory = fighter.DamageHistory,
    };

    static Fighter FighterOf(FighterState state, BattleRules rules) => new(state.Id, state.Name, state.Side, state.Sheet!)
    {
        Number = state.Number,
        Traits = state.Traits,
        SummonedBy = state.SummonedBy,
        CalledAs = state.CalledAs,
        CalledWith = state.CalledWith,
        MaxHp = state.MaxHp,
        MaxMana = state.MaxMana,
        NaturalArmor = state.NaturalArmor,
        Meter = state.Meter,
        Turns = state.Turns,
        LastLostTurn = state.LastLostTurn,
        Barrier = state.Barrier,
        Waiting = state.Waiting,
        Classes = state.Classes with { Kit = state.Passives.Count > 0 ? new ClassKit { Passives = state.Passives } : rules.Classes(state.Sheet!) },
        Tally = state.Tally,
        Memory = state.Memory,
        DamageSum = state.DamageSum,
        DamageHistory = state.DamageHistory,
    };

    BattleEffect.Status StatusOf(BattleEffect.SavedStatus saved, Fighter bearer) => StatusOf(saved.Id, Rules.Elements.Statuses[saved.Id], saved.Stacks, saved.Strength, saved.Amount, bearer) with { Turns = saved.Turns, Strengthened = saved.Strengthened };
}
