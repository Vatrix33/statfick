using System.Reflection;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Items;

/// <summary>
/// A masterwork artifact made at a level: its id (<c>&lt;base&gt;-lv&lt;level&gt;</c>, Level 80's too: the plain id is the
/// catalogue's own Level 80 copy, <see cref="ArtifactLoading.Load"/>), its base's and the artifact at that level.
/// </summary>
public sealed record LevelledArtifact(string Id, string BaseId, int Level, ItemArtifact Artifact);

/// <summary>
/// The masterwork artifacts' level ramp (GM3 step 8; the old <c>masterworkArtifactAt</c> and <c>rampedValue</c>,
/// old-game/scripts/app.js 278–283 and 3539–3556; A5–A7 of the Artifact Rework): a masterwork artifact is made at the level
/// it is found at, each ramped field of its effects on the straight line through its values at Levels 1 and 80 (rising past
/// 80 at the same rate), rounded to its ramp's decimals (1, or 2); its price likewise from its price ramp, to the nearest 100
/// silver and never below 0; its description its template with <c>{amount}</c>, <c>{amount2}</c> and <c>{strength}</c> filled
/// in (the first two effects' amounts, two decimals where that effect's ramp has 2, and the first effect's strength). Its id
/// is <c>&lt;base&gt;-lv&lt;level&gt;</c> (the old <c>leveledMasterworkArtifact</c>'s, which makes Level 80's
/// <c>-lv80</c> too); the catalogue's entry, the plain id, is the Level 80 copy the old loader made of the file's entry.
/// </summary>
public static class MasterworkArtifacts
{
    /// <summary>
    /// The old <c>rampedValue(pair, level, decimals)</c>: <c>Math.round((a + (b − a) × (level − 1) / 79) × 10^decimals) /
    /// 10^decimals</c>, in the old order of the operations.
    /// </summary>
    public static double RampedValue(double atLevel1, double atLevel80, double level, double decimals = 1)
    {
        var scale = Math.Pow(10, decimals);
        return JsNumbers.Round((atLevel1 + (atLevel80 - atLevel1) * (level - 1) / 79) * scale) / scale;
    }

    /// <summary>
    /// The masterwork artifact <paramref name="baseId"/> (<paramref name="artifact"/>, cleaned as the loader cleans it:
    /// <see cref="ArtifactLoading.Clean"/>) made at <paramref name="level"/>. The old function took any level; the ids it is
    /// asked for name 1 to 200 (<see cref="ItemNames.MasterworkArtifactMaxLevel"/>).
    /// </summary>
    public static LevelledArtifact At(string baseId, ItemArtifact artifact, int level)
    {
        var effects = artifact.Effects.ToArray();
        var decimals = new double?[effects.Length];
        foreach (var ramp in artifact.Ramps)
        {
            if (ramp.Effect < 0 || ramp.Effect >= effects.Length)
                continue;
            decimals[ramp.Effect] = ramp.RampDecimals;
            foreach (var (field, pair) in ramp.Ramp)
                if (pair.Count == 2)
                    effects[ramp.Effect] = With(effects[ramp.Effect], field, RampedValue(pair[0], pair[1], level, ramp.RampDecimals is { } d && d != 0 && !double.IsNaN(d) ? d : 1));
        }
        string Shown(int index) => index >= effects.Length
            ? "NaN"
            : decimals[index] == 2
                ? JsValues.ToJsString(JsNumbers.Round(JsValues.ToNumber(Number(effects[index], "amount"), 0) * 100) / 100)
                : JsValues.FormatValue(Number(effects[index], "amount"));
        var strength = effects.Length > 0 ? JsValues.FormatValue(Number(effects[0], "strengthPercent")) : "NaN";
        var description = artifact.Description.Replace("{amount}", Shown(0)).Replace("{amount2}", Shown(1)).Replace("{strength}", strength);
        var price = artifact.PriceRamp is [var atLevel1, var atLevel80]
            ? Math.Max(0, JsNumbers.Round(RampedValue(atLevel1, atLevel80, level) / 100) * 100)
            : artifact.PriceSilver;
        return new($"{baseId}-lv{level}", baseId, level, artifact with { Effects = effects, Description = description, PriceSilver = price });
    }

    static readonly System.Text.RegularExpressions.Regex LevelledIdPattern = new("^(artifact-.+)-lv([0-9]{1,3})$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>
    /// The base id and level a levelled id names (the old <c>masterworkArtifactLevelPattern</c> and its level check,
    /// <c>leveledMasterworkArtifact</c>): <c>&lt;base&gt;-lv&lt;1 to 3 digits&gt;</c> with a level from 1 to 200, else null.
    /// Whether the base is a masterwork artifact is the catalogue's to say. As there, "-lv007" names Level 7 (whose own id
    /// is "-lv7").
    /// </summary>
    public static (string BaseId, int Level)? ParseId(string id)
    {
        var match = LevelledIdPattern.Match(id);
        if (!match.Success)
            return null;
        var level = int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
        return level is >= 1 and <= ItemNames.MasterworkArtifactMaxLevel ? (match.Groups[1].Value, level) : null;
    }

    /// <summary>The id of the masterwork artifact <paramref name="baseId"/> found at <paramref name="level"/> (the old <c>masterworkArtifactIdAt</c>): the level made whole and held to 1–200.</summary>
    public static string IdAt(string baseId, double level) =>
        $"{baseId}-lv{Math.Max(1, Math.Min(ItemNames.MasterworkArtifactMaxLevel, JsValues.ToInteger(level, 1)))}";

    /// <summary>A number field of an effect (NaN when the record has none or leaves it unset: the old <c>undefined</c>).</summary>
    static double Number(Effect effect, string field) => ItemChecks.Number(effect, field) ?? double.NaN;

    /// <summary>
    /// <paramref name="effect"/> with its field <paramref name="field"/> (a JSON name) set to <paramref name="value"/>; the
    /// same effect when its record has no such number field (the old ramp then set a field nothing read).
    /// </summary>
    static Effect With(Effect effect, string field, double value)
    {
        var type = effect.GetType();
        var property = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(p => p.CanWrite && string.Equals(p.Name, field, StringComparison.OrdinalIgnoreCase)
                && (p.PropertyType == typeof(double) || p.PropertyType == typeof(double?)));
        if (property is null)
            return effect;
        var copy = (Effect)type.GetMethod("<Clone>$")!.Invoke(effect, null)!;
        property.SetValue(copy, value);
        return copy;
    }
}
