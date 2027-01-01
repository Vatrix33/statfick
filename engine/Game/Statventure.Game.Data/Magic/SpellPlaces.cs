using System.Globalization;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// The places for numbers in a spell's text (GM7 step A3): <c>{power}</c>, and any number of its parts by the name of its field, a
/// <c>…Percent</c> without that word (<c>{share}</c> is <c>sharePercent</c>; <c>{percent}</c> alone stays). A place names the first part that
/// has such a number, those inside a part after the part itself; numbers before it lead to one part: <c>{2.turns}</c> the second part's,
/// <c>{2.1.turns}</c> that of the first part inside the second; a season's name before all leads to that season's parts. A lasting effect's own
/// numbers count as its part's; what a part's first "more" adds is <c>{more}</c>, at most <c>{most}</c>, and what the part's condition asks of the
/// HP, or else that "more"'s, <c>{hpBelow}</c>; of a second "more" it is <c>{more2}</c> and so on. What no part has may be the spell's own: <c>{hp}</c>, <c>{mana}</c>, <c>{actionPoints}</c>, <c>{repeatMana}</c>.
/// <c>{power}</c> alone never names a part's number: what is added to the next spell's power is <c>{1.power}</c>. What a status takes or heals each
/// turn is shown times its strength, as the battle takes it.
/// </summary>
static partial class SpellPlaces
{
    /// <summary>The spell's power.</summary>
    public const string Power = "power";

    /// <summary>A number a place stands for: the field that holds it, with its unit, and what stands there.</summary>
    internal readonly record struct Found(FieldShape Field, double Value);

    [GeneratedRegex(@"(?:\b(?<article>[Aa])n? )?\{([^{}]*)\}(?<turns> turns?\b)?", RegexOptions.CultureInvariant)]
    private static partial Regex Places();

    /// <summary>The places of a text, as written between the braces.</summary>
    public static IEnumerable<string> In(string text) => Places().Matches(text).Select(match => match.Groups[1].Value);

    /// <summary>
    /// The text with each place filled; "turn" or "turns" right after one, and "a" or "an" right before it, go by the number that stands there.
    /// </summary>
    public static string Fill(string text, Func<string, string> with) => Places().Replace(text, match =>
    {
        var number = with(match.Groups[1].Value);
        var article = match.Groups["article"] is { Success: true } a ? a.Value + (BeginsWithAVowel(number) ? "n " : " ") : "";
        return article + number + (!match.Groups["turns"].Success ? "" : number == "1" ? " turn" : " turns");
    });

    // Whether a number read aloud begins with a vowel: eight, eighty, eight hundred, eleven, eighteen, eleven thousand. With no comma for the thousands, as Shown writes it.
    static bool BeginsWithAVowel(string number)
    {
        var whole = number.TakeWhile(char.IsAsciiDigit).Count();
        return number.StartsWith('8') || whole % 3 == 2 && (number.StartsWith("11", StringComparison.Ordinal) || number.StartsWith("18", StringComparison.Ordinal));
    }

    /// <summary>A number as a text shows it: without its sign, which the words say (<c>loses 10%</c>), and with "%" where the field is a percentage.</summary>
    public static string Shown(double value, FieldShape field) => JsValues.ToJsString(Math.Abs(value)) + (field.Unit == "%" ? "%" : "");

    /// <summary>What is wrong with a place, or null.</summary>
    public static string? Problem(Spell spell, string place) =>
        place == Power ? spell.Power is null ? "the text names the spell's power {power}, but it has none" + AnotherPower(spell) : null
        : Of(spell, place) is null ? $"nothing fills the place {{{place}}} of the text: no part has such a number there"
        : null;

    // {power} is the spell's own alone; whoever means what a part adds to the next spell's (powerPercent) reads how to say that.
    static string AnotherPower(Spell spell) =>
        spell.PartLists.Select((list, i) => In(list.Parts, spell.Seasons is { } seasons && i > 0 ? seasons[i - 1].Season + "." : "")).FirstOrDefault(found => found is not null) is { } place
            ? $"; for the next spell's say {{{place}}}" : "";

    // Where the first part lies whose own number a place calls power: the numbers that lead to it.
    static string? In(IReadOnlyList<SpellPart> parts, string before) =>
        parts.Select((part, i) => InFields(part, Power) is not null ? $"{before}{i + 1}.{Power}" : In(part.Parts, $"{before}{i + 1}.")).FirstOrDefault(found => found is not null);

    /// <summary>The number a place stands for as the record has it, or null when nothing fills it (<see cref="Power"/> is worked out, so it is none here).</summary>
    public static Found? Of(Spell spell, string place)
    {
        var words = place.Split('.');
        var (parts, at) = (spell.Parts, 0);
        if (spell.Seasons?.FirstOrDefault(season => season.Season == words[0]) is { } named)
            (parts, at) = (named.Parts, 1);
        SpellPart? one = null;
        for (; at < words.Length - 1; at++)
        {
            if (!int.TryParse(words[at], NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1 || number > parts.Count)
                return null;
            one = parts[number - 1];
            parts = one.Parts;
        }
        if (at != words.Length - 1)
            return null;
        var name = words[at];
        if (one is not null)
            return InPart(one, name);
        return parts.Select(part => InPart(part, name)).FirstOrDefault(found => found is not null) ?? (words.Length == 1 ? InFields(spell, name) : null);
    }

    static Found? InPart(SpellPart part, string name) =>
        EachTurn(part, name)
        ?? InFields(part, name)
        ?? (part is SpellPart.Lasting lasting ? InFields(lasting.Effect, name) : null)
        ?? (part.When is { } when ? InFields(when, name) : null)
        ?? InMore(part, name)
        ?? part.Parts.Select(inside => InPart(inside, name)).FirstOrDefault(found => found is not null);

    // What a status that is stronger than usual takes or heals each turn (without the hair a binary share like 1.1 is off by).
    static Found? EachTurn(SpellPart part, string name) =>
        part is SpellPart.PutStatus { Strength: { } strength } && name is "share" or "percent" or "maxHp" && InFields(part, name) is { } each
            ? each with { Value = Math.Round(each.Value * strength, 9) } : null;

    static Found? InMore(SpellPart part, string name)
    {
        var second = name.EndsWith('2');
        if (SpellRules.MoreOf(part).ElementAtOrDefault(second ? 1 : 0) is not { } more)
            return null;
        name = second ? name[..^1] : name;
        return name is "more" or "most" ? InFields(more, name == "more" ? "percent" : "most") : more.When is { } when ? InFields(when, name) : null;
    }

    static Found? InFields(object record, string name)
    {
        foreach (var field in RecordShape.Of(record.GetType()).Fields)
            if (WordOf(field) == name && field.Get(record) is { } value and (double or int))
                return new(field, Convert.ToDouble(value, CultureInfo.InvariantCulture));
        return null;
    }

    const string Percent = "Percent";

    /// <summary>What a place calls a field.</summary>
    static string WordOf(FieldShape field) => field.JsonName.EndsWith(Percent, StringComparison.Ordinal) ? field.JsonName[..^Percent.Length] : field.JsonName;
}
