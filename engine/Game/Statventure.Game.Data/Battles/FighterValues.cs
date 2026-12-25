using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

/// <summary>A fighter's numbers at one moment of a battle (the old <c>values(actor)</c>).</summary>
public sealed record FighterValues(AttributeValues Attributes, double Armor, double Evasion, double MaxHp, double MaxMana);

/// <summary>
/// What a weapon does in a fighter's hand (the old <c>weaponAttackValues</c>): its Accuracy, its chance of a critical hit and
/// the Crit Rating behind it, its power; whether it never misses.
/// </summary>
public sealed record WeaponNumbers(double Accuracy, double CritChance, double CritRating, double Power, bool AlwaysHits)
{
    /// <summary>Every hit is critical, and no chance is drawn for it.</summary>
    public bool AlwaysCrits { get; init; }
}

/// <summary>What a fighter strikes with: a held weapon, a natural one, or bare hands (<see cref="Item"/> none).</summary>
public sealed record Weapon(string Name, string Type, int Handed, Items.GameItem? Item)
{
    /// <summary>Bare hands: no item, one Action Point a blow.</summary>
    public bool Unarmed => Item is null;

    /// <summary>What bare hands look and sound like where a race has more than fists (<see cref="UnarmedName.Strikes"/>: a Half-Beast's claws), else null. No rule reads it.</summary>
    public string? Strikes { get; init; }
}

/// <summary>What an attack is made with: the first weapon, the second one of two held in one hand each, and the attack's price in Action Points.</summary>
public sealed record Loadout(Weapon Primary, Weapon? OffHand, int Cost);
