using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Tests;

/// <summary>
/// What a battle brings and how it ends (GM5 step A9) against the old battle in Node (Reference/old-game/battle-rewards.json;
/// Tools/OldGameOracle/modules/battle-rewards.cjs): battles fought to their end with the draws the old game took, every one of
/// them.
/// </summary>
public class OldRewardsTests
{
    [Fact]
    public void ABattleBringsWhatItDidInTheOldGame()
    {
        var wrong = new List<string>();
        var (scenes, steps, falls, found) = (0, 0, 0, 0);
        var outcomes = new SortedDictionary<BattleOutcome, int>();
        foreach (var (input, output) in OldGameReference.Load("battle-rewards").Cases)
        {
            scenes++;
            var name = input.GetProperty("name").GetString();
            try
            {
                var battle = Follow(input, output, line => wrong.Add($"{name}: {line}"), ref steps, ref falls);
                outcomes[battle.Outcome!.Value] = outcomes.GetValueOrDefault(battle.Outcome.Value) + 1;
                found += battle.Spoils.Loot.Count;
            }
            catch (InvalidOperationException error)
            {
                wrong.Add($"{name}: {error.Message}");
            }
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n" + string.Join("\n", wrong.Take(40)));
        Assert.Equal((140, "Victory 139, Defeat 1"), (scenes, string.Join(", ", outcomes.Select(one => $"{one.Key} {one.Value}"))));
        Assert.Equal((597, 442, 275), (steps, falls, found));
    }

    static Battle Follow(JsonElement input, JsonElement output, Action<string> differ, ref int steps, ref int falls)
    {
        var draws = new Queue<double>();
        double Draw() => draws.Count > 0 ? draws.Dequeue() : throw new InvalidOperationException("a draw the old game didn't take");
        var old = new Dictionary<string, Dictionary<string, JsonElement>>();
        var (battle, _) = OldScenes.Start(input, Draw);
        OldTurnsTests.Merge(old, output.GetProperty("start").GetProperty("fighters"));
        var actions = input.GetProperty("actions");
        foreach (var (step, state) in output.GetProperty("steps").EnumerateArray().Index())
        {
            void Same<T>(string what, T theirs, T ours)
            {
                if (!Equals(theirs, ours))
                    differ($"{step}: {what} {theirs}, port {ours}");
            }

            foreach (var draw in OldTurnsTests.Numbers(state.GetProperty("draws")))
                draws.Enqueue(draw);
            IReadOnlyList<BattleEvent> happened;
            if (actions[step].GetProperty("do").GetString() == "attack")
            {
                var foes = battle.FoesOf(battle.Current!).ToList();
                happened = battle.Attack(foes[actions[step].GetProperty("pick").GetInt32() % foes.Count]);
            }
            else
                happened = battle.EndTurn();
            steps++;
            falls += happened.OfType<Fell>().Count();
            Same("draws left", 0, draws.Count);

            OldTurnsTests.Merge(old, state.GetProperty("fighters"));
            foreach (var fighter in battle.Fighters)
            {
                double Old(string field) => old[fighter.Id].TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
                Same($"{fighter.Id}'s HP and Mana", battle.Outcome is null ? (Old("hp"), Old("mana")) : OldScenes.After(fighter, Old("hp"), Old("mana")), (fighter.Sheet.Hp, fighter.Sheet.Mana));
                Same($"{fighter.Id}'s meter", Old("counter"), fighter.Meter);
                Same($"{fighter.Id}'s kills", Old("combatKills"), fighter.Tally.Kills);
                Same($"{fighter.Id}'s damage", Old("damageTaken"), fighter.DamageSum);
                Same($"{fighter.Id}'s effects", old[fighter.Id].TryGetValue("effects", out var effects) && effects.ValueKind == JsonValueKind.Array ? effects.GetArrayLength() : 0, fighter.Effects.Count);
            }
            Same("log", string.Join(" / ", Rewards(state.GetProperty("log").EnumerateArray().Select(line => line.GetString()!))), string.Join(" / ", OldLinesOf(battle, happened)));

            Same("over", state.TryGetProperty("result", out var result), battle.Outcome is not null);
            if (battle.Outcome is null)
                continue;
            var spoils = battle.Spoils;
            Same("EXP in all", result.GetProperty("experience").GetDouble(), spoils.Experience);
            Same("silver in all", result.GetProperty("silver").GetDouble(), spoils.Silver);
            Same("loot", string.Join(" ", result.GetProperty("loot").EnumerateArray()), string.Join(" ", spoils.Loot.Select(loot => loot.Item)));
            int Coins(string kind) => result.GetProperty("purse").GetProperty(kind).GetInt32();
            Same("purse", new Purse { Silver = Coins("silver"), Gold = Coins("gold"), Platinum = Coins("platinum") }, battle.Fighters[0].Sheet.Purse);
            Same("EXP", string.Join(" ", result.GetProperty("earned").EnumerateArray()), string.Join(" ", battle.Fighters.Where(fighter => fighter.IsHero).Select(hero => hero.Sheet.Experience)));
        }
        return battle;
    }

    /// <summary>The old log's lines of rewards and of how the battle ended.</summary>
    internal static readonly Regex Told = new(" grants [0-9]+ EXP|finishes combat without|earns a victory|has defeated at least|^Victory|^Defeat");

    internal static IEnumerable<string> Rewards(IEnumerable<string> log) => log.Where(line => Told.IsMatch(line));

    /// <summary>The old game's sentences of that kind for what happened.</summary>
    internal static IEnumerable<string> OldLinesOf(Battle battle, IReadOnlyList<BattleEvent> happened)
    {
        // Only the reward's line has a Sparkling or Empowered enemy's full name.
        string L(string id) => Regex.Replace(battle.Find(id)!.Name, "^(Sparkling|Empowered) ", "");
        return happened.Select(one => one switch
        {
            KillCredited(var id, _, 3) => $"{L(id)} has defeated at least 3 enemies in one combat.",
            Paid(var id, var experience, var silver) => $"{battle.Find(id)!.Name} grants {experience} EXP and {ShopRules.FormatPrice(silver)}.",
            WonAlone(var id) => $"{L(id)} earns a victory with no living ally remaining.",
            WonUnhurt(var id) => $"{L(id)} finishes combat without taking damage.",
            BattleEnded(BattleOutcome.Victory, var experience, var silver) =>
                $"Victory — all enemies defeated.{(experience > 0 ? $" {experience} EXP earned." : "")}{(silver > 0 ? $" {ShopRules.FormatPrice(silver)} found." : "")}",
            BattleEnded(BattleOutcome.Defeat, _, _) => "Defeat — your party has fallen.",
            _ => null,
        }).OfType<string>();
    }
}
