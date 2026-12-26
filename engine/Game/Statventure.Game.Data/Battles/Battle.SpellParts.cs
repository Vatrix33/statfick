using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// What the parts of a spell do (GM7 step A8; the old applyEffects as a spell's, combat.js 4070–4255; Docs/Game/Magic.md, "A cast, in order", 8 and 9): hits, healing,
// barriers, statuses, their end, cures and what lasts. What the later steps bring is passed over (Magic/LaterSteps.cs).
public sealed partial class Battle
{
    /// <summary>Whether a part can't be played yet.</summary>
    static bool WaitsForAStep(SpellPart part) => LaterSteps.Of(part) is not null;

    // One part, for all it is for.
    void Play(Casting cast, int at)
    {
        var (part, caster, cause) = (cast.Parts[at], cast.Caster, cast.Cause);
        if (WaitsForAStep(part))
            return;
        switch (part)
        {
            case SpellPart.Damage hit:
                Strike(cast, hit, at);
                return;
            // One that is drawn with the hit before it is whom that struck, not another.
            case SpellPart.PutStatus { To: SpellPart.RandomEnemy or SpellPart.AnotherEnemy } when cast.Parts.Take(at).Any(before => Brings(before, part)):
                return;
            case SpellPart.PutStatus:
                // Without a hit or a healing to come with: a spell all the same, so it sets off reactions, and helps as any other does.
                var bearers = RecipientsOf(cast, part).Where(one => BringerOf(cast, at, one) == at).ToList();
                StrikeEach(HitOf(cast, 0), [.. bearers.Where(one => one.Side != caster.Side)], foe => TouchOf(cast, at, foe));
                foreach (var ally in bearers.Where(one => one.Side == caster.Side))
                    if (caster.Alive)
                        HelpWith(cast.Numbers.Spell.Element, 0, caster, ally, TouchOf(cast, at, ally), cause);
                return;
        }
        foreach (var one in RecipientsOf(cast, part))
            if (caster.Alive && (part.Chance is not { } chance || Roll(chance)))
            {
                if (part is SpellPart.Heal heal)
                {
                    cast.Done = HealingOf(cast, heal, one);
                    HelpWith(cast.Numbers.Spell.Element, cast.Done, caster, one, TouchOf(cast, at, one), cause);
                    continue;
                }
                // Whatever a spell does for an ally, its element does what it does to them (any Water spell puts out a fire).
                if (one.Side == caster.Side)
                    HelpWith(cast.Numbers.Spell.Element, 0, caster, one, new(), cause);
                Give(cast, part, one);
            }
    }

    // What a part does that is neither a hit nor a healing nor a status.
    void Give(Casting cast, SpellPart part, Fighter one)
    {
        var (caster, cause, key) = (cast.Caster, cast.Cause, $"spell:{cast.Cause.Id}");
        switch (part)
        {
            case SpellPart.Barrier barrier:
                var raised = Lasting(one, key, cause.Name, new BattleEffect.TimedBarrier(Math.Max(1, SpellNumbers.Down(PowerOf(cast, barrier.Percent)))), barrier.Turns ?? 1, caster);
                if (!IsWorse(one, raised))
                    Afflict(one, raised, cause);
                break;
            case SpellPart.EndStatuses ends:
                // As with what an element ends on allies, one that nothing takes away stays.
                foreach (var timed in one.Effects.Where(timed => !timed.Incurable && timed.Effect is BattleEffect.Status status && ends.Statuses.Contains(status.Id)).ToList())
                    Wash(one, timed, cause);
                break;
            case SpellPart.Cure cure:
                CureUpTo(one, cure.Amount ?? Cure.Everything, cause, cure.First is { Count: > 0 } first ? timed => timed.Effect is BattleEffect.Status status && first.Contains(status.Id) : null,
                    cure.Lowers is { } attribute ? timed => Lowers(timed.Effect, attribute) : null, cure.Newest is true);
                break;
            case SpellPart.Lasting lasting:
                var more = MoreFor(lasting.More, one, cast);
                Give(caster, one, new AppliedEffect { Effect = more == 0 ? lasting.Effect : SpellRanks.Amounts(lasting.Effect, amount => amount + more, other => other), DurationTurns = lasting.Turns },
                    new Source(key, cause) { NeverWorse = true });
                break;
        }
    }

    static bool Lowers(BattleEffect effect, string attribute) =>
        effect.Of<BattleEffect.AttributePercent>().Any(change => change.Amount < 0 && (change.Attribute ?? attribute) == attribute)
            || effect.Of<BattleEffect.PermanentAttributePercent>().Any(change => change.Amount < 0 && (change.Attribute ?? attribute) == attribute);

