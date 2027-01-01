using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

// The data's effects as they are put on somebody (GM5 step A5; the old applyEffects, recipientsFor and cureEffects, combat.js
// 3980–4040 and 4069–4255; Docs/Game/Survey/combat-rules-b.md, 1): an item's now, a spell's with GM7. An effect that lasts
// is turned into the battle's own (BattleEffect) here and nowhere else.
public sealed partial class Battle
{
    /// <summary>
    /// What effects come from: the key of those that last (the same source's same effect replaces the one before), the name a
    /// player sees, and whether they do half (a poison on a boss).
    /// </summary>
    sealed record Source(string Key, Cause Cause, bool Halved = false)
    {
        /// <summary>A factor on every number (a status's stacks and strength).</summary>
        public double Times { get; init; } = 1;

        /// <summary>A number of the source's: halves are rounded up, below 0 too, away from it (the old <c>halved</c>).</summary>
        public double Of(double amount) => (Halved ? Math.Sign(amount) * Math.Ceiling(Math.Abs(amount) / 2) : amount) * Times;

        /// <summary>What a skill's user foretells (<see cref="Foretellable"/>); empty: nothing.</summary>
        public string Foretelling { get; init; } = "";

        /// <summary>What it put on somebody before is only replaced by something better (<see cref="IsWorse"/>): a spell's, which another caster, or fewer ranks, may make weaker.</summary>
        public bool NeverWorse { get; init; }
    }

    /// <summary>The living of the fighter's own side, itself among them.</summary>
    IEnumerable<Fighter> AlliesOf(Fighter fighter) => _fighters.Where(other => other.Alive && other.Side == fighter.Side);

    // Puts one effect of a source on whoever it is for, one after another. A trap is laid around the one chosen, or the user.
    void Apply(Fighter user, Fighter? target, AppliedEffect applied, Source source)
    {
        if (TrapIn(applied.Effect) is { } trap)
        {
            if ((applied.Recipient == AppliedEffect.FriendlyTarget ? RecipientsOf(user, target, applied.Recipient).FirstOrDefault() : user) is not { } bearer)
                return;
            // Two of a kind wait side by side and go off one after the other (GM5-23), so each has a key of its own.
            var key = $"trap:{trap.Kind}";
            for (var number = 2; bearer.Effects.Any(other => other.Key == key); number++)
                key = $"trap:{trap.Kind}:{number}";
            Put(bearer, new(key, source.Cause.Name, LaidBy(user, trap)) { By = user.Id });
            return;
        }
        foreach (var recipient in RecipientsOf(user, target, applied.Recipient))
            Give(user, recipient, applied, source);
    }

    void Give(Fighter user, Fighter fighter, AppliedEffect applied, Source source)
    {
        var turns = source.Of(applied.DurationTurns ?? 1);
        switch (applied.Effect)
        {
            case Heal heal:
                HealAs(user, fighter, CombatRules.Restored(source.Of(heal.Amount), MaximaOf(fighter).Hp, source.Of(heal.MaxPercent)), source.Cause);
                return;
            case RestoreMana mana:
                RestoreMana(fighter, CombatRules.Restored(source.Of(mana.Amount), MaximaOf(fighter).Mana, source.Of(mana.MaxPercent)), source.Cause);
                return;
            case Cure cure:
                CureUpTo(fighter, Math.Max(1, JsValues.ToInteger(source.Of(cure.Amount), 1)), source.Cause, cure.PoisonFirst ? timed => timed.Effect is BattleEffect.Poison : null);
                return;
            case RootAp root:
                // Not halved for a boss, as nothing that takes Action Points is (Shocked, Topple, the traps).
                TakeNext(fighter, Math.Max(1, JsValues.ToInteger(root.Amount, 1)), ActionPointLoss.Roots, source.Cause);
                return;
            case StunChance stun:
                Stun(user, fighter, source.Of(stun.Amount), source.Cause, $"{source.Key}:stun", turns);
                return;
        }
        if (GiveOfClass(user, fighter, applied, source, turns))
            return;
        var after = applied.Aftermath.SelectMany(toll => LastingIn(toll.Effect, fighter, source).Select(effect => new Aftermath(effect, JsNumbers.ToInt(source.Of(toll.DurationTurns))))).ToList();
        foreach (var effect in LastingIn(applied.Effect, fighter, source))
        {
            var timed = Lasting(fighter, source.Key, source.Cause.Name, effect, turns, user) with { Aftermath = after };
            // Without a duration only hits end it (IncomingAttackDamagePercent).
            if (applied.DurationTurns is null)
                timed = timed with { Ends = null };
            Afflict(fighter, timed, source);
            // What follows, follows once.
            after = [];
        }
    }

