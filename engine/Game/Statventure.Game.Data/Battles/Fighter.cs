using Statventure.Game.Data.Actors;

namespace Statventure.Game.Data.Battles;

/// <summary>The two sides of a battle.</summary>
public enum BattleSide
{
    /// <summary>The hero's.</summary>
    Party,

    /// <summary>The other.</summary>
    Enemies,
}

/// <summary>A fighter's stance (Guard and Evade), until its next turn; none most of the time.</summary>
public enum Stance
{
    None,

    /// <summary>More Armor, half the Evasion.</summary>
    Guard,

    /// <summary>More Evasion, half the Armor.</summary>
    Evade,
}

/// <summary>
/// What a fighter is beside its sheet (an enemy's file, GM9; the old <c>makeActor</c>'s fields): <see cref="None"/> for the
/// hero and companions. Never changed in a battle.
/// </summary>
public sealed record FighterTraits
{
    public static FighterTraits None { get; } = new();

    /// <summary>Its Armor before anything worn (the old <c>baseArmor</c>); not set: everybody's 5.</summary>
    public double? BaseArmor { get; init; }

    /// <summary>The natural weapon it strikes with when it holds none (<c>beast-claws</c> …: <see cref="Forge.ForgeRules.NaturalWeapon"/>), or none.</summary>
    public string? NaturalWeapon { get; init; }

    /// <summary>Its own resistances in percent, by element (below 0: it is hurt more).</summary>
    public IReadOnlyDictionary<string, double> Resistances { get; init; } = new Dictionary<string, double>();

    /// <summary>Its maximum HP raised by a percentage (the old <c>maxHpPercent</c>).</summary>
    public double MaxHpPercent { get; init; }

    /// <summary>Its maximum Mana raised by a percentage (the old <c>maxManaPercent</c>).</summary>
    public double MaxManaPercent { get; init; }

    /// <summary>A Sparkling enemy: twice the maximum HP (its attributes are raised in its sheet).</summary>
    public bool Sparkling { get; init; }
}

/// <summary>
/// One of those who fight (GM5 step A2; Docs/Game/Combat.md): its sheet, its side and what the battle has done to it. The
/// same for the hero, a companion, an enemy and a summon (GM2-P1): no rule asks which it is by anything but its side.
/// Its numbers in the battle are <see cref="Battle.ValuesOf"/>'s, never kept here.
/// </summary>
public sealed class Fighter(string id, string name, BattleSide side, ActorSheet sheet)
{
    /// <summary>Its id in the battle (<c>player</c>, <c>enemy-1</c> …), nobody else's.</summary>
    public string Id { get; } = id;

    public string Name { get; } = name;
    public BattleSide Side { get; } = side;
    public FighterTraits Traits { get; init; } = FighterTraits.None;

    /// <summary>The sheet as it is now, its HP and Mana the battle's too.</summary>
    public ActorSheet Sheet { get; set; } = sheet;

    /// <summary>The battle's fixed maximum of HP, set once everybody stands (<see cref="Battle"/>); until then none.</summary>
    public double? MaxHp { get; internal set; }

    /// <summary>The battle's fixed maximum of Mana, as <see cref="MaxHp"/>.</summary>
    public double? MaxMana { get; internal set; }

    /// <summary>
    /// The Armor of its hide (<see cref="CombatRules.NaturalArmor"/>): an enemy's that came without armour and shield, 0 for
    /// everyone else. Set as the battle starts, so armour lost later grows no hide.
    /// </summary>
    public double NaturalArmor { get; internal set; }

    public Stance Stance { get; set; }

    /// <summary>What the timed effects on it add up to (their durations are step A3's).</summary>
    public TimedTotals Timed { get; set; } = TimedTotals.None;

    /// <summary>Whether it stands: HP above 0.</summary>
    public bool Alive => Sheet.Hp > 0;

    /// <summary>A copy that changes apart from this one (GM5-P6): every part of a fighter is a value, so copying the fields is enough.</summary>
    public Fighter Copy() => (Fighter)MemberwiseClone();
}
