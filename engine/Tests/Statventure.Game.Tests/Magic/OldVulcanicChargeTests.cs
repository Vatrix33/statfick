using System.Text.Json;
using System.Text.Json.Nodes;

namespace Statventure.Game.Tests;

/// <summary>
/// Vulcanic Charge (GM7 step A9), whole, against the old battle in Node: the seven scenes of Reference/old-game/magic-casting-charge.json in which the Vulcanic Ram casts it, followed as
/// <see cref="OldCastingTests"/> follows its own, draw by draw and number by number. The Ram's file is GM9's, so what the old one says of it (old-game/enemies/Vulcanic Ram.json) stands
/// here; its classes stand in the scenes.
/// </summary>
public class OldVulcanicChargeTests
{
    const string Ram = "vulcanic-ram-level-50";

    static JsonNode TheRam => JsonNode.Parse(
        """
        {
          "id": "vulcanic-ram-level-50", "level": 50, "race": "elemental",
          "attributes": { "strength": 192, "vitality": 160, "mind": 90, "dexterity": 75, "intelligence": 54, "wisdom": 58, "speed": 93, "luck": 32 },
          "baseArmor": 65, "bonuses": { "defense": { "armor": 35 } }, "resistances": { "fire": 50, "earth": 20 }, "naturalWeapon": "vulcanic-ram-horns",
          "spells": ["vulcanic-charge-fire-unique"]
        }
        """)!;

    // The old Ram burned whom it had struck after the spikes had felled it.
    static readonly Dictionary<string, string> Known = new() { ["vulcanic-charge-the-ram-falls-on-the-way/1"] = "mended: a caster who falls does nothing more (GM5-7, R 30)" };

    [Fact]
    public void ItIsCastAsInTheOldGame()
    {
        var (wrong, parted, tally, scenes) = (new List<string>(), new List<string>(), new OldCastingTests.Tally(), 0);
        foreach (var (input, output) in OldGameReference.Load("magic-casting-charge").Cases)
        {
            var name = input.GetProperty("name").GetString()!;
            var scene = JsonNode.Parse(input.GetRawText())!;
            var enemies = scene["enemies"]!.AsArray();
            for (var i = 0; i < enemies.Count; i++)
                if ((string?)enemies[i]!["creature"] == Ram)
                {
                    var ram = TheRam.AsObject();
                    foreach (var (field, value) in enemies[i]!.AsObject().Where(field => field.Key != "creature"))
                        ram[field] = value?.DeepClone();
                    enemies[i] = ram;
                }
            // Nobody here is called what it is, so nobody is asked for it (what a creature's own spell is refused for: BattleCastingTests).
            var charge = JsonNode.Parse(OldSpells.All["vulcanic-charge-fire-unique"].GetRawText())!;
            Assert.True(charge.AsObject().Remove("requiredCasterEnemyId"));
            scene["spellbook"] = new JsonArray(charge);
            scenes++;
            if (OldCastingTests.Follow(name, JsonDocument.Parse(scene.ToJsonString()).RootElement, output, wrong, tally, Known) is { } reason)
                parted.Add($"{name}: {reason}");
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong.Take(30)));
        Assert.Equal([.. Known.Select(one => $"{one.Key.Split('/')[0]}: {one.Value}")], parted);
        Assert.Equal((7, 26, 10), (scenes, tally.Steps, tally.Cast));
    }
}