    // A hit, each strike of it on those it is for who still stand.
    void Strike(Casting cast, SpellPart.Damage part, int at)
    {
        var hit = HitOf(cast, PowerOf(cast, part.Percent), part.Element) with { Penetration = part.Penetration ?? 0, Charge = LetGo(cast.Caster) };
        for (var strike = 0; strike < (part.Strikes ?? 1) && cast.Caster.Alive; strike++)
        {
            // Whose miss wasn't drawn yet it is drawn for now; one drawn for this strike may be missed each time.
            var struck = RecipientsOf(cast, part).Where(foe => !(foe.Side != cast.Caster.Side && (part.To == SpellPart.RandomEnemy ? MissedNow(cast, foe) : Misses(cast, foe)))
                && (part.Chance is not { } chance || Roll(chance))).ToList();
            cast.Struck.UnionWith(struck);
            cast.Dealt += StrikeEach(hit, struck, foe => TouchOf(cast, at, foe) with { DamagePercent = MoreFor(part.More, foe, cast), ReactionStrength = part.ReactionStrength ?? 1 }).Sum();
            cast.Done = cast.Dealt;
        }
    }

    static Hit HitOf(Casting cast, double power, string? element = null) => new(power, [element ?? cast.Numbers.Spell.Element], HitKind.Spell, cast.Caster, cast.Cause);

    // A share of the power, or none.
    static double PowerOf(Casting cast, double? percent) => SpellNumbers.Exact(cast.Numbers.Power * (percent ?? 0) / 100);

    static double HealingOf(Casting cast, SpellPart.Heal heal, Fighter one)
    {
        var healing = CombatRules.Restored(PowerOf(cast, heal.Percent) + (heal.Amount ?? 0), MaximaOf(one).Hp, heal.MaxHpPercent ?? 0);
        return MoreFor(heal.More, one, cast) is not 0 and var more ? Math.Max(0, SpellNumbers.Down(healing * (1 + more / 100))) : healing;
    }

    // ---------- The statuses that come with a hit or a healing ----------

    // Whether a status comes with this part, where both reach the same one: a hit or a healing before it for the same.
    static bool Brings(SpellPart part, SpellPart status) => part.To == status.To && part is SpellPart.Damage or SpellPart.Heal or SpellPart.PutStatus && !WaitsForAStep(part);

    // The part a status comes with for this one: the last hit or healing before it that is for them, else the first of the statuses for them, so that a spell
    // which only puts several on somebody strikes them once.
    static int BringerOf(Casting cast, int at, Fighter one)
    {
        var before = Enumerable.Range(0, at).Where(earlier => Brings(cast.Parts[earlier], cast.Parts[at]) && Holds(cast.Parts[earlier].When, one, cast)).ToList();
        return before.LastOrDefault(earlier => cast.Parts[earlier] is not SpellPart.PutStatus, before.FirstOrDefault(at));
    }

    // What a part brings to one it is for: the statuses that come with it.
    SpellTouch TouchOf(Casting cast, int at, Fighter one)
    {
        var statuses = Enumerable.Range(at, cast.Parts.Count - at)
            .Where(later => cast.Parts[later] is SpellPart.PutStatus status && status.To == cast.Parts[at].To && !WaitsForAStep(status) && Holds(status.When, one, cast) && BringerOf(cast, later, one) == at)
            .Select(later => ChanceOf(cast, (SpellPart.PutStatus)cast.Parts[later], one));
        return new([.. statuses]) { ShareOf = cast.Parts[at] is SpellPart.PutStatus ? cast.Done : null };
    }

    static StatusChance ChanceOf(Casting cast, SpellPart.PutStatus status, Fighter one)
    {
        var more = 1 + MoreFor(status.More, one, cast) / 100;
        return new(status.Status!, status.Chance ?? 100, status.Turns)
        {
            Stacks = status.Stacks ?? 1, SharePercent = (status.SharePercent ?? 0) * more, Strength = status.Strength ?? 1,
            Amount = SpellNumbers.Exact((PowerOf(cast, status.Percent) + MaximaOf(one).Hp * (status.MaxHpPercent ?? 0) / 100) * more),
            Unpreventable = status.Ignores?.Contains(SpellPart.Immunity) == true, Incurable = status.Ignores?.Contains(SpellPart.Cures) == true,
        };
    }
}
