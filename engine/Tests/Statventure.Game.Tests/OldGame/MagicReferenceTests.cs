using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// What the old game's magic results (Reference/old-game/magic-*.json, GM7 step A1) must hold for the steps that read them: every spell of
/// the old catalogue in each list of numbers, every kind of effect cast from both sides, every creature that can be called, the seven spells
/// that stay, each old fault findable by its number, each draw with what it was for, scenes that show what they are named for, and every old
/// file they rest on among their sources. The port's own rules are held to them elsewhere.
/// </summary>
public class MagicReferenceTests
{
    static readonly string[] Casting = ["magic-casting", "magic-casting-charge", "magic-casting-classes", "magic-casting-fights", "magic-casting-summons", "magic-casting-uniques"];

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

    /// <summary>
    /// The spells only certain creatures cast (six; Imp Retinue is anybody's), with each creature that knows one: Tankina may cast Call the Storm but
    /// doesn't know it, Thunderbolt of Talos is hers and Gorthok's. In a whole fight each of them takes its own by the old game's judgement.
    /// </summary>
    [Fact]
    public void EveryCreatureChoosesItsOwnSpellInAWholeFight()
    {
        var own = new List<(string Creature, string Spell)>();
        foreach (var path in Directory.EnumerateFiles(Path.Combine(TestPaths.OldGame, "enemies"), "*.json"))
            if (JsonNode.Parse(File.ReadAllText(path)) is JsonObject enemy && enemy["knownSpells"] is JsonArray known)
                foreach (var spell in Spells.Where(spell => known.Any(id => (string?)id == Id(spell))))
                    if (spell.TryGetProperty("requiredCasterEnemyId", out var one) && one.GetString() == (string?)enemy["id"]
                        || spell.TryGetProperty("requiredCasterEnemyIds", out var some) && some.EnumerateArray().Any(id => id.GetString() == (string?)enemy["id"]))
                        own.Add(((string)enemy["id"]!, Id(spell)));
        Assert.Equal((7, 6), (own.Count, own.Select(pair => pair.Spell).Distinct().Count()));
        var chosen = new HashSet<(string, string)>();
        foreach (var (_, input, output) in Cases("magic-casting-uniques").Where(one => one.Name.StartsWith("whole-", StringComparison.Ordinal)))
            foreach (var step in output.GetProperty("steps").EnumerateArray())
                if (step.TryGetProperty("chosen", out var choice) && choice.ValueKind == JsonValueKind.Array && choice[0].GetString() == "spell"
                    && step.TryGetProperty("applied", out var applied) && applied[0][4].GetString()!.Split('-') is ["enemy", var number])
                    chosen.Add((input.GetProperty("enemies")[int.Parse(number, CultureInfo.InvariantCulture) - 1].GetProperty("creature").GetString()!, choice[1].GetString()!));
        Assert.Equal([], own.Where(pair => !chosen.Contains(pair)));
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
                    // A draw asked.cjs doesn't know yet: "?" and the old function that took it.
                    Assert.DoesNotContain(asked, reason => reason.StartsWith('?'));
                }
    }

    /// <summary>A scene that scripts a draw is about it: a cast refused before it, or a draw nobody took, would show something else than its name says.</summary>
    [Fact]
    public void EveryScriptedDrawIsTaken()
    {
        foreach (var module in Casting)
            foreach (var (name, input, output) in Cases(module))
                foreach (var (action, step) in Steps(input, output))
                    if (action.TryGetProperty("next", out var next))
                        Assert.True(step.GetProperty("draws").EnumerateArray().Take(next.GetArrayLength()).Select(draw => draw.GetDouble()).SequenceEqual(next.EnumerateArray().Select(draw => draw.GetDouble())),
                            $"{module}, {name}: {next} scripted, {step.GetProperty("draws")} taken");
    }

    /// <summary>Scenes of what a spell does when it is cast: none of their casts is refused.</summary>
    [Fact]
    public void NoSceneOfWhatASpellDoesHoldsARefusedCast()
    {
        string[] about = ["a-stun-", "cost-", "cure-", "damage-", "death-", "drain-", "fork-", "gear-", "heal-", "impshield-", "mark-", "miss-", "r-8-", "r-13-", "r-16-", "siphon-", "weather-"];
        var scenes = Cases("magic-casting").Where(one => about.Any(start => one.Name.StartsWith(start, StringComparison.Ordinal))).ToList();
        Assert.Equal([], about.Where(start => !scenes.Any(one => one.Name.StartsWith(start, StringComparison.Ordinal))));
        foreach (var (name, input, output) in scenes)
            Assert.True(Steps(input, output).All(one => !Casts(one.Action) || Done(one.Step)), $"{name}: a cast is refused");
    }

    /// <summary>Rules a scene could easily miss: what its log, or the spell book, must say, and what it mustn't (after "but not").</summary>
    [Theory]
    [InlineData("magic-casting", "death-drawn", "Sudden Heart Attack instantly defeats Enemy 1.")]
    [InlineData("magic-casting", "death-drawn", "Silence at the End instantly defeats Enemy 2.")]
    [InlineData("magic-casting", "r-8-an-instant-death-on-a-boss", "Sudden Heart Attack instantly defeats Enemy 1.", "Enemy 1 falls.")]
    [InlineData("magic-casting", "r-13-death-is-drawn-for-one-the-spell-has-killed", "Enemy 1 resists Silence at the End.")]
    [InlineData("magic-casting", "kind-knocked-earth-damage-by-the-hero", "Knocked stuns Enemy 1.")]
    [InlineData("magic-casting", "kind-knocked-earth-damage-by-an-enemy", "Knocked deals 36 additional earth damage to You.", "Knocked stuns You.")]
    [InlineData("magic-casting", "r-16-a-knock-ends-a-longer-stun-too", "Knocked stuns Enemy 1.", "Knocked stuns Enemy 2.")]
    [InlineData("magic-casting", "a-stun-of-ones-own-resisted", "You resists the stun from Overcharge Cannon.")]
    [InlineData("magic-casting", "mark-of-a-general", "You advances allied turns with Focus Fire.")]
    [InlineData("magic-casting", "refused-from-the-book-on-anothers-turn", "Spells can only be cast during your combat turn")]
    [InlineData("magic-casting", "outside-without-the-mana", "Not enough Mana to use Seraphic Shelter")]
    [InlineData("magic-casting", "outside-with-a-skill-that-waits-for-any-spell", "Burning Cloak used · 12 Mana spent · Magnum Opus consumed")]
    [InlineData("magic-casting", "outside-with-a-skill-that-waits-for-a-fire-spell", "Seraphic Shelter used · 240 Mana spent")]
    [InlineData("magic-casting-classes", "random-a-summon", "You summons Juvenile Bear with Wild Thesis: Summon - Juvenile Bear.")]
    [InlineData("magic-casting-classes", "random-a-summon-at-its-limit-is-left-out", "You uses Wild Thesis to cast Return to Form at random.", "You summons Juvenile Bear with Wild Thesis: Summon - Juvenile Bear.")]
    [InlineData("magic-casting-classes", "random-brings-one-creature-more", "You summons Juvenile Wolf 2 with Wild Thesis: Made Guest.")]
    [InlineData("magic-casting-summons", "after-they-are-healed-and-struck-by-spells", "Stone Giant restores 50 HP with Greater Heal.")]
    [InlineData("magic-casting-summons", "after-they-are-healed-and-struck-by-spells", "Sanctuary Hymn removes Dragonbreath - Erode from Stone Giant.")]
    [InlineData("magic-casting-uniques", "vulcanic-charge-the-ram-falls-on-the-way", "Enemy 1 attacks You: 1075 damage.", "Enemy 1 attacks Ally 1")]
    [InlineData("magic-casting-uniques", "vulcanic-charge-and-falls-at-the-first", "Ally 1 blocks the attack meant for You with Interpose.", "Vulcanic Charge deals")]
    public void ASceneShowsTheRuleItIsNamedFor(string module, string scene, string says, string? butNot = null)
    {
        var said = Cases(module).Single(one => one.Name == scene).Output.GetProperty("steps").EnumerateArray().SelectMany(step =>
            (step.TryGetProperty("log", out var log) ? log.EnumerateArray().Select(line => line.GetString()!) : [])
                .Concat(step.TryGetProperty("said", out var words) ? [words.GetString()!] : [])).ToList();
        Assert.Contains(says, said);
        if (butNot is not null)
            Assert.DoesNotContain(said, line => line.StartsWith(butNot, StringComparison.Ordinal));
    }

    [Fact]
    public void ABossStandsAtHisPhasesFloorThoughTheLogSaysHeIsDefeated()
    {
        var steps = Cases("magic-casting").Single(one => one.Name == "r-8-an-instant-death-at-a-phases-floor").Output.GetProperty("steps");
        Assert.Contains("Sudden Heart Attack instantly defeats Enemy 1.", steps[0].GetProperty("log").EnumerateArray().Select(line => line.GetString()));
        Assert.True(steps[0].GetProperty("fighters").GetProperty("enemy-1").GetProperty("hp").GetDouble() > 0);
    }

    /// <summary>The Kugelblitz's mark is gone before the marked one's turn; one that still stands makes the same spell half again as dear, until it ends.</summary>
    [Fact]
    public void AMarkMakesSpellsDearerOnlyWhileItStands()
    {
        var (_, input, output) = Cases("magic-casting").Single(one => one.Name == "cost-the-kugelblitzs-mark-ends-too-early");
        double Mana(JsonElement step, string who) => step.GetProperty("fighters").GetProperty(who).GetProperty("mana").GetDouble();
        var full = Mana(output.GetProperty("start"), "enemy-1");
        var casts = Steps(input, output).Where(one => Casts(one.Action)).Select(one => one.Step).ToList();
        Assert.Equal([full - 12, full - 18, full - 30], [Mana(casts[0], "enemy-1"), Mana(casts[1], "enemy-2"), Mana(casts[2], "enemy-2")]);
    }

    [Fact]
    public void AnArchivedSpellIsKeptBelowTheChanceAndUsedUpAtIt()
    {
        foreach (var scene in new[] { "archived-used-and-kept", "archived-by-a-companion-and-an-enemy" })
        {
            var (_, input, output) = Cases("magic-casting").Single(one => one.Name == scene);
            var uses = Steps(input, output).Where(one => one.Action.GetProperty("do").GetString() == "item").ToList();
            var kept = uses.FindIndex(one => one.Action.TryGetProperty("next", out var next) && next[1].GetDouble() < 0.15);
            Assert.Equal([true, true, false], uses.Skip(kept).Take(3).Select(one => Done(one.Step)));
        }
    }

    /// <summary>
    /// The old files behind a creature called by chance, or a class, are among the results' sources, so that OldGameReferenceTests
    /// notices when one of them changes.
    /// </summary>
    [Fact]
    public void EveryCreatureAndClassAResultRestsOnIsAmongItsSources()
    {
        foreach (var module in Casting.Append("magic-numbers"))
        {
            var known = OldGameReference.Load(module).Sources.Keys.Where(path => path.StartsWith("enemies/", StringComparison.Ordinal) || path.StartsWith("classes/", StringComparison.Ordinal))
                .Select(path => JsonNode.Parse(File.ReadAllText(Path.Combine(TestPaths.OldGame, path)))!.AsObject()).ToDictionary(one => (string)one["id"]!);
            var needed = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var (_, input, output) in Cases(module))
            {
                foreach (var side in new[] { "party", "enemies" })
                    if (input.TryGetProperty(side, out var fighters))
                        foreach (var fighter in fighters.EnumerateArray())
                        {
                            if (fighter.TryGetProperty("classes", out var classes))
                                needed.UnionWith(classes.EnumerateObject().Select(one => one.Name));
                            if (fighter.TryGetProperty("creature", out var creature))
                                needed.Add(creature.GetString()!);
                        }
                if (output.TryGetProperty("steps", out var steps))
                    foreach (var step in steps.EnumerateArray())
                        if (step.TryGetProperty("fighters", out var changed))
                            needed.UnionWith(changed.EnumerateObject().Where(one => one.Value.ValueKind == JsonValueKind.Object && one.Value.TryGetProperty("summonDefinitionId", out _))
                                .Select(one => one.Value.GetProperty("summonDefinitionId").GetString()!));
            }
            foreach (var creature in needed.Where(known.ContainsKey).ToList())
                if (known[creature]["classLevels"] is JsonObject classes)
                    needed.UnionWith(classes.Select(one => one.Key));
            Assert.True(needed.All(known.ContainsKey), $"{module} doesn't name the files of {string.Join(", ", needed.Where(id => !known.ContainsKey(id)))}");
        }
    }
}
