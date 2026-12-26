using System.Globalization;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The spells made anew that have their parts and their text (GM7 step A5; Docs/Game/Magic.md, "How it works", step A5) are what the user approved: each number of a draft's rule line is in the
/// record and in the text, no number of the record is from elsewhere, who gets a status, how likely, how often and for how long is what the survey of the drafts found, and the text with its numbers in it is the
/// approved one, letter by letter. All of it is read here by code of its own (<see cref="SpellDrafts"/>), not by the script that wrote the records (<c>Tools/Spells/</c>). What isn't so stands in a list with its
/// reason, and the lists are exact: an entry that isn't needed any more fails too.
/// </summary>
public partial class SpellPartsTests
{
    /// <summary>The drafts whose spells have their parts, with those.</summary>
    static readonly IReadOnlyList<(SpellDrafts.Draft Draft, Spell Spell)> Whole = [.. from draft in SpellDrafts.All
        join made in SpellDrafts.Made on draft.Name equals made.Value.Name
        where !SpellDrafts.Heads.ContainsKey(made.Key)
        select (draft, made.Value)];

    /// <summary>The approved texts that changed, as they read now: those that had to, to stay true, which the user approves as one list, and those an answer added to.</summary>
    static readonly IReadOnlyDictionary<string, string> Changed = new Dictionary<string, string>
    {
        // Ranks of Effect strength raise both shares, and "half" couldn't follow them.
        ["Mana Fracture"] = "Fracture one enemy's Mana flow for [X] Basic damage; it loses Mana equal to 50% of the damage.",
        ["Spellward Dome"] = "Raise a dome of wards over the party: for 3 turns, the next enemy spell aimed at each of them deals 50% less damage.",
        // They say what they cost, like every other spell that doesn't cost 3 (GM7-47, answered 2026-12-26).
        ["Overcharge Cannon"] = "Pour your whole turn into a mighty shot of Mana that deals [X] Basic damage. This spell costs 5 AP.",
        ["Manastrike"] = "Charge your weapon with Mana: your next attack deals [X] more Basic damage, with a 50% chance to Expose the target for 2 turns. This spell costs 2 AP.",
        ["Arcane Intercept"] = "Set a Mana intercept on yourself or an ally: the next enemy spell aimed at them within 3 turns deals 50% less. This spell costs 2 AP.",
    };

    /// <summary>A number as a line or a record has it. The unit: "%", "turns", "stacks", "AP", "word" for a word alone, or nothing (points, attacks, bolts).</summary>
    sealed record Number(double Value, string Unit)
    {
        /// <summary>Whether both say the same. A word alone may be a share ("half" is 50%, "twice" 200%) or a count ("twice" is 2 stacks), but never turns.</summary>
        public bool Says(Number other) => Unit == other.Unit ? Value == other.Value : Unit == "word" ? IsMeantBy(other) : other.Unit == "word" && other.IsMeantBy(this);

        bool IsMeantBy(Number number) => number.Unit == "%" ? Math.Round(Value * 100, 6) == number.Value : number.Unit is "" or "stacks" && Value == number.Value;

        public override string ToString() => (Unit == "word" ? Words.First(word => word.Value == Value).Key : Value.ToString(CultureInfo.InvariantCulture)) + Unit switch { "%" => "%", "" or "word" => "", _ => " " + Unit };
    }

    static readonly IReadOnlyDictionary<string, double> Words = new OrderedDictionary<string, double>
    {
        ["half"] = .5, ["quarter"] = .25, ["fifth"] = .2, ["tenth"] = .1, ["two"] = 2, ["three"] = 3, ["four"] = 4, ["five"] = 5, ["six"] = 6, ["seven"] = 7, ["eight"] = 8, ["nine"] = 9, ["ten"] = 10,
        ["once"] = 1, ["twice"] = 2, ["double"] = 2, ["doubled"] = 2, ["tripled"] = 3,
    };

