namespace Statventure.Game.Data.Magic;

/// <summary>
/// A spell's text as its caster reads it (GM7 step A7): each place of its description (<see cref="SpellPlaces"/>) filled from the caster's own
/// numbers, so that book, tower, circle and picker say the same, and what a cast does.
/// </summary>
public static class SpellText
{
    public static string Of(SpellNumbers numbers) =>
        SpellPlaces.Fill(numbers.Spell.Description, place => place == SpellPlaces.Power ? Effects.JsValues.ToJsString(numbers.Power)
            : SpellPlaces.Of(numbers.Spell, place) is { } found ? SpellPlaces.Shown(found.Value, found.Field) : $"{{{place}}}");
}
