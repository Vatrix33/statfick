using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

// The traps (GM5 step A5; the old consumeTrap, triggerRetaliationTrap, triggerWeaponTraps and triggerControlTraps, combat.js
// 2030–2109 and 2155–2164; Docs/Game/Survey/combat-rules-a.md, 4.8). They wait on their bearer as an effect
// (BattleEffect.Trap) and each goes off once, or more often by its layer's classes. They act for their bearer, who has the credit: none goes off for one who has
// fallen, and none strikes one who has (GM5-7).
public sealed partial class Battle
{
    // The trap an effect of the data lays, if it is one.
    static BattleEffect.Trap? TrapIn(Effect effect) => effect switch
    {
        TrapSpring e => new(TrapKind.Spring, e.Amount, e.Cap),
        TrapSpellRune e => new(TrapKind.SpellRune, e.Amount),
        TrapSentry e => new(TrapKind.Sentry, e.Amount, e.Cap),
        TrapTripwire e => new(TrapKind.Tripwire, e.Amount),
        TrapSmoke e => new(TrapKind.Smoke, e.Amount),
        TrapFrostGlyph e => new(TrapKind.FrostGlyph, e.Amount, Turns: e.DurationTurns),
        TrapWeightedNet => new(TrapKind.WeightedNet),
        TrapGravityWell e => new(TrapKind.GravityWell, e.Amount),
        _ => null,
    };

    // A trap as this fighter lays it.
    BattleEffect.Trap LaidBy(Fighter fighter, BattleEffect.Trap trap) => trap with
    {
        Left = JsNumbers.ToInt(1 + Math.Max(0, ClassTotal<TrapAdditionalTriggers>(fighter, effect => effect.Amount))),
        MoreDamage = ClassTotal<TrapDamagePercent>(fighter, effect => effect.Amount), Pierce = ClassTotal<TrapArmorPiercePercent>(fighter, effect => effect.Amount),
    };

