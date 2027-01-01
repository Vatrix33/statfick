using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Screens.Battle;

namespace Statventure.Game.Tests;

/// <summary>
/// The log's sentences (GM5 step C3) against the old log: every battle recorded of the old game (Reference/old-game/battle-*.json) is
/// played with its draws, and what the port tells of each step is held against the old lines. GM5-14 mends the grammar and nothing else, so the
/// comparison is of the words without theirs, and of the names: what the old log calls "Enemy 1" has the name of that very fighter here (GM5-97), and
/// the "Adult Bear" beside its "Adult Bear 2" is "Adult Bear 1" (GM5-133).
/// Every old line that isn't told so is counted here by the reason. (The sentences themselves, letter by letter: BattleStoryTests.)
/// </summary>
public partial class OldStoryTests
{
    /// <summary>What happened in every recorded step the port plays as the old game did, with the old log's lines of it.</summary>
    static IEnumerable<(string Scene, Battle Battle, IReadOnlyList<BattleEvent> Happened, List<string> Log)> Steps(string module)
    {
        var beasts = OldGameReference.Load("battle-skills").Cases[0].Output.EnumerateArray().Select(OldScenes.Creature).ToList();
        foreach (var (input, output) in OldGameReference.Load(module).Cases)
        {
            if (!input.TryGetProperty("name", out var named) || output.ValueKind != JsonValueKind.Object || !output.TryGetProperty("start", out var start))
                continue;
            var (draws, dry, name) = (new Queue<double>(), false, named.GetString()!);
            double Draw()
            {
                if (draws.TryDequeue(out var draw))
                    return draw;
                dry = true;
                return 0.999;
            }
            void Expect(JsonElement state)
            {
                draws.Clear();
                foreach (var draw in state.TryGetProperty("draws", out var taken) ? OldTurnsTests.Numbers(taken) : [])
                    draws.Enqueue(draw);
            }
            Expect(start);
            var old = new Dictionary<string, Dictionary<string, JsonElement>>();
            OldTurnsTests.Merge(old, start.GetProperty("fighters"));
            var (battle, happened) = OldScenes.Start(input, Draw, OldScenes.RulesWith(input, beasts, OldScenes.OldItems), NameOf);
            foreach (var hero in battle.Fighters.Where(fighter => fighter.IsHero && old[fighter.Id].ContainsKey("hp")))
                hero.Sheet = hero.Sheet with { Hp = (int)old[hero.Id]["hp"].GetDouble(), Mana = old[hero.Id].TryGetValue("mana", out var mana) ? (int)mana.GetDouble() : 0 };
            bool Same(JsonElement state) => !dry && draws.Count == 0 && old.All(one => battle.Find(one.Key) is { } fighter && one.Value.TryGetValue("hp", out var hp) && hp.GetDouble() == fighter.Sheet.Hp)
                && state.TryGetProperty("current", out var current) && current.GetString() == battle.Current?.Id;
            static List<string> Log(JsonElement state) => [.. state.GetProperty("log").EnumerateArray().Select(line => line.GetString()!)];
            if (!Same(start))
                continue;
            yield return (name, battle, happened, Log(start));
            var (actions, step) = (input.GetProperty("actions"), -1);
            foreach (var state in output.GetProperty("steps").EnumerateArray())
            {
                var action = actions[++step];
                string? Text(string field) => action.TryGetProperty(field, out var value) ? value.GetString() : null;
                if (Text("do") is "values" or "forecast" || state.TryGetProperty("ok", out var done) && !done.GetBoolean())
                    continue;
                if (state.TryGetProperty("broke", out _))
                    break;
                Expect(state);
                while (battle.Waiting is not null)
                    battle.Answer(false);
                var actor = battle.Current!;
                var others = battle.Fighters.Where(other => other.Alive && other.Side == actor.Side && other != actor).ToList();
                Fighter? At(string field, List<Fighter> among) => action.TryGetProperty(field, out var at) && among.Count > 0 ? among[at.GetInt32() % among.Count] : null;
                var used = state.TryGetProperty("used", out var chosen) ? chosen.GetString() : Text("key");
                var skill = Text("do") == "skill" && used is not null ? actor.Classes.Kit.Skill(used) : null;
                var target = Text("target") is { } id ? battle.Find(id) : skill?.Target == ClassSkill.Ally || !action.TryGetProperty("pick", out _) ? At("friend", others)
                    : At("pick", [.. skill is null ? battle.FoesOf(actor) : battle.OpponentsOf(actor)]);
                try
                {
                    happened = Text("do") switch
                    {
                        "attack" => battle.Attack(target!),
                        "skill" => battle.UseSkill(used!, target, Text("option") ?? (action.TryGetProperty("any", out _) ? "attack" : null)),
                        "item" => battle.Use(used!, target),
                        "guard" => battle.Guard(),
                        "evade" => battle.Evade(),
                        "meditate" => battle.Meditate(),
                        "run" => battle.Run(),
                        _ => battle.EndTurn(),
                    };
                }
                // Where the port mends a rule on purpose the scenes part (OldBlowsTests and the others count why).
                catch (InvalidOperationException)
                {
                    break;
                }
                OldTurnsTests.Merge(old, state.GetProperty("fighters"));
                if (state.TryGetProperty("result", out _))
                {
                    yield return (name, battle, happened, Log(state));
                    break;
                }
                if (!Same(state))
                    break;
                yield return ($"{name} {step}", battle, happened, Log(state));
            }
        }
    }

