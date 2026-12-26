using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// A spell's numbers for one who casts it (<see cref="SpellNumbers"/>; GM7 step A7; Docs/Game/Magic.md, "One function for a spell's numbers"): the
/// old game's for its 388 spells and 120 casters (Reference/old-game/magic-numbers.json; Tools/OldGameOracle/modules/magic-numbers.cjs), as far as
/// their rules are there, the rework keeps them and the Mana was the exact number; the 904 powers of the approved drafts; the same numbers for the same person in a battle
/// and outside; and the rules by hand where no old case tells them apart.
/// </summary>
public partial class SpellNumbersTests
{
    // ---------- The old game's numbers ----------

    /// <summary>
    /// The cases whose numbers aren't the old ones, with why, and how many of the 388 powers and Mana costs are others. A step that brings a rule
    /// takes its cases off this list.
    /// </summary>
    static readonly IReadOnlyDictionary<string, (string Why, int Powers, int Costs)> Different = new Dictionary<string, (string, int, int)>
    {
        ["nothing"] = (LessThanNothing, 1, 0),
        ["race-dryad"] = (Dryad, 28, 0),
        ["class-aeromancer"] = (Class, 43, 32),
        ["class-archivist"] = (Class, 46, 0),
        ["class-avatar"] = (Class, 163, 191),
        ["class-cardinal-priest"] = (Class, 193, 0),
        ["class-cultist"] = (Class, 327, 28),
        ["class-great-mage"] = (Class, 331, 386),
        ["class-mage"] = (Class, 185, 97),
        ["class-sharmat"] = (Class, 331, 0),
        ["class-spellcaster"] = (Class, 327, 0),
        ["class-stormcaller"] = (Class, 54, 64),
        ["class-wise-man"] = (Class, 185, 386),
        ["skill-mana-overload"] = (Class, 332, 385),
        ["skill-magnum-opus"] = (Class, 332, 386),
        ["skill-lucid-change"] = (Class, 332, 386),
        ["skill-eye-of-the-storm"] = (Class, 43, 32),
        ["skill-avatar-state"] = (Class, 163, 191),
        ["skill-summon-ritual"] = (Class, 327, 28),
        ["skill-quickened-spell"] = (Class, 327, 0),
        ["r-14-cultist-with-a-wand-of-another-element"] = (Class, 329, 28),
        ["r-14-the-class-without-the-wand"] = (Class, 327, 28),
        ["cultist-with-a-staff-of-the-guild"] = (Class, 329, 28),
        ["wands-hundred-percent"] = (Class, 332, 362),
        ["random-3"] = (Dryad, 28, 0),
        ["random-12"] = (Class, 30, 0),
        ["random-16"] = (Class, 36, 31),
        ["random-18"] = (Class, 105, 383),
        ["random-25"] = (Class, 29, 0),
        ["random-37"] = (Dryad, 28, 0),
        ["battle-a-streak-of-three"] = (Streak, 1, 1),
        ["battle-a-penalty"] = (NextSpell, 332, 0),
        ["battle-storm-charges"] = (Class, 332, 64),
        ["battle-cardinal-priest-alone"] = (Class, 26, 386),
        ["battle-wise-man-and-cardinal-priest"] = (Class, 0, 386),
        ["battle-the-companion-pays-less-too"] = (Class, 0, 386),
        ["battle-r-11-soldier-first-turn"] = (Shown, 328, 0),
        ["battle-r-11-soldier-fifth-turn"] = (Shown, 331, 0),
        ["battle-r-11-an-ally-who-makes-it-faster"] = (Shown, 50, 0),
    };

    const string LessThanNothing = "a power below 0 is 0 (GM7 step A7): the old one was no blow either",
        Dryad = "the old game never read that a Dryad's Nature spells are 20 % stronger; its passive says so",
        Class = "a class's part: A20, its attributes GM8", Streak = "the same spell again and again: A8", NextSpell = "what the next spell loses: A10",
        Shown = "the attributes the battle shows (R 11, GM5-5); the old spells took the sheet's";

