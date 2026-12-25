using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The record part that says what a kind of weather does in a battle (GM5 step A7): its fixtures and its checks. What it does:
/// <see cref="BattleWeatherTests"/>.
/// </summary>
public class WeatherInBattleRecordTests
{
    static WeatherInBattle Every() => new()
    {
        SpellDamage = new Dictionary<string, double> { ["ice"] = 25, ["fire"] = -15.5 }, EverySpellDamage = 5,
        Effects = [new StatPercent { Target = "speed", Amount = -10 }, new WeaponHitPercent { WeaponType = "ranged", Amount = -20 }, new HealingReceivedPercent { Amount = 15 },
            new SpellCostPercent { Amount = 20 }, new IncomingSpellMissChance { Amount = 10 }],
    };

    [Fact]
    public void ItsFixturesExist()
    {
        LibraryRecords.Ensure("every-field", Every());
        LibraryRecords.Ensure("blizzard", TestWeatherInBattle.Kinds["blizzard"]);
        foreach (var form in new[] { ".json", ".rec" })
            Assert.Equal(LibraryRecords.Json(typeof(WeatherInBattle), Every()), LibraryRecords.Json(typeof(WeatherInBattle), LibraryRecords.Load("battle.weather", "every-field", form)));
    }

    /// <summary>A part of the kind's own record (GM5-P11), not a kind of data itself.</summary>
    [Fact]
    public void ItIsAPartOfARecord()
    {
        var shape = RecordShape.Of(typeof(WeatherInBattle));
        Assert.Null(shape.Folder);
        Assert.Equal(["spellDamage", "everySpellDamage", "effects"], shape.Fields.Select(field => field.JsonName));
    }

    static string[] Problems(object record) => [.. RecordChecks.Check(record).Select(problem => problem.ToString())];

    [Fact]
    public void AWeatherChangesNumbersAndNothingElse()
    {
        Assert.Empty(Problems(Every()));
        Assert.Empty(TestWeatherInBattle.Kinds.Values.SelectMany(Problems));
        static WeatherInBattle Of(string element, double percent) => new() { SpellDamage = new Dictionary<string, double> { [element] = percent } };
        Assert.Equal(["\"cold\" isn't one of the elements: basic, fire, water, earth, wind, lightning, ice, holy, dark, nature, death, blood (at $.spellDamage[\"cold\"])"], Problems(Of("cold", 5)));
        Assert.Empty(Problems(Of("ice", -100) with { EverySpellDamage = -100 }));
        foreach (var (bad, says) in new[] { (-100.5, "-100.5"), (double.NaN, "NaN"), (double.PositiveInfinity, "Infinity") })
        {
            Assert.Equal([$"a spell's damage changes by -100 % or more, not {says} (at $.spellDamage[\"ice\"])"], Problems(Of("ice", bad)));
            Assert.Equal([$"a spell's damage changes by -100 % or more, not {says} (at $.everySpellDamage)"], Problems(new WeatherInBattle { EverySpellDamage = bad }));
        }
        Assert.Equal(["poison-dot does more than change a number: a weather can't do it (at $.effects[1])"],
            Problems(new WeatherInBattle { Effects = [new StatPercent { Target = "speed", Amount = 1 }, new PoisonDot { Amount = 5 }] }));
        Assert.EndsWith("(at $.effects[0].target)", Assert.Single(Problems(new WeatherInBattle { Effects = [new StatPercent { Target = "charm", Amount = 5 }] })));
    }
}
