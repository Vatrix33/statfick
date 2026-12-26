using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// Whoever casts, as far as a spell's numbers go by it (GM7 step A7; Docs/Game/Magic.md, "One function for a spell's numbers"): its attributes,
/// what its gear, its race and its artifacts make of spells and, in a battle, what lasts on it. Made from a sheet for the book, the tower and
/// the circle (<see cref="Of"/>), from a fighter for the picker, the cast and the others' choices (<see cref="Battles.Battle.CasterOf"/>, which
/// is this one with what the battle adds). It holds for the moment.
/// </summary>
public sealed record SpellCaster
{
    /// <summary>The attributes its spells grow with.</summary>
    public required AttributeValues Attributes { get; init; }

    /// <summary>What its worn artifacts add up to.</summary>
    public ArtifactSheetTotals Artifacts { get; init; } = ArtifactSheetTotals.None;

    /// <summary>What its race's passive adds up to.</summary>
    public RaceTotals Race { get; init; } = RaceTotals.None;

    /// <summary>What its worn armour and held weapons add to spells' power.</summary>
    public IReadOnlyList<SpellPercent> GearPower { get; init; } = [];

    /// <summary>What they take off spells' Mana cost.</summary>
    public IReadOnlyList<SpellPercent> GearCost { get; init; } = [];

    /// <summary>The factor its classes give every Mana cost (the old <c>spell-cost-multiplier</c>, A20's to give).</summary>
    public double CostFactor { get; init; } = 1;

    /// <summary>What lasts on it in a battle, and the weather there, adds to spells' power.</summary>
    public IReadOnlyList<SpellPercent> BattlePower { get; init; } = [];

    /// <summary>What that takes off spells' Mana cost.</summary>
    public IReadOnlyList<SpellPercent> BattleCost { get; init; } = [];

    /// <summary>The factor a skill that runs gives all it does in a battle, after everything else (Ki Focus).</summary>
    public double BattleFactor { get; init; } = 1;

    /// <summary>
    /// How often in a row it has cast the spell that is asked for, before now (<see cref="FighterTally.CastsInARow"/>): one that gets dearer with each cast
    /// (<see cref="Spell.RepeatManaPercent"/>) does so by them. 0 outside a battle.
    /// </summary>
    public int CastsInARow { get; init; }

    /// <summary>The percentage a second target adds to the Mana cost (Lament); 0: there is none.</summary>
    public double SecondTargetPercent { get; init; }

    /// <summary>
    /// The statuses there are (<see cref="BattleRules.Elements"/>): one that harms isn't raised by ranks where the spell puts it on the caster's own side (GM7-50).
    /// One that isn't among them is.
    /// </summary>
    public IReadOnlyDictionary<string, BattleStatus> Statuses { get; init; } = new Dictionary<string, BattleStatus>();

    /// <summary>
    /// The one whose sheet this is. <paramref name="context"/> reads its gear (<see cref="ItemRules.Context"/>); <paramref name="attributes"/>:
    /// a battle's, its current ones when not given.
    /// </summary>
    public static SpellCaster Of(ActorSheet sheet, SheetContext context, ItemRules items, AttributeValues? attributes = null) => new()
    {
        Attributes = attributes ?? ActorRules.CurrentAttributes(sheet, context),
        Artifacts = context.Artifacts(sheet),
        Race = ActorRules.RaceTotalsOf(sheet, context),
        GearPower = items.SpellPowerPercents(sheet),
        GearCost = items.SpellCostPercents(sheet),
    };

    /// <summary>The power added to a spell before any percentage.</summary>
    internal double PowerFlat(Spell spell) => Artifacts.SpellPowerFlat + FromArtifacts(typeof(SpellPowerFlat), spell);

    /// <summary>The sum of the percentages on its power.</summary>
    internal double PowerPercent(Spell spell) =>
        Artifacts.SpellPowerPercent + FromArtifacts(typeof(SpellPowerPercent), spell) + SpellPercent.Sum(Race.SpellPowerPercents, spell) + SpellPercent.Sum(GearPower, spell);

    /// <summary>The Mana taken off its cost before any percentage.</summary>
    internal double CostFlat(Spell spell) => Artifacts.SpellCostFlat + FromArtifacts(typeof(SpellCostFlat), spell);

    /// <summary>The sum of the percentages taken off its cost.</summary>
    internal double CostPercent(Spell spell) =>
        Artifacts.SpellCostPercent + FromArtifacts(typeof(SpellCostPercent), spell)
        + (Race.SpellCostPercent + SpellPercent.Sum(Race.SpellCostPercentModifiers, spell)) + SpellPercent.Sum(GearCost, spell);

    double FromArtifacts(Type kind, Spell spell) => ArtifactFold.SpellModifier(Artifacts, kind, spell);
}
