using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Game.Data.Battles;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// Those who are called (GM7 step A14) against the old battle in Node: the scenes of Reference/old-game/magic-casting-summons.json, followed as <see cref="OldCastingTests"/> follows its own,
/// draw by draw and number by number. No old summon grew with its caster, so what a spell's power gives them is <see cref="BattleSpellSummonsTests"/>'. The creatures' files are GM9's, so
/// the old ones are read here (old-game/enemies).
/// </summary>
public class OldSummonsTests
{
    static readonly Lazy<IReadOnlyList<Creature>> LazyCreatures = new(() => [.. Directory.EnumerateFiles(Path.Combine(TestPaths.OldGame, "enemies"), "*.json").Order(StringComparer.Ordinal)
        .Select(path => JsonNode.Parse(File.ReadAllText(path))).OfType<JsonObject>().Where(enemy => SpellKindsTests.MissingCreatures.Contains((string?)enemy["id"])).Select(Read)]);

    /// <summary>The creatures the old spells call, armed as in the old scenes: every draw of the forge a half.</summary>
    internal static IReadOnlyList<Creature> Creatures => LazyCreatures.Value;

    // An old enemy's file in the words of a scene.
    static Creature Read(JsonObject enemy)
    {
        var form = new JsonObject();
        foreach (var (theirs, ours) in new[] { ("id", "id"), ("name", "name"), ("raceId", "race"), ("level", "level"), ("stats", "attributes"), ("equipment", "equipment"), ("inventory", "items"), ("classLevels", "classes"),
            ("resistances", "resistances"), ("turnStartManaPercent", "turnStartManaPercent"), ("maxHpPercent", "maxHpPercent"), ("maxManaPercent", "maxManaPercent"), ("naturalWeapon", "naturalWeapon"), ("baseArmor", "baseArmor"),
            ("attackElement", "attackElement") })
            if (enemy[theirs] is { } value)
                form[ours] = value.DeepClone();
        form["bonuses"] = new JsonObject([.. new[] { "permanentBonuses", "permanentDefenseBonuses" }.Where(part => enemy[part] is JsonObject).Select(part => KeyValuePair.Create(part, (JsonNode?)enemy[part]!.DeepClone()))]);
        var creature = OldScenes.Creature(JsonDocument.Parse(form.ToJsonString()).RootElement);
        return creature with { Sheet = OldScenes.OldItems.Armed(creature.Sheet, () => 0.5) };
    }

    /// <summary>Where the port parts from them on purpose, by the scene and its step.</summary>
    static readonly Dictionary<string, string> Known = new()
    {
        ["limit-two-spells-with-one-creature/2"] = "mended: the limit counts the spell's own (table L9)",
    };

    /// <summary>
    /// The scenes that aren't followed to their end, by why (<see cref="OldCastingTests"/>), each with the step at which it parts, if it is begun. One of each creature is followed until it has a
    /// turn of its own, in which the old one chose what it does: how it came and what it is has been compared by then.
    /// </summary>
    static readonly (string Why, string Scenes)[] Parted =
    [
        ("A12 summon-friendly", "called-undead-thrall-monster-level-10/2 dead-one-body-one-thrall/3 dead-an-enemy-raises-the-heros-called-one/4"),
        ("A16: the Mind casts", "called-water-spirit-mage-level-3/3 called-lesser-imp-monster-level-1/3 called-juvenile-wolf-beast-level-2/3 called-fire-spirit-mage-level-8/3 called-juvenile-bear-beast-level-3/3 "
            + "called-void-imp-monster-level-12/3 called-adult-bear-beast-level-8/3 called-hemoghost-level-11/3 called-greater-water-spirit-level-13/3 called-greater-earth-spirit-level-18/3 called-radiant-sentinel-level-18/3 "
            + "called-void-stalker-impid-level-16/3 called-fire-elemental-level-25/3 called-wind-elemental-level-25/3 called-ice-elemental-level-25/3 called-elder-treant-level-20/3 called-undead-hulk-level-23/3 "
            + "called-water-elemental-level-25/3 called-earth-elemental-level-25/3 called-lightning-elemental-level-25/3 called-stone-giant-level-48/3 called-storm-elemental-level-50/3 called-high-griffon-level-52/3 "
            + "called-golden-dragon-level-60/3 called-black-dragon-level-60/3 called-pale-monarch-level-80/3 called-by-an-enemy-summon-juvenile-wolf-nature-summon/4 called-by-an-enemy-summon-greater-earth-spirit-earth-summon/4 "
            + "called-by-an-enemy-summon-golden-dragon-holy-summon/4 r-21-the-pale-monarch-only-strikes/3 after-the-callers-fall-they-fight-on/4"),
        ("A20: classes", "class-summoner class-pactkeeper class-necromancer class-summoner-and-staff class-summoner-nobody-reaches-him class-summoner-double-summon class-cultist-summon-ritual class-pactkeeper-familiar "
            + "class-chaos-cultist-void-tear class-chaos-cultist-void-tear-of-an-enemy r-29-the-second-demon-never-comes class-chaos-cultist-two-where-nothing-limits-them r-14-a-cultists-fire-spirit-is-dark"),
        ("GM9: an enemy's file", "limit-not-those-who-came-by-themselves"),
        ("mended: the limit counts the spell's own (table L9)", "limit-two-spells-with-one-creature/2"),
        ("never: a summon for some turns", "r-25-a-summon-for-two-turns/0"),
        ("never: an archived item (GM8 makes scrolls)", "limit-an-archived-one/1"),
    ];

    [Fact]
    public void TheyComeAndFightAsInTheOldGame()
    {
        var (wrong, parted, tally) = (new List<string>(), new List<string>(), new OldCastingTests.Tally());
        foreach (var (input, output) in OldGameReference.Load("magic-casting-summons").Cases)
        {
            var (name, before) = (input.GetProperty("name").GetString()!, wrong.Count);
            tally.Step = -1;
            // (What else a class does with those it calls is that step's.)
            var classes = input.GetProperty("party").EnumerateArray().Concat(input.GetProperty("enemies").EnumerateArray()).Any(form => form.TryGetProperty("classes", out _));
            if ((classes ? "A20: classes" : OldCastingTests.Follow(name, input, output, wrong, tally, Known)) is { } reason)
                parted.Add($"{reason}: {(tally.Step < 0 ? name : $"{name}/{tally.Step}")}");
            else if (wrong.Count == before)
                tally.Whole++;
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong.Take(30)));
        Assert.Equal(Parted.SelectMany(one => one.Scenes.Split(' ').Select(scene => $"{one.Why}: {scene}")).Order(StringComparer.Ordinal), parted.Order(StringComparer.Ordinal));
        // What was held to the old game: were the play to change, this says what it no longer tries.
        Assert.Equal((12, 127, 52), (tally.Whole, tally.Steps, tally.Cast));
    }
}
