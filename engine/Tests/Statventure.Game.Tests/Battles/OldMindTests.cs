using System.Text.Json;
using Statventure.Game.Data.Battles;

namespace Statventure.Game.Tests;

/// <summary>
/// What a fighter chooses (GM5 step A10) beside the old judgement in Node: sixty fights it played on both sides
/// (Reference/old-game/battle-ai-fights.json; Tools/OldGameOracle/modules/battle-ai-fights.cjs), each choice asked again from the
/// state the old game was in. Where the port chooses otherwise, each such place is counted by its reason.
/// </summary>
public class OldMindTests
{
    [Fact]
    public void ChoicesAreTheOldOnesButForWhatIsMended()
    {
        var told = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var lines = new List<string>();
        void Count(string what) => told[what] = told.GetValueOrDefault(what) + 1;
        foreach (var (input, output) in OldGameReference.Load("battle-ai-fights").Cases)
            foreach (var (step, battle, chosen) in Moments(input, output))
            {
                Count("asked");
                var was = Said(chosen);
                var old = OldJudgement.Choices(battle).FirstOrDefault();
                var said = Said(old, battle);
                var score = chosen.ValueKind == JsonValueKind.Null ? 0 : chosen[3].GetDouble();
                if (said != was || Math.Abs((old?.Score ?? 0) - score) > 1e-9 * Math.Max(1, score))
                {
                    Count(said != was ? "old otherwise" : "old score");
                    lines.Add("   " + string.Join("; ", battle.FoesOf(battle.Current!).Select(foe => battle.Current!.Id + ">" + foe.Id + ": " + string.Join(" & ", battle.OutlookOf(battle.Current!, foe).Select(o => $"n{o.Damage} c{o.CriticalDamage} hit{o.HitPercent} crit{o.CriticalPercent}")) + " back " + string.Join(" & ", battle.OutlookOf(foe, battle.Current!).Select(o => $"n{o.Damage} c{o.CriticalDamage} hit{o.HitPercent} crit{o.CriticalPercent}")))));
                    lines.Add($"{input.GetProperty("name").GetString()} {step} old {was} {score}, replica {said} {old?.Score} | {string.Join(" ", OldJudgement.Choices(battle).Take(3).Select(one => Said(one, battle) + " " + one.Score))}");
                }
                var ours = Mind.Choices(battle).FirstOrDefault();
                if (Said(ours, battle) == was)
                    Count("same");
                else
                {
                    var parts = new[] { OldJudgement.Parts.Attacks, OldJudgement.Parts.Items, OldJudgement.Parts.Stances }
                        .Where(part => Said(OldJudgement.Choices(battle, OldJudgement.Parts.All & ~part).FirstOrDefault(), battle) == Said(ours, battle)).ToList();
                    Count("otherwise by " + string.Join("/", parts));
                    lines.Add($"{input.GetProperty("name").GetString()} {step} NEW {was} -> {Said(ours, battle)} by {string.Join("/", parts)} | {string.Join(" ", Mind.Choices(battle).Take(3).Select(one => Said(one, battle) + " " + one.Score.ToString("0.0")))} | {string.Join(" ", OldJudgement.Choices(battle).Take(3).Select(one => Said(one, battle) + " " + one.Score.ToString("0.0")))}");
                }
            }
        File.WriteAllLines("/tmp/claude-0/s/554588943032/scratchpad/work-mind/choices.txt", lines);
        Assert.Fail(string.Join(", ", told.Select(one => $"{one.Key} {one.Value}")));
    }

    static string Said(JsonElement chosen) => chosen.ValueKind == JsonValueKind.Null ? "end"
        : $"{chosen[0].GetString()}:{chosen[1]}:{(chosen[1].ValueKind == JsonValueKind.String && chosen[2].ToString().Length == 0 ? "" : chosen[2])}";

    static string Said(Choice? choice, Battle battle) => choice is null ? "end" : $"{choice.Kind.ToString().ToLowerInvariant()}:{choice.Name}:{choice.Target ?? (choice.Kind == ChoiceKind.Item ? battle.Current!.Id : null)}";

    /// <summary>Every moment of a fight in which the old judgement chose: the battle as the old game had it, and its choice.</summary>
    internal static IEnumerable<(int Step, Battle Battle, JsonElement Chosen)> Moments(JsonElement input, JsonElement output)
    {
        var battle = OldScenes.Battle(input);
        var known = new Dictionary<string, Dictionary<string, JsonElement>>();
        var state = output.GetProperty("start");
        OldTurnsTests.Merge(known, state.GetProperty("fighters"));
        foreach (var (step, next) in output.GetProperty("steps").EnumerateArray().Index())
        {
            foreach (var (id, fields) in known)
                Take(battle.Find(id)!, fields);
            var moment = battle.InTurnOf(battle.Find(state.GetProperty("current").GetString()!)!, OldGameReference.Number(state.GetProperty("ap")));
            var chosen = next.GetProperty("chosen");
            // The old scenes go on in the turn of one who fell in it, until they end it.
            if (moment.Current!.Alive)
                yield return (step, moment, chosen);
            Remember(battle, moment, chosen);
            state = next;
            OldTurnsTests.Merge(known, state.GetProperty("fighters"));
        }
    }

    // What the actor remembers and has used up isn't in the record.
    static void Remember(Battle battle, Battle moment, JsonElement chosen)
    {
        if (chosen.ValueKind == JsonValueKind.Null)
            return;
        var actor = battle.Find(moment.Current!.Id)!;
        var kind = Enum.Parse<ChoiceKind>(chosen[0].GetString()!, ignoreCase: true);
        var target = chosen[2].GetString();
        actor.Memory = actor.Memory.Remember(new(kind, chosen[1].GetString(), target, 0, new(1) { AtEnemy = target is not null && battle.Find(target)!.Side != actor.Side }), actor.Turns, 0, 0);
        if (kind == ChoiceKind.Item)
            actor.Sheet = actor.Sheet with { Gear = actor.Sheet.GearOrEmpty.Without(chosen[1].GetString()!) };
    }

    static void Take(Fighter fighter, Dictionary<string, JsonElement> fields)
    {
        double Old(string field) => fields.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
        bool Once(string field) => fields.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.True;
        fighter.Sheet = fighter.Sheet with { Hp = (int)Old("hp"), Mana = (int)Old("mana") };
        (fighter.Meter, fighter.Turns) = (Old("counter"), (int)Old("turns"));
        fighter.Effects = fields.TryGetValue("effects", out var effects) && effects.ValueKind == JsonValueKind.Array ? [.. effects.EnumerateArray().Select(OldScenes.Timed)] : [];
        fighter.Barrier = Old("barrierHp") - (fighter.BarrierTotal - fighter.Barrier);
        var once = new[] { ("firstHitGuarded", "first-hit"), ("deathSaveUsed", "death-save"), ("wardensBellRung", "bell"), ("firstLightSpent", "first-strike") };
        fighter.Tally = FighterTally.None with
        {
            HitsWithoutCrit = (int)Old("critMisses"), CritsInARow = (int)Old("critChain"), CountedAttacks = (int)Old("fifthAttackCount"), EvadedPercent = Old("phantomStepBonus"),
            DefyChance = fields.TryGetValue("raceState", out var race) && race.TryGetProperty("deathSaveChance", out var chance) ? chance.GetDouble() : null,
            Once = [.. once.Where(one => Once(one.Item1)).Select(one => one.Item2)],
        };
    }
}
