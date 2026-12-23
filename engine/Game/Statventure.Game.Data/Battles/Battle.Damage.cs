using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

// What makes damage larger or smaller, whatever deals it. Step A3 needs the artifacts' part, for poisons; step A4 brings the
// blow's.
public sealed partial class Battle
{
    /// <summary>
    /// The percentage an attacker's artifacts and its side's banner add to its damage against an enemy
    /// (<c>artifactDamagePercent</c>, combat.js 570–579).
    /// </summary>
    internal double ArtifactDamagePercent(Fighter? attacker, Fighter target)
    {
        if (attacker is null || attacker.Side == target.Side)
            return 0;
        double Sum<T>(Func<T, bool> applies, Func<T, double> amount) where T : Effect =>
            ArtifactEffects<T>(attacker).Where(worn => applies(worn.Effect)).Sum(worn => amount(worn.Effect));
        var (own, theirs) = (MaximaOf(attacker).Hp, MaximaOf(target).Hp);
        return _banners.GetValueOrDefault(attacker.Side).Damage
            + Sum<DamagePercentVsRace>(slayer => slayer.RaceIds.Contains(target.Sheet.Race ?? ""), slayer => slayer.Amount)
            + Sum<DamagePercentVsLowHp>(executioner => target.Sheet.Hp < theirs * executioner.ThresholdPercent / 100, executioner => executioner.Amount)
            + Sum<DamagePercentVsLargerMaxHp>(_ => theirs > own, giantsbane => giantsbane.Amount)
            + Sum<LowHpFury>(fury => attacker.Sheet.Hp < own * fury.ThresholdPercent / 100, fury => fury.Amount);
    }
}