    // Words without their grammar: every verb in one form, "You's" and "Your", "their" and "its" as one.
    static string Bare(string line) => Word().Replace(line.Replace("You's", "Your").ToLowerInvariant(), word => word.Value switch
    {
        "are" or "is" => "be",
        "has" => "have",
        "their" or "its" or "your" => "own",
        [.. var stem, 'i', 'e', 's'] => stem + "y",
        [.., 's', 's', 'e', 's'] or [.., 's' or 'c', 'h', 'e', 's'] => word.Value[..^2],
        [.., 's', 's'] => word.Value,
        [.. var stem, 's'] => stem,
        var other => other,
    });

    [GeneratedRegex("[a-z]+")]
    private static partial Regex Word();

    // Nothing of the old log's "Enemy 1", one that ends in s and one with a comma in it.
    static string NameOf(int enemy) => new[] { "Marauder", "Goblin Boss", "Harpy Huntress", "Gaian, Avatar of the Land" }[enemy % 4] + (enemy < 4 ? "" : $" {(char)('A' + enemy / 4)}");

    // The old line with everybody's own name. A comma that closes a name ("Gaian, Avatar of the Land, attacks") is grammar, so it is left out on either side.
    static string Known(string line, Battle battle) =>
        NumberedEnemy().Replace(line, enemy => battle.Find(char.IsDigit(enemy.Groups[1].Value[0]) ? $"enemy-{enemy.Groups[1].Value}" : enemy.Groups[1].Value)?.Name ?? enemy.Value);

    // The old line with the first of several of one name as it is called now, "Adult Bear 1": the old log numbered only those after it.
    static string Numbered(string line, Battle battle) => battle.Fighters.Where(fighter => fighter.Number == 1)
        .Aggregate(line, (text, first) => Regex.Replace(text, Regex.Escape(first.PlainName) + "(?! [0-9])", first.Name));

    static string Plain(string line, Battle battle) =>
        Bare(battle.Fighters.Select(fighter => fighter.Name).Where(name => name.Contains(", ")).Aggregate(line, (text, name) => text.Replace(name + ", ", name + " ")));

    [GeneratedRegex("(?:(?:Empowered|Sparkling) )*Enemy ([0-9]+|summon-[0-9]+)")]
    private static partial Regex NumberedEnemy();

    // A line of the port's about an enemy's HP as the old log had it, without the number and what a barrier kept off.
    static string Numberless(string line) => Numbers().Replace(line, "");

    [GeneratedRegex(@"[0-9.]+ (?=hp)| \([0-9.]+ absorbed\)")]
    private static partial Regex Numbers();

    [GeneratedRegex("(?<![0-9]) hp")]
    private static partial Regex Unsaid();

    [GeneratedRegex("^enemy ([0-9]+) lose hp ")]
    private static partial Regex Loser();

