using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

// Whom a fighter can choose, and who steps in between (GM5 step A8; the old opponents, redirectedTauntTarget and
// redirectedGuardTarget, combat.js 66–91 and 2409–2442).
public sealed partial class Battle
{
    /// <summary>The enemies a fighter can choose: those within its reach, but not one that only what strikes everybody can strike (<see cref="Untargetable"/>).</summary>
    public IEnumerable<Fighter> OpponentsOf(Fighter fighter) => WithinReachOf(fighter).Where(foe => !IsOutOfReach(foe));

    /// <summary>
    /// The enemies that what a fighter does to all of them reaches: the living of the other side, but not one its own summon hides, and with a duel on only
    /// the partner, whom nobody else can choose.
    /// </summary>
    internal IEnumerable<Fighter> WithinReachOf(Fighter fighter)
    {
        var partner = DuelPartnerOf(fighter);
        return FoesOf(fighter).Where(foe => !IsHidden(foe) && (partner is not null ? foe == partner : DuelPartnerOf(foe) is not { } other || other == fighter));
    }

    // A Summoner can't be chosen while one they called stands.
    bool IsHidden(Fighter fighter) =>
        _fighters.Any(other => other.Alive && other.SummonedBy == fighter.Id) && ClassEffects<UntargetableWhileOwnSummonAlive>(fighter).Any();

    // Whom the fighter duels: an enemy who stands and has the other half of the lock.
    Fighter? DuelPartnerOf(Fighter fighter)
    {
        foreach (var timed in fighter.Effects)
            if (timed.Effect is BattleEffect.Duel duel && Find(duel.Partner) is { Alive: true } partner && partner.Side != fighter.Side
                && partner.Effects.Any(other => other.Effect is BattleEffect.Duel back && back.Partner == fighter.Id))
                return partner;
        return null;
    }

    /// <summary>
    /// Whom what is meant for <paramref name="target"/> strikes: a taunt may draw it, the best armoured one's; then whoever is sworn to
    /// guard the one it is meant for takes it, or somebody steps in by chance, the one with the best chance. A draw is made where
    /// somebody could, and only once it is sure that the attack happens (fault 18).
    /// </summary>
    /// <param name="attack">What kind of attack it is; none: a skill, which only a taunt draws.</param>
    Fighter Redirected(Fighter attacker, Fighter target, HitKind? attack)
    {
        if (target.Side == attacker.Side)
            return target;
        if (OpponentsOf(attacker).Where(other => other != target && ClassEffects<TauntChance>(other).Any()).OrderByDescending(ArmorOf).FirstOrDefault() is { } taunter)
        {
            var (_, cause, _) = ClassEffects<TauntChance>(taunter).MaxBy(taunt => taunt.Effect.Amount);
            if (Roll(ClassEffects<TauntChance>(taunter).Max(taunt => taunt.Effect.Amount)))
                target = StepsIn(taunter, cause);
        }
        if (attack is not { } kind)
            return target;
        var able = OpponentsOf(attacker).Where(other => other != target).ToList();
        if (target.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.Guarded && able.Any(other => other.Id == timed.By)) is { } sworn)
            return StepsIn(Find(sworn.By!)!, Of(sworn));
        var best = able.SelectMany(other => ClassEffects<InterceptAllyAttackChance>(other).Where(guard => Guards(guard.Effect, other)).OrderByDescending(guard => guard.Effect.Amount).Take(1)
                .Select(guard => (Fighter: other, guard.Effect.Amount, guard.Cause)))
            .OrderByDescending(guard => guard.Amount).ThenByDescending(guard => ArmorOf(guard.Fighter)).Take(1).ToList();
        return best is [var guardian] && Roll(guardian.Amount) ? StepsIn(guardian.Fighter, guardian.Cause) : target;

        // One can be sworn to whoever called it alone, and against some kinds of attack.
        bool Guards(InterceptAllyAttackChance guard, Fighter by) =>
            guard.Amount > 0 && Counts(guard.AttackKinds, kind) && (!guard.OnlySummoner || by.SummonedBy == target.Id);

        double ArmorOf(Fighter fighter) => ValuesOf(fighter).Armor;

        Fighter StepsIn(Fighter other, Cause cause)
        {
            Tell(new SteppedIn(other.Id, target.Id, attacker.Id, cause));
            return other;
        }
    }

    // The user and the target fight each other alone for some turns of each; an older duel of either is over.
    void Challenge(Fighter user, Fighter target, double turns, Source source)
    {
        foreach (var (one, other) in new[] { (user, target), (target, user) })
        {
            End(one, timed => timed.Effect is BattleEffect.Duel);
            Put(one, Lasting(one, $"{source.Key}:duel", source.Cause.Name, new BattleEffect.Duel(other.Id), turns, user));
        }
    }

    // The user takes what is meant for an ally; whoever guarded them before no longer does.
    void Guard(Fighter user, Fighter ally, double turns, Source source)
    {
        End(ally, timed => timed.Effect is BattleEffect.Guarded);
        Put(ally, Lasting(ally, $"{source.Key}:ward", source.Cause.Name, new BattleEffect.Guarded(), turns, user));
    }
}
