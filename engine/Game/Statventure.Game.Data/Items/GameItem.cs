using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;

namespace Statventure.Game.Data.Items;

/// <summary>An item's shop offer: the settlement whose shop trades it and the item and count it costs (the old <c>shopOffer</c>).</summary>
public sealed record ItemOffer(string RegionId, string SettlementId, string CostItemId, double CostQuantity);

/// <summary>
/// An item as the old <c>getItem</c> gave it (GM3 step 12; old-game/scripts/app.js 3712–3733): the fields every item has,
/// its <c>effect</c> list (GM3-P54: a forged piece's masterwork's effects, then its own forge effects as v2 subtypes), and
/// what it was made from: a forged piece, rune, template or placeholder (<see cref="Forge"/>, built by <see cref="ForgeRules"/>),
/// a catalogue artifact (<see cref="Artifact"/>, a masterwork one at its level), a key item (<see cref="KeyItem"/>), a
/// consumable (<see cref="Consumable"/>), an ingredient (<see cref="Ingredient"/>), or none: the old <c>unavailableItem</c>
/// for an id that resolves to nothing (Q11), which shows and stays in the pack but is never worn. Made by
/// <see cref="ItemRules.Get"/>; a runtime value, never saved (the gear holds ids, GM3-P27).
/// </summary>
public sealed record GameItem
{
    public string Id { get; init; } = "";

    /// <summary><c>weapon</c>, <c>armor</c>, <c>artifact</c>, <c>key-item</c>, <c>consumable</c>, <c>ingredient</c>, <c>rune</c>, or an unavailable item's from its id's prefix.</summary>
    public string Category { get; init; } = "";

    public string Name { get; init; } = "";

    /// <summary>The old <c>type</c>: a weapon's (<c>meele</c>, <c>ranged</c>, a caster's), armour's category, <c>artifact</c>, <c>key-item</c>, <c>consumable</c>, <c>ingredient</c>, <c>rune</c>, "Unavailable".</summary>
    public string Type { get; init; } = "";

    public string Rarity { get; init; } = "common";
    public string Description { get; init; } = "";
    public double PriceSilver { get; init; }

    /// <summary>What it does while it is worn (a consumable's effects are <see cref="ItemConsumable.Effects"/>).</summary>
    public IReadOnlyList<Effect> Effects { get; init; } = [];

    /// <summary>The old <c>unavailable</c>: an id nothing resolves (Q11).</summary>
    public bool Unavailable { get; init; }

    public bool CatalogueAvailable { get; init; }
    public bool ShopAvailable { get; init; }
    public bool PlayerSellable { get; init; }
    public bool Droppable { get; init; }
    public bool AutomaticDrop { get; init; }
    public ItemOffer? ShopOffer { get; init; }

    /// <summary>Where a masterwork is sold (the old <c>soldAt</c>, armour masterworks'), or none.</summary>
    public string? SoldAt { get; init; }

    /// <summary>A masterwork artifact's level (the old <c>level</c>: 80 for the catalogue's plain id), else none.</summary>
    public int? ArtifactLevel { get; init; }

    /// <summary>A masterwork artifact's base id (the old <c>masterworkArtifactBaseId</c>), else none.</summary>
    public string? ArtifactBaseId { get; init; }

    /// <summary>What the forge built, or none.</summary>
    public ForgeItem? Forge { get; init; }

    /// <summary>The artifact (as loaded, a masterwork one at <see cref="ArtifactLevel"/>), or none.</summary>
    public ItemArtifact? Artifact { get; init; }

    /// <summary>The key item (as loaded), or none.</summary>
    public ItemKeyItem? KeyItem { get; init; }

    /// <summary>The consumable, or none.</summary>
    public ItemConsumable? Consumable { get; init; }

    /// <summary>The ingredient, or none.</summary>
    public ItemIngredient? Ingredient { get; init; }

    /// <summary>A forged piece's spec (the old <c>forged</c>'s; none on a template, a placeholder or a rune).</summary>
    public ForgeSpec? ForgedSpec => Forge switch
    {
        ForgeWeaponItem { Forged: { } forged } => forged.Spec,
        ForgeArmorItem { Forged: { } forged } => forged.Spec,
        _ => null,
    };

    /// <summary>Whether it has the old <c>forged</c> details (a forged piece, not a template).</summary>
    public bool IsForged => ForgedSpec is not null;

    /// <summary>The old <c>handed</c>: 1 or 2 for a weapon, none for anything else (a placeholder's as its id gives it).</summary>
    public int? Handed => Forge switch
    {
        ForgeWeaponItem w => w.Handed,
        ForgeNaturalWeaponItem n => n.Handed,
        ForgePlaceholderItem p => p.Handed,
        _ => null,
    };

    /// <summary>Whether it is a two-handed weapon (<c>category === "weapon" &amp;&amp; handed === 2</c>).</summary>
    public bool TwoHanded => Category == "weapon" && Handed == 2;

    /// <summary>The old <c>minimumStrength</c> (0 when none: every forged weapon's is 0).</summary>
    public double MinimumStrength => Forge switch
    {
        ForgeWeaponItem w => w.MinimumStrength,
        ForgeNaturalWeaponItem n => n.MinimumStrength,
        _ => 0,
    };

