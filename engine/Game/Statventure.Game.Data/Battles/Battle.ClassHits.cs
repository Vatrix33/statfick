using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

// What classes do to a blow and what it sets off (GM5 step A8; the class terms of the old strike, hurt, incomingDamageFactor,
// applyAttackHitEffects and applyNewClassWeaponEffects, combat.js 1842–1900, 2110–2275, 2317–2404 and 2612–2743). The first half
// only computes (GM5-P5), the second changes things.
public sealed partial class Battle
{
    /// <summary>A kind of hit as the data names it; what is neither blow nor spell has no name, and only what counts for everything counts for it.</summary>
    static string NameOf(HitKind kind) => kind switch { HitKind.Melee => "melee", HitKind.Ranged => "ranged", HitKind.Spell => "spell", _ => "" };

    static bool Counts(IReadOnlyList<string> attackKinds, HitKind kind) => attackKinds.Count == 0 || attackKinds.Contains(NameOf(kind));

    static bool IsWounded(Fighter fighter, double percent) => fighter.Sheet.Hp < MaximaOf(fighter).Hp * percent / 100;

    /// <summary>The marks on one that count for <paramref name="attacker"/>: their own, and those of their side that are shared.</summary>
    IEnumerable<BattleEffect.Mark> MarksOn(Fighter target, Fighter attacker) => target.Effects
        .Where(timed => timed.Effect is BattleEffect.Mark mark && (timed.By == attacker.Id || mark.Shared && timed.By is { } id && Find(id)?.Side == attacker.Side))
        .Select(timed => (BattleEffect.Mark)timed.Effect);

    // What multiplies a hit's power before the one sum: the marks, then what the classes have against some races and classes.
    double PreyFactor(Hit hit, Fighter target) =>
        MarksOn(target, hit.By).Aggregate(1.0, (factor, mark) => factor * (1 + mark.MoreDamage / 100))
        * (1 + (ClassTotal<DamagePercentVsClass>(hit.By, effect => IsOfClass(target, effect.ClassIds) ? effect.Amount : 0)
            + ClassTotal<DamagePercentVsRace>(hit.By, effect => IsOfRace(target, effect.RaceIds) ? effect.Amount : 0)) / 100);

    // What the classes add to the one sum for all a fighter does.
    double ClassDamagePercent(Hit hit, Fighter target) => hit.LuckPercent
        + ClassTotal<OutgoingAttackDamagePercent>(hit.By, effect => Counts(effect.AttackKinds, hit.Kind) ? effect.Amount : 0)
        + ClassTotal<OutgoingDamagePercentPerEnemy>(hit.By, effect => effect.Amount * Math.Min(FoesOf(hit.By).Count(), effect.MaximumEnemies))
        + ClassTotal<DamagePercentByUntouched>(hit.By, effect => Untouched(hit.By, effect.Amount, effect.CutoffPercent))
        + ClassTotal<LowHpFury>(hit.By, fury => IsWounded(hit.By, fury.ThresholdPercent) ? fury.Amount : 0)
        + ClassTotal<DamagePercentVsLowHp>(hit.By, effect => IsWounded(target, effect.ThresholdPercent) ? effect.Amount : 0)
        + ClassTotal<DamagePercentVsStunned>(hit.By, effect => target.Bears<BattleEffect.Stun>() || target.Turns > 0 && target.LastLostTurn == target.Turns ? effect.Amount : 0);

    // A percentage that shrinks with the damage taken in this battle, to nothing at a share of the maximum HP (1842–1845).
    static double Untouched(Fighter fighter, double most, double cutoffPercent) =>
        Math.Max(0, most) * Math.Max(0, 1 - fighter.DamageSum / Math.Max(1, MaximaOf(fighter).Hp * Math.Max(1, cutoffPercent) / 100));

    // World Ender: only a blow or a spell releases it.
    Reaching<NextDamageOverload>? OverloadOf(Hit hit) => hit.Kind is HitKind.Melee or HitKind.Ranged or HitKind.Spell && !hit.Settled && !hit.Toll && !hit.Charged
        ? ClassEffects<NextDamageOverload>(hit.By).Cast<Reaching<NextDamageOverload>?>().FirstOrDefault() : null;

    // World Saver: neither Armor nor resistance nor anything the target has lowers it; barriers still soak it.
    Reaching<NextDamageUnreducible>? UnreducibleBy(Hit hit) => hit.Kind is HitKind.Melee or HitKind.Ranged or HitKind.Spell && !hit.Settled && !hit.Toll && !hit.Charged
        ? ClassEffects<NextDamageUnreducible>(hit.By).Cast<Reaching<NextDamageUnreducible>?>().FirstOrDefault() : null;