    static List<Number> NumbersIn(string line) =>
        [.. Numbers().Matches(DecisionName().Replace(line, "")).Select(number =>
        {
            var (isWord, unit) = (Words.TryGetValue(number.Groups["number"].Value.ToLowerInvariant(), out var word), number.Groups["unit"].Value.Trim());
            return new Number(isWord ? word : double.Parse(number.Groups["number"].Value, NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture),
                unit switch { "" => isWord ? "word" : "", "%" or "AP" => unit, ['t' or 'T', ..] => "turns", _ => "stacks" });
        })];

    [GeneratedRegex(@"(?<![\w-])(?<!\bat )(?<number>\d+(,\d{3})*(\.\d+)?|half|quarter|fifth|tenth|once|twice|doubled?|tripled|two|three|four|five|six|seven|eight|nine|ten)(?![\w-])(?<unit>%| turns?\b| stacks?\b| AP\b)?", RegexOptions.IgnoreCase)]
    private static partial Regex Numbers();

    // SP29, GM7-8.
    [GeneratedRegex(@"\b[A-Z]+\d+(-\d+)?\b")]
    private static partial Regex DecisionName();

    /// <summary>A record's own numbers, each with its field; not those a new record has anyway, nor the whole [X] (100%). A status said without stacks puts on one.</summary>
    static IEnumerable<(string Field, Number Number)> NumbersOf(object record)
    {
        foreach (var field in RecordShape.Of(record.GetType()).Fields)
        {
            var value = field.Get(record);
            if (record is SpellPart.PutStatus && field.JsonName == "stacks")
                yield return ("stacks", new((int?)value ?? 1, "stacks"));
            else if (value is double or int)
            {
                var number = Math.Abs(Convert.ToDouble(value, CultureInfo.InvariantCulture));
                if (!value.Equals(field.Default) && !(field.JsonName == "percent" && number == 100))
                    yield return (field.JsonName, new(number, field.Unit is "%" or "turns" ? field.Unit : ""));
            }
            else if (value is not (null or string or bool))
                foreach (var inside in value is System.Collections.IEnumerable list ? list.Cast<object>().Where(one => one is not string).SelectMany(NumbersOf) : NumbersOf(value))
                    yield return inside;
        }
    }

    /// <summary>What a rule line says behind the spell's cost and its power, without what the old game had: "(new; was Intelligence +5% for 2 turns)" is "(new; )".</summary>
    static string RuleOf(SpellDrafts.Draft draft) => WhatItWas().Replace(CostAndPower().Replace(draft.Rule, ""), "");

    [GeneratedRegex(@"^\d AP, [\d,]+ Mana(, [\d,]+ silver)?(; power [^(]+\([^()]*\))?\. ")]
    private static partial Regex CostAndPower();

    [GeneratedRegex(@"\b[Ww]as:? [^()]*(?=\))")]
    private static partial Regex WhatItWas();

    static string Line(string spell, IEnumerable<string> what) => $"{spell}: {string.Join(", ", what)}";

    [Fact]
    public void ANumberIsReadWithItsUnit()
    {
        Assert.Equal("30%, 2 stacks, 1 stacks, 3 turns, 2 turns, 40, 1200, half, five, 5 AP",
            string.Join(", ", NumbersIn("A 30% chance (SP29) of 2 stacks, at once 1 stack for 3 turns or two turns; 40 points, 1,200, half of GM7-8 for five (5 AP)")));
        Assert.Equal("a 5% chance (new; ) for 2 turns", WhatItWas().Replace("a 5% chance (new; was 3% for 1 turn) for 2 turns", ""));
        Assert.True(new Number(.5, "word").Says(new(50, "%")) && new Number(200, "%").Says(new(2, "word")) && new Number(5, "").Says(new(5, "word")) && new Number(2, "word").Says(new(2, "stacks")) && new Number(3, "turns").Says(new(3, "turns")));
        Assert.False(new Number(2, "turns").Says(new(2, "%")) || new Number(.5, "word").Says(new(5, "")) || new Number(2, "word").Says(new(2, "turns")) || new Number(2, "word").Says(new(2, "%")) || new Number(3, "turns").Says(new(2, "turns")));
    }