    /// <summary>
    /// An effect of the data that lasts, in the battle's own terms, on this bearer (nobody: what everybody has, the weather's); a kind
    /// that isn't put on anybody for a while gives nothing (<see cref="AppliedEffect.Kinds"/> refuses those before).
    /// </summary>
    static IEnumerable<BattleEffect> LastingIn(Effect effect, Fighter? bearer, Source source)
    {
        double Of(double amount) => source.Of(amount);
        static IReadOnlyList<string>? Named(IReadOnlyList<string> kinds) => kinds.Count == 0 ? null : kinds;
        return effect switch
        {
            StatPercent e => [new BattleEffect.AttributePercent(e.Target, Of(e.Amount))],
            AllStatsPercent e => [new BattleEffect.AttributePercent(null, Of(e.Amount))],
            StatPermanentPercent e => [new BattleEffect.PermanentAttributePercent(e.Target, Of(e.Amount))],
            DefensePercent e => [new BattleEffect.DefensePercent(e.Target, Of(e.Amount))],
            DefensePermanentPercent e => [new BattleEffect.PermanentDefensePercent(e.Target, Of(e.Amount))],
            WeaponHitPercent e => [new BattleEffect.AccuracyPercent(Of(e.Amount), e.WeaponType.Length == 0 ? null : ArtifactFold.NormalizeWeaponType(e.WeaponType) == "ranged")],
            CritChancePercent e => [new BattleEffect.CritChancePoints(Of(e.Amount))],
            CritDamagePercent e => [new BattleEffect.CritDamagePercent(Of(e.Amount))],
            ArmorPiercePercent e => [new BattleEffect.ArmorPiercePercent(Of(e.Amount))],
            OutgoingAttackDamagePercent e => DealtWith(e.AttackKinds, Of(e.Amount)),
            EliteDamagePercent e => [new BattleEffect.EliteDamagePercent(Of(e.Amount))],
            IncomingWeaponDamagePercent e => [new BattleEffect.WeaponPowerTakenPercent(Of(e.Amount))],
            IncomingSpellDamagePercent e => [new BattleEffect.SpellDamageTakenPercent(Of(e.Amount), SpellScope.ElementIn(e.Element))],
            IncomingSpellMissChance e => [new BattleEffect.SpellsMissPercent(Of(e.Amount))],
            IncomingRaceDamagePercent e => [new BattleEffect.RaceDamageTakenPercent(e.RaceIds, Of(e.Amount))],
            ElementResistancePercent e => [new BattleEffect.ResistancePercent(e.Elements, Of(e.Amount))],
            SpellPowerPercent e when SpellScope.Of(e) is var its => [new BattleEffect.SpellPowerPercent(Of(e.Amount), its.Element)
            {
                MaxTier = its.MaxTier, Categories = Named(its.Categories), ExcludeElement = its.ExcludeElement,
            }],
            SpellCostPercent e when SpellScope.Of(e) is var its => [new BattleEffect.SpellCostPercent(Of(e.Amount), its.Element)
            {
                NamePrefix = its.NamePrefix, MinTier = its.MinTier, MaxTier = its.MaxTier, SummonOnly = its.SummonOnly, Categories = Named(its.Categories), ExcludeElement = its.ExcludeElement,
            }],
            HealingReceivedPercent e => [new BattleEffect.HealingPercent(Of(e.Amount))],
            // One that some damage stops is asked at each turn's start, as a class's is.
            TurnStartRestorePercent { UnlessDamagedByElement.Length: > 0 } e => [new BattleEffect.Held(e with { Hp = Of(e.Hp), Mana = Of(e.Mana) })],
            TurnStartRestorePercent e => [new BattleEffect.Regeneration(Of(e.Hp), Of(e.Mana))],
            TurnStartAp e => [new BattleEffect.TurnActionPoints(Of(e.Amount))],
            PoisonDot e => [new BattleEffect.Poison(Math.Max(0, Of(e.Amount)), Math.Max(0, Of(e.PercentMaxHp)), Resisted: true)],
            BarrierPercent e when bearer is not null => [new BattleEffect.TimedBarrier(Share(MaximaOf(bearer).Hp, Math.Max(0, Of(e.Amount))))],
            RiseAgainPercent e => [new BattleEffect.RiseAgain(Of(e.Amount))],
            Undying e => [new BattleEffect.Undying(Of(e.HealPercent))],
            ControlImmune => [new BattleEffect.Steadfast()],
            DebuffImmune => [new BattleEffect.DebuffImmune()],
            IncomingAttackDamagePercent e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) }, e.Hits > 0 ? e.Hits : null)],
            IncomingWeaponHitAlways or TauntChance or TargetPriorityFlat or HealingDisabled or FleeDisabled or SpellcastingDisabled or Untargetable or SpeedLossImmune or DamageImmune or DebuffsWait => [new BattleEffect.Held(effect)],
            StatusImmune e => [new BattleEffect.StatusWard(e.Statuses)],
            HealingManaPercent e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) })],
            DamageLifestealPercent e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) })],
            WeaponLifestealPercent e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) })],
            TurnStartMaxHpLossPercent e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) })],
            IncomingElementDamagePercent e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) })],
            IncomingAttackMissChance e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) })],
            IncomingWeaponHitPercent e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) })],
            DamageDealtPercent e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) }, e.Hits > 0 ? e.Hits : null)],
            MaxHpPercent e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) })],
            DrainHealingPercent e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) })],
            StatusFullAt => [new BattleEffect.Held(effect)],
            HealingGivenPercent e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) })],
            InterceptAllyAttackChance e => [new BattleEffect.Held(e with { Amount = Of(e.Amount) })],
            LowHpFury e => [new BattleEffect.Held(e with { Amount = Of(e.Amount), Evasion = e.Evasion is { } evasion ? Of(evasion) : null })],
            _ => [],
        };
    }

    /// <summary>
    /// Whether an effect that lasts harms whoever has it. What the battle makes of it says so (<see cref="BattleEffect.Harmful"/>), so that whatever a cure can take away is what ranks
    /// leave as it is on the caster's own side (GM7-50); the kinds that no rule turns into anything yet say it here, and a step that brings one takes it off.
    /// </summary>
    internal static bool Harms(Effect effect) => LastingIn(effect, null, new("", new(CauseKind.Nature, "", ""))).ToList() is { Count: > 0 } known ? known.Exists(one => one.Harmful) : effect switch
    {
        IncomingDefeatChanceTimes e => e.Times > 1,
        AllStatsPercentPerBloodSupply e => e.Amount < 0,
        DefeatChanceTimes e => e.Times < 1,
        StunChance or StunFor or ClassPoison => true,
        // The immunities, a duel, an ally that is guarded, a barrier.
        _ => false,
    };

    // Those of the data's effects that only change a number while they last (BattleStatus.Kinds): all a status or a weather does so.
    static IEnumerable<BattleEffect> ChangesIn(IEnumerable<Effect> effects, Fighter? bearer, Source source) =>
        effects.Where(effect => BattleStatus.Kinds.Contains(effect.GetType())).SelectMany(effect => LastingIn(effect, bearer, source));

    // Percent for the damage dealt with attacks of some kinds; none named: with everything.
    static IEnumerable<BattleEffect> DealtWith(IReadOnlyList<string> kinds, double amount)
    {
        if (kinds.Count == 0)
            yield return new BattleEffect.DamagePercent(amount);
        var (melee, ranged) = (kinds.Contains("melee"), kinds.Contains("ranged"));
        if (melee || ranged)
            yield return new BattleEffect.WeaponDamagePercent(amount, melee && ranged ? null : ranged);
        if (kinds.Contains("spell"))
            yield return new BattleEffect.SpellDamagePercent(amount);
    }

    // Puts what a source brings on a fighter; what makes nothing worse, only if it isn't less than what is there.
    void Afflict(Fighter fighter, TimedEffect effect, Source source)
    {
        if (!source.NeverWorse || !IsWorse(fighter, effect))
            Afflict(fighter, effect, source.Cause);
    }

    // Whether an effect is less than what the same source put there before, which then stays (GM5-8): of two the larger, of two alike the longer, as with statuses. One that has
    // several numbers (HP and Mana each turn) is less if one of them is and none is more.
    static bool IsWorse(Fighter fighter, TimedEffect laid)
    {
        if (fighter.Effects.FirstOrDefault(other => other.Key == laid.Key && other.Effect.Slot.Equals(laid.Effect.Slot)) is not { } there)
            return false;
        var (less, more) = Against(SizeOf(laid.Effect), SizeOf(there.Effect));
        var (shorter, longer) = Against(TimeOf(laid), TimeOf(there));
        return !more && (less || shorter && !longer);

        // Every number its record has, whatever it is called there, so that no kind can be forgotten; of a class's effect that it holds, that one's.
        static IEnumerable<double> SizeOf(BattleEffect effect)
        {
            object its = effect is BattleEffect.Held held ? held.Effect : effect;
            return NumbersIn(its).Concat(effect switch
            {
                BattleEffect.Trigger waits => NumbersIn(waits.Cast).Concat(waits.Part.Then.SelectMany(InPart)),
                BattleEffect.Charge charge => [.. NumbersIn(charge.Cast), .. NumbersIn(charge.Part), .. (charge.Part.Then ?? []).SelectMany(InPart)],
                BattleEffect.NextSpell next => NumbersIn(next.Part),
                _ => [],
            }).Select(Math.Abs);
        }

        // The turn that ends it and the hits, attacks or times that use it up; none: neither does.
        static IEnumerable<double> TimeOf(TimedEffect timed) => [timed.Ends ?? double.PositiveInfinity, timed.Effect switch
        {
            BattleEffect.Held held => held.Hits,
            BattleEffect.Trigger waits => waits.Left,
            BattleEffect.Charge charge => charge.Left,
            BattleEffect.Images images => images.Left,
            _ => null,
        } ?? double.PositiveInfinity];
    }

    // Whether one of several numbers is less, and whether one is more, each against its own.
    static (bool Less, bool More) Against(IEnumerable<double> laid, IEnumerable<double> there)
    {
        var both = laid.Zip(there).ToList();
        return (both.Exists(one => one.First < one.Second), both.Exists(one => one.First > one.Second));
    }

    // One that isn't given is none, in its place, so that each number meets its own.
    static IEnumerable<double> NumbersIn(object its) =>
        RecordShape.Of(its.GetType()).Fields.Where(field => (field.Value.Kind == ValueKind.Nullable ? field.Value.Element! : field.Value).Kind == ValueKind.Float64).Select(field => field.Get(its) as double? ?? 0);

    // What a part that waits does by then, its own turns too: ranks may have raised any of it. Without a chance it always comes.
    static IEnumerable<double> InPart(SpellPart part) => [.. NumbersIn(part with { Chance = part.Chance ?? 100 }), .. part is SpellPart.Lasting { Effect: var effect } ? NumbersIn(effect) : [], part.ForTurns ?? 0, .. SpellRules.MoreOf(part).Select(more => more.Percent), .. part.Parts.SelectMany(InPart)];

    // Takes harmful effects away, each by a draw among what is there, or the newest first; those of a kind that is asked for before any other, or only those that count.
    // What takes everything also gives back the Action Points that wait to be taken off (GM5-22).
    void CureUpTo(Fighter fighter, double most, Cause cause, Func<TimedEffect, bool>? first = null, Func<TimedEffect, bool>? only = null, bool newest = false, bool relieved = false)
    {
        var lifted = most >= Cure.Everything && only is null && fighter.Waiting != WaitingLosses.None ? fighter.Waiting : null;
        for (var cured = 0; cured < most; cured++)
        {
            var harmful = fighter.Effects.Where(timed => timed.Curable && (only is null || only(timed))).ToList();
            if (harmful.Count == 0)
            {
                if (lifted is not null)
                {
                    fighter.Waiting = WaitingLosses.None;
                    Tell(new LossesLifted(fighter.Id, lifted, cause));
                }
                else if (cured == 0 && !relieved)
                    Tell(new NothingToCure(fighter.Id, cause));
                return;
            }
            var among = first is not null && harmful.Where(first).ToList() is { Count: > 0 } before ? before : harmful;
            // In which order everything goes is only told: no way of its own where every way is tried (eight harms had 336).
            Wash(fighter, newest ? among[^1] : _ways is not null && most - cured >= harmful.Count ? harmful[0] : Pick(among), cause);
        }
    }

    // Roots, an imbalance or a spell take Action Points off the next turn's start: all that is taken from the same turn adds up (GM7-98), as the traps' does. Not of one who can't be bound.
    void TakeNext(Fighter fighter, double amount, ActionPointLoss loss, Cause cause)
    {
        if (RefusesDebuffs(fighter) || fighter.Bears<BattleEffect.Steadfast>())
        {
            Tell(new LossRefused(fighter.Id, loss, cause));
            return;
        }
        var waiting = fighter.Waiting;
        fighter.Waiting = loss switch
        {
            ActionPointLoss.Roots => waiting with { Roots = waiting.Roots + amount },
            ActionPointLoss.Stagger => waiting with { Stagger = waiting.Stagger + amount },
            _ => waiting with { Spells = waiting.Spells + amount },
        };
        Tell(new LossAwaits(fighter.Id, amount, loss, cause));
    }
}
