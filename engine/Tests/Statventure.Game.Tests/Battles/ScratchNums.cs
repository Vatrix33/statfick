using System.Diagnostics;
using Statventure.Game.Data.Battles;
using static Statventure.Game.Tests.ClassScenes;
namespace Statventure.Game.Tests;
public class ScratchNums
{
    [Fact]
    public void Print()
    {
        var lines = new List<string>();
        foreach (var items in new[] { 0, 1, 3, 6 })
        foreach (var each in new[] { 1, 3, 5, 10 })
        {
            string[] pack = ["consumable-toxic-vial", "consumable-titans-draught", "consumable-potion-of-health", "consumable-plague-bomb", "consumable-elixir-of-kinship", "consumable-paralytic-toxin"];
            pack = [.. pack.Take(items)];
            var foes = Enumerable.Range(0, each).Select(i => Carrying(Foe(id: $"foe{i}", worn: new() { PrimaryHand = Dagger, OffHand = Dagger }), pack));
            var heroes = Enumerable.Range(0, each).Select(i => Friend(id: $"hero{i}", worn: new() { PrimaryHand = Dagger, OffHand = Dagger }));
            var table = Begun([.. heroes, .. foes]);
            foreach (var one in table.Battle.Fighters) Hurt(one, one.MaxHp!.Value * 0.5);
            var battle = table.Battle.InTurnOf(table.Battle.Find("foe0")!, 5);
            var clock = Stopwatch.StartNew();
            var n = Mind.Choices(battle).Count;
            var first = clock.Elapsed.TotalMilliseconds;
            for (var i = 0; i < 5; i++) Mind.Choices(battle);
            lines.Add($"{each} each, {items} items: {n} choices, first {first:0.0} ms, then {(clock.Elapsed.TotalMilliseconds - first) / 5:0.0} ms");
            if (items == 3)
            {
                var (a, b) = (battle.Current!, battle.Find("hero0")!);
                void Time(string what, Action act)
                {
                    act();
                    var c = Stopwatch.StartNew();
                    for (var i = 0; i < 200; i++) act();
                    lines.Add($"    {what} {c.Elapsed.TotalMilliseconds / 200:0.000} ms");
                }
                Time("outlook", () => battle.OutlookOf(a, b));
                Time("values", () => battle.ValuesOf(a));
                Time("attributes", () => battle.AttributesOf(a));
                Time("context", () => battle.ContextOf(a));
                Time("loadout", () => battle.LoadoutOf(a));
                Time("numbers", () => battle.NumbersOf(a, battle.LoadoutOf(a).Primary, battle.ValuesOf(a)));
                Time("resistance", () => battle.ResistanceOf(a, "physical", false));
                Time("opponents", () => battle.OpponentsOf(a).ToList());
                Time("ap", () => battle.ActionPointsOf(a));
                Time("copy", () => battle.Copy());
                Time("next turn", () => { var ahead = battle.Ahead(); ahead.NextTurnOf(ahead.Find("foe0")!); });
                Time("ways of attack", () => battle.WaysOf(x => x.Attack(x.Find("hero0")!)).ToList());
                Time("ways of vial", () => battle.WaysOf(x => x.Use("consumable-toxic-vial", x.Find("hero0")!)).ToList());
            }
            File.WriteAllLines("/tmp/claude-0/s/554588943032/scratchpad/work-mind/nums.txt", lines);
        }
    }
}