    /// <summary>Every number of a rule line is one of the record's, each of them its own; and every number of the record is in the rule line, but for the one stack a status puts on when nothing is said.</summary>
    [Fact]
    public void ARecordHasTheNumbersOfItsRule()
    {
        var (missing, added) = (new List<string>(), new List<string>());
        foreach (var (draft, spell) in Whole)
        {
            var rule = NumbersIn(RuleOf(draft));
            var record = spell.PartLists.SelectMany(list => list.Parts).SelectMany(NumbersOf).ToList();
            if (record.Where(number => number.Number is not { Value: 1, Unit: "stacks" } && !rule.Any(number.Number.Says)).Select(number => $"{number.Field} {number.Number}").ToList() is { Count: > 0 } more)
                added.Add(Line(spell.Name, more));
            // What the head has: "your whole turn (5 AP)".
            record.Add(("actionPoints", new(spell.ActionPoints, "AP")));
            var lost = new List<string>();
            foreach (var number in rule)
            {
                var at = record.FindIndex(one => one.Number.Says(number));
                if (at < 0)
                    lost.Add(number.ToString());
                else
                    record.RemoveAt(at);
            }
            if (lost.Count > 0)
                missing.Add(Line(spell.Name, lost));
        }
        Assert.Equal(
        [
            "Arcane Lance: 0", // "never below 0": so it is with every penetration
            "Aether Verdict: 20%, 60%", // Resonance's own 10% and 30%, doubled
            "Glyph of Exposure: 3 stacks", // one at each of three turns
            "Mana Transfer: 20%", // 120% of what is given
            "Summon - Mana Golem: 18, 18, 200", // the creature's (GM9)
            "Grand Resonance: 30%, 90%", // Resonance's own, three times
        ], missing);
        Assert.Equal(
        [
            // One of something, said without a number: the next attack, spell or turn, the newest buff.
            "Manastrike: attacks 1", "Arcane Intercept: hits 1", "Spellbreaker Lance: amount 1", "Arcane Cataclysm: turns 1 turns", "Aether Severance: turns 1 turns", "Arcane Sundering: amount 1",
            "Dispel Magic: amount 1, amount 1",
            "Glyph of Exposure: turns 2 turns", // N7 (GM7-8): the next one renews it
            "Mana Transfer: gainPercent 120%",
            "Prismatic Bolt: sharePercent 15%", // GM7-46
            "Spellward Dome: hits 1",
        ], added);
    }

    /// <summary>Every number of a rule line but a single stack is in the text too, as its reader sees it.</summary>
    [Fact]
    public void ATextHasTheNumbersOfItsRule()
    {
        var missing = new List<string>();
        foreach (var (draft, spell) in Whole)
        {
            var text = NumbersIn(SpellDataTests.Shown(spell));
            if (NumbersIn(RuleOf(draft)).Where(number => number is not { Value: 1, Unit: "stacks" } && !text.Any(number.Says)).Select(number => number.ToString()).ToList() is { Count: > 0 } lost)
                missing.Add(Line(spell.Name, lost));
        }
        Assert.Equal(
        [
            "Arcane Lance: 0",
            "Aether Verdict: two", // "counts double" is 20% and 60% there
            "Glyph of Exposure: 3 stacks", // "at the start of each of its next 3 turns … once more"
            "Summon - Mana Golem: 18, 18, 200, 2 turns", // the creature's own; for how long its hits Expose isn't told
            "Arcane Overload: 2 turns",
            "Grand Resonance: three",
        ], missing);
    }

