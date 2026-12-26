using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Items;

/// <summary>
/// An artifact as the old loader made it from its file entry (<c>parseItemFile</c>, old-game/scripts/app.js 3364–3535), the
/// item the old rules read: the name trimmed with its first letter a capital, the rarity in small letters, a weapon type and an
/// element trimmed and in small letters (the old "meele" read as melee), race ids slugified once each; a masterwork artifact
/// the Level 80 copy (<see cref="MasterworkArtifacts"/>). The values the checks refuse are cleaned as far as the loader would
/// have gone before refusing; the catalogue loads only what passes. A percentage on spells keeps every limit it has (GM7 step A7): the
/// old loader dropped the name's beginning, the lowest tier, "summons only", the categories and the excluded element, which no old
/// artifact has.
/// </summary>
public static class ArtifactLoading
{
    /// <summary>A weapon type as the loader keeps it (trimmed, small letters, "meele" as melee), or null when it isn't one an artifact names.</summary>
    public static string? WeaponType(string weaponType)
    {
        var type = JsValues.ToLowerCase(JsValues.Trim(weaponType));
        return type == "meele" ? "melee" : ItemNames.WeaponTypes.Contains(type, StringComparer.Ordinal) ? type : null;
    }

    /// <summary>An element as the loader keeps it (trimmed, small letters), or null when it isn't a spell element.</summary>
    public static string? Element(string element)
    {
        var name = JsValues.ToLowerCase(JsValues.Trim(element));
        return ItemNames.SpellElements.Contains(name, StringComparer.Ordinal) ? name : null;
    }

    /// <summary>The artifact <paramref name="id"/> as the old loader gave it: cleaned, and a masterwork artifact at Level 80.</summary>
    public static ItemArtifact Load(string id, ItemArtifact artifact)
    {
        var clean = Clean(artifact);
        return clean.Levelled ? MasterworkArtifacts.At(id, clean, ItemNames.MasterworkArtifactBaseLevel).Artifact : clean;
    }

    /// <summary>The artifact cleaned as the loader cleaned it, its ramps kept (the base a masterwork artifact's levels are made from).</summary>
    public static ItemArtifact Clean(ItemArtifact artifact)
    {
        var name = JsValues.Trim(artifact.Name);
        return artifact with
        {
            Name = name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..],
            Rarity = JsValues.ToLowerCase(JsValues.Trim(artifact.Rarity)),
            Effects = [.. artifact.Effects.Select(CleanEffect)],
        };
    }

    /// <summary>One effect as the rules read it.</summary>
    public static Effect CleanEffect(Effect effect) => effect switch
    {
        SpellCostPercent e => e with { Element = CleanElement(e.Element), ExcludeElement = CleanElement(e.ExcludeElement) },
        SpellPowerPercent e => e with { Element = CleanElement(e.Element), ExcludeElement = CleanElement(e.ExcludeElement) },
        SpellCostFlat e => e with { Element = CleanElement(e.Element) },
        SpellPowerFlat e => e with { Element = CleanElement(e.Element) },
        ElementResistancePercent e => e with { Element = CleanElement(e.Element) },
        TurnStartStar e => e with { Element = CleanElement(e.Element) },
        WeaponPowerFlat e => e with { WeaponType = CleanWeaponType(e.WeaponType) },
        WeaponPowerPercent e => e with { WeaponType = CleanWeaponType(e.WeaponType) },
        WeaponHitFlat e => e with { WeaponType = CleanWeaponType(e.WeaponType) },
        WeaponHitPercent e => e with { WeaponType = CleanWeaponType(e.WeaponType) },
        WeaponCritFlat e => e with { WeaponType = CleanWeaponType(e.WeaponType) },
        DamagePercentVsRace e => e with { RaceIds = [.. e.RaceIds.Select(JsValues.Slugify).Distinct(StringComparer.Ordinal)] },
        _ => effect,
    };

    static string CleanElement(string element) => element.Length == 0 ? "" : Element(element) ?? JsValues.ToLowerCase(JsValues.Trim(element));

    static string CleanWeaponType(string weaponType) => weaponType.Length == 0 ? "" : WeaponType(weaponType) ?? JsValues.ToLowerCase(JsValues.Trim(weaponType));
}
