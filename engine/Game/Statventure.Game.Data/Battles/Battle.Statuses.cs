using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// A status somebody's spell (GM7), skill or blow (GM8) may put on whoever it hits or helps, with what is the spell's own to say
/// (SP32): how likely, for how many turns, how much.
/// </summary>
/// <param name="Status">The status's id.</param>
/// <param name="Chance">In percent; one draw, at 0 and 100 too.</param>
/// <param name="Turns">The bearer's whole turns (GM5-16), also for a status with a time of its own (Frozen Tomb's two); none: that time.</param>
sealed record StatusChance(string Status, double Chance, double? Turns)
{
    /// <summary>How many stacks at once.</summary>
    public int Stacks { get; init; } = 1;

    /// <summary>What it hands in for each turn (<see cref="BattleStatus.EachTurn"/>): a share in percent of the damage the hit did, or of the healing.</summary>
    public double SharePercent { get; init; }

    /// <summary>HP it hands in for each turn beside that share.</summary>
    public double Amount { get; init; }

    /// <summary>The factor on the status's numbers (Effect strength, SP14).</summary>
    public double Strength { get; init; } = 1;

    /// <summary>No immunity keeps it off.</summary>
    public bool Unpreventable { get; init; }

    /// <summary>No cure takes it away.</summary>
    public bool Incurable { get; init; }
}