    /// <summary>The text as its caster reads it, with the power of the drafts' caster at both levels of its line "[X]", is the approved one with the approved values.</summary>
    [Fact]
    public void ATextReadsAsTheApprovedOne()
    {
        var changed = new List<string>();
        foreach (var (draft, spell) in Whole)
        {
            string Read(string power) => SpellPlaces.Fill(spell.Description, place => place == SpellPlaces.Power ? power : SpellPlaces.Of(spell, place) is { } found ? SpellPlaces.Shown(found.Value, found.Field) : $"{{{place}?}}");
            if (Read("[X]") != draft.Description)
                changed.Add(spell.Name);
            var approved = Changed.GetValueOrDefault(spell.Name, draft.Description);
            if (spell.Power is null)
                Assert.Equal(approved, Read("no power"));
            else
                foreach (var (level, value) in SpellDrafts.ValuesOf(draft))
                    Assert.Equal(approved.Replace("[X]", $"{value}", StringComparison.Ordinal), Read($"{Math.Round(SpellDrafts.ExactPower(spell, level), MidpointRounding.ToEven)}"));
        }
        Assert.Equal(Changed.Keys.Order(StringComparer.Ordinal), changed.Order(StringComparer.Ordinal));
    }

    /// <summary>A spell that doesn't cost 3 Action Points says so, all in the same words; one that does says nothing (GM7-47).</summary>
    [Fact]
    public void AnUnusualCostIsInTheText() =>
        Assert.All(Whole.Select(one => one.Spell), spell => Assert.Equal((spell.Name, spell.ActionPoints == 3 ? "" : $"This spell costs {spell.ActionPoints} AP."), (spell.Name, ItsCost().Match(SpellDataTests.Shown(spell)).Value)));

    [GeneratedRegex(@"This spell costs \d+ AP\.")]
    private static partial Regex ItsCost();

    /// <summary>Whom a spell's first part is for is whom its heading names.</summary>
    [Fact]
    public void ItsFirstPartIsForWhomItsHeadingNames()
    {
        foreach (var (draft, spell) in Whole)
        {
            var whom = SideAndMarks().Replace(draft.Whom, "");
            Assert.Equal((spell.Name, whom switch
            {
                "one target" or "an enemy or an ally" => SpellPart.Target,
                "all enemies" => SpellPart.AllEnemies,
                "random enemies" => SpellPart.RandomEnemy,
                "yourself" or "yourself (your next weapon attack)" or "yourself (your next two weapon attacks)" => SpellPart.Self,
                "yourself or an ally" or "an ally" or "an ally (not yourself)" => SpellPart.Ally,
                "all allies" => SpellPart.AllAllies,
                "summon" => null,
                _ => $"nobody here knows \"{whom}\"",
            }), (spell.Name, spell.Parts[0].To));
            Assert.Equal((spell.Name, whom == "summon"), (spell.Name, spell.Parts[0] is SpellPart.Summon));
        }
    }

    [GeneratedRegex(@"^(offensive|defensive), | \((new spell|Dragonbreath)\)")]
    private static partial Regex SideAndMarks();

    /// <summary>
    /// The statuses are those of the survey of the drafts ("magic-content" 6.3), which other scripts and hands found there: which, for whom, how likely, how many stacks, for how long, how much each turn.
    /// </summary>
    [Fact]
    public void ItsStatusesAreThoseOfTheSurvey()
    {
        var whole = Whole.Select(one => one.Spell.Name).ToHashSet();
        var survey = Survey().Where(line => whole.Contains(line.Spell)).Select(line => $"{line.Spell}: {line.Status}, {line.Whom}, {line.How}").Order(StringComparer.Ordinal);
        var records = Whole.SelectMany(one => one.Spell.PartLists.SelectMany(list => list.Parts).SelectMany(part => Statuses(part, one.Spell.Parts, null)).Select(status => $"{one.Spell.Name}: {status}")).Order(StringComparer.Ordinal);
        Assert.Equal(survey, records.Select(status => status switch
        {
            // The survey found no turns there; N7 (GM7-8) gave it two.
            "Glyph of Exposure: Exposed, the target, always, 2 t, start of each of target's next turns, 3 times" => "Glyph of Exposure: Exposed, the target, always, start of each of target's next turns, 3 times",
            // What Burning takes when it strikes as Fire is GM7-46's.
            "Prismatic Bolt: The status of the element it strikes as, the target, 30 %, 2 t, 15 %" => "Prismatic Bolt: The status of the element it strikes as, the target, 30 %, 2 t",
            _ => status,
        }));
        Assert.Equal(318, Survey().Count());
    }