    // The Armor Pierce the classes add to a hit.
    double ClassPierce(Hit hit) => (OverloadOf(hit)?.Effect.ArmorPiercePercent ?? 0)
        + (hit.OfWeapon ? ClassTotal<WeaponArmorPiercePercent>(hit.By, effect => WeaponFit.Fits(effect.WeaponType, hit.Weapon?.Item) ? effect.Amount : 0) : 0);

    // What the target's classes add to the damage it takes, one sum with the rest (1867–1880); against spells also their races'.
    double ClassTakenPercent(Hit hit, Fighter target) =>
        ClassTotal<IncomingAttackDamagePercent>(target, effect => Counts(effect.AttackKinds, hit.Kind) ? effect.Amount : 0)
        + ClassTotal<IncomingDamagePercentVsClass>(target, effect => IsOfClass(hit.By, effect.ClassIds) ? effect.Amount : 0)
        + ClassTotal<IncomingRaceDamagePercent>(target, effect => IsOfRace(hit.By, effect.RaceIds) ? effect.Amount : 0)
        + (hit.Kind == HitKind.Spell ? ClassTotal<IncomingSpellDamagePercentVsRace>(target, effect => IsOfRace(hit.By, effect.RaceIds) ? effect.Amount : 0) : 0)
        - (hit.Charged ? target.Effects.Where(timed => IsWardFor(timed, hit)).Sum(timed => ((IncomingAttackDamagePercent)((BattleEffect.Held)timed.Effect).Effect).Amount) : 0);

    // What makes so many hits against its bearer larger or smaller, this kind of hit among them.
    static bool IsWardFor(TimedEffect timed, Hit hit) => timed.Effect is BattleEffect.Held { Hits: not null, Effect: IncomingAttackDamagePercent taken } && Counts(taken.AttackKinds, hit.Kind);

    // What the attacker's classes add to a strike's own percentages (2633–2654).
    double StrikePercent(Fighter attacker, Fighter target, bool offHand) =>
        (target.Turns == 0 ? ClassTotal<WeaponDamageBeforeFirstTurnPercent>(attacker, effect => effect.Amount) : 0)
        + (!offHand && attacker.Turns == 1 && !attacker.Tally.Once.Contains(FighterTally.FirstAttackMade) ? ClassTotal<FirstAttackDamagePercent>(attacker, effect => effect.Amount) : 0)
        + (attacker.Classes.StruckLastTurn.Contains(target.Id) ? ClassTotal<RepeatTargetDamagePercent>(attacker, effect => effect.Amount) : 0)
        + ClassTotal<WeaponPowerPercentVsRace>(attacker, effect => IsOfRace(target, effect.RaceIds) ? effect.Amount : 0)
        + ClassTotal<WeaponPowerPercentVsClass>(attacker, effect => IsOfClass(target, effect.ClassIds) ? effect.Amount : 0)
        + ClassTotal<WeaponPowerPercentByUntouched>(attacker, effect => Untouched(attacker, effect.Amount, effect.CutoffPercent));

    // The factor a skill gives to all its user's blows and spells while it runs (focusedPowerMultiplier, 1760–1764).
    double FocusOf(Fighter fighter) => 1 + ClassTotal<OffensePowerPercent>(fighter, effect => Math.Max(0, effect.Amount)) / 100;

    // The percentage luck adds to a hit (the Joker's): a draw for whether it does, and one for how much.
    Hit WithLuck(Hit hit)
    {
        if (hit.Settled)
            return hit;
        foreach (var (effect, cause, _) in ClassEffects<RandomDamagePercent>(hit.By).ToList())
        {
            var luck = AttributesOf(hit.By).Luck;
            if (!Roll(luck * Math.Max(0, effect.ChancePerLuck)))
                continue;
            var least = luck * Math.Max(0, effect.MinimumPerLuck);
            var added = least + Draw() * Math.Max(0, luck * Math.Max(0, effect.MaximumPerLuck) - least);
            hit = hit with { LuckPercent = hit.LuckPercent + added };
            Tell(new PowerReleased(hit.By.Id, added, cause));
        }
        return hit;
    }

    // The power luck adds to a melee strike (the Brawler's), told as a share of the weapon's.
    double BrawlOf(Fighter attacker, Weapon weapon)
    {
        var added = 0.0;
        if (!IsRanged(weapon))
            foreach (var (effect, _, _) in ClassEffects<MeleeRandomBonusDamage>(attacker).ToList())
                if (Roll(effect.Chance))
                {
                    var least = Math.Max(0, Math.Floor(effect.Minimum));
                    added += least + Math.Floor(Draw() * (Math.Max(least, Math.Floor(effect.Maximum)) - least + 1));
                }
        return added;
    }

