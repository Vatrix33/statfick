using System.Reflection;
using Statventure.Game.Data.Battles;
namespace Statventure.Game.Tests;
public class ScratchMind
{
    [Fact]
    public void Look()
    {
        var lines = new List<string>();
        var wanted = File.ReadAllLines("/tmp/claude-0/s/554588943032/scratchpad/work-mind/want.txt").Select(l => l.Split(' ')).ToList();
        foreach (var (input, output) in OldGameReference.Load("battle-ai-fights").Cases)
            foreach (var (step, battle, chosen) in OldMindTests.Moments(input, output))
                foreach (var w in wanted.Where(w => w[0] == input.GetProperty("name").GetString() && w[1] == step.ToString()))
                {
                    var actor = battle.Current!;
                    lines.Add($"== {w[0]} {step} {actor.Id} ap {battle.ActionPoints} chosen {chosen}");
                    foreach (var f in battle.Fighters)
                        lines.Add($"  {f.Id} hp {f.Sheet.Hp}/{f.MaxHp} meter {f.Meter:0} turns {f.Turns} speed {battle.AttributesOf(f).Speed} eff [{string.Join("; ", f.Effects.Select(e => e.Key + "@" + e.Ends))}] barrier {f.BarrierTotal}"
                            + " blows " + string.Join(" ", battle.FoesOf(f).Select(o => $"{o.Id}: " + string.Join("&", battle.OutlookOf(f, o).Select(k => $"n{k.Damage} c{k.CriticalDamage} h{k.HitPercent} cr{k.CriticalPercent:0}")))));
                    var j = new Judgement(battle, actor);
                    var prospect = typeof(Judgement).GetMethod("ProspectOf", BindingFlags.NonPublic | BindingFlags.Instance)!;
                    var pace = typeof(Judgement).GetMethod("PaceOf", BindingFlags.NonPublic | BindingFlags.Instance)!;
                    lines.Add("  pressure " + j.PressureNow);
                    foreach (var c in Mind.Items(j).Concat(Mind.Attacks(j)))
                    {
                        lines.Add($"  {c.Name} {c.Target} {c.Score:0.0} dmg {c.Tactics.Damage:0.0} kill {c.Tactics.KillChance}");
                        if (c.Name is null) continue;
                        var t = battle.Find(c.Target ?? actor.Id)!;
                        var after = battle.WaysOf(b => b.Use(c.Name, c.Target is null ? null : b.Find(c.Target))).First().After;
                        lines.Add($"     before {prospect.Invoke(j, [t, t])} {pace.Invoke(j, [t])}");
                        lines.Add($"     after  {prospect.Invoke(j, [t, after.Find(t.Id)!])} {pace.Invoke(j, [after.Find(t.Id)!])}");
                    }
                }
        File.WriteAllLines("/tmp/claude-0/s/554588943032/scratchpad/work-mind/look.txt", lines);
    }
}