// The elements' statuses (GM5 step A6; Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md; Docs/Game/Combat.md, "How it works",
// step A6): the same for both sides. A status is one lasting effect (BattleEffect.Status), so immunities, cures, durations and the
// forecast are what they are for every other.
public sealed partial class Battle
{
    static TimedEffect? StatusOn(Fighter fighter, string id) => fighter.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.Status status && status.Id == id);

    // Whether a status comes: one draw, whether or not it could take hold (GM5-P4), none for the fallen.
    bool Comes(Fighter fighter, StatusChance status) => fighter.Alive && Rules.Elements.Statuses.ContainsKey(status.Status) && Roll(status.Chance);

    /// <summary>A status as somebody's spell would put it on a bearer now; <paramref name="of"/>: the damage it did or its healing.</summary>
    TimedEffect Made(Fighter bearer, StatusChance status, double of, Fighter? by)
    {
        var share = of > 0 && status.SharePercent > 0 ? Share(of, status.SharePercent * status.Strength) : 0;
        return Made(bearer, status.Status, status.Stacks, status.Turns, 1, status.Strength, Math.Floor(status.Amount * status.Strength) + share, by) with
        {
            Unpreventable = status.Unpreventable, Incurable = status.Incurable,
        };
    }

    // What a spell says of the turns holds; else a status with a time of its own has that, and any other the turns of what brings it (a reaction).
    TimedEffect Made(Fighter bearer, string id, int stacks, double? said, double turns, double strength, double amount, Fighter? by)
    {
        var kind = Rules.Elements.Statuses[id];
        var effect = StatusOf(id, kind, Math.Clamp(stacks, 1, Math.Max(1, kind.MostStacks)), strength, kind.EachTurn == BattleStatus.Nothing ? 0 : amount, bearer);
        var lasts = said ?? kind.FixedTurns ?? turns;
        var timed = Lasting(bearer, $"status:{id}", kind.Name, effect with { Turns = Math.Max(1, JsNumbers.ToInt(JsValues.ToInteger(lasts))) }, lasts, by);
        if (kind.Respite is { } respite)
            timed = timed with { Aftermath = [new(new BattleEffect.StatusWard(respite.Statuses) { LostTurnsDontCount = true }, respite.Turns) { Name = respite.Name }] };
        // It waits for the turn that pays for it, a lost one doesn't.
        return kind.ActionPoints > 0 ? timed with { Ends = null } : timed;
    }

    static BattleEffect.Status StatusOf(string id, BattleStatus kind, int stacks, double strength, double amount, Fighter bearer)
    {
        var source = new Source($"status:{id}", new(CauseKind.Effect, $"status:{id}", kind.Name)) { Times = stacks * strength };
        return new(id, kind, stacks, strength, amount, [.. ChangesIn(kind.Effects, bearer, source), .. kind.Stuns ? [new BattleEffect.Stun()] : Array.Empty<BattleEffect>()]);
    }

    /// <summary>
    /// Whether a fighter can't have a status, beside what holds for every harmful effect: it resists its element by 100 or more (a
    /// status that does good comes all the same, GM5-29), is warded against it, or would lose a turn to it and can't be stunned,
    /// or Action Points and is steadfast.
    /// </summary>
    bool Withstands(Fighter fighter, BattleEffect.Status status, bool unpreventable) =>
        !unpreventable && (!status.Kind.Helps && ResistsWholly(fighter, status.Kind.Element) || fighter.Effects.Any(timed => timed.Effect is BattleEffect.StatusWard ward && ward.Statuses.Contains(status.Id)))
        || status.Kind.Stuns && CannotBeStunned(fighter) || status.Kind.ActionPoints > 0 && fighter.Bears<BattleEffect.Steadfast>();

    // By what it is, wears and drank, its race and its own classes too. What makes spells hurt it more for a while (Exposed), or by an
    // enemy's class, opens no way: a Fire Elemental never burns.
    bool ResistsWholly(Fighter fighter, string element) =>
        ResistanceOf(fighter, element, spell: true)
            + Total<BattleEffect.SpellDamageTakenPercent>(fighter, open => open.Element is null || open.Element == element ? Math.Max(0, open.Amount) : 0) + OpenedTo(fighter, element) >= 100;

    // Whether a status put on a fighter now would take hold, or count for one that is there. Not one that has become another
    // already (no Chill on a Frozen one), nor one that takes or gives nothing.
    bool TakesHold(Fighter fighter, TimedEffect laid) => !Refuses(fighter, laid) && laid.Effect is BattleEffect.Status status
        && !(status.Kind.Becomes is { } next && StatusOn(fighter, next) is not null) && !(status.Kind.EachTurn != BattleStatus.Nothing && status.Amount <= 0);

    /// <summary>
    /// Puts a status on a fighter, together with what they bear of it already; at the last stack it may become another. Whoever
    /// can't have it says so. Gives whether it counts for what they bear now.
    /// </summary>
    bool Lay(Fighter fighter, TimedEffect laid, Cause cause)
    {
        if (!fighter.Alive)
            return false;
        var by = laid.By;
        if (!TakesHold(fighter, laid))
        {
            if (Refuses(fighter, laid))
                Tell(new EffectRefused(fighter.Id, laid, cause));
            return false;
        }
        if (StatusOn(fighter, ((BattleEffect.Status)laid.Effect).Id) is { } there)
        {
            if (Joined(fighter, there, laid) is not { } joined)
                return false;
            laid = joined;
        }
        if (WashedAway(fighter, laid))
            return false;
        if (!Becomes(fighter, laid, cause))
        {
            TakePlaceOfStacks(fighter, ((BattleEffect.Status)laid.Effect).Id);
            Put(fighter, laid);
        }
        HasPut(by, fighter, ((BattleEffect.Status)laid.Effect).Id);
        return true;
    }

    /// <summary>
    /// Two of the same status on one fighter, the one there and a new one; none: the one there stays as it is. Stacks add up, with
    /// the greater strength and the later end (a new one never makes it worse, GM5-8). Of what doesn't stack the larger stays,
    /// with its own turns; of two alike the one that lasts longer. Whichever stays, what no cure takes away stays so (Hemalock).
    /// </summary>
    static TimedEffect? Joined(Fighter fighter, TimedEffect there, TimedEffect laid)
    {
        var (old, status) = ((BattleEffect.Status)there.Effect, (BattleEffect.Status)laid.Effect);
        var longer = there.Ends is { } ends && !(laid.Ends <= ends);
        laid = laid with { Incurable = there.Incurable || laid.Incurable };
        if (status.Kind.MostStacks > 1)
            return laid with
            {
                Effect = StatusOf(status.Id, status.Kind, (int)Math.Min(status.Kind.MostStacks, (long)old.Stacks + status.Stacks), Math.Max(old.Strength, status.Strength), 0, fighter) with { Turns = longer ? status.Turns : old.Turns, Strengthened = old.Strengthened },
                Ends = longer ? laid.Ends : there.Ends,
            };
        var larger = (status.Amount, status.Strength).CompareTo((old.Amount, old.Strength));
        return larger > 0 || larger == 0 && longer ? laid : laid.Incurable && !there.Incurable ? there with { Incurable = true } : null;
    }

    // The last stack of a status that turns into another: that one comes in its place, unless the fighter can't have it.
    bool Becomes(Fighter fighter, TimedEffect laid, Cause cause)
    {
        var status = (BattleEffect.Status)laid.Effect;
        // On some it takes fewer.
        if (status.Kind.Becomes is not { } next || status.Stacks < ClassEffects<StatusFullAt>(fighter).Where(sooner => sooner.Effect.Status == status.Id).Select(sooner => sooner.Effect.Stacks).Append(status.Kind.MostStacks).Min())
            return false;
        var turned = Made(fighter, next, 1, null, 1, status.Strength, 0, laid.By is { } id ? Find(id) : null) with { Unpreventable = laid.Unpreventable, Incurable = laid.Incurable };
        if (Refuses(fighter, turned))
        {
            Tell(new EffectRefused(fighter.Id, turned, cause));
            return false;
        }
        End(fighter, timed => timed.Effect is BattleEffect.Status other && other.Id == status.Id);
        Put(fighter, turned);
        HasPut(turned.By, fighter, next);
        return true;
    }

    /// <summary>What lets a status be full sooner has come over a fighter (GM7-110): one that has as many stacks by now turns at once, not at its next. Who did it is whose effect that is.</summary>
    void FillUp(Fighter fighter, string? by, Cause cause)
    {
        // Who has them all and didn't turn can't, and has said so.
        foreach (var timed in fighter.Effects.Where(timed => timed.Effect is BattleEffect.Status status && status.Stacks < status.Kind.MostStacks).ToList())
            if (fighter.Alive)
                Becomes(fighter, timed with { By = by }, cause);
    }

    // A turn starts: first what takes HP, then what gives it.
    void SufferStatuses(Fighter fighter)
    {
        var acting = fighter.Effects.Where(timed => timed.Effect is BattleEffect.Status { ActsEachTurn: true }).ToList();
        foreach (var timed in acting)
            TakeToll(fighter, timed);
        foreach (var timed in acting)
            if (timed.Effect is BattleEffect.Status { Kind.EachTurn: BattleStatus.Healing } blessing)
                Heal(fighter, blessing.Amount, Of(timed), timed.By is { } id ? Find(id) : null);
    }

    /// <summary>What a status takes at one turn's start. A share of a hit has met the resistances in it, so they don't count again (GM5-9).</summary>
    static double TollOf(Fighter fighter, TimedEffect timed) => timed.Effect is not BattleEffect.Status status ? 0
        : (status.Kind.EachTurn == BattleStatus.Damage ? status.Amount : 0)
            + (status.Kind.MaxHpLossPercent > 0 ? Share(MaximaOf(fighter).Hp, status.Kind.MaxHpLossPercent * status.Stacks * status.Strength) : 0);

    // HP lost to a status at a turn's start, a part of which may heal whoever put it on.
    void TakeToll(Fighter fighter, TimedEffect timed)
    {
        var (kind, caster) = (((BattleEffect.Status)timed.Effect).Kind, timed.By is { } id ? Find(id) : null);
        var lost = Lose(fighter, OfNoHit(fighter, TollOf(fighter, timed), kind.Element), [kind.Element], Of(timed), caster);
        if (caster is not null)
            Heal(caster, Math.Floor(lost * kind.CasterHealPercent / 100), Of(timed), caster);
    }

    // The turn a fighter just lost counts for no respite: a Frozen one, thawed, is spared through the next turn it can act in (GM5-35).
    static void StretchRespites(Fighter fighter) =>
        fighter.Effects = [.. fighter.Effects.Select(timed => timed.Effect is BattleEffect.StatusWard { LostTurnsDontCount: true } ? timed with { Ends = timed.Ends + 1 } : timed)];

    // How many of the bearer's turns a status has left, as a spell would say it; 1 for one that no turn ends.
    int TurnsLeft(Fighter bearer, TimedEffect timed) => timed.Ends is { } ends ? ends - EndsAfter(bearer, timed.Effect, 1) + 1 : 1;

    // The Action Points a turn starts without by what shocks the fighter, which is over with that.
    double EndShocks(Fighter fighter) => End(fighter, timed => timed.Effect is BattleEffect.Status { Kind.ActionPoints: > 0 })
        .Sum(timed => timed.Effect is BattleEffect.Status shock ? Math.Max(1, Math.Floor(shock.Kind.ActionPoints * shock.Stacks * shock.Strength)) : 0);

}