    /// <summary>
    /// The casters who pay more for some spells than in the old game because the exact number counts (GM7-52, the user: "Use exact Mana costs"), and for how many of the 388: each costs exactly
    /// 1 Mana more. The old game rounded down what the machine's binary shares had left a hair below the whole number: 25 Mana with 80 % off were 4 to a Dragon.
    /// </summary>
    static readonly IReadOnlyDictionary<string, int> OneManaMore = new Dictionary<string, int>
    {
        ["race-dragon"] = 6,
        ["forged-hand-spell-power-percent-element+hand-spell-cost-percent+hand-spell-cost-percent-support+hand-spell-cost-percent-element+hand-spell-power-percent-damage+hand-spell-cost-percent-damage"] = 1,
        ["a-wand-in-each-hand"] = 18,
        ["masterwork-hellish-rebuke"] = 5,
        ["masterwork-golden-apex"] = 5,
        ["masterwork-staff-of-the-guild"] = 5,
        ["masterwork-plasma-blade"] = 7,
        ["masterwork-lament"] = 3,
        ["r-14-cultist-with-a-wand-of-another-element"] = 5,
        ["r-14-the-wand-without-the-class"] = 5,
        ["cultist-with-a-staff-of-the-guild"] = 5,
        ["random-1"] = 7,
        ["random-4"] = 3,
        ["random-6"] = 1,
        ["random-9"] = 1,
        ["random-12"] = 7,
        ["random-13"] = 4,
        ["random-19"] = 2,
        ["random-20"] = 2,
        ["random-21"] = 1,
        ["random-23"] = 2,
        ["random-28"] = 4,
        ["random-30"] = 6,
        ["random-31"] = 15,
        ["random-32"] = 1,
        ["random-35"] = 7,
        ["random-40"] = 6,
        ["battle-all-but-ice"] = 26,
    };

    /// <summary>The Mana as the old game worked it out: rounded down as the machine had it.</summary>
    static double OldMana(Spell spell, SpellCaster caster) =>
        Math.Floor(Math.Max(0, Math.Floor((spell.Mana - caster.CostFlat(spell)) * (1 - caster.CostPercent(spell) / 100))) * (1 - SpellPercent.Sum(caster.BattleCost, spell) / 100));

    /// <summary>An old spell as far as its numbers go. All of them round down, as the old game did.</summary>
    static Spell Old(JsonElement spell)
    {
        double Number(JsonElement parent, string name) => parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
        string Text(JsonElement parent, string name) => parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";
        var (first, second) = (spell.GetProperty("primary"), spell.GetProperty("secondary"));
        return new()
        {
            Name = Text(spell, "name"), Element = Text(spell, "element"), Tier = (int)Number(spell, "tier"), InCatalogue = false,
            Kind = Text(spell, "type") == "Damage" ? Spell.Damage : spell.GetProperty("effects").EnumerateArray().Any(effect => Text(effect, "type") == "summon-friendly") ? Spell.Summon : Spell.Support,
            Mana = (int)Number(spell, "manaCost"), ActionPoints = Number(spell, "actionPoints") is > 0 and var points ? (int)points : 3,
            Power = new() { Base = Number(spell, "basePower"), Primary = Text(first, "stat"), PrimaryRatio = Number(first, "multiplier"), Secondary = Text(second, "stat"), SecondaryRatio = Number(second, "multiplier") },
        };
    }

    static IReadOnlyList<Spell> OldOnes => LazyOld.Value;
    static readonly Lazy<IReadOnlyList<Spell>> LazyOld = new(() => [.. OldSpells.All.Values.Select(Old)]);

    static SheetContext Sheets => OldScenes.Rules.Sheets;

    /// <summary>A scene's effects in the port's terms: one of two elements is two of one; what the next spell loses isn't there yet (A10).</summary>
    static JsonElement InTheirTerms(JsonElement scene)
    {
        var form = JsonNode.Parse(scene.GetRawText())!.AsObject();
        foreach (var fighter in form["party"]!.AsArray().Concat(form["enemies"]!.AsArray()).Select(one => one!.AsObject()))
            if (fighter["effects"] is JsonArray effects)
                fighter["effects"] = new JsonArray([.. effects.Select(one => one!.AsObject()).Where(one => one["type"]!.GetValue<string>() != "next-spell-penalty").SelectMany(one =>
                    one["elements"] is JsonArray elements ? elements.Select(element => With(one, "element", element!.GetValue<string>())) : [one.DeepClone().AsObject()])]);
        return JsonSerializer.SerializeToElement(form);

        static JsonObject With(JsonObject one, string name, string value)
        {
            var other = one.DeepClone().AsObject();
            other[name] = value;
            return other;
        }
    }

    static SpellCaster CasterOf(JsonElement scene)
    {
        if (scene.TryGetProperty("outside", out _))
            return SpellCaster.Of(OldScenes.Sheet(scene.GetProperty("party")[0]), Sheets, OldScenes.Rules.Items);
        var battle = OldScenes.Start(InTheirTerms(scene), () => 0.5, OldScenes.RulesWith(scene, [])).Battle;
        foreach (var action in scene.GetProperty("actions").EnumerateArray())
        {
            Assert.Equal("until", action.GetProperty("do").GetString());
            do
                battle.EndTurn();
            while (battle.Current!.Id != action.GetProperty("who").GetString());
        }
        return battle.CasterOf(battle.Find(scene.GetProperty("who").GetString()!)!);
    }

