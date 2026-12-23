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
/// A battle's state (GM5 step A2; Docs/Game/Combat.md, "How the parts fit together"): who fights, and from A3 on whose turn
/// it is. It has no clock, no screen and no sound (GM5-P1). A fighter's numbers are computed when asked
/// (<see cref="ValuesOf"/> and its kin, in Battle.Values.cs), so none can be out of date.
/// </summary>
public sealed partial class Battle
{
    readonly List<Fighter> _fighters;

    /// <summary>
    /// A battle that starts now, everybody standing in the order given (the hero first, companions, enemies). The maxima of
    /// HP and Mana are fixed here for the whole battle, one fighter after another (the old <c>startRoster</c>, combat.js
    /// 6634–6641), and enemies start full; the others keep what they have.
    /// </summary>
    public Battle(BattleRules rules, IEnumerable<Fighter> fighters)
    {
        Rules = rules;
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
        _fighters = [.. other._fighters.Select(fighter => fighter.Copy())];
    }

    public BattleRules Rules { get; }

    /// <summary>Everybody, the fallen too, in the order they came.</summary>
    public IReadOnlyList<Fighter> Fighters => _fighters;

    /// <summary>The fighter with the id <paramref name="id"/>, or none.</summary>
    public Fighter? Find(string id) => _fighters.Find(fighter => fighter.Id == id);

    /// <summary>The living of the other side (the old <c>hostiles</c>).</summary>
    public IEnumerable<Fighter> FoesOf(Fighter fighter) => _fighters.Where(other => other.Alive && other.Side != fighter.Side);

    /// <summary>A copy to try something on (GM5-P6): nothing done to it reaches this battle.</summary>
    public Battle Copy() => new(this);
}
