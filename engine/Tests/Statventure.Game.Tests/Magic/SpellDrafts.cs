using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The approved drafts of the 549 spells made anew (<c>Docs/Port-Tasks/12_Spell_Rework/</c>), read by code of the tests' own (GM7 step A4;
/// GM7-P3): a script alone would check itself. Beside them what the script made of them, <see cref="Made"/>: the spells that wait for their parts
/// (<c>Tools/Spells/heads/</c>) and those that have them (<c>Assets/Data/data/spells/</c>).
/// </summary>
static partial class SpellDrafts
{
    /// <summary>One spell as its draft has it, each line as it stands there without its label.</summary>
    /// <param name="Whom">Behind the tier in its heading: "offensive, one target (new spell)".</param>
    /// <param name="Rule">Its line "Reworked" or "The spell".</param>
    /// <param name="Values">Its line of [X] at two levels, if it has a power.</param>
    /// <param name="Changed">A later decision under it, with its label: it overrules the rule line and the text where they differ.</param>
    /// <param name="Row">Its line in the table "At a glance": tier, name, whom, Action Points, Mana, a remark.</param>
    internal sealed record Draft(string File, string Element, bool New, string Name, int Tier, string Whom, string Rule, string Description, string? Values, string Augments, string? Changed, string[] Row);

    /// <summary>A spell that waits: the draft's words the head doesn't have yet, and its record, as it stands in the file and as the engine reads it.</summary>
    internal sealed record Head(string File, string Draft, string? Changed, string? Reference, string Rule, string Description, string? Weakening, JsonObject Json, Spell Spell);

    static string Folder => Path.Combine(RaceOracle.Engine, "Docs", "Port-Tasks", "12_Spell_Rework");
    static string HeadFolder => Path.Combine(RaceOracle.Engine, "Tools", "Spells", "heads");

    /// <summary>Every draft, the reworked ones first, in the files' order.</summary>
    public static IReadOnlyList<Draft> All => LazyAll.Value;

    static readonly Lazy<IReadOnlyList<Draft>> LazyAll = new(() => [.. new[] { "Batch", "New" }.SelectMany(kind => Directory.GetFiles(Folder, kind + "-*.md").Order(StringComparer.Ordinal)).SelectMany(Read)]);

    static IEnumerable<Draft> Read(string path)
    {
        var (file, text) = (Path.GetFileName(path), File.ReadAllText(path).ReplaceLineEndings("\n"));
        var rows = text.Split('\n').Where(line => line.StartsWith("| ", StringComparison.Ordinal)).Select(line => line.Split('|', StringSplitOptions.TrimEntries)[1..^1]).ToLookup(cells => cells[1]);
        foreach (var section in text.Split("\n### ")[1..])
        {
            var lines = section.Split('\n');
            var heading = Heading().Match(lines[0]);
            Assert.True(heading.Success, $"{file}: {lines[0]}");
            string? Said(string label) => lines.SingleOrDefault(line => line.StartsWith($"- **{label}:** ", StringComparison.Ordinal))?[$"- **{label}:** ".Length..];
            // The one entry that goes on over the next lines, which are set in by two spaces: "- **Changed by …:** …".
            var changed = string.Join(' ', lines.SkipWhile(line => !line.StartsWith("- **Changed", StringComparison.Ordinal)).TakeWhile((line, i) => i == 0 || line.StartsWith("  ", StringComparison.Ordinal)).Select(line => line.Trim()));
            var name = heading.Groups["name"].Value;
            yield return new(file, Path.GetFileNameWithoutExtension(file).Split('-')[2].ToLowerInvariant(), Said("The spell") is not null, name, int.Parse(heading.Groups["tier"].Value), heading.Groups["whom"].Value,
                (Said("Reworked") ?? Said("The spell"))!, Said("Description")!.Trim('"'), Said("[X], now → reworked") ?? Said("[X]"), Said("Augments")!,
                changed.Length > 0 ? changed["- **".Length..].Replace(":** ", ": ", StringComparison.Ordinal) : null, Assert.Single(rows[name]));
        }
    }

