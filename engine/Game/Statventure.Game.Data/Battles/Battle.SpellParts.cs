using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// What the parts of a spell do (GM7 steps A8 and A9; the old applyEffects as a spell's, combat.js 4070–4255; Docs/Game/Magic.md, "A cast, in order", 8 and 9): hits, healing,
// barriers, statuses, their end, cures and what lasts; more of hits in Battle.SpellHits.cs, of what is given in Battle.SpellHelp.cs. What the later steps bring is passed over (Magic/LaterSteps.cs).
public sealed partial class Battle
{
    /// <summary>Whether a part can't be played yet.</summary>
    static bool WaitsForAStep(SpellPart part) => LaterSteps.Of(part) is not null;

    // One part, for all it is for.
    void Play(Casting cast, int at)
    {
        var (part, caster) = (cast.Parts[at], cast.Caster);
        if (WaitsForAStep(part) || GivesNothing(cast, part))
            return;
        AskLate(cast, at);
        switch (part)
        {
            case SpellPart.Damage hit:
                Strike(cast, hit, at);
                return;
            case SpellPart.WeaponAttack attack:
                AttackWith(cast, attack);
                return;
            case SpellPart.Drain drain:
                Drain(cast, drain);
                return;
            case SpellPart.Heal heal:
                Heal(cast, heal, at);
                return;
            case SpellPart.Summon call:
                CallIn(cast, call, at);
                return;
            // One that is drawn with the hit before it is whom that struck, not another.
            case SpellPart.PutStatus { To: SpellPart.RandomEnemy or SpellPart.AnotherEnemy } when cast.Parts.Take(at).Any(before => Brings(before, part)):
                return;
            case SpellPart.PutStatus alone when ComesAlone(part):
                LayAlone(cast, alone, at);
                return;
            case SpellPart.PutStatus:
                // Without a hit or a healing to come with: a spell all the same, so it sets off reactions, and helps as any other does.
                var bearers = RecipientsOf(cast, part).Where(one => BringerOf(cast, at, one) == at).ToList();
                StrikeEach(HitOf(cast, 0), [.. bearers.Where(one => one.Side != caster.Side)], foe => TouchOf(cast, at, foe));
                foreach (var ally in bearers.Where(one => one.Side == caster.Side))
                    if (cast.GoesOn)
                        Help(cast, ally, TouchOf(cast, at, ally));
                return;
        }
        // One that never has a turn has nothing to lose or gain of the next, and isn't drawn for.
        foreach (var one in RecipientsOf(cast, part).Where(one => !one.Traits.Inert || part is not (SpellPart.ActionPoints or SpellPart.TurnMeter or SpellPart.Hold)))
            if (cast.GoesOn && (part.Chance is not { } chance || Roll(chance)))
            {
                // Whatever a spell does for an ally, its element does what it does to them (any Water spell puts out a fire).
                if (one.Side == caster.Side)
                    Help(cast, one, new());
                Give(cast, part, one);
            }
    }

    // What a part does that is neither a hit nor a healing nor a status.
    void Give(Casting cast, SpellPart part, Fighter one)
    {
        var (caster, cause) = (cast.Caster, cast.Cause);
        var source = new Source($"spell:{cause.Id}", cause) { NeverWorse = true };
        switch (part)
        {
            case SpellPart.Barrier barrier:
                GiveBarrier(cast, barrier, one, source);
                break;
            case SpellPart.SpellGuard or SpellPart.HitGuard or SpellPart.DebuffGuard or SpellPart.DeathGuard or SpellPart.Images or SpellPart.DrawSpells or SpellPart.Link:
                if (GuardOf(cast, part, one) is { } guard)
                    Afflict(one, Lasting(one, source.Key, cause.Name, guard, part.ForTurns ?? 1, caster), source);
                break;
            case SpellPart.Hold hold:
                Hold(cast, hold, one, source);
                break;
            case SpellPart.SpellField field:
                LayField(cast, field);
                break;
            case SpellPart.EndStatuses ends when cast.Unheld.Contains(one) && TakesTheStatusOfAHold(cast, ends):
                break;
            case SpellPart.EndStatuses ends:
                // As with what an element ends on allies, one that nothing takes away stays.
                foreach (var timed in one.Effects.Where(timed => !timed.Incurable && timed.Effect is BattleEffect.Status status && ends.Statuses.Contains(status.Id)).ToList())
                {
                    Wash(one, timed, cause);
                    cast.Relieved.Add(one);
                }
                break;
            case SpellPart.Cure cure:
                CureOf(cast, cure, one);
                break;
            case SpellPart.Mana mana:
                RestoreMana(one, ManaOf(cast, mana, one), cause);
                break;
            case SpellPart.GiveMana gift:
                HandOn(cast, gift, one);
                break;
            case SpellPart.ManaBurn burn:
                BurnMana(cast, burn, one);
                break;
            case SpellPart.ChangeStatus change:
                Change(change, one);
                break;
            case SpellPart.SpendStatus spend:
                Spend(cast, spend, one);
                break;
            case SpellPart.Dispel dispel:
                Dispel(cast, dispel, one);
                break;
            case SpellPart.ActionPoints points:
                ChangePoints(one, points.Amount, cause);
                break;
            case SpellPart.TurnMeter meter:
                Push(one, meter.Percent * TurnMeter.Full / 100, cause);
                break;
            case SpellPart.Trigger or SpellPart.Charge or SpellPart.NextSpell:
                LeaveWaiting(cast, part, one, source);
                break;
            case SpellPart.Lasting lasting:
                var more = MoreFor(lasting.More, one, cast);
                // Two casters' stand side by side, each for its own.
                if (lasting.Effect is DamageDealtPercent { AgainstCaster: true })
                    source = source with { Key = $"{source.Key}:{caster.Id}" };
                Give(caster, one, new AppliedEffect { Effect = more == 0 ? lasting.Effect : SpellRanks.Amounts(lasting.Effect, amount => amount + more, other => other), DurationTurns = lasting.Turns }, source);
                break;
        }
    }

