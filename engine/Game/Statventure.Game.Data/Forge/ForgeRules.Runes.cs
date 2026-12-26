namespace Statventure.Game.Data.Forge;

// Which rune goes beside which in a piece (FE 752–770 and 933–940).
public sealed partial class ForgeRules
{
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