    // The Monk's calm: each spell that hurts may be lowered once more.
    double Calmed(Hit hit, Fighter target, double amount)
    {
        if (hit.Kind == HitKind.Spell)
            foreach (var (effect, _, _) in ClassEffects<IncomingSpellExtraReductionChance>(target).ToList())
                if (Roll(effect.Chance))
                    amount = Math.Floor(amount * (1 - Math.Max(0, effect.Amount) / 100));
        return amount;
    }

    // Elements that aren't lent by a god, a life or a death: what an Element Siphon drinks.
    static readonly string[] NotElemental = [Physical, "basic", "holy", "dark", "nature", "blood", "death"];

    // What the classes of both do as a hit has done damage (2214–2255), before anybody falls by it.
    void ClassesAnswer(Hit hit, Fighter target, double lost, Reaching<NextDamageUnreducible>? saver, Reaching<NextDamageOverload>? ender)
    {
        if (hit.By.Side != target.Side && hit.Magic)
        {
            if (hit.Elements.Any(element => !NotElemental.Contains(element)))
                foreach (var (effect, cause, _) in ClassEffects<ManaFromElementalSpellDamage>(target).ToList())
                    RestoreMana(target, lost * effect.Amount / 100, cause);
            foreach (var (effect, cause, _) in ClassEffects<ReflectSpellDamagePercent>(target).ToList())
                Lose(hit.By, ShareOf(Math.Floor(lost * effect.Amount / 100), hit.By, target, false, hit.Elements), hit.Elements, cause, target);
        }
        if (saver is { } saved)
            RunOut(hit.By, saved.Cause);
        if (ender is { } ended)
        {
            RunOut(hit.By, ended.Cause);
            TakeMana(target, lost * ended.Effect.ManaBurnPercent / 100, ended.Cause, hit.By);
        }
        if (hit.Kind is HitKind.Melee or HitKind.Ranged or HitKind.Spell)
            foreach (var mark in MarksOn(target, hit.By).Where(mark => mark.Advance > 0).ToList())
                foreach (var ally in AlliesOf(hit.By).Where(ally => ally != hit.By).ToList())
                    PushMeter(ally, mark.Advance);
        // What a skill has put on it for so many hits is a hit nearer its end. What a charge adds to a hit is none, and one for so many spells counts casts (IsOver).
        if (target.Effects.Any(IsStruck))
            target.Effects = [.. target.Effects.SelectMany<TimedEffect, TimedEffect>(timed =>
                !IsStruck(timed) ? [timed] : ((BattleEffect.Held)timed.Effect).Hits is > 1 and var hits ? [timed with { Effect = (BattleEffect.Held)timed.Effect with { Hits = hits - 1 } }] : [])];
        if (hit.OfWeapon)
            foreach (var (effect, cause, _) in ClassEffects<ArmorPercentOnWeaponHit>(target).ToList())
            {
                var before = target.Effects.FirstOrDefault(timed => timed.Key == cause.Id && timed.Effect is BattleEffect.DefensePercent)?.Effect is BattleEffect.DefensePercent now ? now.Amount : 0;
                Put(target, new(cause.Id, cause.Name, new BattleEffect.DefensePercent(DefenseKeys.Armor, Math.Min(Math.Max(0, effect.Maximum), before + Math.Max(0, effect.Amount)))) { By = target.Id });
            }

        bool IsStruck(TimedEffect timed) => !hit.Charged && IsWardFor(timed, hit) && !(IsForSpells(timed) && IsOf(_casting, hit));
    }

