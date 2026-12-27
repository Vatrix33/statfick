using System.Text.RegularExpressions;

namespace Statventure.Game.Tests;

/// <summary>
/// What the survey of the approved drafts found each spell to do (<c>Docs/Game/Survey/magic-content.md</c>, 6 and 7), which other scripts and hands made: a line for each thing, in its words, the kind before the
/// colon: "mana-burn: 50 % of the damage". <see cref="SpellFindings"/> says the same of a record.
/// </summary>
static partial class SpellSurvey
{
    /// <summary>The lines by the spell's name.</summary>
    public static ILookup<string, string> Lines => LazyLines.Value;

    static readonly Lazy<ILookup<string, string>> LazyLines = new(() =>
        Kinds.SelectMany(OneByOne).Concat(Strikes).Concat(More).Concat(Summons).Concat(Statuses).Concat(Percentages).ToLookup(line => line.Spell, line => Same(line.Line)));

    /// <summary>
    /// Two ways to say one thing. "Each one struck" is every enemy who wasn't missed, as every part of such a spell has it (GM7-4); "borrowed" says whose status it is, and no record needs that; "already" is nothing more,
    /// since every condition asks how it was before the spell; nor is "after the damage", where every spell's statuses come (Combat.md, "A spell strikes").
    /// </summary>
    static string Same(string line) => line.Replace("each one struck (every target of an all-enemies spell)", "every enemy", StringComparison.Ordinal).Replace("each one struck", "every enemy", StringComparison.Ordinal)
        .Replace(", borrowed", "", StringComparison.Ordinal).Replace("if target already has", "if target has", StringComparison.Ordinal)
        .Replace(", after the damage", "", StringComparison.Ordinal);

    /// <summary>Two of a kind in one line, "70 % of [X], 1, on one other enemy at random / 50 % of [X], …", are two lines.</summary>
    static IEnumerable<(string Spell, string Line)> OneByOne((string Spell, string Line) found) =>
        found.Line.Split(": ", 2) is [var kind, var how] ? how.Split(" / ").Select(one => (found.Spell, $"{kind}: {one}")) : [found];

    static readonly string[] Text = File.ReadAllLines(Path.Combine(RaceOracle.Engine, "Docs", "Game", "Survey", "magic-content.md"));

    /// <summary>The lines of a chapter, its own headings aside.</summary>
    static IEnumerable<string> Chapter(string heading) => Text.SkipWhile(line => !line.StartsWith(heading + " ", StringComparison.Ordinal)).Skip(1)
        .TakeWhile(line => !(line.StartsWith('#') && line.TakeWhile(one => one == '#').Count() <= heading.TakeWhile(one => one == '#').Count()));

    static IEnumerable<string[]> Rows(string chapter) => Chapter(chapter).Where(line => line.StartsWith("| ", StringComparison.Ordinal)).Select(line => line.Split('|', StringSplitOptions.TrimEntries)[1..^1]);

    /// <summary>6.1: a row for each kind, with the spells that have it. The seven kinds whose row names another table are read there.</summary>
    static IEnumerable<(string Spell, string Line)> Kinds =>
        from row in Rows("### 6.1")
        where row[0].StartsWith('`') && !Elsewhere.Contains(row[0].Trim('`'))
        from found in Named(row[^1], int.Parse(row[1]))
        select (found.Spell, row[0].Trim('`') + (found.How.Length > 0 ? $": {found.How}" : "") + (row[0] == "`spell-damage-taken`" && OfAnElement.Contains(found.Spell) ? $", {WhateverItComesFrom}" : "")
            + (row[0] == "`stun`" && WeakenByAStun.Contains(found.Spell) ? $", {WhatABreathWeakens}" : ""));

    /// <summary>What a spell of <see cref="OfAnElement"/> has more in its line.</summary>
    public const string WhateverItComesFrom = "whatever it comes from";

    /// <summary>10.3: nine spells lower "Fire damage" and the like, not the damage of Fire spells: a weapon's and a status's too. Their row in 6.1 names them among those of spells.</summary>
    static readonly string[] OfAnElement = DamageOfAnElement().Match(string.Join('\n', Chapter("### 10.3"))).Groups["spells"].Value.Split([", ", " and "], StringSplitOptions.None);

    [GeneratedRegex(@"^- (?<spells>[^\n]+)\n  cut ""Fire damage"" and the like", RegexOptions.Multiline)]
    private static partial Regex DamageOfAnElement();

    /// <summary>What the stun of a <see cref="WeakenByAStun"/> has more in its line.</summary>
    public const string WhatABreathWeakens = "(D)";

    /// <summary>The survey marks what a Dragonbreath weakens by among the percentages (6.4) and leaves it out where that is a stun; their drafts say "Its weakening effect stays (a 10% chance to stun …".</summary>
    static readonly string[] WeakenByAStun = [.. SpellDrafts.All.Where(draft => WeakensByAStun().IsMatch(draft.Rule)).Select(draft => draft.Name)];

    [GeneratedRegex(@"\. Its weakening effect stays \(a \d+% chance to stun ")]
    private static partial Regex WeakensByAStun();

