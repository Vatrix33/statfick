using System.Globalization;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The spells made anew that have their parts and their text (GM7 step A5; Docs/Game/Magic.md, "How it works", step A5) are what the user approved. Each number of a draft's rule line is in the record and in the text,
/// and no number of the record is from elsewhere. What each part does, to whom, when, with which element or kinds of attack and under which condition is what the survey of the drafts found; no field of a
/// record can say something else without that being seen. The text with its numbers in it is the approved one, letter by letter. The drafts and the survey are read here by code of the tests' own (<see cref="SpellDrafts"/>,
/// <see cref="SpellSurvey"/>), not by the script that wrote the records (<c>Tools/Spells/</c>). What isn't so stands in a list with its reason, and the lists are exact: an entry that isn't needed any more fails too.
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
        // Ranks of Effect strength raise these numbers, and "half", "halved" and "a tenth" couldn't follow them.
        ["Mana Fracture"] = "Fracture one enemy's Mana flow for [X] Basic damage; it loses Mana equal to 50% of the damage.",
        ["Spellward Dome"] = "Raise a dome of wards over the party: for 3 turns, the next enemy spell aimed at each of them deals 50% less damage.",
        ["Combustion"] = "Make one enemy's fire combust for [X] Fire damage; if it is Burning, the rest of its burn is dealt at once, 50% again as much.",
        ["The First Flame"] = "Call down the first flame on all enemies for [X] Fire damage; they burn for 25% of that at the start of each of their next 3 turns, even those fire can't touch, and their healing received is reduced by 50% for 3 turns.",
        ["Wellspring"] = "Open a wellspring under the party: for 3 turns, every heal also returns 10% of its healing to the healer as Mana.",
        // Its fire doesn't take the last HP (GM7-65, answered 2026-12-26).
        ["Immolate"] = "Set yourself alight for 3 turns: your spells gain 20% power, but the fire takes 3% of your maximum HP at the start of each of your turns, never your last HP. This spell costs 2 AP.",
        // A rank of Effect strength makes the taunt likelier, and "half" couldn't follow it.
        ["Taunting Stone"] = "Mark yourself or an ally with a taunting stone for 2 turns: enemies' attacks are drawn to them 50% of the time, and they take 15% less damage.",
        // A rank of Effect strength raises what it adds against them, and "half again" couldn't follow it.
        ["Bless Weapon"] = "Bless the weapon of yourself or an ally for 2 turns: each attack deals [X] more Holy damage, 50% more against Devils, Demons and Undead.",
        // Nothing of the blow takes hold, no Burning and no stun (GM7-103, answered 2027-01-01); and the fifth is of the maximum HP.
        ["Aegis of Faith"] = "Raise an aegis of faith over yourself or an ally: within 3 turns, the next blow that would take more than a fifth of their maximum HP is turned aside entirely, and nothing of it takes hold. This spell costs 2 AP.",
        // It has two of them: "half damage" and "a fifth of it".
        ["Lightning Rod"] = "Make yourself or an ally a lightning rod for 3 turns: enemy Lightning spells at the party strike them instead for 50% less damage, and 20% of it returns as Mana.",
        // As Holy it leaves Exposed: Holy's own status would heal the enemy (GM7-48, answered 2026-12-26).
        ["Prismatic Bolt"] = "Split a bolt of Mana through a prism at one enemy for [X] damage of whichever element it resists least. It has a 30% chance to leave that element's status (Exposed for Holy) for 2 turns.",
        // They say what they cost, like every other spell that doesn't cost 3 (GM7-47, answered 2026-12-26).
        ["Overcharge Cannon"] = "Pour your whole turn into a mighty shot of Mana that deals [X] Basic damage. This spell costs 5 AP.",
        ["Manastrike"] = "Charge your weapon with Mana: your next attack deals [X] more Basic damage, with a 50% chance to Expose the target for 2 turns. This spell costs 2 AP.",
        ["Arcane Intercept"] = "Set a Mana intercept on yourself or an ally: the next enemy spell aimed at them within 3 turns deals 50% less. This spell costs 2 AP.",
        ["Fire Whip"] = "Lash one enemy with a whip of flame for [X] Fire damage, with a 25% chance to set it Burning for 2 turns. This spell costs 2 AP.",
        ["Seablade"] = "Shoot out a quick slice of seawater for [X] Water damage, with a 30% chance to Soak the target for 2 turns. This spell costs 2 AP.",
        ["Electrocute"] = "Charge your weapon with lightning: your next attack deals [X] more Lightning damage, with a 40% chance to Shock the target. This spell costs 2 AP.",
        ["Knocked"] = "Weigh your weapon with stone: your next attack deals [X] more Earth damage, with a 40% chance to Crack the target and a 10% chance to stun it. This spell costs 2 AP.",
        // Accuracy is what the game calls it everywhere (GM6-64), and a share of it is taken, not of the chance.
        ["Deflect Missiles"] = "Raise a wall of wind around the party: for 3 turns, enemy ranged attacks have 30% less Accuracy.",
        // The five weathers are all 23 now, and it is cast on the map too (WX4, WX6 and WX10 in Engine-Plan.md; its hours and its reach: GM7-13).
        ["Control Weather"] = "Choose any weather. In battle it lasts 15 turns or until replaced; on the map it holds for 4 hours, 30 km around the place where you cast it.",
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
        ["half"] = .5, ["halved"] = .5, ["quarter"] = .25, ["fifth"] = .2, ["tenth"] = .1, ["two"] = 2, ["three"] = 3, ["four"] = 4, ["five"] = 5, ["six"] = 6, ["seven"] = 7, ["eight"] = 8, ["nine"] = 9, ["ten"] = 10,
        ["once"] = 1, ["twice"] = 2, ["double"] = 2, ["doubled"] = 2, ["tripled"] = 3,
    };

    static List<Number> NumbersIn(string line) =>
        [.. Numbers().Matches(DecisionName().Replace(line, "")).Select(number =>
        {
            var (isWord, unit) = (Words.TryGetValue(number.Groups["number"].Value.ToLowerInvariant(), out var word), number.Groups["unit"].Value.Trim());
            return new Number(isWord ? word : double.Parse(number.Groups["number"].Value, NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture),
                unit switch { "" => isWord ? "word" : "", "%" or "AP" => unit, ['t' or 'T', ..] => "turns", _ => "stacks" });
        })];

    [GeneratedRegex(@"(?<![\w-])(?<!\bat )(?<number>\d+(,\d{3})*(\.\d+)?|half|halved|quarter|fifth|tenth|once|twice|doubled?|tripled|two|three|four|five|six|seven|eight|nine|ten)(?![\w-])(?<unit>%| turns?\b| stacks?\b| AP\b)?", RegexOptions.IgnoreCase)]
    private static partial Regex Numbers();

    // SP29, GM7-8, task 10.
    [GeneratedRegex(@"\b([A-Z]+\d+(-\d+)?|task \d+)\b")]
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
                    yield return (field.JsonName, new(number, field.Unit is "%" or "turns" or "AP" ? field.Unit : ""));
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

    // In brackets, or a sentence of its own at the end (Flame Rebirth).
    [GeneratedRegex(@"\b[Ww]as:? [^()]*(?=\))|(?<=\. )Was [^().]*\.$")]
    private static partial Regex WhatItWas();

    static string Line(string spell, IEnumerable<string> what) => $"{spell}: {string.Join(", ", what)}";

    [Fact]
    public void ANumberIsReadWithItsUnit()
    {
        Assert.Equal("30%, 2 stacks, 1 stacks, 3 turns, 2 turns, 40, 1200, half, half, five, 5 AP",
            string.Join(", ", NumbersIn("A 30% chance (SP29, task 10) of 2 stacks, at once 1 stack for 3 turns or two turns; 40 points, 1,200, half of GM7-8, halved for five (5 AP)")));
        Assert.Equal("a 5% chance (new; ) for 2 turns. It Was 1. ", WhatItWas().Replace("a 5% chance (new; was 3% for 1 turn) for 2 turns. It Was 1. Was a heal and +15%.", ""));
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
            // What the head has: "your whole turn (5 AP)", "each cast in a row adds 10% Mana".
            if (Without(rule, [.. record.Select(number => number.Number), new(spell.ActionPoints, "AP"), .. spell.RepeatManaPercent is { } dearer ? [new Number(dearer, "%")] : new List<Number>()]) is { Count: > 0 } lost)
                missing.Add(Line(spell.Name, lost));
        }
        AreThese(missing,
        [
            "Arcane Lance: 0", // "never below 0": so it is with every penetration
            "Aether Verdict: 20%, 60%", // Resonance's own 10% and 30%, doubled
            "Glyph of Exposure: 3 stacks", // one at each of three turns
            "Mana Transfer: 20%", // 120% of what is given
            "Summon - Mana Golem: 18, 18, 200", // the creature's (GM9)
            "Grand Resonance: 30%, 90%", // Resonance's own, three times
            "Summon - Fire Spirit: 8, 68", // the creatures' own (GM9)
            "Summon - Greater Fire Spirit: 8, 25%, half", // the old one's Level and its 50% and 25% more than the Fire Spirit; the burst's half is the 50% that is left then
            "Summon - Fire Elemental: 25, 225",
            "Flame Rebirth: once", "Wings of the Phoenix: once", // whoever has risen has lost it
            "Sunforge Lance: 25%", "The First Flame: 20%", // what the old ones took of Armor
            "Summon - Water Spirit: 3, 50", "Summon - Greater Water Spirit: 13, 133, 25%, 40%", "Summon - Water Elemental: 25, 228", // the creatures' own, and what the old one had more
            "Summon - Greater Earth Spirit: 18, 195, 30%, 20%", "Summon - Earth Elemental: 25, 300, 30%", "Summon - Stone Giant: 48",
            "Quick Gust: 8, 5", // its Mana now and before
            "Tempest: 20%", // the same said twice
            "Summon - Wind Elemental: 25, 190", "Summon - Storm Roc: 50, 50, 600",
            "Lightning Bolt: 19, 1", // its Mana, and the Tier of the bolts it is stronger than
            "Chain Lightning: two", // a part for each of them
            "Static Cage: 2 AP", // Shocked's own
            "Summon - Lightning Elemental: 25, 207, 20%", "Summon - Storm Elemental: 50, 409, 10%",
            "Summon - Ice Elemental: 25, 273, 3", // the creature's own, and the stacks that freeze without it
            "The Unending Winter: 20%", // the old one's chance to stun
            "Ice Mirror: 50%", // what its field has if nothing is said
            "Frozen Tomb: 1", // for how long one is Frozen otherwise
            "Sacred Flame: two", "Genesis Dawn: two", // the 100% more that make it twice as much
            "Summon - Radiant Sentinel: 18, 215", "Summon - Golden Dragon: 60, 1716",
            "Dawn Shelter: 5", // the Tier of the spell its name is like; it leaves 1 HP, which Last Grace says too
            "Last Grace: 1",
        ]);
        AreThese(added,
        [
            // One of something, said without a number: the next attack, spell or turn, the newest buff, one debuff.
            "Manastrike: attacks 1", "Arcane Intercept: hits 1", "Spellbreaker Lance: amount 1", "Arcane Cataclysm: turns 1 turns", "Aether Severance: turns 1 turns", "Arcane Sundering: amount 1",
            "Dispel Magic: amount 1, amount 1",
            "Tide Ward: amount 1", "Soothing Rain: amount 1", "Purifying Spring: amount 1", "Life Current: amount 1", "Ocean's Mercy: amount 1", "Summon - Water Elemental: amount 1", "Water Prison: turns 1 turns",
            "Knocked: attacks 1, turns 1 turns", "Turn to Stone: turns 1 turns", "Electrocute: attacks 1", "Volt Pike: turns 1 turns",
            "Ice Block: turns 1 turns", "Cryostasis: turns 1 turns",
            "Lesser Restoration: amount 1", "Divine Restoration: amount 1", "Mercy of the Sun: amount 1", "Verdict of Light: amount 1", "Reprimand: hits 1", "Mending Vow: uses 1",
            "Summon - Ice Elemental: stacks 2", // "at 2 stacks": what stands behind "at" isn't read
            "Glyph of Exposure: turns 2 turns", // N7 (GM7-8): the next one renews it
            "Mana Transfer: gainPercent 120%",
            "Prismatic Bolt: sharePercent 15%", // GM7-46
            "Spellward Dome: hits 1",
            // All that is left of a healing.
            "Mending Spring: surplusPercent 100%", "Ocean's Embrace: surplusPercent 100%",
            // What Burning takes each turn where the rule doesn't say it: N1 and N2 (GM7-8).
            "Summon - Greater Fire Spirit: sharePercent 15%", "Summon - Fire Elemental: sharePercent 15%", "Flame Blade: sharePercent 15%", "Fireball: sharePercent 15%",
            "Phoenix Ward: percent 15%", "Burning Ground: percent 15%",
        ]);
    }

    /// <summary>The numbers that have none among the others that says the same. Each of those is taken once, so what stands twice must be there twice.</summary>
    static List<string> Without(IEnumerable<Number> numbers, List<Number> others)
    {
        var lost = new List<string>();
        foreach (var number in numbers)
        {
            var at = others.FindIndex(number.Says);
            if (at < 0)
                lost.Add(number.ToString());
            else
                others.RemoveAt(at);
        }
        return lost;
    }

    /// <summary>Every number of a rule line but a single stack is in the text too, as its reader sees it, and as often as the rule line has it.</summary>
    [Fact]
    public void ATextHasTheNumbersOfItsRule()
    {
        var missing = new List<string>();
        foreach (var (draft, spell) in Whole)
        {
            if (Without(NumbersIn(RuleOf(draft)).Where(number => number is not { Value: 1, Unit: "stacks" }), NumbersIn(SpellDataTests.Shown(spell))) is { Count: > 0 } lost)
                missing.Add(Line(spell.Name, lost));
        }
        AreThese(missing,
        [
            "Arcane Lance: 0",
            "Aether Verdict: two", // "counts double" is 20% and 60% there
            "Glyph of Exposure: 3 stacks", // "at the start of each of its next 3 turns … once more"
            "Summon - Mana Golem: 18, 18, 200, 2 turns", // the creature's own; for how long its hits Expose isn't told
            "Arcane Overload: 2 turns", "Null Star: 2 turns",
            // One "for 3 turns" for two things that last.
            "Axiom Unbound: 3 turns", "Sunfire Brand: 3 turns, 15%",
            "Grand Resonance: three",
            // What Burning takes each turn, where the text doesn't tell; the last one's is 20%.
            "Minor Firewall: 15%", "Dragonbreath - Minor Ignition: 15%", "Fire Whip: 15%", "Burning Cloak: 15%", "Dragonbreath - Cinderstorm: 15%", "Inferno Orb: 15%", "Dragonbreath - Starfire: 15%", "Solar Lance: 15%",
            "Burning Horizon: 15%", "Dragonbreath - Crown of Embers: 15%", "Dragonbreath - Worldfire: 15%", "Cinder Flick: 15%", "Starburst: 15%", "Hellfire Pillar: 20%",
            // Nor for how long one burns, or is Hexed.
            "Flame Blade: 2 turns", "Hellfire Wave: 3 turns", "Searing Ray: 2 turns, 15%", "Inferno Strike: 3 turns, 15%", "Fireball: 2 turns", "Burning Ground: 2 turns",
            // The creatures' own, and what their hits do.
            "Summon - Fire Spirit: 8, 68, 2 turns, 15%", "Summon - Greater Fire Spirit: 8, 25%, 2 turns, half", "Summon - Fire Elemental: 25, 225, 2 turns",
            "Flame Rebirth: once", "Wings of the Phoenix: once",
            "Sunforge Lance: 25%", "The First Flame: 20%",
            "Summon - Water Spirit: 3, 50, 2 turns", "Summon - Greater Water Spirit: 13, 133, 25%, 40%, 2 turns", "Summon - Water Elemental: 25, 228, 2 turns",
            // For how long one is Soaked, or Off-Balance.
            "Lesser Cascade: 2 turns", "Abyssal Spear: 2 turns", "Riptide: 2 turns", "Tsunami: 2 turns, 2 turns",
            "Swirling Eddy: 2 turns", // one "for 2 turns" for two things
            "Summon - Greater Earth Spirit: 18, 195, 30%, 20%, 3 turns", "Summon - Earth Elemental: 25, 300, 30%, 3 turns", "Summon - Stone Giant: 48",
            // For how long one is Cracked, or has another element's status.
            "Knocked: 3 turns", "Rock Body: 3 turns", "Petrifying Grasp: 3 turns", "Avalanche: 2 turns", "Sandblast: 3 turns, 2 turns", "Boulder: 2 turns, 3 turns", "Mudslide: 2 turns", "Crystal Shards: 3 turns, 3 turns",
            "Turn to Stone: 3 turns", "Seismic Charge: 3 turns", "Earthquake: 3 turns", "Tectonic Spike: 3 turns",
            "Quake Hammer: 1 turns, 3 turns", "Meteor Spire: 1 turns, 15%", // nor that a stun is for one turn
            "Granite Bulwark: 3 turns", // one "for 3 turns" for two things
            // How much more it can be at most, and what counts for it.
            "Mountain Crusher: 45%", "Faultline Burst: 30%", "World's Weight: 1%, 2, 1 turns",
            "Quick Gust: 8, 5", "Tempest: 20%",
            "Summon - Wind Elemental: 25, 190, 2 turns", "Summon - Storm Roc: 50, 50, 600, 30%, 15%, 2 turns", // nor by how much more it evades, and how far its hits push a turn back
            // For how long one is Off-Balance, bleeds or is stunned.
            "Razor Squall: 2 turns, 3 turns", "Sky Scythe: 3 turns", "Dragonbreath - Sky Rupture: 2 turns", "Skyglass Spear: 1 turns", "Twister: 2 turns", "Tornado: 2 turns", "Whirlwind: 2 turns", "Gale Spear: 2 turns",
            "Storm Front: 2 turns",
            "Lightning Bolt: 19, 1", "Summon - Lightning Elemental: 25, 207, 20%", "Summon - Storm Elemental: 50, 409, 10%",
            // For how long one is stunned, Off-Balance or Soaked.
            "Dragonbreath - Thunder Maw: 1 turns", "Storm Burst: 1 turns", "Thunder Judgment: 1 turns", "Thunderhead Verdict: 1 turns", "Judgment of the Storm King: 1 turns", "Wrath Bolt: 1 turns",
            "Thunderclap: 1 turns, 2 turns", "Raging Storm: 2 turns",
            // For how long one is Chilled, Soaked or stunned, or bleeds.
            "Ice Shield: 2 turns", "Dragonbreath - Frost Form: 1 turns, 2 turns", "Sudden Spike: 2 turns", "Freezing Spray: 2 turns", "Dragonbreath - Rimefang: 1 turns, 2 turns", "Icebound Aegis: 2 turns",
            "Glacial Spear: 1 turns, 2 turns", "Dragonbreath - Winter Dominion: 2 turns", "Frost Prison: 2 turns", "Absolute Spear: 1 turns, 2 turns", "Glacial Lance: 2 turns", "Frost Nip: 2 turns", "Frost Weapon: 2 turns",
            "Icicle Volley: 2 turns, 3 turns", "Frost Armor: 2 turns", "Frozen Ground: 2 turns", "Glacier Crash: 2 turns", "Frost Nova: 2 turns", "Rime Spike: 2 turns",
            "Frozen Sanctuary: 3 turns", // one "for 3 turns" for two things
            "Summon - Ice Elemental: 25, 273, 2 turns",
            "Winter's Needle: 45%", // three stacks are the most there are
            "Everfrost Spike: 1 turns", // "a turn longer", which no rank changes
            "The Unending Winter: 20%", "Frozen Tomb: 1",
            "Ice Mirror: 50%", // "an even chance", which no rank changes
            // How much who is Blessed regains each turn, and how much Accuracy who is blinded loses.
            "Ward of Light: 2%", "Divine Restoration: 15%", "Dragonbreath - Dawnfire: 10%", "Seraphic Shelter: 15%", "Piercing Radiance: 30%", "Dawnbringer: 25%, 2 turns, 15%", // nor its Burning
            "Celestial Judgment: 1 turns", "Summon - Radiant Sentinel: 18, 215, 2 turns, 20%", "Summon - Golden Dragon: 60, 1716",
            "Dawn Shelter: 5",
        ]);
    }

    /// <summary>The lines found are the ones named, in any order; what is only on one side is told.</summary>
    static void AreThese(IReadOnlyList<string> found, IReadOnlyList<string> named) =>
        Assert.True(found.Order(StringComparer.Ordinal).SequenceEqual(named.Order(StringComparer.Ordinal)), $"Found, and not named here:\n{string.Join('\n', found.Except(named))}\nNamed here, and not found:\n{string.Join('\n', named.Except(found))}");

    /// <summary>
    /// Digits that no place fills would stay as they are when what they tell of changes. So each text that has some is named here with its numbers, read from where they are: a reaction's or a status's own record.
    /// </summary>
    [Fact]
    public void DigitsThatNoPlaceFillsAreTheGamesOwn()
    {
        var (resonance, shocked) = (BattleElementsRecordTests.Game.Reactions["resonance"], BattleElementsRecordTests.Game.Statuses["shocked"]);
        string Resonance(string name)
        {
            var strength = Whole.Single(one => one.Spell.Name == name).Spell.Parts.OfType<SpellPart.Damage>().Single().ReactionStrength;
            return Line(name, [$"{strength * resonance.DamagePercent}%", $"{strength * resonance.MostDamagePercent}%"]);
        }
        AreThese([.. from one in Whole
            let text = SpellPlaces.Fill(one.Spell.Description, _ => "…")
            where text.Any(char.IsAsciiDigit)
            select Line(one.Spell.Name, NumbersIn(text).Where(number => number.Unit != "word").Select(number => $"{number}"))],
        [
            Resonance("Aether Verdict"), Resonance("Grand Resonance"),
            Line("Static Cage", [$"{shocked.ActionPoints} AP"]),
            "Control Weather: 4, 30", // the map's hours and km: its rule isn't there yet (step B4)
            "Dawn Shelter: ", "Last Grace: 1", // the last HP, which both leave (the first's stands behind "at" and isn't read)
        ]);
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

    /// <summary>
    /// A place whose number the spell has elsewhere too leads to what its words are about. The text would read right with the other one as well, but only until a rank raises one of the two, or a Dragonkin's breath lengthens
    /// the weakening alone. Each such place is named here by its clause, the number in braces, and by what changes in the spell when that number alone does (the kind of its line in <see cref="SpellFindings"/>).
    /// </summary>
    [Fact]
    public void APlaceLeadsToWhatItsWordsAreAbout()
    {
        var found = new List<string>();
        foreach (var (_, spell) in Whole)
        {
            var numbers = NumbersAt(spell, "").Where(number => number.At.StartsWith(".parts[", StringComparison.Ordinal) || number.At is ".mana" or ".hpPercent" or ".repeatManaPercent").ToList();
            var others = Otherwise(spell.Parts).Where(other => numbers.Any(number => $".parts{other.What}" == $"{number.At} another")).Select(other => spell with { Parts = [.. other.List.Cast<SpellPart>()] }).ToList();
            // The Action Points' own place is held below.
            foreach (var place in SpellPlaces.In(spell.Description).Where(place => place is not (SpellPlaces.Power or "actionPoints")))
            {
                var its = SpellPlaces.Of(spell, place)!.Value;
                var shown = SpellPlaces.Shown(its.Value, its.Field);
                if (numbers.Count(number => number.Shown == shown) == 1)
                    continue;
                var text = SpellPlaces.Fill(spell.Description, one => one == place ? $"{{{shown}}}" : one == SpellPlaces.Power ? "[X]" : SpellPlaces.Of(spell, one) is { } other ? SpellPlaces.Shown(other.Value, other.Field) : one);
                var about = others.Where(other => SpellPlaces.Of(other, place)!.Value.Value != its.Value).SelectMany(other => SpellFindings.Of(spell).Except(SpellFindings.Of(other))).Select(line => line.Split(": ")[0]).ToList();
                found.Add($"{spell.Name}: {ClauseEnds().Split(text).First(clause => clause.Contains('{'))} → {(about.Count > 0 ? string.Join(", ", about) : $"the spell's {its.Field.JsonName}")}");
            }
        }
        AreThese(found,
        [
            "Reinforce: raising Strength and Dexterity by {8%} for 3 turns. → strength, dexterity",
            "Reinforce: raising Strength and Dexterity by 8% for {3} turns. → strength, dexterity",
            "Arcane Infusion: with a 50% chance to Expose the target for {2} turns. → Exposed",
            "Mana Bastion: for {3} turns every ally takes 25% less spell damage and 10% less weapon damage. → spell-damage-taken",
            "Dragonbreath - Aether Storm: reducing their Evasion by 15% for {2} turns → evasion",
            "Dragonbreath - Aether Storm: with a 25% chance to Expose each for {2} turns. → Exposed",
            "Null Star: at the start of each of your next {2} turns it strikes them again for 55% of that and Exposes them. → damage-later",
            "Axiom Unbound: reducing all their basic stats by 15% and Exposing each three times over for {3} turns. → Exposed",
            "Burning Cloak: Wrap yourself in a cloak of flame for {2} turns → retaliation",
            "Burning Cloak: with a 50% chance to be set Burning for {2} turns. → Burning",
            "Dragonbreath - Cinderstorm: reducing their Vitality by 8% for {2} turns → vitality",
            "Dragonbreath - Cinderstorm: with a 25% chance to set each Burning for {2} turns. → Burning",
            "Summon - Greater Fire Spirit: each with a {50%} chance to set its target Burning → Burning",
            "Phoenix Mantle: Wrap yourself or an ally in a phoenix's warmth for {3} turns → spell-damage-taken",
            "Inferno Orb: Hurl an orb of fire at one enemy for [X] Fire damage that splashes every other enemy for {30%} of that → splash",
            "Inferno Orb: with a {30%} chance to set the target Burning for 2 turns. → Burning",
            "Hellfire Wave: each has a 40% chance to burn for 20% of that at the start of each of its next {3} turns and a 30% chance to be Hexed. → Burning",
            "Dragonbreath - Starfire: reducing their Vitality by 10% for {2} turns → vitality",
            "Dragonbreath - Starfire: with a 25% chance to set each Burning for {2} turns. → Burning",
            "Phoenix Ward: Ward the whole party with phoenix fire for {2} turns → retaliation",
            "Phoenix Ward: with a 30% chance to be set Burning for {2} turns. → Burning",
            "Dragonbreath - Worldfire: reducing their healing received by 30% for {2} turns → healing-received",
            "Dragonbreath - Worldfire: with a 35% chance to set each Burning for {2} turns. → Burning",
            "The First Flame: they burn for 25% of that at the start of each of their next {3} turns → Burning",
            "The First Flame: and their healing received is reduced by 50% for {3} turns. → healing-received",
            "Flame Blade: Wreathe the weapon of yourself or an ally in flame for {2} turns → weapon-charge",
            "Immolate: Set yourself alight for {3} turns → spell-power",
            "Sunfire Brand: for {3} turns it Burns → Burning",
            "Dragonbreath - Drowning Torrent: reducing their Wisdom by 10% for {2} turns → wisdom",
            "Dragonbreath - Drowning Torrent: with a 25% chance to Soak each for {2} turns. → Soaked",
            "Dragonbreath - Tidal Maw: lowering their Speed by 20% for {2} turns → speed",
            "Dragonbreath - Tidal Maw: with a 30% chance to Soak each for {2} turns. → Soaked",
            "Abyssal Spear: lowering its Evasion by 30% for {2} turns → evasion",
            "Riptide: Soaking it for {2} turns → Soaked",
            "Swirling Eddy: every one of them is Soaked and can't flee for {2} turns. → no-flee",
            "Eternal Spring: Let an eternal spring flow through the party for {3} turns → restore-over-turns",
            "Rock Body: Turn your skin to rock for {3} turns → armor",
            "Stone Bastion: Encircle yourself or an ally with stone for {3} turns → armor",
            "Petrifying Grasp: decreasing its Speed by 15% for {3} turns → speed",
            "Summon - Greater Earth Spirit: it has a {25%} chance to step in front of a weapon attack aimed at you → while-summon-stands",
            "Fortress of Stone: increasing their Armor by 25% and decreasing their Evasion by 10% for {3} turns. → armor",
            "Seismic Crown: Cracking each for {3} turns → Cracked, second-stack",
            "Mantlebreaker: Break one enemy's mantle for [X] Earth damage and Crack it three times over for {3} turns. → Cracked",
            "Worldheart Bastion: for {3} turns → armor",
            "Taunting Stone: Mark yourself or an ally with a taunting stone for {2} turns → taunt",
            "Mudslide: each has a {30%} chance to lose 1 AP on its next turn (every Soaked one does) → lose-ap",
            "Mudslide: each has a 30% chance to lose {1} AP on its next turn (every Soaked one does) → lose-ap",
            "Mudslide: and then a {30%} chance to be Soaked. → Soaked",
            "Turn to Stone: It can't be petrified again for {3} turns → hold",
            "Seismic Charge: Charge the weapon of yourself or an ally with seismic force for {3} turns → weapon-charge",
            "Granite Bulwark: every ally gains a barrier that absorbs [X] damage and 20% more Armor for {3} turns. → barrier",
            "Shattered Earth: Cracking every one of them three times over for {3} turns. → Cracked",
            "Eye of the Gale: Gather the party in the eye of the gale for {3} turns → speed",
            "Aerial Riposte: Take to the air for {2} turns → evasion",
            "Dragonbreath - Sky Rupture: reducing their Evasion by {30%} for 2 turns → evasion",
            "Dragonbreath - Sky Rupture: reducing their Evasion by 30% for {2} turns → evasion",
            "Dragonbreath - Sky Rupture: with a {30%} chance to put each Off-Balance. → Off-Balance",
            "Tempest Veil: for {2} turns → spells-miss",
            "Tempest Veil: enemy spells and ranged attacks have a {20%} chance to miss them. → spells-miss",
            "Crown of the Open Sky: lowering their Evasion by 40% and their Speed by 25% for {2} turns → evasion",
            "Calm Within: Give yourself or an ally the calm within the storm for {3} turns → accuracy",
            "Forecast: Read the coming storm for {3} turns → evasion",
            "Forecast: your Evasion rises by {15%} and enemy spells aimed at you have a 15% chance to miss. → evasion",
            "Forecast: your Evasion rises by 15% and enemy spells aimed at you have a {15%} chance to miss. → spells-miss",
            "Chain Lightning: each with a {20%} chance to be Shocked. → Shocked",
            "Static Veil: Surround yourself with static for {2} turns → evasion",
            "Static Cage: for {2} turns it can't flee and loses 2 AP at the start of each of its turns. → no-flee",
            "Lightning Form: Become living lightning for {2} turns → speed",
            "Lightning Form: your Speed rises by {20%} → speed",
            "Lightning Form: and your Lightning spells cost {20%} less Mana and gain 10% power. → spell-cost",
            "Chain Resonance: Each enemy struck has a {25%} chance to be Shocked. → Shocked",
            "Summon - Lightning Elemental: each enemy it strikes has a {40%} chance to be Shocked → Shocked",
            "Grounding: Ground the whole party for {3} turns → spell-damage-taken",
            "Magnetize: for {2} turns → evasion",
            "Frost Shard: each dealing [X] Ice damage with a 25% chance to Chill it for {2} turns. → Chilled",
            "Ice Shield: Raise a shield of ice for {3} turns → weapon-damage-taken",
            "Freezing Spray: each has a 50% chance to be Chilled and then a 30% chance to be Soaked for {2} turns. → Soaked",
            "Dragonbreath - Rimefang: with a {25%} chance to stun it and a 25% chance to Chill it. → stun",
            "Dragonbreath - Rimefang: with a 25% chance to stun it and a {25%} chance to Chill it. → Chilled",
            "Icebound Aegis: Create a frozen aegis for {3} turns → armor",
            "Frozen Sanctuary: a barrier that absorbs [X] damage and 40% less Fire damage for {3} turns. → barrier",
            "Dragonbreath - Winter Dominion: reducing their Speed by 20% for {2} turns → speed",
            "Crystal Bulwark: Raise a crystal bulwark around the party for {3} turns → armor",
            "Glacial Eclipse: Chilling each for {2} turns → Chilled, second-stack",
            "Absolute Spear: with a {30%} chance to stun it and a 30% chance to Chill it. → stun",
            "Absolute Spear: with a 30% chance to stun it and a {30%} chance to Chill it. → Chilled",
            "Permafrost Torrent: Chilling each and making every Chill on them last {2} turns longer. → status-longer",
            "Whiteout Veil: Hide yourself or an ally in a whiteout for {3} turns → evasion",
            "Zero Horizon: Chilling each twice over for {2} turns. → Chilled",
            "Frost Weapon: Rime the weapon of yourself or an ally for {2} turns → weapon-charge",
            "Frost Armor: Coat yourself or an ally in frost armor for {3} turns → armor",
            "Winter's Embrace: and takes 20% less Fire damage for {3} turns. → status-ward",
            "Frozen Tomb: it stays Frozen for {2} turns and takes half of that again as it thaws → Frozen",
            "Radiant Seal: Seal the party in radiance for {3} turns → spell-damage-taken",
            "Consecrated Ward: Bless all allies for {3} turns → armor",
            "Devoted Aura: Raise an aura of devotion around the party for {4} turns → armor",
            "Dawn's Shelter: Shelter the party in the dawn for {3} turns → spell-damage-taken",
            "Dawnbringer: blinding it for {2} turns → accuracy",
            "Hallowed Refuge: Open a hallowed refuge for the party for {3} turns → damage-taken",
            "Seraphic Shelter: is Blessed for 3 turns and has {15%} more Armor for 2 turns. → armor",
        ]);
    }

    [GeneratedRegex(@"[,;:.] ")]
    private static partial Regex ClauseEnds();

    /// <summary>Every number in a record, however deep, with where it stands (as <see cref="Otherwise(object)"/> says it) and as a text shows it.</summary>
    static IEnumerable<(string At, string Shown)> NumbersAt(object? value, string at, FieldShape? field = null) => value switch
    {
        null or string or bool => [],
        int or double => [(at, SpellPlaces.Shown(Convert.ToDouble(value, CultureInfo.InvariantCulture), field!))],
        IReadOnlyList<object> list => list.SelectMany((one, i) => NumbersAt(one, $"{at}[{i}]")),
        _ => RecordShape.Of(value.GetType()).Fields.SelectMany(inside => NumbersAt(inside.Get(value), $"{at}.{inside.JsonName}", inside)),
    };

    /// <summary>
    /// A spell that doesn't cost 3 Action Points says so, all in the same words, and its number is the cost, not another that is as large; one that does says nothing (GM7-47). Nowhere else does a text tell the cost: "for 2
    /// turns" would read right with it in a spell of 2 Action Points.
    /// </summary>
    [Fact]
    public void AnUnusualCostIsInTheText() =>
        Assert.All(Whole.Select(one => one.Spell), spell => Assert.Equal((spell.Name, spell.ActionPoints == 3 ? "" : "This spell costs {actionPoints} AP.", spell.ActionPoints == 3 ? 0 : 1),
            (spell.Name, ItsCost().Match(spell.Description).Value, SpellPlaces.In(spell.Description).Count(place => place == "actionPoints"))));

    [GeneratedRegex(@"This spell costs [^ ]+ AP\.")]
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
                "one target" or "one target and the others" or "one target and every Soaked enemy" or "up to three enemies" or "all enemies (arcing)" or "an enemy or an ally" => SpellPart.Target,
                "all enemies" or "all enemies (no damage)" or "all enemies; defensive, all allies" => SpellPart.AllEnemies,
                "random enemies" => SpellPart.RandomEnemy,
                "yourself" or "defensive and offensive, yourself" or "yourself (your next weapon attack)" or "yourself (your next two weapon attacks)" or "yourself (your next three weapon attacks)" => SpellPart.Self,
                // An orb of the caster's strikes them at the start of its turns.
                "random enemies over 3 turns" => SpellPart.Self,
                "yourself or an ally" or "defensive and offensive, yourself or an ally" or "yourself or an ally, fallen or not" or "an ally" or "an ally (not yourself)" => SpellPart.Ally,
                "a fallen ally" => SpellPart.FallenAlly,
                // What helps comes first where a spell is for both sides.
                "all allies" or "all allies; offensive, all enemies" => SpellPart.AllAllies,
                // A rain falls on each side at once; a ground that is hallowed lies there for some turns, and on nobody.
                "defensive and offensive, the whole field" => LiesThere(draft) ? null : SpellPart.AllAllies,
                "all allies but you" => SpellPart.OtherAllies,
                "summon" or "the whole field" => null,
                _ => $"nobody here knows \"{whom}\"",
            }), (spell.Name, spell.Parts[0].To));
            Assert.Equal((spell.Name, whom == "summon", whom == "the whole field" || LiesThere(draft)), (spell.Name, spell.Parts[0] is SpellPart.Summon, spell.Parts[0] is SpellPart.SpellField or SpellPart.Weather));
        }
        static bool LiesThere(SpellDrafts.Draft draft) => draft.Rule.Contains("turns the field is ", StringComparison.Ordinal);
    }

    [GeneratedRegex(@"^(offensive|defensive), | \((new spell|Dragonbreath)\)")]
    private static partial Regex SideAndMarks();

    /// <summary>
    /// Where the order of two parts for the same ones changes what comes of them, it is the rule line's. The survey doesn't tell it, so each such pair is named here, the first one first. A cure can end what makes a healing
    /// smaller or larger (Withered); a Chill uses up a Soaked that is there (Flash Freeze). Other statuses come with the hit, wherever they stand, and that a boss resists is asked before what comes of it, or the loader says so.
    /// </summary>
    [Fact]
    public void WhereTheOrderCountsItIsTheRules()
    {
        var (statuses, reactions) = (BattleElementsRecordTests.Game.Statuses, BattleElementsRecordTests.Game.Reactions.Values);
        bool Counts(SpellPart one, SpellPart other) => one.To == other.To && (one, other) switch
        {
            (SpellPart.Heal, SpellPart.Cure) => true,
            (SpellPart.Heal, SpellPart.EndStatuses ends) => ends.Statuses.Any(status => statuses[status].Effects.Any(effect => effect is HealingReceivedPercent)),
            (SpellPart.PutStatus put, SpellPart.PutStatus { Status: { } found }) => reactions.Any(reaction => reaction.Feeds == put.Status && reaction.Statuses.Contains(found)),
            _ => false,
        };
        static string Says(SpellPart part) => part is SpellPart.PutStatus { Status: { } put } ? put : RecordShape.Of(part.GetType()).Name;
        IEnumerable<string> Pairs(string spell, IReadOnlyList<SpellPart> parts) => parts.SelectMany((part, i) => parts.Skip(i + 1).Where(next => Counts(part, next) || Counts(next, part)).Select(next => Line(spell, [Says(part), Says(next)])))
            .Concat(parts.SelectMany(part => Pairs(spell, part.Parts)));
        AreThese([.. from one in Whole from list in one.Spell.PartLists from pair in Pairs(one.Spell.Name, list.Parts) select pair],
        [
            "Ocean's Mercy: spell.heal, spell.cure", "Ocean Without Shores: spell.heal, spell.cure", "Phoenix Renewal: spell.heal, spell.cure", "Restoration Tide: spell.heal, spell.cure", "Tideborn Refuge: spell.heal, spell.cure",
            "Purifying Spring: spell.cure, spell.heal",
            "Cryostasis: spell.heal, spell.cure", // both as it ends
            "Mercy of the Sun: spell.heal, spell.cure", "Divine Restoration: spell.heal, spell.cure", "Divine Restoration: spell.heal, spell.end-statuses", // (Purify ends both before any Holy healing)
            "Freezing Spray: chilled, soaked", // "and then": its water waits for the next spell
        ]);
    }

    /// <summary>
    /// What a spell does is what the survey of the drafts found ("magic-content" 6 and 7): every kind of thing, whom it is for, when, how much, how likely, for how long, which element or kinds of attack, on which
    /// condition. A part that is something else is a line too many here and one too few there. The plain hit isn't named there: a heading that names those struck has it.
    /// </summary>
    [Fact]
    public void ItDoesWhatTheSurveyFound()
    {
        // Null: the survey says nothing of it.
        var later = new Dictionary<string, string?>
        {
            // The survey found no turns there; N7 (GM7-8) gave it two.
            ["Glyph of Exposure: Exposed: the target, always, 2 t, start of each of target's next turns, 3 times"] = "Glyph of Exposure: Exposed: the target, always, start of each of target's next turns, 3 times",
            // What Burning takes when it strikes as Fire is GM7-46's.
            ["Prismatic Bolt: The status of the element it strikes as: the target, 30 %, 2 t, 15 %"] = "Prismatic Bolt: The status of the element it strikes as: the target, 30 %, 2 t",
            // What Burning takes each turn: N1 and N2 (GM7-8).
            ["Summon - Greater Fire Spirit: Burning: whom the summon hits, 50 %, 2 t, 15 %"] = "Summon - Greater Fire Spirit: Burning: whom the summon hits, 50 %, 2 t",
            ["Summon - Fire Elemental: Burning: whom the summon hits, 40 %, 2 t, 15 %"] = "Summon - Fire Elemental: Burning: whom the summon hits, 40 %, 2 t",
            ["Flame Blade: Burning: whom the charged blow hits, 20 %, 2 t, 15 %"] = "Flame Blade: Burning: whom the charged blow hits, 20 %, 2 t",
            ["Fireball: Burning: the target, 30 %, 2 t, 15 %"] = "Fireball: Burning: the target, 30 %, 2 t",
            ["Phoenix Ward: Burning: who attacks the bearer, 30 %, 2 t, 15 % of [X]"] = "Phoenix Ward: Burning: who attacks the bearer, 30 %, 2 t",
            ["Burning Ground: Burning: every enemy, 30 %, 2 t, 15 % of [X], as field"] = "Burning Ground: Burning: every enemy, 30 %, 2 t, as field",
            // Its text says "no Burning", so one they have already ends too (GM7-61).
            ["Phoenix Mantle: end-statuses: burning, chilled, frozen, on an ally or the caster"] = "Phoenix Mantle: end-statuses: chilled, frozen, on an ally or the caster",
            // Its fire leaves the caster 1 HP (GM7-65).
            ["Immolate: hp-price: 3 % of max. HP, start of each of caster's turns, 3 turns, never the last HP"] = "Immolate: hp-price: 3 % of max. HP, start of each of caster's turns, 3 turns",
            // A boss that resists being turned to stone is Cracked at once (GM7-71).
            ["Turn to Stone: Cracked: the target, always, 2 stacks, 3 t, if a boss resists it"] = null,
            // So is one that can't be petrified again yet (GM7-74).
            ["Turn to Stone: Cracked: the target, always, 2 stacks, 3 t, if it can't be held again yet"] = null,
            // "Each enemy it strikes" is the second one too, whom its arc strikes.
            ["Summon - Lightning Elemental: Shocked: whom the summon strikes second, 40 %"] = null,
            // Every one it strikes: the survey names whose Frozen ends only by their being Frozen.
            ["Shatterstorm: end-statuses: frozen, if target is frozen, on every enemy"] = "Shatterstorm: end-statuses: frozen, if target is frozen",
            // For how long a Chill lasts where the draft doesn't say it: N6 and N8 (GM7-8).
            ["Permafrost Torrent: Chilled: every enemy, always, 2 t"] = "Permafrost Torrent: Chilled: every enemy, always",
            ["Frozen Tomb: Chilled: the target, always, 2 stacks, 2 t, if a boss resists it"] = "Frozen Tomb: Chilled: the target, always, 2 stacks, if a boss resisted",
            // Who has thawed can't be Chilled; what puts Frozen on them itself has to pass by nothing (BattleSpellHitsTests holds it).
            ["The Unending Winter: Frozen: every enemy, always"] = "The Unending Winter: Frozen: every enemy, always, even on one just thawed",
            // The hit's: there is no other damage.
            ["Holy Bolt: Blessed: the caster, 20 %, 2 t, 15 % of the damage"] = "Holy Bolt: Blessed: the caster, 20 %, 2 t, 15 %",
            // On whom it waits, and for how long: as the Armor and the shield beside it, which the survey does tell of; the shield's for the same attacks.
            ["Ice Shield: trigger: to self, attackKinds [melee, ranged], turns 3, uses 2"] = null,
            ["Icebound Aegis: trigger: to self, turns 3"] = null,
            ["Frost Armor: trigger: to ally, turns 3"] = null,
            // A creature of its own: N9.
            ["Summon - Greater Fire Spirit: summon: Greater Fire Spirit, Level 13"] = "Summon - Greater Fire Spirit: summon: Greater Fire Spirit, no level named",
        };
        // What no part has to say.
        string[] ordinary =
        [
            "Tsunami: reaction-changed: steam", // the reaction Water has with every Burning enemy
            "Greater Heal: reaction-changed: purify", // and Holy with every Hexed or Withered ally
        ];
        var records = Whole.SelectMany(one => SpellFindings.Of(one.Spell).Select(line => $"{one.Spell.Name}: {line}")).ToList();
        var unused = later.Keys.Except(records).ToList();
        records = [.. records.Select(line => later.TryGetValue(line, out var surveys) ? surveys : line).OfType<string>().Order(StringComparer.Ordinal)];
        var found = Whole.SelectMany(one => SpellSurvey.Lines[one.Spell.Name].Concat(Struck(one.Draft) is { } whom ? [$"damage: {whom}"] : []).Select(line => $"{one.Spell.Name}: {line}")).Order(StringComparer.Ordinal).ToList();
        var survey = found.Where(line => !ordinary.Contains(line)).ToList();
        Assert.True(survey.SequenceEqual(records), $"The survey found:\n{string.Join('\n', survey.Except(records))}\nThe records say instead:\n{string.Join('\n', records.Except(survey))}");
        Assert.Empty(unused);
        Assert.Empty(ordinary.Except(found));

        static string? Struck(SpellDrafts.Draft draft) => !draft.Whom.StartsWith("offensive, ", StringComparison.Ordinal) ? null
            : SideAndMarks().Replace(draft.Whom, "") switch { "one target" or "one target and the others" or "one target and every Soaked enemy" or "up to three enemies" or "all enemies (arcing)" => "the target", "all enemies" or "all enemies; defensive, all allies" => "every enemy", "random enemies" => "a random enemy", _ => null };
    }

    /// <summary>The survey is read to its last entry, and names the drafts' spells: 383 things that aren't in a table of their own, three of them two in one, nine that strike more than once, 43 ways to do more damage, 44 heals, 34 summons, 318 statuses, 103 percentages.</summary>
    [Fact]
    public void TheSurveyIsReadWhole()
    {
        var lines = SpellSurvey.Lines.SelectMany(spell => spell).ToList();
        int Of(string kind) => lines.Count(line => line.StartsWith(kind + ": ", StringComparison.Ordinal));
        Assert.Equal((9, 43, 44, 34, 34, 383 + 3 + 9 + 43 + 44 + 2 * 34 + 318 + 103), (Of("strikes"), Of("damage-more"), Of("heal"), Of("summon"), Of("summon-grows"), lines.Count));
        Assert.Subset(SpellDrafts.All.Select(draft => draft.Name).ToHashSet(), SpellSurvey.Lines.Select(spell => spell.Key).ToHashSet());
    }

    /// <summary>
    /// Whatever is otherwise in a record is seen by <see cref="ItDoesWhatTheSurveyFound"/>: each field of each part, of its effect and of its conditions, set or not, with another value or without its own; each part left out; a
    /// hit behind what goes by it. So a kind of part whose words don't tell all of it fails here, before a spell can be wrong in just that.
    /// </summary>
    [Fact]
    public void NothingInARecordGoesUnseen()
    {
        var unseen = new List<string>();
        foreach (var (_, spell) in Whole)
        {
            string Found(Spell one) => string.Join("\n", SpellFindings.Of(one).Order(StringComparer.Ordinal));
            var before = Found(spell);
            foreach (var (what, parts) in Otherwise(spell.Parts))
                if (Found(spell with { Parts = [.. parts.Cast<SpellPart>()] }) == before)
                    unseen.Add($"{spell.Name}: parts{what}");
        }
        Assert.True(unseen.Count == 0, string.Join('\n', unseen));
    }

    /// <summary>What <see cref="NothingInARecordGoesUnseen"/> tries: each field, however deep it lies.</summary>
    [Fact]
    public void EachFieldOfARecordIsTried() => Assert.Equal(
        [
            "[0].to another", "[0].to not set", "[0].when set", "[0].chance set", "[0].percent set", "[0].damagePercent set", "[0].strikes another", "[0].strikes not set", "[0].penetration set",
            "[0].ignores one more", "[0].ignores without barriers", "[0].ignores not set", "[0].element set",
            "[0].more[0].percent another", "[0].more[0].when.status set", "[0].more[0].when.without set", "[0].more[0].when.hpBelowPercent set", "[0].more[0].when.races set", "[0].more[0].when.noBuff another",
            "[0].more[0].when.noBuff not set", "[0].more[0].when.defeated set", "[0].more[0].when.resisted set", "[0].more[0].when.attackKinds set", "[0].more[0].when.resting set", "[0].more[0].when not set", "[0].more[0].per set", "[0].more[0].status set",
            "[0].more[0].every set", "[0].more[0].most set", "[0].more[0] left out", "[0].more not set", "[0].reactionStrength set", "[0] left out",
            "[1].to another", "[1].to not set", "[1].when set", "[1].chance set", "[1].effect.target another", "[1].effect.amount another", "[1].turns set", "[1].more set", "[1].weakening set", "[1] left out",
            ": the hit last",
        ],
        Otherwise([
            new SpellPart.Damage { To = SpellPart.Target, Strikes = 2, Ignores = [SpellPart.Barriers], More = [new() { Percent = 20, When = new() { NoBuff = true } }] },
            new SpellPart.Lasting { To = SpellPart.Target, Effect = new StatPercent { Target = "speed", Amount = 5 } },
        ]).Select(other => other.What));

    /// <summary>A list of records with one thing of one of them otherwise, each thing in turn; one of them left out; the first one last.</summary>
    static IEnumerable<(string What, IReadOnlyList<object> List)> Otherwise(IReadOnlyList<object> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            foreach (var (what, record) in Otherwise(list[i]))
                yield return ($"[{i}]{what}", [.. list.Take(i), record, .. list.Skip(i + 1)]);
            yield return ($"[{i}] left out", [.. list.Take(i), .. list.Skip(i + 1)]);
        }
        if (list is [SpellPart.Damage hit, _, ..])
            yield return (": the hit last", [.. list.Skip(1), hit]);
    }

    /// <summary>A record with one of its fields otherwise.</summary>
    static IEnumerable<(string What, object Record)> Otherwise(object record)
    {
        var shape = RecordShape.Of(record.GetType());
        for (var i = 0; i < shape.Fields.Count; i++)
        {
            var (field, type) = (shape.Fields[i], record.GetType().GetProperty(shape.Fields[i].Name)!);
            var value = field.Get(record);
            var others = new List<(string What, object? Value)>();
            // A list has the type its field has, whatever it is made of here.
            object ListOf(IReadOnlyList<object> some)
            {
                var made = Array.CreateInstance(type.PropertyType.GetGenericArguments()[0], some.Count);
                for (var at = 0; at < some.Count; at++)
                    made.SetValue(some[at], at);
                return made;
            }
            switch (value)
            {
                case null:
                    others.Add((" set", Something(type.PropertyType)));
                    break;
                case bool or int or double or string:
                    others.Add((" another", value is bool yes ? !yes : value is int whole ? whole + 1 : value is double number ? number + 1 : value + "-another"));
                    break;
                case IReadOnlyList<string> words:
                    others.Add((" one more", ListOf([.. words, "another"])));
                    others.AddRange(words.Select((word, at) => ($" without {word}", (object?)ListOf([.. words.Where((_, one) => one != at)]))));
                    break;
                case IReadOnlyList<object> records:
                    others.AddRange(Otherwise(records).Select(other => (other.What, (object?)ListOf(other.List))));
                    break;
                default:
                    others.AddRange(Otherwise(value).Select(other => (other.What, (object?)other.Record)));
                    break;
            }
            if (value is not null && new System.Reflection.NullabilityInfoContext().Create(type).WriteState == System.Reflection.NullabilityState.Nullable)
                others.Add((" not set", null));
            foreach (var (what, other) in others)
            {
                var values = shape.Fields.Select(one => one == field ? other : one.Get(record)).ToArray();
                yield return ($".{field.JsonName}{what}", shape.Make(values, [.. values.Select(_ => true)]));
            }
        }
    }

    /// <summary>A value for a field that has none.</summary>
    static object Something(Type type) => type switch
    {
        _ when type == typeof(string) => "something",
        _ when type == typeof(bool?) => true,
        _ when type == typeof(int?) => 7,
        _ when type == typeof(double?) => 7.0,
        _ when type == typeof(IReadOnlyList<string>) => new[] { "something" },
        _ when type == typeof(SpellCondition) => new SpellCondition { Defeated = true },
        _ when type == typeof(IReadOnlyList<SpellMore>) => new[] { new SpellMore { Percent = 7 } },
        _ when type == typeof(IReadOnlyList<SpellPart>) => new SpellPart[] { new SpellPart.Drain { Percent = 7 } },
        _ => throw new InvalidOperationException($"what is a {type}?"),
    };
}
