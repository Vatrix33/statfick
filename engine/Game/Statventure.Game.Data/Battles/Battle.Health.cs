using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// HP and Mana gained and lost (GM5 steps A3 and A4; the old healHp, healingFactor and applyCombatDamage, combat.js 499–549 and
// 686–772). Everything that heals comes through Heal and everything that hurts through Soak, so a rule about healing or
// damage holds for all of it (GM5-6, GM5-7).
public sealed partial class Battle
{
    internal const int DamageRemembered = 30;

    /// <summary>
    /// Heals: <paramref name="amount"/> × the bonuses of what the fighter wears and, if <paramref name="healer"/> is known, of
    /// what they wear × the timed effects' for healing received and what a wounded healer's classes add for others; a fifth of
    /// it for an enemy; no more than is missing, but what is too much may become a barrier by the healer's classes. Nothing for
    /// the fallen and for a race that can't be healed. A Connected Balancer's wearer shares it first. Gives what came back.
    /// </summary>
    double Heal(Fighter fighter, double amount, Cause cause, Fighter? healer) => Healed(fighter, amount, cause, healer).Gain;

    /// <summary>The same, with all that came of it.</summary>
    Healing Healed(Fighter fighter, double amount, Cause cause, Fighter? healer)
    {
        if (!fighter.Alive || CantBeHealed(fighter))
            return default;
        var burden = TakeBurden(fighter, amount);
        amount = burden?.Kept ?? amount;
        var triage = healer is null || healer == fighter ? 0 : ClassTotal<LowHpHealingPercent>(healer, effect => IsWounded(healer, effect.ThresholdPercent) ? effect.Amount : 0);
        var healed = Math.Max(0, Math.Floor(amount * HealingFactor(fighter, healer) * Math.Max(0, 1 + (TimedOf(fighter).HealingPercent + triage) / 100)));
        if (fighter.Side == BattleSide.Enemies)
            healed = Math.Floor(healed / 5);
        var gain = Math.Max(0, Math.Min(MaximaOf(fighter).Hp - fighter.Sheet.Hp, healed));
        if (gain > 0)
        {
            SetHp(fighter, fighter.Sheet.Hp + gain);
            Tell(new HpRestored(fighter.Id, gain, cause, healer?.Id));
        }
        if (healer is not null && healed > gain)
            Ward(fighter, healed - gain, healer);
        var all = gain;
        if (burden is not null)
            Spread(fighter, burden, healing: true, ally => all += Heal(ally, burden.Each, cause, healer));
        return new(gain, all, healed - gain, healed > gain ? amount * (healed - gain) / healed : 0);
    }

    // What a healing had too much joins the barrier, up to a share of the maximum HP; one that is bigger already stays (GM5-8, fault 11).
    void Ward(Fighter fighter, double excess, Fighter healer)
    {
        foreach (var (ward, cause, _) in ClassEffects<OverhealBarrierPercent>(healer).ToList())
        {
            var barrier = Math.Min(Math.Floor(MaximaOf(fighter).Hp * ward.Amount / 100), fighter.Barrier + excess);
            if (barrier <= fighter.Barrier)
                continue;
            fighter.Barrier = barrier;
            Tell(new BarrierRaised(fighter.Id, barrier, cause));
        }
    }

    /// <summary>What a Connected Balancer takes off damage or healing: what its wearer keeps and what each ally gets.</summary>
    sealed record Burden(GameItem Item, double Removed, double Kept, IReadOnlyList<Fighter> Allies)
    {
        public double Each => Allies.Count > 0 ? Math.Floor(Removed / Allies.Count) : 0;
    }

    // A part that is shared never passes through another Balancer, so it can't loop or grow.
    Burden? TakeBurden(Fighter fighter, double amount)
    {
        if (_sharing || fighter.Traits.Inert || DefenseEffects<SharedBurden>(fighter).FirstOrDefault() is not { Effect: { } balancer } worn)
            return null;
        var removed = Math.Floor(Math.Max(0, amount) * Math.Clamp(balancer.Amount, 0, 100) / 100);
        return removed == 0 ? null : new(worn.Item, removed, Math.Max(0, Math.Floor(amount) - removed),
            [.. _fighters.Where(ally => ally.Alive && ally.Side == fighter.Side && ally != fighter && !ally.Traits.Inert)]);
    }