    static bool Lowers(BattleEffect effect, string attribute) =>
        effect.Of<BattleEffect.AttributePercent>().Any(change => change.Amount < 0 && (change.Attribute ?? attribute) == attribute)
            || effect.Of<BattleEffect.PermanentAttributePercent>().Any(change => change.Amount < 0 && (change.Attribute ?? attribute) == attribute);

    // A hit, each strike of it on those it is for who still stand.
    void Strike(Casting cast, SpellPart.Damage part, int at)
    {
        // A share of the damage before it has the caster's bonuses in it (GM5-9); one of nothing strikes nobody.
        if (part.DamagePercent is not null && cast.Dealt == 0)
            return;
        var hit = HitOf(cast, part.DamagePercent is null ? GrownBy(cast, PowerOf(cast, part.Percent)) : SpellNumbers.Exact(ShareOf(cast, part.DamagePercent, null))) with
        {
            Penetration = part.Ignores?.Contains(SpellPart.Resistance) == true ? double.PositiveInfinity : part.Penetration ?? 0, PastBarriers = part.Ignores?.Contains(SpellPart.Barriers) == true,
            Settled = part.DamagePercent is not null, Struck = part.DamagePercent is null ? [] : [.. cast.Struck], Charge = cast.At is null ? LetGo(cast.Caster) : 1,
        };
        for (var strike = 0; strike < (part.Strikes ?? 1) && cast.GoesOn; strike++)
        {
            // Whose miss wasn't drawn yet it is drawn for now; one drawn for this strike may be missed each time. Whom the answer to a miss fells strikes nobody more.
            var struck = RecipientsOf(cast, part).Where(foe => cast.GoesOn && !(foe.Side != cast.Caster.Side && (part.To == SpellPart.RandomEnemy ? MissedNow(cast, foe) : Misses(cast, foe)))
                && (part.Chance is not { } chance || Roll(chance))).ToList();
            cast.Struck.UnionWith(struck);
            Count(cast, struck, StrikeEach(hit, struck, foe => TouchOf(cast, at, foe) with
            {
                Element = ElementOf(cast, part, foe), DamagePercent = MoreFor(part.More, foe, cast), ReactionStrength = part.ReactionStrength ?? 1,
            }));
        }
    }

    static Hit HitOf(Casting cast, double power) => new(power, [cast.Numbers.Spell.Element], HitKind.Spell, cast.Caster, cast.Cause) { Toll = cast.At is { Toll: true } };

    // A share of the power, or none.
    static double PowerOf(Casting cast, double? percent) => SpellNumbers.Exact(cast.Numbers.Power * (percent ?? 0) / 100);

    // ---------- The statuses that come with a hit or a healing ----------

    // Whether a status comes with this part, where both reach the same one: a hit or a healing before it for the same.
    static bool Brings(SpellPart part, SpellPart status) => part.To == status.To && part is SpellPart.Damage or SpellPart.Heal or SpellPart.PutStatus && !WaitsForAStep(part) && !ComesAlone(part);

    // The part a status comes with for this one: the last hit or healing before it that is for them, else the first of the statuses for them, so that a spell
    // which only puts several on somebody strikes them once.
    static int BringerOf(Casting cast, int at, Fighter one)
    {
        if (ComesAlone(cast.Parts[at]))
            return at;
        var before = Enumerable.Range(0, at).Where(earlier => Brings(cast.Parts[earlier], cast.Parts[at]) && Holds(cast.Parts[earlier].When, one, cast)).ToList();
        return before.LastOrDefault(earlier => cast.Parts[earlier] is not SpellPart.PutStatus, before.FirstOrDefault(at));
    }

    // The places of the statuses that come with a part for this one, its own too if it is one.
    static IEnumerable<int> BroughtBy(Casting cast, int at, Fighter one) => Enumerable.Range(at, cast.Parts.Count - at)
        .Where(later => cast.Parts[later] is SpellPart.PutStatus status && status.To == cast.Parts[at].To && !WaitsForAStep(status) && !ComesAlone(status) && Holds(status.When, one, cast) && BringerOf(cast, later, one) == at);

    // What a part brings to one it is for: the statuses that come with it.
    SpellTouch TouchOf(Casting cast, int at, Fighter one)
    {
        var statuses = BroughtBy(cast, at, one).Select(later => ChanceOf(cast, at, (SpellPart.PutStatus)cast.Parts[later], one));
        return new([.. statuses]) { ShareOf = cast.Parts[at] is SpellPart.PutStatus ? cast.Done : null, Landed = cast.Landed, Reacts = cast.TurnedBack is null && cast.At is null or { Strikes: true } or { Falls: true } };
    }

    StatusChance ChanceOf(Casting cast, int at, SpellPart.PutStatus status, Fighter one)
    {
        var more = 1 + MoreFor(status.More, one, cast) / 100;
        return new(StatusFor(cast, at, status, one), status.Chance ?? 100, status.Turns)
        {
            Stacks = status.Stacks ?? 1, SharePercent = (status.SharePercent ?? 0) * more, Strength = status.Strength ?? 1,
            Amount = SpellNumbers.Exact((PowerOf(cast, status.Percent) + MaximaOf(one).Hp * (status.MaxHpPercent ?? 0) / 100) * more),
            Unpreventable = status.Ignores?.Contains(SpellPart.Immunity) == true, Incurable = status.Ignores?.Contains(SpellPart.Cures) == true,
        };
    }
}
