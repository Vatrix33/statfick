using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Tests;

/// <summary>
/// The old game's judgement of what a fighter could do (combat.js 5095–5383 and 5709–5823) over the port's battle, as far as
/// fighters without spells and classes need it: its fixed weights for each kind of effect, its blind spots with them. The port's own
/// (<see cref="Mind"/>) is measured against it. The order is the port's <see cref="Ranking"/>, which is the old one.
/// </summary>
static class OldJudgement
{
    /// <summary>The parts of a judgement: which of them are the old game's. Mana: what it is worth to one without spells, a part of the items'.</summary>
    [Flags]
    public enum Parts { None = 0, Attacks = 1, Items = 2, Stances = 4, Mana = 8, All = 15 }

    /// <summary>What the one whose turn it is would do, the best first: the parts asked for as the old game judged them, the others as the port does.</summary>
    public static IReadOnlyList<Choice> Choices(Battle battle, Parts old = Parts.All)
    {
        var ours = new Judgement(battle, battle.Current!);
        var attacks = (old.HasFlag(Parts.Attacks) ? Attacks(battle) : Mind.Attacks(ours)).ToList();
        return Ranking.Order([.. attacks, .. old.HasFlag(Parts.Items) ? Items(battle, old.HasFlag(Parts.Mana)) : Mind.Items(ours), .. old.HasFlag(Parts.Stances) ? Stances(battle, attacks) : Mind.Stances(ours, attacks)],
            Mind.SituationOf(ours) with { Pressure = old.HasFlag(Parts.Stances) ? Pressure(battle, battle.Current!) : ours.PressureNow });
    }

    static double Ratio(double value, double maximum) => Math.Clamp(value / Math.Max(1, maximum), 0, 1);
    static double Health(Fighter fighter) => Ratio(fighter.Sheet.Hp, fighter.MaxHp!.Value);
    static List<Fighter> Allies(Battle battle, Fighter fighter) => [.. battle.Fighters.Where(other => other.Alive && other.Side == fighter.Side)];
    static double Speed(Battle battle, Fighter fighter) => battle.ValuesOf(fighter).Attributes.Speed;

    /// <summary>What an attack does: the damage expected, what of it the target can lose, how likely it falls.</summary>
    static (double Expected, double Effective, double Kill, int Cost) Attack(Battle battle, Fighter attacker, Fighter target)
    {
        static List<(double Chance, double Damage)> Ways(StrikeOutlook strike)
        {
            var (hit, critical) = (strike.HitPercent / 100, strike.CriticalPercent / 100);
            return [(1 - hit, 0), (hit * (1 - critical), strike.Damage), (hit * critical, strike.CriticalDamage)];
        }
        var (hp, barrier) = ((double)target.Sheet.Hp, target.BarrierTotal);
        (double Hp, double Barrier) After((double Hp, double Barrier) left, double damage)
        {
            if (left.Hp <= 0)
                return left;
            var soaked = Math.Min(damage, left.Barrier);
            return (left.Hp - Math.Min(left.Hp, damage - soaked), left.Barrier - soaked);
        }
        var strikes = battle.OutlookOf(attacker, target);
        double expected = 0, effective = 0, kill = 0;
        foreach (var first in Ways(strikes[0]))
            foreach (var second in strikes.Count > 1 ? Ways(strikes[1]) : [(1, 0)])
            {
                var chance = first.Chance * second.Chance;
                var between = After((hp, barrier), first.Damage);
                var end = After(between, second.Damage);
                expected += chance * (first.Damage + (between.Hp > 0 ? second.Damage : 0));
                effective += chance * (hp - end.Hp + (barrier - end.Barrier) * 0.35);
                kill += end.Hp <= 0 ? chance : 0;
            }
        return (expected, effective, Math.Round(kill, 9), battle.LoadoutOf(attacker).Cost);
    }

    static double Threat(Battle battle, Fighter fighter, Fighter to)
    {
        var (expected, _, _, cost) = Attack(battle, fighter, to);
        return expected * Math.Max(1, Math.Floor(battle.ActionPointsOf(fighter) / cost)) * Math.Clamp(Speed(battle, fighter) / Math.Max(1, Speed(battle, to)), 0.65, 1.6)
            + fighter.Sheet.Level * 0.15;
    }