    [Fact]
    public void TheNumbersAreTheOldGames()
    {
        var cases = OldGameReference.Load("magic-numbers").Cases;
        Assert.Equal(OldSpells.All.Keys, cases[0].Output.EnumerateArray().Select(id => id.GetString()!));
        var (wrong, found, more) = (new List<string>(), new Dictionary<string, (string Why, int Powers, int Costs)>(), new Dictionary<string, int>());
        foreach (var (scene, output) in cases.Skip(1))
        {
            var (name, caster) = (scene.GetProperty("name").GetString()!, CasterOf(scene));
            // In a battle a spell grows with the attributes the battle shows (R 11).
            if (output.TryGetProperty("attributes", out var shown))
                Assert.All(AttributeKeys.All, key => Assert.Equal((name, key, OldGameReference.Number(shown.GetProperty(key))), (name, key, caster.Attributes[key])));
            var (powers, costs) = (0, 0);
            for (var i = 0; i < OldOnes.Count; i++)
            {
                var (spell, numbers) = (OldOnes[i], SpellNumbers.Of(OldOnes[i], caster));
                double Expected(string of) => OldGameReference.Number(output.GetProperty(of)[i]);
                // Outside a battle the old game kept what the sheet's percentages leave behind the point, and its texts rounded it down.
                powers += numbers.Power == Math.Floor(Expected("power")) ? 0 : 1;
                // The old number, or the one it was a hair below.
                var hair = numbers.Mana == Expected("mana") + 1 && OldMana(spell, caster) == Expected("mana");
                if (hair)
                    more[name] = more.GetValueOrDefault(name) + 1;
                var paid = hair || numbers.Mana == Expected("mana");
                costs += paid ? 0 : 1;
                if ((numbers.Power != Math.Floor(Expected("power")) || !paid) && !Different.ContainsKey(name) && wrong.Count < 40)
                    wrong.Add($"{name}: {spell.Name} {numbers.Power} for {numbers.Mana}, the old game {Expected("power")} for {Expected("mana")}");
            }
            if ((powers, costs) != (0, 0))
                found.Add(name, (Different.GetValueOrDefault(name).Why ?? "", powers, costs));
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong) + "\n" + string.Join("\n", found.Select(one => $"[\"{one.Key}\"] = (\"{one.Value.Why}\", {one.Value.Powers}, {one.Value.Costs}),")));
        Assert.Equal(Different.OrderBy(one => one.Key), found.OrderBy(one => one.Key));
        Assert.Equal(OneManaMore.OrderBy(one => one.Key), more.OrderBy(one => one.Key));
        // The six of the Dragon's own.
        var dragon = CasterOf(cases.Skip(1).Single(one => one.Input.GetProperty("name").GetString() == "race-dragon").Input);
        Assert.Equal([("Dragonbreath - Erode", 5), ("Dragonbreath - Aether Storm", 15), ("Dragonbreath - Dawnfire", 16), ("Dragonbreath - Worldfire", 34), ("Dragonbreath - Sky Rupture", 34), ("Dragonbreath - Storm of Ages", 48)],
            OldOnes.Where(spell => SpellNumbers.Of(spell, dragon).Mana != OldMana(spell, dragon)).Select(spell => (spell.Name, SpellNumbers.Of(spell, dragon).Mana)));
        Assert.Equal((120, 388), (cases.Count - 1, OldOnes.Count));
    }

    // ---------- The approved powers ----------

    /// <summary>
    /// The 904 values of [X] in the approved tables, at the level a spell's tier is learned at and at Level 100. The tables' caster has 10 of every attribute at Level 1
    /// and one more a level; of the 5 points a level half goes to the first attribute, a quarter each to Mind and to the other of Intelligence and Wisdom.
    /// </summary>
    [Fact]
    public void TheApprovedPowersComeOut()
    {
        var values = 0;
        var folder = Path.Combine(RaceOracle.Engine, "Docs", "Port-Tasks", "12_Spell_Rework");
        foreach (var path in new[] { "Batch", "New" }.SelectMany(kind => Directory.GetFiles(folder, kind + "-*.md")))
        {
            var element = Path.GetFileNameWithoutExtension(path).Split('-')[2].ToLowerInvariant();
            foreach (var section in File.ReadAllText(path).ReplaceLineEndings("\n").Split("\n### ")[1..])
            {
                string? Line(string label) => section.Split('\n').SingleOrDefault(line => line.StartsWith($"- **{label}", StringComparison.Ordinal));
                var (name, table) = (section[..section.IndexOf(": Tier ", StringComparison.Ordinal)], Line("[X]"));
                var rule = PowerInDraft().Match((Line("Reworked:** ") ?? Line("The spell:** "))!);
                Assert.Equal((name, table is not null), (name, rule.Success));
                if (table is null)
                    continue;
                double Part(string group) => rule.Groups[group].Success ? double.Parse(rule.Groups[group].Value, CultureInfo.InvariantCulture) : 0;
                string Attribute(string group) => rule.Groups[group].Success ? AttributeKeys.All.Single(key => key.StartsWith(rule.Groups[group].Value, StringComparison.OrdinalIgnoreCase)) : "";
                var spell = new Spell
                {
                    Name = name, Element = element,
                    Power = new() { Base = Part("base"), Primary = Attribute("first"), PrimaryRatio = Part("firstShare"), Secondary = Attribute("second"), SecondaryRatio = Part("secondShare") },
                };
                var wise = element is "water" or "wind" or "holy" or "nature" or "death" || name is "Cauterize" or "Wings of the Phoenix";
                foreach (Match value in ValueInDraft().Matches(table))
                {
                    var level = int.Parse(value.Groups["level"].Value, CultureInfo.InvariantCulture);
                    double all = 9 + level, half = all + Math.Floor(5 * (level - 1) / 2.0 + 0.5), quarter = all + Math.Floor(5 * (level - 1) / 4.0 + 0.5);
                    var caster = new SpellCaster { Attributes = new(all, all, quarter, all, wise ? quarter : half, wise ? half : quarter, all, all) };
                    Assert.Equal((name, level, double.Parse(value.Groups["value"].Value, NumberStyles.AllowThousands, CultureInfo.InvariantCulture)), (name, level, SpellNumbers.Of(spell, caster).Power));
                    values++;
                }
            }
        }
        Assert.Equal(904, values);
    }

    [GeneratedRegex(@"power (?<base>\d+)( \+ (?<first>\w+) ×(?<firstShare>[\d.]+))?( \+ (?<second>\w+) ×(?<secondShare>[\d.]+))?")]
    private static partial Regex PowerInDraft();

    // "Level 1: 13 → 9" of a reworked spell, "Level 1: 9" of a new one.
    [GeneratedRegex(@"Level (?<level>\d+): (\S+ → )?(?<value>[\d,]*\d)")]
    private static partial Regex ValueInDraft();

    // ---------- One person, in a battle and outside ----------

    static Fighter One(string id, BattleSide side, ActorSheet sheet) => new(id, id, side, ActorRules.Settle(sheet with { Hp = int.MaxValue, Mana = int.MaxValue }, Sheets));

    static ActorSheet Sheet(int each = 100, ActorEquipment? worn = null, string race = "human", int speed = 100) => new()
    {
        Race = race, Level = 40, Attributes = AttributeSet.From(key => key == AttributeKeys.Speed ? speed : key == AttributeKeys.Vitality ? 600 : each),
        Gear = new() { Equipment = worn ?? new(), Items = [.. worn is null ? [] : EquipmentSlots.All.Select(slot => worn[slot]).OfType<string>().Distinct()] },
    };

    [Fact]
    public void WithNothingOnItAFighterCastsAsItsSheetDoes()
    {
        KnownSpell known = new() { Ranks = new Dictionary<string, int> { [Spell.AugmentPower] = 3, [Spell.AugmentMana] = 2 } };
        // Against one with few HP: a Lamia is stronger against one who has more than she does.
        var small = One("foe", BattleSide.Enemies, new() { Race = "human", Level = 1 });
        var people = 0;
        foreach (var (scene, _) in OldGameReference.Load("magic-numbers").Cases.Skip(1).Where(one => one.Input.TryGetProperty("outside", out _)))
        {
            var hero = One("hero", BattleSide.Party, OldScenes.Sheet(scene.GetProperty("party")[0]));
            var (book, fight) = (SpellCaster.Of(hero.Sheet, Sheets, OldScenes.Rules.Items), new Battle(OldScenes.Rules, [hero, small]).CasterOf(hero));
            foreach (var spell in OldOnes.Select(spell => spell with { Augments = Spell.AllAugments }))
                foreach (var bought in new[] { null, known })
                {
                    var (read, cast) = (SpellNumbers.Of(spell, book, bought), SpellNumbers.Of(spell, fight, bought));
                    Assert.Equal((scene.GetProperty("name").GetString(), spell.Name, read.Power, read.Mana), (scene.GetProperty("name").GetString(), spell.Name, cast.Power, cast.Mana));
                }
            people++;
        }
        Assert.Equal(99, people);
    }

    // ---------- The rules by hand ----------

    /// <summary>A spell of 100 power and 100 Mana, one the catalogue shows.</summary>
    static Spell Hundred { get; } = new() { Name = "Hundred Fires", Element = "fire", Tier = 5, Kind = Spell.Damage, Mana = 100, ActionPoints = 3, Power = new() { Base = 100 }, Augments = Spell.AllAugments };

    static AttributeValues Nothing => AttributeValues.Zero;

    static SpellPercent Every(double amount) => new(amount, SpellScope.All);

    static (double Power, int Mana) Of(SpellCaster caster, int power = 0, int mana = 0, Spell? spell = null)
    {
        var numbers = SpellNumbers.Of(spell ?? Hundred, caster, new() { Ranks = new Dictionary<string, int> { [Spell.AugmentPower] = power, [Spell.AugmentMana] = mana } });
        return (numbers.Power, numbers.Mana);
    }

    [Fact]
    public void PercentagesAreAddedUpAndTheRanksAndTheBattleComeAfterThem()
    {
        var plain = new SpellCaster { Attributes = Nothing };
        Assert.Equal((100, 100), Of(plain));
        Assert.Equal(3, SpellNumbers.Of(Hundred, plain).ActionPoints);
        // Percentages of the sheet add up; ranks are a factor on what they leave.
        var geared = plain with { GearPower = [Every(20), Every(30)], GearCost = [Every(10), Every(10)] };
        Assert.Equal((150, 80), Of(geared));
        Assert.Equal((195, 60), Of(geared, 5, 5));
        // So is what the battle adds, added up among itself, and a skill's factor after it.
        var fighting = geared with { BattlePower = [Every(40), Every(60)], BattleCost = [Every(25), Every(25)] };
        Assert.Equal((390, 30), Of(fighting, 5, 5));
        Assert.Equal((585, 30), Of(fighting with { BattleFactor = 1.5 }, 5, 5));
        // A class's factor on the cost comes with the sheet's percentages, not after what the battle takes off.
        Assert.Equal((100, 24), Of(plain with { CostFactor = 0.335, BattleCost = [Every(25)] }));
        // A spell without a power has none, whatever raises it.
        Assert.Equal((0, 100), Of(plain with { GearPower = [Every(50)] }, spell: Hundred with { Power = null }));
    }

    [Fact]
    public void WhatAnArtifactAddsComesBeforeThePercentages()
    {
        var caster = new SpellCaster { Attributes = Nothing, Artifacts = new() { SpellPowerFlat = 20, SpellPowerPercent = 10, SpellCostFlat = 5, SpellCostPercent = 20 }, GearPower = [Every(40)], GearCost = [Every(30)] };
        Assert.Equal((180, 47), Of(caster));

        // Those for some spells.
        ItemArtifact ring = new()
        {
            Effects =
            [
                new SpellPowerFlat { Amount = 20, Element = "fire" }, new SpellPowerFlat { Amount = 1000, MaxTier = 4 }, new SpellPowerPercent { Amount = 10, MaxTier = 5 }, new SpellPowerPercent { Amount = 1000, Categories = ["support"] },
                new SpellCostFlat { Amount = 5, MaxTier = 5 }, new SpellCostFlat { Amount = 1000, MaxTier = 4 }, new SpellCostPercent { Amount = 20, MinTier = 5 }, new SpellCostPercent { Amount = 1000, SummonOnly = true },
                new SpellPowerPercent { Amount = 40 }, new SpellCostPercent { Amount = 30 },
            ],
        };
        Assert.Equal((180, 47), Of(new() { Attributes = Nothing, Artifacts = ArtifactFold.Of([ring]) }));
    }

    /// <summary>
    /// A worn artifact's percentages are for the spells its file says: each limit is asked, a mod's by the name, the lowest tier, the kind or an element left out too (the old loader
    /// knew an element and a highest tier only, and dropped the others).
    /// </summary>
    [Fact]
    public void AWornArtifactIsForTheSpellsItsFileSays()
    {
        const string Ring = "artifact-ring-of-limits-artifact";
        // Each limit adds an amount of its own: the numbers of a spell of 1 power for 1 Mana say which of them let it through.
        ItemArtifact ring = new()
        {
            Name = "Ring of Limits", PriceSilver = 1, Description = "A ring.", Order = 99999,
            Effects =
            [
                new SpellPowerPercent { Amount = 100, Element = " Fire " }, new SpellPowerPercent { Amount = 200, MaxTier = 5 }, new SpellPowerPercent { Amount = 400, Categories = ["damage"] },
                new SpellPowerPercent { Amount = 800, ExcludeElement = " Fire " },
                new SpellCostPercent { Amount = -100, Element = " Fire " }, new SpellCostPercent { Amount = -200, NamePrefix = "HUNDRED" }, new SpellCostPercent { Amount = -400, MinTier = 5 },
                new SpellCostPercent { Amount = -800, MaxTier = 5 }, new SpellCostPercent { Amount = -1600, SummonOnly = true }, new SpellCostPercent { Amount = -3200, Categories = ["damage"] },
                new SpellCostPercent { Amount = -6400, ExcludeElement = " Fire " },
            ],
        };
        Assert.Empty(RecordChecks.Check(ring));
        using var mod = new ScratchFolder();
        Directory.CreateDirectory(mod[ItemNames.ArtifactsFolder]);
        File.WriteAllBytes(mod[$"{ItemNames.ArtifactsFolder}/{Ring}.json"], RecordSerializer.ToJsonUtf8(typeof(ItemArtifact), ring));
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Mount.Folder(mod.Root)]);
        var items = ItemRules.Load(data);
        var sheet = Sheet(worn: new() { Artifact1 = Ring });
        var caster = SpellCaster.Of(sheet, items.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces)), items);

        var one = Hundred with { Mana = 1, Power = new() { Base = 1 } };
        Assert.Equal((1 + 1 + 2 + 4, 1 + 1 + 2 + 4 + 8 + 32), Of(caster, spell: one));
        Assert.Equal((1 + 1 + 2 + 4, 1 + 1 + 2 + 8 + 32), Of(caster, spell: one with { Tier = 4 }));
        Assert.Equal((1 + 1, 1 + 1 + 4 + 16), Of(caster, spell: one with { Name = "A Hundred Fires", Tier = 6, Kind = Spell.Summon }));
        Assert.Equal((1 + 2 + 8, 1 + 2 + 4 + 8 + 64), Of(caster, spell: one with { Element = "ice", Kind = Spell.Support }));
        // What can't be a limit is said, as the element and the highest tier are.
        Assert.Equal([$"\"fyre\" isn't a spell element: {string.Join(", ", ItemNames.SpellElements)} (at $.effects[0].excludeElement)", $"\"fyre\" isn't a spell element: {string.Join(", ", ItemNames.SpellElements)} (at $.effects[1].excludeElement)",
            "the lowest tier is a whole number from 1 to 10, not 11 (at $.effects[2].minTier)", "the lowest tier is a whole number from 1 to 10, not 1.5 (at $.effects[3].minTier)"],
            RecordChecks.Check(ring with
            {
                Effects =
                [
                    new SpellPowerPercent { Amount = 1, ExcludeElement = "fyre" }, new SpellCostPercent { Amount = 1, ExcludeElement = "fyre" }, new SpellCostPercent { Amount = 1, MinTier = 11 },
                    new SpellCostPercent { Amount = 1, MinTier = 1.5 }, new SpellCostPercent { Amount = 1, MinTier = 10 },
                ],
            }).Select(problem => problem.ToString()));
    }

    [Fact]
    public void ThePowerIsRoundedOnceAtTheEndAndTheCostTwiceDown()
    {
        var plain = new SpellCaster { Attributes = Nothing };
        double Worth(double power, SpellCaster? caster = null, bool kept = false) => Of(caster ?? plain, spell: Hundred with { Power = new() { Base = power }, InCatalogue = !kept }).Power;
        // To the nearest, a half to the even one; the seven kept from the old game down.
        Assert.Equal([0, 2, 2, 3, 3, 4], new[] { 0.5, 1.5, 2.5, 2.51, 3.49, 3.5 }.Select(power => Worth(power)));
        Assert.Equal([0, 1, 2, 2, 3, 3], new[] { 0.5, 1.5, 2.5, 2.51, 3.49, 3.5 }.Select(power => Worth(power, kept: true)));
        // 0.575 × 100 is a hair less than 57.5 to the machine, and still a half.
        Assert.Equal(58, Of(new() { Attributes = new(100, 0, 0, 0, 0, 0, 0, 0) }, spell: Hundred with { Power = new() { Primary = "strength", PrimaryRatio = 0.575 } }).Power);
        // Once: 10.4 with 40 % more is 14.56, not 10 with 40 % more.
        Assert.Equal(15, Worth(10.4, plain with { BattlePower = [Every(40)] }));
        // The cost: 99 with 10 % off is 89, and half of that 44.
        Assert.Equal(44, Of(plain with { GearCost = [Every(10)], BattleCost = [Every(50)] }, spell: Hundred with { Mana = 99 }).Mana);
        // 25 with 80 % off is a hair less than 5 to the machine, and 5 all the same (GM7-52): the old game's Dragon paid 4 for Erode. So for every percentage that makes a cost lower or higher, from the
        // sheet, from the battle, or both, and for the ranks: the exact number, rounded down.
        Assert.Equal(5, Of(plain with { GearCost = [Every(80)] }, spell: Hundred with { Mana = 25 }).Mana);
        foreach (var mana in Enumerable.Range(0, 301))
        {
            var spell = Hundred with { Mana = mana };
            for (var bought = 0; bought <= 5; bought++)
                Assert.Equal((mana, bought, mana * (100 - 5 * bought) / 100), (mana, bought, Of(plain, mana: bought, spell: spell).Mana));
            for (var off = -100; off <= 100; off++)
            {
                Assert.Equal((mana, off, mana * (100 - off) / 100), (mana, off, Of(plain with { GearCost = [Every(off)] }, spell: spell).Mana));
                Assert.Equal((mana, off, mana * (100 - off) / 100), (mana, off, Of(plain with { BattleCost = [Every(off)] }, spell: spell).Mana));
                Assert.Equal((mana, off, mana * (100 - off) * 85 / 10000 * 70 / 100), (mana, off, Of(plain with { GearCost = [Every(off)], BattleCost = [Every(30)] }, mana: 3, spell: spell).Mana));
            }
        }
        // A cost that is really below a whole number is rounded down as before.
        Assert.Equal(4, Of(plain with { GearCost = [Every(80.001)] }, spell: Hundred with { Mana = 25 }).Mana);
        // Neither is ever below 0, and a spell can't cost more than a number holds.
        Assert.Equal((0, 0), Of(plain with { GearPower = [Every(-130)], GearCost = [Every(130)] }));
        Assert.Equal((0, 0), Of(plain with { BattlePower = [Every(-130)], BattleCost = [Every(130)] }));
        Assert.Equal(int.MaxValue, Of(plain with { BattleCost = [Every(-1000)] }, spell: Hundred with { Mana = int.MaxValue }).Mana);
    }

    /// <summary>Which spells a percentage is for: each limit, at a spell it leaves and at one it doesn't; one that isn't set asks nothing.</summary>
    [Fact]
    public void EachLimitIsAsked()
    {
        (SpellScope Scope, Spell In, Spell Out)[] limits =
        [
            (SpellScope.Of(new SpellPowerPercent { Element = "Fire" }), Hundred, Hundred with { Element = "ice" }),
            (SpellScope.Of(new SpellPowerPercent { ExcludeElement = "Fire" }), Hundred with { Element = "ice" }, Hundred),
            (SpellScope.Of(new SpellPowerPercent { MaxTier = 5 }), Hundred, Hundred with { Tier = 6 }),
            (SpellScope.Of(new SpellPowerPercent { Categories = ["damage", "support"] }), Hundred, Hundred with { Kind = Spell.Summon }),
            (SpellScope.Of(new SpellCostPercent { Element = "Fire" }), Hundred, Hundred with { Element = "ice" }),
            (SpellScope.Of(new SpellCostPercent { ExcludeElement = "Fire" }), Hundred with { Element = "ice" }, Hundred),
            (SpellScope.Of(new SpellCostPercent { NamePrefix = "HUNDRED" }), Hundred, Hundred with { Name = "A Hundred Fires" }),
            (SpellScope.Of(new SpellCostPercent { MinTier = 5 }), Hundred, Hundred with { Tier = 4 }),
            (SpellScope.Of(new SpellCostPercent { MaxTier = 5 }), Hundred, Hundred with { Tier = 6 }),
            (SpellScope.Of(new SpellCostPercent { SummonOnly = true }), Hundred with { Kind = Spell.Summon }, Hundred),
            (SpellScope.Of(new SpellCostPercent { Categories = ["damage"] }), Hundred, Hundred with { Kind = Spell.Support }),
        ];
        foreach (var (scope, inside, outside) in limits)
        {
            Assert.True(scope.Has(inside), scope.ToString());
            Assert.False(scope.Has(outside), scope.ToString());
            Assert.NotEqual(SpellScope.All, scope);
        }
        Assert.Equal(limits.Length, limits.Select(limit => limit.Scope).Distinct().Count() + 3);
        foreach (var spell in OldOnes)
            Assert.True(SpellScope.All.Has(spell) && SpellScope.Of(new SpellPowerPercent { Element = "all" }).Has(spell) && SpellScope.Of(new SpellCostPercent { ExcludeElement = "all" }).Has(spell));
        // An element is the same word in any case and with spaces around it, "all" too; a name that begins with it is a name.
        Assert.All(["fire", "Fire", " FIRE "], word => Assert.Equal(new() { Element = "fire", ExcludeElement = "fire" }, SpellScope.Of(new SpellCostPercent { Element = word, ExcludeElement = word })));
        Assert.Equal(SpellScope.All, SpellScope.Of(new SpellPowerPercent { Element = "All", ExcludeElement = " ALL " }));
        Assert.False(SpellScope.Of(new SpellCostPercent { NamePrefix = "all" }).Has(Hundred));
        // What race, gear and battle give is added up only where it is for the spell.
        var ice = new SpellScope { Element = "ice" };
        var caster = new SpellCaster
        {
            Attributes = Nothing, GearPower = [Every(10), new(1000, ice)], GearCost = [Every(10), new(1000, ice)], BattlePower = [new(1000, ice)], BattleCost = [new(1000, ice)],
            Race = new() { SpellPowerPercents = [Every(10), new(1000, ice)], SpellCostPercent = 10, SpellCostPercentModifiers = [new(5, new() { NamePrefix = "hundred" }), new(1000, ice)] },
        };
        Assert.Equal((120, 75), Of(caster));
    }

    // ---------- What a battle adds ----------

    [Fact]
    public void WhatLastsOnTheCasterTheWeatherAndAFocusCount()
    {
        // The hero, with a fire draught, a mark and something for ice on it, and the foe, with nothing.
        (SpellCaster Hero, SpellCaster Foe) With(WeatherInBattle? does = null, params Effect[] skill)
        {
            var (hero, foe) = (One("hero", BattleSide.Party, Sheet(speed: 200)), One("foe", BattleSide.Enemies, Sheet()));
            var rules = new BattleRules(OldScenes.Rules.Items, SheetContext.Plain.WithRaces(SheetCases.ShippedRaces)) { Classes = sheet => ReferenceEquals(sheet, hero.Sheet) ? ClassScenes.Kit(skill) : new() };
            var battle = new Battle(rules, [hero, foe], () => 0.5, does is null ? null : new("made-up", "Made Up", does));
            hero.Effects = [new("fire", "Fire", new BattleEffect.SpellPowerPercent(50, "fire")), new("mark", "Mark", new BattleEffect.SpellCostPercent(-20)), new("ice", "Ice", new BattleEffect.SpellPowerPercent(70, "ice"))];
            return (battle.CasterOf(hero), battle.CasterOf(foe));
        }

        var (caster, other) = With();
        Assert.Equal((150, 120), Of(caster));
        Assert.Equal((170, 120), Of(caster, spell: Hundred with { Element = "ice" }));
        // Nobody else has them; everybody has the weather.
        Assert.Equal((100, 100), Of(other));
        (caster, other) = With(new() { Effects = [new SpellPowerPercent { Element = "fire", Amount = 10 }, new SpellCostPercent { MinTier = 5, Amount = 30 }] });
        Assert.Equal((160, 90), Of(caster));
        Assert.Equal((110, 70), Of(other));
        Assert.Equal((110, 100), Of(other, spell: Hundred with { Tier = 4 }));
        // Ki Focus: everything twice as strong, after all that.
        (caster, other) = With(null, new OffensePowerPercent { Amount = 100 });
        Assert.Equal((300, 120), Of(caster));
        Assert.Equal((100, 100), Of(other));
    }

    /// <summary>
    /// The Kugelblitz: "their next turn's spells cost 50 % more Mana". The old game's mark was gone as that turn began, so nobody ever paid for it (magic-battle.json,
    /// <c>cost-the-kugelblitzs-mark-ends-too-early</c>); the port counts whole turns (GM5-16), and the marked one pays all through it.
    /// </summary>
    [Fact]
    public void WhoIsMarkedByTheKugelblitzPaysAllItsNextTurn()
    {
        const string Kugelblitz = "weapon-masterwork-kugelblitz-40-ctmyt-abrei-hmsth-s1";
        var (hero, foe) = (One("hero", BattleSide.Party, Sheet(worn: new() { PrimaryHand = Kugelblitz }, speed: 101)), One("foe", BattleSide.Enemies, Sheet()));
        // Every blow hits.
        var battle = new Battle(OldScenes.Rules, [hero, foe], () => 0);
        battle.Start();
        int Cost() => Of(battle.CasterOf(foe)).Mana;
        Assert.Equal((hero, 100), (battle.Current, Cost()));
        battle.Attack(foe);
        Assert.Equal(150, Cost());
        battle.EndTurn();
        Assert.Equal((foe, 150), (battle.Current, Cost()));
        // It is over as its turn after that begins.
        battle.EndTurn();
        battle.EndTurn();
        Assert.Equal((foe, 100), (battle.Current, Cost()));
        // Its power is as it was, and whoever struck pays as before.
        Assert.Equal((100, 100), Of(battle.CasterOf(hero)));
    }
}
