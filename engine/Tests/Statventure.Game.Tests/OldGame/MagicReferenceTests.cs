using System.Text.Json;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// What the old game's magic results (Reference/old-game/magic-*.json, GM7 step A1) must hold for the steps that read them: every spell of
/// the old catalogue in each list of numbers, every kind of effect cast from both sides, every creature that can be called, the seven spells
/// that stay, each old fault findable by its number, and each draw with what it was for. The port's own rules are held to them elsewhere.
/// </summary>
public class MagicReferenceTests
{
    static readonly string[] Casting = ["magic-casting", "magic-casting-classes", "magic-casting-fights", "magic-casting-summons", "magic-casting-uniques"];

    static readonly IReadOnlyList<JsonElement> Spells = Read();

    static IReadOnlyList<JsonElement> Read()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(TestPaths.OldGame, "objects", "spells.json")));
        return [.. json.RootElement.Clone().EnumerateArray()];
    }

    static string Id(JsonElement spell) => spell.GetProperty("id").GetString()!;

    static IEnumerable<string> EffectTypes(JsonElement spell) => spell.GetProperty("effects").EnumerateArray().Select(effect => effect.GetProperty("type").GetString()!);

    /// <summary>Whether it stays as it is (SP4): the old catalogue doesn't show it.</summary>
    static bool Stays(JsonElement spell) => spell.TryGetProperty("catalogueAvailable", out var shown) && !shown.GetBoolean();

    static IEnumerable<(string Name, JsonElement Input, JsonElement Output)> Cases(string module) =>
        from one in OldGameReference.Load(module).Cases
        where one.Input.TryGetProperty("name", out _)
        select (one.Input.GetProperty("name").GetString()!, one.Input, one.Output);

    /// <summary>A scene's actions, each with the step it gave (a scene ends with its battle).</summary>
    static IEnumerable<(JsonElement Action, JsonElement Step)> Steps(JsonElement input, JsonElement output) =>
        input.GetProperty("actions").EnumerateArray().Zip(output.GetProperty("steps").EnumerateArray());

    static bool Casts(JsonElement action) => action.GetProperty("do").GetString() == "cast";

    static bool Done(JsonElement step) => step.TryGetProperty("ok", out var ok) && ok.GetBoolean();

    [Fact]
    public void EveryOldFaultOfMagicIsFoundByItsNumber()
    {
        var names = OldGameReference.Modules().Where(module => module.StartsWith("magic-", StringComparison.Ordinal)).SelectMany(Cases).Select(one => one.Name).ToList();
        Assert.Equal([], Enumerable.Range(1, 30).Where(fault => !names.Any(name => $"-{name}-".Contains($"-r-{fault}-", StringComparison.Ordinal))));
    }

    [Fact]
    public void EveryListOfNumbersHasEverySpell()
    {
        var ids = Spells.Select(Id).ToList();
        Assert.Equal(388, ids.Count);
        var catalogue = OldGameReference.Load("magic-numbers").Cases.Single(one => one.Input.TryGetProperty("catalogue", out _)).Output;
        Assert.Equal(ids, catalogue.EnumerateArray().Select(id => id.GetString()!));
        foreach (var (name, _, output) in Cases("magic-numbers"))
        {
            foreach (var column in new[] { "power", "mana", "ap" })
                Assert.True(output.GetProperty(column).GetArrayLength() == ids.Count, $"{name}: {column}");
            Assert.Empty(output.GetProperty("elements").EnumerateObject().Select(one => one.Name).Except(ids));
        }
    }

    [Theory]
    [InlineData("-by-the-hero")]
    [InlineData("-by-an-enemy")]
    public void EveryKindOfEffectIsCastFromBothSides(string side)
    {
        var types = Spells.ToDictionary(Id, EffectTypes);
        var scenes = Cases("magic-casting").Where(one => one.Name.StartsWith("kind-", StringComparison.Ordinal) && one.Name.EndsWith(side, StringComparison.Ordinal)).ToList();
        foreach (var (name, input, output) in scenes)
            Assert.True(Steps(input, output).All(one => !Casts(one.Action) || Done(one.Step)), $"{name}: a cast is refused");
        var cast = scenes.SelectMany(one => Steps(one.Input, one.Output)).Where(one => Casts(one.Action)).SelectMany(one => types[one.Action.GetProperty("key").GetString()!]).ToHashSet();
        Assert.Equal([], Spells.Where(spell => !Stays(spell)).SelectMany(EffectTypes).Distinct().Where(type => !cast.Contains(type)));
    }

    [Fact]
    public void EveryCreatureIsCalledAndTheSevenThatStayAreCast()
    {
        var called = Cases("magic-casting-summons").Select(one => one.Name).ToHashSet();
        var creatures = Spells.Where(spell => !Stays(spell)).SelectMany(spell => spell.GetProperty("effects").EnumerateArray())
            .Where(effect => effect.GetProperty("type").GetString() == "summon-friendly").Select(effect => effect.GetProperty("enemyId").GetString()!).Distinct();
        Assert.Equal([], creatures.Where(id => !called.Contains("called-" + id)));

        var cast = Cases("magic-casting-uniques").SelectMany(one => Steps(one.Input, one.Output)).Where(one => Casts(one.Action) && Done(one.Step))
            .Select(one => one.Action.GetProperty("key").GetString()!).ToHashSet();
        var stay = Spells.Where(Stays).Select(Id).ToList();
        Assert.Equal(7, stay.Count);
        Assert.Equal([], stay.Where(id => !cast.Contains(id)));
    }

    [Fact]
    public void EveryDrawSaysWhatItWasFor()
    {
        foreach (var module in Casting)
            foreach (var (name, _, output) in Cases(module))
                foreach (var step in output.GetProperty("steps").EnumerateArray())
                {
                    Assert.False(step.TryGetProperty("broke", out _), $"{module}, {name}: the old game failed");
                    var draws = step.TryGetProperty("draws", out var taken) ? taken.GetArrayLength() : 0;
                    var asked = step.TryGetProperty("asked", out var list) ? list.EnumerateArray().Select(one => one.GetString()!).ToList() : [];
                    Assert.True(draws == asked.Count, $"{module}, {name}: {draws} draws, {asked.Count} reasons");
                    // A function's name instead of a reason would be one asked.cjs doesn't know yet.
                    Assert.DoesNotContain(asked, reason => reason.Any(char.IsUpper) || reason == "?");
                }
    }
}