    // Why an old line isn't told in the same words, by what only that can be. The first that fits counts.
    static readonly (string Why, string Old)[] Otherwise =
    [
        ("the way to a settlement (GM4)", "^the party be carried"),
        ("a battle nobody moves in goes on (fault 19)", "^no counter can advance"),
        ("the first turn's AP are what there are", "turn — [0-9]+ ap"),
        ("a summon returns to where it came from", "return from where it wa summoned"),
        ("its companion is in the line before", "begin combat alongside an animal companion"),
        ("what a barrier keeps off is told", " (attack|suffer|lose) .*[0-9]+ (damage|hp|poison)"),
        ("nothing restored is no line", "restore (0 |)(hp|mana|[0-9]+ hp|[0-9]+ mana)"),
        ("a skill's Mana is told with its AP", " activate .* \\([0-9]+ ap\\)"),
        ("a poison and what else a flask does are one line", "(poison enemy|enemy [0-9]+ gain) "),
        ("several effects of one thing are one line", " gain .* for [0-9]+ turn"),
        ("it says whom it hurts", "deal [0-9]+ additional"),
        ("whose side, not who carries the banner", "^banner of king"),
        ("the last of a list has an \"and\"", "^(exalted kugelblitz|smoke trap|panacea|purging elixir|clarity draught) "),
        ("it says whose Mana", "^exalted sunder drain"),
        ("weapon power \"is\" higher", "weapon power \\+"),
        ("words", "sealed avalanche|correctly foretold|foretell that|shield own team|wrap you in a 18 hp|^own warden"),
        ("of what a boss loses whole no half is told (GM5-194)", "^paralytic toxin \\(half strength\\) root"),
        // The rules the port mends, where a battle goes on as the old one did.
        ("the fallen's spikes don't strike (fault 20)", " take [0-9]+ damage from .*(thornknot brooch|spiked armor)"),
        ("Lullaby stuns its target, not its user (GM5-6)", "be stunned by lullaby"),
        ("the Mana that was restored, not what could be", "^(you|enemy [0-9]+) exchange [0-9]+ hp for"),
        ("who steps in is struck at", "^(enemy|ally) [0-9]+ miss (enemy|ally) [0-9]+"),
        ("rewards by the mended rules", "^victory|grant [0-9]+ exp|finish combat without taking damage"),
        (Over, "enemy 1 be stunned and lose own turn"),
    ];

    const string Over = "a battle is over with the last fall";

    const string Counted = "an enemy's HP have their number (GM5-102)";

    const string First = "the first of one name has its number too (GM5-133)";

    const string Summed = "Action Points taken from the same turn add up (GM7-98)";

    /// <summary>What no sentence may be, whatever happens: an id in it, "You attacks", "1 turns", "a 80", a number that is none, no full stop.</summary>
    [GeneratedRegex(@"(enemy|ally|summon|item|status|artifact|weapon|armor|consumable)-[a-z0-9]|player|\b[Yy]ou (\w*[^s\W]s|is)\b|[Yy]ou's|\b1 (turns|allies|charges)\b|\ba (8|11|18)\d* |\ban (?!8|11|18)\d|  |NaN|∞|\d\.\d{3}|[^.!]$")]
    private static partial Regex Broken();