    static TimedEffect? TrapOn(Fighter fighter, TrapKind kind) =>
        fighter.Alive ? fighter.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.Trap trap && trap.Kind == kind) : null;

    // A trap goes off and is gone if that was its last time, if its bearer has one of the kind and stands.
    (BattleEffect.Trap Trap, Cause Cause)? Spring(Fighter bearer, Fighter attacker, TrapKind kind)
    {
        if (TrapOn(bearer, kind) is not { Effect: BattleEffect.Trap trap } laid)
            return null;
        bearer.Effects = [.. bearer.Effects.SelectMany<TimedEffect, TimedEffect>(timed =>
            !ReferenceEquals(timed, laid) ? [timed] : trap.Left > 1 ? [timed with { Effect = trap with { Left = trap.Left - 1 } }] : [])];
        Tell(new TrapSprung(bearer.Id, attacker.Id, kind, Of(laid)));
        return (trap, Of(laid));
    }

    /// <summary>
    /// What an attack with a weapon on <paramref name="target"/> sets off once it is over, hit or miss: a melee one the Spring
    /// Trap of the target, else the first of its side's; then the target's own.
    /// </summary>
    void SpringTraps(Fighter attacker, Fighter target, bool melee)
    {
        if (attacker.Side == target.Side)
            return;
        if (melee && AlliesOf(target).Prepend(target).FirstOrDefault(ally => TrapOn(ally, TrapKind.Spring) is not null) is { } bearer)
            Bite(bearer, attacker, TrapKind.Spring);
        SpringOwn(attacker, target, melee, spell: false);
    }

    /// <summary>What an enemy's spell that strikes <paramref name="target"/> sets off, also one a barrier soaks.</summary>
    void SpringTraps(Fighter caster, Fighter target)
    {
        if (caster.Side != target.Side)
            SpringOwn(caster, target, melee: false, spell: true);
    }

    void SpringOwn(Fighter attacker, Fighter owner, bool melee, bool spell)
    {
        Bite(owner, attacker, TrapKind.Sentry);
        if (melee && Spring(owner, attacker, TrapKind.Tripwire) is { } wire)
            Trip(attacker, wire.Trap.Amount, wire.Cause);
        if (melee && Spring(owner, attacker, TrapKind.WeightedNet) is { } net)
            Afflict(attacker, Lasting(attacker, $"trap:{owner.Id}:net-stun", "Stunned", new BattleEffect.Stun(), 1, owner), net.Cause);
        if (spell && Spring(owner, attacker, TrapKind.FrostGlyph) is { } glyph)
            Afflict(attacker, Lasting(attacker, $"trap:{owner.Id}:frost-glyph", glyph.Cause.Name, new BattleEffect.AttributePercent(AttributeKeys.Speed, -Math.Abs(glyph.Trap.Amount)), glyph.Trap.Turns, owner), glyph.Cause);
        if (Spring(owner, attacker, TrapKind.Smoke) is { } smoke)
            foreach (var ally in AlliesOf(owner).ToList())
                Put(ally, new($"trap:{owner.Id}:smoke", smoke.Cause.Name, new BattleEffect.DefensePercent(DefenseKeys.Evasion, Math.Abs(smoke.Trap.Amount))) { UntilTurnOf = owner.Id, By = owner.Id });
        if (Spring(owner, attacker, TrapKind.GravityWell) is { } well)
            foreach (var foe in FoesOf(owner).Where(foe => !foe.Traits.Inert).ToList())
                Trip(foe, well.Trap.Amount, well.Cause);
    }

    // A Spring or a Sentry Trap: a share of the attacker's maximum HP, up to its cap.
    void Bite(Fighter bearer, Fighter attacker, TrapKind kind)
    {
        if (Spring(bearer, attacker, kind) is { } sprung)
            Snap(bearer, attacker, CombatRules.TrapDamage(MaximaOf(attacker).Hp, sprung.Trap.Cap, sprung.Trap.Amount), sprung.Trap, sprung.Cause);
    }

    // A trap's damage: through the attacker's Armor, then as every share that comes back.
    void Snap(Fighter bearer, Fighter attacker, double amount, BattleEffect.Trap trap, Cause cause) =>
        Lose(attacker, ShareOf(CombatRules.Damage(Math.Floor(Math.Max(0, amount) * (1 + trap.MoreDamage / 100)), ValuesOf(attacker).Armor * (1 - Math.Clamp(trap.Pierce, 0, 100) / 100)), attacker, bearer, false, Physical),
            [Physical], cause, bearer);

    // Action Points off the next turn's start; what traps take adds up. It is a harm like others, so not from one immune to those.
    void Trip(Fighter fighter, double amount, Cause cause)
    {
        if (!fighter.Alive)
            return;
        if (RefusesDebuffs(fighter))
        {
            Tell(new LossRefused(fighter.Id, ActionPointLoss.Traps, cause));
            return;
        }
        var lost = Math.Max(0, JsValues.ToInteger(amount));
        fighter.Waiting = fighter.Waiting with { Traps = fighter.Waiting.Traps + lost };
        Tell(new LossAwaits(fighter.Id, lost, ActionPointLoss.Traps, cause));
    }

    // The Spell Rune Trap that will weaken this hit, if it is an enemy's shot or spell and does anything. What a charge adds to a shot is neither.
    static BattleEffect.Trap? RuneAgainst(Hit hit, Fighter target, double amount) =>
        amount > 0 && !hit.Charged && hit.Kind is HitKind.Ranged or HitKind.Spell && hit.By.Side != target.Side ? TrapOn(target, TrapKind.SpellRune)?.Effect as BattleEffect.Trap : null;

    // What a rune keeps off a hit of this size.
    static double PreventedBy(BattleEffect.Trap? rune, double amount) => rune is null ? 0 : CombatRules.RuneReduction(amount, rune.Amount).Prevented;

    /// <summary>
    /// A Spell Rune Trap turns a part of a hit back at whoever's it is, before the rest arrives: that still does, for it has
    /// struck already, even if they fall by their own. Gives the part.
    /// </summary>
    double TurnBack(Hit hit, Fighter target, double amount)
    {
        if (RuneAgainst(hit, target, amount) is not { } rune || Spring(target, hit.By, TrapKind.SpellRune) is not { } sprung)
            return 0;
        var prevented = PreventedBy(rune, amount);
        Tell(new DamageSoftened(target.Id, prevented, sprung.Cause));
        Snap(target, hit.By, prevented, rune, sprung.Cause);
        return prevented;
    }
}
