using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

// A spell's numbers one after another, as its text shows them (GM7 step A17): always as many and in the same order whatever ranks it has, so that the circle can lay
// them side by side.
static partial class SpellPlaces
{
    /// <summary>What stands in each place of its text; null for its power, which is worked out.</summary>
    public static IEnumerable<string?> InText(Spell spell) => In(spell.Description).Distinct().Select(place => Shown(Of(spell, place)));

    /// <summary>
    /// Every number of its parts, those inside others too, as a place for it would show it; null where a part doesn't say one. How strong a status is that takes or
    /// heals what the spell says is in those numbers already; of any other, whose numbers are its own, it is the share of them ("110%").
    /// </summary>
    public static IEnumerable<string?> InParts(Spell spell) => spell.PartLists.SelectMany(list => list.Parts).SelectMany(OfPart);

    static IEnumerable<string?> OfPart(SpellPart part)
    {
        object?[] records = [part, (part as SpellPart.Lasting)?.Effect, .. SpellRules.MoreOf(part)];
        return records.OfType<object>().SelectMany(record => RecordShape.Of(record.GetType()).Fields.Select(field => OfField(record, WordOf(field)))).Concat(part.Parts.SelectMany(OfPart));
    }

    static string? OfField(object record, string name) => record is not SpellPart.PutStatus status ? Shown(InFields(record, name))
        : name != "strength" ? Shown(EachTurn(status, name) ?? InFields(status, name))
        : status.HasAnAmount ? null : JsValues.ToJsString(Math.Round((status.Strength ?? 1) * 100, 9)) + "%";

    static string? Shown(Found? found) => found is { } one ? Shown(one.Value, one.Field) : null;
}