    /// <summary>The old <c>basePower</c> (0 when none).</summary>
    public double BasePower => Forge switch
    {
        ForgeWeaponItem w => w.BasePower,
        ForgeNaturalWeaponItem n => n.BasePower,
        ForgePlaceholderItem p => p.BasePower ?? 0,
        _ => 0,
    };

    /// <summary>The old <c>primary</c> scaling, or none.</summary>
    public ForgeComponent? Primary => Forge switch
    {
        ForgeWeaponItem w => w.Primary,
        ForgeNaturalWeaponItem n => n.Primary,
        ForgePlaceholderItem p => p.Primary,
        _ => null,
    };

    /// <summary>The old <c>secondary</c> scaling (a weapon's), or none.</summary>
    public ForgeComponent? Secondary => Forge switch
    {
        ForgeWeaponItem w => w.Secondary,
        ForgeNaturalWeaponItem n => n.Secondary,
        ForgePlaceholderItem p => p.Secondary,
        _ => null,
    };

    /// <summary>The old <c>scaling</c> (armour's), or none.</summary>
    public ForgeComponent? Scaling => Forge switch
    {
        ForgeArmorItem a => a.Scaling,
        ForgePlaceholderItem p => p.Scaling,
        _ => null,
    };

    /// <summary>The old <c>armorValue</c> (NaN when none, as <c>undefined</c> adds up).</summary>
    public double ArmorValue => Forge switch
    {
        ForgeArmorItem a => a.ArmorValue,
        ForgePlaceholderItem { ArmorValue: { } value } => value,
        _ => double.NaN,
    };

    /// <summary>The old <c>evasionDebuff</c> (NaN when none).</summary>
    public double EvasionDebuff => Forge switch
    {
        ForgeArmorItem a => a.EvasionDebuff,
        ForgePlaceholderItem { EvasionDebuff: { } value } => value,
        _ => double.NaN,
    };

    ForgeArmorItem? Armour => Forge as ForgeArmorItem;
    ForgeWeaponItem? Weapon => Forge as ForgeWeaponItem;

    public double ArmorPercent => Armour?.ArmorPercent ?? 0;
    public double ArmorTotalPercent => Armour?.ArmorTotalPercent ?? 0;
    public double EvasionPercent => Armour?.EvasionPercent ?? 0;
    public double EvasionFlat => Armour?.EvasionFlat ?? 0;
    public double HpPercent => Armour?.HpPercent ?? 0;

    /// <summary>The resistances in percent armour gives, by element (its materials', makers' and runes'); none on anything else.</summary>
    public IReadOnlyDictionary<string, double> Resistances => Armour?.Resistances ?? NoResistances;
    static readonly IReadOnlyDictionary<string, double> NoResistances = new Dictionary<string, double>();

    /// <summary>The old <c>hitBonus</c> (0 when none).</summary>
    public double HitBonus => Forge switch { ForgeWeaponItem w => w.HitBonus, ForgeNaturalWeaponItem n => n.HitBonus, _ => 0 };

    /// <summary>The old <c>critBonus</c> (0 when none).</summary>
    public double CritBonus => Forge switch { ForgeWeaponItem w => w.CritBonus, ForgeNaturalWeaponItem n => n.CritBonus, _ => 0 };

    /// <summary>The old <c>critBase</c>, or none (<c>weaponCritRating</c> then takes 5).</summary>
    public double? CritBase => Forge switch { ForgeWeaponItem w => w.CritBase, ForgeNaturalWeaponItem n => n.CritBase, _ => null };

    /// <summary>The old <c>critDamage</c> (0 when none).</summary>
    public double CritDamage => Forge switch { ForgeWeaponItem w => w.CritDamage, ForgeNaturalWeaponItem n => n.CritDamage, _ => 0 };

    public double FinalPowerPercent => Forge switch { ForgeWeaponItem w => w.FinalPowerPercent, ForgeNaturalWeaponItem n => n.FinalPowerPercent, _ => 0 };
    public double ArmorPierce => Forge switch { ForgeWeaponItem w => w.ArmorPierce, ForgeNaturalWeaponItem n => n.ArmorPierce, _ => 0 };
    public double TwoHandedPrimaryBonus => Weapon?.TwoHandedPrimaryBonus ?? 0;
    public bool UnarmedBonuses => Weapon?.UnarmedBonuses ?? false;

    /// <summary>A weapon's own element (none: physical).</summary>
    public string? Element => Weapon?.Element;

    /// <summary>The second element an elemental rune gives a weapon, with its share of the damage.</summary>
    public ForgeElementShare? ElementShare => Weapon?.ElementShare;

    /// <summary>Armour's: the percentage of a melee blow's damage that goes back to whoever struck.</summary>
    public double Thorns => Armour?.Thorns ?? 0;

    /// <summary>Armour's: the percentage of a weapon's damage that heals its wearer.</summary>
    public double Lifesteal => Armour?.Lifesteal ?? 0;

    /// <summary>Armour's: what it takes off an attacker's Crit Rating.</summary>
    public double CritDefense => Armour?.CritDefense ?? 0;
}
