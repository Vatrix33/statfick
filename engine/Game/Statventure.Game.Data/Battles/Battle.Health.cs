using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

// HP and Mana gained and lost (GM5 step A3; the old healHp, healingFactor and applyCombatDamage, combat.js 499–523 and
// 686–760). Everything that heals comes through Heal and everything that hurts through Lose, so a rule about healing or
// damage holds for all of it (GM5-6, GM5-7). Step A4 adds to Lose what guards, saves and answers, and to both the Connected
// Balancer.
public sealed partial class Battle
{
    const int DamageRemembered = 30;

    /// <summary>
    /// Heals: <paramref name="amount"/> × the bonuses of what the fighter wears and, if <paramref name="healer"/> is known, of
    /// what they wear × the timed effects' for healing received; a fifth of it for an enemy; no more than is missing. Nothing
    /// for the fallen and for a race that can't be healed. Gives what came back.
    /// </summary>
    double Heal(Fighter fighter, double amount, Cause cause, Fighter? healer)
    {
        if (!fighter.Alive || CantBeHealed(fighter))
            return 0;
        var healed = Math.Max(0, Math.Floor(amount * HealingFactor(fighter, healer) * Math.Max(0, 1 + fighter.Timed.HealingPercent / 100)));
        if (fighter.Side == BattleSide.Enemies)
            healed = Math.Floor(healed / 5);
        var gain = Math.Max(0, Math.Min(MaximaOf(fighter).Hp - fighter.Sheet.Hp, healed));
        if (gain > 0)
        {
            SetHp(fighter, fighter.Sheet.Hp + gain);
            Tell(new HpRestored(fighter.Id, gain, cause, healer?.Id));
        }
        return gain;
    }

    /// <summary>Restores Mana, no more than is missing. Gives what came back.</summary>
    double RestoreMana(Fighter fighter, double amount, Cause cause)
    {
        var gain = fighter.Alive ? Math.Max(0, Math.Min(MaximaOf(fighter).Mana - fighter.Sheet.Mana, Math.Floor(amount))) : 0;
        if (gain > 0)
        {
            fighter.Sheet = fighter.Sheet with { Mana = JsNumbers.ToInt(fighter.Sheet.Mana + gain) };
            Tell(new ManaRestored(fighter.Id, gain, cause));
        }
        return gain;
    }

    /// <summary>
    /// Damage as it arrives, whatever caused it: barriers soak it, those that end soonest first, the rest is HP; at 0 the
    /// fighter falls. Gives the HP lost.
    /// </summary>
    double Lose(Fighter fighter, double amount, string? element, Cause cause, Fighter? by)
    {
        amount = Math.Max(0, Math.Floor(amount));
        if (amount == 0 || !fighter.Alive)
            return 0;
        var absorbed = Absorb(fighter, amount);
        var lost = Math.Min(fighter.Sheet.Hp, amount - absorbed);
        SetHp(fighter, fighter.Sheet.Hp - lost);
        if (lost > 0)
        {
            fighter.DamageSum += lost;
            if (element is not null)
                fighter.DamageHistory = [.. fighter.DamageHistory.TakeLast(DamageRemembered - 1), new(element, fighter.Turns)];
        }
        Tell(new HpLost(fighter.Id, lost, absorbed, element, cause, by?.Id));
        if (!fighter.Alive)
            Tell(new Fell(fighter.Id, by?.Id));
        return lost;
    }

    static double Absorb(Fighter fighter, double amount)
    {
        var left = amount;
        foreach (var timed in fighter.Effects.Where(timed => timed.Effect is BattleEffect.TimedBarrier).OrderBy(timed => timed.Ends ?? int.MaxValue).ToList())
        {
            var barrier = ((BattleEffect.TimedBarrier)timed.Effect).Amount;
            var soaked = Math.Min(left, barrier);
            left -= soaked;
            // One used up is gone without a word: it did its work.
            fighter.Effects = [.. fighter.Effects.SelectMany<TimedEffect, TimedEffect>(other =>
                !ReferenceEquals(other, timed) ? [other] : soaked < barrier ? [other with { Effect = new BattleEffect.TimedBarrier(barrier - soaked) }] : [])];
        }
        var lasting = Math.Min(left, fighter.Barrier);
        fighter.Barrier -= lasting;
        return amount - left + lasting;
    }

    static void SetHp(Fighter fighter, double hp) => fighter.Sheet = fighter.Sheet with { Hp = JsNumbers.ToInt(hp) };

    static (double Hp, double Mana) MaximaOf(Fighter fighter) => (fighter.MaxHp ?? 0, fighter.MaxMana ?? 0);

    // A share of a maximum in percent: whole, and 1 at the least.
    static double Share(double maximum, double percent) => Math.Max(1, Math.Floor(maximum * percent / 100));

    bool CantBeHealed(Fighter fighter) => RaceEffects<HealingDisabled>(fighter).Any();

    // Doctor's Orders' two bonuses (the larger alone on oneself), then each artifact's by itself (healingFactor).
    double HealingFactor(Fighter fighter, Fighter? healer)
    {
        double Worn<T>(Fighter wearer, Func<T, double> amount) =>
            wearer.Traits.Inert ? 0 : Rules.Items.WornDefenseItems(wearer.Sheet).SelectMany(item => item.Effects).OfType<T>().Sum(amount);
        double Artifacts<T>(Fighter wearer, Func<T, double> amount) where T : Effect =>
            ArtifactEffects<T>(wearer).Aggregate(1.0, (product, worn) => product * (1 + amount(worn.Effect) / 100));
        static double Received(HealingReceivedPercent effect) => JsValues.ToNumber(effect.Amount);
        static double Given(HealingGivenPercent effect) => JsValues.ToNumber(effect.Amount);

        var received = 1 + Worn<HealingReceivedPercent>(fighter, Received) / 100;
        var given = healer is null ? 1 : 1 + Worn<HealingGivenPercent>(healer, Given) / 100;
        var robe = ReferenceEquals(healer, fighter) ? Math.Max(given, received) : given * received;
        return robe * Artifacts<HealingReceivedPercent>(fighter, Received) * (healer is null ? 1 : Artifacts<HealingGivenPercent>(healer, Given));
    }

    /// <summary>The effects of a kind on the artifacts the fighter wears, the first slot's first, each with its artifact.</summary>
    IEnumerable<(GameItem Item, T Effect)> ArtifactEffects<T>(Fighter fighter) where T : Effect =>
        fighter.Traits.Inert ? [] : Rules.Items.WornArtifacts(fighter.Sheet).SelectMany(item => item.Effects.OfType<T>().Select(effect => (item, effect)));

    IEnumerable<T> RaceEffects<T>(Fighter fighter) where T : Effect =>
        ActorRules.RaceOf(fighter.Sheet, Rules.Sheets)?.Passive.Effects.OfType<T>() ?? [];

    static Cause Of(GameItem item) => new(CauseKind.Item, item.Id, item.Name);
    static Cause Of(TimedEffect effect) => new(CauseKind.Effect, effect.Key, effect.Name);
}