    void Spread(Fighter fighter, Burden burden, bool healing, Action<Fighter> give)
    {
        Tell(new BurdenShared(fighter.Id, burden.Removed, burden.Each, burden.Allies.Count, healing, Of(burden.Item)));
        if (burden.Each == 0)
            return;
        _sharing = true;
        foreach (var ally in burden.Allies)
            if (ally.Alive)
                give(ally);
        _sharing = false;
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

    /// <summary>Takes Mana, no more than there is. Gives what was taken.</summary>
    double TakeMana(Fighter fighter, double amount, Cause cause, Fighter? by)
    {
        var taken = Math.Min(fighter.Sheet.Mana, Math.Max(0, Math.Floor(amount)));
        if (taken > 0)
        {
            fighter.Sheet = fighter.Sheet with { Mana = JsNumbers.ToInt(fighter.Sheet.Mana - taken) };
            Tell(new ManaLost(fighter.Id, taken, cause, by?.Id));
        }
        return taken;
    }

    /// <summary>
    /// Damage of its own, no hit's: what is left of it hurts (<see cref="Soak"/>), and whoever is at 0 HP then falls
    /// (<see cref="Settle"/>). Gives the HP lost.
    /// </summary>
    double Lose(Fighter fighter, double amount, IReadOnlyList<string> elements, Cause cause, Fighter? by, bool pastGuards = false, double leaves = 0, bool shared = false)
    {
        if (!fighter.Alive)
            return 0;
        var lost = Soak(fighter, amount, elements, cause, by, pastGuards, leaves, shared);
        Settle(fighter, elements, by);
        return lost;
    }

    /// <summary>
    /// Damage as it arrives, whatever caused it, in the old order: a Connected Balancer's allies take their shares; a Warding
    /// Cord softens an enemy's first; barriers soak it, those that end soonest first; what would bring the fighter to 0 HP may
    /// be stopped by what it wears or drank, and else a Lich's Mana takes what is more than its HP but the last; the rest is HP.
    /// Then what is worn answers. Whether one at 0 HP falls is <see cref="Settle"/>'s, once the hit is over. Gives the HP lost,
    /// and with it what Mana took.
    /// </summary>
    /// <param name="pastGuards">Nothing shares, softens or soaks it (unreducible damage); what saves a life still does.</param>
    /// <param name="leaves">
    /// The HP it can't take from this one: with 1 it doesn't defeat them, so nothing has to save a life. A barrier is spent all the same. Where it can take nothing, nobody shares it and nothing is
    /// used up against it. An ally who shares it can fall by their part, as by any damage (GM7-76).
    /// </param>
    /// <param name="shared">It is a share of what somebody else took, by a link (<see cref="PassOn"/>).</param>
    double Soak(Fighter fighter, double amount, IReadOnlyList<string> elements, Cause cause, Fighter? by, bool pastGuards = false, double leaves = 0, bool shared = false)
    {
        amount = Math.Max(0, Math.Floor(amount));
        if (amount == 0 || !fighter.Alive || fighter.Sheet.Hp <= leaves && fighter.BarrierTotal == 0 || IsSheltered(fighter))
            return 0;
        if (!pastGuards && TakeBurden(fighter, amount) is { } burden)
        {
            amount = burden.Kept;
            Spread(fighter, burden, healing: false, ally => Lose(ally, OfNoHit(ally, burden.Each, elements), elements, Of(burden.Item), by));
        }
        // Damage without anybody's doing counts as an enemy's.
        var hostile = by?.Side != fighter.Side;
        if (!pastGuards && SoftenedBy(fighter, amount, hostile) is var (cord, left))
        {
            fighter.Tally = fighter.Tally.Mark(FighterTally.FirstHitSoftened);
            Tell(new DamageSoftened(fighter.Id, amount - left, Of(cord)));
            amount = left;
        }
        if (amount == 0)
            return 0;
        var last = new List<Last>();
        var absorbed = pastGuards ? 0 : Absorb(fighter, amount, last);
        var health = fighter.Sheet.Hp;
        amount = leaves > 0 ? Math.Min(amount - absorbed, Math.Max(0, health - leaves)) : amount - absorbed;
        // What a link moves to somebody else isn't taken here.
        var moved = pastGuards ? [] : MovedOff(fighter, amount, elements);
        amount -= moved.Sum(one => one.Amount);
        var saved = amount >= health ? SaviourOf(fighter, hostile) : null;
        var lich = saved is null && amount >= health && fighter.Sheet.Mana > 0 ? ClassEffects<LichManaBarrier>(fighter).Cast<Reaching<LichManaBarrier>?>().FirstOrDefault() : null;
        var diverted = lich is null ? 0 : Math.Min(fighter.Sheet.Mana, amount - (health - 1));
        var lost = Math.Max(0, saved is { Rises: false } holds ? health - holds.Hp : Math.Min(health, amount - diverted));
        SetHp(fighter, health - lost);
        if (lost + diverted > 0)
        {
            fighter.DamageSum += lost + diverted;
            fighter.DamageHistory = [.. fighter.DamageHistory.Concat(elements.Select(element => new DamageTaken(element, fighter.Turns))).TakeLast(DamageRemembered)];
        }
        Tell(new HpLost(fighter.Id, lost, absorbed, elements.ElementAtOrDefault(0), cause, by?.Id) { SecondElement = elements.ElementAtOrDefault(1), Shared = shared });
        if (diverted > 0)
            TakeMana(fighter, diverted, lich!.Value.Cause, by);
        if (saved is not null)
        {
            SetHp(fighter, saved.Hp);
            Tell(saved.Rises ? new RoseAgain(fighter.Id, saved.Hp, saved.Cause) : new Saved(fighter.Id, saved.Hp, saved.Cause));
            if (saved.Healing > 0)
                HealAs(saved.Healer ?? fighter, fighter, saved.Healing, saved.Cause);
        }
        // Who fell does nothing any more, though they rise again.
        if (saved is not { Rises: true })
            PlayLast(last);
        if (lost + diverted > 0 && fighter.Alive && saved is not { Rises: true })
        {
            AnswerDamage(fighter, lost + diverted, elements, by);
            AtMoment(fighter, SpellPart.Trigger.Hurt, amount: lost + diverted);
        }
        PassOn(fighter, lost + diverted, moved, elements, by);
        return lost + diverted;
    }

    // The Warding Cord that softens this damage, an enemy's first, and what it leaves of it; none: nothing does.
    (GameItem Cord, double Left)? SoftenedBy(Fighter fighter, double amount, bool hostile) =>
        hostile && amount > 0 && !fighter.Tally.Once.Contains(FighterTally.FirstHitSoftened) && ArtifactEffects<FirstHitGuardPercent>(fighter).FirstOrDefault() is { Effect: { } softens } worn
            ? (worn.Item, Math.Max(0, Math.Floor(amount * (1 - Math.Min(100, softens.Amount) / 100)))) : null;

    /// <summary>What keeps one from falling, and at how many HP: it holds on to them, or falls and <paramref name="Rises"/>.</summary>
    sealed record Saviour(double Hp, Cause Cause, bool Rises = false)
    {
        /// <summary>What it heals then, and for whom that counts.</summary>
        public double Healing { get; init; }
        public Fighter? Healer { get; init; }
    }

    // What saves from damage that is at least the HP left, in the old order (applyCombatDamage, 716–750). Against an enemy's a
    // Second Chance Locket, once a battle, then a Tough-Out's chance, every time; against all of it an Undying Draught, then a
    // spell's guard and a Phoenix Tonic, which are used up.
    Saviour? SaviourOf(Fighter fighter, bool hostile)
    {
        var health = fighter.Sheet.Hp;
        if (hostile && !fighter.Tally.Once.Contains(FighterTally.DeathSaved) && ArtifactEffects<DeathSave>(fighter).FirstOrDefault() is { Effect: { } locket } worn)
        {
            fighter.Tally = fighter.Tally.Mark(FighterTally.DeathSaved);
            return new(Math.Min(health, Math.Max(1, JsValues.ToInteger(locket.Amount, 1))), Of(worn.Item));
        }
        if (hostile && DefenseEffects<LethalSurviveChance>(fighter).FirstOrDefault() is { Effect: { Amount: > 0 } shield } held && Roll(shield.Amount))
            return new(1, Of(held.Item));
        if (fighter.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.Undying) is { } draught)
            return new(1, Of(draught));
        if (GuardedFromDefeat(fighter) is { } guarded)
            return guarded;
        if (fighter.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.RiseAgain) is not { Effect: BattleEffect.RiseAgain tonic } phoenix)
            return null;
        fighter.Effects = [.. fighter.Effects.Where(timed => !ReferenceEquals(timed, phoenix))];
        return new(Share(MaximaOf(fighter).Hp, Math.Max(0, tonic.Percent)), Of(phoenix), Rises: true);
    }

    // What of an amount the barriers soak up. What waited for the end of one that is used up by it is noted.
    double Absorb(Fighter fighter, double amount, List<Last> last)
    {
        if (_pastBarriersOf == fighter)
            return 0;
        var left = amount;
        foreach (var timed in fighter.Effects.Where(timed => timed.Effect is BattleEffect.TimedBarrier).OrderBy(timed => timed.Ends ?? int.MaxValue).ToList())
        {
            var barrier = ((BattleEffect.TimedBarrier)timed.Effect).Amount;
            var soaked = Math.Min(left, barrier);
            left -= soaked;
            // One used up is gone without a word: it did its work.
            fighter.Effects = [.. fighter.Effects.SelectMany<TimedEffect, TimedEffect>(other =>
                !ReferenceEquals(other, timed) ? [other] : soaked < barrier ? [other with { Effect = new BattleEffect.TimedBarrier(barrier - soaked) }] : [])];
            if (soaked == barrier)
                EndCompany(fighter, timed.Key, last);
        }
        var lasting = Math.Min(left, fighter.Barrier);
        fighter.Barrier -= lasting;
        return amount - left + lasting;
    }

    static void SetHp(Fighter fighter, double hp) => fighter.Sheet = fighter.Sheet with { Hp = JsNumbers.ToInt(hp) };

    static (double Hp, double Mana) MaximaOf(Fighter fighter) => (fighter.MaxHp ?? 0, fighter.MaxMana ?? 0);

    // A share of a maximum in percent: whole, and 1 at the least.
    static double Share(double maximum, double percent) => Math.Max(1, Math.Floor(maximum * percent / 100));

    internal bool CantBeHealed(Fighter fighter) => RaceEffects<HealingDisabled>(fighter).Any() || ClassEffects<HealingDisabled>(fighter).Any();

    // What the two wear does to it, an inert one wears nothing; and what lasts on the one who gives it.
    double HealingFactor(Fighter fighter, Fighter? healer)
    {
        static ActorSheet? Wearer(Fighter? of) => of is { Traits.Inert: false } ? of.Sheet : null;
        var given = healer is null ? 0 : ClassTotal<HealingGivenPercent>(healer, effect => effect.Amount);
        return Rules.Items.HealingFactor(Wearer(fighter), Wearer(healer), ReferenceEquals(healer, fighter)) * Math.Max(0, 1 + given / 100);
    }

    /// <summary>The effects of a kind on the artifacts the fighter wears, the first slot's first, each with its artifact.</summary>
    IEnumerable<(GameItem Item, T Effect)> ArtifactEffects<T>(Fighter fighter) where T : Effect =>
        fighter.Traits.Inert ? [] : Rules.Items.WornArtifacts(fighter.Sheet).SelectMany(item => item.Effects.OfType<T>().Select(effect => (item, effect)));

    IEnumerable<T> RaceEffects<T>(Fighter fighter) where T : Effect =>
        ActorRules.RaceOf(fighter.Sheet, Rules.Sheets)?.Passive.Effects.OfType<T>() ?? [];

    static Cause Of(GameItem item) => new(CauseKind.Item, item.Id, item.Name);
    static Cause Of(TimedEffect effect) => new(CauseKind.Effect, effect.Key, effect.Name);
}
