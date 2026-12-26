namespace Statventure.Game.Data.Forge;

// The runes in a piece (GM7 step A18; FE 752–770 and 933–940): what goes beside what, and the piece with one more or one fewer.
public sealed partial class ForgeRules
{
    /// <summary>
    /// Whether a piece can keep the rune, which its id names by the code: three small letters that mean this rune, not another. The checks
    /// ask it of every mod by itself, but two that hold can bring one code twice, and data mounted unchecked can have any code.
    /// </summary>
    public bool CanBeInAnId(string runeId) => Runes.TryGetValue(runeId, out var rune) && ForgeNames.IsCode(rune.Code, 3) && _runeByCode[rune.Code] == runeId;

    /// <summary>
    /// FE's <c>runeConflict</c> (753–760): why a rune can't go into the piece as it is, or "" when it can. A weapon takes one rune of
    /// each group; armour one of each too, but as many element runes as it has slots, all different. A masterwork's fixed runes count and
    /// take no slot; a staff or wand has none. A rune no id can hold (<see cref="CanBeInAnId"/>) is unknown, like one that doesn't exist.
    /// </summary>
    public string RuneConflict(ForgeSpec spec, string runeId)
    {
        if (!CanBeInAnId(runeId))
            return "Unknown rune";
        if (IsArmorSpec(spec))
            return ArmorRuneConflict(spec.Slots, spec.Runes, FixedRunes(spec), runeId);
        if (spec.Runes.Count >= spec.Slots)
            return "No empty rune slot";
        return AllRunes(spec).Any(owned => Runes[owned].Group == Runes[runeId].Group) ? "A rune of this kind is already slotted" : "";
    }

    /// <summary>
    /// FE's <c>withRune</c> (761–765): the id of the piece with the rune in its next slot, or none where it can't go in or the id is no
    /// piece's. What <see cref="RuneConflict"/> lets in, the new id gives back. An id lists its runes in the runes' order, so the order they
    /// are fitted in doesn't show (W 14).
    /// </summary>
    public string? WithRune(string? id, string runeId) =>
        Decode(id) is { } spec && RuneConflict(spec, runeId).Length == 0 ? Encode(spec with { Runes = [.. spec.Runes, runeId] }) : null;

    /// <summary>FE's <c>withoutRune</c> (766–770): the id of the piece without the rune, or none when it isn't in a slot of it (a fixed one never is).</summary>
    public string? WithoutRune(string? id, string runeId) =>
        Decode(id) is { } spec && spec.Runes.Contains(runeId) ? Encode(spec with { Runes = [.. spec.Runes.Where(owned => owned != runeId)] }) : null;

    /// <summary>
    /// FE's <c>armorRuneConflict</c> (933–940): why a rune can't go into armour with these slots, runes and fixed runes
    /// ("" when it can): an unknown rune, no empty slot, the same rune there, another of its group there (but element runes).
    /// </summary>
    string ArmorRuneConflict(int slots, IReadOnlyList<string> runes, IReadOnlyList<string> fixedRunes, string runeId)
    {
        if (!Runes.TryGetValue(runeId, out var rune))
            return "Unknown rune";
        if (runes.Count >= slots)
            return "No empty rune slot";
        var all = fixedRunes.Concat(runes).ToList();
        if (all.Contains(runeId))
            return "This rune is already slotted";
        if (rune.Group != "element" && all.Any(owned => Runes[owned].Group == rune.Group))
            return "A rune of this kind is already slotted";
        return "";
    }
}