    [Fact]
    public void TheLogTellsWhatTheOldOneTold()
    {
        var (wrong, told, broken) = (new List<string>(), new List<string>(), new HashSet<string>());
        foreach (var module in new[] { "battle-turns", "battle-blows", "battle-items", "battle-rewards", "battle-classes", "battle-skills" })
        {
            var (lines, same) = (0, 0);
            var otherwise = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var (scene, battle, happened, log) in Steps(module))
            {
                var ours = BattleStory.Tell(battle, happened).Select(line => Plain(line.Text, battle)).ToList();
                // (The recorded scenes call what they lay on somebody "Scene defense-percent".)
                broken.UnionWith(BattleStory.Tell(battle, happened).Select(line => line.Text).Where(line => Broken().IsMatch(line) && !line.Contains("Scene ")));
                foreach (var line in log)
                {
                    lines++;
                    var (bare, known) = (Bare(line), Plain(Known(line, battle), battle));
                    if (ours.Remove(known))
                        same++;
                    else if (ours.Remove(Plain(Numbered(Known(line, battle), battle), battle)))
                        otherwise[First] = otherwise.GetValueOrDefault(First) + 1;
                    // Told in the same words, and how much it was (GM5-102).
                    else if (Unsaid().IsMatch(known) && ours.FindIndex(one => Numberless(one) == known) is >= 0 and var at)
                    {
                        ours.RemoveAt(at);
                        otherwise[Counted] = otherwise.GetValueOrDefault(Counted) + 1;
                    }
                    // Who lies already loses nothing more, and nobody does once it is over.
                    else if (Loser().Match(bare) is { Success: true } loser && (battle.Outcome is not null ? Over : battle.Find($"enemy-{loser.Groups[1].Value}") is { Alive: false } ? "the fallen lose nothing more (GM5-7)" : null) is { } lost)
                        otherwise[lost] = otherwise.GetValueOrDefault(lost) + 1;
                    else if (happened.Any(one => one is ActionPointsLost { Loss: ActionPointLoss.Roots }) && Regex.IsMatch(bare, "struggle against the binding root|turn — [0-9]+ ap"))
                        otherwise[Summed] = otherwise.GetValueOrDefault(Summed) + 1;
                    else if (Otherwise.FirstOrDefault(one => Regex.IsMatch(bare, one.Old)).Why is { } why)
                        otherwise[why] = otherwise.GetValueOrDefault(why) + 1;
                    else
                        wrong.Add($"{module} {scene}: {line}   [{string.Join(" / ", BattleStory.Tell(battle, happened).Select(one => one.Text))}]");
                }
            }
            told.Add($"{module}: {same} of {lines} lines, {string.Join(", ", otherwise.Select(one => $"{one.Key} {one.Value}"))}");
        }
        Assert.Equal([], broken);
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n{string.Join("\n", wrong.Take(60))}\n\n{string.Join("\n", told)}");
        Assert.Equal("""
            battle-turns: 4824 of 5253 lines, a battle is over with the last fall 3, a battle nobody moves in goes on (fault 19) 4, a summon returns to where it came from 16, an enemy's HP have their number (GM5-102) 189, nothing restored is no line 103, rewards by the mended rules 1, the fallen lose nothing more (GM5-7) 2, the first turn's AP are what there are 15, the way to a settlement (GM4) 3, weapon power "is" higher 9, what a barrier keeps off is told 67, whose side, not who carries the banner 16, words 1
            battle-blows: 10775 of 10966 lines, an enemy's HP have their number (GM5-102) 35, it says whose Mana 4, nothing restored is no line 5, the fallen's spikes don't strike (fault 20) 3, the first turn's AP are what there are 2, the last of a list has an "and" 7, the way to a settlement (GM4) 118, weapon power "is" higher 5, what a barrier keeps off is told 7, whose side, not who carries the banner 2, words 3
            battle-items: 7381 of 7488 lines, Action Points taken from the same turn add up (GM7-98) 2, a poison and what else a flask does are one line 53, nothing restored is no line 16, of what a boss loses whole no half is told (GM5-194) 1, several effects of one thing are one line 21, the first turn's AP are what there are 1, the last of a list has an "and" 9, what a barrier keeps off is told 4
            battle-rewards: 2355 of 2361 lines, rewards by the mended rules 2, the way to a settlement (GM4) 1, weapon power "is" higher 1, what a barrier keeps off is told 2
            battle-classes: 15119 of 15152 lines, an enemy's HP have their number (GM5-102) 6, its companion is in the line before 8, nothing restored is no line 7, rewards by the mended rules 4, the way to a settlement (GM4) 8
            battle-skills: 11744 of 11875 lines, Lullaby stuns its target, not its user (GM5-6) 5, a poison and what else a flask does are one line 2, a skill's Mana is told with its AP 43, it says whom it hurts 9, its companion is in the line before 8, nothing restored is no line 22, several effects of one thing are one line 5, the Mana that was restored, not what could be 6, the fallen's spikes don't strike (fault 20) 2, the first of one name has its number too (GM5-133) 4, the way to a settlement (GM4) 8, what a barrier keeps off is told 2, who steps in is struck at 2, words 13
            """, string.Join("\n", told));
    }
}
