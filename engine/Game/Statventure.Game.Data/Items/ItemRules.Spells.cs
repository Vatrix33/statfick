using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Items;

// What is worn makes of its wearer's spells (GM7 step A7; app.js 1244–1296: equippedArmorSpellCostPercent, equippedWeaponSpellCostPercent,
// equippedWeaponSpellPowerPercent and weaponSpellEffectApplies). The worn armour's come first, then the held weapons'; a two-handed one counts
// once, two alike count twice. Artifacts are ArtifactFold's.
public sealed partial class ItemRules
{
    /// <summary>The percentages worn armour and held weapons add to spells' power (the old game passed over an armour's: none has one).</summary>
    public IReadOnlyList<SpellPercent> SpellPowerPercents(ActorSheet sheet) => [.. SpellGear(sheet).OfType<SpellPowerPercent>().Select(SpellPercent.Of)];

    /// <summary>The percentages worn armour and held weapons take off spells' Mana cost (the old game asked an armour's only for tiers and summons: none has another limit).</summary>
    public IReadOnlyList<SpellPercent> SpellCostPercents(ActorSheet sheet) => [.. SpellGear(sheet).OfType<SpellCostPercent>().Select(SpellPercent.Of)];

    IEnumerable<Effect> SpellGear(ActorSheet sheet) => WornDefenseItems(sheet).Concat(WornWeapons(sheet)).SelectMany(item => item.Effects);
}
