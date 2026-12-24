using Statventure.Game.Data.Battles;
using static Statventure.Game.Tests.ClassScenes;
namespace Statventure.Game.Tests;
public class ScratchNums
{
    [Fact]
    public void Print()
    {
        var foe = Carrying(Foe(worn: new() { PrimaryHand = Sword }), "consumable-mending-draught", "consumable-toxic-vial", "consumable-undying-draught");
        var table = Begun(Hero(), foe);
        var lines = new List<string>();
        table.UntilTurnOf(foe);
        Hurt(foe, foe.MaxHp!.Value / 2);
        var hero = table.Battle.Find("hero")!;
        lines.Add($"max {foe.MaxHp} hero {hero.MaxHp} hp {hero.Sheet.Hp} numbers {string.Join(" & ", table.Battle.OutlookOf(foe, hero))} back {string.Join(" & ", table.Battle.OutlookOf(hero, foe))} ap {table.Battle.ActionPointsOf(hero)} speeds {table.Battle.AttributesOf(hero).Speed} {table.Battle.AttributesOf(foe).Speed}");
        foreach (var e in table.Do(b => b.Use("consumable-mending-draught", foe), 0.999)) lines.Add(e.ToString());
        foreach (var e in table.Do(b => b.Use("consumable-toxic-vial", hero), 0.999)) lines.Add(e.ToString());
        foreach (var e in table.Do(b => b.Use("consumable-undying-draught", foe), 0.999)) lines.Add(e.ToString());
        for (var i = 0; i < 12; i++) foreach (var e in table.Do(b => b.EndTurn())) lines.Add(e.ToString());
        File.WriteAllLines("/tmp/claude-0/s/554588943032/scratchpad/work-mind/nums.txt", lines);
    }
}