    static IEnumerable<Choice> Attacks(Battle battle)
    {
        var actor = battle.Current!;
        var foes = battle.FoesOf(actor).ToList();
        foreach (var target in foes.Where(foe => battle.WhyNotAttack(foe) is null))
        {
            var (_, effective, kill, cost) = Attack(battle, actor, target);
            var priority = Math.Min(14, Threat(battle, target, actor) / Math.Max(1, actor.MaxHp!.Value) * 12) + (1 - Health(target)) * 9 + kill * 36
                + (target.Effects.Any(timed => timed.Effect is BattleEffect.WeaponPowerTakenPercent { Amount: > 0 }) ? 3 : 0)
                - (target.Effects.Any(timed => timed.Effect is BattleEffect.Trap { Kind: TrapKind.Sentry }) ? Math.Min(8, actor.Sheet.Hp * 0.08) : 0)
                + (actor.Memory.Focus == target.Id ? 3 : 0) + (Allies(battle, actor).Any(ally => ally != actor && ally.Memory.Focus == target.Id) ? 2 : 0)
                + Math.Min(3, target.Meter / 300) - (target.Stunned ? 3 : 0);
            yield return new(ChoiceKind.Attack, null, target.Id, effective * 4 / cost + priority,
                new(cost) { Damage = effective, KillChance = kill, AtEnemy = true, TargetActsSoon = target.Meter > 750 });
        }
    }

    static double Pressure(Battle battle, Fighter fighter)
    {
        var allies = Allies(battle, fighter);
        double Weight(Fighter foe, Fighter ally) => (foe.Memory.Focus == ally.Id ? 3 : 1) * (0.55 + (1 - Health(ally)) * 1.5) * (1 + Math.Min(0.8, 100 / Math.Max(100, battle.ValuesOf(ally).Armor)));
        double Wait(Fighter one) => Math.Max(0.1, (1000 - Math.Min(999, one.Meter)) / Math.Max(1, Speed(battle, one)));
        return battle.FoesOf(fighter).Where(foe => Speed(battle, foe) > 0 || foe.Meter >= 1000).Sum(foe =>
        {
            var (expected, _, _, cost) = Attack(battle, foe, fighter);
            return expected * Math.Max(1, Math.Floor(battle.ActionPointsOf(foe) / cost)) * (Weight(foe, fighter) / Math.Max(1, allies.Sum(ally => Weight(foe, ally))))
                * (foe.Stunned ? 0.2 : 1) * Math.Clamp(Wait(fighter) / Wait(foe), 0.2, 1.25);
        });
    }

    static IEnumerable<Choice> Stances(Battle battle, List<Choice> attacks)
    {
        var actor = battle.Current!;
        if (battle.WhyNotGuard is not null || actor.Stance != Stance.None)
            yield break;
        double Behind(Action<Battle> stand)
        {
            var copy = battle.Copy();
            stand(copy);
            return Pressure(copy, copy.Find(actor.Id)!);
        }
        var (now, evade, guard) = (Pressure(battle, actor), Behind(copy => copy.Evade()), Behind(copy => copy.Guard()));
        var (health, kept) = (Health(actor), now - Math.Min(evade, guard));
        if (!(now >= actor.Sheet.Hp || health < 0.62 || battle.FoesOf(actor).Count() > Allies(battle, actor).Count || now > actor.MaxHp * 0.22) || kept < 0.45)
            yield break;
        var score = kept * 2 + (1 - health) * 12 + (now >= actor.Sheet.Hp ? 24 : 0) - (battle.ActionPoints == 2 && attacks.MaxBy(attack => attack.Score)?.Tactics.KillChance > 0.5 ? 24 : 0);
        if (score > 1)
            yield return new(ChoiceKind.Stance, evade <= guard ? "Evade" : "Guard", null, score, new(2));
    }

