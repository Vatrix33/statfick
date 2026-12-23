using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

/// <summary>What a battle's rules read of the game's data and settings: the items' rules, the races, whether Limitless is on.</summary>
public sealed class BattleRules(ItemRules items, SheetContext sheets)
{
    public ItemRules Items { get; } = items;

    /// <summary>The sheet's context with the gear's part, outside a battle; a fighter's own is <see cref="Battle.ContextOf"/>'s.</summary>
    public SheetContext Sheets { get; } = items.Context(sheets);
}

/// <summary>
/// A battle's state and its rules (GM5 steps A2 and A3; Docs/Game/Combat.md, "How the parts fit together"): who fights and
/// whose turn it is. It has no clock, no screen and no sound (GM5-P1): what is asked of it changes the state at once and
/// gives back what happened, in order (GM5-P2). A fighter's numbers are computed when asked (<see cref="ValuesOf"/> and its
/// kin, in Battle.Values.cs), so none can be out of date.
/// </summary>
public sealed partial class Battle
{
    readonly List<Fighter> _fighters;
    readonly Func<double> _random;
    readonly List<BattleEvent> _events = [];
    readonly Dictionary<BattleSide, DefenseBanner> _banners = [];
    string? _current;

    // Whose turn is just starting: it isn't Current's yet.
    string? _starting;

    // A forecast: no draw is made and no chance comes true.
    bool _foretelling;

    // Banner of Kings' for a side: percent for its damage (step A4's) and its Armor.
    readonly record struct DefenseBanner(double Damage, double Armor);

    /// <summary>
    /// A battle that starts now, everybody standing in the order given (the hero first, companions, enemies). The maxima of
    /// HP and Mana are fixed here for the whole battle, one fighter after another (the old <c>startRoster</c>, combat.js
    /// 6634–6641), and enemies start full; the others keep what they have. Nobody has the turn before <see cref="Start"/>.
    /// </summary>
    /// <param name="random">Every draw of the rules, 0 up to 1 (GM5-P3). Without it, a rule that draws throws.</param>
    public Battle(BattleRules rules, IEnumerable<Fighter> fighters, Func<double>? random = null)
    {
        Rules = rules;
        _random = random ?? NoDraws;
        _fighters = [.. fighters];
        if (_fighters.GroupBy(fighter => fighter.Id, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1) is { } twice)
            throw new ArgumentException($"two fighters have the id \"{twice.Key}\"", nameof(fighters));
        foreach (var enemy in _fighters.Where(fighter => fighter.Side == BattleSide.Enemies))
            enemy.NaturalArmor = rules.Items.WornDefenseItems(enemy.Sheet).Count > 0 ? 0 : CombatRules.NaturalArmor(enemy.Sheet.Level);
        // In turn, each with the ones before it already fixed: a Lamia's envy looks at the others' maximum HP.
        foreach (var fighter in _fighters)
        {
            var values = ValuesOf(fighter);
            (fighter.MaxHp, fighter.MaxMana) = (values.MaxHp, values.MaxMana);
            if (fighter.Side == BattleSide.Enemies)
                fighter.Sheet = fighter.Sheet with { Hp = JsNumbers.ToInt(values.MaxHp), Mana = JsNumbers.ToInt(values.MaxMana) };
        }
    }

    Battle(Battle other)
    {
        Rules = other.Rules;
        _random = NoDraws;
        _fighters = [.. other._fighters.Select(fighter => fighter.Copy())];
        _banners = new(other._banners);
        (_current, ActionPoints) = (other._current, other.ActionPoints);
    }

    static double NoDraws() => throw new InvalidOperationException("this battle has no random numbers: a preview, or a battle made without them, drew one");

    public BattleRules Rules { get; }

    /// <summary>Everybody, the fallen too, in the order they came.</summary>
    public IReadOnlyList<Fighter> Fighters => _fighters;

    /// <summary>Whose turn it is, or nobody's.</summary>
    public Fighter? Current => _current is { } id ? Find(id) : null;

    /// <summary>The Action Points <see cref="Current"/> has left.</summary>
    public double ActionPoints { get; private set; }

    /// <summary>The fighter with the id <paramref name="id"/>, or none.</summary>
    public Fighter? Find(string id) => _fighters.Find(fighter => fighter.Id == id);

    /// <summary>The living of the other side (the old <c>hostiles</c>).</summary>
    public IEnumerable<Fighter> FoesOf(Fighter fighter) => _fighters.Where(other => other.Alive && other.Side != fighter.Side);

    /// <summary>A copy to try something on (GM5-P6): nothing done to it reaches this battle, and it has no random numbers.</summary>
    public Battle Copy() => new(this);

    // Everything an action did, in order.
    IReadOnlyList<BattleEvent> Happened(Action action)
    {
        _events.Clear();
        action();
        return [.. _events];
    }

    void Tell(BattleEvent happened) => _events.Add(happened);

    // A draw against a chance in percent, taken at 0 and 100 too (GM5-P4).
    bool Roll(double percent) => !_foretelling && _random() * 100 < CombatRules.Chance(percent);
}
