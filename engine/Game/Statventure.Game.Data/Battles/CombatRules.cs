using Statventure.Game.Data.Items;
using static Statventure.Game.Data.Actors.JsNumbers;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// The battle's formulas (GM5 step A2; Docs/Game/Combat.md, "How it works"): the old <c>CombatRules</c>
/// (<c>old-game/scripts/combat-engine.js</c>), each a function of numbers alone, nothing drawn and nothing kept. Held to
/// the old module over grids and random numbers (<c>Reference/old-game/battle-formulas.json</c>). The Crit Rating's curve
/// and a critical hit's factor are <see cref="CritRules"/> (the shop shows them too), the levels'
/// <see cref="Actors.Levelling"/>, the turn meter step A3's.
/// </summary>
public static class CombatRules
{
    /// <summary>A percentage held to 0–100, anything that isn't a number 0 (the old <c>chance</c>).</summary>
    public static double Chance(double value) => Math.Min(100, Math.Max(0, OrZero(value)));

    /// <summary>
    /// The chance to hit, in percent: Accuracy against Evasion, <c>A / (A + E)</c>, rounded, 1–100 (<c>weaponHitChance</c>).
    /// Accuracy of twice the target's Evasion hits two times in three; 100 when both are 0.
    /// </summary>
    public static double HitChance(double accuracy, double evasion)
    {
        double attack = Math.Max(0, OrZero(accuracy)), defense = Math.Max(0, OrZero(evasion));
        return attack + defense <= 0 ? 100 : Math.Min(100, Math.Max(1, Round(100 * attack / (attack + defense))));
    }

    /// <summary>
    /// The chance of a critical hit for the next hit that lands, after <paramref name="misses"/> hits without one
    /// (<c>critChanceAfterMisses</c>): each such hit makes the next likelier and a critical one starts afresh, so over many
    /// hits the rate is <paramref name="chance"/>, but without long droughts and streaks.
    /// </summary>
    public static double CritChanceAfterMisses(double chance, int misses) =>
        chance <= 0 ? 0 : chance >= 100 ? 100 : Math.Min(100, MomentumStep(chance) * (misses + 1) * 100);

    static readonly double?[] MomentumSteps = new double?[101];

    /// <summary>
    /// How much each hit without a critical one adds (a share, not a percentage), for a chance rounded to whole percents: found
    /// by halving forty times, so that the long run's rate is the chance (<c>momentumStep</c>). Only sums, products and
    /// quotients, so the same on every machine. Kept once found; finding it twice at once gives the same.
    /// </summary>
    static double MomentumStep(double chance)
    {
        var percent = (int)Math.Min(100, Math.Max(0, Round(chance)));
        lock (MomentumSteps)
            return MomentumSteps[percent] ??= FindMomentumStep(percent);
    }

    static double FindMomentumStep(int percent)
    {
        double low = 0, high = percent / 100.0;
        for (var iteration = 0; iteration < 40 && percent > 0; iteration++)
        {
            var middle = (low + high) / 2;
            if (RateFor(middle) < percent / 100.0)
                low = middle;
            else
                high = middle;
        }
        return (low + high) / 2;
    }

    // The critical hits' long-run rate when the first hit's chance is the step, the second's twice it, and so on.
    static double RateFor(double step)
    {
        double none = 1, expected = 0;
        for (var attempt = 1; none > 1e-9; attempt++)
        {
            var p = Math.Min(1, step * attempt);
            expected += attempt * none * p;
            none *= 1 - p;
        }
        return 1 / expected;
    }

    /// <summary>
    /// What a blow of <paramref name="power"/> does (<c>damage</c>): times a critical hit's factor, less the resistance
    /// (−100 to 100 %), then through Armor, <c>× 100 / (100 + 2 × Armor)</c>, floored; at least 1 when anything is left
    /// after the resistance, else 0.
    /// </summary>
    public static double Damage(double power, double armor, double resistance = 0, bool critical = false, double criticalBonusPercent = 0)
    {
        var resisted = Math.Max(0, power) * CritRules.CriticalMultiplier(critical, criticalBonusPercent) * (1 - Math.Min(100, Math.Max(-100, resistance)) / 100);
        return resisted <= 0 ? 0 : Math.Max(1, Math.Floor(resisted * 100 / (100 + Math.Max(0, armor) * 2)));
    }

    /// <summary>A trap's damage: a share of maximum HP, at least 1, at most its cap (<c>trapDamage</c>).</summary>
    public static double TrapDamage(double maximumHp, double cap, double percent)
    {
        var maximum = Math.Max(0, OrZero(maximumHp));
        return maximum == 0 ? 0 : Math.Min(Math.Max(0, OrZero(cap)), Math.Max(1, Math.Floor(maximum * Math.Max(0, OrZero(percent)) / 100)));
    }

    /// <summary>A rune's share taken off damage: what is left, floored, and what it prevented (<c>runeReduction</c>).</summary>
    public static (double Damage, double Prevented) RuneReduction(double amount, double percent)
    {
        var damage = Math.Max(0, Math.Floor(OrZero(amount)));
        var reduced = Math.Floor(damage * (1 - Chance(percent) / 100));
        return (reduced, damage - reduced);
    }

    /// <summary>What a potion gives back: a flat amount and a share of the maximum, floored (<c>resourceRestore</c>).</summary>
    public static double Restored(double flat, double maximum, double percent) =>
        Math.Max(0, Math.Floor(OrZero(flat) + Math.Max(0, OrZero(maximum)) * Math.Max(0, OrZero(percent)) / 100));

    /// <summary>The Mana Meditate gives back: a fifth of the maximum, half of Mind and a fifth of Luck, floored (<c>meditate</c>).</summary>
    public static double Meditation(double maximumMana, double mind, double luck) =>
        Math.Max(0, Math.Floor(maximumMana * 0.2 + mind * 0.5 + luck * 0.2));

    /// <summary>The chance to escape, in percent, 5–100: 50, half of Speed and a fifth of Luck, less 0.4 of the enemies' Speed (<c>escape</c>).</summary>
    public static double EscapeChance(double speed, double luck, double enemySpeed) =>
        Math.Max(5, Chance(50 + speed * 0.5 + luck * 0.2 - enemySpeed * 0.4));

    /// <summary>
    /// The Armor of an enemy that wears neither armour nor a shield, its hide or bark (<c>naturalArmorForLevel</c>,
    /// combat.js 284–288): 20, and up to 40 more around Level 8, where young beasts met the strongest weapons for their
    /// level: 60 at Level 8, 20 from Level 18.
    /// </summary>
    public static double NaturalArmor(double level) =>
        Round(20 + 40 * Math.Max(0, 1 - Math.Abs(Math.Max(1, level) - 8) / 10));
}
