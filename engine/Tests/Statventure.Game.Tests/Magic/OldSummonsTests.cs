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
        form["bonuses"] = new JsonObject { ["attributes"] = enemy["permanentBonuses"]?.DeepClone(), ["defense"] = enemy["permanentDefenseBonuses"]?.DeepClone() };
        var creature = OldScenes.Creature(JsonDocument.Parse(form.ToJsonString()).RootElement);
        return creature with { Sheet = OldScenes.OldItems.Armed(creature.Sheet, () => 0.5) };
    }

    static readonly Dictionary<string, string> Known = [];

    [Fact]
    public void TheyComeAndFightAsInTheOldGame()
    {
        var (wrong, parted, tally, scenes) = (new List<string>(), new SortedDictionary<string, List<string>>(StringComparer.Ordinal), new OldCastingTests.Tally(), 0);
        foreach (var (input, output) in OldGameReference.Load("magic-casting-summons").Cases)
        {
            scenes++;
            var name = input.GetProperty("name").GetString()!;
            if (OldCastingTests.Follow(name, input, output, wrong, tally, Known) is { } reason)
                (parted.TryGetValue(reason, out var some) ? some : parted[reason] = []).Add($"{name}/{tally.Step}");
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong.Take(30)));
        Assert.Equal("", string.Join("\n", parted.Select(one => $"{one.Key}: {string.Join(" ", one.Value)}")));
    }
}