    // What the attacker's classes do as its strike lands, hurt or not: they drink of the damage, then the running skills' and the
    // passives' triggers, all their poison in one, then the echo of an Echo Knight (GM5-9: the strike's bonuses are in it). A strike
    // among those (ClassTrigger's check refuses it) isn't made: it would set itself off without an end.
    void ClassesStrike(Fighter attacker, Fighter target, Hit hit, bool offHand, double dealt, bool critical)
    {
        FeedByClasses(attacker, 0, dealt);
        var state = attacker.Classes;
        var fired = state.Running.Where(skill => !offHand && WeaponFit.Fits(skill.WeaponType, hit.Weapon?.Item)).Select(skill => (Cause: Of(skill), skill.Triggers))
            .Concat(state.Kit.Passives.Select(passive => (Cause: Of(passive), passive.Triggers)))
            .SelectMany(of => of.Triggers.Where(trigger => trigger.When == ClassTrigger.Hit || critical && trigger.When == ClassTrigger.CriticalHit).Select(trigger => (of.Cause, Trigger: trigger)))
            .Where(of => Holds(of.Trigger.While, attacker, hit.Weapon)).ToList();
        var toxins = fired.SelectMany(of => of.Trigger.Effects.Where(IsToxin).Select(applied => (of.Cause, Poison: (ClassPoison)applied.Effect, Turns: applied.DurationTurns ?? 1))).ToList();
        foreach (var (cause, trigger) in fired)
            Fire(attacker, target, trigger with { Effects = [.. trigger.Effects.Where(applied => !IsToxin(applied) && applied.Effect is not WeaponStrike)] }, cause);
        if (toxins.Count > 0 && target.Alive)
            Put(target, Lasting(target, $"poison:{attacker.Id}", toxins[0].Cause.Name, PoisonOf(attacker, toxins.Sum(toxin => toxin.Poison.Amount), toxins.Sum(toxin => toxin.Poison.PercentMaxHp)),
                toxins.Max(toxin => toxin.Turns), attacker));
        var echoes = ClassEffects<EchoWeaponHit>(attacker).Where(echo => echo.Effect.EveryHit || attacker.Classes.EchoTurn != attacker.Turns).ToList();
        if (dealt > 0 && target.Alive && attacker.Alive && echoes.Count > 0)
        {
            attacker.Classes = attacker.Classes with { EchoTurn = attacker.Turns };
            Hurt(hit with
            {
                Power = dealt * echoes.Sum(echo => echo.Effect.Amount) / 100, Elements = [hit.Weapon?.Item?.Element ?? Physical], Cause = echoes[0].Cause,
                Critical = false, SecondShare = 0, ArmorPierce = 0, Settled = true, Struck = [target],
            }, target);
        }

        static bool IsToxin(AppliedEffect applied) => applied is { Effect: ClassPoison, Recipient: AppliedEffect.Target };
    }

    // What a class, or a spell on them, heals one by of their weapon's damage.
    void FeedByClasses(Fighter attacker, double before, double after)
    {
        foreach (var (leech, cause, _) in ClassEffects<WeaponLifestealPercent>(attacker).ToList())
            Heal(attacker, Math.Floor(MoreOf(leech.Amount, before, after)), cause, attacker);
    }

    // A poison of a fighter's classes: nothing resists it, and it may take from its bearer's healing.
    BattleEffect.Poison PoisonOf(Fighter by, double amount, double percentMaxHp) =>
        new(Math.Max(0, amount), Math.Max(0, percentMaxHp), HealingPenalty: Math.Clamp(ClassTotal<PoisonHealingReductionPercent>(by, effect => effect.Amount), 0, 100));

    // Whoever was missed strikes back with the first weapon, once in each of their turns (the Fencer's).
    void Riposted(Fighter attacker, Fighter missed)
    {
        if (missed.Classes.RiposteTurn == missed.Turns || ClassEffects<Riposte>(missed).ToList() is not [var riposte, ..])
            return;
        missed.Classes = missed.Classes with { RiposteTurn = missed.Turns };
        var weapon = LoadoutOf(missed).Primary;
        var share = weapon.Item?.ElementShare;
        var element = weapon.Item?.Element ?? Physical;
        Hurt(new(NumbersOf(missed, weapon).Power * riposte.Effect.Amount / 100, share is null ? [element] : [element, share.Element], IsRanged(weapon) ? HitKind.Ranged : HitKind.Melee, missed, riposte.Cause)
        {
            CriticalPercent = weapon.Item?.CritDamage ?? 0, ArmorPierce = weapon.Item?.ArmorPierce ?? 0, SecondShare = share?.Percent ?? 0, Weapon = weapon,
        }, attacker);
    }

    // An attack that hit nothing gives Action Points back, once in each turn (the Gambit's), up to what a turn starts with.
    void Consoled(Fighter attacker)
    {
        var chances = ClassEffects<GambitMissRefundAp>(attacker).ToList();
        if (chances.Count == 0 || attacker.Classes.RefundTurn == attacker.Turns)
            return;
        attacker.Classes = attacker.Classes with { RefundTurn = attacker.Turns };
        GiveBack(attacker, chances.Sum(chance => chance.Effect.Amount), chances[0].Cause);
    }

    // Action Points given back to the one whose turn it is, up to what a turn starts with; more than that isn't lost.
    void GiveBack(Fighter fighter, double amount, Cause cause)
    {
        var gained = Math.Max(0, Math.Min(ActionPointsOf(fighter) - ActionPoints, amount));
        if (gained == 0 || _current != fighter.Id)
            return;
        ActionPoints += gained;
        Tell(new ActionPointsGained(fighter.Id, gained, cause));
    }
}