    /// <summary>A line of the survey: "borrowed" says whose status it is, and no record needs it.</summary>
    static IEnumerable<(string Status, string Whom, string Spell, string How)> Survey()
    {
        var lines = File.ReadAllLines(Path.Combine(RaceOracle.Engine, "Docs", "Game", "Survey", "magic-content.md")).SkipWhile(line => !line.StartsWith("### 6.3 ", StringComparison.Ordinal)).Skip(1).TakeWhile(line => !line.StartsWith('#'));
        var status = "";
        foreach (var line in lines)
            if (SurveyStatus().Match(line) is { Success: true } heading)
                status = heading.Groups["status"].Value;
            else if (SurveyWhom().Match(line) is { Success: true } whom)
            {
                var spells = whom.Groups["spells"].Value.Split("; ");
                Assert.Equal(int.Parse(whom.Groups["count"].Value), spells.Length);
                foreach (var spell in spells)
                {
                    var found = SurveySpell().Match(spell);
                    Assert.True(found.Success, spell);
                    yield return (status, whom.Groups["whom"].Value, found.Groups["name"].Value, found.Groups["how"].Value.Replace(", borrowed", "", StringComparison.Ordinal).Replace(", as damage-later", "", StringComparison.Ordinal));
                }
            }
    }

    [GeneratedRegex(@"^- \*\*(?<status>[^*]+)\*\*: \d+ spells$")]
    private static partial Regex SurveyStatus();

    [GeneratedRegex(@"^  - \*(?<whom>[^*]+)\* \((?<count>\d+)\): (?<spells>.+)$")]
    private static partial Regex SurveyWhom();

    [GeneratedRegex(@"^(?<name>.+?) (?<how>(\d+ %|always)(, .+)?)$")]
    private static partial Regex SurveySpell();

    /// <summary>
    /// What raises or lowers attributes, Armor, Evasion, Accuracy, healing received and maximum HP for a while is that of the survey (6.4): of what, for whom, by how much, for how long.
    /// </summary>
    [Fact]
    public void ItsPercentagesAreThoseOfTheSurvey()
    {
        var whole = Whole.Select(one => one.Spell.Name).ToHashSet();
        var survey = SurveyPercentages().Where(line => whole.Contains(line.Spell)).Select(line => $"{line.Spell}: {line.Of}, {line.Whom}, {line.How}").Order(StringComparer.Ordinal);
        var records = Whole.SelectMany(one => one.Spell.PartLists.SelectMany(list => list.Parts).OfType<SpellPart.Lasting>().Select(part => (part, Of: PercentageOf(part.Effect))).Where(lasting => lasting.Of is not null)
            // Strength and Dexterity by the same are one line there, and two parts.
            .GroupBy(lasting => (lasting.part.To, lasting.Of!.Value.Amount, lasting.part.Turns)).Select(same =>
                $"{one.Spell.Name}: {string.Join(", ", same.Select(lasting => lasting.Of!.Value.What))}, {Whom(same.Key.To)}, {(same.Key.Amount > 0 ? "+" : "−")}{Math.Abs(same.Key.Amount)} %, {same.Key.Turns} t")).Order(StringComparer.Ordinal);
        Assert.Equal(survey, records);
        Assert.Equal(103, SurveyPercentages().Count());

        static string Whom(string? to) => to switch
        {
            SpellPart.AllEnemies => "every enemy", SpellPart.Target => "the target", SpellPart.Self => "the caster", SpellPart.Ally => "an ally or the caster", SpellPart.AllAllies => "every ally", _ => $"nobody here knows {to}",
        };
    }