    static readonly string[] Elsewhere = ["damage", "damage-more", "heal", "stat-percent", "status", "summon", "summon-grows"];

    /// <summary>6.2: what strikes more than once.</summary>
    static IEnumerable<(string Spell, string Line)> Strikes => Named(StrikesMore().Match(string.Join('\n', Chapter("### 6.2"))).Groups["spells"].Value, 9).Select(found => (found.Spell, $"strikes: {found.How}"));

    [GeneratedRegex(@"with the whole \[X\] each time: (?<spells>[^\n]+)\.\n")]
    private static partial Regex StrikesMore();

    /// <summary>"Spellbreaker Lance (1, newest); Absolute Aether": so many spells, each with what it does, some twice.</summary>
    static IEnumerable<(string Spell, string How)> Named(string list, int spells)
    {
        var found = Spells().Matches(list).Select(match => (Spell: match.Groups["name"].Value, How: match.Groups["how"].Value)).ToList();
        Assert.Equal(list.Length, Spells().Matches(list).Sum(match => match.Length));
        Assert.Equal((list, spells), (list, found.Select(one => one.Spell).Distinct().Count()));
        return found;
    }

    [GeneratedRegex(@"(?<name>[^(;]+?)( \((?<how>([^()]|\([^()]*\))+)\))?(; |$)")]
    private static partial Regex Spells();

    /// <summary>6.5: what the damage grows by, and the heals: "**`damage-more`:** Spellbreaker Lance: +20 %, if target had no buff; …".</summary>
    static IEnumerable<(string Spell, string Line)> More =>
        from line in Chapter("### 6.5")
        let kind = MoreOrHeals().Match(line)
        where kind.Success
        from spell in line[kind.Length..].TrimEnd('.').Split("; ")
        let parts = spell.Split(": ", 2)
        select (parts[0], $"{kind.Groups["kind"].Value}: {parts[1]}");

    [GeneratedRegex(@"^\*\*`(?<kind>[a-z-]+)`:\*\* ")]
    private static partial Regex MoreOrHeals();

    /// <summary>7: whom a summon calls, and what every one of them gains of the power. What else each does is in 6.1, whom its hits put a status on in 6.3.</summary>
    static IEnumerable<(string Spell, string Line)> Summons
    {
        get
        {
            var grows = Growth().Match(string.Join('\n', Chapter("## 7."))).Groups["how"].Value;
            return Rows("## 7.").Where(row => row[0] != "Spell").SelectMany(row => new[] { (row[0], $"summon: {row[4]}"), (row[0], $"summon-grows: {grows}") });
        }
    }

    [GeneratedRegex(@"\[X\] of the cast: (?<how>[^(]+) \(SP29\)")]
    private static partial Regex Growth();

    /// <summary>6.3: the statuses, by status and by whom it is put on: "Exposed: the target, 15 %, 2 t".</summary>
    static IEnumerable<(string Spell, string Line)> Statuses
    {
        get
        {
            var status = "";
            foreach (var line in Chapter("### 6.3"))
                if (Status().Match(line) is { Success: true } heading)
                    status = heading.Groups["status"].Value;
                else if (Whom().Match(line) is { Success: true } whom)
                {
                    var spells = whom.Groups["spells"].Value.Split("; ");
                    Assert.Equal(int.Parse(whom.Groups["count"].Value), spells.Length);
                    foreach (var spell in spells)
                    {
                        var found = HowLikely().Match(spell);
                        Assert.True(found.Success, spell);
                        yield return (found.Groups["name"].Value, $"{status}: {whom.Groups["whom"].Value}, {found.Groups["how"].Value}");
                    }
                }
        }
    }

    [GeneratedRegex(@"^- \*\*(?<status>[^*]+)\*\*: \d+ spells$")]
    private static partial Regex Status();

    [GeneratedRegex(@"^  - \*(?<whom>[^*]+)\* \((?<count>\d+)\): (?<spells>.+)$")]
    private static partial Regex Whom();

    [GeneratedRegex(@"^(?<name>.+?) (?<how>(\d+ %|always)(, .+)?)$")]
    private static partial Regex HowLikely();

    /// <summary>6.4: attributes, Armor, Evasion, Accuracy, healing received and maximum HP: "evasion: every enemy, −15 %, 2 t (D)"; "(D)" marks what a Dragonbreath weakens by.</summary>
    static IEnumerable<(string Spell, string Line)> Percentages =>
        from row in Rows("### 6.4")
        where row[0] != "What"
        from found in Records(row)
        select found;

    static List<(string Spell, string Line)> Records(string[] row)
    {
        var found = row[2].Split(" <br> ").Select(some => some.Split(":* ", 2)).SelectMany(some => some[1].Split("; ").Select(spell => HowMuch().Match(spell))
            .Select(spell => (spell.Groups["name"].Value, $"{row[0]}: {some[0].TrimStart('*')}, {spell.Groups["how"].Value}"))).ToList();
        Assert.Equal((row[0], int.Parse(row[1])), (row[0], found.Count));
        return found;
    }

    [GeneratedRegex(@"^(?<name>.+?) (?<how>[+−]\d+ %.*)$")]
    private static partial Regex HowMuch();
}
