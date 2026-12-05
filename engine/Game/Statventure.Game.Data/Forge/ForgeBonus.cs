using Statventure.Records;

namespace Statventure.Game.Data.Forge;

/// <summary>
/// What a material, a maker, a rune or a masterwork adds to a forged item's totals (record <c>forge.bonus</c>; the old
/// tables' <c>effect</c> objects, which FE's <c>totals</c> (491–516) and <c>armorTotals</c> (989–1064) add up; not
/// effects of the <c>effect</c> union). Each field is one of the old keys, null where the old object hasn't it (which the
/// totals count as 0). A weapon reads <c>finalPct</c> to <c>pricePct</c>, <c>element</c> and <c>secondaryStat</c>; armour
/// <c>armorPct</c> to <c>totalArmorPct</c>, <c>resist</c>, <c>resistAll</c>, <c>spellCost</c> and <c>pricePct</c>.
/// </summary>
[Record("forge.bonus", 1)]
[Help("What a material, maker, rune or masterwork adds to a forged item: each value a number added to the item's totals (not set: nothing).")]
public sealed record ForgeBonus
{
    [Field(1)] [Help("finalPct: % added to a weapon's final power.")] [Unit("%")] public double? FinalPct { get; init; }
    [Field(2)] [Help("basePowerPct: % added to a weapon's base power.")] [Unit("%")] public double? BasePowerPct { get; init; }
    [Field(3)] [Help("primaryPct: % added to a weapon's primary scaling.")] [Unit("%")] public double? PrimaryPct { get; init; }
    [Field(4)] [Help("secondaryPct: % added to a weapon's secondary scaling.")] [Unit("%")] public double? SecondaryPct { get; init; }
    [Field(5)] [Help("hit: added to a weapon's Accuracy.")] public double? Hit { get; init; }
    [Field(6)] [Help("crit: added to a weapon's Crit Rating.")] public double? Crit { get; init; }
    [Field(7)] [Help("pierce: % of armour a weapon pierces.")] [Unit("%")] public double? Pierce { get; init; }
    [Field(8)] [Help("spellCost: % taken off the Mana cost of spells.")] [Unit("%")] public double? SpellCost { get; init; }
    [Field(9)] [Help("pricePct: % added to the item's price.")] [Unit("%")] public double? PricePct { get; init; }

    [Field(10)] [Help("element: the element a weapon's attacks deal (a material's; its last part's with one wins).")]
    [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
    public string? Element { get; init; }

    [Field(11)] [Help("secondaryStat: the attribute a weapon's secondary scaling becomes (a scaling rune's; on armour the armour's scaling).")]
    [Choices("strength", "vitality", "mind", "dexterity", "intelligence", "wisdom", "speed", "luck")]
    public string? SecondaryStat { get; init; }

    [Field(12)] [Help("armorPct: % added to a piece's armour.")] [Unit("%")] public double? ArmorPct { get; init; }
    [Field(13)] [Help("evasion: added to the wearer's Evasion.")] public double? Evasion { get; init; }
    [Field(14)] [Help("hpPct: % added to the wearer's maximum HP.")] [Unit("%")] public double? HpPct { get; init; }
    [Field(15)] [Help("thorns: % of their damage melee attackers take back.")] [Unit("%")] public double? Thorns { get; init; }
    [Field(16)] [Help("lifesteal: % of weapon damage dealt the wearer heals.")] [Unit("%")] public double? Lifesteal { get; init; }
    [Field(17)] [Help("critDefense: Crit Rating taken off attacks against the wearer.")] public double? CritDefense { get; init; }
    [Field(18)] [Help("totalArmorPct: % added to the wearer's total armour.")] [Unit("%")] public double? TotalArmorPct { get; init; }

    [Field(19)] [Help("resist: % resistance to each element named, in this order.")] [Unit("%")]
    public IReadOnlyDictionary<string, double>? Resist { get; init; }

    [Field(20)] [Help("resistAll: % resistance to every element.")] [Unit("%")] public double? ResistAll { get; init; }

    /// <summary>Each resistance is to one of the twelve elements (the resistances' keys choose among them as <see cref="Element"/> does).</summary>
    [Check]
    static void ResistsElements(ForgeBonus bonus, CheckContext check)
    {
        foreach (var element in bonus.Resist?.Keys ?? [])
            if (!ForgeNames.Elements.Contains(element, StringComparer.Ordinal))
                check.Report(RecordPath.Root.Field(nameof(Resist)).Key(element), $"\"{element}\" isn't one of the elements: {string.Join(", ", ForgeNames.Elements)}");
    }
}

/// <summary>
/// A staff's or a wand's spell effect (record <c>forge.caster-effect</c>; FE's <c>SE(stat, amount, extra)</c> objects, 43–44):
/// a caster maker's, a handle material's or an ink's. FE's <c>casterEffects</c> turns them into the item's
/// <c>spell-cost-percent</c> and <c>spell-power-percent</c> effects.
/// </summary>
[Record("forge.caster-effect", 1)]
[Help("A spell effect of a staff or wand part: the Mana cost (a positive amount is a discount) or the power of spells, of some categories or one element.")]
public sealed record ForgeCasterEffect
{
    [Field(1)] [Help("stat: the spells' Mana cost or their power.")] [Choices("cost", "power")] public string Stat { get; init; } = "cost";
    [Field(2)] [Help("amount: % off the cost (below 0 adds to it) or % added to the power.")] [Unit("%")] public double Amount { get; init; }
    [Field(3)] [Help("element: only spells of this element (not set: any).")]
    [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
    public string? Element { get; init; }
    [Field(4)] [Help("categories: only spells of these categories: damage (offensive and attack spells), support (but summons), summon (not set: any).")]
    [Choices("damage", "support", "summon")]
    public IReadOnlyList<string>? Categories { get; init; }
    [Field(5)] [Help("excludeElement: not spells of this element.")]
    [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
    public string? ExcludeElement { get; init; }
}

/// <summary>An attribute a weapon or a piece of armour scales with, and its ratio at Levels 1 and 100 (record <c>forge.scaling</c>; the old <c>[stat, ratio1, ratio100]</c>).</summary>
[Record("forge.scaling", 1)]
[Help("An attribute an item scales with, with its ratio at Level 1 and at Level 100 (the levels between follow the forge's level curve).")]
public sealed record ForgeScaling
{
    [Field(1)] [Help("The attribute.")] [Choices("strength", "vitality", "mind", "dexterity", "intelligence", "wisdom", "speed", "luck")]
    public string Stat { get; init; } = "strength";
    [Field(2)] [Help("The ratio at Level 1.")] public double AtLevel1 { get; init; }
    [Field(3)] [Help("The ratio at Level 100.")] public double AtLevel100 { get; init; }
}
