using System.Text.Json;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Tests;

/// <summary>
/// The battle's formulas (<see cref="CombatRules"/>) against the old game's own module in Node, over grids and random
/// numbers (Reference/old-game/battle-formulas.json; Tools/OldGameOracle/modules/battle-formulas.cjs), and a few by hand.
/// </summary>
public class CombatRulesTests
{
    static double[] Port(string rule, JsonElement args)
    {
        double A(int index, double fallback = 0) => index < args.GetArrayLength() ? OldGameReference.Number(args[index]) : fallback;
        bool Flag(int index) => index < args.GetArrayLength() && args[index].GetBoolean();
        return rule switch
        {
            "weaponHitChance" => [CombatRules.HitChance(A(0), A(1))],
            "critChanceFromRating" => [CritRules.CritChanceFromRating(A(0))],
            // Luck, a bonus and the weapon's base, as a sheet adds them up.
            "weaponCritChance" => [CritRules.CritChanceFromRating(A(2) + Math.Max(0, A(0)) * 0.15 + A(1))],
            "critChanceAfterMisses" => [CombatRules.CritChanceAfterMisses(A(0), (int)A(1))],
            "criticalMultiplier" => [CritRules.CriticalMultiplier(Flag(0), A(1))],
            "damage" => [CombatRules.Damage(A(0), A(1), A(2), Flag(3), A(4))],
            "trapDamage" => [CombatRules.TrapDamage(A(0), A(1), A(2))],
            "runeReduction" => CombatRules.RuneReduction(A(0), A(1)) is var (damage, prevented) ? [damage, prevented] : [],
            "resourceRestore" => [CombatRules.Restored(A(0), A(1), A(2))],
            "meditate" => [CombatRules.Meditation(A(0), A(1), A(2))],
            "escape" => [CombatRules.EscapeChance(A(0), A(1), A(2))],
            _ => throw new InvalidOperationException($"no rule {rule}"),
        };
    }

    [Fact]
    public void EveryFormulaIsTheOldGames()
    {
        var wrong = new List<string>();
        var counts = new Dictionary<string, int>();
        foreach (var (input, output) in OldGameReference.Load("battle-formulas").Cases)
        {
            var rule = input.GetProperty("rule").GetString()!;
            // The turn meter is step A3's; the trap limit is the inventory's (the battle never read this one).
            if (rule is "nextTurn" or "trapLimit")
                continue;
            counts[rule] = counts.GetValueOrDefault(rule) + 1;
            double[] old = output.ValueKind == JsonValueKind.Object
                ? [OldGameReference.Number(output.GetProperty("damage")), OldGameReference.Number(output.GetProperty("prevented"))]
                : [OldGameReference.Number(output)];
            var port = Port(rule, input.GetProperty("args"));
            if (!old.SequenceEqual(port))
                wrong.Add($"{rule}{input.GetProperty("args")}: {string.Join(", ", old)}, port {string.Join(", ", port)}");
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n" + string.Join("\n", wrong.Take(20)));
        Assert.Equal(11, counts.Count);
        Assert.True(counts.Values.Sum() >= 1100, $"{counts.Values.Sum()} cases");
    }

    [Theory]
    [InlineData(0, 32)] // Level 1's
    [InlineData(1, 32)]
    [InlineData(5, 48)]
    [InlineData(8, 60)]
    [InlineData(12, 44)]
    [InlineData(17, 24)]
    [InlineData(18, 20)]
    [InlineData(100, 20)]
    public void AHideIsThickestAtLevelEight(double level, double armor) => Assert.Equal(armor, CombatRules.NaturalArmor(level));

    [Fact]
    public void MomentumKeepsTheChanceInTheLongRun()
    {
        // Every chance's chain of hits followed to its end: the mean hits to a critical one give the chance back.
        for (var chance = 1; chance < 100; chance++)
        {
            double none = 1, expected = 0;
            for (var misses = 0; none > 1e-12; misses++)
            {
                var p = CombatRules.CritChanceAfterMisses(chance, misses) / 100;
                Assert.InRange(p, 0, 1);
                expected += (misses + 1) * none * p;
                none *= 1 - p;
            }
            Assert.Equal(chance, 100 / expected, 0.0001);
        }
        Assert.Equal(0, CombatRules.CritChanceAfterMisses(0, 50));
        Assert.Equal(100, CombatRules.CritChanceAfterMisses(100, 0));
    }
}