    static (string What, double Amount)? PercentageOf(Effect effect) => effect switch
    {
        StatPercent of => (of.Target, of.Amount),
        DefensePercent of => (of.Target, of.Amount),
        AllStatsPercent of => ("all", of.Amount),
        HealingReceivedPercent of => ("healing-received", of.Amount),
        MaxHpPercent of => ("max-hp", of.Amount),
        _ => null,
    };

    /// <summary>The table's lines, one for each spell. "Each one struck" is every enemy who wasn't missed, as every part of such a spell has it (GM7-4); "(D)" marks a Dragonbreath's.</summary>
    static IEnumerable<(string Of, string Whom, string Spell, string How)> SurveyPercentages() =>
        from row in File.ReadAllLines(Path.Combine(RaceOracle.Engine, "Docs", "Game", "Survey", "magic-content.md")).SkipWhile(line => !line.StartsWith("### 6.4 ", StringComparison.Ordinal)).Skip(1).TakeWhile(line => !line.StartsWith('#'))
        where row.StartsWith("| ", StringComparison.Ordinal) && !row.StartsWith("| What ", StringComparison.Ordinal)
        let cells = row.Split('|', StringSplitOptions.TrimEntries)
        from whom in cells[3].Split(" <br> ")
        let named = whom.IndexOf(":* ", StringComparison.Ordinal)
        from spell in whom[(named + 3)..].Split("; ")
        let found = SurveyPercentage().Match(spell)
        select (cells[1], whom[1..named].Replace("each one struck", "every enemy", StringComparison.Ordinal), found.Groups["name"].Value, found.Groups["how"].Value);

    [GeneratedRegex(@"^(?<name>.+?) (?<how>[+−]\d+ %.*?)( \(D\))?$")]
    private static partial Regex SurveyPercentage();

    /// <summary>The statuses of a part and of those inside it, in the survey's words. A case it hasn't met yet stops it.</summary>
    static IEnumerable<string> Statuses(SpellPart part, IReadOnlyList<SpellPart> beside, SpellPart? around)
    {
        foreach (var inside in part.Parts)
            foreach (var status in Statuses(inside, part.Parts, part is SpellPart.Trigger && around is not null ? around : part))
                yield return part is SpellPart.Trigger { At: SpellPart.Trigger.TurnStart, To: SpellPart.Target } again ? $"{status}, start of each of target's next turns, {again.Turns} times" : status;
        if (part is not SpellPart.PutStatus put)
            yield break;
        Assert.True(put is { Percent: null, MaxHpPercent: null, Strength: null, Ignores: null, BossResistsPercent: null, More: null, When: null }, $"{put}");
        var strikes = beside.OfType<SpellPart.Damage>().Any(hit => hit.To == put.To && hit.Strikes > 1);
        var whom = (around, put.To) switch
        {
            (null, SpellPart.Target or SpellPart.RandomEnemy) when strikes => "each single strike",
            (null, SpellPart.Target) or (SpellPart.Trigger { To: SpellPart.Target }, SpellPart.Bearer) => "the target",
            (null or SpellPart.Trigger { To: SpellPart.Self }, SpellPart.AllEnemies) => "each one struck (every target of an all-enemies spell)",
            (SpellPart.Charge, SpellPart.Other) => "whom the charged blow hits",
            (SpellPart.Summon, SpellPart.Other) => "whom the summon hits",
            _ => $"nobody here knows {around?.GetType().Name}, {put.To}",
        };
        var name = put.OfElement is true ? "The status of the element it strikes as" : string.Join('-', put.Status!.Split('-').Select(word => char.ToUpperInvariant(word[0]) + word[1..]));
        yield return $"{name}, {whom}, " + string.Join(", ", new[]
        {
            put.Chance is { } chance ? $"{chance} %" : "always", put.Stacks is { } stacks ? $"{stacks} stacks" : null, put.Turns is { } turns ? $"{turns} t" : null, put.SharePercent is { } share ? $"{share} %" : null,
        }.Where(one => one is not null));
    }
}
