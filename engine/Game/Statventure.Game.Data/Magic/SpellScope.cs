using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// Which spells a percentage on their power or their Mana cost is for (GM7 step A7): every one, or those its limits leave. What isn't set doesn't
/// limit. The one answer for all that gives such a percentage: a race, what is worn, an artifact (its flat amounts too), a potion, a status, the
/// weather. So they all ask the same element, the spell's own (GM7-P7; the old game asked a different one in each place, R 14).
/// </summary>
public sealed record SpellScope
{
    /// <summary>Every spell.</summary>
    public static SpellScope All { get; } = new();

    /// <summary>Only spells of this element, in small letters.</summary>
    public string? Element { get; init; }

    /// <summary>Only spells whose name starts with this, in small letters.</summary>
    public string? NamePrefix { get; init; }

    /// <summary>Only spells of this tier or higher.</summary>
    public double? MinTier { get; init; }

    /// <summary>Only spells of this tier or lower.</summary>
    public double? MaxTier { get; init; }

    /// <summary>Only summoning spells (<see cref="Spell.Kind"/>).</summary>
    public bool SummonOnly { get; init; }

    /// <summary>Only spells of these kinds (<see cref="Spell.Kind"/>); empty: of any.</summary>
    public IReadOnlyList<string> Categories { get; init; } = [];

    /// <summary>Not spells of this element, in small letters.</summary>
    public string? ExcludeElement { get; init; }

    public static SpellScope Of(SpellPowerPercent effect) => new()
    {
        Element = ElementIn(effect.Element), MaxTier = effect.MaxTier, Categories = effect.Categories, ExcludeElement = ElementIn(effect.ExcludeElement),
    };

    public static SpellScope Of(SpellCostPercent effect) => new()
    {
        Element = ElementIn(effect.Element), NamePrefix = effect.NamePrefix.Length == 0 ? null : JsValues.ToLowerCase(effect.NamePrefix),
        MinTier = effect.MinTier, MaxTier = effect.MaxTier, SummonOnly = effect.SummonOnly, Categories = effect.Categories, ExcludeElement = ElementIn(effect.ExcludeElement),
    };

    /// <summary>Those an artifact's effect on spells is for; every spell for any other effect.</summary>
    public static SpellScope Of(Effect effect) => effect switch
    {
        SpellPowerPercent e => Of(e),
        SpellCostPercent e => Of(e),
        SpellPowerFlat e => new() { Element = ElementIn(e.Element), MaxTier = e.MaxTier },
        SpellCostFlat e => new() { Element = ElementIn(e.Element), MaxTier = e.MaxTier },
        _ => All,
    };

    /// <summary>The element a word of the data names, in any case and with spaces around it as an artifact may have it (<see cref="ArtifactLoading"/>); null for none and for "all".</summary>
    internal static string? ElementIn(string word) => JsValues.ToLowerCase(JsValues.Trim(word)) is not ("" or "all") and var element ? element : null;

    /// <summary>Whether it leaves this spell.</summary>
    public bool Has(Spell spell) =>
        (Element is null || Element == spell.Element) && ExcludeElement != spell.Element
        && (NamePrefix is null || JsValues.ToLowerCase(spell.Name).StartsWith(NamePrefix, StringComparison.Ordinal))
        && !(spell.Tier < MinTier) && !(spell.Tier > MaxTier)
        && (!SummonOnly || spell.Kind == Spell.Summon) && (Categories.Count == 0 || Categories.Contains(spell.Kind, StringComparer.Ordinal));

    public bool Equals(SpellScope? other) =>
        other is not null && (Element, NamePrefix, MinTier, MaxTier, SummonOnly, ExcludeElement) == (other.Element, other.NamePrefix, other.MinTier, other.MaxTier, other.SummonOnly, other.ExcludeElement)
            && Categories.SequenceEqual(other.Categories, StringComparer.Ordinal);

    public override int GetHashCode() => HashCode.Combine(Element, NamePrefix, MinTier, MaxTier, SummonOnly, Categories.Count, ExcludeElement);
}

/// <summary>A percentage on the power or on the Mana cost of some spells; on a cost it is taken off (below 0: dearer).</summary>
public sealed record SpellPercent(double Amount, SpellScope Spells)
{
    public static SpellPercent Of(SpellPowerPercent effect) => new(JsValues.ToNumber(effect.Amount), SpellScope.Of(effect));

    public static SpellPercent Of(SpellCostPercent effect) => new(JsValues.ToNumber(effect.Amount), SpellScope.Of(effect));

    /// <summary>What those that are for this spell add up to.</summary>
    internal static double Sum(IEnumerable<SpellPercent> percents, Spell spell) => percents.Where(percent => percent.Spells.Has(spell)).Sum(percent => percent.Amount);
}