    [GeneratedRegex(@"^(?<name>.+): Tier (?<tier>\d+), (?<whom>.+)$")]
    private static partial Regex Heading();

    /// <summary>The spells without their parts, by id, in the files' order.</summary>
    public static IReadOnlyDictionary<string, Head> Heads => LazyHeads.Value;

    static readonly Lazy<IReadOnlyDictionary<string, Head>> LazyHeads = new(() => new OrderedDictionary<string, Head>(
        from path in Directory.Exists(HeadFolder) ? Directory.GetFiles(HeadFolder).Order(StringComparer.Ordinal) : Enumerable.Empty<string>()
        from entry in JsonNode.Parse(File.ReadAllText(path))!.AsObject()
        let head = entry.Value!.AsObject()
        let record = head["spell"]!.AsObject()
        select KeyValuePair.Create(entry.Key, new Head(Path.GetFileName(path), (string)head["draft"]!, (string?)head["changed"], (string?)head["reference"], (string)head["rule"]!, (string)head["description"]!, (string?)head["weakening"],
            record, RecordSerializer.FromJson<Spell>(record.ToJsonString())))));

    /// <summary>All that is made from the drafts, by id: those that wait, then those of the game. The seven kept as they were aren't among them.</summary>
    public static IReadOnlyDictionary<string, Spell> Made => LazyMade.Value;

    static readonly Lazy<IReadOnlyDictionary<string, Spell>> LazyMade = new(() => new OrderedDictionary<string, Spell>(
        Heads.Select(head => KeyValuePair.Create(head.Key, head.Value.Spell)).Concat(SpellDataTests.Committed().Spells.Where(spell => !OldSpells.Kept.Contains(spell.Key)))));

    /// <summary>
    /// The caster of the drafts' values (<c>Spell-Augmentation.md</c>, 8, "raw caster"): 10 of every attribute at Level 1 and one more a level; of the five points a level half
    /// into the first attribute, a quarter each into Mind and the other of Intelligence and Wisdom, halves rounded up. Wisdom comes first for Water, Wind, Holy, Nature
    /// and Death, and for two spells of Fire.
    /// </summary>
    public static IReadOnlyDictionary<string, int> Caster(Spell spell, int level)
    {
        var wisdomFirst = spell.Element is "water" or "wind" or "holy" or "nature" or "death" || spell.Name is "Cauterize" or "Wings of the Phoenix";
        var (each, points) = (9 + level, 5 * (level - 1));
        var attributes = AttributeKeys.All.ToDictionary(attribute => attribute, _ => each);
        attributes[wisdomFirst ? "wisdom" : "intelligence"] = each + (points + 1) / 2;
        attributes[wisdomFirst ? "intelligence" : "wisdom"] = attributes["mind"] = each + (points + 2) / 4;
        return attributes;
    }

    /// <summary>What a spell's power is for that caster, not rounded: the base and a share of two attributes.</summary>
    public static decimal ExactPower(Spell spell, int level) =>
        Caster(spell, level) is var caster && spell.Power is { } power ? (decimal)power.Base + (decimal)power.PrimaryRatio * caster[power.Primary] + (decimal)power.SecondaryRatio * caster[power.Secondary] : 0;

    /// <summary>The approved values of [X], each with the level of the caster who has it.</summary>
    public static IEnumerable<(int Level, int Value)> ValuesOf(Draft draft) =>
        ValueAtLevel().Matches(draft.Values ?? "").Select(value => (int.Parse(value.Groups["level"].Value), int.Parse(value.Groups["value"].Value, NumberStyles.AllowThousands, CultureInfo.InvariantCulture)));

    // "Level 1: 13 → 9" of a reworked spell, "Level 1: 9" of a new one.
    [GeneratedRegex(@"Level (?<level>\d+): (\S+ → )?(?<value>[\d,]*\d)")]
    private static partial Regex ValueAtLevel();
}
