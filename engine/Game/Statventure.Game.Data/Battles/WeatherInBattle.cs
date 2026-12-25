using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// What a kind of weather does in a battle (record <c>battle.weather</c>, the battle's part of <c>world.weather-kind</c>; GM5 step
/// A7, GM5-P11, GM5-13; Docs/Game/Combat.md): every number is for everybody in it, friend and enemy alike. A spell's damage has a
/// factor of its own (GM5-P10); everything else is as if each of them bore it, though nobody does (GM5-P9; Battle.Weather.cs).
/// </summary>
[Record("battle.weather", 1)]
[Help("What a kind of weather does in a battle in the open, to everybody in it, friend and enemy alike. Nothing set: nothing.")]
public sealed record WeatherInBattle
{
    /// <summary>A weather that does nothing.</summary>
    public static WeatherInBattle Nothing { get; } = new();

    [Field(1)] [Help("By element: the percentage more damage its spells do, after everything else (below 0: less).")] [Unit("%")]
    public IReadOnlyDictionary<string, double> SpellDamage { get; init; } = new Dictionary<string, double>();
    [Field(2)] [Help("The percentage more damage every spell does, whatever its element (below 0: less). With its element's the two are added.")] [Unit("%")]
    public double EverySpellDamage { get; init; }
    [Field(3)] [Help("What else it changes for everybody while it lasts, in percent.")] public IReadOnlyList<Effect> Effects { get; init; } = [];

    /// <summary>
    /// The percentage a spell of these elements does more: every spell's and its element's; of several elements' the one that is
    /// best for the spell, as it is with resistances.
    /// </summary>
    public double SpellDamageOf(IReadOnlyList<string> elements) => EverySpellDamage + elements.Select(element => SpellDamage.GetValueOrDefault(element)).DefaultIfEmpty(0).Max();

    /// <summary>The twelve elements, percentages that leave a spell's damage at 0 or more, and effects that only change numbers.</summary>
    [Check]
    static void Usable(WeatherInBattle weather, CheckContext check)
    {
        static bool IsPercent(double percent) => double.IsFinite(percent) && percent >= -100;
        foreach (var (element, percent) in weather.SpellDamage)
        {
            var at = RecordPath.Root.Field("spellDamage").Key(element);
            if (!ForgeNames.Elements.Contains(element))
                check.Report(at, $"\"{element}\" isn't one of the elements: {string.Join(", ", ForgeNames.Elements)}");
            if (!IsPercent(percent))
                check.Report(at, $"a spell's damage changes by -100 % or more, not {JsValues.ToJsString(percent)}");
        }
        if (!IsPercent(weather.EverySpellDamage))
            check.Report(RecordPath.Root.Field("everySpellDamage"), $"a spell's damage changes by -100 % or more, not {JsValues.ToJsString(weather.EverySpellDamage)}");
        for (var i = 0; i < weather.Effects.Count; i++)
        {
            var at = RecordPath.Root.Field("effects").Index(i);
            if (AppliedEffect.Values(weather.Effects[i], at, check) is not null && !BattleStatus.Kinds.Contains(weather.Effects[i].GetType()))
                check.Report(at, $"{weather.Effects[i].Type} does more than change a number: a weather can't do it");
        }
    }
}
