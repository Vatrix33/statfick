using System.Diagnostics;
using Statventure.Game.Data.Battles;
namespace Statventure.Game.Tests;
public class ScratchArena
{
    [Fact]
    public void Play()
    {
        var conf = File.ReadAllText("/tmp/claude-0/s/554588943032/scratchpad/work-mind/arena.conf").Split();
        var seeds = int.Parse(conf[0]);
        var lines = new List<string>();
        var kinds = conf[1].Split(',');
        foreach (var kind in kinds)
        {
            var (wins, fights, turns, hpLeft, partyLeft, steps, unfinished, items) = (0, 0, 0, 0.0, 0.0, 0, 0, 0);
            var per = new List<string>();
            var clock = Stopwatch.StartNew(); double thinking = 0, worst = 0;
            foreach (var (index, (input, _)) in OldGameReference.Load("battle-ai-fights").Cases.Index())
            {
                var won = 0;
                for (var seed = 1; seed <= seeds; seed++)
                {
                    var random = new System.Random(seed * 1000 + index);
                    var battle = OldScenes.Start(input, random.NextDouble).Battle;
                    var most = battle.Fighters.ToDictionary(f => f.Id, f => f.MaxHp!.Value);
                    var n = 0;
                    while (battle.Outcome is null && n++ < 600)
                    {
                        var actor = battle.Current!;
                        var how = kind[actor.Side == BattleSide.Enemies ? 1 : 0];
                        var t = clock.Elapsed.TotalMilliseconds;
                        var choice = how switch { 'o' => OldJudgement.Choices(battle).FirstOrDefault(), 'n' => Mind.Choices(battle).FirstOrDefault(),
                            'a' => OldJudgement.Choices(battle, OldJudgement.Parts.Attacks | OldJudgement.Parts.Stances).FirstOrDefault(),
                            _ => OldJudgement.Choices(battle, OldJudgement.Parts.Items).FirstOrDefault() };
                        var took = clock.Elapsed.TotalMilliseconds - t; thinking += took; worst = Math.Max(worst, took);
                        if (choice?.Kind == ChoiceKind.Item) items++;
                        Mind.Act(battle, choice);
                    }
                    steps += n;
                    File.AppendAllText("/tmp/claude-0/s/554588943032/scratchpad/work-mind/arena-log.txt", $"{kind} {index + 1} seed {seed} steps {n} {battle.Outcome} {clock.Elapsed.TotalMilliseconds:0} thinking {thinking:0} fighters {battle.Fighters.Count}\n");
                    fights++;
                    if (battle.Outcome is null) unfinished++;
                    var victory = battle.Outcome == BattleOutcome.Defeat;
                    if (victory) { wins++; won++; }
                    turns += battle.Fighters.Sum(f => f.Turns);
                    double Left(BattleSide side) => battle.Fighters.Where(f => f.Side == side && most.ContainsKey(f.Id)).Sum(f => (double)f.Sheet.Hp) / battle.Fighters.Where(f => f.Side == side && most.ContainsKey(f.Id)).Sum(f => most[f.Id]);
                    hpLeft += Left(BattleSide.Enemies); partyLeft += Left(BattleSide.Party);
                }
                per.Add($"{index + 1}:{won}");
            }
            lines.Add($"{kind} (party,enemies): fights {fights} enemies won {100.0 * wins / fights:0.0}% unfinished {unfinished} turns {1.0 * turns / fights:0.0} steps {1.0 * steps / fights:0.0} enemy hp left {100 * hpLeft / fights:0.0}% party {100 * partyLeft / fights:0.0}% items {1.0 * items / fights:0.00} think avg {thinking / steps:0.00} ms worst {worst:0} ms total {clock.Elapsed.TotalSeconds:0} s | {string.Join(" ", per)}");
            File.WriteAllLines("/tmp/claude-0/s/554588943032/scratchpad/work-mind/arena.txt", lines);
        }
    }
}