    static IEnumerable<Choice> Items(Battle battle, bool drinksMana)
    {
        var actor = battle.Current!;
        foreach (var id in actor.Sheet.GearOrEmpty.Items.Distinct())
        {
            if (battle.Rules.Items.Get(id)?.Consumable is not { } item)
                continue;
            var targets = item.Effects.Any(one => one.Recipient == AppliedEffect.Target) ? battle.FoesOf(actor) : item.Effects.Any(one => one.Recipient == AppliedEffect.FriendlyTarget) ? Allies(battle, actor) : [actor];
            foreach (var target in targets.Where(target => battle.WhyNotUse(id, target) is null))
            {
                double worth = 0;
                var (some, tactics) = (false, new Tactics(1) { AtEnemy = target.Side != actor.Side, TargetActsSoon = target.Meter > 750 });
                foreach (var one in item.Effects)
                    foreach (var bearer in one.Recipient switch { AppliedEffect.AllAllies => Allies(battle, actor), AppliedEffect.AllEnemies => [.. battle.FoesOf(actor)], AppliedEffect.Self => [actor], _ => [target] })
                    {
                        if (one.Effect is Heal or RestoreMana)
                        {
                            // What really comes back.
                            var after = battle.WaysOf(copy => copy.Use(id, copy.Find(target.Id))).First().After.Find(bearer.Id)!.Sheet;
                            var (hp, mana) = one.Effect is Heal ? (after.Hp - bearer.Sheet.Hp, 0) : (0, after.Mana - bearer.Sheet.Mana);
                            var (health, full) = (Health(bearer), Ratio(bearer.Sheet.Mana, bearer.MaxMana!.Value));
                            worth += hp * (1.6 + (1 - health) * 2.6) + (hp > 0 && health < 0.3 ? 18 : 0) + (drinksMana ? mana * (0.65 + (1 - full) * 1.2) * 0.35 : 0);
                            if (hp > 0 && health < tactics.RecipientHealth)
                                tactics = tactics with { RecipientHealth = health, RecipientMaxHp = bearer.MaxHp, SelfHeal = bearer == actor };
                            tactics = tactics with { Healing = tactics.Healing + hp, ManaRecovery = tactics.ManaRecovery || mana > 0, Support = tactics.Support || hp + mana > 0 };
                            some |= hp > 0 || drinksMana && mana > 0;
                            continue;
                        }
                        var value = Worth(battle, actor, bearer, one);
                        worth += value;
                        some |= value > 0;
                        if (value > 0 && one.DurationTurns is not null)
                            tactics = bearer.Side == actor.Side ? tactics with { Support = true } : tactics with { Control = true, FreshControl = true };
                    }
                if (some && !(tactics.Healing > 0 && tactics.RecipientHealth > 0.8))
                    yield return new(ChoiceKind.Item, id, target.Id, worth * 0.85, tactics);
            }
        }
    }

    // timedEffectUtility: a fixed weight for each percent and turn, nothing for what it doesn't know; the stuns' and the traps' beside it.
    static double Worth(Battle battle, Fighter actor, Fighter bearer, AppliedEffect applied)
    {
        var foe = bearer.Side != actor.Side;
        if (foe && bearer.Bears<BattleEffect.DebuffImmune>())
            return 0;
        var (sign, turns) = (foe ? -1 : 1, applied.DurationTurns ?? 1);
        return applied.Effect switch
        {
            StunChance e => -sign * (Threat(battle, bearer, actor) + battle.ActionPointsOf(bearer) * 1.5) * e.Amount / 100 * (bearer.Stunned ? 0.05 : 1),
            TrapSpring e => Trap(e.Amount, e.Cap), TrapSentry e => Trap(e.Amount, e.Cap), TrapSpellRune e => Trap(e.Amount), TrapTripwire e => Trap(e.Amount),
            TrapSmoke e => Trap(e.Amount), TrapFrostGlyph e => Trap(e.Amount), TrapGravityWell e => Trap(e.Amount), TrapWeightedNet => Trap(0),
            AllStatsPercent e => sign * e.Amount * turns * 0.7,
            StatPercent { Target: AttributeKeys.Mind or AttributeKeys.Vitality } => 0,
            StatPercent { Target: AttributeKeys.Speed } when Speed(battle, bearer) <= 0 || foe && Speed(battle, bearer) < Speed(battle, actor) * 0.3 => 0,
            StatPercent e => sign * e.Amount * turns * (e.Target is AttributeKeys.Strength or AttributeKeys.Dexterity or AttributeKeys.Intelligence ? 0.55 : e.Target == AttributeKeys.Speed ? 0.7 : 0.4),
            DefensePercent e => sign * e.Amount * turns * (0.35 + Math.Min(0.45, Threat(battle, battle.FoesOf(bearer).First(), bearer) / Math.Max(1, bearer.MaxHp!.Value))),
            SpellPowerPercent e => sign * e.Amount * turns * 0.65,
            SpellCostPercent e => sign * e.Amount * turns * (Ratio(bearer.Sheet.Mana, bearer.MaxMana!.Value) < 0.5 ? 0.8 : 0.3),
            HealingReceivedPercent e => sign * e.Amount * turns * (Health(bearer) < 0.6 ? 0.5 : 0.1),
            IncomingWeaponDamagePercent e => -sign * e.Amount * turns * 0.55,
            IncomingSpellDamagePercent e => -sign * e.Amount * turns * 0.4,
            OutgoingAttackDamagePercent e => sign * e.Amount * turns * 0.65,
            _ => 0,
        };
        double Trap(double amount, double cap = 0) => 9 + Math.Min(18, Math.Max(cap, actor.MaxHp!.Value * amount / 100));
    }
}
